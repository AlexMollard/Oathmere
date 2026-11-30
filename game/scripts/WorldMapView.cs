using System;
using System.Numerics;

public sealed class WorldMapView
{
	public Vector2 Minimum {get;}
	public Vector2 Maximum {get;}
	public Vector2 Center {get;private set;}
	public float Zoom {get;private set;}=1;
	public WorldMapView(Vector2 minimum,Vector2 maximum)
	{
		if(!Finite(minimum) || !Finite(maximum) || maximum.X<=minimum.X || maximum.Y<=minimum.Y)throw new ArgumentException("Invalid map bounds.");
		Minimum=minimum;Maximum=maximum;Center=(minimum+maximum)/2;
	}
	private static bool Finite(Vector2 value)=>float.IsFinite(value.X) && float.IsFinite(value.Y);
	public float Scale(Vector4 rect)=>MathF.Min(MathF.Max(1,rect.Z)/(Maximum.X-Minimum.X),MathF.Max(1,rect.W)/(Maximum.Y-Minimum.Y))*Zoom;
	public Vector2 Pixel(Vector2 world,Vector4 rect)
	{
		Vector2 delta=(world-Center)*Scale(rect);return new(rect.X+rect.Z/2+delta.X,rect.Y+rect.W/2-delta.Y);
	}
	private Vector2 World(Vector2 pixel,Vector4 rect)=>Center+new Vector2(pixel.X-rect.X-rect.Z/2,rect.Y+rect.W/2-pixel.Y)/Scale(rect);
	public bool TryWorld(Vector2 pixel,Vector4 rect,out Vector2 world)
	{
		world=default;if(!Finite(pixel) || rect.Z<=0 || rect.W<=0 || pixel.X<rect.X || pixel.Y<rect.Y || pixel.X>=rect.X+rect.Z || pixel.Y>=rect.Y+rect.W)return false;
		Vector2 value=World(pixel,rect);if(value.X<Minimum.X || value.Y<Minimum.Y || value.X>=Maximum.X || value.Y>=Maximum.Y)return false;
		world=value;return true;
	}
	public void Focus(Vector2 point,Vector4 rect,float? zoom=null)
	{
		if(!Finite(point) || zoom.HasValue && !float.IsFinite(zoom.Value))return;
		if(zoom.HasValue)Zoom=Math.Clamp(zoom.Value,1,16);
		Vector2 half=new(rect.Z,rect.W);half/=Scale(rect)*2;Vector2 middle=(Minimum+Maximum)/2;
		Center=new(half.X*2>=Maximum.X-Minimum.X ? middle.X : Math.Clamp(point.X,Minimum.X+half.X,Maximum.X-half.X),half.Y*2>=Maximum.Y-Minimum.Y ? middle.Y : Math.Clamp(point.Y,Minimum.Y+half.Y,Maximum.Y-half.Y));
	}
	public void Pan(Vector2 pixels,Vector4 rect)
	{
		if(Finite(pixels))Focus(Center+new Vector2(-pixels.X,pixels.Y)/Scale(rect),rect);
	}
	public void ZoomAt(float factor,Vector2 pixel,Vector4 rect)
	{
		if(!float.IsFinite(factor) || factor<=0 || !Finite(pixel))return;
		Vector2 anchor=World(pixel,rect);Zoom=Math.Clamp(Zoom*factor,1,16);Focus(Center+anchor-World(pixel,rect),rect);
	}
	public bool Feature(Vector2 world,Vector2 extent,Vector4 viewport,float minimumPixels,out Vector4 clipped)
	{
		Vector2 pixel=Pixel(world,viewport),size=Vector2.Max(extent*Scale(viewport),new(minimumPixels));
		float x=MathF.Max(viewport.X,pixel.X-size.X/2),y=MathF.Max(viewport.Y,pixel.Y-size.Y/2),right=MathF.Min(viewport.X+viewport.Z,pixel.X+size.X/2),bottom=MathF.Min(viewport.Y+viewport.W,pixel.Y+size.Y/2);
		clipped=new(x,y,MathF.Max(0,right-x),MathF.Max(0,bottom-y));return clipped.Z>0 && clipped.W>0;
	}
	public bool TryLabel(Vector2 world,Vector2 size,Vector4 viewport,ReadOnlySpan<Vector4> markers,out Vector4 label)
	{
		label=default;if(!Finite(world) || !Finite(size) || size.X<=0 || size.Y<=0 || size.X>viewport.Z || size.Y>viewport.W)return false;
		Vector2 anchor=Pixel(world,viewport);
		if(anchor.X<viewport.X || anchor.X>viewport.X+viewport.Z || anchor.Y<viewport.Y || anchor.Y>viewport.Y+viewport.W)return false;
		float x=Math.Clamp(anchor.X-size.X/2,viewport.X,viewport.X+viewport.Z-size.X);
		static bool Clear(Vector4 rect,ReadOnlySpan<Vector4> obstacles)
		{
			foreach(Vector4 marker in obstacles)if(marker.Z>0 && marker.W>0 && rect.X<marker.X+marker.Z+2 && rect.X+rect.Z+2>marker.X && rect.Y<marker.Y+marker.W+2 && rect.Y+rect.W+2>marker.Y)return false;
			return true;
		}
		Vector4 Candidate(float y)=>new(x,Math.Clamp(y,viewport.Y,viewport.Y+viewport.W-size.Y),size.X,size.Y);
		Vector4 candidate=Candidate(anchor.Y-size.Y-8);if(Clear(candidate,markers)){label=candidate;return true;}
		candidate=Candidate(anchor.Y+8);if(Clear(candidate,markers)){label=candidate;return true;}
		foreach(Vector4 marker in markers)
		{
			candidate=Candidate(marker.Y-size.Y-4);if(Clear(candidate,markers)){label=candidate;return true;}
			candidate=Candidate(marker.Y+marker.W+4);if(Clear(candidate,markers)){label=candidate;return true;}
		}
		return false;
	}
}
