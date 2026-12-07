using System;
using System.Numerics;
using System.Text.Json;

public sealed partial class OathmereClient
{
	private readonly record struct WorldPick(int Target,string Command,string Name,float Distance,SceneryInfo? Scenery,float Occlusion=float.NaN)
	{
		// How far along the ray this pick hides actors behind it, by default its own hit
		public float OcclusionDistance=>float.IsNaN(Occlusion) ? Distance : Occlusion;
	}
	private SceneryInfo? hoverScenery;

	private static int ReadSceneryInteractionTarget(JsonElement value,JsonElement root)
	{
		if(!value.TryGetProperty("interactionTarget",out JsonElement alias))return 0;
		if(alias.ValueKind!=JsonValueKind.Number || !alias.TryGetInt32(out int target) || target<=0)
			throw new JsonException("Scenery interactionTarget must be a positive station identity.");
		if(!root.TryGetProperty("stations",out JsonElement catalog) || catalog.ValueKind!=JsonValueKind.Array)
			throw new JsonException("Scenery interactionTarget requires the station catalog.");
		if(!value.TryGetProperty("id",out JsonElement identity) || identity.ValueKind!=JsonValueKind.Number || !identity.TryGetInt32(out int source) || source<=0)
			throw new JsonException("Scenery alias requires a positive source identity.");
		int matches=0;
		foreach(JsonElement station in catalog.EnumerateArray())
		{
			int id=station.GetProperty("id").GetInt32();
			if(id==source && source!=target)throw new JsonException("Station scenery cannot alias another station.");
			if(id!=target)continue;
			string kind=station.GetProperty("kind").GetString() ?? "";
			if(kind is not ("furnace" or "anvil"))throw new JsonException("Scenery interactionTarget must identify a crafting station.");
			matches++;
		}
		if(matches!=1)throw new JsonException("Scenery interactionTarget is missing or ambiguous.");
		return target;
	}

	private Station? WorldStation(int id)
	{
		foreach(Station station in stations)if(station.Id==id)return station;
		return null;
	}

	private bool HasPhysicalStationProxy(int stationId)
	{
		foreach(SceneryInfo prop in scenery)
			if(prop.Id!=stationId && prop.InteractionTarget==stationId)return true;
		return false;
	}

	private bool TrySceneryDistance(SceneryInfo prop,Vector3 origin,Vector3 direction,out float distance)
	{
		distance=0;
		if(prop.Kind=="ground" || resourcesById.ContainsKey(prop.Id))return false;
		if(prop.Kind=="building" && prop.Id==InsideHouseId)
			return prop.Id==303 && TryWorkshopWallPick(origin,direction,out distance);
		float y=prop.BaseY ?? InteractionGroundHeight((prop.Bounds.X+prop.Bounds.Z)/2,(prop.Bounds.Y+prop.Bounds.W)/2);
		float top=prop.Kind=="water" ? y : y+MathF.Max(.02f,prop.Height);
		return WorldInteractionMath.TryBounds(origin,direction,new(prop.Bounds.X,y,prop.Bounds.Y),new(prop.Bounds.Z,top,prop.Bounds.W),out distance);
	}

	private bool TryPickWorldVolume(Vector3 origin,Vector3 direction,out WorldPick picked)
	{
		WorldPick nearest=default,water=default;float distance=float.PositiveInfinity,waterDistance=float.PositiveInfinity;
		void Take(WorldPick candidate)
		{
			if(candidate.Distance<distance || candidate.Distance==distance && candidate.Command.Length==0 && nearest.Command?.Length>0)
			{distance=candidate.Distance;nearest=candidate;}
		}
		foreach(Resource resource in resources)
		{
			bool tree=resource.Kind=="tree",trunkOnly=tree && (resource.Depleted || resource.CanopyHidden);
			float shrink=resource.Depleted ? .45f : 1;
			float halfX=trunkOnly ? MathF.Max(.25f,resource.TrunkHalfX*shrink) : resource.PickHalfX*shrink;
			float halfZ=trunkOnly ? MathF.Max(.25f,resource.TrunkHalfZ*shrink) : resource.PickHalfZ*shrink;
			float height=(trunkOnly ? resource.TrunkHeight : resource.PickHeight)*(resource.Depleted ? .18f : 1);
			if(!WorldInteractionMath.TryBounds(origin,direction,resource.Position-new Vector3(halfX,0,halfZ),resource.Position+new Vector3(halfX,MathF.Max(.1f,height),halfZ),out float hit))continue;
			// The crown box is mostly foliage, so only the trunk inside it hides the residents, players and drops working beside the tree
			float occlusion=hit;
			if(tree && !trunkOnly)
			{
				float trunkX=MathF.Max(.25f,resource.TrunkHalfX),trunkZ=MathF.Max(.25f,resource.TrunkHalfZ);
				occlusion=WorldInteractionMath.TryBounds(origin,direction,resource.Position-new Vector3(trunkX,0,trunkZ),resource.Position+new Vector3(trunkX,resource.TrunkHeight,trunkZ),out float trunkHit) ? trunkHit : float.PositiveInfinity;
			}
			Take(new(resource.Id,resource.Depleted ? "" : "gather",resource.Depleted ? "Regrowing..." : tree ? "Chop "+resource.Name+" / logs" : "Mine copper / ore",hit,null,occlusion));
		}
		foreach(SceneryInfo prop in scenery)
		{
			Station? station=WorldStation(prop.InteractionTarget!=0 ? prop.InteractionTarget : prop.Id);
			// A validated, explicitly authored physical proxy owns this station's
			// visible bounds. The symmetric logical volume is only a fallback.
			if(station!=null && prop.Id==station.Id && HasPhysicalStationProxy(station.Id))continue;
			if(!TrySceneryDistance(prop,origin,direction,out float hit))continue;
			WorldPick candidate=new(station?.Id ?? prop.Id,station!=null ? "interact" : "",station!=null ? AdventureUiLogic.StationAction(station.Id) : prop.Name,hit,prop);
			// Water owns its surface Examine, but cannot hide an opaque target behind it.
			if(prop.Kind=="water")
			{
				if(hit<waterDistance){waterDistance=hit;water=candidate;}
			}
			else Take(candidate);
		}
		picked=float.IsFinite(distance) ? nearest : water;
		return float.IsFinite(distance) || float.IsFinite(waterDistance);
	}
}
