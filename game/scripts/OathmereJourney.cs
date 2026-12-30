using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using AetherCore;

public sealed partial class OathmereClient
{
	public string NextGoal="",NextGoalHint="";
	public float JourneyTrackX,JourneyTrackY;
	private Entity journeyTrack,journeyTitle,journeyQuest;
	private Entity journalBodyPrevious,journalBodyNext,journalBodyPageLabel;
	private int journalBodyPage;
	private string journalBodyKey="";
	public int JournalBodyPage=>journalBodyPage+1;
	public int JournalBodyPageCount {get;private set;}=1;
	public float JournalBodyPreviousX,JournalBodyPreviousY,JournalBodyNextX,JournalBodyNextY;
	// Screen centres of the story rows and the two close buttons, for the pixel drivers
	public readonly float[] JournalRowX=new float[JournalBoardLayout.MaxRows],JournalRowY=new float[JournalBoardLayout.MaxRows];
	public float JournalCloseX,JournalCloseY;
	// RsJournal colours after the Ember mapping (tools/render_ember_mockup.mjs) of the mockup's own values
	private static readonly Vector4 JournalLine=Hex(0x2b2624),JournalWell=Hex(0x161413),JournalBody=Hex(0xcfc2b3),JournalCheckInk=Hex(0x291101),JournalIconTop=Hex(0x4a3a1c),JournalIconBottom=Hex(0x100e0e);
	private Entity journalListPanel,journalListTitle,journalRuleLeft,journalRuleRight,journalListClose,journalDetailPanel,journalDetailClose;
	private Entity journalFooterRule,journalFooterStar,journalFooterText,journalFooterCountGlyph,journalFooterCount;
	private Entity journalIcon,journalIconGlyph,journalTagGlyph,journalTagText,journalGiver,journalTrackWell,journalCard,journalCardDiamond,journalCardTitle,journalQuote,journalRewardHeading;
	private readonly Entity[] journalRows=new Entity[JournalBoardLayout.MaxRows],journalRowIcons=new Entity[JournalBoardLayout.MaxRows],journalRowGlyphs=new Entity[JournalBoardLayout.MaxRows],journalRowTitles=new Entity[JournalBoardLayout.MaxRows];
	private readonly Entity[] journalPips=new Entity[JournalBoardLayout.MaxRows*JournalBoardLayout.MaxPips];
	private readonly Entity[] journalStepLinks=new Entity[JournalBoardLayout.MaxSteps],journalStepSockets=new Entity[JournalBoardLayout.MaxSteps],journalStepGlyphs=new Entity[JournalBoardLayout.MaxSteps],journalStepChecks=new Entity[JournalBoardLayout.MaxSteps],journalStepCheckGlyphs=new Entity[JournalBoardLayout.MaxSteps],journalStepLabels=new Entity[JournalBoardLayout.MaxSteps];
	private readonly Entity[] journalChips=new Entity[JournalBoardLayout.MaxChips],journalChipIcons=new Entity[JournalBoardLayout.MaxChips],journalChipHave=new Entity[JournalBoardLayout.MaxChips],journalChipNeed=new Entity[JournalBoardLayout.MaxChips],journalChipChecks=new Entity[JournalBoardLayout.MaxChips];
	private readonly Entity[] journalRewardTiles=new Entity[JournalBoardLayout.MaxRewards],journalRewardBoxes=new Entity[JournalBoardLayout.MaxRewards],journalRewardIcons=new Entity[JournalBoardLayout.MaxRewards],journalRewardGlyphs=new Entity[JournalBoardLayout.MaxRewards],journalRewardLabels=new Entity[JournalBoardLayout.MaxRewards];
	private readonly List<Entity> journalListGroup=new(),journalDetailGroup=new(),journalPool=new();
	private string journalBoardKey="";
	private JourneyGoal CurrentJourney()=>TrackedLocalJourney() ?? MainJourney();
	private JourneyGoal MainJourney()
	{
		bool Blade(string item)=>item is "copper_sword" or "copper_mace" or "copper_dagger" or "iron_sword" or "iron_mace" or "iron_dagger" or "steel_sword" or "steel_mace" or "steel_dagger" or "tempered_sword" or "warden_blade";
		bool owned=Blade(EquippedWeapon);foreach(var item in inventory)if(Blade(item.Key) && item.Value>0)owned=true;
		bool questBlade=AdventureStage==1 ? CopperSwords>0 || EquippedWeapon=="copper_sword" : owned;
		int supplies=AdventureStage==2 && !WardenCombatNearby && CurrentAction!="attack" ? Bread : 2;
		return AdventureUiLogic.NextStep(AdventureStage,Logs,Ore,CopperBars,questBlade,Blade(EquippedWeapon),supplies,Coins);
	}
	private bool TryJourneyDestination(out Vector2 destination,out string title)
	{
		JourneyGoal goal=CurrentJourney();title=goal.Title;destination=default;if(goal.Destination.StartsWith("resident:",StringComparison.Ordinal))return TryLocalJourneyDestination(out destination);
		int target=goal.Destination switch{"guide"=>guideId,"furnace"=>601,"anvil"=>602,"bakery"=>603,"contract"=>604,"warden"=>wardenId,"slime"=>slimeId,_=>0};
		float nearest=float.MaxValue;bool found=false;Vector2 player=MapPlayer();
		foreach(MapLocation location in mapLocations)
		{
			bool match=target>0 && location.Target==target;
			if(goal.Destination is "tree" or "ore")foreach(Resource resource in resources)if(resource.Id==location.Target && (goal.Destination=="tree" ? resource.Kind=="tree" : resource.Kind!="tree"))match=true;
			float distance=Vector2.DistanceSquared(player,location.Position);if(match && distance<nearest){found=true;nearest=distance;destination=location.Position;}
		}
		return found;
	}
	private void ShowJourneyOnMap()
	{
		if(CurrentJourney().Destination=="bag"){SetSkillsOpen(false);BackpackOpen=true;SetBackpackClosed(false);commandNotice.Show(CurrentJourney().Instruction);return;}
		if(!TryJourneyDestination(out Vector2 point,out string title))return;SetMapExpanded(true);SelectMapDestination(point);MapSelectionName=MapInspection=title;atlasView?.Focus(point,VillageMapLayout.Calculate(HudWidth,HudHeight,true).Viewport,3);
	}
	private bool JournalInputActive=>JournalOpen && !DialogueOpen && !AppearanceOpen && !SuppliesOpen && !MapExpanded && !SessionOpen && !ContextOpen;
	// What the journal shows for one story: the real stages or steps, the real requirements and the real payout.
	private sealed class JournalView
	{
		public bool Main;
		public string Tag="",Title="",Giver="",CardTitle="",Body="",Quote="",Reward="",RewardHeading="";
		public bool ActionShown=true;
		public int Done,Current=-1;
		public readonly List<string> Steps=new();
		public List<JourneyChip> Chips=new();
		public List<string> Rewards=new();
		public string Signature()=>string.Join("|",Main,Tag,Title,Giver,CardTitle,Body,Quote,RewardHeading,ActionShown,Done,Current,string.Join(",",Steps),string.Join(",",Chips),string.Join(",",Rewards));
	}
	private static int StepIndex(LocalStoryDefinition story,string state)
	{
		for(int i=0;i<story.Steps.Count;i++)if(story.Steps[i].Id==state)return i;
		return -1;
	}
	private static string Capital(string text)=>text.Length==0 ? text : char.ToUpperInvariant(text[0])+text[1..];
	private JournalView MainJournalView()
	{
		JournalView v=new(){Main=true,Tag="MAIN STORY",Giver="Elowen"};
		JourneyGoal goal=MainJourney();string[] lines=JournalObjective.Split('\n');
		string reward="";foreach(string line in lines)if(line.StartsWith("Reward:",StringComparison.Ordinal))reward=line;
		v.Title=QuestTracker.MainStory;
		v.CardTitle=Connected ? goal.Title : "Offline";
		v.Body=Connected ? goal.Instruction : "Reconnect to continue your adventure.";
		if(Connected)
		{
			List<string> details=new(){goal.Instruction};
			for(int i=1;i<lines.Length;i++)if(!lines[i].StartsWith("Reward:",StringComparison.Ordinal))details.Add(lines[i]);
			v.Body=string.Join('\n',details);
			v.Chips=AdventureUiLogic.Chips(AdventureStage,Logs,Ore,CopperBars,Bread);
			v.Rewards=AdventureUiLogic.RewardTiles(reward);v.RewardHeading=AdventureUiLogic.RewardHeading(AdventureStage);
		}
		v.Steps.AddRange(AdventureUiLogic.StageTitles);v.Done=Math.Min(AdventureStage,AdventureUiLogic.StageTitles.Length);
		v.Current=Connected && AdventureStage<AdventureUiLogic.StageTitles.Length ? AdventureStage : -1;
		return v;
	}
	private JournalView LocalJournalView(LocalStoryDefinition story)
	{
		JournalView v=new(){Tag="LOCAL STORY",Title=story.Title,Giver=ResidentName(story.Giver),Quote=story.Intro};
		string state=StoryState(story),skill=story.Skill.Length==0 ? "" : Capital(story.Skill)+" ";
		v.Rewards=AdventureUiLogic.RewardTiles("Reward: "+story.Coins+" coins\n"+story.Xp+" "+skill+"XP");v.RewardHeading="ON COMPLETION";
		foreach(var step in story.Steps)v.Steps.Add(ResidentName(step.Resident));
		if(state.Length==0){v.CardTitle="Not started";v.Body="Speak with "+ResidentName(story.Giver)+" to begin.";return v;}
		if(state=="complete"){v.CardTitle="Completed";v.Body="Your help is remembered here.";v.ActionShown=false;v.Done=story.Steps.Count;return v;}
		var current=LocalStoryRules.Step(story,state)!;v.Current=StepIndex(story,state);v.Done=Math.Max(0,v.Current);
		v.CardTitle=(current.Items.Count>0 ? "Deliver to " : "Speak with ")+ResidentName(current.Resident);v.Body=current.Text;
		foreach(var item in current.Items)v.Chips.Add(new(item.Key,inventory.TryGetValue(item.Key,out int count) ? Math.Min(count,item.Value) : 0,item.Value));
		return v;
	}
	private Entity JournalGlyph(string glyph,float size,Vector4 color,List<Entity>? group=null)
	{
		Entity e=SkillGlyph(glyph,size,color);group?.Add(e);return e;
	}
	private Entity JournalText(float size,Vector4 color,UiHAlign align,string font,List<Entity> group)
	{
		Entity e=SkillText(size,color,align,font);group.Add(e);return e;
	}
	private Entity JournalImage(Vector4 color,float radius,List<Entity> group)
	{
		Entity e=SkillImage(color,radius);group.Add(e);return e;
	}
	private void BuildJourneyHud()
	{
		journeyTitle=TextElement(Vector2.Zero,0,0,1,1,"JOURNAL",20,Gold);Ui.SetFont(journeyTitle,HudTheme.HeadingFont);
		// The list board
		journalListPanel=FramedPanel(Vector2.Zero,0,0,1,1);StyleForgeBoard(journalListPanel,false);journalListGroup.Add(journalListPanel);
		journalRuleLeft=JournalImage(Vector4.One,0,journalListGroup);StyleTitleRule(journalRuleLeft,true);journalRuleRight=JournalImage(Vector4.One,0,journalListGroup);StyleTitleRule(journalRuleRight,false);
		journalListTitle=JournalText(14,HudTheme.TextBright,UiHAlign.Center,HudTheme.HeadingFont,journalListGroup);Ui.SetText(journalListTitle,"JOURNAL");Ui.SetTextShadow(journalListTitle,new(0,0,0,1),new(0,-1));
		journalListClose=GlyphButton(OathmereIcons.Close);journalListGroup.Add(journalListClose);
		for(int i=0;i<JournalBoardLayout.MaxRows;i++)
		{
			journalRows[i]=SkillImage(Vector4.One,3);journalRowIcons[i]=SkillImage(Vector4.One,3);journalRowGlyphs[i]=SkillGlyph(OathmereIcons.Flame,20,HudTheme.CoinGold);
			journalRowTitles[i]=SkillText(14,HudTheme.TextBright,UiHAlign.Left,HudTheme.BoldFont);Ui.SetClip(journalRowTitles[i],true);
			journalPool.Add(journalRows[i]);journalPool.Add(journalRowIcons[i]);journalPool.Add(journalRowGlyphs[i]);journalPool.Add(journalRowTitles[i]);
			for(int p=0;p<JournalBoardLayout.MaxPips;p++){Entity pip=journalPips[i*JournalBoardLayout.MaxPips+p]=SkillImage(HudTheme.Outer,2);journalPool.Add(pip);}
		}
		journalFooterRule=JournalImage(HudTheme.Outer,0,journalListGroup);journalFooterStar=JournalGlyph(OathmereIcons.StarFilled,14,HudTheme.CoinGold,journalListGroup);
		journalFooterText=JournalText(13,HudTheme.Muted,UiHAlign.Left,HudTheme.BodyFont,journalListGroup);
		journalFooterCountGlyph=JournalGlyph(OathmereIcons.Receipt,14,Hex(0xe8c46a),journalListGroup);journalFooterCount=JournalText(13,HudTheme.Text,UiHAlign.Right,HudTheme.BoldFont,journalListGroup);
		// The detail board
		journalDetailPanel=FramedPanel(Vector2.Zero,0,0,1,1);StyleForgeBoard(journalDetailPanel,false);journalDetailGroup.Add(journalDetailPanel);
		journalDetailClose=GlyphButton(OathmereIcons.Close);journalDetailGroup.Add(journalDetailClose);
		journalIcon=JournalImage(Vector4.One,0,journalDetailGroup);Ui.SetImageShape(journalIcon,UiImageShape.Polygon,HudTheme.Octagon);Ui.SetImageGradient(journalIcon,UiGradient.Radial,JournalIconTop,JournalIconBottom);
		journalIconGlyph=JournalGlyph(OathmereIcons.Flame,28,HudTheme.CoinGold,journalDetailGroup);
		journalTagGlyph=JournalGlyph(OathmereIcons.StarFilled,12,HudTheme.CoinGold,journalDetailGroup);journalTagText=JournalText(10,HudTheme.CoinGold,UiHAlign.Left,HudTheme.HeadingFont,journalDetailGroup);
		journeyQuest=JournalText(22,HudTheme.TextBright,UiHAlign.Left,HudTheme.HeadingFont,journalDetailGroup);Ui.SetTextShadow(journeyQuest,new(0,0,0,1),new(0,-1));
		journalGiver=JournalText(13,HudTheme.Muted,UiHAlign.Left,HudTheme.BodyFont,journalDetailGroup);
		journalTrackWell=Panel(Vector2.Zero,0,0,1,1);StyleSkillInset(journalTrackWell,5);journalDetailGroup.Add(journalTrackWell);
		for(int s=0;s<JournalBoardLayout.MaxSteps;s++)
		{
			journalStepLinks[s]=SkillImage(JournalLine,0);journalStepSockets[s]=SkillImage(Vector4.One,4);
			journalStepGlyphs[s]=SkillText(24,HudTheme.Accent,UiHAlign.Center,OathmereIcons.Family);
			journalStepChecks[s]=SkillImage(HudTheme.Accent,9);journalStepCheckGlyphs[s]=SkillGlyph(OathmereIcons.Check,12,JournalCheckInk);
			journalStepLabels[s]=SkillText(11,SkillDim,UiHAlign.Center,HudTheme.BoldFont);Ui.SetClip(journalStepLabels[s],true);
			journalPool.Add(journalStepLinks[s]);journalPool.Add(journalStepSockets[s]);journalPool.Add(journalStepGlyphs[s]);journalPool.Add(journalStepChecks[s]);journalPool.Add(journalStepCheckGlyphs[s]);journalPool.Add(journalStepLabels[s]);
		}
		journalCard=JournalImage(Vector4.One,3,journalDetailGroup);Ui.SetImageGradient(journalCard,UiGradient.Linear,Fade(HudTheme.CoinGold,.14f),Fade(HudTheme.CoinGold,.02f),Fade(HudTheme.CoinGold,.02f),.7f,90);Ui.SetImageStroke(journalCard,1,Fade(HudTheme.CoinGold,.55f));
		journalCardDiamond=Panel(Vector2.Zero,0,0,1,1);StyleDiamond(journalCardDiamond,HudTheme.CoinGold);Ui.SetImageShadow(journalCardDiamond,HudTheme.CoinGold,Vector2.Zero,6);journalDetailGroup.Add(journalCardDiamond);
		journalCardTitle=JournalText(16,HudTheme.TextBright,UiHAlign.Left,HudTheme.BoldFont,journalDetailGroup);Ui.SetClip(journalCardTitle,true);
		for(int c=0;c<JournalBoardLayout.MaxChips;c++)
		{
			journalChips[c]=SkillImage(SkillWell,18);Ui.SetImageShadow(journalChips[c],new(0,0,0,.7f),new(0,1),3,0,true);
			journalChipIcons[c]=ItemImage(canvas);journalChipHave[c]=SkillText(14,HudTheme.Text,UiHAlign.Left,HudTheme.BoldFont);journalChipNeed[c]=SkillText(13,SkillDim,UiHAlign.Left,HudTheme.BodyFont);
			journalChipChecks[c]=SkillGlyph(OathmereIcons.Check,13,HudTheme.Accent);
			journalPool.Add(journalChips[c]);journalPool.Add(journalChipIcons[c]);journalPool.Add(journalChipHave[c]);journalPool.Add(journalChipNeed[c]);journalPool.Add(journalChipChecks[c]);
		}
		journeyTrack=Button("Show on map",Vector2.Zero,0,0,1,1);
		journalQuote=JournalText(13,HudTheme.Muted,UiHAlign.Left,HudTheme.BodyFont,journalDetailGroup);Ui.SetTextWrap(journalQuote,true);Ui.SetClip(journalQuote,true);Ui.SetTextAlign(journalQuote,UiHAlign.Left,UiVAlign.Top);
		journalBodyText=TextElement(Vector2.Zero,0,0,1,1,"",14,JournalBody);Ui.SetClip(journalBodyText,true);
		journalBodyPrevious=Button("Previous",Vector2.Zero,0,0,1,1);journalBodyNext=Button("Next",Vector2.Zero,0,0,1,1);
		journalBodyPageLabel=TextElement(Vector2.Zero,0,0,1,1,"",12,HudTheme.Muted);Ui.SetTextAlign(journalBodyPageLabel,UiHAlign.Center,UiVAlign.Middle);
		journalRewardHeading=JournalText(10,SkillDim,UiHAlign.Left,HudTheme.HeadingFont,journalDetailGroup);
		for(int r=0;r<JournalBoardLayout.MaxRewards;r++)
		{
			journalRewardTiles[r]=SkillImage(HudTheme.Inset,3);Ui.SetImageShadow(journalRewardTiles[r],new(0,0,0,.7f),new(0,1),3,0,true);
			journalRewardBoxes[r]=SkillImage(Vector4.One,3);Ui.SetImageGradient(journalRewardBoxes[r],UiGradient.Radial,Fade(Hex(0xe8c46a),.25f),Hex(0x161413));
			journalRewardIcons[r]=ItemImage(canvas);journalRewardGlyphs[r]=SkillGlyph(OathmereIcons.StarFilled,22,HudTheme.CoinGold);
			journalRewardLabels[r]=SkillText(13,HudTheme.TextBright,UiHAlign.Left,HudTheme.BoldFont);Ui.SetClip(journalRewardLabels[r],true);
			journalPool.Add(journalRewardTiles[r]);journalPool.Add(journalRewardBoxes[r]);journalPool.Add(journalRewardIcons[r]);journalPool.Add(journalRewardGlyphs[r]);journalPool.Add(journalRewardLabels[r]);
		}
	}
	private void HideJournalBoard()
	{
		journalBoardKey="";
		foreach(Entity e in journalListGroup)SetHudActive(e,false);foreach(Entity e in journalDetailGroup)SetHudActive(e,false);foreach(Entity e in journalPool)SetHudActive(e,false);
		journeyQuest.SetActive(false);journalBodyText.SetActive(false);journalBodyPageLabel.SetActive(false);journalPage.SetActive(false);
		foreach(Entity e in new[]{journeyTrack,journalBodyPrevious,journalBodyNext,journalPrevious,journalNext})SetHudActive(e,false);
	}
	private static void StyleJournalRow(Entity row,bool selected,bool hover)
	{
		Ui.SetImageColor(row,Lift(Vector4.One,hover));Ui.SetImageCornerRadius(row,3);
		if(selected){Ui.SetImageGradient(row,UiGradient.Radial,Fade(HudTheme.Accent,.16f),SkillBandBottom);Ui.SetImageStroke(row,1,HudTheme.Accent);Ui.SetImageShadow(row,Fade(HudTheme.Accent,.3f),Vector2.Zero,10);}
		else{Ui.SetImageGradient(row,UiGradient.Linear,SkillTileTop,SkillBandBottom,180);Ui.SetImageStroke(row,1,HudTheme.Outer);Ui.SetImageShadow(row,Vector4.Zero,Vector2.Zero,0);}
	}
	private static void StyleJournalSocket(Entity socket,int state)
	{
		Ui.SetImageColor(socket,Vector4.One);
		if(state==1){Ui.SetImageGradient(socket,UiGradient.Radial,Fade(HudTheme.CoinGold,.3f),JournalWell);Ui.SetImageStroke(socket,1,HudTheme.CoinGold);Ui.SetImageShadow(socket,Fade(HudTheme.CoinGold,.5f),Vector2.Zero,12);}
		else if(state==2){Ui.SetImageGradient(socket,UiGradient.Radial,Fade(HudTheme.Accent,.2f),JournalWell);Ui.SetImageStroke(socket,1,HudTheme.Ember);Ui.SetImageShadow(socket,Vector4.Zero,Vector2.Zero,0);}
		else{Ui.SetImageGradient(socket,UiGradient.None,Vector4.Zero,Vector4.Zero);Ui.SetImageColor(socket,SkillBandBottom);Ui.SetImageStroke(socket,1,JournalLine);Ui.SetImageShadow(socket,Vector4.Zero,Vector2.Zero,0);}
	}
	private void UpdateJourneyHud()
	{
		JourneyGoal tracked=CurrentJourney();NextGoal=tracked.Title;NextGoalHint=tracked.Instruction;
		JournalSelection=Math.Clamp(JournalSelection,0,localStories.Count);
		bool journalInput=JournalInputActive;
		journeyTitle.SetActive(false);
		if(!journalInput){HideJournalBoard();return;}
		if(journalPrevious.IsValid)
		{
			if(Ui.WasActivated(journalPrevious))JournalSelection=(JournalSelection+localStories.Count)%(localStories.Count+1);
			if(Ui.WasActivated(journalNext))JournalSelection=(JournalSelection+1)%(localStories.Count+1);
		}
		LocalStoryDefinition? selected=JournalSelection>0 ? localStories[JournalSelection-1] : null;
		JournalView v=selected==null ? MainJournalView() : LocalJournalView(selected);
		HudLayout hud=HudLayout.Calculate(HudWidth,HudHeight);bool small=hud.Compact;
		JournalBoardLayout l=JournalBoardLayout.Calculate(hud);
		float font=StoryPanelLayout.Font(small),lineHeight=StoryPanelLayout.LineHeight(small);
		float textWidth=l.Flow(false,false,false,0,lineHeight).Body.Z;
		if(!TryStoryLines(journalQuote,v.Quote.Length==0 ? "" : "\""+v.Quote+"\"",textWidth,font,lineHeight,out var quoteLines))return;
		int quoteRows=v.Quote.Length==0 ? 0 : quoteLines.Count;
		if(!TryStoryLines(journalBodyText,v.Body,textWidth,font,lineHeight,out var bodyLines))return;
		JournalFlow flow=l.Flow(v.Chips.Count>0,v.ActionShown,v.Rewards.Count>0,quoteRows,lineHeight,bodyLines.Count);
		int total=quoteRows+bodyLines.Count;int pages=Math.Max(1,(total+flow.PageRows-1)/flow.PageRows);JournalBodyPageCount=pages;
		string key=JournalSelection+"|"+v.Title+"|"+v.Body+"|"+string.Join(",",v.Rewards);
		if(key!=journalBodyKey){journalBodyKey=key;journalBodyPage=0;}
		if(Ui.WasActivated(journalBodyPrevious))journalBodyPage--;
		if(Ui.WasActivated(journalBodyNext))journalBodyPage++;
		journalBodyPage=Math.Clamp(journalBodyPage,0,pages-1);
		if(Ui.WasActivated(journeyTrack)){TrackedStory=selected?.Id ?? "";ShowJourneyOnMap();}
		int hover=-1;if(!l.Inline)for(int i=0;i<=localStories.Count;i++)if(Contains(l.Row(i),HudPointer))hover=i;
		string board=string.Join("#",HudWidth,HudHeight,journalBodyPage,pages,hover,JournalSelection,v.Signature(),Connected,ContractsCompleted,LocalStoriesCompleted,localStories.Count,AdventureStage,SummaryKey());
		if(board==journalBoardKey)return;
		journalBoardKey=board;
		ApplyJournalBoard(l,v,flow,pages,quoteLines,quoteRows,bodyLines,selected,hover,font,lineHeight);
	}
	// The row titles and pip counts that the list shows, so a change in any of them redraws the board
	private string SummaryKey()
	{
		StringBuilder summary=new();summary.Append(AdventureStage);
		foreach(var story in localStories)summary.Append('|').Append(StoryState(story));
		return summary.ToString();
	}
	private void ApplyJournalBoard(JournalBoardLayout l,JournalView v,JournalFlow flow,int pageCount,List<string> quoteLines,int quoteRows,List<string> bodyLines,LocalStoryDefinition? selected,int hover,float bodyFont,float lineHeight)
	{
		void Rect(Entity entity,Vector4 r)=>Place(entity,Vector2.Zero,r.X,r.Y,r.Z,r.W);
		void Font(Entity e,float size)=>Ui.SetFontSize(e,l.Font(size));
		float Width(Entity e,string text){float w=Ui.MeasureTextWidth(e,text);return w>=0 ? w : text.Length*7*l.K;}
		string Fit(Entity e,string text,float width)=>StoryPanelLayout.Heading(text,width,t=>Width(e,t));
		void Show(bool on,params Entity[] entities){foreach(Entity e in entities)SetHudActive(e,on);}
		foreach(Entity e in journalPool)SetHudActive(e,false);
		foreach(Entity e in journalDetailGroup)SetHudActive(e,true);foreach(Entity e in journalListGroup)SetHudActive(e,!l.Inline);
		Show(true,journalBodyText,journalPrevious,journalNext,journalPage);
		// Detail: icon, tag, title, giver and the arrows
		Rect(journalDetailPanel,l.Detail);Rect(journalDetailClose,l.Close);Rect(journalIcon,l.Icon);Rect(journalIconGlyph,l.Icon);Font(journalIconGlyph,28);Ui.SetText(journalIconGlyph,v.Main ? OathmereIcons.Flame : OathmereIcons.Quests);
		Rect(journalTagGlyph,l.TagGlyph);Font(journalTagGlyph,12);Ui.SetText(journalTagGlyph,v.Main ? OathmereIcons.StarFilled : OathmereIcons.Village);
		Ui.SetText(journalTagText,v.Tag);Rect(journalTagText,l.Tag);Track(journalTagText,l.Font(10),HudTheme.HeadingTracking);
		Font(journeyQuest,22);Rect(journeyQuest,l.Title);Ui.SetText(journeyQuest,Fit(journeyQuest,v.Title,l.Title.Z));
		string given="Given by "+v.Giver;Ui.SetText(journalGiver,given);Rect(journalGiver,l.Giver);Font(journalGiver,13);
		int nameStart=Encoding.UTF8.GetByteCount("Given by "),nameBytes=Encoding.UTF8.GetByteCount(v.Giver);
		Ui.SetTextRunColors(journalGiver,new TextColorRun[]{new(nameStart,nameBytes,HudTheme.Text)});Ui.SetTextRunFonts(journalGiver,new TextFontRun[]{new(nameStart,nameBytes,HudTheme.BoldFont)});
		float button=l.Previous.W;Rect(journalPrevious,l.Previous);Rect(journalNext,l.Next);Rect(journalPage,l.Count);Ui.SetFontSize(journalPage,l.Font(11));Ui.SetTextAlign(journalPage,UiHAlign.Center,UiVAlign.Middle);
		Ui.SetText(journalPage,(JournalSelection+1)+" / "+(localStories.Count+1));
		JournalPreviousX=(l.Previous.X+button/2)*HudScale;JournalPreviousY=(l.Previous.Y+button/2)*HudScale;JournalNextX=(l.Next.X+button/2)*HudScale;JournalNextY=JournalPreviousY;
		JournalCloseX=(l.Close.X+l.Close.Z/2)*HudScale;JournalCloseY=(l.Close.Y+l.Close.W/2)*HudScale;
		// Step track: the real stages (or a local story's own steps), ticked from stored progress
		int steps=Math.Min(v.Steps.Count,JournalBoardLayout.MaxSteps);Rect(journalTrackWell,l.Track);
		for(int s=0;s<steps;s++)
		{
			int state=s<v.Done ? 2 : s==v.Current ? 1 : 0;bool linkDone=s<v.Done;
			Show(true,journalStepSockets[s],journalStepGlyphs[s],journalStepLabels[s]);Show(s<steps-1,journalStepLinks[s]);Show(state==2,journalStepChecks[s],journalStepCheckGlyphs[s]);
			StyleJournalSocket(journalStepSockets[s],state);Rect(journalStepSockets[s],l.Step(s,steps));Rect(journalStepGlyphs[s],l.Step(s,steps));
			Ui.SetImageColor(journalStepLinks[s],linkDone ? HudTheme.Ember : JournalLine);Rect(journalStepLinks[s],l.StepLink(s,steps));
			Rect(journalStepChecks[s],l.StepCheck(s,steps));Rect(journalStepCheckGlyphs[s],l.StepCheck(s,steps));Font(journalStepCheckGlyphs[s],12);
			Vector4 glyphColor=state==0 ? HudTheme.SlotEdge : state==1 ? HudTheme.CoinGold : HudTheme.Accent;
			if(v.Main){Ui.SetFont(journalStepGlyphs[s],OathmereIcons.Family);Ui.SetText(journalStepGlyphs[s],s switch{0=>OathmereIcons.Hammer,1=>OathmereIcons.Sword,2=>OathmereIcons.Warden,_=>OathmereIcons.Person});Font(journalStepGlyphs[s],24);}
			else{Ui.SetFont(journalStepGlyphs[s],HudTheme.BoldFont);Ui.SetText(journalStepGlyphs[s],(s+1).ToString());Font(journalStepGlyphs[s],20);}
			Ui.SetTextColor(journalStepGlyphs[s],glyphColor);
			Font(journalStepLabels[s],11);Rect(journalStepLabels[s],l.StepLabel(s,steps));Ui.SetText(journalStepLabels[s],Fit(journalStepLabels[s],v.Steps[s],l.StepLabel(s,steps).Z-4*l.K));
			Ui.SetTextColor(journalStepLabels[s],state==1 ? HudTheme.CoinGold : state==2 ? HudTheme.Accent : SkillDim);
		}
		// Objective card: title, requirement chips, action
		Rect(journalCard,flow.Card);Rect(journalCardDiamond,l.CardDiamond(flow.Card));Font(journalCardTitle,16);Rect(journalCardTitle,l.CardTitle(flow.Card));Ui.SetText(journalCardTitle,Fit(journalCardTitle,v.CardTitle,l.CardTitle(flow.Card).Z));
		float chipX=flow.Card.X+l.K*12;
		for(int c=0;c<Math.Min(v.Chips.Count,JournalBoardLayout.MaxChips);c++)
		{
			JourneyChip chip=v.Chips[c];bool done=chip.Have>=chip.Need;string have=chip.Have.ToString(),need="/ "+chip.Need;
			Font(journalChipHave[c],14);Font(journalChipNeed[c],13);Ui.SetText(journalChipHave[c],have);Ui.SetText(journalChipNeed[c],need);
			float haveWidth=Width(journalChipHave[c],have),needWidth=Width(journalChipNeed[c],need),width=JournalBoardLayout.ChipWidth(haveWidth/l.K,needWidth/l.K,done)*l.K;
			Vector4 box=l.ChipRow(flow.ChipY,chipX,width);
			Show(true,journalChips[c],journalChipHave[c],journalChipNeed[c]);Show(done,journalChipChecks[c]);
			Rect(journalChips[c],box);Ui.SetImageCornerRadius(journalChips[c],box.W/2);
			Rect(journalChipIcons[c],new(box.X+l.K*4,box.Y+l.K*4,l.K*28,l.K*28));SetIcon(journalChipIcons[c],chip.Item);
			float textX=box.X+l.K*36;Rect(journalChipHave[c],new(textX,box.Y,haveWidth+l.K*2,box.W));textX+=haveWidth+l.K*4;Rect(journalChipNeed[c],new(textX,box.Y,needWidth+l.K*2,box.W));
			textX+=needWidth+l.K*4;Rect(journalChipChecks[c],new(textX,box.Y,l.K*14,box.W));Font(journalChipChecks[c],13);
			chipX+=width+l.K*8;
		}
		Rect(journeyTrack,flow.Action);SetHudActive(journeyTrack,v.ActionShown);StylePrimary(journeyTrack);
		if(hudSkins.TryGetValue(journeyTrack,out HudSkin? trackSkin)){Ui.SetText(trackSkin.Label,selected==null && MainJourney().Destination=="bag" ? "Open backpack" : "Show on map");Ui.SetFont(trackSkin.Label,HudTheme.BoldFont);}
		JourneyTrackX=(flow.Action.X+flow.Action.Z/2)*HudScale;JourneyTrackY=(flow.Action.Y+flow.Action.W/2)*HudScale;
		// Intro quote, then the paged story text
		int firstLine=journalBodyPage*flow.PageRows,endLine=Math.Min(quoteRows+bodyLines.Count,firstLine+flow.PageRows),quoteIn=Math.Max(0,Math.Min(quoteRows,endLine)-firstLine),bodyIn=endLine-firstLine-quoteIn,bodyFrom=Math.Max(0,firstLine-quoteRows);
		var (quoteRect,bodyRect)=l.Split(flow,quoteIn,bodyIn,lineHeight);
		Show(quoteIn>0,journalQuote);Rect(journalQuote,quoteRect);Ui.SetFontSize(journalQuote,bodyFont);Ui.SetText(journalQuote,string.Join('\n',quoteLines.GetRange(Math.Min(firstLine,quoteRows),quoteIn)));
		Rect(journalBodyText,bodyRect);Ui.SetText(journalBodyText,string.Join('\n',bodyLines.GetRange(bodyFrom,bodyIn)));Ui.SetTextColor(journalBodyText,JournalBody);
		Rect(journalBodyPrevious,flow.Previous);Rect(journalBodyNext,flow.Next);Rect(journalBodyPageLabel,flow.Page);Ui.SetText(journalBodyPageLabel,"Page "+JournalBodyPage+" / "+pageCount);
		Show(pageCount>1,journalBodyPrevious,journalBodyNext,journalBodyPageLabel);
		SetHudInteractable(journalBodyPrevious,journalBodyPage>0);SetHudInteractable(journalBodyNext,journalBodyPage+1<pageCount);
		JournalBodyPreviousX=(flow.Previous.X+flow.Previous.Z/2)*HudScale;JournalBodyPreviousY=(flow.Previous.Y+flow.Previous.W/2)*HudScale;JournalBodyNextX=(flow.Next.X+flow.Next.Z/2)*HudScale;JournalBodyNextY=JournalBodyPreviousY;
		// Rewards
		int tiles=Math.Min(v.Rewards.Count,JournalBoardLayout.MaxRewards);
		Show(tiles>0,journalRewardHeading);Ui.SetText(journalRewardHeading,v.RewardHeading);Rect(journalRewardHeading,l.RewardHeading(flow.Rewards));Track(journalRewardHeading,l.Font(10),HudTheme.HeadingTracking);
		for(int r=0;r<tiles;r++)
		{
			Vector4 tile=l.RewardTile(flow.Rewards,r,tiles),icon=l.RewardIcon(tile);bool coins=v.Rewards[r].Contains("coin",StringComparison.Ordinal);
			Show(true,journalRewardTiles[r],journalRewardBoxes[r],journalRewardLabels[r]);Rect(journalRewardTiles[r],tile);Rect(journalRewardBoxes[r],icon);
			if(coins){Rect(journalRewardIcons[r],new(icon.X+l.K*4,icon.Y+l.K*4,l.K*28,l.K*28));SetIcon(journalRewardIcons[r],"coin");}
			else{Show(true,journalRewardGlyphs[r]);Rect(journalRewardGlyphs[r],icon);Font(journalRewardGlyphs[r],22);}
			Font(journalRewardLabels[r],13);Rect(journalRewardLabels[r],l.RewardLabel(tile));Ui.SetText(journalRewardLabels[r],Fit(journalRewardLabels[r],v.Rewards[r],l.RewardLabel(tile).Z));
		}
		if(l.Inline)return;
		// List: title row, one row per story and the footer counts
		Rect(journalListPanel,l.List);Rect(journalListClose,l.ListClose);Track(journalListTitle,l.Font(14),HudTheme.TitleTracking);
		float titleWidth=Width(journalListTitle,"JOURNAL");titleWidth=titleWidth>0 ? titleWidth+4 : 70;
		Rect(journalListTitle,l.ListTitle(titleWidth));Rect(journalRuleLeft,l.LeftRule(titleWidth));Rect(journalRuleRight,l.RightRule(titleWidth));
		JournalCloseX=(l.ListClose.X+l.ListClose.Z/2)*HudScale;JournalCloseY=(l.ListClose.Y+l.ListClose.W/2)*HudScale;
		int rows=Math.Min(localStories.Count+1,JournalBoardLayout.MaxRows);
		for(int i=0;i<rows;i++)
		{
			bool main=i==0,chosen=i==JournalSelection;LocalStoryDefinition? story=main ? null : localStories[i-1];
			int total=main ? AdventureUiLogic.StageTitles.Length : Math.Min(story!.Steps.Count,JournalBoardLayout.MaxPips),done;
			if(main)done=Math.Min(AdventureStage,total);
			else{string state=StoryState(story!);done=state=="complete" ? total : state.Length==0 ? 0 : Math.Max(0,StepIndex(story!,state));}
			Show(true,journalRows[i],journalRowIcons[i],journalRowGlyphs[i],journalRowTitles[i]);StyleJournalRow(journalRows[i],chosen,hover==i);
			Rect(journalRows[i],l.Row(i));Rect(journalRowIcons[i],l.RowIcon(i));Rect(journalRowGlyphs[i],l.RowIcon(i));Font(journalRowGlyphs[i],20);
			Ui.SetText(journalRowGlyphs[i],main ? OathmereIcons.Flame : OathmereIcons.Quests);Ui.SetTextColor(journalRowGlyphs[i],main ? HudTheme.CoinGold : HudTheme.Accent);
			if(main){Ui.SetImageGradient(journalRowIcons[i],UiGradient.Radial,Fade(HudTheme.CoinGold,.25f),JournalWell);Ui.SetImageStroke(journalRowIcons[i],1,Fade(HudTheme.CoinGold,.6f));Ui.SetImageShadow(journalRowIcons[i],Vector4.Zero,Vector2.Zero,0);}
			else{Ui.SetImageGradient(journalRowIcons[i],UiGradient.None,Vector4.Zero,Vector4.Zero);Ui.SetImageColor(journalRowIcons[i],Hex(0x151312));Ui.SetImageStroke(journalRowIcons[i],0,Vector4.Zero);Ui.SetImageShadow(journalRowIcons[i],new(0,0,0,.7f),new(0,1),3,0,true);}
			Font(journalRowTitles[i],14);Rect(journalRowTitles[i],l.RowTitle(i));Ui.SetText(journalRowTitles[i],Fit(journalRowTitles[i],main ? QuestTracker.MainStory : story!.Title,l.RowTitle(i).Z));
			for(int p=0;p<total;p++){Entity pip=journalPips[i*JournalBoardLayout.MaxPips+p];SetHudActive(pip,true);Rect(pip,l.RowPip(i,p));Ui.SetImageColor(pip,p<done ? (main ? HudTheme.CoinGold : HudTheme.Accent) : HudTheme.Outer);}
			JournalRowX[i]=(l.Row(i).X+l.Row(i).Z/2)*HudScale;JournalRowY[i]=(l.Row(i).Y+l.Row(i).W/2)*HudScale;
		}
		Rect(journalFooterRule,l.FooterRule);Rect(journalFooterStar,l.FooterStar);Font(journalFooterStar,14);Rect(journalFooterText,l.FooterText);Font(journalFooterText,13);Font(journalFooterCount,13);Font(journalFooterCountGlyph,14);
		string complete=LocalStoriesCompleted+" / "+localStories.Count+" stories complete";Ui.SetText(journalFooterText,complete);int numberBytes=Encoding.UTF8.GetByteCount(LocalStoriesCompleted.ToString());
		Ui.SetTextRunColors(journalFooterText,new TextColorRun[]{new(0,numberBytes,HudTheme.Text)});Ui.SetTextRunFonts(journalFooterText,new TextFontRun[]{new(0,numberBytes,HudTheme.BoldFont)});
		string contracts=ContractsCompleted.ToString();Ui.SetText(journalFooterCount,contracts);float contractsWidth=Width(journalFooterCount,contracts);Rect(journalFooterCount,l.FooterCount(contractsWidth));Rect(journalFooterCountGlyph,l.FooterCountGlyph(contractsWidth));
	}
	// A press on a story row selects it, exactly as the arrows would; nothing else changes.
	private bool HandleJournalRowClick(HudLayout hud)
	{
		if(!JournalInputActive || !Input.IsMousePressed(MouseButton.Left))return false;
		JournalBoardLayout l=JournalBoardLayout.Calculate(hud);if(l.Inline)return false;
		for(int i=0;i<=localStories.Count && i<JournalBoardLayout.MaxRows;i++)if(Contains(l.Row(i),HudPointer)){JournalSelection=i;return true;}
		return false;
	}
}
