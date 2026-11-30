using System;
using System.Numerics;

// Game-thread query over an immutable snapshot. Each cached region is bounded by
// the nearest house edges, so membership cannot change anywhere inside it.
internal sealed class HouseFloorOffsetQuery
{
	private readonly Vector4[] bounds;
	private readonly Region[] regions=new Region[4];
	private int nextRegion;
	private struct Region
	{
		public float MinX,MinZ,MaxX,MaxZ,Offset;
		public bool Valid;
	}
	internal long CacheHits { get; private set; }
	internal long CacheMisses { get; private set; }
	public HouseFloorOffsetQuery(ReadOnlySpan<Vector4> bounds)
	{
		foreach(Vector4 box in bounds)
			if(!float.IsFinite(box.X) || !float.IsFinite(box.Y) || !float.IsFinite(box.Z) || !float.IsFinite(box.W) || box.Z<=box.X || box.W<=box.Y)
				throw new ArgumentException("House floor bounds must be finite with positive area.",nameof(bounds));
		this.bounds=bounds.ToArray();
	}
	public float Sample(float x,float z)
	{
		if(!float.IsFinite(x) || !float.IsFinite(z) || bounds.Length==0)return 0;
		for(int index=0;index<regions.Length;index++)
		{
			ref Region region=ref regions[index];
			if(region.Valid && x>=region.MinX && x<region.MaxX && z>=region.MinZ && z<region.MaxZ){CacheHits++;return region.Offset;}
		}
		CacheMisses++;
		Region result=new(){Valid=true,MinX=float.NegativeInfinity,MinZ=float.NegativeInfinity,MaxX=float.PositiveInfinity,MaxZ=float.PositiveInfinity};
		foreach(Vector4 box in bounds)
		{
			if(x>=box.X && x<box.Z && z>=box.Y && z<box.W)result.Offset=.04f;
			Bound(box.X,x,ref result.MinX,ref result.MaxX);Bound(box.Z,x,ref result.MinX,ref result.MaxX);
			Bound(box.Y,z,ref result.MinZ,ref result.MaxZ);Bound(box.W,z,ref result.MinZ,ref result.MaxZ);
		}
		regions[nextRegion]=result;nextRegion=(nextRegion+1)%regions.Length;
		return result.Offset;
	}
	private static void Bound(float edge,float point,ref float lower,ref float upper)
	{
		if(edge<=point){if(edge>lower)lower=edge;}
		else if(edge<upper)upper=edge;
	}
}
