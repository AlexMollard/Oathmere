using System;
using System.Numerics;

public readonly record struct VillageMapLayout(Vector4 Panel,Vector4 Drawing,bool Expanded)
{
	public static VillageMapLayout Calculate(float width,float height,bool expanded)
	{
		Vector4 panel=HudLayout.Calculate(width,height).Map;
		if(expanded) {float w=MathF.Min(620,width-24),h=MathF.Min(500,height-24);panel=new((width-w)/2,(height-h)/2,w,h);}
		return new(panel,new(panel.X,panel.Y,panel.Z-(expanded ? MathF.Min(150,panel.Z*.3f) : 0),panel.W-(expanded ? 40 : 0)),expanded);
	}
	public bool TryWorldPoint(Vector2 pixel,Vector2 min,Vector2 max,out Vector2 world)
	{
		world=default;Vector4 r=Drawing;
		if(pixel.X<r.X+8 || pixel.X>r.X+r.Z-8 || pixel.Y<r.Y+20 || pixel.Y>r.Y+r.W-8 || r.Z<=16 || r.W<=28) return false;
		Vector2 t=new((pixel.X-r.X-8)/(r.Z-16),1-(pixel.Y-r.Y-20)/(r.W-28));
		world=min+t*(max-min);return true;
	}
	public Vector4 Label(Vector2 pixel)
	{
		Vector4 r=Drawing;float width=MathF.Min(16,r.Z-16),height=MathF.Min(16,r.W-28);
		return new(Math.Clamp(pixel.X+6,r.X+8,r.X+r.Z-8-width),Math.Clamp(pixel.Y-15,r.Y+20,r.Y+r.W-8-height),width,height);
	}
}
