using System;
using System.Collections.Generic;
using AetherCore;

// Restore the previous frame before animation/appearance updates, then apply the
// portrait mask after those updates. Simulation and cached avatar rules keep running.
public sealed class AvatarPortraitVisibility
{
	private static readonly IReadOnlyDictionary<string,string> BaseOutfit=new Dictionary<string,string>();
	private readonly List<Entity> hidden=new();
	public static IReadOnlyDictionary<string,string> Equipment(bool preview,IReadOnlyDictionary<string,string> equipment)=>preview ? BaseOutfit : equipment;
	public void Restore()
	{
		foreach(Entity entity in hidden)if(World.IsValid(entity))MeshRenderer.SetVisible(entity,true);
		hidden.Clear();
	}
	public void Hide(Entity root,bool toolsOnly=false)
	{
		void Visit(Entity entity,bool hide)
		{
			if(!World.IsValid(entity))return;
			hide|=entity.Name.StartsWith("Tool",StringComparison.Ordinal);
			if(hide && MeshRenderer.GetVisible(entity)){hidden.Add(entity);MeshRenderer.SetVisible(entity,false);}
			for(int i=0;i<entity.ChildCount;i++)Visit(entity.GetChild(i),hide);
		}
		Visit(root,!toolsOnly);
	}
}
