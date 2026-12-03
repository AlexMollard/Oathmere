using System.Numerics;

static class HudChecks
{
	public static void Run()
	{
		static void Check(bool ok,string why) {if(!ok) throw new Exception(why);}
		static bool Overlap(Vector4 a,Vector4 b)=>a.X<b.X+b.Z && b.X<a.X+a.Z && a.Y<b.Y+b.W && b.Y<a.Y+a.W;
		foreach(var size in new[]{new Vector2(1136,639),new Vector2(834,469),new Vector2(574,323),new Vector2(2560,1421)})
		{
			HudLayout layout=HudLayout.Calculate(size.X,size.Y);
			BackpackLayout bag=InventoryUiLogic.Layout(size.X,size.Y);Check(bag.Weapon==layout.Equipment,"equipment render/input and qualification geometry agree");
			foreach(Vector4 rect in new[]{layout.Sidebar,layout.Map,layout.Region,layout.Objective,layout.Bottom,layout.Content,layout.SkillDetails,layout.Equipment,layout.HealthBar}) Check(rect.X>=0 && rect.Y>=0 && rect.X+rect.Z<=size.X && rect.Y+rect.W<=size.Y,"polished HUD bounds "+size+" "+rect);
			Check(!Overlap(layout.Sidebar,layout.Bottom) && !Overlap(layout.Sidebar,layout.Objective) && !Overlap(layout.Map,layout.Region) && !Overlap(layout.Map,layout.Objective),"major panels do not overlap "+size);
			for(int i=0;i<28;i++)
			{
				// Ember wells (RsBag) are 51:44 and hold a square icon; the old square cell kept a 22 unit icon.
				Vector4 slot=layout.Slot(i);Check(slot.W==layout.SlotSize && slot.Z>=slot.W && bag.Icon(i).Z==bag.Icon(i).W && bag.Icon(i).Z>=20,"readable inventory icon in an RsBag well "+size);
				Check(bag.Slot(i)==slot,"slot render/input and qualification geometry agree");
				Check(slot.X>=layout.Sidebar.X && slot.X+slot.Z<=layout.Sidebar.X+layout.Sidebar.Z && slot.Y+slot.W<=layout.Sidebar.Y+layout.Sidebar.W,"all28 slots fit "+size);
				for(int tab=0;tab<3;tab++) Check(!Overlap(slot,layout.Tab(tab)),"tabs never overlap item hit targets");
				for(int j=0;j<i;j++) Check(!Overlap(slot,layout.Slot(j)),"slot hit targets are disjoint");
			}
			for(int i=0;i<3;i++) {Check(layout.Control(i).Z>=40,"controls retain useful width");for(int j=0;j<i;j++) Check(!Overlap(layout.Control(i),layout.Control(j)),"simultaneously visible connection controls never overlap");}
			Check(layout.SkillDetails.W>=80 && layout.Content.W>=180,"skill and journal text have usable height");
		}
		Check(HudLayout.HealthFill(50,100)==.5f && HudLayout.HealthFill(1000,100)==1 && HudLayout.HealthFill(-1,100)==0 && HudLayout.HealthFill(1,0)==0,"HP fill follows authoritative bounded health");
		for(int stage=0;stage<5;stage++) Check(HudLayout.ObjectiveCopy(stage).Split('\n').Length==2 && HudLayout.ObjectiveCopy(stage).Length<70,"objective is concise and distinct from full journal");
		Check(!HudLayout.ShowWorldLabel(601,0) && HudLayout.ShowWorldLabel(601,601) && HudLayout.ShowWorldLabel(202,0,true),"props are hover-only and active combat can show enemy health");
		Check(HudTheme.Body!=HudTheme.Inset && HudTheme.Trim!=HudTheme.Accent && HudTheme.Text!=HudTheme.Muted && HudTheme.Health!=HudTheme.Error,"theme retains visible surface and state distinctions");
		Check(HudTheme.Accent==new Vector4(250/255f,140/255f,66/255f,1) && HudTheme.Text==new Vector4(233/255f,227/255f,220/255f,1),"palette is the Ember forge ember accent and ash text");
		foreach(Vector4 panel in new[]{new Vector4(0,0,180,90),new Vector4(12.5f,40,300,420),new Vector4(5,5,6,6)})
		{
			static bool Inside(Vector4 inner,Vector4 outer)=>inner.X>=outer.X && inner.Y>=outer.Y && inner.X+inner.Z<=outer.X+outer.Z && inner.Y+inner.W<=outer.Y+outer.W;
			Vector4 trim=HudTheme.PanelTrim(panel),body=HudTheme.PanelBody(panel),grain=HudTheme.PanelGrain(panel);
			Check(Inside(trim,panel) && Inside(body,trim) && Inside(grain,body) && Inside(HudTheme.PanelHighlight(panel),body),"skin layers nest inside the panel's hit rectangle "+panel);
			if(panel.Z>8)Check(trim.X-panel.X==1 && body.X-trim.X==2 && grain.X-body.X==1,"outline stack is 1 dark, 2 iron, 1 dark "+panel);
			for(int corner=0;corner<4;corner++){Vector2 stud=HudTheme.StudCenter(panel,corner);Check(MathF.Abs(stud.X-panel.X-(corner is 1 or 2 ? panel.Z : 0))==HudTheme.BodyInset && MathF.Abs(stud.Y-panel.Y-(corner>=2 ? panel.W : 0))==HudTheme.BodyInset,"stud "+corner+" sits on its own corner");}
		}
		Check(HudTheme.HasStuds(new(0,0,180,90)) && !HudTheme.HasStuds(new(0,0,60,60)),"only window-sized panels carry rune studs");
		Vector4 button=new(10,10,120,24);Check(HudTheme.ButtonBody(button)==new Vector4(11,11,118,22) && HudTheme.ButtonLabel(button)==new Vector4(13,13,114,18),"button stroke and label inset");
		Vector4 track=new(0,0,300,32),previous=default;
		for(int i=0;i<3;i++){Vector4 segment=HudTheme.Segment(track,3,i);Check(segment.Z>0 && segment.Y==3 && segment.W==26,"segment fills its track height");if(i>0)Check(MathF.Abs(segment.X-previous.X-previous.Z-3)<.001f,"segments keep a 3 unit gap");previous=segment;}
		Check(MathF.Abs(previous.X+previous.Z-297)<.001f,"last segment ends at the track's inner padding");
		Check(HudTheme.ProgressFill(track,.5f)==new Vector4(0,0,150,32) && HudTheme.ProgressFill(track,2).Z==300 && HudTheme.ProgressFill(track,float.NaN).Z==0,"progress fill clamps to its track");
		Check(HudTheme.Octagon.X==8 && HudTheme.PillRadius(new(0,0,40,16))==8,"octagon slots and pill chips");
		foreach(float width in new[]{900f,1017f,1280f})foreach(float height in new[]{568f,570f,572f,620f,635f,636f,640f,656f,659f,660f,664f})
		{
			HudLayout fit=HudLayout.Calculate(width,height);Check(!Overlap(fit.Map,fit.Sidebar),"minimap and bag never compete for the same screen pixels "+width+"x"+height);
			Vector4 status=fit.Status;Check(!Overlap(status,fit.Sidebar),"all status ink below the minimap clears the backpack "+width+"x"+height);
			if(!fit.Compact)Check(fit.Sidebar.Y-status.Y-status.W>=12,"desktop stack reserves its full status row and twelve-unit gap");
			for(int tab=0;tab<4;tab++){Check(!Overlap(fit.Map,fit.Tab(tab)),"map cannot steal a visible tab click "+width+"x"+height);Check(!Overlap(status,fit.Tab(tab)),"status label cannot cover tab text "+width+"x"+height);}
			Check(VillagePresentation.Layout(width,height).Compact==fit.Compact,"all HUD presentations share the same dock fit policy");
			Check(ChatUiLogic.Layout(width,height,false).Font==(fit.Compact ? 12 : fit.HasRibbon ? 15 : 14),"chat typography follows shared responsive fit");
		}
		HudLayout actual=HudLayout.Calculate(1016.875f,571.93f);Check(actual.Compact && !Overlap(actual.Map,actual.Tab(1)),"actual DPR2 social viewport gives Skills an exclusive visible hit rectangle");
		Check(!HudLayout.Calculate(1280,660).Compact && HudLayout.Calculate(1280,659).Compact,"desktop switches exactly at its measured map-status-gap-backpack fit boundary");
		foreach(float height in new[]{469f,572f,620f})Check(ChatUiLogic.Layout(1017,height,false).Lines==7 && ChatUiLogic.Layout(1017,height,true).Lines==12,"medium-height compact docks retain useful7/12chat rows");
		foreach(float height in new[]{323f,360f,469f,572f})Check(ChatUiLogic.Layout(1017,height,true).Panel.Y>=148,"expanded compact history clears the actual work/danger panel");
		HudLayout desktop=HudLayout.Calculate(1280,720);Check(desktop.Sidebar.Z==224 && desktop.SlotSize==42,"desktop bag keeps the approved compact footprint and readable items");
		Console.WriteLine("Polished HUD square grids, supported canvas bounds, panel/hit safety, text space, health/objectives and hover labels passed.");
	}
}
