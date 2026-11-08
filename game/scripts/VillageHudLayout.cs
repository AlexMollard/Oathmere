using System;
using System.Numerics;

public readonly record struct VillageHudLayout(bool Compact,Vector4 Top,Vector4 Stats,Vector4 Bottom,Vector4 Name,Vector4 Reconnect,Vector4 Disconnect,Vector4 Stop)
{
	public static VillageHudLayout Calculate(float width,float height)
	{
		return VillagePresentation.Layout(width,height);
	}
}
