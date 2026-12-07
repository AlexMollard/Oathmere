using System;
using System.Numerics;

public static class PerspectiveCameraMath
{
	private const float Radians = MathF.PI / 180;
	public const float DefaultYaw=225,DefaultPitch=42,DefaultDistance=18,DefaultFov=45;
	// The minimap's N stud: looking along +z, the map's top
	public const float NorthYaw=180;
	public static float ClampPitch(float value) => float.IsFinite(value) ? Math.Clamp(value,15,70) : DefaultPitch;
	public static float ClampDistance(float value) => float.IsFinite(value) ? Math.Clamp(value,10,40) : DefaultDistance;
	public static float WrapYaw(float value) => float.IsFinite(value) ? value % 360 : DefaultYaw;
	public static float Smooth(float current,float target,float dt) => current+(target-current)*(1-MathF.Exp(-14*MathF.Max(0,dt)));
	// The comfortable 1m clearance eases across terrain facets instead of tracing them; .35m is never crossed so the view can't enter a hill
	public static float GroundClearance(ref float floor,float ground,float dt)
	{
		floor=float.IsFinite(floor) && MathF.Abs(ground+1-floor)<3 ? Smooth(floor,ground+1,dt) : ground+1;
		return MathF.Max(floor,ground+.35f);
	}
	public static float SmoothYaw(float current,float target,float dt)
	{
		float arc=((target-current+540)%360+360)%360-180;
		return current+arc*(1-MathF.Exp(-14*MathF.Max(0,dt)));
	}
	public static bool AllowWorldClick(bool pointerOnHud,bool cameraGesture,bool connected) => connected && !pointerOnHud && !cameraGesture;
	public static bool AllowKeyboardOrbit(bool uiFocused) => !uiFocused;
	public static Vector2 OrbitDrag(Vector2 pixels,float displayScale=1)
	{
		if(!float.IsFinite(displayScale) || displayScale<=0 || !float.IsFinite(pixels.X) || !float.IsFinite(pixels.Y))return Vector2.Zero;
		Vector2 orbit=new(pixels.X/displayScale*.25f,-pixels.Y/displayScale*.25f);
		return float.IsFinite(orbit.X) && float.IsFinite(orbit.Y) ? orbit : Vector2.Zero;
	}
	public static Vector3 Forward(float yaw,float pitch)
	{
		float y=yaw*Radians,p=pitch*Radians;
		return new(-MathF.Sin(y)*MathF.Cos(p),-MathF.Sin(p),-MathF.Cos(y)*MathF.Cos(p));
	}
	public static Vector3 Position(Vector3 focus,float yaw,float pitch,float distance) => focus-Forward(yaw,pitch)*distance;
	public static bool TryProject(Vector3 point,Vector2 size,Vector3 position,float yaw,float pitch,float fov,out Vector2 screen)
	{
		screen=new(-1,-1);
		if(!float.IsFinite(point.X) || !float.IsFinite(point.Y) || !float.IsFinite(point.Z)
			|| !TryRay(size/2,size,position,yaw,pitch,fov,out Vector3 forward))return false;
		Vector3 right=new(MathF.Cos(yaw*Radians),0,-MathF.Sin(yaw*Radians)),up=Vector3.Cross(right,forward),relative=point-position;
		float depth=Vector3.Dot(relative,forward);
		if(depth<=.0001f)return false;
		float tangent=MathF.Tan(fov*Radians/2);
		screen=new((1+Vector3.Dot(relative,right)/(depth*tangent*size.X/size.Y))*size.X/2,
			(1-Vector3.Dot(relative,up)/(depth*tangent))*size.Y/2);
		return float.IsFinite(screen.X) && float.IsFinite(screen.Y);
	}
	public static bool TryGround(Vector2 pointer,Vector2 size,Vector3 position,float yaw,float pitch,float fov,out Vector2 ground)
	{
		ground=default;
		if(!TryRay(pointer,size,position,yaw,pitch,fov,out Vector3 ray) || MathF.Abs(ray.Y)<.00001f)return false;
		float distance=-position.Y/ray.Y;
		if(!float.IsFinite(distance) || distance<=0)return false;
		Vector3 hit=position+ray*distance;
		if(!float.IsFinite(hit.X) || !float.IsFinite(hit.Z))return false;
		ground=new(hit.X,hit.Z);return true;
	}
	public static bool TryRay(Vector2 pointer,Vector2 size,Vector3 position,float yaw,float pitch,float fov,out Vector3 ray)
	{
		ray=default;
		if (!float.IsFinite(pointer.X) || !float.IsFinite(pointer.Y) || !float.IsFinite(size.X) || !float.IsFinite(size.Y)
			|| size.X<=0 || size.Y<=0 || !float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(position.Z)
			|| !float.IsFinite(yaw) || !float.IsFinite(pitch) || !float.IsFinite(fov) || fov<=0 || fov>=179) return false;
		Vector3 forward=Forward(yaw,pitch),right=new(MathF.Cos(yaw*Radians),0,-MathF.Sin(yaw*Radians));
		Vector3 up=Vector3.Cross(right,forward);
		float tangent=MathF.Tan(fov*Radians/2);
		ray=forward+right*((2*pointer.X/size.X-1)*size.X/size.Y*tangent)+up*((1-2*pointer.Y/size.Y)*tangent);
		return float.IsFinite(ray.X) && float.IsFinite(ray.Y) && float.IsFinite(ray.Z);
	}
}
