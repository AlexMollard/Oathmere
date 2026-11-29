using System;
using System.Numerics;

public readonly record struct VillageMapLayout(Vector4 Panel,Vector4 Drawing,bool Expanded)
{
	public static VillageMapLayout Calculate(float width,float height,bool expanded)
	{
		Vector4 panel=HudLayout.Calculate(width,height).Map;
		if(expanded) {float w=MathF.Min(1400,width-24),h=MathF.Min(900,height-24);panel=new((width-w)/2,(height-h)/2,w,h);}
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
	public bool CompactAtlas=>Expanded && Panel.W<400;
	public Vector4 Viewport=>Expanded ? new(Panel.X+12,Panel.Y+44,Panel.Z-(CompactAtlas ? 24 : MathF.Min(240,Panel.Z*.27f)+28),MathF.Max(30,Panel.W-104)) : new(Panel.X+6,Panel.Y+20,Panel.Z-12,Panel.W-26);
	public Vector4 Information=>CompactAtlas ? new(Panel.X+16,Panel.Y+Panel.W-58,Panel.Z-32,18) : new(Viewport.X+Viewport.Z+16,Panel.Y+52,Panel.X+Panel.Z-Viewport.X-Viewport.Z-32,MathF.Max(30,Panel.W-114));
	public Vector4 Control(int index)
	{
		float gap=6,w=MathF.Min(100,(Panel.Z-54)/6);return new(Panel.X+16+index*(w+gap),Panel.Y+Panel.W-36,w,28);
	}
}
