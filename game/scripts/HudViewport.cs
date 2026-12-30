using System;
using System.Numerics;

public readonly record struct HudViewport(Vector2 ScreenSize,float Scale)
{
	// The canvas a 16:9 screen gets. Raise it to make the whole HUD smaller; it never shrinks below the display scale.
	public static readonly Vector2 Reference=new(1472,828);
	public Vector2 Size=>ScreenSize/Scale;
	public static HudViewport FromScreen(Vector2 screen,float displayScale=1)
	{
		if(!float.IsFinite(screen.X) || !float.IsFinite(screen.Y) || screen.X<=0 || screen.Y<=0)screen=new(1280,720);
		if(!float.IsFinite(displayScale) || displayScale<=0)displayScale=1;
		return new(screen,MathF.Max(displayScale,MathF.Min(screen.X/Reference.X,screen.Y/Reference.Y)));
	}
	public Vector2 ScreenToCanvas(Vector2 point)=>point/Scale;
	public Vector2 CanvasToScreen(Vector2 point)=>point*Scale;
	public Vector4 ScreenToCanvas(Vector4 rect)=>rect/Scale;
	public Vector4 CanvasToScreen(Vector4 rect)=>rect*Scale;
	public bool SamePhysicalSize(HudViewport other)=>Vector2.DistanceSquared(ScreenSize,other.ScreenSize)<.01f;
	public bool SameLayout(HudViewport other)=>SamePhysicalSize(other) && MathF.Abs(Scale-other.Scale)<.00001f;
}
