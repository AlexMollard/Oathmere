using System.Globalization;
using System.Numerics;
using System.Text.Json;
using AetherCore;

if(args.Contains("--short-reader-only")){new OathmereClient().CheckShortReaderNavigation();return;}
if(args.Contains("--last-line-only")){new OathmereClient().CheckLastLineReaderReflow();return;}
new OathmereClient().CheckFeedbackWhileReading();
new OathmereClient().CheckModalResumeAndHeaderInput();
new OathmereClient().CheckEmptyPartyToggle();
new OathmereClient().CheckContextEnterOwnership();
new OathmereClient().CheckChatReaderDispatch();
new OathmereClient().CheckChatReaderReflow();
new OathmereClient().CheckShortReaderNavigation();
new OathmereClient().CheckLastLineReaderReflow();
new OathmereClient().CheckChatRunsFollowPage();
new OathmereClient().CheckChatCollapse();
new OathmereClient().CheckPartyUnreadBadge();

public sealed partial class OathmereClient
{
	public OathmereClient(){hudSkins[chatExpand]=new(){Label=expandLabel};chatPartyBadge=new(60);chatPartyBadgeText=new(61);chatMeasure=new(62);chatMeasureBold=new(63);}
	public void CheckChatRunsFollowPage()
	{
		static void Check(bool value,string message){if(!value)throw new Exception(message);}
		HudWidth=1280;HudHeight=720;ChatExpanded=false;LayoutSocialHud();Ui.ClearFocus();
		social.AddSystem("Welcome");social.Add(new(1,1,"chat","world",7,"Wren","hello",0));UpdateSocial(0);
		Check(appliedRuns.Count>0 && appliedRuns[^1].Count==2 && appliedRuns[^1][0].Tone==ChatTone.System && appliedRuns[^1][1].Tone==ChatTone.World,"each chat page rewrite applies its system and channel runs");
		int applied=appliedRuns.Count;UpdateSocial(0);Check(appliedRuns.Count==applied,"an unchanged page does not resend runs");
		for(ulong id=2;id<=12;id++)social.Add(new(id,id,"chat","nearby",7,"Mara","Row "+id,0));UpdateSocial(0);applied=appliedRuns.Count;
		ScrollChat(3);UpdateSocial(0);Check(appliedRuns.Count==applied+1 && appliedRuns[^1].Count==7,"scrolling the page reapplies runs for the new rows");
		Console.WriteLine("Chat colour runs follow every page rewrite.");
	}
	// RsChat's chevron: a client-only collapse to tabs and well, at every tier, without eating world clicks above it.
	public void CheckPartyUnreadBadge()
	{
		static void Check(bool value,string message){if(!value)throw new Exception(message);}
		HudWidth=1280;HudHeight=720;ChatExpanded=false;LayoutSocialHud();Ui.ClearFocus();UpdateSocial(0);
		ulong id=0;void Say(string channel,int player)=>social.Add(new(++id,id,"chat",channel,(ulong)player,"Wren","hello",0));
		Check(ChatPartyUnread==0 && !Ui.ActiveValues[chatPartyBadge.Id],"no badge before any party line");
		Say("party",2);UpdateSocial(0);
		Check(ChatPartyUnread==1 && Ui.ActiveValues[chatPartyBadge.Id] && Ui.ActiveValues[chatPartyBadgeText.Id],"a party line while All is open shows the pill");
		Say("party",PlayerId);Say("nearby",2);Say("world",3);social.AddSystem("You get some willow logs.");UpdateSocial(0);
		Check(ChatPartyUnread==1,"own party lines, other channels and system lines never count");
		Ui.Activated=chatChannels[2].Id;HandleSocialInput();Ui.Activated=null;UpdateSocial(0);
		Check(ChatPartyUnread==0 && !Ui.ActiveValues[chatPartyBadge.Id],"opening Party clears the pill");
		Say("party",2);UpdateSocial(0);Check(ChatPartyUnread==0,"lines read on the Party tab never count");
		Ui.Activated=chatChannels[0].Id;HandleSocialInput();Ui.Activated=null;UpdateSocial(0);
		for(int i=0;i<12;i++)Say("party",2);UpdateSocial(0);
		Check(ChatPartyUnread==12 && ChatUiLogic.BadgeText(ChatPartyUnread)=="9+","the count keeps growing on Near and the pill caps at 9+");
		Console.WriteLine("Party unread pill counts other travellers' party lines on other tabs and clears on Party.");
	}
	public void CheckChatCollapse()
	{
		static void Check(bool value,string message){if(!value)throw new Exception(message);}
		foreach(Vector2 size in new[]{new Vector2(1280,720),new Vector2(834,469),new Vector2(640,360),new Vector2(416,234)})
		{
			HudWidth=size.X;HudHeight=size.Y;ChatExpanded=true;ChatCollapsed=false;chatScroll=chatUnread=0;LayoutSocialHud();Ui.ClearFocus();
			social.NewConnection();for(ulong id=1;id<=30;id++)social.Add(new(id,id,"chat","nearby",7,"Mara","Message "+id,0));UpdateSocial(0);
			void Click(Entity button){Ui.Activated=button.Id;HandleSocialInput();Ui.Activated=null;UpdateSocial(0);}
			ScrollChat(4);UpdateSocial(0);Check(ChatReading,"reader active before collapse "+size);
			Vector4 open=chatLayout.Panel,openLog=chatLayout.Log;
			Click(chatCollapse);
			Check(ChatCollapsed && chatLayout.Collapsed && !ChatReading && chatScroll==0,"chevron collapses and returns to latest "+size);
			Check(!Ui.ActiveValues[chatLog.Id] && !Ui.ActiveValues[chatExpand.Id] && !Ui.ActiveValues[chatOlder.Id] && !Ui.ActiveValues[chatNewer.Id] && !Ui.ActiveValues[chatLatest.Id],"collapsed hides the log, More, the rail and Latest "+size);
			Check(Ui.ActiveValues[chatCollapse.Id] && Ui.ActiveValues[chatInput.Id] && chatChannels.All(tab=>Ui.ActiveValues[tab.Id]),"collapsed keeps the chevron, tabs and input "+size);
			// A click in the strip the log used to cover belongs to the world.
			// The top of the old board and the middle of the strip it gave back (on tiny the old log mostly sits behind the header).
			foreach(Vector2 freed in new[]{new Vector2(open.X+open.Z/2,open.Y+2),new Vector2(openLog.X+openLog.Z/2,(open.Y+chatLayout.Panel.Y)/2)})
			{
				Input.MousePosition=freed;Input.MousePressed=true;bool swallowed=HandleSocialInput();Input.MousePressed=false;
				Check(!swallowed && !SocialContainsPointer(),"freed space passes world clicks "+size+" at "+freed+" swallowed "+swallowed+" dock "+socialDock.Panel+" party "+Ui.RectValues.GetValueOrDefault(partyToggle.Id));
				Input.ScrollDelta=new(0,1);HandleSocialInput();Input.ScrollDelta=default;UpdateSocial(0);Check(chatScroll==0,"no hidden log scrolling while collapsed "+size);
			}
			Input.MousePosition=new(-100,-100);
			Click(chatExpand);Check(ChatExpanded && ChatCollapsed,"hidden More cannot act while collapsed "+size);
			Click(chatChannels[1]);Check(chatFilter==1 && ChatCollapsed,"tabs still switch channels collapsed "+size);
			Click(chatChannels[3]);
			Click(chatCollapse);
			Check(!ChatCollapsed && chatLayout.Panel==ChatUiLogic.Layout(size.X,size.Y,true).Panel && Ui.ActiveValues[chatLog.Id] && Ui.ActiveValues[chatOlder.Id],"expanding restores the log and More's size "+size);
			Check(ChatPreview.Replace('\n',' ').Contains("Message 30"),"restored log shows the newest line "+size);
			Check(sentCommands.Count==0 && socialCommands.Count==0,"collapse is client-only "+size);
		}
		ChatCollapsed=false;
		Console.WriteLine("Chat collapse hides the log, keeps tabs and input, passes freed-space clicks and restores at every tier.");
	}
	public void CheckShortReaderNavigation()
	{
		static void Check(bool value,string message){if(!value)throw new Exception(message);}
		HudWidth=1280;HudHeight=720;ChatExpanded=false;LayoutSocialHud();Ui.ClearFocus();
		for(ulong id=1;id<=11;id++)social.Add(new(id,id,"chat","nearby",7,"Mara","Row "+id,0));UpdateSocial(0);
		void Click(Entity button){Ui.Activated=button.Id;HandleSocialInput();Ui.Activated=null;UpdateSocial(0);}
		void Start(){ScrollChat(0);ChatExpanded=false;LayoutSocialHud();UpdateSocial(0);ScrollChat(3);UpdateSocial(0);Click(chatExpand);}
		Start();Check(ChatReading&&ChatDisplayedRows==9&&ChatHistoryOffset==1&&ChatCanOlder,"11-row expanded reader retains first row1 and enables Older for row0");
		// Near speech is RsChat's plain "Name:" (was "[N] Name:").
		Click(chatOlder);Check(ChatReading&&ChatPreview.StartsWith("Mara: Row 1",StringComparison.Ordinal),"Older reaches row0 instead of jumping to latest");
		Start();social.Add(new(12,12,"chat","nearby",7,"Mara","Fresh short arrival",0));UpdateSocial(0);int unread=chatUnread;Check(unread>0,"short reader actually receives unread data before wheel navigation");Input.MousePosition=new(chatLayout.Log.X+2,chatLayout.Log.Y+2);Input.ScrollDelta=new(0,1);HandleSocialInput();Input.ScrollDelta=default;UpdateSocial(0);
		Check(ChatReading&&chatUnread==unread&&ChatPreview.StartsWith("Mara: Row 1",StringComparison.Ordinal),"short-history wheel up reaches row0 without following latest");
		Check(!ChatCanOlder&&ChatCanNewer,"reader page eligibility follows actual displayed first row");
		Click(chatNewer);Check(!ChatReading&&chatScroll==0&&ChatExpanded,"explicit Newer reaches following-latest mode");
		Console.WriteLine("Short expanded history Older and physical wheel-offset dispatch stay pinned and reach both bounds.");
	}
	public void CheckLastLineReaderReflow()
	{
		static void Check(bool value,string message){if(!value)throw new Exception(message);}
		FontMetrics font=new(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../../game/assets/fonts/SourceSans3-Regular.fontcurves")));
		Ui.Metric=(entity,text)=>font.Width(text,Ui.FontSizes.GetValueOrDefault(entity.Id,14));
		try
		{
			HudWidth=416;HudHeight=234;ChatExpanded=true;LayoutSocialHud();Ui.ClearFocus();
			social.AddSystem("Welcome");social.Add(new(1,1,"chat","nearby",7,"Traveller","MMMMMMM MMMMMMM MMMMMMM MMMMMMM MMMMMMM",0));UpdateSocial(0);
			Check(socialVisualRows.Count==7,$"shipped font reproduces welcome plus six narrow message rows (got {socialVisualRows.Count})");ScrollChat(3);UpdateSocial(0);var anchor=chatReadingAnchor!.Value;
			// A wide compact chat (512 units, 12 unit type) still fits the message on one row; the Ember
			// desktop chat (500 units, 15 unit type) wraps it, which is not the zero-tail case under test.
			HudWidth=1280;HudHeight=600;LayoutSocialHud();UpdateSocial(0);
			Check(ChatReading&&ChatHistoryOffset==0&&ChatDisplayedRows==1&&ChatPreview.StartsWith("Traveller:",StringComparison.Ordinal),"offset0 pinned final line keeps original message instead of showing older welcome");
			Check(chatReadingAnchor?.Message==anchor.Message&&ChatCanOlder&&ChatCanNewer&&Ui.ActiveValues[chatLatest.Id]&&chatLayout.Reading&&chatLayout.Latest.Z>0,"zero-tail reader still exposes actual local navigation and Latest geometry");
			social.Add(new(2,2,"chat","nearby",7,"Traveller","New unread",0));UpdateSocial(0);Check(ChatReading&&chatUnread==1&&!ChatPreview.Contains("New unread"),"arrival while zero-tail pinned remains unread and hidden");
			Ui.Activated=chatLatest.Id;HandleSocialInput();Ui.Activated=null;UpdateSocial(0);Check(!ChatReading&&chatUnread==0&&ChatPreview.Contains("New unread"),"explicit Latest exits pinned final-line intent");
		}
		finally{Ui.Metric=null;Ui.ClearFocus();}
		Console.WriteLine("Actual shipped-font final-line reflow preserves reader intent at zero tail offset.");
	}
	public void CheckChatReaderDispatch()
	{
		static void Check(bool value,string message){if(!value)throw new Exception(message);}
		foreach(Vector2 size in new[]{new Vector2(1280,720),new Vector2(834,469),new Vector2(640,360),new Vector2(416,234)})
		{
			HudWidth=size.X;HudHeight=size.Y;ChatExpanded=false;chatScroll=chatUnread=0;LayoutSocialHud();Ui.ClearFocus();Ui.SetTextBoxText(chatInput,"A draft kept while reading");
			social.NewConnection();for(ulong id=1;id<=40;id++)social.Add(new(id,id,"chat","nearby",7,"Mara","Message "+id,0));UpdateSocial(0);
			void Click(Entity button){Ui.Activated=button.Id;HandleSocialInput();Ui.Activated=null;UpdateSocial(0);}
			Click(chatExpand);Check(ChatExpanded,"More always expands");
			Click(chatOlder);Check(chatScroll>0,"Older pages real local history");string first=ChatPreview.Split('\n')[0];ChatVisualRow position=chatReadingAnchor!.Value;
			bool SamePosition(){var top=socialVisualRows[socialVisualRows.Count-ChatDisplayedRows-chatScroll];return top.Message==position.Message&&top.Start<=position.Start&&top.Start+top.Text.Length>=position.Start;}
			social.Add(new(41,41,"chat","nearby",7,"Mara","Fresh arrival",0));UpdateSocial(0);
			Check(ChatPreview.Split('\n')[0]==first&&chatUnread>0,"arrival preserves actual displayed anchor and records unread");
			Check(Ui.TextValues[expandLabel.Id]=="Less","unread does not rename size control");int unread=chatUnread;
			Click(chatExpand);Check(!ChatExpanded&&SamePosition()&&chatUnread==unread,"Less changes size without going to latest or clearing unread");
			Click(chatExpand);Check(ChatExpanded&&SamePosition()&&chatUnread==unread,"More restores size without losing reading position");
			// The untagged near line ("Mara: Fresh arrival", was "[N] Mara: ...") may wrap between its words on the tiny tier.
			Click(chatLatest);Check(ChatExpanded&&chatScroll==0&&chatUnread==0&&ChatPreview.Replace('\n',' ').Contains("Fresh arrival"),"independent Latest follows newest without collapsing");
			Click(chatNewer);Check(chatScroll==0,"Newer stops at latest");
			for(int i=0;i<=socialVisualLines.Count;i++)Click(chatOlder);Check(chatScroll==Math.Max(0,socialVisualLines.Count-chatLayout.Lines),"Older stops at oldest retained page");
			Check(Ui.GetTextBoxText(chatInput)=="A draft kept while reading","history controls never discard the draft");
			int offset=chatScroll;SkillsOpen=true;LayoutSocialHud();UpdateSocial(0);Ui.Activated=chatLatest.Id;HandleSocialInput();Ui.Activated=null;
			Check(chatScroll==offset&&!Ui.ActiveValues[chatOlder.Id]&&!Ui.ActiveValues[chatNewer.Id]&&!Ui.ActiveValues[chatLatest.Id],"modal suppresses visible and hidden reader actions");
			SkillsOpen=false;LayoutSocialHud();UpdateSocial(0);Check(ChatExpanded&&chatScroll==offset,"modal restoration retains size and reading offset");
			Click(chatLatest);Ui.SetTextBoxText(chatInput,"");
			Check(sentCommands.Count==0&&socialCommands.Count==0,"reading controls send neither world nor social packets");
		}
		Console.WriteLine("Actual reader Older/Newer/Latest, independent More/Less, unread anchor, draft and modal controls passed.");
	}
	public void CheckChatReaderReflow()
	{
		static void Check(bool value,string message){if(!value)throw new Exception(message);}
		HudWidth=1280;HudHeight=720;ChatExpanded=false;LayoutSocialHud();Ui.ClearFocus();
		social.Add(new(1,1,"chat","nearby",7,"Mara",string.Join(" ",Enumerable.Repeat("bridge willow 😀 bridge willow 😀",40)),0));
		for(ulong id=2;id<=20;id++)social.Add(new(id,id,"chat","nearby",7,"Mara","Tail "+id,0));UpdateSocial(0);
		ScrollChat(socialVisualRows.Count-chatLayout.Lines-5);UpdateSocial(0);ChatVisualRow anchor=chatReadingAnchor!.Value;
		foreach(Vector2 size in new[]{new Vector2(834,469),new Vector2(640,360),new Vector2(1280,720)})
		{
			HudWidth=size.X;HudHeight=size.Y;ChatExpanded=!ChatExpanded;LayoutSocialHud();UpdateSocial(0);
			var top=socialVisualRows[socialVisualRows.Count-ChatDisplayedRows-chatScroll];
			Check(top.Message==anchor.Message&&top.Start<=anchor.Start&&top.Start+top.Text.Length>=anchor.Start,"actual multi-resize reading retains original character position, not ordinal wrapped Part");
		}
		for(ulong id=21;id<=90;id++)social.Add(new(id,id,"chat","nearby",7,"Mara","Retained "+id,0));UpdateSocial(0);
		Check(social.Messages.Count==64&&chatScroll==Math.Max(0,socialVisualRows.Count-chatLayout.Lines),"actual anchor eviction falls back to oldest bounded retained page");
		Console.WriteLine("Actual long-message logical reflow, repeated emoji offsets and bounded eviction fallback passed.");
	}
	public void CheckContextEnterOwnership()
	{
		ContextOpen=true;LayoutSocialHud();Ui.ClearFocus();Input.PressedKeys.Add(Key.Enter);
		if(HandleSocialInput() || SocialKeyboardCaptured || Ui.IsEditing(chatInput) || !ContextOpen)throw new Exception("context Enter must reach its menu instead of starting chat");
		Ui.BeginEdit(chatInput);if(!HandleSocialInput() || !socialCaptureFrame || !Ui.IsEditing(chatInput))throw new Exception("existing chat edit still captures Enter before any context invocation");
		Input.PressedKeys.Clear();Ui.ClearFocus();ContextOpen=false;
		Console.WriteLine("Actual social Enter ownership preserves context navigation and existing chat editing.");
	}
	public void CheckEmptyPartyToggle()
	{
		static void Check(bool value,string message){if(!value)throw new Exception(message);}
		FontMetrics font=new(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../../game/assets/fonts/SourceSans3-Regular.fontcurves")));
		foreach(Vector2 size in new[]{new Vector2(416,234),new Vector2(574,323),new Vector2(640,360),new Vector2(834,469),new Vector2(1280,720)})foreach(bool expanded in new[]{false,true})
		{
			HudWidth=size.X;HudHeight=size.Y;ChatExpanded=expanded;LayoutSocialHud();UpdateSocial(0);
			Ui.Activated=partyToggle.Id;Check(HandleSocialInput(),"empty Party button consumes its ordinary click");Ui.Activated=null;UpdateSocial(0);
			Check(PartyRosterOpen&&Ui.ActiveValues[partyPanel.Id],"fresh solo party panel closes in the same frame it was opened");
			Check(partyRect.W<=64,"empty help fits its two readable lines instead of reserving a full roster");
			HudLayout hud=HudLayout.Calculate(HudWidth,HudHeight);Check(hud.Compact ? partyRect.Y==hud.Map.Y+hud.Map.W+8 : partyRect.Y+partyRect.W==chatLayout.Panel.Y-8,"empty help preserves compact map anchor and normal chat-bottom anchor");
			Check(PartySummary.Contains("Right-click",StringComparison.Ordinal)&&PartySummary.Contains("Invite",StringComparison.Ordinal),"empty party explains the existing ordinary invitation path");
			Vector4 text=Ui.RectValues[partyText.Id];string[] lines=PartySummary.Split('\n');
			Check(lines.Length==2&&lines.All(line=>font.Width(line,14)<=text.Z)&&lines.Length*18<=text.W,"short explicit empty-party lines fit actual PartyPanelLayout and authored Source Sans 3 14 metrics: "+size);
			Check(!Ui.ActiveValues[partyLeave.Id]&&!Ui.ActiveValues[partyAccept.Id]&&!Ui.ActiveValues[partyDecline.Id],"empty party hides unavailable leave/accept controls");
			Input.MousePosition=new(partyRect.X+partyRect.Z/2,partyRect.Y+partyRect.W/2);Input.MousePressed=true;Check(HandleSocialInput()&&PartyRosterOpen,"the actual short panel still owns clicks within its visible bounds");Input.MousePressed=false;Input.MousePosition=new(-100,-100);
			Ui.Activated=partyToggle.Id;HandleSocialInput();Ui.Activated=null;UpdateSocial(0);Check(!PartyRosterOpen&&!Ui.ActiveValues[partyPanel.Id],"second ordinary Party click closes empty panel");
			Check(sentCommands.Count==0&&socialCommands.Count==0,"empty party help does not create a party or send commands");
		}
		HudWidth=1280;HudHeight=720;ChatExpanded=false;LayoutSocialHud();
		PartyRosterOpen=true;UpdateSocial(0);Vector4 emptyRect=partyRect,fullRect=PartyPanelLayout.Calculate(HudLayout.Calculate(HudWidth,HudHeight),chatLayout).Panel;
		Input.MousePosition=new(fullRect.X+fullRect.Z/2,fullRect.Y+20);Input.MousePressed=true;
		Check(!HandleSocialInput()&&!PartyRosterOpen,"ordinary world click in the removed empty roster area is not swallowed");Input.MousePressed=false;Input.MousePosition=new(-100,-100);
		using(var snapshot=JsonDocument.Parse("{\"party\":{\"id\":1,\"leader\":1,\"members\":[{\"id\":1,\"name\":\"Mara\",\"x\":0,\"z\":0,\"hp\":100,\"maxHp\":100,\"online\":true}]}}"))social.ReadSnapshot(snapshot.RootElement,1);
		PartyRosterOpen=true;UpdateSocial(0);Check(PartySummary.Contains("Mara")&&!PartySummary.Contains("Right-click")&&Ui.ActiveValues[partyLeave.Id],"populated party retains members/leave instead of empty help");
		Check(partyRect==fullRect&&partyRect!=emptyRect,"received populated party relayouts the actual hit rectangle without a viewport resize");
		Ui.Activated=partyLeave.Id;HandleSocialInput();Ui.Activated=null;Check(socialCommands.Count==1&&socialCommands[0].Type=="party_leave","existing ordinary leave dispatch remains intact");
		using(var snapshot=JsonDocument.Parse("{\"partyInvites\":[{\"id\":9,\"from\":2,\"name\":\"Oren\",\"expiresTick\":400}]}"))social.ReadSnapshot(snapshot.RootElement,1);
		UpdateSocial(0);Check(PartySummary.Contains("Invite: Oren")&&!PartySummary.Contains("Right-click")&&Ui.ActiveValues[partyAccept.Id]&&Ui.ActiveValues[partyDecline.Id],"pending invitation retains its original controls/copy");
		Check(partyRect==fullRect,"invitation controls preserve the full original roster geometry");
		Ui.Activated=partyAccept.Id;HandleSocialInput();Ui.Activated=null;Check(socialCommands.Count==2&&socialCommands[1]==("party_accept",",\"invite\":9"),"existing invitation acceptance preserves exact identity");
		using(var snapshot=JsonDocument.Parse("{\"party\":null,\"partyInvites\":[]}"))social.ReadSnapshot(snapshot.RootElement,1);
		PartyRosterOpen=true;Input.MousePosition=new(fullRect.X+fullRect.Z/2,fullRect.Y+20);Input.MousePressed=true;
		Check(!HandleSocialInput()&&partyRect==emptyRect,"input relayouts newly empty state before testing the old full roster hitbox");Input.MousePressed=false;Input.MousePosition=new(-100,-100);
		Console.WriteLine("Actual empty-party open/help/close dispatch passed without fake party creation.");
	}
	public void CheckFeedbackWhileReading()
	{
		static void Check(bool value,string message){if(!value)throw new Exception(message);}
		foreach(bool compact in new[]{false,true})
		{
			HudWidth=compact ? 640 : 1280;HudHeight=compact ? 360 : 720;ChatExpanded=false;LayoutSocialHud();
			for(ulong id=1;id<=64;id++)social.Add(new(id,id,"chat","nearby",7,"Mara","Directions message "+id,0));
			UpdateSocial(0);chatScroll=20;UpdateSocial(0);
			string first=ChatPreview.Split('\n')[0];Check(chatScroll==20,"actual reader is scrolled before new game feedback");
			Feedback=compact ? "You mined copper ore." : "You gathered a willow log.";UpdateSocial(0);
			Check(chatScroll>0 && ChatPreview.Split('\n')[0]==first,"actual UpdateSocial preserves reader anchor on fresh system feedback");
			UpdateSocial(0);Check(chatUnread>0 && Ui.TextValues[expandLabel.Id]=="More","system notice increments unread without replacing the size control");
			Ui.Activated=chatExpand.Id;Check(HandleSocialInput(),"actual New button owns its click");Ui.Activated=null;UpdateSocial(0);
			Check(ChatExpanded && chatScroll>0 && chatUnread>0,"More expands while retaining the reader and unread");
			Ui.Activated=chatLatest.Id;HandleSocialInput();Ui.Activated=null;UpdateSocial(0);Check(chatScroll==0 && chatUnread==0 && ChatPreview.Contains(Feedback,StringComparison.Ordinal),"independent Latest returns to newest notice");
			Feedback=compact ? "You received combat XP." : "The furnace is ready.";UpdateSocial(0);
			Check(chatScroll==0 && ChatPreview.Contains(Feedback,StringComparison.Ordinal),"reader already at latest keeps following system feedback");
			Check(sentCommands.Count==0&&socialCommands.Count==0,"reading feedback and activating New sends no gameplay commands");
		}
		Console.WriteLine("Actual social UpdateSocial feedback preserves compact/normal history anchor, unread indication and New-button input passed.");
	}
	public void CheckModalResumeAndHeaderInput()
	{
		static void Check(bool value,string message){if(!value)throw new Exception(message);}
		foreach(bool compact in new[]{false,true})
		{
			HudWidth=compact ? 640 : 1280;HudHeight=compact ? 360 : 720;
			DialogueOpen=SessionOpen=BackpackOpen=PartyRosterOpen=AppearanceOpen=SuppliesOpen=GearOpen=MapExpanded=SkillsOpen=JournalOpen=true;ContextOpen=false;storyPending=1;
			LayoutSocialHud();UpdateSocial(0);
			Check(!socialDock.Visible,"full-screen map/appearance hides the actual dock at either size");
			Input.PressedKeys.Add(Key.Enter);Check(HandleSocialInput(),"Enter resumes the actual chat input from a modal");Input.PressedKeys.Clear();
			Check(!SocialModalOpen && !ContextOpen && !BackpackOpen && !PartyRosterOpen,"actual chat resume closes conflicting client surfaces");
			Check(Ui.IsEditing(chatInput) && ChatEditing && socialCaptureFrame,"actual resume starts textbox editing and captures this frame");
			Check(sentCommands.Count==1 && sentCommands[0]=="stop" && storyPending==0,"pending story action is stopped exactly once before chat resume");
			Check(dependencyCalls.Contains("dialogue") && dependencyCalls.Contains("wardrobe") && dependencyCalls.Contains("map") && dependencyCalls.Contains("skills") && dependencyCalls.Contains("context") && dependencyCalls.Contains("gesture"),"actual resume invokes each partial-class cleanup boundary");
			UpdateSocial(0);Check(socialDock.Visible && Ui.ActiveValues[bottomPanel.Id],"chat dock is visible after actual modal resume");
			SkillsOpen=true;LayoutSocialHud();UpdateSocial(0);Check(socialDock.Visible==!compact,"ordinary modal dock follows selected compact policy");
			SkillsOpen=false;LayoutSocialHud();UpdateSocial(0);
			foreach(Entity header in new[]{sessionToggle,stopButton})
			{
				Ui.BeginEdit(chatInput);Ui.Activated=header.Id;
				Check(!HandleSocialInput() && socialHeaderPassFrame,"actual Menu/Stop activation passes through to its owning handler");
				Check(!Ui.IsEditing(chatInput) && !ChatEditing && !keyboardUiMode,"header pass-through releases real textbox focus");Ui.Activated=null;
			}
			sentCommands.Clear();dependencyCalls.Clear();
		}
		Check(socialCommands.Count==0,"modal resume and Menu/Stop never send social packets");
		Console.WriteLine("Actual social modal resume and Menu/Stop focus handoff passed for compact/normal layouts.");
	}
	private readonly SocialState social=new();
	private bool socialReady=true,socialCaptureFrame,socialHeaderPassFrame,keyboardUiMode,DialogueOpen,SessionOpen,MapExpanded,ContextOpen,AppearanceOpen,SuppliesOpen,GearOpen,BackpackOpen,SkillsOpen,JournalOpen,socialDockModal,socialDockFullscreen;
	private bool CompactHud=>HudLayout.Calculate(HudWidth,HudHeight).Compact;
	private bool SocialKeyboardCaptured=>ChatUiLogic.KeyboardCaptured(socialHeaderPassFrame,socialCaptureFrame,chatInput.IsValid && Ui.IsEditing(chatInput));
	private bool SocialModalOpen=>SkillsOpen || JournalOpen || DialogueOpen || SessionOpen || MapExpanded || AppearanceOpen || SuppliesOpen || GearOpen || CompactHud && BackpackOpen;
	private float storyPending;
	private ChatDockLayout socialDock;
	private readonly List<string> sentCommands=new(),dependencyCalls=new();private readonly List<(string Type,string Extra)> socialCommands=new();
	private bool ChatEditing,ChatExpanded,ChatCollapsed,PartyRosterOpen,Connected=true;
	private int PlayerId=1,ServerTick,ChatMessageCount,partyInviteIndex;
	private float HudWidth=1280,HudHeight=720;
	private float HudScale=>1;
	private float ChatInputX,ChatInputY,ChatExpandX,ChatExpandY,SessionToggleX,SessionToggleY,StopActionX,StopActionY,PartyToggleX,PartyToggleY,PartyLeaveX,PartyLeaveY,PartyAcceptX,PartyAcceptY,PartyDeclineX,PartyDeclineY;
	private string ChatChannel="nearby",ChatPreview="",Feedback="",socialLastFeedback="",hoverName="",InventoryActionHint="",DragItem="",SelectedItem="",PartySummary="";
	private Entity chatInput=new(1),sessionToggle=new(2),stopButton=new(3),chatExpand=new(4),partyToggle=new(5),partyLeave=new(6),partyAccept=new(7),partyDecline=new(8),partyNext=new(9),feedbackHeading=new(10),messageText=new(11),hoverText=new(12),chatLog=new(13),partyPanel=new(14),partyText=new(15),nameBox=new(16),expandLabel=new(17),bottomPanel=new(22),chatOlder=new(23),chatNewer=new(24),chatLatest=new(25);
	private int ChatHistoryOffset,ChatUnreadCount,ChatHistoryRows,ChatVisibleRows,ChatDisplayedRows;private bool ChatReading,ChatCanOlder,ChatCanNewer;
	private float ChatOlderX,ChatOlderY,ChatNewerX,ChatNewerY,ChatLatestX,ChatLatestY;
	private readonly Entity[] chatChannels={new(18),new(19),new(20),new(21)};
	private ChatLayout chatLayout;private Vector4 partyRect;
	private readonly Vector4 Gold=Vector4.One,Cream=Vector4.One;
	private sealed class HudSkin {public Entity Label;}
	private readonly Dictionary<Entity,HudSkin> hudSkins=new();
	private readonly Dictionary<int,Actor> actors=new();
	private readonly Dictionary<int,(uint Entity,bool Party)> socialNameColors=new();
	private sealed class Actor {public Entity Entity;public WorldLabel Label=new();}
	private sealed class Notice {public void Show(string text){}}
	private readonly Notice commandNotice=new();
	private Vector2 HudPointer=>Input.MousePosition;
	private static bool Contains(Vector4 rect,Vector2 point)=>point.X>=rect.X && point.Y>=rect.Y && point.X<rect.X+rect.Z && point.Y<rect.Y+rect.W;
	private bool SocialContainsPointer()=>socialReady && socialDock.Visible && (Contains(socialDock.Panel,HudPointer) || socialDock.HistoryVisible && (PartyRosterOpen && Contains(partyRect,HudPointer) || Ui.Contains(partyToggle,Input.MousePosition)));
	private static bool IsSocialPartyMember(int id)=>false;
	private void LayoutSocialHud(){chatLayout=ChatUiLogic.Layout(HudWidth,HudHeight,ChatExpanded,ChatReaderActive,ChatCollapsed);Ui.SetFontSize(chatLog,chatLayout.Font);Ui.SetFontSize(chatMeasure,chatLayout.Font);Ui.SetFontSize(chatMeasureBold,chatLayout.Font);socialDockModal=SocialModalOpen;socialDockFullscreen=MapExpanded || AppearanceOpen;socialDock=ChatUiLogic.Dock(HudLayout.Calculate(HudWidth,HudHeight),chatLayout,socialDockModal,socialDockFullscreen);hudSkins[chatExpand]=new(){Label=expandLabel};partyLayoutEmpty=social.Members.Count==0 && social.Invites.Count==0;partyRect=PartyPanelLayout.Calculate(HudLayout.Calculate(HudWidth,HudHeight),chatLayout,partyLayoutEmpty).Panel;Place(partyText,Vector2.Zero,partyRect.X+8,partyRect.Y+6,partyRect.Z-16,partyRect.W-12);}
	// Recording doubles for the other gameplay partials; the real social partial
	// remains linked by the project and owns the call order and focus behavior.
	private void SendCommand(string type,int target=0,Vector2 ground=default)=>sentCommands.Add(type);
	private void CloseDialogue(){dependencyCalls.Add("dialogue");DialogueOpen=false;storyPending=0;Ui.ClearFocus();}
	private void ResetWardrobe(){dependencyCalls.Add("wardrobe");GearOpen=AppearanceOpen=SuppliesOpen=false;}
	private void SetMapExpanded(bool expanded){dependencyCalls.Add("map");MapExpanded=expanded;}
	private void SetSkillsOpen(bool open){dependencyCalls.Add("skills");SkillsOpen=open;JournalOpen=false;GearOpen=false;}
	private void CloseContext(){dependencyCalls.Add("context");ContextOpen=false;}
	private void CancelInventoryGesture(bool swallowRelease=true)=>dependencyCalls.Add("gesture");
	private static void LayoutActivityHud(){}
	private static void CloseStationRecipes(){}
	private void ReleaseSocialFocus(){Ui.ClearFocus();keyboardUiMode=false;}
	// Ember chat chrome lives in the HUD shell partial; these doubles record only what the social partial asks of it.
	private bool ribbonShown;private Vector4 chatTextRect;
	private readonly Entity chatTabRule=new(40),chatUnderline=new(41),chatWell=new(42),chatChip=new(43),chatChipText=new(44),chatSpeaker=new(45),chatTabGlint=new(46),activityStop=new(47),chatCollapse=new(48),chatCollapseIcon=new(49);
	private const float TextBoxPadding=8;
	// Targets the production LayoutSocialHud writes when tools/tests/test_party_layout_dispatch.py links it in.
	private float ChatCollapseX,ChatCollapseY;private string ChatTabCentres="";
	private static void PlaceTurned(Entity e,Vector2 center,float width,float height,float degrees)=>Ui.RectValues[e.Id]=new(center.X-width/2,center.Y-height/2,width,height);
	private bool StopAvailable=>Connected && !SessionOpen && socialDock.HeaderVisible;
	private readonly List<List<ChatRun>> appliedRuns=new();
	private void ApplyChatRuns(List<ChatRun> runs)=>appliedRuns.Add(runs);
	private void LayoutChatInputRow()=>chatTextRect=socialDock.Input;
	private void StyleTab(Entity entity,bool selected)=>Ui.Selected[entity.Id]=selected;
	private static void Place(Entity entity,Vector2 anchor,float x,float y,float width,float height)=>Ui.RectValues[entity.Id]=new(x,y,width,height);
	private static void SetHudActive(Entity entity,bool active)=>entity.SetActive(active);
	private static void SetHudInteractable(Entity entity,bool enabled)=>Ui.SetInteractable(entity,enabled);
	private Vector2 HudScreen(Vector2 point)=>point*HudScale;
	private void SendSocial(string type,string extra="")=>socialCommands.Add((type,extra));
	private void ClearAllMuted()=>social.ClearMuted();
	private static string Quote(string text)=>System.Text.Json.JsonSerializer.Serialize(text);
}

namespace AetherCore
{
	public readonly record struct Entity(uint Id){public bool IsValid=>Id>0;public void SetActive(bool active)=>Ui.ActiveValues[Id]=active;public bool ActiveInHierarchy=>Ui.ActiveValues.GetValueOrDefault(Id);}
	public sealed class WorldLabel {public void SetColor(Vector4 color){}}
	public readonly record struct TextColorRun(int Start,int Length,Vector4 Color);
	public readonly record struct TextFontRun(int Start,int Length,string Font);
	public enum Key {Enter,Escape}
	public enum MouseButton {Left,Right}
	public static class Input
	{
		public static Vector2 MousePosition=new(-100,-100),ScrollDelta;
		public static readonly HashSet<Key> PressedKeys=new();
		public static bool IsKeyPressed(Key key)=>PressedKeys.Contains(key);
		public static bool MousePressed;
		public static bool IsMousePressed(MouseButton button)=>button==MouseButton.Left&&MousePressed;
		public static bool IsMouseReleased(MouseButton button)=>false;
	}
	public static class Ui
	{
		public static void SetImageCornerRadius(Entity e,float radius){}
		public static uint? Activated,Editing;public static bool HasFocus=>Editing.HasValue;
		public static readonly Dictionary<uint,string> TextValues=new();
		public static readonly Dictionary<uint,bool> ActiveValues=new();
		public static readonly Dictionary<uint,Vector4> RectValues=new();
		public static readonly Dictionary<uint,string> Drafts=new();public static readonly Dictionary<uint,bool> Interactable=new();
		public static readonly Dictionary<uint,float> FontSizes=new();public static Func<Entity,string,float>? Metric;
		public static readonly Dictionary<uint,bool> Selected=new();
		public static void SetTextRunColors(Entity entity,ReadOnlySpan<TextColorRun> runs){}
		public static readonly Dictionary<uint,TextFontRun[]> FontRuns=new();
		public static bool SetTextRunFonts(Entity entity,ReadOnlySpan<TextFontRun> runs){FontRuns[entity.Id]=runs.ToArray();return true;}
		public static bool WasActivated(Entity entity)=>Activated==entity.Id;
		public static bool IsEditing(Entity entity)=>Editing==entity.Id;
		public static bool WasSubmitted(Entity entity)=>false;
		public static bool WasCancelled(Entity entity)=>false;
		public static string GetTextBoxText(Entity entity)=>Drafts.GetValueOrDefault(entity.Id,"");
		public static void BeginEdit(Entity entity)=>Editing=entity.Id;
		public static void ClearFocus()=>Editing=null;
		public static void SetTextBoxText(Entity entity,string text)=>Drafts[entity.Id]=text;
		public static void SetInteractable(Entity entity,bool enabled)=>Interactable[entity.Id]=enabled;
		public static bool Contains(Entity entity,Vector2 point)=>RectValues.TryGetValue(entity.Id,out Vector4 rect) && point.X>=rect.X && point.Y>=rect.Y && point.X<rect.X+rect.Z && point.Y<rect.Y+rect.W;
		public static void SetText(Entity entity,string text)=>TextValues[entity.Id]=text;
		public static void SetFontSize(Entity entity,float size)=>FontSizes[entity.Id]=size;
		public static void SetTextWrap(Entity entity,bool enabled){}
		public static void SetTextLineHeight(Entity entity,float height){}
		public static void SetClip(Entity entity,bool enabled){}
		public static void SetPlaceholder(Entity entity,string text){}
		public static void SetTextColor(Entity entity,Vector4 color){}
		public static float MeasureTextWidth(Entity entity,string text)=>Metric?.Invoke(entity,text) ?? text.Sum(c=>c=='W' ? 12f : c=='i' ? 3f : 7f);
	}
}
