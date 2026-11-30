using System.Numerics;

static class MapLabelChecks
{
	static void Check(bool value,string message){if(!value)throw new Exception("Map labels: "+message);}
	static bool Overlap(Vector4 a,Vector4 b)=>a.X<b.X+b.Z && b.X<a.X+a.Z && a.Y<b.Y+b.W && b.Y<a.Y+a.W;
	public static void Run()
	{
		WorldMapView map=new(new(-100,-100),new(100,100));
		foreach(Vector2 canvas in new[]{new Vector2(574,323),new Vector2(640,360),new Vector2(1280,720),new Vector2(1720,720)})
		{
			Vector4 viewport=VillageMapLayout.Calculate(canvas.X,canvas.Y,true).Viewport;Vector2 anchor=map.Pixel(Vector2.Zero,viewport);
			foreach(int lines in new[]{1,2,3})
			{
				Vector4 marker=new(anchor.X-4,anchor.Y-4,8,8);Vector4[] markers={marker};Vector2 size=new(130,lines*14+4);
				Check(map.TryLabel(Vector2.Zero,size,viewport,markers,out Vector4 label),"centered region label remains visible");
				Check(label.Y+label.W<=marker.Y-2 && !Overlap(label,marker),"whole wrapped region name stays above exact white marker");
				Check(markers[0]==marker,"label placement never moves the true player marker");
				Check(label.X>=viewport.X && label.Y>=viewport.Y && label.X+label.Z<=viewport.X+viewport.Z && label.Y+label.W<=viewport.Y+viewport.W,"all text rows stay within atlas viewport");
				Vector4 movedPlayer=new(label.X+40,label.Y+3,8,8);markers[0]=movedPlayer;
				Check(map.TryLabel(Vector2.Zero,size,viewport,markers,out Vector4 movedLabel) && !Overlap(movedLabel,movedPlayer),"moving player cannot pass underneath a stale label rectangle");
			}
			foreach(Vector2 corner in new[]{map.Pixel(new(-98,98),viewport),map.Pixel(new(98,-98),viewport)})
			{
				Check(map.TryWorld(corner,viewport,out Vector2 point),"edge marker maps to authored world");
				Vector4[] blockers={new(corner.X-4,corner.Y-4,8,8)};
				Check(map.TryLabel(point,new(100,32),viewport,blockers,out Vector4 edge) && !Overlap(edge,blockers[0]),"edge labels choose a bounded side clear of their marker");
			}
			Vector4[] crowded={new(anchor.X-4,anchor.Y-4,8,8),new(anchor.X-4,anchor.Y-37,9,9),new(anchor.X-4,anchor.Y+11,7,7)};
			Check(map.TryLabel(Vector2.Zero,new(100,32),viewport,crowded,out Vector4 clear),"player, destination and party markers retain an available label side");
			foreach(Vector4 marker in crowded)Check(!Overlap(clear,marker),"all actual marker kinds reserve their exact glyph exclusion bounds");
		}
		Vector4 tiny=new(0,0,40,20);Check(!map.TryLabel(Vector2.Zero,new(100,32),tiny,Array.Empty<Vector4>(),out _),"oversized text is omitted instead of overflowing clip bounds");
		Console.WriteLine("Atlas label anchors, full multiline bounds, moving marker exclusion and viewport edges passed.");
	}
}
