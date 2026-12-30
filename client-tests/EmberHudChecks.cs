using System.Numerics;
using System.Text;

// Ember forge Phase 3, screen 1: ribbon, XP pill, story tracker, activity card, chat runs and shortcuts.
static class EmberHudChecks
{
	private static void Check(bool value,string message){if(!value)throw new Exception("Ember HUD: "+message);}
	private static bool Overlap(Vector4 a,Vector4 b)=>a.Z>0 && a.W>0 && b.Z>0 && b.W>0 && a.X<b.X+b.Z && b.X<a.X+a.Z && a.Y<b.Y+b.W && b.Y<a.Y+a.W;
	private static bool Inside(Vector4 inner,Vector4 outer)=>inner.X>=outer.X && inner.Y>=outer.Y && inner.X+inner.Z<=outer.X+outer.Z && inner.Y+inner.W<=outer.Y+outer.W;
	// RsChat.dc.html at its 500x236 reference, measured in Chromium: the board is the panel less the skin's inward outline.
	static void CheckChatAgainstMockup()
	{
		ChatLayout chat=ChatUiLogic.Layout(1280,720,false);HudLayout hud=HudLayout.Calculate(1280,720);
		Vector4 board=new(chat.Panel.X+ChatLayout.Outline,chat.Panel.Y+ChatLayout.Outline,chat.Panel.Z-2*ChatLayout.Outline,chat.Panel.W-2*ChatLayout.Outline);
		Vector4 Local(Vector4 r)=>new(r.X-board.X,r.Y-board.Y,r.Z,r.W);
		Check(board.Z==500 && board.W==236,"chat board is RsChat's 500x236 at the reference size");
		// Tabs: 8px 14px 7px padding around 14 unit text, the first 6 in; All, Near, World, Party (the unread badge stays out).
		float[] x={6,50,107,171},width={44,57,64,60};
		for(int slot=0;slot<4;slot++)
		{
			int index=slot==0 ? 3 : slot-1;Vector4 tab=Local(chat.Channel(index));
			Check(tab==new Vector4(x[slot],0,width[slot],37),"tab "+ChatUiLogic.Channel(index).Label+" sits where RsChat draws it: "+tab);
		}
		Check(chat.Divider-board.Y==37,"the header's 1 unit divider follows the 37 unit tabs");
		Check(Local(chat.Chevron)==new Vector4(458,0,36,37),"the collapse chevron keeps RsChat's 36 unit slot at the right");
		Vector4 more=Local(chat.Expand);Check(more.Y==0 && more.W==37 && more.X+more.Z<=458 && more.X>=171+60,"More sits between the tabs and the chevron's slot");
		Check(Local(chat.Input)==new Vector4(8,193,484,35),"the input well is RsChat's inset 8 from the sides and bottom, 35 high");
		Vector4 log=Local(chat.Log);
		Check(log.X==12 && log.Z==476 && log.Y+log.W==187,"lines keep 12 unit margins and end 6 above the well");
		// RsChat stacks 20 unit lines with a 1 unit gap from the bottom; its six sample lines start at y 62.
		Check(chat.LineHeight==21 && log.Y+log.W-6*chat.LineHeight==61 && log.Y>=38,"bottom-anchored rows land on RsChat's line positions, the seventh within its top padding");
		// Proportions survive scaling: every rect above is a fixed fraction of the 500x236 board.
		Check(MathF.Abs(board.Z/board.W-500f/236f)<.001f,"board keeps the mockup's aspect ratio");
		// Stop: RsHud's card button (52x32, 10 from the right, 8 from the bottom), stable whether or not a card shows.
		Vector4 stop=ActivityUiLogic.StopButton(hud);ActivityLayout card=ActivityUiLogic.Calculate(hud,true,false,true),brief=ActivityUiLogic.Calculate(hud,true,true,true);
		Check(stop==card.Stop && stop==brief.Stop && stop.Z==52 && stop.W==32 && stop.X+stop.Z==card.Panel.X+card.Panel.Z-10 && stop.Y+stop.W==card.Panel.Y+card.Panel.W-8,"desktop Stop is the activity card's button");
		foreach(Vector4 r in new[]{card.Title,card.Detail,card.Progress,card.ProgressLabel,card.Receipt,brief.Title,brief.Detail})Check(r.Z<=0 || r.X+r.Z<=stop.X-12+.01f,"card copy and bar end before Stop");
		Check(!Overlap(stop,chat.Panel) && !Overlap(stop,hud.Sidebar) && !Overlap(stop,hud.Ribbon),"standalone Stop clears chat, backpack and ribbon");
		Check(PartyPanelLayout.Calculate(hud,chat).Button==default,"desktop Party is the ribbon button, not a chat header button");
		// A desktop modal can cover the card slot (the gear board reaches it), so the docked modal bar carries Stop at its right end.
		foreach(Vector2 size in new[]{new Vector2(1016.875f,571.93f),new Vector2(1280,660),new Vector2(1280,720),new Vector2(1720,720),new Vector2(2560,1440)})
		{
			HudLayout desk=HudLayout.Calculate(size.X,size.Y);if(!desk.HasRibbon)continue;
			ChatDockLayout modal=ChatUiLogic.Dock(desk,ChatUiLogic.Layout(size.X,size.Y,false),true),open=ChatUiLogic.Dock(desk,ChatUiLogic.Layout(size.X,size.Y,false),false);
			Check(open.Stop==default && modal.Stop.Z==52 && modal.Stop.W==32 && Inside(modal.Stop,modal.Panel) && !Overlap(modal.Stop,modal.Input) && !Overlap(modal.Stop,desk.Detail),"modal bar keeps Stop clear of its well and the modal board "+size);
			Check(!Overlap(modal.Stop,WardrobeUiLogic.Layout(size.X,size.Y).Board),"modal Stop clears the gear board "+size);
		}
		foreach(Vector2 size in new[]{new Vector2(640,360),new Vector2(834,469),new Vector2(416,234)})
		{
			HudLayout small=HudLayout.Calculate(size.X,size.Y);ChatLayout c=ChatUiLogic.Layout(size.X,size.Y,false),more2=ChatUiLogic.Layout(size.X,size.Y,true);
			Vector4 party=PartyPanelLayout.Calculate(small,c).Button,menu=small.SessionToggle,stop2=ActivityUiLogic.StopButton(small);
			Check(party.Z>=84 && stop2==small.Control(3),"compact and tiny keep Party n/4, Menu and Stop "+size);
			Vector4[] row={party,menu,stop2};
			for(int i=0;i<row.Length;i++)
			{
				Check(row[i].X>=8 && row[i].Y>=8 && row[i].X+row[i].Z<=size.X-8 && row[i].Y+row[i].W<=size.Y-8,"row control inside the viewport "+size);
				foreach(Vector4 other in new[]{c.Panel,more2.Panel,small.Tab(0),small.Tab(1),small.Tab(2),small.Tab(3),small.Map,small.Vitals})Check(!Overlap(row[i],other),"Party, Menu and Stop clear chat, dock tabs, map and vitals "+size);
				for(int j=0;j<i;j++)Check(!Overlap(row[i],row[j]),"row controls stay separately clickable "+size);
			}
			Check(!Overlap(PartyPanelLayout.Calculate(small,c).Panel,party),"the open roster never covers its Party button "+size);
			for(int i=0;i<4;i++)Check(!Overlap(c.Expand,c.Channel(i)) && !Overlap(c.Chevron,c.Channel(i)),"More and the chevron slot never cover a tab "+size+" panel "+c.Panel+" more "+c.Expand+" tab "+c.Channel(i));
		}
		CheckCollapsedChat();
	}
	// The chevron's client-only collapse: tab header and well only, bottom-anchored, with the freed space outside the dock.
	static void CheckCollapsedChat()
	{
		ChatLayout reference=ChatUiLogic.Layout(1280,720,false,false,true);
		Check(reference.Panel.W==4+38+8+35+8+4 && reference.Input==ChatUiLogic.Layout(1280,720,false).Input,"desktop collapse keeps RsChat's header and well, the well unmoved");
		foreach(Vector2 size in new[]{new Vector2(416,234),new Vector2(574,323),new Vector2(640,360),new Vector2(834,469),new Vector2(1280,720),new Vector2(2560,1440)})foreach(bool expanded in new[]{false,true})foreach(bool reading in new[]{false,true})
		{
			ChatLayout open=ChatUiLogic.Layout(size.X,size.Y,expanded,reading),shut=ChatUiLogic.Layout(size.X,size.Y,expanded,reading,true);
			Check(!open.Collapsed && shut.Collapsed && !shut.Expanded && !shut.Reading,"collapse overrides More and reading "+size);
			// Collapse drops More, so the board takes the default (not the More-widened compact) width.
			ChatLayout plain=ChatUiLogic.Layout(size.X,size.Y,false);
			Check(shut.Panel.Y+shut.Panel.W==open.Panel.Y+open.Panel.W && shut.Panel.X==plain.Panel.X && shut.Panel.Z==plain.Panel.Z && shut.Panel.W<open.Panel.W,"collapsed board shares the open board's bottom edge and the default width "+size);
			Check(shut.Input.Y+shut.Input.W==open.Input.Y+open.Input.W && shut.Input.X==plain.Input.X && shut.Input.W==plain.Input.W && shut.Input.Z>=plain.Input.Z && Inside(shut.Input,shut.Panel),"the well stays put "+size);
			Check(shut.Divider<shut.Input.Y && shut.Panel.W==2*ChatLayout.Outline+shut.TabHeight+1+(shut.Desktop ? 16 : 8)+shut.Input.W,"collapsed is header plus well only "+size);
			for(int i=0;i<4;i++)Check(Inside(shut.Channel(i),shut.Panel) && shut.Channel(i).Y==shut.Panel.Y+ChatLayout.Outline,"tabs stay reachable collapsed "+size);
			Check(Inside(shut.Chevron,shut.Panel) && Inside(open.Chevron,open.Panel) && shut.Chevron.Z==open.Chevron.Z,"the chevron toggles both ways "+size);
			Check(shut.Log.W==0 && shut.Expand==default && shut.Older==default && shut.Newer==default && shut.Latest==default,"collapsed hides the log, More, the page rail and Latest "+size);
			Check(shut.Lines==ChatUiLogic.Layout(size.X,size.Y,false).Lines,"collapse keeps the history row model for an exact restore "+size);
			// The freed strip is world: no collapsed dock rect reaches above the header.
			HudLayout hud=HudLayout.Calculate(size.X,size.Y);ChatDockLayout dock=ChatUiLogic.Dock(hud,shut,false);
			Check(dock.Panel==shut.Panel && dock.Panel.Y>open.Panel.Y,"the collapsed dock gives the freed space back to world clicks "+size);
			ChatDockLayout away=ChatUiLogic.Dock(hud,shut,false,false,true),behind=ChatUiLogic.Dock(hud,shut,true,false,true);
			Check(!away.Visible && !away.HistoryVisible && away.HeaderVisible && away.Panel==default && away.Input==default,"a closed chat takes no space and no clicks "+size);
			Check(!behind.Visible && behind.Stop==ChatUiLogic.Dock(hud,shut,true).Stop,"a closed chat stays closed behind a window, and Stop keeps its place "+size);
			Vector4 button=ChatUiLogic.OpenButton(hud);Check(button.X>=0 && button.Y>=0 && button.Y+button.W<=size.Y && (!hud.HasRibbon || !Overlap(button,hud.Sidebar)),"the button that reopens it is on screen "+size);
		}
		List<SocialMessage> said=new(){new(10,0,"chat","nearby",2,"Wren","before",0),new(11,0,"chat","nearby",2,"Wren","after",0),new(12,0,"chat","nearby",7,"Me","mine",0),new(13,0,"system","",0,"","note",0),new(14,0,"chat","world",3,"Muted","hush",0)};
		Check(ChatUiLogic.UnreadSince(said,10,10,7,id=>id==3)==1,"the closed chat counts new lines from others, not your own, system or muted ones");
		foreach(bool bag in new[]{false,true})foreach(bool chat in new[]{false,true})Check(ChatUiLogic.ReadPanelState(ChatUiLogic.PanelState(bag,chat))==(bag,chat),"closed panels survive a restart");
		Check(ChatUiLogic.ReadPanelState("junk")==(false,false),"an unreadable save opens both panels");
	}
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
				// 500 unit board plus the skin's inward 4 unit outline (was Z<=500).
				Check(!Overlap(hud.Bottom,hud.Sidebar) && hud.Bottom.Z<=500+2*ChatLayout.Outline,"chat keeps the mockup's 500 unit width and clears the backpack "+size);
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
		// 15/20 lines with RsChat's 1 unit gap (was LineHeight 20, Panel.W<=224).
		Check(layout.Font==15 && layout.LineHeight==21 && layout.Lines==7 && layout.Panel.W<=244,"desktop chat uses the mockup's 15/20 type with seven rows");
		CheckChatAgainstMockup();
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
		// RsChat tags (was [W], [N] and [P]): "[World] Wren:", a bold-red "[System]", and a plain grey "Name:" for near speech.
		Check(runs[0].Tone==ChatTone.World && Span(runs[0])=="[World] Wren:","world tag and speaker are one coloured run");
		Check(runs[1].Tone==ChatTone.System && Span(runs[1])=="[System]","system lines colour their tag");
		Check(runs[2].Tone==ChatTone.Nearby && Span(runs[2])=="Zoë 🌿:","runs count UTF-8 bytes, including accents and surrogate pairs");
		Check(page.Text.Contains("Zoë 🌿: héllo") && !page.Text.Contains("[N]"),"near speech has no channel tag");
		var party=runs.FindAll(run=>run.Tone==ChatTone.Party);
		Check(party.Count>=2 && string.Concat(party.ConvertAll(Span)).Replace(" ","")==("[Party] "+new string('W',40)+":").Replace(" ",""),"a tag that wraps keeps its colour on each row it spans");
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
		XpPillTracker xp=new();xp.Observe(new[]{120,0,0,0,0,0,0});Check(xp.Skill==-1,"the first snapshot is a baseline, not a gain");
		xp.Observe(new[]{130,0,0,0,0,0,0});Check(xp.Skill==0 && xp.Gain==10 && xp.GainRemaining==XpPillTracker.GainSeconds,"a woodcutting gain selects it");
		xp.Observe(new[]{130,20,0,0,0,0,0});Check(xp.Skill==1 && xp.Gain==20,"the most recent gain wins");
		xp.Tick(1);Check(MathF.Abs(xp.GainRemaining-1.5f)<.0001f,"the gain label fades on its own timer");xp.Tick(float.NaN);xp.Tick(5);Check(xp.GainRemaining==0,"timer clamps");
		xp.Reset();xp.Observe(new[]{500,0,0,0,0,0,0});Check(xp.Skill==-1,"reconnect re-baselines instead of reporting the whole total");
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
