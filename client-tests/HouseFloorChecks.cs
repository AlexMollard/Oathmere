using System.Numerics;
using System.Text.Json;

static class HouseFloorChecks
{
	public static void Run()
	{
		CheckActualWorld();
		Vector4[] bounds=[new(-4,-3,2,5),new(1,2,7,8),new(10,-8,13,-4),new(-12,-12,-9,-9)];
		var cache=new HouseFloorOffsetQuery(bounds);
		static float Linear(Vector4[] boxes,float x,float z)
		{
			foreach(Vector4 box in boxes)if(x>=box.X && x<box.Z && z>=box.Y && z<box.W)return .04f;
			return 0;
		}
		void Check(float x,float z)
		{
			if(cache.Sample(x,z)!=Linear(bounds,x,z))throw new Exception($"house-floor mismatch at {x},{z}");
		}
		// Sweep every boundary, corner and its adjacent representable coordinates.
		foreach(Vector4 box in bounds)foreach(float x in new[]{box.X,box.Z})foreach(float z in new[]{box.Y,box.W})
			foreach(float px in new[]{MathF.BitDecrement(x),x,MathF.BitIncrement(x)})foreach(float pz in new[]{MathF.BitDecrement(z),z,MathF.BitIncrement(z)})Check(px,pz);
		var random=new Random(1974);
		for(int index=0;index<20000;index++)
		{
			float x=(float)(random.NextDouble()*50-25),z=(float)(random.NextDouble()*50-25);
			Check(x,z);Check(x+.00001f,z+.00001f);Check(-x,-z);
		}
		for(int index=0;index<1000;index++){Check(-2,0);Check(3,4);Check(11,-6);Check(-10,-10);}
		foreach(float invalid in new[]{float.NaN,float.PositiveInfinity,float.NegativeInfinity})
			if(cache.Sample(invalid,0)!=0 || cache.Sample(0,invalid)!=0)throw new Exception("nonfinite house-floor query");
		var snapshot=new HouseFloorOffsetQuery(bounds);bounds[0]=new(100,100,101,101);
		if(snapshot.Sample(-2,0)!=.04f)throw new Exception("house-floor bounds must be snapshotted");
		var replacement=new HouseFloorOffsetQuery(bounds);
		if(replacement.Sample(-2,0)!=0 || replacement.Sample(100,100)!=.04f)throw new Exception("house-floor replacement uses fresh bounds");
		var empty=new HouseFloorOffsetQuery(ReadOnlySpan<Vector4>.Empty);
		if(empty.Sample(100,100)!=0)throw new Exception("unloaded house floors must be empty");
		foreach(Vector4 malformed in new[]{new Vector4(0,0,0,1),new Vector4(2,0,1,1),new Vector4(0,2,1,1),new Vector4(float.NaN,0,1,1),new Vector4(0,0,float.PositiveInfinity,1)})
		{
			bool rejected=false;try{_=new HouseFloorOffsetQuery(new[]{malformed});}catch(ArgumentException){rejected=true;}
			if(!rejected)throw new Exception("malformed house-floor bounds accepted");
		}
		// Warm all four entries, then alternate without allocating query state.
		for(int index=0;index<100;index++){cache.Sample(-2,0);cache.Sample(3,4);cache.Sample(11,-6);cache.Sample(-10,-10);}
		long warmMisses=cache.CacheMisses,warmHits=cache.CacheHits;
		for(int index=0;index<1000;index++){cache.Sample(-2,0);cache.Sample(3,4);cache.Sample(11,-6);cache.Sample(-10,-10);}
		if(cache.CacheMisses!=warmMisses || cache.CacheHits-warmHits!=4000)throw new Exception("four alternating cells must stay cached");
		cache.Sample(1000,1000);cache.Sample(-2,0);
		if(cache.CacheMisses!=warmMisses+2)throw new Exception("fifth cell must evict and revisiting must rescan exactly");
		long before=GC.GetAllocatedBytesForCurrentThread();
		for(int index=0;index<10000;index++){cache.Sample(-2,0);cache.Sample(3,4);cache.Sample(11,-6);cache.Sample(-10,-10);cache.Sample(20+index*.001f,20);}
		if(GC.GetAllocatedBytesForCurrentThread()!=before)throw new Exception("house-floor steady queries allocate");
		Console.WriteLine("House floor cache: exact edges, overlap, 60,000 random probes, snapshot/replacement/unload and zero allocations passed");
	}
	private static void CheckActualWorld()
	{
		string? directory=AppContext.BaseDirectory;
		while(directory!=null && !File.Exists(Path.Combine(directory,"game/assets/world/world.json")))directory=Path.GetDirectoryName(directory);
		if(directory==null)throw new Exception("Actual world fixture not found");
		using JsonDocument world=JsonDocument.Parse(File.ReadAllText(Path.Combine(directory,"game/assets/world/world.json")));
		Vector4[] boxes=world.RootElement.GetProperty("buildings").EnumerateArray().Where(b=>b.TryGetProperty("enterable",out var enterable)&&enterable.GetBoolean()).Select(b=>new Vector4(b.GetProperty("minX").GetSingle(),b.GetProperty("minZ").GetSingle(),b.GetProperty("maxX").GetSingle(),b.GetProperty("maxZ").GetSingle())).ToArray();
		void Exercise(Vector4[] bounds,string label)
		{
			var query=new HouseFloorOffsetQuery(bounds);
			void Probe(float x,float z)
			{
				float expected=0;
				foreach(Vector4 b in bounds)if(x>=b.X && x<b.Z && z>=b.Y && z<b.W){expected=.04f;break;}
				if(query.Sample(x,z)!=expected)throw new Exception(label+" independent house-floor scan mismatch");
			}
			foreach(Vector4 b in bounds)foreach(float x in new[]{b.X,b.Z})foreach(float z in new[]{b.Y,b.W})
				foreach(float px in new[]{MathF.BitDecrement(x),x,MathF.BitIncrement(x)})foreach(float pz in new[]{MathF.BitDecrement(z),z,MathF.BitIncrement(z)})Probe(px,pz);
			Random random=new(730);
			for(int index=0;index<10000;index++)Probe((float)random.NextDouble()*300-150,(float)random.NextDouble()*300-150);
			long hits=query.CacheHits,misses=query.CacheMisses;
			for(int index=0;index<10000;index++)Probe(.5f+index%4*.0001f,-57.5f);
			if(query.CacheHits-hits<9999 || query.CacheMisses-misses>1)throw new Exception("local sole queries must share an exact region");
			Console.WriteLine($"House floor {label} local path: {query.CacheHits-hits} hits / {query.CacheMisses-misses} misses");
			Console.WriteLine($"House floor {label}: {bounds.Length} bounds, {query.CacheHits} hits / {query.CacheMisses} misses");
		}
		Exercise(boxes,"actual world");Array.Reverse(boxes);Exercise(boxes,"shuffled world");
		Exercise([new(-3,-3,3,3),new(-1,-1,1,1),new(3,-3,5,3),new(6,6,7,7),new(-9,-9,-8,-8),new(10,10,11,11)],"nested adjacent eviction/revisit");
	}
}
