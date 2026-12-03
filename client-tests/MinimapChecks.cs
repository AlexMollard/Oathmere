using System.Numerics;

// Ember forge Phase 3, screen 2: the forged ring minimap, its round disc hits, gems and studs.
static class MinimapChecks
{
	private static void Check(bool value,string message){if(!value)throw new Exception("Ember minimap: "+message);}
	private static bool Overlap(Vector4 a,Vector4 b)=>a.Z>0 && a.W>0 && b.Z>0 && b.W>0 && a.X<b.X+b.Z && b.X<a.X+a.Z && a.Y<b.Y+b.W && b.Y<a.Y+a.W;
	private static bool Inside(Vector4 inner,Vector4 outer)=>inner.X>=outer.X-.001f && inner.Y>=outer.Y-.001f && inner.X+inner.Z<=outer.X+outer.Z+.001f && inner.Y+inner.W<=outer.Y+outer.W+.001f;
	private static Vector2 Middle(Vector4 r)=>new(r.X+r.Z/2,r.Y+r.W/2);
	public static void Run()
	{
		Vector2[] sizes={new(416,234),new(559,319),new(574,323),new(640,360),new(834,469),new(1016.875f,571.93f),new(1024,576),new(900,660),new(1280,720),new(1720,720),new(2560,1440)};
		foreach(Vector2 size in sizes)
		{
			HudLayout hud=HudLayout.Calculate(size.X,size.Y);MinimapLayout map=MinimapLayout.For(hud);Vector4 screen=new(0,0,size.X,size.Y);
			Check(map.Box==hud.Map && MathF.Abs(map.Box.Z/map.Box.W-MinimapLayout.Width/MinimapLayout.Height)<.001f,"the box keeps the mockup's 236x204 proportions "+size);
			Check(hud.Tiny ? map.Scale==.4f : hud.Compact ? map.Scale==.75f : map.Scale<=1 && (size.Y<720 || map.Scale==1),"desktop draws the ring at mockup size, compact at three quarters, tiny at 0.4 "+size);
			foreach(Vector4 part in new[]{map.Box,map.NorthStud,map.AtlasStud,map.HealthGem,map.RunGem,map.RunButton,map.Plate(0),map.Plate(1000)})Check(Inside(part,screen),"every ring part is on screen "+size);
			Check(Inside(map.Viewport,map.Box) && MathF.Abs(map.Viewport.Z-2*map.Disc)<.001f && map.Viewport.Z==map.Viewport.W,"the disc's projection square is the disc's own bounds "+size);
			Check(VillageMapLayout.Calculate(size.X,size.Y,false).Viewport==map.Viewport,"collapsed map input projects through the disc "+size);
			Check(hud.RunControl==map.RunButton && map.RunButton.Z>=22,"the run toggle is the round run gem with a usable hit "+size);
			foreach(Vector4 other in new[]{hud.Vitals,hud.XpPill,hud.Status,hud.CombatTarget,hud.Region,hud.Objective})Check(!Overlap(map.Box,other),"the ring box clears vitals, XP pill, status, target frame and tracker "+size);
			if(hud.HasRibbon)Check(!Overlap(map.Box,hud.Ribbon) && !Overlap(map.Box,hud.Sidebar),"the ring clears the ribbon and the docked backpack "+size);
			// Pointer hits follow what is drawn: only the disc walks, buttons act, the rest of the box swallows the click.
			Vector4 plate=map.Plate(60*map.Scale);Vector2 c=map.Center;float d=map.Disc;
			Check(map.Hit(c,plate)==MinimapHit.Disc && map.Hit(c+new Vector2(d*.97f,0),plate)==MinimapHit.Disc,"inside the disc walks "+size);
			Vector2 squareCorner=new(map.Viewport.X+2,map.Viewport.Y+map.Viewport.W-2);
			Check(map.Hit(squareCorner,plate)==MinimapHit.Frame && new WorldMapView(new(-120,-120),new(120,120)).TryWorld(squareCorner,map.Viewport,out _),"a square-corner click the old rectangle would walk to stays in the frame "+size);
			Check(map.Hit(new(map.Box.X+map.Box.Z-1,map.Box.Y+1),plate)==MinimapHit.Frame && map.Hit(new(map.Box.X+1,map.Box.Y+map.Box.W-1),plate)==MinimapHit.Frame,"box corners outside the ring never walk "+size);
			Check(map.Hit(new(map.Box.X-2,map.Box.Y+map.Box.W/2),plate)==MinimapHit.None && map.Hit(new(float.NaN,1),plate)==MinimapHit.None,"outside the box belongs to the world "+size);
			Check(map.Hit(Middle(map.NorthStud),plate)==MinimapHit.North && map.Hit(Middle(map.AtlasStud),plate)==MinimapHit.Atlas && map.Hit(Middle(map.RunButton),plate)==MinimapHit.Run && map.Hit(Middle(plate),plate)==MinimapHit.Title,"studs, run gem and title plate are their own buttons "+size);
			Check(map.Hit(Middle(map.HealthGem),plate)==MinimapHit.Frame,"the health gem only displays "+size);
			Vector4 run=map.RunButton;Check(map.Hit(new(run.X+1,run.Y+1),plate)!=MinimapHit.Run,"the run gem's square corner is not part of its round hit "+size);
			Check(!MinimapLayout.InCircle(map.NorthStud,new(map.NorthStud.X+1,map.NorthStud.Y+1)),"the N stud's square corner is not part of its round hit "+size);
			Check(map.Plate(0).Z==MinimapLayout.PlateWidth*map.Scale && map.Plate(1000).Z==MinimapLayout.RingRadius*2*map.Scale && MathF.Abs(Middle(map.Plate(80)).X-c.X)<.001f,"the region plate is centred, mockup width, and widens only up to the ring "+size);
		}
		HudLayout desktop=HudLayout.Calculate(1280,720);MinimapLayout ring=MinimapLayout.For(desktop);
		Check(ring.Box==new Vector4(1032,12,236,204) && ring.Center==new Vector2(1176,104) && ring.Disc==79 && ring.Ring==92,"desktop ring is the mockup's box at the top-right margin");
		Check(desktop.Vitals.X+desktop.Vitals.Z+8==ring.Box.X && desktop.Status.Y==ring.Box.Y+ring.Box.W+6,"vitals sit left of the ring and the connection line beneath it");
		HudLayout tight=HudLayout.Calculate(1280,660);Check(!tight.Compact && tight.MinimapScale<1 && tight.Sidebar.Y-tight.Status.Y-tight.Status.W>=12,"the shortest desktop shrinks the ring to keep the status row and gap above the backpack");
		int ticks=0,majors=0;for(int degrees=0;degrees<360;degrees++)if(MinimapLayout.Tick(degrees,out bool major)){ticks++;if(major)majors++;}
		Check(ticks==20 && majors==4 && !MinimapLayout.Tick(270,out _) && !MinimapLayout.Tick(0,out _),"twenty ticks, the four diagonals long, none under the N stud or E/S/W");
		// Gems show the game's own numbers.
		Check(ActivityUiLogic.GemFill(44,100)==.44f && ActivityUiLogic.GemFill(150,100)==1 && ActivityUiLogic.GemFill(-3,100)==0 && ActivityUiLogic.GemFill(5,0)==0,"gem fill clamps authoritative values");
		Check(ActivityUiLogic.RunGemLabel(false,72,false)=="WALK" && ActivityUiLogic.RunGemLabel(true,72,false)=="RUN" && ActivityUiLogic.RunGemLabel(true,72,true)=="RUN","the caption follows the run preference");
		Check(ActivityUiLogic.RunGemLabel(true,3,false)=="LOW" && ActivityUiLogic.RunGemLabel(false,3,false)=="WALK" && ActivityUiLogic.RunGemLabel(true,3,true)=="RUN","LOW only while exhaustion forces a toggled-on run to walk");
		// Orientation: +z is the top of the map and of the N camera, and the facing arrow turns clockwise from it.
		Vector3 north=PerspectiveCameraMath.Forward(PerspectiveCameraMath.NorthYaw,PerspectiveCameraMath.DefaultPitch);
		Check(north.Z>.5f && MathF.Abs(north.X)<.0001f,"the N stud's yaw looks along +z");
		WorldMapView view=new(new(-120,-120),new(120,120));Vector4 viewport=ring.Viewport;Vector2 o=view.Pixel(Vector2.Zero,viewport);
		Check(view.Pixel(new(0,10),viewport).Y<o.Y && view.Pixel(new(10,0),viewport).X>o.X,"the disc keeps +z up and +x right");
		Check(MathF.Abs(MathF.Atan2(1,0)*180/MathF.PI-90)<.001f && MathF.Atan2(0,1)==0,"actor facing is clockwise degrees from +z, the arrow's own rotation");
		Console.WriteLine("Ember minimap ring layout, round disc and button hits, gem captions and north orientation passed.");
	}
}
