using System;
using System.Numerics;

public static class WorldInteractionMath
{
	public static bool TryBounds(Vector3 origin,Vector3 direction,Vector3 min,Vector3 max,out float distance)
	{
		distance=0;float far=float.PositiveInfinity;
		for(int axis=0;axis<3;axis++)
		{
			float o=axis==0 ? origin.X : axis==1 ? origin.Y : origin.Z;
			float d=axis==0 ? direction.X : axis==1 ? direction.Y : direction.Z;
			float lo=axis==0 ? min.X : axis==1 ? min.Y : min.Z;
			float hi=axis==0 ? max.X : axis==1 ? max.Y : max.Z;
			if(!float.IsFinite(o) || !float.IsFinite(d) || !float.IsFinite(lo) || !float.IsFinite(hi) || lo>hi)return false;
			if(MathF.Abs(d)<.000001f)
			{
				if(o<lo || o>hi)return false;
				continue;
			}
			float enter=(lo-o)/d,exit=(hi-o)/d;
			if(enter>exit)(enter,exit)=(exit,enter);
			distance=MathF.Max(distance,enter);far=MathF.Min(far,exit);
			if(distance>far)return false;
		}
		return float.IsFinite(distance) && far>=0 && direction.LengthSquared()>.000000000001f;
	}
}
