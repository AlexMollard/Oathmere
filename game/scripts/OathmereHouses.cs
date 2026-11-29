using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	private sealed class VillageHouse
	{
		public int Id;
		public Vector4 Bounds;
		public Entity Root;
		public bool Hidden;
		public readonly List<Entity> Roofs=new();
	}
	private readonly List<VillageHouse> houses=new();
	private readonly Dictionary<int,Actor> residents=new();
	private float houseDiscoveryRetry;
	public int InsideHouseId,HiddenRoofCount,ResidentCount;
	private float HouseFloorHeight(Vector3 position)
	{
		foreach(VillageHouse house in houses)
		{
			if(position.X>=house.Bounds.X && position.X<house.Bounds.Z && position.Z>=house.Bounds.Y && position.Z<house.Bounds.W)return .04f;
		}
		return 0;
	}

	private void ReadHouses(JsonElement root)
	{
		DestroyHouses();
		if(root.TryGetProperty("buildings",out JsonElement buildings))foreach(JsonElement building in buildings.EnumerateArray())
		{
			if(!building.TryGetProperty("enterable",out JsonElement enterable) || !enterable.GetBoolean())continue;
			VillageHouse house=new(){Id=Integer(building,"id"),Bounds=new(Number(building,"minX"),Number(building,"minZ"),Number(building,"maxX"),Number(building,"maxZ"))};
			if(house.Bounds.Z<=house.Bounds.X || house.Bounds.W<=house.Bounds.Y)throw new JsonException("Invalid enterable house bounds.");
			houses.Add(house);
			DiscoverHouseRoof(house);
		}
		if(root.TryGetProperty("residents",out JsonElement configured))
		{
			if(configured.ValueKind!=JsonValueKind.Array || configured.GetArrayLength()>64)throw new JsonException("Invalid village residents.");
			foreach(JsonElement resident in configured.EnumerateArray())
			{
				int id=Integer(resident,"id");
				if(id<=0 || id==guideId || id==slimeId || residents.ContainsKey(id))throw new JsonException("Invalid resident identity.");
				Vector3 position=Position(resident);position.Y+=HouseFloorHeight(position);
				Actor actor=Spawn("GuideAnimated",position,Text(resident,"name"));
				residents.Add(id,actor);
				actor.Hp=actor.MaxHp=100;
				ReadActorAppearance(actor,resident,false);
				ApplyActorAppearance(actor,false);
			}
		}
		ResidentCount=residents.Count;
	}

	private static void DiscoverHouseRoof(VillageHouse house)
	{
		house.Root=Scene.Find("House_"+house.Id);
		if(!World.IsValid(house.Root))return;
		house.Roofs.Clear();
		void Visit(Entity entity,bool roof)
		{
			roof=roof || entity.Name.StartsWith("Roof_",StringComparison.Ordinal);
			if(roof)house.Roofs.Add(entity);
			for(int index=0;index<entity.ChildCount;index++)Visit(entity.GetChild(index),roof);
		}
		Visit(house.Root,false);
		foreach(Entity roof in house.Roofs)MeshRenderer.SetVisible(roof,!house.Hidden);
	}

	private void UpdateHouses(float deltaTime,float simulationDeltaTime)
	{
		houseDiscoveryRetry-=MathF.Max(0,deltaTime);
		bool retry=houseDiscoveryRetry<=0;
		if(retry)houseDiscoveryRetry=1;
		Actor? local=null;
		bool hasLocal=Connected && actors.TryGetValue(PlayerId,out local);
		Vector3 position=hasLocal ? local!.Entity.Position : default;
		InsideHouseId=HiddenRoofCount=0;
		foreach(VillageHouse house in houses)
		{
			if(retry && (house.Roofs.Count==0 || !World.IsValid(house.Root)))DiscoverHouseRoof(house);
			bool hide=hasLocal && position.X>=house.Bounds.X && position.X<house.Bounds.Z && position.Z>=house.Bounds.Y && position.Z<house.Bounds.W;
			if(hide){InsideHouseId=house.Id;HiddenRoofCount+=house.Roofs.Count;}
			if(house.Hidden==hide)continue;
			house.Hidden=hide;
			foreach(Entity roof in house.Roofs)if(World.IsValid(roof))MeshRenderer.SetVisible(roof,!hide);
		}
		foreach(Actor resident in residents.Values)if(World.IsValid(resident.Entity))UpdateAnimation(resident,deltaTime,Vector3.Zero,false,simulationDeltaTime);
	}

	private void UpdateResidentLabels()
	{
		foreach(var pair in residents)pair.Value.Label.Track(pair.Value.Target+new Vector3(0,2.3f,0),Connected && WorldLabelsVisible && hoverTarget==pair.Key ? pair.Value.Name+" / Talk" : "");
	}
	private void PickResidents(Action<Vector3,int,string,string,float> candidate)
	{
		foreach(var pair in residents)candidate(pair.Value.Target+Vector3.UnitY,pair.Key,"talk","Talk to "+pair.Value.Name,35);
	}
	private bool TryResident(int id,[NotNullWhen(true)] out Actor? resident)=>residents.TryGetValue(id,out resident);
	private Vector3? ResidentDestination(int id)=>residents.TryGetValue(id,out Actor? resident) ? resident.Target : null;

	private void ResetHouses()
	{
		InsideHouseId=HiddenRoofCount=0;
		foreach(VillageHouse house in houses)
		{
			house.Hidden=false;
			foreach(Entity roof in house.Roofs)if(World.IsValid(roof))MeshRenderer.SetVisible(roof,true);
		}
		foreach(Actor resident in residents.Values)resident.Label.Track(resident.Target,"");
	}
	private void DestroyHouses()
	{
		ResetHouses();
		foreach(Actor resident in residents.Values){resident.Label.Destroy();DestroyOwned(resident.Entity);}
		residents.Clear();houses.Clear();ResidentCount=0;houseDiscoveryRetry=0;
	}
}
