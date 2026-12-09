using System;
using System.Numerics;

// Ember forge palette (docs/ui/ember-forge/ember-forge-tokens.md) and the pure skin geometry.
public static class HudTheme
{
	private static Vector4 Rgb(int value,float alpha=1)=>new(((value>>16)&255)/255f,((value>>8)&255)/255f,(value&255)/255f,alpha);
	public static readonly Vector4 Outer=Rgb(0x0d0c0b),Body=Rgb(0x2d2826),Inset=Rgb(0x12100f),Trim=Rgb(0x463f3c),SlotEdge=Rgb(0x554c48),Accent=Rgb(0xfa8c42),Text=Rgb(0xe9e3dc),Muted=Rgb(0xc3b3a0),Health=Rgb(0x9fd36b),Error=Rgb(0xe0675a),Hover=Rgb(0x3a3431),Pressed=Rgb(0x151312),Primary=Rgb(0x5a3e2c),Highlight=Rgb(0xffffff,.16f);
	public static readonly Vector4 PanelTop=Rgb(0x423c39),PanelBottom=Rgb(0x231f1e),Ember=Rgb(0xd55805),Selected=Rgb(0x4e382a),Gold=Rgb(0xf2c86a),Mana=Rgb(0x9ccaf0),Danger=Rgb(0x4a2a26),DangerEdge=Rgb(0x7a3a33),DangerText=Rgb(0xf0a99f),Tile=Rgb(0x1c1918),TileEdge=Rgb(0x2b2624);
	// RsBag slot wells and the coin count (#24282b to #17191b, #f2e27a in the tokens table)
	public static readonly Vector4 WellCentre=Rgb(0x231f1e),WellEdge=Rgb(0x161413),CoinGold=Rgb(0xf2e27a);
	// RsHud right-click menu in Ember: body #1b1e20, header band #2c3034 to #1f2225, rows #e8e3d8, target names #f2b36b
	public static readonly Vector4 MenuBody=Rgb(0x1a1716),MenuHeaderTop=Rgb(0x2b2624),MenuHeaderBottom=Rgb(0x1e1b1a),MenuText=Rgb(0xe7e0d9),ItemOrange=Rgb(0xf2ca6b);
	public static readonly Vector4 MenuTint=new(Accent.X,Accent.Y,Accent.Z,.14f),MenuShadow=new(0,0,0,.7f);
	// Active text tab (#f2ecdf in the mockups)
	public static readonly Vector4 TextBright=Rgb(0xede9e4);
	// Grain tints the grey noise tile down to the iron's own value, so it mottles without lightening
	public static readonly Vector4 Grain=new(.36f,.33f,.31f,.22f),PanelShadow=new(0,0,0,.6f),InsetShade=new(0,0,0,.45f);
	public const string HeadingFont="Metamorphous",IronTexture="project://assets/ui/ember/hammered_iron.png";
	// Source Sans 3 at the mockups' 400, 600 and 700 weights (game/assets/fonts/README.txt)
	public const string BodyFont="SourceSans3-Regular",SemiBoldFont="SourceSans3-SemiBold",BoldFont="SourceSans3-Bold";
	// Mockup letter-spacing in em, multiplied by the font size: 0.2em titles, 0.18em group headings, 0.12em stat labels
	public const float TitleTracking=.2f,HeadingTracking=.18f,TagTracking=.16f,TownTracking=.14f,LabelTracking=.12f;
	public const float ButtonFont=15,CompactButtonFont=13;
	// Panel outline stack, drawn inward so a panel never grows past its hit rectangle:
	// 1 unit dark ring, 2 unit iron band, then the body with its own 1 unit dark stroke
	public const float OuterRing=1,IronBand=3,BodyInset=4,StudSize=7,StudMinWidth=120,StudMinHeight=80;

	// Clamped per axis so a tiny rectangle collapses onto its centre instead of sliding out of itself
	public static Vector4 Shrink(Vector4 rect,float amount)
	{
		float x=MathF.Min(amount,MathF.Max(0,rect.Z)/2),y=MathF.Min(amount,MathF.Max(0,rect.W)/2);
		return new(rect.X+x,rect.Y+y,MathF.Max(0,rect.Z-x*2),MathF.Max(0,rect.W-y*2));
	}
	public static Vector4 PanelTrim(Vector4 rect)=>Shrink(rect,OuterRing);
	public static Vector4 PanelBody(Vector4 rect)=>Shrink(rect,IronBand);
	public static Vector4 PanelGrain(Vector4 rect)=>Shrink(rect,BodyInset);
	public static Vector4 PanelHighlight(Vector4 rect)
	{
		Vector4 grain=PanelGrain(rect);float side=MathF.Min(2,grain.Z/2);
		return new(grain.X+side,grain.Y,grain.Z-side*2,MathF.Min(1,grain.W));
	}
	public static bool HasStuds(Vector4 rect)=>rect.Z>=StudMinWidth && rect.W>=StudMinHeight;
	// Rune studs sit on the corners, mostly inside the outer ring
	public static Vector2 StudCenter(Vector4 rect,int corner)=>new(corner is 1 or 2 ? rect.X+rect.Z-BodyInset : rect.X+BodyInset,corner>=2 ? rect.Y+rect.W-BodyInset : rect.Y+BodyInset);
	// RsGear/RsSkills: an 8 unit diamond 5 units outside the box, so its centre sits 1 unit past the corner
	public static Vector2 OuterStudCenter(Vector4 rect,int corner)=>new(corner is 1 or 2 ? rect.X+rect.Z+1 : rect.X-1,corner>=2 ? rect.Y+rect.W+1 : rect.Y-1);
	public static Vector4 ButtonBody(Vector4 rect)=>Shrink(rect,1);
	public static Vector4 ButtonHighlight(Vector4 rect)=>new(rect.X+5,rect.Y+2,MathF.Max(0,rect.Z-10),1);
	public static Vector4 ButtonLabel(Vector4 rect)=>Shrink(rect,3);
	// Regular octagon for tiles and slots: 8 sides, a flat edge at the bottom
	public static readonly Vector4 Octagon=new(8,0,0,0);
	// The engine inscribes the octagon in the box's circle, so its flats sit cos(22.5 deg) inside the box.
	// Growing the box about its centre by the inverse puts the flats on the original edges.
	public static Vector4 OctagonFill(Vector4 box)
	{
		float scale=1/MathF.Cos(MathF.PI/8),w=box.Z*scale,h=box.W*scale;
		return new(box.X-(w-box.Z)/2,box.Y-(h-box.W)/2,w,h);
	}
	public static Vector4 Segment(Vector4 track,int count,int index,float gap=3,float pad=3)
	{
		float width=MathF.Max(0,(track.Z-pad*2-gap*(count-1))/count);
		return new(track.X+pad+index*(width+gap),track.Y+pad,width,MathF.Max(0,track.W-pad*2));
	}
	public static Vector4 ProgressFill(Vector4 track,float fraction)=>new(track.X,track.Y,track.Z*Math.Clamp(float.IsFinite(fraction) ? fraction : 0,0,1),track.W);
	public static float PillRadius(Vector4 rect)=>MathF.Min(rect.Z,rect.W)/2;
}
