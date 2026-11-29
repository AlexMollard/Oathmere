using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;

// Samples the same 00-01-11 / 00-11-10 triangles emitted by the terrain authoring tool.
public sealed class TerrainSurface
{
	public static readonly TerrainSurface Empty=new();
	private readonly float[] xs=Array.Empty<float>(),zs=Array.Empty<float>(),heights=Array.Empty<float>();
	private readonly float minimumHeight,maximumHeight;
	private TerrainSurface() {}
	private TerrainSurface(float[] x,float[] z,float[] h)
	{
		xs=x;zs=z;heights=h;minimumHeight=maximumHeight=h[0];
		foreach(float value in h){minimumHeight=MathF.Min(minimumHeight,value);maximumHeight=MathF.Max(maximumHeight,value);}
	}
	public static TerrainSurface Read(JsonElement root)
	{
		if(!root.TryGetProperty("terrain",out JsonElement terrain))return Empty;
		if(terrain.ValueKind!=JsonValueKind.Object)throw new JsonException("Invalid terrain surface.");
		float[] Axis(string name)
		{
			if(!terrain.TryGetProperty(name,out JsonElement array) || array.ValueKind!=JsonValueKind.Array || array.GetArrayLength()<2 || array.GetArrayLength()>1025)throw new JsonException("Invalid terrain axis.");
			float[] result=new float[array.GetArrayLength()];int i=0;
			foreach(JsonElement value in array.EnumerateArray())
			{
				if(value.ValueKind!=JsonValueKind.Number || !value.TryGetSingle(out float number) || !float.IsFinite(number) || MathF.Abs(number)>100000 || (i>0 && number<=result[i-1]))throw new JsonException("Invalid terrain axis coordinate.");
				result[i++]=number;
			}
			return result;
		}
		float[] x=Axis("xs"),z=Axis("zs");int count=x.Length*z.Length;
		if(count>262144 || !terrain.TryGetProperty("heights",out JsonElement samples) || samples.ValueKind!=JsonValueKind.Array || samples.GetArrayLength()!=count)throw new JsonException("Invalid terrain sample count.");
		float[] h=new float[count];int index=0;
		foreach(JsonElement sample in samples.EnumerateArray())
		{
			if(sample.ValueKind!=JsonValueKind.Number || !sample.TryGetSingle(out float value) || !float.IsFinite(value) || MathF.Abs(value)>128)throw new JsonException("Invalid terrain elevation.");
			h[index++]=value;
		}
		if(!root.TryGetProperty("bounds",out JsonElement bounds) || bounds.ValueKind!=JsonValueKind.Object)throw new JsonException("Missing terrain bounds.");
		float Bound(string name)
		{
			if(!bounds.TryGetProperty(name,out JsonElement item) || item.ValueKind!=JsonValueKind.Number || !item.TryGetSingle(out float value) || !float.IsFinite(value))throw new JsonException("Invalid terrain bounds.");
			return value;
		}
		if(x[0]!=Bound("minX") || x[^1]!=Bound("maxX") || z[0]!=Bound("minZ") || z[^1]!=Bound("maxZ"))throw new JsonException("Terrain axes must cover world bounds.");
		return new(x,z,h);
	}
	private static int Cell(float[] axis,double value)
	{
		int low=0,high=axis.Length-1;
		while(high-low>1){int middle=(low+high)/2;if(value<axis[middle])high=middle;else low=middle;}
		return Math.Min(low,axis.Length-2);
	}
	private double Sample(int x,int z)=>heights[z*xs.Length+x];
	public float Height(float x,float z)
	{
		if(xs.Length==0 || !float.IsFinite(x) || !float.IsFinite(z) || x<xs[0] || x>xs[^1] || z<zs[0] || z>zs[^1])return 0;
		int ix=Cell(xs,x),iz=Cell(zs,z);
		double u=(x-xs[ix])/(double)(xs[ix+1]-xs[ix]),v=(z-zs[iz])/(double)(zs[iz+1]-zs[iz]);
		double a=Sample(ix,iz),b=Sample(ix,iz+1),c=Sample(ix+1,iz+1),d=Sample(ix+1,iz);
		return (float)(u<=v ? a+(c-b)*u+(b-a)*v : a+(d-a)*u+(c-d)*v);
	}
	public bool TryRay(Vector3 origin,Vector3 direction,out Vector2 ground)
	{
		ground=default;
		if(!float.IsFinite(origin.X) || !float.IsFinite(origin.Y) || !float.IsFinite(origin.Z) || !float.IsFinite(direction.X) || !float.IsFinite(direction.Y) || !float.IsFinite(direction.Z) || direction==Vector3.Zero)return false;
		if(xs.Length==0)
		{
			if(direction.Y==0)return false;
			double t=-origin.Y/(double)direction.Y;
			if(t<=0)return false;
			ground=new((float)(origin.X+direction.X*t),(float)(origin.Z+direction.Z*t));
			return float.IsFinite(ground.X) && float.IsFinite(ground.Y);
		}
		double enter=0,exit=double.PositiveInfinity;
		bool Clip(double start,double delta,double minimum,double maximum)
		{
			if(delta==0)return start>=minimum && start<=maximum;
			double a=(minimum-start)/delta,b=(maximum-start)/delta;
			if(a>b)(a,b)=(b,a);
			enter=Math.Max(enter,a);exit=Math.Min(exit,b);return exit>=enter;
		}
		if(!Clip(origin.X,direction.X,xs[0],xs[^1]) || !Clip(origin.Z,direction.Z,zs[0],zs[^1]) || !Clip(origin.Y,direction.Y,minimumHeight,maximumHeight) || !double.IsFinite(exit) || exit<=0)return false;
		// Sorted crossings visit only cells the ray actually enters, including ridge faces.
		List<double> crossings=new(xs.Length+zs.Length+2){enter,exit};
		void Crossings(float[] axis,double start,double delta)
		{
			if(delta==0)return;
			foreach(float coordinate in axis){double t=(coordinate-start)/delta;if(t>enter && t<exit)crossings.Add(t);}
		}
		Crossings(xs,origin.X,direction.X);Crossings(zs,origin.Z,direction.Z);crossings.Sort();
		for(int i=0;i+1<crossings.Count;i++)
		{
			double first=crossings[i],last=crossings[i+1],middle=(first+last)*.5;
			int ix=Cell(xs,origin.X+direction.X*middle),iz=Cell(zs,origin.Z+direction.Z*middle);
			double width=xs[ix+1]-xs[ix],depth=zs[iz+1]-zs[iz];
			double a=Sample(ix,iz),b=Sample(ix,iz+1),c=Sample(ix+1,iz+1),d=Sample(ix+1,iz);
			double Hit(bool upper)
			{
				double sx=(upper ? c-b : d-a)/width,sz=(upper ? b-a : c-d)/depth;
				double denominator=direction.Y-sx*direction.X-sz*direction.Z;
				if(Math.Abs(denominator)<1e-12)return double.PositiveInfinity;
				double t=(a+sx*(origin.X-xs[ix])+sz*(origin.Z-zs[iz])-origin.Y)/denominator;
				if(t<=0 || t<first-1e-7 || t>last+1e-7)return double.PositiveInfinity;
				double u=(origin.X+direction.X*t-xs[ix])/width,v=(origin.Z+direction.Z*t-zs[iz])/depth;
				if(u< -1e-6 || u>1+1e-6 || v< -1e-6 || v>1+1e-6 || (upper ? u>v+1e-6 : u<v-1e-6))return double.PositiveInfinity;
				return t;
			}
			double hit=Math.Min(Hit(true),Hit(false));
			if(!double.IsFinite(hit))continue;
			ground=new((float)Math.Clamp(origin.X+direction.X*hit,xs[0],xs[^1]),(float)Math.Clamp(origin.Z+direction.Z*hit,zs[0],zs[^1]));return true;
		}
		return false;
	}
}
