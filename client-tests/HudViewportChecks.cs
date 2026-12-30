using System.Numerics;

static class HudViewportChecks
{
	public static void Run()
	{
		static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
		Vector2 reference=HudViewport.Reference;var baseline=HudLayout.Calculate(reference.X,reference.Y);
		foreach(Vector2 physical in new[]{new Vector2(640,360),new Vector2(1280,720),new Vector2(1920,1080),new Vector2(2560,1440),new Vector2(3440,1440)})
		{
			HudViewport view=HudViewport.FromScreen(physical);
			float expected=MathF.Max(1,MathF.Min(physical.X/reference.X,physical.Y/reference.Y));
			Check(view.Scale==expected,"HUD uses a uniform reference scale without shrinking compact canvases "+physical);
			Check(Vector2.Distance(view.Size,physical/expected)<.001,"HUD dimensions stay logical "+physical);
			HudLayout layout=HudLayout.Calculate(view.Size.X,view.Size.Y);
			if(physical==new Vector2(640,360))Check(layout.Compact,"compact branch survives");
			if(physical.X/physical.Y==1280f/720 && physical.Y>=reference.Y)Check(Vector4.Distance(layout.Sidebar,baseline.Sidebar)<.01,"reference layout is identical at larger outputs");
			Vector4 slot=layout.Slot(0),screenSlot=view.CanvasToScreen(slot);
			Vector2 pointer=new(screenSlot.X+screenSlot.Z/2,screenSlot.Y+screenSlot.W/2);
			Check(Vector2.Distance(view.ScreenToCanvas(pointer),new(slot.X+slot.Z/2,slot.Y+slot.W/2))<.001,"inventory hit/drag pointer roundtrip");
			Check(Vector4.Distance(view.ScreenToCanvas(screenSlot),slot)<.001,"logical popup/label obstacles match physical rects");
			Check(view.SamePhysicalSize(HudViewport.FromScreen(physical)),"resize detection is stable across repeated frames");
			Check(!view.SamePhysicalSize(HudViewport.FromScreen(physical+new Vector2(1,0))),"actual physical resize is detected even when logical reference is unchanged");
			if(physical==new Vector2(2560,1440))Check(Vector4.Distance(screenSlot,baseline.Slot(0)*expected)<.01 && 13*view.Scale is >22 and <23,"slots and text grow together at 1440p");
			if(physical==new Vector2(3440,1440))Check(MathF.Abs(view.Size.Y-reference.Y)<.01f && view.Size.X>reference.X*1.3f,"ultrawide keeps extra width");
			VillageMapLayout map=VillageMapLayout.Calculate(view.Size.X,view.Size.Y,true);
			var worldMap=new WorldMapView(new(-200,-200),new(200,200));Vector2 destination=new(12,-18);
			Vector2 mapPixel=view.CanvasToScreen(worldMap.Pixel(destination,map.Viewport));
			Check(worldMap.TryWorld(view.ScreenToCanvas(mapPixel),map.Viewport,out Vector2 selected) && Vector2.Distance(selected,destination)<.001,"scaled atlas click preserves world destination");
			Vector2 zoomPixel=view.CanvasToScreen(worldMap.Pixel(Vector2.Zero,map.Viewport));
			worldMap.ZoomAt(2,view.ScreenToCanvas(zoomPixel),map.Viewport);
			Check(worldMap.TryWorld(view.ScreenToCanvas(zoomPixel),map.Viewport,out selected) && selected.Length()<.001,"zoom anchor remains under physical pointer");
			Vector2 delta=new(20,-15);worldMap.Pan(view.ScreenToCanvas(view.CanvasToScreen(delta)),map.Viewport);
			ChatLayout chat=ChatUiLogic.Layout(view.Size.X,view.Size.Y,true);
			Vector2 chatPoint=view.CanvasToScreen(new Vector2(chat.Input.X+chat.Input.Z/2,chat.Input.Y+chat.Input.W/2));
			Check(view.ScreenToCanvas(chatPoint).X>=chat.Input.X && view.ScreenToCanvas(chatPoint).Y>=chat.Input.Y,"chat stays in same logical coordinate space");
			Vector2 projected=physical*new Vector2(.4f,.5f),anchor=view.ScreenToCanvas(projected);
			var requests=new[]{new SocialLabelRequest(1,anchor,new(210,25),new(270,40),0),new SocialLabelRequest(2,anchor,new(210,25),new(270,40),1)};
			var placed=SocialLabelLayout.Place(requests,new(layout.Sidebar.X-4,view.Size.Y),Array.Empty<Vector4>());
			Check(placed.Count==2,"scaled social groups fit supported viewport");
			foreach(var label in placed)
			{
				Vector2 center=new(label.Speech.X+label.Speech.Z/2,label.Speech.Y+label.Speech.W/2);
				Vector2 physicalOffset=view.CanvasToScreen(center)-projected;
				Check(Vector2.Distance(view.ScreenToCanvas(projected+physicalOffset),center)<.001,"WorldLabel physical offset agrees with logical grouped placement");
				Check(SocialLabelLayout.Hit(label.Speech,view.ScreenToCanvas(projected+physicalOffset)),"scaled speech hit rect follows displayed label");
			}
			Check(PerspectiveCameraMath.TryRay(physical*.37f,physical,new(0,10,10),35,38,45,out Vector3 ray),"physical world ray valid");
			Check(PerspectiveCameraMath.TryRay(new Vector2(1280,720)*.37f,new(1280,720),new(0,10,10),35,38,45,out Vector3 baseRay),"reference ray valid");
			if(physical.X/physical.Y==1280f/720)Check(Vector3.Distance(ray,baseRay)<.00001,"equal normalized clicks retain world rays at every HUD scale");
		}
		Check(HudViewport.FromScreen(new(float.NaN,0)).Size==new Vector2(1280,720),"unresolved first frame uses finite authored reference fallback");
		foreach(Vector2 css in new[]{new Vector2(574,323),new Vector2(640,360),new Vector2(1280,720),new Vector2(1720,720),new Vector2(1920,1080)})
		foreach(float density in new[]{.75f,1f,1.25f,2f})
		{
			HudViewport baselineDisplay=HudViewport.FromScreen(css),actual=HudViewport.FromScreen(css*density,density);
			Check(Vector2.Distance(actual.Size,baselineDisplay.Size)<.001,"same CSS canvas keeps the same logical layout at fractional/DPR2 density "+css+" "+density);
			Check(MathF.Abs(13*actual.Scale/density-13*baselineDisplay.Scale)<.001,"body font keeps display-point readability at every density");
			Vector4 baselineSlot=HudLayout.Calculate(baselineDisplay.Size.X,baselineDisplay.Size.Y).Slot(0),actualSlot=HudLayout.Calculate(actual.Size.X,actual.Size.Y).Slot(0);
			Check(Vector4.Distance(actual.CanvasToScreen(actualSlot)/density,baselineDisplay.CanvasToScreen(baselineSlot))<.001,"inventory rectangles occupy the same CSS points across densities");
			Vector2 physicalHit=actual.CanvasToScreen(new Vector2(actualSlot.X+actualSlot.Z/2,actualSlot.Y+actualSlot.W/2));
			Check(Vector2.Distance(actual.ScreenToCanvas(physicalHit),new(actualSlot.X+actualSlot.Z/2,actualSlot.Y+actualSlot.W/2))<.001,"density-aware hit math remains paired with physical probes");
			if(css.Y<=360)Check(HudLayout.Calculate(actual.Size.X,actual.Size.Y).Compact,"compact CSS canvas stays compact at high density");
		}
		foreach(float invalid in new[]{0f,-1f,float.NaN,float.PositiveInfinity,float.NegativeInfinity})
			Check(HudViewport.FromScreen(new(640,360),invalid)==HudViewport.FromScreen(new(640,360)),"invalid density falls back to one");
		Console.WriteLine("HUD viewport scale, physical rays, compact/ultrawide layouts and stable resize passed.");
	}
}
