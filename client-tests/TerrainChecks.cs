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
	public static void Run()
	{
		const string grid="{\"bounds\":{\"minX\":0,\"maxX\":2,\"minZ\":0,\"maxZ\":2},\"terrain\":{\"xs\":[0,2],\"zs\":[0,2],\"heights\":[0,2,4,8]}}";
		TerrainSurface terrain=Read(grid);
		Check(Math.Abs(terrain.Height(.5f,1.5f)-4)<.00001f,"Upper terrain triangle agrees with rendered mesh");
		Check(Math.Abs(terrain.Height(1.5f,.5f)-3)<.00001f,"Lower terrain triangle agrees with rendered mesh");
		Check(terrain.Height(2,2)==8 && terrain.Height(-1,1)==0,"Terrain boundary is inclusive and outside samples are flat");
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
