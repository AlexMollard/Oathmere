using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using AetherCore;

// Work done from the bag, the fires it leaves in the world and the arrows it puts in the air.
public sealed partial class OathmereClient
{
	private sealed class Campfire {public Entity Entity;public Vector3 Position;public int Tier,Seconds;}
	private readonly Dictionary<int,Campfire> fires=new();
	public int FireCount;
	private void ReadFires(JsonElement root)
	{
		HashSet<int> live=new();
		if(root.TryGetProperty("fires",out JsonElement array))foreach(JsonElement value in array.EnumerateArray())
		{
			int id=Integer(value,"id");live.Add(id);
			if(!fires.TryGetValue(id,out Campfire? fire))
			{
				Vector3 place=Position(value);place.Y=terrainSurface.Height(place.X,place.Z);
				fires[id]=fire=new(){Position=place,Tier=Integer(value,"tier"),Entity=Scene.Instantiate("Campfire")};
				fire.Entity.Position=place;fire.Entity.EulerDegrees=new(0,id*67%360,0);
			}
			fire.Seconds=Integer(value,"seconds");
		}
		foreach(int id in new List<int>(fires.Keys))if(!live.Contains(id)){fires[id].Entity.Destroy();fires.Remove(id);}
		FireCount=fires.Count;
	}
	private void ClearFires(){foreach(Campfire fire in fires.Values)fire.Entity.Destroy();fires.Clear();FireCount=0;}
	private bool HasBagRecipe(string item){foreach(StationRecipe recipe in stationRecipeCatalog)if(recipe.Target==0 && recipe.Involves(item))return true;return false;}
	// Two things from the bag: tinder on logs lights them at once, anything with a choice or a quantity opens the window.
	private bool TryCombine(string first,string second)
	{
		List<StationRecipe> matches=new();
		foreach(StationRecipe recipe in stationRecipeCatalog)if(recipe.Target==0 && recipe.Involves(first) && recipe.Involves(second))matches.Add(recipe);
		if(matches.Count==0)return false;
		if(matches.Count==1 && matches[0].FireSeconds>0)
		{
			string blocked=StationRecipeUiLogic.Blocked(matches[0],inventory,StationRecipeLevel(matches[0]),AdventureStage,ItemIcon);
			if(blocked.Length>0)commandNotice.Show(blocked);else SendWorkCommand(0,matches[0].Id);
			return true;
		}
		return TryOpenStationRecipes(0,first,second);
	}
	private const double ArrowRelease=16.4;
	// The arrow leaves the string at the draw's release and lands on the server's impact tick.
	private void UpdateArrow(Actor actor,MeleeCycle shot,double tick,bool shooting)
	{
		Actor? victim=shooting ? CombatActor(shot.Target) : null;
		double start=shot.StartTick+(shot.ImpactTick-shot.StartTick)*ArrowRelease/20,flight=(tick-start)/(shot.ImpactTick-start);
		if(victim==null || !victim.Entity.IsValid || flight is not (>=0 and <1)){if(actor.Arrow.IsValid)actor.Arrow.SetActive(false);return;}
		if(!actor.Arrow.IsValid)actor.Arrow=Scene.Instantiate("FlyingArrow");
		Vector3 to=victim.Entity.Position+Vector3.UnitY*.75f,from=actor.Entity.Position+Vector3.UnitY*1.38f,line=to-from;
		if(line.LengthSquared()<.01f)return;
		Vector3 way=Vector3.Normalize(line);from+=way*.7f;
		actor.Arrow.SetActive(true);actor.Arrow.Position=Vector3.Lerp(from,to,(float)flight);
		actor.Arrow.EulerDegrees=new(-MathF.Asin(way.Y)*180/MathF.PI,MathF.Atan2(way.X,way.Z)*180/MathF.PI,0);
	}
}
