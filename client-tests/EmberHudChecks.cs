using System.Numerics;
using System.Text;

// Ember forge Phase 3, screen 1: ribbon, XP pill, story tracker, activity card, chat runs and shortcuts.
static class EmberHudChecks
{
	private static void Check(bool value,string message){if(!value)throw new Exception("Ember HUD: "+message);}
	private static bool Overlap(Vector4 a,Vector4 b)=>a.Z>0 && a.W>0 && b.Z>0 && b.W>0 && a.X<b.X+b.Z && b.X<a.X+a.Z && a.Y<b.Y+b.W && b.Y<a.Y+a.W;
	private static bool Inside(Vector4 inner,Vector4 outer)=>inner.X>=outer.X && inner.Y>=outer.Y && inner.X+inner.Z<=outer.X+outer.Z && inner.Y+inner.W<=outer.Y+outer.W;
	public static void Run()
	{
		Vector2[] sizes={new(574,323),new(640,360),new(834,469),new(1016.875f,571.93f),new(1280,660),new(1280,720),new(1720,720),new(2560,1440),new(800,900)};
		foreach(Vector2 size in sizes)
		{
			HudLayout hud=HudLayout.Calculate(size.X,size.Y);Vector4 screen=new(0,0,size.X,size.Y);
			Check(hud.HasRibbon==(!hud.Compact && !hud.Tiny),"ribbon only replaces the desktop tab row "+size);
			if(hud.HasRibbon)
			{
				Check(Inside(hud.Ribbon,screen) && hud.Ribbon.W==HudLayout.RibbonHeight,"ribbon fits the viewport "+size);
				for(int i=0;i<HudLayout.RibbonButtons;i++)
				{
					Vector4 slot=hud.RibbonSlot(i);Check(Inside(slot,hud.Ribbon) && slot.Z==40 && slot.W==40,"ribbon button "+i+" is a 40 unit cell inside the ribbon "+size);
					for(int j=0;j<i;j++)Check(!Overlap(slot,hud.RibbonSlot(j)),"ribbon buttons are disjoint "+size);
					foreach(Vector4 other in new[]{hud.Sidebar,hud.Map,hud.Status,hud.Vitals})Check(!Overlap(slot,other),"ribbon button "+i+" stays clear of map, status, vitals and backpack "+size);
				}
				Check(hud.RibbonDivider.Y>hud.RibbonSlot(6).Y+40 && hud.RibbonDivider.Y<hud.RibbonSlot(7).Y,"divider separates the panels from Close all and Hide "+size);
				int[] mapped={0,1,3,2};for(int tab=0;tab<4;tab++)Check(hud.Tab(tab)==hud.RibbonSlot(mapped[tab]),"dock tab "+tab+" is its ribbon button "+size);
				Check(hud.SessionToggle==hud.RibbonSlot(6),"menu sits on the ribbon "+size);
				Check(!Overlap(hud.Bottom,hud.Sidebar) && hud.Bottom.Z<=500,"chat keeps the mockup's 500 unit width and clears the backpack "+size);
			}
			else for(int tab=0;tab<4;tab++)Check(hud.Tab(tab).Z>=36,"compact and tiny keep their worded tab row "+size);
			Vector4 pill=hud.XpPill;
			if(pill.Z>0)
			{
				Check(pill.Z>=HudLayout.XpPillMinimum && pill.W==HudLayout.XpPillHeight && Inside(pill,screen),"XP pill has a usable width "+size);
				foreach(Vector4 other in new[]{hud.CombatTarget,hud.Vitals,hud.Map,hud.Region,hud.Objective,hud.Status})Check(!Overlap(pill,other),"XP pill never collides with the target frame, vitals, map or tracker "+size);
				Check(hud.CombatTarget.Y>=pill.Y+pill.W,"combat target frame sits beneath the XP pill "+size);
			}
			if(hud.Tiny)Check(pill==default,"tiny HUD has no XP pill "+size);
			Vector4 card=ActivityUiLogic.Calculate(hud,true,false).Panel,brief=ActivityUiLogic.Calculate(hud,true,true).Panel;
			if(ActivityUiLogic.BottomCentre(hud).Z>0)
			{
				ChatLayout chat=ChatUiLogic.Layout(size.X,size.Y,false),more=ChatUiLogic.Layout(size.X,size.Y,true);
				foreach(Vector4 panel in new[]{card,brief})
				{
					Check(Inside(panel,screen) && panel.Y+panel.W==size.Y-12,"activity card sits on the bottom edge "+size);
					foreach(Vector4 other in new[]{chat.Panel,more.Panel,hud.Sidebar,hud.Ribbon,hud.CombatTarget})Check(!Overlap(panel,other),"bottom-centre activity card clears chat, backpack and ribbon "+size);
				}
			}
		}
		HudLayout desktop=HudLayout.Calculate(1280,720);
		Check(ActivityUiLogic.Calculate(desktop,true,false).Panel.X==1280/2-56,"activity card follows RsHud's left: 50% - 56");
		Check(desktop.XpPill==new Vector4(470,12,340,46) && desktop.CombatTarget==new Vector4(562,66,156,35),"desktop XP pill is the mockup's centred 340 unit pill above the target frame");
		Check(desktop.Objective.Z==HudLayout.TrackerWidth && desktop.Region==new Vector4(12,12,260,28),"desktop tracker uses the RsQuest 330 unit rail under the region name");
		Check(HudLayout.Calculate(640,360).XpPill==default,"a compact viewport without room drops the pill rather than overlapping");

		// Chat: All shows first, but every index keeps its wire audience.
		ChatLayout layout=ChatUiLogic.Layout(1280,720,false);
		Check(layout.Channel(3).X<layout.Channel(0).X && layout.Channel(0).X<layout.Channel(1).X && layout.Channel(1).X<layout.Channel(2).X,"RsChat order is All, Near, World, Party");
		Check(ChatUiLogic.Channel(3).Filter=="all" && ChatUiLogic.Channel(0).Wire=="nearby" && ChatUiLogic.Channel(2).Wire=="party","channel indices keep their audiences");
		Check(layout.Font==15 && layout.LineHeight==20 && layout.Lines==7 && layout.Panel.W<=224,"desktop chat uses the mockup's 15/20 type with seven rows");
		static float Measure(string text)=>text.Length*7f;
		SocialState history=new();
		history.Add(new(1,1,"chat","world",7,"Wren","anyone heading to the Copper Scar?",0));
		history.AddSystem("Equipped Bronze axe.");
		history.Add(new(2,2,"chat","nearby",8,"Zoë 🌿","héllo",0));
		history.Add(new(3,3,"chat","party",9,new string('W',40),"long names wrap into later rows",0));
		history.Add(new(4,4,"greet","nearby",8,"Mara","",1));
		var rows=ChatUiLogic.HistoryRows(history.Messages,"all",_=>false,1,140,Measure,1);
		ChatPage page=ChatUiLogic.Page(rows.ConvertAll(row=>row.Text),rows.Count,0);
		var runs=ChatUiLogic.Runs(rows,rows.Count,0);byte[] bytes=Encoding.UTF8.GetBytes(page.Text);
		string Span(ChatRun run)=>Encoding.UTF8.GetString(bytes,run.Start,run.Length);
		Check(runs[0].Tone==ChatTone.World && Span(runs[0])=="[W] Wren:","world tag and speaker are one coloured run");
		Check(runs[1].Tone==ChatTone.System && Span(runs[1])=="[System]","system lines colour their tag");
		Check(runs[2].Tone==ChatTone.Nearby && Span(runs[2])=="[N] Zoë 🌿:","runs count UTF-8 bytes, including accents and surrogate pairs");
		var party=runs.FindAll(run=>run.Tone==ChatTone.Party);
		Check(party.Count>=2 && string.Concat(party.ConvertAll(Span)).Replace(" ","")==("[P] "+new string('W',40)+":").Replace(" ",""),"a tag that wraps keeps its colour on each row it spans");
		Check(runs[^1].Tone==ChatTone.Greet && Span(runs[^1])=="Mara greets you.","greetings are one muted line");
		foreach(ChatRun run in runs)Check(run.Start>=0 && run.Length>0 && run.Start+run.Length<=bytes.Length && !Span(run).Contains('\n'),"runs stay inside one row");
		var tail=ChatUiLogic.Runs(rows,1,0);Check(tail.Count==1 && tail[0].Start==0 && tail[0].Tone==ChatTone.Greet,"runs restart at the first visible row of a page");
		var older=ChatUiLogic.Runs(rows,1,rows.Count-1);Check(older.Count==1 && older[0]==runs[0] ,"a scrolled page colours its own rows");
		history.Add(new(5,5,"chat","nearby",8,"Odd","x",0));var broken=new List<ChatVisualRow>{new(9,0,"[N] A\uD800:",0,ChatTone.Nearby,7)};
		Check(ChatUiLogic.Runs(broken,1,0)[0].Length==Encoding.UTF8.GetByteCount("[N] A\uD800:"),"a lone surrogate counts as its replacement bytes instead of throwing");

		// Story tracker: the game's four real stages, never more.
		var stage1=QuestTracker.Rows(true,true,1,"Smelt copper bars","At the furnace: 2 ore + 1 log per bar",false);
		Check(stage1.Count==4 && stage1[0]==new TrackerRow("Repair Willowmere","",TrackerRowState.Done) && stage1[1].State==TrackerRowState.Current && stage1[1].Hint.Length>0 && stage1[3]==new TrackerRow("Return to Elowen","",TrackerRowState.Upcoming),"main story shows done, current and upcoming stages");
		Check(QuestTracker.Heading(true,true,1,"")=="A Light in the Mire" && QuestTracker.Heading(true,true,4,"")=="Village protector" && QuestTracker.Heading(true,false,0,"Tamsin's bread")=="Tamsin's bread","tracker heading names the tracked story");
		Check(QuestTracker.Rows(true,true,4,"Supply the village","Gather logs 0/3",false).Count==1 && QuestTracker.Rows(true,false,0,"Bread","Bring 2",false).Count==1,"supply loop and local stories show only their real current goal");
		Check(QuestTracker.Rows(false,true,2,"x","y",false)[0].Hint=="Reconnect to continue your adventure.","offline tracker keeps the reconnect line");
		Check(QuestTracker.Rows(true,true,1,"a","b",true).Count==1,"compact tracker keeps one goal");
		foreach(Vector2 size in sizes)
		{
			HudLayout hud=HudLayout.Calculate(size.X,size.Y);if(hud.Tiny)continue;
			Vector4 rect=QuestTracker.Rect(hud,QuestTracker.Rows(true,true,1,"a","b",hud.Compact));
			Check(Inside(rect,hud.Objective) && QuestTracker.Height(QuestTracker.Rows(true,true,1,"a","b",hud.Compact),hud.Compact)<=hud.Objective.W,"tracker content fits its rail "+size);
		}

		// XP pill: only an observed authoritative gain names a skill.
		XpPillTracker xp=new();xp.Observe(new[]{120,0,0,0});Check(xp.Skill==-1,"the first snapshot is a baseline, not a gain");
		xp.Observe(new[]{130,0,0,0});Check(xp.Skill==0 && xp.Gain==10 && xp.GainRemaining==XpPillTracker.GainSeconds,"a woodcutting gain selects it");
		xp.Observe(new[]{130,20,0,0});Check(xp.Skill==1 && xp.Gain==20,"the most recent gain wins");
		xp.Tick(1);Check(MathF.Abs(xp.GainRemaining-1.5f)<.0001f,"the gain label fades on its own timer");xp.Tick(float.NaN);xp.Tick(5);Check(xp.GainRemaining==0,"timer clamps");
		xp.Reset();xp.Observe(new[]{500,0,0,0});Check(xp.Skill==-1,"reconnect re-baselines instead of reporting the whole total");
		int[] thresholds=new int[20];for(int i=0;i<20;i++)thresholds[i]=25*i*(i+1);
		Check(XpPillTracker.Progress(120,2,thresholds)=="120 / 150 XP" && XpPillTracker.Progress(9999,20,thresholds)=="9999 XP / Mastered","pill reads XP toward the next threshold and the cap");

		// Shortcuts (decision 2).
		Check(HudShortcuts.Typing(true,false,false) && HudShortcuts.Typing(false,true,false) && !HudShortcuts.Typing(false,false,false),"chat and name editing capture letters");
		Check(HudShortcuts.CloseAll(true,true,false) && !HudShortcuts.CloseAll(true,false,false) && !HudShortcuts.CloseAll(true,true,true),"Shift+Esc closes all unless typing");
		Check(HudShortcuts.OpensMenu(true,false,false,false,false) && !HudShortcuts.OpensMenu(true,false,false,true,false),"Esc opens the menu only when nothing was open");
		Check(!HudShortcuts.OpensMenu(true,true,false,false,false) && !HudShortcuts.OpensMenu(true,false,true,false,false) && !HudShortcuts.OpensMenu(true,false,false,false,true),"Shift, typing and hidden UI never open the menu");
		Check(HudShortcuts.Panel(true,false,false) && !HudShortcuts.Panel(true,true,false) && !HudShortcuts.Panel(true,false,true),"B, G and P act only outside text entry and hidden UI");
		Check(HudShortcuts.ToggleHidden(true,false) && !HudShortcuts.ToggleHidden(true,true),"F10 never fires while typing");
		Check(!HudShortcuts.PointerOnHud(true,false,true) && HudShortcuts.PointerOnHud(true,true,false) && HudShortcuts.PointerOnHud(false,false,true),"hidden UI gives every pointer to the world except the restore button");
		Check(Inside(HudShortcuts.RestoreButton(desktop),new(0,0,1280,720)) && !Overlap(HudShortcuts.RestoreButton(desktop),HudShortcuts.HiddenToast(desktop,330)),"restore button and toast fit");
		Console.WriteLine("Ember HUD ribbon, XP pill, tracker, bottom-centre activity card, coloured chat runs and shortcuts passed.");
	}
}
