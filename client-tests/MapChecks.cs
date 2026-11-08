using System.Numerics;

static class MapChecks
{
	public static void Run()
	{
		static void Check(bool ok,string why) {if(!ok) throw new Exception(why);}
		Vector2 min=new(-38,-36),max=new(38,36);
		foreach(Vector2 size in new[]{new Vector2(574,323),new Vector2(834,469),new Vector2(1374,772)})
		foreach(bool expanded in new[]{false,true})
		{
			VillageMapLayout map=VillageMapLayout.Calculate(size.X,size.Y,expanded);Vector4 p=map.Panel;
			Check(p.X>=0 && p.Y>=0 && p.X+p.Z<=size.X && p.Y+p.W<=size.Y,"map fits supported canvas");
			foreach(Vector2 point in new[]{min,max,Vector2.Zero,new Vector2(12,-17)})
			{
				Vector2 pixel=VillagePresentation.MapPoint(point,min,max,map.Drawing);
				Check(map.TryWorldPoint(pixel,min,max,out Vector2 result) && Vector2.Distance(point,result)<.001f,"north-up map travel round-trips world point");
				Vector4 label=map.Label(pixel);Check(label.X>=p.X && label.Y>=p.Y && label.X+label.Z<=p.X+p.Z && label.Y+label.W<=p.Y+p.W,"landmark labels fit even the collapsed minimap without inverted clamp bounds");
			}
			Check(!map.TryWorldPoint(new(p.X+1,p.Y+1),min,max,out _),"map title never issues travel");
			Check(!map.TryWorldPoint(new(-1,-1),min,max,out _),"outside map never issues travel");
			if(expanded) Check(!map.TryWorldPoint(new(p.X+20,p.Y+p.W-8),min,max,out _),"world map legend never issues travel");
			if(expanded) Check(!map.TryWorldPoint(new(p.X+p.Z-40,p.Y+100),min,max,out _),"landmark key never issues travel");
		}
		Console.WriteLine("Map bounds, north-up travel projection and header/legend input exclusion passed.");
	}
}
