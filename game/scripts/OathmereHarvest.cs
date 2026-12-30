using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	private sealed class HarvestPart
	{
		public readonly Entity Entity;
		public readonly Vector3 Position,Scale,Euler;
		public readonly bool AuthoredVisible;
		public bool Visible,Transformed;
		public HarvestPart(Entity entity)
		{
			Entity=entity;Position=entity.Position;Scale=entity.Scale;Euler=entity.EulerDegrees;
			Visible=AuthoredVisible=MeshRenderer.GetVisible(entity);
		}
		public void Show(bool show,bool respectAuthored=true)
		{
			bool visible=show && (!respectAuthored || AuthoredVisible);
			if(visible==Visible)return;
			MeshRenderer.SetVisible(Entity,visible);Visible=visible;
		}
		public void Stump(bool depleted,float ground)
		{
			if(Transformed==depleted)return;
			Vector3 position=Position,scale=Scale;
			if(depleted){position.Y=ground+(Position.Y-ground)*.18f;scale*=new Vector3(.45f,.18f,.45f);}
			Entity.SetTransform(position,Euler,scale);Transformed=depleted;
		}
	}
	public int WoodlandCanopyCount,HiddenWoodlandCanopies;
	public int VisibleTrunksUnderHiddenCanopies,VisibleHiddenWoodlandCanopies,DepletedTreeCount;
	public string FirstHiddenWoodlandCanopy="";
	private static float HarvestNumber(JsonElement value,string name,float fallback)
		=>value.TryGetProperty(name,out var number) ? number.GetSingle() : fallback;
	private void BindResourceVisual(Resource resource,JsonElement definition)
	{
		resource.Visual=definition.TryGetProperty("visual",out var visual) ? visual.GetString() ?? "" : "";
		bool tree=resource.Kind=="tree";
		resource.PickHalfX=HarvestNumber(definition,"pickHalfX",tree?1.5f:.9f);
		resource.PickHalfZ=HarvestNumber(definition,"pickHalfZ",tree?1.5f:.9f);
		resource.PickRadius=HarvestNumber(definition,"pickRadius",tree?2.2f:1.2f);
		resource.PickHeight=HarvestNumber(definition,"pickHeight",tree?5.8f:1.5f);
		resource.TrunkHeight=HarvestNumber(definition,"pickTrunkHeight",tree?2:1.5f);
		resource.TrunkHalfX=HarvestNumber(definition,"pickTrunkHalfX",.55f);
		resource.TrunkHalfZ=HarvestNumber(definition,"pickTrunkHalfZ",.55f);
		bool harvest=definition.TryGetProperty("harvestTree",out var promoted) && promoted.GetBoolean();
		resource.GatherReach=harvest ? MathF.Max(1.6f,HarvestNumber(definition,"collisionRadius",.45f)+.37f) : resource.Kind=="fish" ? 2.4f : 1.8f;
		if(resource.Visual=="woodland")
		{
			resource.VisualName="Canopy_"+resource.Id;
			resource.Entity=Scene.Find("Trunk_"+resource.Id);
			Entity canopy=Scene.Find(resource.VisualName);
			if(!resource.Entity.IsValid || !canopy.IsValid)throw new InvalidOperationException("Missing authored woodland tree "+resource.Id);
			resource.Trunks.Add(new(resource.Entity));resource.Leaves.Add(new(canopy));
			bool missingLevel=false;
			for(int level=1;level<=2;level++)
			{
				string suffix="_LOD"+level;
				Entity distantTrunk=Scene.Find("Trunk_"+resource.Id+suffix),distantCanopy=Scene.Find(resource.VisualName+suffix);
				if(!distantTrunk.IsValid && !distantCanopy.IsValid){missingLevel=true;continue;}
				if(missingLevel || !distantTrunk.IsValid || !distantCanopy.IsValid)throw new InvalidOperationException("Incomplete authored woodland LOD "+resource.Id+suffix);
				resource.Trunks.Add(new(distantTrunk));resource.Leaves.Add(new(distantCanopy));
			}
			Entity stump=Scene.Find("Stump_"+resource.Id);
			if(stump.IsValid){resource.StumpVisual=new(stump);resource.StumpVisual.Show(false,false);}
		}
		else if(resource.Visual=="village_oak")
		{
			resource.VisualName=Text(definition,"entityName");resource.Entity=Scene.Find(resource.VisualName);
			if(!resource.Entity.IsValid)throw new InvalidOperationException("Missing authored village oak "+resource.Id);
			DiscoverHarvestParts(resource,resource.Entity);
			if(resource.Trunks.Count==0 || resource.Leaves.Count==0)throw new InvalidOperationException("Incomplete authored village oak "+resource.Id);
		}
		else if(resource.Visual.Length==0)
		{
			resource.Entity=Scene.Instantiate(definition.TryGetProperty("prefab",out var prefab) ? prefab.GetString() ?? "" : tree ? "WillowTree" : "CopperRock",resource.Position);resource.OwnsVisual=true;
			DiscoverHarvestParts(resource,resource.Entity);
		}
		else throw new InvalidOperationException("Unknown resource visual "+resource.Visual);
	}
	private static void DiscoverHarvestParts(Resource resource,Entity parent)
	{
		int count=parent.ChildCount;
		for(int index=0;index<count;index++)
		{
			Entity child=parent.GetChild(index);string name=child.Name;
			if(name.StartsWith("Canopy_",StringComparison.Ordinal) || VillagePresentation.IsLeaf(name))resource.Leaves.Add(new(child));
			else if(resource.OwnsVisual || name.StartsWith("Trunk_",StringComparison.Ordinal))resource.Trunks.Add(new(child));
			DiscoverHarvestParts(resource,child);
		}
	}
	private static void ApplyResourceState(Resource resource,bool available,int remaining)
	{
		// Availability also goes false offline; only an authoritative snapshot depletes visuals.
		bool depleted=!available;
		if(resource.Depleted!=depleted)
		{
			resource.Depleted=depleted;
			foreach(HarvestPart trunk in resource.Trunks)
			{
				if(resource.StumpVisual!=null || resource.Kind=="fish")trunk.Show(!depleted);
				else trunk.Stump(depleted,resource.Position.Y);
			}
			foreach(HarvestPart leaf in resource.Leaves)leaf.Show(!depleted && !resource.CanopyHidden);
			resource.StumpVisual?.Show(depleted,false);
		}
		resource.Available=available;resource.HasState=true;resource.Remaining=remaining;
	}
	private void UpdateCanopies()
	{
		bool hasPlayer=Connected && actors.TryGetValue(PlayerId,out _);
		Vector3 player=hasPlayer ? actors[PlayerId].Entity.Position : Vector3.Zero;
		Vector3 cameraPosition=new(CameraX,CameraY,CameraZ);
		WoodlandCanopyCount=HiddenWoodlandCanopies=VisibleTrunksUnderHiddenCanopies=VisibleHiddenWoodlandCanopies=DepletedTreeCount=0;FirstHiddenWoodlandCanopy="";
		foreach(Resource resource in resources)
		{
			// Depletion arrives with the tick that ends the gather, apply it when the delayed avatar playback gets there so the tree falls on the last chop
			while(resource.PendingStates.TryPeek(out var pending) && pending.Tick<=presentationTime.Tick){resource.PendingStates.Dequeue();ApplyResourceState(resource,pending.Available,pending.Remaining);}
			if(resource.Leaves.Count==0)continue;
			bool hidden=hasPlayer && VillagePresentation.HideCanopy(cameraPosition,player,resource.Position,resource.CanopyHidden);
			if(hidden!=resource.CanopyHidden)
			{
				resource.CanopyHidden=hidden;
				foreach(HarvestPart leaf in resource.Leaves)leaf.Show(!hidden && !resource.Depleted);
			}
			if(resource.Visual.Length==0)continue;
			WoodlandCanopyCount++;
			if(resource.Depleted)DepletedTreeCount++;
			if(!hidden)continue;
			HiddenWoodlandCanopies++;if(FirstHiddenWoodlandCanopy.Length==0)FirstHiddenWoodlandCanopy=resource.VisualName;
			bool trunkVisible=false,leafVisible=false;
			foreach(HarvestPart trunk in resource.Trunks)trunkVisible|=trunk.Visible;
			foreach(HarvestPart leaf in resource.Leaves)leafVisible|=leaf.Visible;
			if(trunkVisible)VisibleTrunksUnderHiddenCanopies++;
			if(leafVisible)VisibleHiddenWoodlandCanopies++;
		}
	}
	private void ResetHarvestVisuals()
	{
		foreach(Resource resource in resources)
		{
			if(resource.OwnsVisual){DestroyOwned(resource.Entity);continue;}
			foreach(HarvestPart trunk in resource.Trunks){trunk.Stump(false,resource.Position.Y);trunk.Show(true);}
			foreach(HarvestPart leaf in resource.Leaves)leaf.Show(true);
			if(resource.StumpVisual!=null)resource.StumpVisual.Show(resource.StumpVisual.AuthoredVisible,false);
		}
		WoodlandCanopyCount=HiddenWoodlandCanopies=VisibleTrunksUnderHiddenCanopies=VisibleHiddenWoodlandCanopies=DepletedTreeCount=0;FirstHiddenWoodlandCanopy="";
	}
}
