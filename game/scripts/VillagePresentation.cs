using System;
using System.Numerics;

public static class VillagePresentation
{
	public static Vector4 MapRect(float width,float height)
	{
		return HudLayout.Calculate(width,height).Map;
	}
	public static Vector2 MapPoint(Vector2 point,Vector2 min,Vector2 max,Vector4 rect)
	{
		Vector2 t=Vector2.Clamp((point-min)/(max-min),Vector2.Zero,Vector2.One);
		return new(rect.X+8+t.X*(rect.Z-16),rect.Y+20+(1-t.Y)*(rect.W-28));
	}
	public static VillageHudLayout Layout(float width,float height)
	{
		HudLayout layout=HudLayout.Calculate(width,height);
		return new(layout.Compact,layout.Region,layout.Sidebar,layout.Bottom,layout.Control(0),layout.Control(1),layout.Control(2),layout.Control(3));
	}
	public static bool IsLeaf(string name) => name.StartsWith("WillowTree leaf",StringComparison.Ordinal);
	public static bool HideCanopy(Vector3 camera,Vector3 player,Vector3 tree,bool alreadyHidden=false)
	{
		// Reveal only canopy meshes. Trunk visibility and collision stay unchanged.
		float near=alreadyHidden ? 3.5f : 3.2f;
		if(new Vector2(player.X-tree.X,player.Z-tree.Z).LengthSquared()<near*near) return true;
		Vector3 head=player+Vector3.UnitY*1.4f,center=tree+Vector3.UnitY*3.3f,ray=camera-head;
		if(ray.LengthSquared()<.001f) return false;
		float t=Math.Clamp(Vector3.Dot(center-head,ray)/ray.LengthSquared(),0,1);
		float radius=alreadyHidden ? 3.1f : 2.8f;
		return t>0 && Vector3.DistanceSquared(head+ray*t,center)<radius*radius;
	}
}
