using System;
using System.Numerics;
using System.Text.Json;

static class TerrainChecks
{
	static void Check(bool value,string message){if(!value)throw new Exception(message);}
	static TerrainSurface Read(string json){using JsonDocument document=JsonDocument.Parse(json);return TerrainSurface.Read(document.RootElement);}
	static void Reject(string json)
	{
		try{Read(json);}catch(JsonException){return;}
		throw new Exception("Malformed terrain must be rejected");
	}
	static void CheckCachedCellTransitions()
	{
		float[] xs={-2,0,3},zs={-1,2,5},heights={-1,2,0,3,-2,4,1,5,-3};
		TerrainSurface surface=Read("{\"bounds\":{\"minX\":-2,\"maxX\":3,\"minZ\":-1,\"maxZ\":5},\"terrain\":{\"xs\":[-2,0,3],\"zs\":[-1,2,5],\"heights\":[-1,2,0,3,-2,4,1,5,-3]}}");
		// Independent triangle plane equations use a linear cell walk and cross
		// products, rather than the sampler's cached coefficients or binary search.
		(float height,Vector3 normal) Expected(Vector2 point)
		{
			int x=0,z=0;
			while(x<xs.Length-2 && point.X>=xs[x+1])x++;
			while(z<zs.Length-2 && point.Y>=zs[z+1])z++;
			Vector3 a=new(xs[x],heights[z*xs.Length+x],zs[z]);
			Vector3 b=new(xs[x],heights[(z+1)*xs.Length+x],zs[z+1]);
			Vector3 c=new(xs[x+1],heights[(z+1)*xs.Length+x+1],zs[z+1]);
			Vector3 d=new(xs[x+1],heights[z*xs.Length+x+1],zs[z]);
			bool upper=(point.X-xs[x])*(zs[z+1]-zs[z])<=(point.Y-zs[z])*(xs[x+1]-xs[x]);
			Vector3 normal=Vector3.Normalize(upper ? Vector3.Cross(b-a,c-a) : Vector3.Cross(c-a,d-a));
			return(a.Y-(normal.X*(point.X-a.X)+normal.Z*(point.Y-a.Z))/normal.Y,normal);
		}
		Vector2[] probes={new(-1.8f,-.7f),new(-1.7f,-.6f),new(-1.5f,1.5f),new(2.7f,4.7f),new(-1.8f,-.7f),new(1.5f,.5f),new(-1,3.5f),new(0,.5f),new(-.001f,.5f),new(0,.5f),new(0,2),new(0,1.999f),new(0,2),new(3,5),new(3,2),new(-2,-1),new(-2,5),new(3,-1),new(-1,.5f),new(1.5f,3.5f)};
		for(int repeat=0;repeat<3;repeat++)foreach(Vector2 point in probes)
		{
			var expected=Expected(point);
			Check(surface.TrySample(point.X,point.Y,out float height,out Vector3 normal),"Cached cell probe remains valid");
			Check(MathF.Abs(height-expected.height)<.00001f && Vector3.Distance(normal,expected.normal)<.00001f,"Cached height and normal match independently constructed triangle planes across cells, edges and diagonal ties");
			Check(!surface.TrySample(-2.001f,point.Y,out float rejectedHeight,out Vector3 rejectedNormal) && rejectedHeight==0 && rejectedNormal==Vector3.UnitY,"Outside probe returns legacy defaults without poisoning the cached cell");
			Check(!surface.TrySample(float.PositiveInfinity,point.Y,out _,out _),"Nonfinite probe cannot enter a cached cell");
			Check(surface.TrySample(point.X,point.Y,out height,out normal) && MathF.Abs(height-expected.height)<.00001f && Vector3.Distance(normal,expected.normal)<.00001f,"Valid probe after rejection preserves the same exact plane");
		}
	}
	public static void Run()
	{
		CheckCachedCellTransitions();
		const string grid="{\"bounds\":{\"minX\":0,\"maxX\":2,\"minZ\":0,\"maxZ\":2},\"terrain\":{\"xs\":[0,2],\"zs\":[0,2],\"heights\":[0,2,4,8]}}";
		TerrainSurface terrain=Read(grid);
		Check(Math.Abs(terrain.Height(.5f,1.5f)-4)<.00001f,"Upper terrain triangle agrees with rendered mesh");
		Check(Math.Abs(terrain.Height(1.5f,.5f)-3)<.00001f,"Lower terrain triangle agrees with rendered mesh");
		Check(terrain.Height(2,2)==8 && terrain.Height(-1,1)==0,"Terrain boundary is inclusive and outside samples are flat");
		Check(terrain.TrySample(.5f,1.5f,out float contactHeight,out Vector3 contactNormal) && Math.Abs(contactHeight-4)<.00001f && Vector3.Distance(contactNormal,Vector3.Normalize(new(-2,1,-2)))<.00001f,"Upper-triangle contact normal matches its actual sloping face");
		Check(terrain.TrySample(1.5f,.5f,out contactHeight,out contactNormal) && Math.Abs(contactHeight-3)<.00001f && Vector3.Distance(contactNormal,Vector3.Normalize(new(-1,1,-3)))<.00001f,"Lower-triangle contact normal preserves the authored diagonal ridge");
		Check(!terrain.TrySample(-1,1,out _,out _) && !terrain.TrySample(float.NaN,1,out _,out _),"IK probes reject invalid or outside-world contacts");
		Check(TerrainSurface.Empty.TrySample(2,3,out contactHeight,out contactNormal) && contactHeight==0 && contactNormal==Vector3.UnitY,"Legacy flat terrain supplies an upward contact plane");
		Check(terrain.TryRay(new(.5f,12,1.5f),-Vector3.UnitY,out Vector2 vertical) && Vector2.Distance(vertical,new(.5f,1.5f))<.00001f,"Vertical ray hits terrain triangle");
		Check(terrain.TryRay(new(.5f,-2,1.5f),Vector3.UnitY,out _),"Upward rays can intersect terrain");
		Check(!terrain.TryRay(new(-1,12,-1),-Vector3.UnitY,out _),"Outside vertical ray cannot click the world");
		Check(!terrain.TryRay(new(.5f,12,1.5f),Vector3.UnitY,out _),"Ray facing away has no positive intersection");
		Check(!terrain.TryRay(new(float.NaN,1,1),-Vector3.UnitY,out _) && !terrain.TryRay(Vector3.One,Vector3.Zero,out _),"Invalid rays are rejected");
		TerrainSurface ridge=Read("{\"bounds\":{\"minX\":0,\"maxX\":3,\"minZ\":0,\"maxZ\":1},\"terrain\":{\"xs\":[0,1,2,3],\"zs\":[0,1],\"heights\":[0,2,0,2,0,2,0,2]}}");
		Check(ridge.TryRay(new(-1,1,.5f),Vector3.UnitX,out Vector2 nearest) && Math.Abs(nearest.X-.5f)<.00001f,"Horizontal ray finds nearest ridge rather than missing or selecting farther hill");
		Check(ridge.TryRay(new(4,1,.5f),-Vector3.UnitX,out Vector2 reverse) && Math.Abs(reverse.X-2.5f)<.00001f,"Ordered terrain crossings work in reverse");
		TerrainSurface nonuniform=Read("{\"bounds\":{\"minX\":0,\"maxX\":5,\"minZ\":0,\"maxZ\":2},\"terrain\":{\"xs\":[0,1,5],\"zs\":[0,2],\"heights\":[0,0,4,0,0,4]}}");
		Check(Math.Abs(nonuniform.Height(3,1)-2)<.00001f && nonuniform.TryRay(new(3,9,1),-Vector3.UnitY,out Vector2 coarse) && coarse==new Vector2(3,1),"Nonuniform outer terrain cells share the exact sampler and ray mesh");
		Check(Read("{}")==TerrainSurface.Empty && TerrainSurface.Empty.TryRay(new(2,4,3),-Vector3.UnitY,out Vector2 flat) && flat==new Vector2(2,3),"Absent metadata preserves flat legacy worlds");
		Reject(grid.Replace("[0,2]","[0,0]"));
		Reject(grid.Replace("[0,2,4,8]","[0,2,4]"));
		Reject(grid.Replace("[0,2,4,8]","[0,2,4,129]"));
		Reject(grid.Replace("\"maxX\":2","\"maxX\":3"));
		Reject(grid.Replace("[0,2,4,8]","[0,2,4,\"bad\"]"));
	}
}
