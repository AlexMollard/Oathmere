using System.Numerics;

static class ApprovedHudChecks
{
	private static void Check(bool value,string message){if(!value)throw new Exception("Approved UI: "+message);}
	private static bool Overlap(Vector4 a,Vector4 b)=>a.X<b.X+b.Z && b.X<a.X+a.Z && a.Y<b.Y+b.W && b.Y<a.Y+a.W;
	public static void Run()
	{
		HudLayout hud=HudLayout.Calculate(1280,720);
		string? Name(string id)=>id=="bronze_pickaxe" ? "Bronze pickaxe" : null;
		Check(InventoryUiLogic.EquipmentFeedback("Equipped bronze_pickaxe.",Name)=="Equipped Bronze pickaxe.","system equipment receipt uses authored item display name");
		Check(InventoryUiLogic.EquipmentFeedback("Unequipped bronze_pickaxe.",Name)=="Unequipped Bronze pickaxe.","known item unequip receipt uses same authored display name");
		foreach(string copy in new[]{"Unequipped weapon.","Equipped unknown_item.","Traveller: Equipped bronze_pickaxe.","Equipped bronze_pickaxe. Hello","Equipped bronze_pickaxe","I named my axe bronze_pickaxe."})Check(InventoryUiLogic.EquipmentFeedback(copy,Name)==copy,"unrecognized feedback and prose remain verbatim");
		Check(hud.Map.X>960 && hud.Map.Y<24,"minimap belongs in upper right");
		// Ember forge (RsPlay): the backpack docks in the lower right, immediately left of the ribbon (was Sidebar.X>1000).
		Check(hud.Sidebar.Y>240 && hud.HasRibbon && hud.Sidebar.X+hud.Sidebar.Z+HudLayout.RibbonDockGap==hud.Ribbon.X && hud.Ribbon.X+hud.Ribbon.Z==1280-12,"backpack belongs in lower right beside the ribbon");
		Check(hud.Objective.X<24 && hud.Objective.Y<120,"objectives belong in upper left");
		ChatLayout chat=ChatUiLogic.Layout(1280,720,false),expanded=ChatUiLogic.Layout(1280,720,true);
		Check(chat.Lines>=7 && expanded.Lines>=12 && chat.Font>=12,"chat shows useful readable history");
		// RsChat's 500x236 board plus the inward 4 unit outline (was W<=224).
		Check(chat.Panel.Z>=480 && chat.Panel.W<=244,"default chat is short and wide");
		Check(!Overlap(chat.Panel,hud.Sidebar) && !Overlap(hud.Map,hud.Sidebar),"persistent docks have disjoint bounds");
		foreach(Vector2 size in new[]{new Vector2(574,323),new Vector2(640,360),new Vector2(1280,720),new Vector2(2560,1440)})
		{
			HudLayout modalHud=HudLayout.Calculate(size.X,size.Y);
			foreach(bool more in new[]{false,true})
			{
				ChatLayout full=ChatUiLogic.Layout(size.X,size.Y,more);ChatDockLayout dock=ChatUiLogic.Dock(modalHud,full,true);
				Check(!dock.HistoryVisible,"large modals suppress both default and expanded chat history");
				Check(!dock.Visible || !Overlap(dock.Panel,modalHud.Detail),"visible collapsed chat never covers modal content/actions");
				Check(dock.Visible!=modalHud.Compact && dock.HeaderVisible==dock.Visible,"compact full-screen modals hide the dock; desktop retains safe Menu/Stop");
				ChatDockLayout restored=ChatUiLogic.Dock(modalHud,full,false);Check(restored.HistoryVisible && restored.Input==full.Input && restored.Panel==full.Panel,"closing modal restores the exact full social layout");
			}
		}
		Check(ChatUiLogic.ResumeFromModal(true,true,false,false,false) && ChatUiLogic.ResumeFromModal(true,false,true,false,false),"Enter or collapsed input click returns from modal to chat");
		Check(!ChatUiLogic.ResumeFromModal(true,true,false,true,false) && !ChatUiLogic.ResumeFromModal(true,true,false,false,true),"name editor and submitted text keep Enter precedence");
		Check(!ChatUiLogic.Dock(hud,chat,true,true).Visible,"full-screen Atlas never receives a chat overlay over route controls");
		// Ember forge budget (was 30% over bag, chat, map, vitals, region and a 60-unit tracker box): the opaque docks,
		// now including the ribbon and XP pill, stay within 32%; the story tracker is a fading rail without a backing panel.
		// The minimap counts its drawn ring, gems, studs and plate rather than its transparent 236x204 box.
		float area=hud.Sidebar.Z*hud.Sidebar.W+chat.Panel.Z*chat.Panel.W+MinimapLayout.For(hud).OpaqueArea+hud.Vitals.Z*hud.Vitals.W+hud.Ribbon.Z*hud.Ribbon.W+hud.XpPill.Z*hud.XpPill.W;
		Check(area/(1280*720)<=.32f,"opaque persistent UI occupies no more than 32 percent of reference viewport");
		static float Measure(string text)=>text.Sum(c=>c=='W' ? 15f : c=='i' ? 3f : 7f);
		foreach(string message in new[]{new string('W',80),new string('i',160),"A very long traveller name: WWW iii WWW, all words must stay reachable."})
		{
			var rows=ChatUiLogic.WrapMeasured(message,140,Measure);
			Check(rows.All(row=>Measure(row)<=140),"chat wraps using actual proportional glyph widths");
			Check(string.Join("",rows).Replace(" ","")==message.Replace(" ",""),"wrapping preserves all message characters");
		}
		Check(ChatUiLogic.WrapMeasured(new string('W',80),140,Measure).Count>ChatUiLogic.WrapMeasured(new string('i',80),140,Measure).Count,"wide and narrow text have different measured row counts");
		SocialState history=new();for(ulong id=1;id<=64;id++)history.Add(new(id,id,"chat","nearby",7,"Mara","Message "+id,0));
		List<ChatVisualRow> Rows()=>ChatUiLogic.HistoryRows(history.Messages,"all",_=>false,1,400,Measure,history.HistoryVersion-(ulong)history.Messages.Count+1);
		var before=Rows();int oldOffset=20;ChatVisualRow anchor=before[before.Count-7-oldOffset];
		history.Add(new(65,65,"chat","nearby",7,"Mara","A new message while reading earlier history",0));history.AddSystem("A repeated notice");history.AddSystem("A repeated notice");
		var after=Rows();int kept=ChatUiLogic.PreserveScroll(before,after,7,7,oldOffset);
		ChatVisualRow retained=after[after.Count-7-kept];Check(retained.Message==anchor.Message && retained.Part==anchor.Part,"new messages and front eviction preserve the reader's exact visual row anchor");
		Check(after[^1].Message!=after[^2].Message,"identical system notices have distinct local visual identities");
		Check(ChatUiLogic.PreserveScroll(before,after,7,7,0)==0,"readers already at latest keep following new messages");
		foreach(Vector2 size in new[]{new Vector2(574,323),new Vector2(640,360),new Vector2(834,469),new Vector2(1280,720),new Vector2(1720,720)})
		{
			HudLayout layout=HudLayout.Calculate(size.X,size.Y);
			ChatLayout small=ChatUiLogic.Layout(size.X,size.Y,false);
			Check(small.Lines>=3 && small.Font>=12,"compact chat has readable scrollable rows");
			for(int i=0;i<28;i++)
			{
				Vector4 slot=layout.Slot(i);
				Check(slot.W==layout.SlotSize && slot.Z>=slot.W && slot.W>=24,"inventory keeps legible RsBag wells, a little wider than tall");
				Check(slot.Y>=layout.Sidebar.Y+layout.Header && slot.Y+slot.W<=layout.Sidebar.Y+layout.Sidebar.W-24,"all seven inventory rows precede separate footer");
				for(int tab=0;tab<4;tab++)Check(!Overlap(slot,layout.Tab(tab)),"four dock actions never cover item cells");
			}
		}
		Console.WriteLine("Approved HUD composition, readable chat, four actions and28slot separation passed.");
	}
}
