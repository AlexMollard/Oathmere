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
			if(expanded)Check(p.Z>=size.X*.8f && p.W>=size.Y*.8f,"world atlas uses most of the available canvas rather than a village-size popup");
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
		Vector4 viewport=new(20,30,960,480);var view=new WorldMapView(new(-120,-120),new(120,120));
		Vector2 origin=view.Pixel(Vector2.Zero,viewport);
		Check(MathF.Abs(Vector2.Distance(origin,view.Pixel(new(10,0),viewport))-Vector2.Distance(origin,view.Pixel(new(0,10),viewport)))<.001f,"atlas preserves world aspect ratio");
		view.Focus(Vector2.Zero,viewport,2);
		Vector2 anchor=new(540,270);Check(view.TryWorld(anchor,viewport,out Vector2 before),"zoom anchor on world");view.ZoomAt(2,anchor,viewport);Check(view.TryWorld(anchor,viewport,out Vector2 after) && Vector2.Distance(before,after)<.001f,"wheel zoom preserves world under pointer away from boundary clamps");
		view.Pan(new(40,20),viewport);foreach(Vector2 world in new[]{Vector2.Zero,new Vector2(25,20),new Vector2(-20,-20)})Check(view.TryWorld(view.Pixel(world,viewport),viewport,out Vector2 mapped) && Vector2.Distance(world,mapped)<.001f,"zoomed/panned projection roundtrips travel");
		view.Focus(new(999,999),viewport,16);Check(view.Center.X<120 && view.Center.Y<120,"pan/recenter clamp to world extent");
		Check(!view.TryWorld(new(-10,-10),viewport,out _) && !view.TryWorld(new(float.NaN,20),viewport,out _),"outside/nonfinite pointer cannot select destination");
		Vector2 stable=view.Center;view.ZoomAt(float.NaN,anchor,viewport);Check(view.Center==stable && view.Zoom==16,"invalid zoom cannot poison map state");
		Check(!view.Feature(new(-120,-120),new(2,2),viewport,4,out _),"offscreen features are culled rather than clamped onto viewport edge");
		view.Focus(Vector2.Zero,viewport,1);Check(view.Feature(Vector2.Zero,new(1000,1000),viewport,1,out Vector4 clip) && clip==viewport,"oversized map feature clips exactly to viewport");
		Console.WriteLine("World atlas aspect, anchored zoom, pan, clipping and invalid-input checks passed.");
	}
}
