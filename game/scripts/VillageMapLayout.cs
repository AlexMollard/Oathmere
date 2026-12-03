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
	// The collapsed map is the forged ring's disc; its square is only the projection frame, the disc is the hit area.
	public Vector4 Viewport=>Expanded ? new(Panel.X+12,Panel.Y+44,Panel.Z-(CompactAtlas ? 24 : MathF.Min(240,Panel.Z*.27f)+28),MathF.Max(30,Panel.W-104)) : new MinimapLayout(Panel,Panel.Z/MinimapLayout.Width).Viewport;
	public Vector4 Information=>CompactAtlas ? new(Panel.X+16,Panel.Y+Panel.W-58,Panel.Z-32,18) : new(Viewport.X+Viewport.Z+16,Panel.Y+52,Panel.X+Panel.Z-Viewport.X-Viewport.Z-32,MathF.Max(30,Panel.W-114));
	public Vector4 Control(int index)
	{
		float gap=6,w=MathF.Min(100,(Panel.Z-54)/6);return new(Panel.X+16+index*(w+gap),Panel.Y+Panel.W-36,w,28);
	}
}

public enum MinimapHit {None,North,Atlas,Run,Title,Disc,Frame}
// Ember forge minimap (RsMinimap, "sockets" gauges): forged ring, round map disc, health and run-energy gems,
// the N and world-map studs and the region plate. Mockup units are its 236x204 box, scaled uniformly per HUD tier.
public readonly record struct MinimapLayout(Vector4 Box,float Scale)
{
	public const float Width=236,Height=204,RingRadius=92,DiscRadius=79,GemRadius=19,PlateWidth=104,PlateHeight=18;
	public static float ScaleFor(bool compact,bool tiny)=>tiny ? .4f : compact ? .75f : 1;
	// Gems keep a usable round hit and readable number on the tiny ring; tiny drops their side icons and caption.
	public const float MinimumGemScale=.58f;
	public float GemScale=>MathF.Max(Scale,MinimumGemScale);
	public bool GemCaptions=>Scale>=MinimumGemScale;
	private Vector4 Gem(float x,float y,float radius)
	{
		Vector2 c=Point(x,y);float r=radius*GemScale;return new(c.X-r,c.Y-r,r*2,r*2);
	}
	public static MinimapLayout For(HudLayout hud)=>new(hud.Map,hud.MinimapScale);
	public Vector2 Point(float x,float y)=>new(Box.X+x*Scale,Box.Y+y*Scale);
	public Vector4 Unit(float x,float y,float width,float height)=>new(Box.X+x*Scale,Box.Y+y*Scale,width*Scale,height*Scale);
	public Vector4 Round(float x,float y,float radius)=>Unit(x-radius,y-radius,radius*2,radius*2);
	public Vector2 Center=>Point(144,92);
	public float Ring=>RingRadius*Scale;
	public float Disc=>DiscRadius*Scale;
	public Vector4 Viewport=>Round(144,92,DiscRadius);
	public Vector4 NorthStud=>Unit(130,-6,28,28);
	public Vector4 AtlasStud=>Unit(196,144,30,30);
	public Vector4 HealthGem=>Gem(62.8f,48.8f,GemRadius);
	public Vector4 RunGem=>Gem(62.8f,135.2f,GemRadius);
	// The mockup's 40 unit round button over the run gem
	public Vector4 RunButton=>Gem(62.8f,135.2f,20);
	public Vector4 HealthIcon=>Unit(18,42,14,14);
	public Vector4 RunIcon=>Unit(18,128,14,14);
	public Vector4 RunLabel=>Unit(4,146,40,11);
	// Centred under the ring; long region names widen it up to the ring's own width.
	public Vector4 Plate(float textWidth)
	{
		float width=Math.Clamp(float.IsFinite(textWidth) ? textWidth+20*Scale : 0,PlateWidth*Scale,RingRadius*2*Scale);
		return new(Center.X-width/2,Box.Y+186*Scale,width,PlateHeight*Scale);
	}
	// Drawn area: ring, both gems, both studs and the plate (overlaps counted twice); the box corners stay transparent.
	public float OpaqueArea {get {float g=GemRadius*GemScale,n=14*Scale,a=15*Scale;return MathF.PI*(Ring*Ring+2*g*g+n*n+a*a)+PlateWidth*PlateHeight*Scale*Scale;}}
	public static bool InCircle(Vector4 rect,Vector2 point)=>rect.Z>0 && Vector2.DistanceSquared(point,new(rect.X+rect.Z/2,rect.Y+rect.W/2))<=rect.Z*rect.Z/4;
	public bool InDisc(Vector2 point)=>float.IsFinite(point.X) && float.IsFinite(point.Y) && Vector2.DistanceSquared(point,Center)<Disc*Disc;
	// Buttons first, then the disc; the rest of the box is the frame, which swallows the click without acting on it.
	public MinimapHit Hit(Vector2 point,Vector4 plate)
	{
		if(!float.IsFinite(point.X) || !float.IsFinite(point.Y))return MinimapHit.None;
		if(InCircle(NorthStud,point))return MinimapHit.North;
		if(InCircle(AtlasStud,point))return MinimapHit.Atlas;
		if(InCircle(RunButton,point))return MinimapHit.Run;
		if(point.X>=plate.X && point.X<=plate.X+plate.Z && point.Y>=plate.Y && point.Y<=plate.Y+plate.W)return MinimapHit.Title;
		if(InDisc(point))return MinimapHit.Disc;
		return point.X>=Box.X && point.X<=Box.X+Box.Z && point.Y>=Box.Y && point.Y<=Box.Y+Box.W ? MinimapHit.Frame : MinimapHit.None;
	}
	// Ring ticks every 15 degrees (clockwise from east), skipping the E/S/W letters and the N stud; the diagonals are long.
	public static bool Tick(int degrees,out bool major)
	{
		major=degrees%90==45;return degrees%15==0 && degrees%90!=0;
	}
}
