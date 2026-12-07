using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	private sealed class HouseWall
	{
		public Entity Entity;
		public Vector2 Normal;
		public bool Hidden;
	}
	private sealed class VillageHouse
	{
		public int Id;
		public Vector4 Bounds;
		public Entity Root;
		public bool Hidden;
		public readonly List<Entity> Roofs=new();
		public readonly List<HouseWall> Walls=new();
	}
	private const float RoofHysteresis=.3f;
	private readonly List<VillageHouse> houses=new();
	private HouseFloorOffsetQuery houseFloors=new(ReadOnlySpan<Vector4>.Empty);
	private readonly Dictionary<int,Actor> residents=new();
	private readonly HashSet<int> observedResidents=new();
	public int ResidentMovingCount,ResidentWorkingCount;
	public string ResidentMotionSummary="";
	private float houseDiscoveryRetry;
	public int InsideHouseId,HiddenRoofCount,ResidentCount;
	private float HouseFloorHeight(Vector3 position)
	{
		return houseFloors.Sample(position.X,position.Z);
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
		Vector4[] floorBounds=new Vector4[houses.Count];
		for(int index=0;index<houses.Count;index++)floorBounds[index]=houses[index].Bounds;
		houseFloors=new(floorBounds);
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
		house.Walls.Clear();
		void Visit(Entity entity,bool roof)
		{
			roof=roof || entity.Name.StartsWith("Roof_",StringComparison.Ordinal);
			if(roof)house.Roofs.Add(entity);
			if(house.Id==303)
			{
				Vector2 normal=entity.Name.StartsWith("Cutaway_West_",StringComparison.Ordinal) ? new(-1,0) :
					entity.Name.StartsWith("Cutaway_East_",StringComparison.Ordinal) ? new(1,0) :
					entity.Name.StartsWith("Cutaway_North_",StringComparison.Ordinal) ? new(0,-1) :
					entity.Name.StartsWith("Cutaway_South_",StringComparison.Ordinal) ? new(0,1) : default;
				if(normal!=Vector2.Zero)house.Walls.Add(new(){Entity=entity,Normal=normal});
			}
			for(int index=0;index<entity.ChildCount;index++)Visit(entity.GetChild(index),roof);
		}
		Visit(house.Root,false);
		foreach(Entity roof in house.Roofs)MeshRenderer.SetVisible(roof,!house.Hidden);
	}

	private void UpdateHouseCutaways()
	{
		foreach(VillageHouse house in houses)
		{
			Vector2 toward=new(CameraX-(house.Bounds.X+house.Bounds.Z)/2,CameraZ-(house.Bounds.Y+house.Bounds.W)/2);
			if(toward.LengthSquared()>.0001f)toward=Vector2.Normalize(toward);
			foreach(HouseWall wall in house.Walls)
			{
				// A two-degree dead band keeps an edge-on wall stable during tiny
				// orbit changes, while a deliberate opposite orbit restores it.
				float facing=Vector2.Dot(toward,wall.Normal);
				bool hide=house.Hidden && float.IsFinite(facing) && facing>(wall.Hidden ? -.035f : .035f);
				if(hide==wall.Hidden)continue;
				wall.Hidden=hide;
				if(World.IsValid(wall.Entity))MeshRenderer.SetVisible(wall.Entity,!hide);
			}
		}
	}

	private bool TryWorkshopWallPick(Vector3 origin,Vector3 direction,out float distance)
	{
		distance=float.PositiveInfinity;
		foreach(VillageHouse house in houses)
		{
			if(house.Id!=303 || !house.Hidden)continue;
			float cx=(house.Bounds.X+house.Bounds.Z)/2,cz=(house.Bounds.Y+house.Bounds.W)/2;
			float nearest=float.PositiveInfinity;
			void Band(Vector2 normal,float x0,float x1,float z0,float z1,float bottom=0)
			{
				bool hidden=false;
				foreach(HouseWall wall in house.Walls)if(wall.Normal==normal){hidden=wall.Hidden;break;}
				float top=hidden ? .75f : 2.60f;
				if(top<=bottom)return;
				if(WorldInteractionMath.TryBounds(origin,direction,new(cx+x0,bottom,cz+z0),new(cx+x1,top,cz+z1),out float hit))nearest=MathF.Min(nearest,hit);
			}
			Band(new(0,-1),-3,3,-3,-2.76f);Band(new(0,1),-3,3,2.76f,3);
			Band(new(1,0),2.76f,3,-2.76f,2.76f);
			// Authored west doorway stays open; the lintel belongs to its wall.
			Band(new(-1,0),-3,-2.76f,-3,-.70f);Band(new(-1,0),-3,-2.76f,.70f,3);
			Band(new(-1,0),-3,-2.76f,-.70f,.70f,2.10f);
			distance=nearest;return float.IsFinite(distance);
		}
		return false;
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
			// Grow the bounds while hidden so walking along a doorway line doesn't flicker the roof
			float margin=house.Hidden ? RoofHysteresis : 0;
			bool hide=hasLocal && position.X>=house.Bounds.X-margin && position.X<house.Bounds.Z+margin && position.Z>=house.Bounds.Y-margin && position.Z<house.Bounds.W+margin;
			if(hide){InsideHouseId=house.Id;HiddenRoofCount+=house.Roofs.Count;}
			if(house.Hidden==hide)continue;
			house.Hidden=hide;
			foreach(Entity roof in house.Roofs)if(World.IsValid(roof))MeshRenderer.SetVisible(roof,!hide);
		}
		ResidentMovingCount=ResidentWorkingCount=0;List<string> motion=new();
		foreach(var pair in residents)if(World.IsValid(pair.Value.Entity))
		{
			Actor resident=pair.Value;Vector3 velocity=Vector3.Zero;
			// Actions arrive ahead of the delayed positions, apply each when playback reaches it so a departing resident doesn't flash Idle
			while(resident.PendingActions.TryPeek(out var pending) && pending.Tick<=presentationTime.Tick){resident.PendingActions.Dequeue();resident.Motion.ObserveSnapshot(pending.Tick,100,pending.Action);}
			if(Connected && observedResidents.Contains(pair.Key))
			{
				var sampled=resident.Positions.Sample(presentationTime.Tick);Vector3 grounded=sampled.Position;
				grounded.Y=terrainSurface.Height(grounded.X,grounded.Z)+HouseFloorHeight(grounded);resident.Entity.Position=grounded;velocity=sampled.Velocity;
			}
			UpdateAnimation(resident,deltaTime,velocity,false,simulationDeltaTime);
			if(resident.Motion.Pose is CharacterPose.Walk or CharacterPose.Run)ResidentMovingCount++;
			if(resident.Motion.Pose is CharacterPose.Work or CharacterPose.Hammer or CharacterPose.Chop or CharacterPose.Mine)ResidentWorkingCount++;
			motion.Add(pair.Key+":"+resident.Entity.Position.X.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+","+resident.Entity.Position.Z.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+":"+resident.Motion.Pose);
		}
		ResidentMotionSummary=string.Join("|",motion);
	}
	private void ReadResidentSnapshot(JsonElement root,int tick)
	{
		if(!root.TryGetProperty("residents",out var snapshot))return;
		observedResidents.Clear();
		foreach(var value in snapshot.EnumerateArray())
		{
			int id=Integer(value,"id");if(!residents.TryGetValue(id,out Actor? actor))throw new JsonException("Unknown resident snapshot");
			Vector3 position=Position(value);if(actor.Target!=position)minimapLayoutWidth=0;
			actor.Target=position;actor.Positions.Observe(tick,actor.Target);actor.Action=Text(value,"action");actor.NpcWorkKind=value.TryGetProperty("kind",out var kind) ? kind.GetString() ?? "" : "";
			if(actor.PendingActions.Count>=32)actor.PendingActions.Dequeue();
			actor.PendingActions.Enqueue((tick,actor.Action));observedResidents.Add(id);
			foreach(MapLocation location in mapLocations)if(location.Target==id)location.Position=new(actor.Target.X,actor.Target.Z);
			if(residentMapFeatures.TryGetValue(id,out int index))minimapFeatures[index].Point=new(actor.Target.X,actor.Target.Z);
		}
	}

	private void UpdateResidentLabels()
	{
		foreach(var pair in residents)pair.Value.Label.Track(pair.Value.Entity.Position+new Vector3(0,2.3f,0),Connected && WorldLabelsVisible && hoverTarget==pair.Key ? pair.Value.Name+" / Talk" : "");
	}
	private void PickResidents(Action<Vector3,int,string,string,float,Vector3> candidate)
	{
		foreach(var pair in residents)candidate(pair.Value.Entity.Position+Vector3.UnitY,pair.Key,"talk","Talk to "+pair.Value.Name,35,HumanBody);
	}
	private bool TryResident(int id,[NotNullWhen(true)] out Actor? resident)=>residents.TryGetValue(id,out resident);
	private Vector3? ResidentDestination(int id)=>residents.TryGetValue(id,out Actor? resident) ? resident.Target : null;

	private void ResetHouses()
	{
		ResetStories();observedResidents.Clear();foreach(Actor resident in residents.Values){resident.Positions.Reset();resident.Motion.Reset();resident.PendingActions.Clear();}
		InsideHouseId=HiddenRoofCount=0;
		foreach(VillageHouse house in houses)
		{
			house.Hidden=false;
			foreach(Entity roof in house.Roofs)if(World.IsValid(roof))MeshRenderer.SetVisible(roof,true);
			foreach(HouseWall wall in house.Walls){wall.Hidden=false;if(World.IsValid(wall.Entity))MeshRenderer.SetVisible(wall.Entity,true);}
		}
		foreach(Actor resident in residents.Values)resident.Label.Track(resident.Target,"");
	}
	private void DestroyHouses()
	{
		houseFloors=new(ReadOnlySpan<Vector4>.Empty);
		ResetHouses();
		foreach(Actor resident in residents.Values){resident.Label.Destroy();DestroyOwned(resident.Entity);}
		residents.Clear();houses.Clear();ResidentCount=0;houseDiscoveryRetry=0;
	}
}
