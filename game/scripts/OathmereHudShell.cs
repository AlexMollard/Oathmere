using System;
using System.Collections.Generic;
using System.Numerics;
using AetherCore;

// Ember forge HUD shell (RsPlay, RsRibbon, RsQuest, RsHud XP pill): the ribbon, story tracker, XP pill,
// client-only shortcuts and the F10 hidden state. Data and actions stay the game's own.
public sealed partial class OathmereClient
{
	public bool UiHidden;
	public string XpPillText="",TrackerText="";
	public float RibbonPartyX,RibbonPartyY,RibbonAtlasX,RibbonAtlasY,RibbonCloseAllX,RibbonCloseAllY,RibbonHideX,RibbonHideY,UiRestoreX,UiRestoreY;
	private static readonly string[] RibbonGlyphs={OathmereIcons.Backpack,OathmereIcons.Skills,OathmereIcons.Gear,OathmereIcons.Journal,OathmereIcons.Party,OathmereIcons.Atlas,OathmereIcons.Settings,OathmereIcons.CloseAll,OathmereIcons.Hide};
	private static readonly string[] RibbonKeys={"B","K","G","J","P","M","Esc","","F10"};
	private static readonly string[] DockLabels={"Bag","Skills","Gear","Journal"};
	private static readonly Vector4 PartyCyan=new(.4f,.88f,.98f,1),Faded=new(120/255f,108/255f,102/255f,1),Bright=new(237/255f,233/255f,228/255f,1);
	private bool shellReady,ribbonShown;
	private Entity ribbonFrame,ribbonDivider,ribbonMarker,ribbonBadge,partyRibbon,atlasRibbon,closeAllRibbon,hideRibbon;
	private readonly Entity[] ribbonIcons=new Entity[9],ribbonKeyText=new Entity[9];
	private Entity hiddenCanvas,hiddenToast,hiddenToastText,restoreButton,restoreIcon;
	private Entity xpPanel,xpSocket,xpIcon,xpName,xpValue,xpTrack,xpFill,xpGain;
	private Entity trackerEdge,trackerDiamond,trackerKicker,trackerJournal,trackerKey,trackerKeyText,trackerTitle;
	private readonly Entity[] trackerMarks=new Entity[QuestTracker.MainStages],trackerDiamonds=new Entity[QuestTracker.MainStages],trackerRows=new Entity[QuestTracker.MainStages],trackerHints=new Entity[QuestTracker.MainStages],trackerStrikes=new Entity[QuestTracker.MainStages];
	private List<TrackerRow> trackerRowsShown=new();
	private Vector4 trackerRect;
	private string trackerKeyState="";
	private Vector4 TrackerRect()=>trackerRect.Z>0 ? trackerRect : HudLayout.Calculate(HudWidth,HudHeight).Objective;
	private Entity ShellText(string text,float size,Vector4 color,string font=HudTheme.BodyFont)
	{
		Entity e=TextElement(Vector2.Zero,0,0,1,1,text,size,color);Ui.SetFont(e,font);Ui.SetTextWrap(e,false);Ui.SetClip(e,true);return e;
	}
	// Rotated diamonds turn about their centre, so they are placed by it like the panel studs.
	private static void PlaceCentered(Entity e,Vector2 center,float size)
	{
		Ui.SetAnchors(e,Vector2.Zero,Vector2.Zero);Ui.SetPivot(e,new(.5f,.5f));Ui.SetRect(e,center.X,center.Y,size,size);
	}
	// Drawn first so the dock buttons created afterwards sit on top of it.
	private void BuildRibbonFrame()
	{
		ribbonFrame=FramedPanel(Vector2.Zero,0,0,1,1);
		ribbonDivider=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(ribbonDivider,Vector4.One);
		Ui.SetImageGradient(ribbonDivider,UiGradient.Linear,Vector4.Zero,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.6f),Vector4.Zero,.5f,90);
	}
	private void BuildHudShell()
	{
		partyRibbon=Button("",Vector2.Zero,0,0,1,1);atlasRibbon=Button("",Vector2.Zero,0,0,1,1);closeAllRibbon=Button("",Vector2.Zero,0,0,1,1);hideRibbon=Button("",Vector2.Zero,0,0,1,1);		for(int i=0;i<9;i++)
		{
			ribbonIcons[i]=ShellText(RibbonGlyphs[i],20,HudTheme.Muted,OathmereIcons.Family);Ui.SetTextAlign(ribbonIcons[i],UiHAlign.Center,UiVAlign.Middle);
			ribbonKeyText[i]=ShellText(RibbonKeys[i],9,Faded);Ui.SetTextAlign(ribbonKeyText[i],UiHAlign.Right,UiVAlign.Bottom);
		}
		ribbonMarker=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(ribbonMarker,HudTheme.Accent);Ui.SetRotation(ribbonMarker,45);Ui.SetImageShadow(ribbonMarker,HudTheme.Accent,Vector2.Zero,6);
		ribbonBadge=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageShape(ribbonBadge,UiImageShape.Circle,Vector4.Zero);Ui.SetImageColor(ribbonBadge,HudTheme.Error);Ui.SetImageStroke(ribbonBadge,1,HudTheme.Outer);
		BuildXpPill();BuildTracker();BuildHiddenOverlay();
		shellReady=true;LayoutHudShell();
	}
	private void BuildXpPill()
	{
		xpPanel=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(xpPanel,Vector4.One);
		Ui.SetImageGradient(xpPanel,UiGradient.Linear,new(56/255f,50/255f,48/255f,.92f),new(29/255f,26/255f,25/255f,.92f),170);
		Ui.SetImageStroke(xpPanel,2,HudTheme.Trim);Ui.SetImageShadow(xpPanel,new(0,0,0,.5f),new(0,6),14);
		xpSocket=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageShape(xpSocket,UiImageShape.Circle,Vector4.Zero);Ui.SetImageColor(xpSocket,Vector4.One);
		Ui.SetImageGradient(xpSocket,UiGradient.Radial,new(94/255f,39/255f,2/255f,1),new(41/255f,17/255f,1/255f,1));
		Ui.SetImageStroke(xpSocket,1,HudTheme.Accent);Ui.SetImageShadow(xpSocket,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.5f),Vector2.Zero,8);
		xpIcon=SkillPicture();
		xpName=ShellText("",13,HudTheme.Text,HudTheme.BoldFont);xpValue=ShellText("",13,HudTheme.Muted);Ui.SetTextAlign(xpValue,UiHAlign.Right,UiVAlign.Top);
		xpTrack=Panel(Vector2.Zero,0,0,1,1);xpFill=Panel(Vector2.Zero,0,0,1,1);StyleProgressBar(xpTrack,xpFill);Ui.SetImageColor(xpFill,HudTheme.Accent);
		Ui.SetImageShadow(xpFill,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.6f),Vector2.Zero,6);
		xpGain=ShellText("",16,HudTheme.Accent);Ui.SetTextAlign(xpGain,UiHAlign.Right,UiVAlign.Top);Ui.SetTextShadow(xpGain,new(0,0,0,1),new(0,1));
	}
	private void BuildTracker()
	{
		trackerEdge=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(trackerEdge,HudTheme.Accent);
		trackerDiamond=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(trackerDiamond,HudTheme.Accent);Ui.SetRotation(trackerDiamond,45);Ui.SetImageShadow(trackerDiamond,HudTheme.Accent,Vector2.Zero,6);
		trackerKicker=ShellText("STORY",11,HudTheme.Accent,HudTheme.HeadingFont);
		trackerJournal=ShellText("Journal",12,HudTheme.Muted);Ui.SetTextAlign(trackerJournal,UiHAlign.Right,UiVAlign.Top);
		trackerKey=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(trackerKey,Vector4.Zero);Ui.SetImageCornerRadius(trackerKey,3);Ui.SetImageStroke(trackerKey,1,HudTheme.SlotEdge);
		trackerKeyText=ShellText("J",11,HudTheme.Text);Ui.SetTextAlign(trackerKeyText,UiHAlign.Center,UiVAlign.Middle);
		trackerTitle=ShellText("",19,Bright,HudTheme.HeadingFont);Ui.SetTextShadow(trackerTitle,new(0,0,0,1),new(0,1));
		for(int i=0;i<QuestTracker.MainStages;i++)
		{
			trackerMarks[i]=ShellText(OathmereIcons.Check,13,HudTheme.Accent,OathmereIcons.Family);Ui.SetTextAlign(trackerMarks[i],UiHAlign.Center,UiVAlign.Middle);
			trackerDiamonds[i]=Panel(Vector2.Zero,0,0,1,1);Ui.SetRotation(trackerDiamonds[i],45);
			trackerRows[i]=ShellText("",15,HudTheme.Text);Ui.SetTextShadow(trackerRows[i],new(0,0,0,1),new(0,1));
			trackerHints[i]=ShellText("",13,HudTheme.Muted);Ui.SetTextShadow(trackerHints[i],new(0,0,0,1),new(0,1));
			trackerStrikes[i]=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(trackerStrikes[i],Faded);
		}
	}
	private void BuildHiddenOverlay()
	{
		Entity previous=canvas;hiddenCanvas=hudWidgets.Own(Ui.CreateCanvas());ConfigureHudCanvas(hiddenCanvas);
		if(!Ui.SetCanvasSortBias(hiddenCanvas,25))throw new InvalidOperationException("Hidden-UI layer is unavailable");
		canvas=hiddenCanvas;
		hiddenToast=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(hiddenToast,new(18/255f,11/255f,9/255f,.7f));Ui.SetImageStroke(hiddenToast,1,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.35f));
		hiddenToastText=ShellText("UI hidden · press F10 to show it again",13,new(207/255f,194/255f,179/255f,1));Ui.SetTextAlign(hiddenToastText,UiHAlign.Center,UiVAlign.Middle);
		restoreButton=Button("",Vector2.Zero,0,0,1,1);
		if(hudSkins.TryGetValue(restoreButton,out HudSkin? round))foreach(Entity layer in new[]{round.Shadow,round.Trim,round.Body})Ui.SetImageCornerRadius(layer,20);
		restoreIcon=ShellText(OathmereIcons.Eye,20,HudTheme.Accent,OathmereIcons.Family);Ui.SetTextAlign(restoreIcon,UiHAlign.Center,UiVAlign.Middle);
		canvas=previous;hiddenCanvas.SetActive(false);
	}
	private void LayoutHudShell()
	{
		if(!shellReady)return;
		HudLayout hud=HudLayout.Calculate(HudWidth,HudHeight);ribbonShown=hud.HasRibbon;
		void Rect(Entity entity,Vector4 r)=>Place(entity,Vector2.Zero,r.X,r.Y,r.Z,r.W);
		Vector2 Center(Vector4 r)=>HudScreen(new Vector2(r.X+r.Z/2,r.Y+r.W/2));
		Rect(ribbonFrame,hud.Ribbon);Rect(ribbonDivider,hud.RibbonDivider);
		Rect(partyRibbon,hud.RibbonSlot(4));Rect(atlasRibbon,hud.RibbonSlot(5));Rect(closeAllRibbon,hud.RibbonSlot(7));Rect(hideRibbon,hud.RibbonSlot(8));
		Vector2 party=Center(hud.RibbonSlot(4)),atlas=Center(hud.RibbonSlot(5)),closeAll=Center(hud.RibbonSlot(7)),hide=Center(hud.RibbonSlot(8));
		RibbonPartyX=party.X;RibbonPartyY=party.Y;RibbonAtlasX=atlas.X;RibbonAtlasY=atlas.Y;RibbonCloseAllX=closeAll.X;RibbonCloseAllY=closeAll.Y;RibbonHideX=hide.X;RibbonHideY=hide.Y;
		for(int i=0;i<9;i++){Vector4 slot=hud.RibbonSlot(i);Rect(ribbonIcons[i],slot);Rect(ribbonKeyText[i],new(slot.X,slot.Y,slot.Z-2,slot.W));}
		// The dock buttons show words on the compact tab row and the mockup's glyphs on the ribbon.
		Entity[] dock={bagToggle,skillsToggle,gearToggle,journalToggle};
		for(int i=0;i<dock.Length;i++)if(hudSkins.TryGetValue(dock[i],out HudSkin? skin))Ui.SetText(skin.Label,ribbonShown ? "" : DockLabels[i]);
		Vector4 restore=HudShortcuts.RestoreButton(hud),toast=HudShortcuts.HiddenToast(hud,MathF.Min(330,hud.Width-16));
		Rect(restoreButton,restore);Rect(restoreIcon,restore);Rect(hiddenToast,toast);Rect(hiddenToastText,toast);Ui.SetImageCornerRadius(hiddenToast,HudTheme.PillRadius(toast));
		Vector2 restorePoint=Center(restore);UiRestoreX=restorePoint.X;UiRestoreY=restorePoint.Y;
		Ui.SetTextRunColors(hiddenToastText,[new TextColorRun(System.Text.Encoding.UTF8.GetByteCount("UI hidden · press "),3,HudTheme.Text)]);
		Vector4 pill=hud.XpPill;
		if(pill.Z>0)
		{
			Rect(xpPanel,pill);Ui.SetImageCornerRadius(xpPanel,pill.W/2);
			Vector4 socket=new(pill.X+6,pill.Y+6,34,34);Rect(xpSocket,socket);Rect(xpIcon,new(socket.X+7,socket.Y+7,20,20));
			float left=socket.X+socket.Z+10,width=pill.X+pill.Z-12-left;
			Rect(xpName,new(left,pill.Y+8,width*.6f,17));Rect(xpValue,new(left+width*.4f,pill.Y+8,width*.6f,17));
			Rect(xpTrack,new(left,pill.Y+29,width,6));
			Rect(xpGain,new(pill.X+pill.Z-118,pill.Y+pill.W+6,100,22));
		}
		trackerKeyState="";
	}
	private void SetTrackerActive(bool active)
	{
		if(!shellReady)return;
		foreach(Entity e in new[]{trackerEdge,trackerDiamond,trackerKicker,trackerJournal,trackerKey,trackerKeyText,trackerTitle})e.SetActive(active);
		for(int i=0;i<QuestTracker.MainStages;i++){bool row=active && i<trackerRowsShown.Count;trackerRows[i].SetActive(row);trackerMarks[i].SetActive(row && trackerRowsShown[i].State==TrackerRowState.Done);trackerDiamonds[i].SetActive(row && trackerRowsShown[i].State!=TrackerRowState.Done);trackerHints[i].SetActive(row && trackerRowsShown[i].Hint.Length>0);trackerStrikes[i].SetActive(row && trackerRowsShown[i].State==TrackerRowState.Done);}
		if(!HudLayout.Calculate(HudWidth,HudHeight).Compact)return;
		trackerKicker.SetActive(false);trackerJournal.SetActive(false);trackerKey.SetActive(false);trackerKeyText.SetActive(false);
	}
	// Rebuilt only when the copy, connection or size changes; every line is clipped to the rail.
	private void UpdateTracker(JourneyGoal goal,bool mainStory,string localTitle)
	{
		if(!shellReady || !adventurePanel.IsValid)return;
		HudLayout hud=HudLayout.Calculate(HudWidth,HudHeight);bool compact=hud.Compact;
		string heading=QuestTracker.Heading(Connected,mainStory,AdventureStage,localTitle);
		List<TrackerRow> rows=QuestTracker.Rows(Connected,mainStory,AdventureStage,goal.Title,goal.Instruction,compact);
		string state=heading+"|"+string.Join("|",rows)+"|"+HudWidth+"x"+HudHeight;
		if(state==trackerKeyState)return;
		trackerKeyState=state;trackerRowsShown=rows;trackerRect=QuestTracker.Rect(hud,rows);Vector4 r=trackerRect;
		TrackerText=heading+"\n"+string.Join("\n",rows.ConvertAll(row=>row.State+": "+row.Text+(row.Hint.Length>0 ? " / "+row.Hint : "")));
		QuestTracker.Metrics m=QuestTracker.For(compact);
		void Rect(Entity entity,Vector4 rect)=>Place(entity,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);
		Rect(adventurePanel,r);Rect(trackerEdge,new(r.X,r.Y,2,r.W));PlaceCentered(trackerDiamond,new(r.X+1,r.Y+(compact ? 9 : 18)),8);
		float x=r.X+(compact ? 12 : 16),width=r.Z-(compact ? 20 : 30),y=r.Y+m.Pad;
		Rect(trackerKicker,new(x,y,120,m.Kicker));Rect(trackerJournal,new(r.X+r.Z-14-18-80,y,76,m.Kicker));Rect(trackerKey,new(r.X+r.Z-14-16,y,16,15));Rect(trackerKeyText,new(r.X+r.Z-14-16,y,16,15));
		y+=m.Kicker;Rect(trackerTitle,new(x,y,width,m.Title));Ui.SetFontSize(trackerTitle,m.TitleFont);Ui.SetText(trackerTitle,StoryPanelLayout.Heading(heading,width,text=>Ui.MeasureTextWidth(trackerTitle,text)));
		y+=m.Title+m.TitleGap;
		for(int i=0;i<QuestTracker.MainStages;i++)
		{
			if(i>=rows.Count){Ui.SetText(trackerRows[i],"");Ui.SetText(trackerHints[i],"");continue;}
			TrackerRow row=rows[i];float textX=x+22,textWidth=width-22;
			Vector4 mark=new(x,y,14,m.Row);Rect(trackerMarks[i],mark);
			PlaceCentered(trackerDiamonds[i],new(x+7,y+m.Row/2),8);
			bool current=row.State==TrackerRowState.Current;
			Ui.SetImageColor(trackerDiamonds[i],current ? HudTheme.Accent : Vector4.Zero);Ui.SetImageStroke(trackerDiamonds[i],current ? 0 : 1.5f,HudTheme.Muted);
			Ui.SetImageShadow(trackerDiamonds[i],current ? new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.6f) : Vector4.Zero,Vector2.Zero,6);
			Rect(trackerRows[i],new(textX,y,textWidth,m.Row));Ui.SetFontSize(trackerRows[i],m.Font);
			string text=StoryPanelLayout.Heading(row.Text,textWidth,t=>Ui.MeasureTextWidth(trackerRows[i],t));Ui.SetText(trackerRows[i],text);
			Ui.SetTextColor(trackerRows[i],row.State==TrackerRowState.Done ? Faded : current ? Bright : HudTheme.Muted);
			float measured=Ui.MeasureTextWidth(trackerRows[i],text);Rect(trackerStrikes[i],new(textX,y+m.Row/2+1,MathF.Max(0,MathF.Min(textWidth,measured)),1));
			y+=m.Row;
			if(row.Hint.Length>0)
			{
				Rect(trackerHints[i],new(textX,y,textWidth,m.Hint));Ui.SetFontSize(trackerHints[i],m.HintFont);
				Ui.SetText(trackerHints[i],StoryPanelLayout.Heading(row.Hint,textWidth,t=>Ui.MeasureTextWidth(trackerHints[i],t)));y+=m.Hint;
			}
			y+=m.RowGap;
		}
		ObjectiveX=(r.X+r.Z/2)*HudScale;ObjectiveY=(r.Y+r.W/2)*HudScale;
	}
	public int ChatRunCount;
	public string ChatRunSummary="";
	private Entity chatTabRule,chatTabGlint,chatUnderline,chatWell,chatChip,chatChipText,chatSpeaker;
	private Vector4 chatTextRect;
	// Near speakers are RsChat's #c9c4b9 in Ember, a lighter grey than the muted tabs.
	private static readonly Vector4 NearSpeaker=new(207/255f,194/255f,179/255f,1);
	// RsChat colours the channel tag and speaker, and system lines, as runs over the one chat text.
	private static Vector4 ChatToneColor(ChatTone tone)=>tone switch {ChatTone.System=>HudTheme.DangerText,ChatTone.World=>HudTheme.Mana,ChatTone.Party=>PartyCyan,ChatTone.Nearby=>NearSpeaker,_=>HudTheme.Muted};
	private void ApplyChatRuns(List<ChatRun> runs)
	{
		TextColorRun[] colored=new TextColorRun[runs.Count];
		for(int i=0;i<runs.Count;i++)colored[i]=new(runs[i].Start,runs[i].Length,ChatToneColor(runs[i].Tone));
		Ui.SetTextRunColors(chatLog,colored);
		List<TextFontRun> bold=new();
		foreach(ChatRun run in runs)if(run.Bold)bold.Add(new(run.Start,run.Length,HudTheme.BoldFont));
		Ui.SetTextRunFonts(chatLog,bold.ToArray());
		ChatRunCount=runs.Count;ChatRunSummary=string.Join(",",runs.ConvertAll(run=>run.Tone+"@"+run.Start+"+"+run.Length));
	}
	// Built before the chat text box, so the input well sits beneath it.
	private void BuildChatChrome()
	{
		chatTabRule=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(chatTabRule,HudTheme.Outer);
		chatTabGlint=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(chatTabGlint,new(1,1,1,.06f));
		chatUnderline=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(chatUnderline,HudTheme.Accent);
		chatWell=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(chatWell,HudTheme.Pressed);Ui.SetImageCornerRadius(chatWell,3);Ui.SetImageShadow(chatWell,new(0,0,0,.7f),new(0,2),4,0,true);
		chatChip=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(chatChip,Vector4.Zero);Ui.SetImageCornerRadius(chatChip,3);Ui.SetImageStroke(chatChip,1,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.45f));
		chatChipText=ShellText("NEAR",12,HudTheme.Accent,HudTheme.BoldFont);Ui.SetTextAlign(chatChipText,UiHAlign.Center,UiVAlign.Middle);
		chatSpeaker=ShellText("",15,HudTheme.Text,HudTheme.BoldFont);Ui.SetTextAlign(chatSpeaker,UiHAlign.Left,UiVAlign.Middle);
	}
	// The input row: channel chip, the traveller's own name, then the real text box.
	private void LayoutChatInputRow()
	{
		Vector4 input=socialDock.Input;if(input.Z<=0){chatTextRect=input;return;}
		bool compact=CompactHud;
		string chip=ChatChannel switch {"world"=>"WORLD","party"=>"PARTY",_=>"NEAR"};Ui.SetText(chatChipText,chip);Ui.SetFontSize(chatChipText,12);
		// RsChat's chip: 12 unit caps, 5 unit padding inside a 1 unit border, 19 high, 10 in from the well.
		float chipWidth=compact ? 0 : MathF.Max(36,Ui.MeasureTextWidth(chatChipText,chip)+12),pad=compact ? 8 : 10;
		string speaker=compact ? "" : ChatUiLogic.Clip(DisplayName,16)+":";Ui.SetText(chatSpeaker,speaker);Ui.SetFontSize(chatSpeaker,chatLayout.Font);
		float speakerWidth=speaker.Length==0 ? 0 : MathF.Max(0,Ui.MeasureTextWidth(chatSpeaker,speaker))+8;
		// The text box keeps at least half the row, so a route's centre click always reaches it.
		float gap=chipWidth>0 ? 8 : 0,lead=MathF.Min(chipWidth+gap+speakerWidth,input.Z/2-pad);
		Place(chatWell,Vector2.Zero,input.X,input.Y,input.Z,input.W);
		Place(chatChip,Vector2.Zero,input.X+pad,input.Y+(input.W-19)/2,chipWidth,19);Place(chatChipText,Vector2.Zero,input.X+pad,input.Y+(input.W-19)/2,chipWidth,19);
		if(chipWidth<=0){chatChip.SetActive(false);chatChipText.SetActive(false);}
		Place(chatSpeaker,Vector2.Zero,input.X+pad+chipWidth+gap,input.Y,MathF.Max(0,lead-chipWidth-gap),input.W);
		// The engine text box insets its own text by 8 units; start the box that much early so the text lands where RsChat puts the field.
		float start=input.X+pad+lead-TextBoxPadding;
		chatTextRect=new(start,input.Y,input.X+input.Z-start,input.W);
		Place(chatInput,Vector2.Zero,chatTextRect.X,chatTextRect.Y,chatTextRect.Z,chatTextRect.W);
		ChatInputX=(chatTextRect.X+chatTextRect.Z/2)*HudScale;ChatInputY=(chatTextRect.Y+chatTextRect.W/2)*HudScale;
		// The tab strip's divider and, on desktop, its 6% highlight run the full board width.
		Vector4 panel=socialDock.Panel;float divider=chatLayout.Divider-chatLayout.Panel.Y+panel.Y,inset=ChatLayout.Outline;
		Place(chatTabRule,Vector2.Zero,panel.X+inset,divider,MathF.Max(0,panel.Z-2*inset),1);Place(chatTabGlint,Vector2.Zero,panel.X+inset,divider+1,MathF.Max(0,panel.Z-2*inset),1);
	}
	private const float TextBoxPadding=8;
	private bool AnyHudLayerOpen=>SessionOpen || SkillsOpen || JournalOpen || GearOpen || AppearanceOpen || SuppliesOpen || RecipeOpen || DialogueOpen || MapExpanded || ContextOpen || PartyRosterOpen || inventoryGesture.Active || SelectedItem.Length>0 || CompactHud && BackpackOpen;
	private void SetUiHidden(bool hidden)
	{
		if(hidden){CloseAllPanels();SelectedItem="";selectedItemSlot=-1;Ui.ClearFocus();keyboardUiMode=false;}
		UiHidden=hidden;ApplyUiHidden();
	}
	private void ApplyUiHidden()
	{
		if(!shellReady)return;
		hiddenCanvas.SetActive(UiHidden);
		if(UiHidden){canvas.SetActive(false);tooltipCanvas.SetActive(false);}
		else if(!canvas.ActiveInHierarchy && !AppearanceOpen && !DialogueCoversHud)canvas.SetActive(true);
	}
	private bool PointerOnRestore()=>UiHidden && shellReady && Contains(HudShortcuts.RestoreButton(HudLayout.Calculate(HudWidth,HudHeight)),HudPointer);
	private bool PointerOnHudShell()
	{
		if(!shellReady)return false;HudLayout hud=HudLayout.Calculate(HudWidth,HudHeight);
		return ribbonShown && Contains(hud.Ribbon,HudPointer) || xpPanel.ActiveInHierarchy && Contains(hud.XpPill,HudPointer);
	}
	// Runs before every other HUD handler: F10, Shift+Esc and Esc must see the state the frame started with.
	private bool HandleHudShellInput()
	{
		if(!shellReady)return false;
		// Letters and Shift+Esc stand down only for text entry, like K/J/M; keyboard-navigation focus also keeps Esc from opening the menu.
		bool typing=HudShortcuts.Typing(SocialKeyboardCaptured || Ui.IsEditing(chatInput),Ui.IsEditing(nameBox),false);
		bool focused=HudShortcuts.Typing(typing,false,keyboardUiMode && Ui.HasFocus);
		bool shift=Input.IsKeyDown(Key.LeftShift) || Input.IsKeyDown(Key.RightShift),escape=Input.IsKeyPressed(Key.Escape),pressed=Input.IsMousePressed(MouseButton.Left);
		if(HudShortcuts.ToggleHidden(Input.IsKeyPressed(Key.F10),typing)){SetUiHidden(!UiHidden);return true;}
		if(UiHidden)
		{
			if(Ui.WasActivated(restoreButton)){SetUiHidden(false);return true;}
			return PointerOnRestore() && (pressed || Input.IsMouseReleased(MouseButton.Left));
		}
		bool layerOpen=AnyHudLayerOpen;
		if(HudShortcuts.CloseAll(escape,shift,typing) || ribbonShown && Ui.WasActivated(closeAllRibbon)){CloseAllPanels();SelectedItem="";selectedItemSlot=-1;Ui.ClearFocus();return true;}
		if(ribbonShown && Ui.WasActivated(hideRibbon)){SetUiHidden(true);return true;}
		if(HudShortcuts.OpensMenu(escape,shift,focused,layerOpen,UiHidden)){CancelInventoryGesture();SessionOpen=true;SetSkillsOpen(false);BackpackOpen=false;Ui.ClearFocus();return true;}
		// Unlike tab clicks, B and G also switch between compact's full-screen Skills/Journal/Gear/Backpack sheets, as K and J do.
		// During a conversation B, G and P act as their ribbon buttons do; a board they open closes the conversation
		bool panels=!ContextOpen && !DialogueCoversHud && !AppearanceOpen && !(CompactHud && (RecipeOpen || SuppliesOpen || SessionOpen || MapExpanded));
		if(HudShortcuts.Panel(Input.IsKeyPressed(Key.B),typing,UiHidden) && panels){if(CompactHud && GearOpen)ToggleGear();ActivateBagTab();return true;}
		if(HudShortcuts.Panel(Input.IsKeyPressed(Key.G),typing,UiHidden) && panels && wardrobeReady && !MapExpanded){CloseStationRecipes();ToggleGear();return true;}
		bool partyKey=HudShortcuts.Panel(Input.IsKeyPressed(Key.P),typing,UiHidden) && !ContextOpen && !DialogueCoversHud && !AppearanceOpen;
		if(Connected && (partyKey || ribbonShown && Ui.WasActivated(partyRibbon))){PartyRosterOpen=!PartyRosterOpen;ReleaseSocialFocus();return true;}
		if(ribbonShown && Ui.WasActivated(atlasRibbon)){SetMapExpanded(!MapExpanded);return true;}
		// Presses on the dock tabs fall through to their press handlers; PointerOnHud keeps ribbon gaps off the world.
		return false;
	}
	private void UpdateHudShell(float deltaTime)
	{
		if(!shellReady)return;
		ApplyUiHidden();
		HudLayout hud=HudLayout.Calculate(HudWidth,HudHeight);
		if(ribbonShown!=hud.HasRibbon)LayoutHudShell();
		bool ribbon=ribbonShown && !UiHidden;
		SetHudActive(ribbonFrame,ribbon);ribbonDivider.SetActive(ribbon);
		Entity[] buttons={bagToggle,skillsToggle,gearToggle,journalToggle,partyRibbon,atlasRibbon,sessionToggle,closeAllRibbon,hideRibbon};
		bool[] on={BackpackVisible && !GearOpen && !AppearanceOpen && !SuppliesOpen,SkillsOpen,GearOpen || AppearanceOpen || SuppliesOpen,JournalOpen,PartyRosterOpen,MapExpanded,SessionOpen,false,false};
		SetHudActive(partyRibbon,ribbon && Connected);SetHudActive(atlasRibbon,ribbon);SetHudActive(closeAllRibbon,ribbon);SetHudActive(hideRibbon,ribbon);
		int active=-1;
		for(int i=0;i<9;i++)
		{
			bool shown=ribbon && buttons[i].IsValid && buttons[i].ActiveInHierarchy;
			ribbonIcons[i].SetActive(shown);ribbonKeyText[i].SetActive(shown && RibbonKeys[i].Length>0);
			if(!shown)continue;
			if(i>=4 && i!=6)StyleTab(buttons[i],on[i]);
			if(i==6)StyleTab(sessionToggle,SessionOpen);
			Ui.SetTextColor(ribbonIcons[i],on[i] ? HudTheme.Accent : Ui.IsHovered(buttons[i]) ? HudTheme.Text : HudTheme.Muted);
			if(on[i] && active<0)active=i;
		}
		ribbonMarker.SetActive(active>=0);
		if(active>=0){Vector4 slot=hud.RibbonSlot(active);PlaceCentered(ribbonMarker,new(slot.X-5,slot.Y+slot.W/2),8);}
		bool badge=ribbon && Connected && social.Invites.Count>0;ribbonBadge.SetActive(badge);
		if(badge){Vector4 slot=hud.RibbonSlot(4);Place(ribbonBadge,Vector2.Zero,slot.X+slot.Z-9,slot.Y+2,7,7);}
		UpdateXpPill(hud);
	}
	private void UpdateXpPill(HudLayout hud)
	{
		Vector4 pill=hud.XpPill;int skill=xpPill.Skill;
		bool visible=skill>=0 && skill<SkillUiLogic.Count && Connected && pill.Z>0 && !CompactFullModal && !MapExpanded && !DialogueCoversHud && !SessionOpen && !(hud.Compact && ActivityExpanded);
		foreach(Entity e in new[]{xpPanel,xpSocket,xpName,xpValue,xpTrack,xpFill})e.SetActive(visible);
		xpIcon.SetActive(false);xpGain.SetActive(visible && xpPill.GainRemaining>0);
		if(!visible){XpPillText="";return;}
		SetSkillPicture(xpIcon,skill);xpIcon.SetActive(true);
		int xp=skillXp[skill],level=skillLogic.Level(xp);string name=skillLogic.Skills[skill].Name,label=name+" "+level;
		Ui.SetText(xpName,label);Ui.SetTextRunColors(xpName,[new TextColorRun(System.Text.Encoding.UTF8.GetByteCount(name+" "),System.Text.Encoding.UTF8.GetByteCount(level.ToString(System.Globalization.CultureInfo.InvariantCulture)),HudTheme.Accent)]);
		string progress=XpPillTracker.Progress(xp,level,skillLogic.Thresholds);Ui.SetText(xpValue,progress);
		Vector4 track=new(pill.X+50,pill.Y+29,pill.X+pill.Z-12-(pill.X+50),6);Place(xpFill,Vector2.Zero,track.X,track.Y,track.Z*skillLogic.Progress(xp),track.W);
		Ui.SetText(xpGain,"+"+xpPill.Gain+" XP");
		XpPillText=label+" / "+progress+(xpPill.GainRemaining>0 ? " / +"+xpPill.Gain+" XP" : "");
	}
}
