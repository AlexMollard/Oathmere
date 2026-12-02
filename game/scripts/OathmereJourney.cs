using System;
using System.Collections.Generic;
using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	public string NextGoal="",NextGoalHint="";
	public float JourneyTrackX,JourneyTrackY;
	private Entity journeyTrack,journeyTitle,journeyQuest,journeyReward;
	private Entity journalBodyPrevious,journalBodyNext,journalBodyPageLabel;
	private int journalBodyPage;
	private string journalBodyKey="";
	public int JournalBodyPage=>journalBodyPage+1;
	public int JournalBodyPageCount {get;private set;}=1;
	public float JournalBodyPreviousX,JournalBodyPreviousY,JournalBodyNextX,JournalBodyNextY;
	private JourneyGoal CurrentJourney()=>TrackedLocalJourney() ?? MainJourney();
	private JourneyGoal MainJourney()
	{
		bool Blade(string item)=>item is "copper_sword" or "tempered_sword" or "warden_blade";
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
		if(CurrentJourney().Destination=="bag"){SetSkillsOpen(false);BackpackOpen=true;commandNotice.Show(CurrentJourney().Instruction);return;}
		if(!TryJourneyDestination(out Vector2 point,out string title))return;SetMapExpanded(true);SelectMapDestination(point);MapSelectionName=MapInspection=title;atlasView?.Focus(point,VillageMapLayout.Calculate(HudWidth,HudHeight,true).Viewport,3);
	}
	private void BuildJourneyHud()
	{
		journeyTitle=TextElement(Vector2.Zero,0,0,1,1,"JOURNAL",20,Gold);Ui.SetFont(journeyTitle,HudTheme.HeadingFont);
		journeyQuest=TextElement(Vector2.Zero,0,0,1,1,"",14,Gold);
		journeyReward=TextElement(Vector2.Zero,0,0,1,1,"",13,HudTheme.Muted);
		journeyTrack=Button("Show on map",Vector2.Zero,0,0,1,1);
		journalBodyPrevious=Button("Previous",Vector2.Zero,0,0,1,1);journalBodyNext=Button("Next",Vector2.Zero,0,0,1,1);
		journalBodyPageLabel=TextElement(Vector2.Zero,0,0,1,1,"",12,HudTheme.Muted);Ui.SetTextAlign(journalBodyPageLabel,UiHAlign.Center,UiVAlign.Middle);
	}
	private void UpdateJourneyHud()
	{
		JourneyGoal tracked=CurrentJourney();NextGoal=tracked.Title;NextGoalHint=tracked.Instruction;
		JournalSelection=Math.Clamp(JournalSelection,0,localStories.Count);
		bool journalInput=JournalOpen && !DialogueOpen && !AppearanceOpen && !SuppliesOpen && !MapExpanded && !SessionOpen && !ContextOpen;
		journeyTitle.SetActive(false);journeyQuest.SetActive(journalInput);journeyReward.SetActive(journalInput);journalBodyText.SetActive(journalInput);
		SetHudActive(journeyTrack,journalInput);SetHudActive(journalBodyPrevious,journalInput);SetHudActive(journalBodyNext,journalInput);journalBodyPageLabel.SetActive(journalInput);
		SetHudActive(journalPrevious,journalInput);SetHudActive(journalNext,journalInput);journalPage.SetActive(journalInput);
		if(!journalInput)return;
		if(journalInput && journalPrevious.IsValid)
		{
			if(Ui.WasActivated(journalPrevious))JournalSelection=(JournalSelection+localStories.Count)%(localStories.Count+1);
			if(Ui.WasActivated(journalNext))JournalSelection=(JournalSelection+1)%(localStories.Count+1);
		}
		JourneyGoal goal=MainJourney();
		HudLayout layout=HudLayout.Calculate(HudWidth,HudHeight);Vector4 content=layout.Content;bool small=layout.Compact;
		string[] lines=JournalObjective.Split('\n');string reward="";foreach(string line in lines)if(line.StartsWith("Reward:",StringComparison.Ordinal))reward=line;
		string title=lines.Length>0 ? lines[0] : "Your journey";
		string body=Connected ? goal.Instruction : "Reconnect to continue your adventure.";
		if(Connected)
		{
			List<string> details=new(){goal.Instruction};
			for(int i=1;i<lines.Length;i++)if(!lines[i].StartsWith("Reward:",StringComparison.Ordinal))details.Add(lines[i]);
			body=string.Join('\n',details);
		}
		LocalStoryDefinition? selected=JournalSelection>0 ? localStories[JournalSelection-1] : null;
		bool trackable=true;
		if(selected!=null)
		{
			string state=StoryState(selected);title=selected.Title;string skill=selected.Skill.Length==0 ? "" : char.ToUpperInvariant(selected.Skill[0])+selected.Skill[1..]+" ";reward="Reward: "+selected.Coins+" coins\n"+selected.Xp+" "+skill+"XP";
			if(state.Length==0)body="Not started\nSpeak with "+ResidentName(selected.Giver)+" to begin.";
			else if(state=="complete"){body="Completed\nYour help is remembered here.";trackable=false;}
			else
			{
				var step=LocalStoryRules.Step(selected,state)!;
				body=step.Text;if(step.Items.Count>0)body+="\n\nDeliver to "+ResidentName(step.Resident)+":";
				foreach(var item in step.Items)body+="\n"+ItemName(item.Key)+" "+(inventory.TryGetValue(item.Key,out int count) ? Math.Min(count,item.Value) : 0)+" / "+item.Value;
			}
		}
		float font=StoryPanelLayout.Font(small),lineHeight=StoryPanelLayout.LineHeight(small);
		if(!TryStoryLines(journeyQuest,title,content.Z,font,lineHeight,out var titleLines)
			|| !TryStoryLines(journeyReward,reward,content.Z,font,lineHeight,out var rewardLines))return;
		if(titleLines.Count>3)body=title+"\n\n"+body;
		if(rewardLines.Count>3)body+="\n\n"+reward;
		if(!TryStoryLines(journalBodyText,body,content.Z,font,lineHeight,out var bodyLines))return;
		JournalPanelLayout panel=StoryPanelLayout.Journal(content,small,titleLines.Count,reward.Length==0 ? 0 : rewardLines.Count);
		IReadOnlyList<string> pages=StoryPanelLayout.Pages(bodyLines,panel.BodyRows);JournalBodyPageCount=pages.Count;
		string key=JournalSelection+"|"+title+"|"+body+"|"+reward;
		if(key!=journalBodyKey){journalBodyKey=key;journalBodyPage=0;}
		if(Ui.WasActivated(journalBodyPrevious))journalBodyPage--;
		if(Ui.WasActivated(journalBodyNext))journalBodyPage++;
		journalBodyPage=Math.Clamp(journalBodyPage,0,pages.Count-1);
		void Rect(Entity entity,Vector4 r)=>Place(entity,Vector2.Zero,r.X,r.Y,r.Z,r.W);
		Rect(journeyQuest,panel.Title);Rect(journalBodyText,panel.Body);Rect(journeyReward,panel.Reward);Rect(journeyTrack,panel.Action);
		Ui.SetText(journeyQuest,FirstStoryLines(titleLines,3));Ui.SetText(journalBodyText,pages[journalBodyPage]);Ui.SetText(journeyReward,FirstStoryLines(rewardLines,3));journeyReward.SetActive(reward.Length>0);
		float button=Math.Min(32,panel.Selector.W);Rect(journalPrevious,new(panel.Selector.X,panel.Selector.Y,32,button));Rect(journalNext,new(panel.Selector.X+panel.Selector.Z-32,panel.Selector.Y,32,button));Rect(journalPage,new(panel.Selector.X+40,panel.Selector.Y,panel.Selector.Z-80,button));
		Ui.SetText(journalPage,selected==null ? "Main story" : "Local story "+JournalSelection+" / "+localStories.Count);Ui.SetFontSize(journalPage,font);
		JournalPreviousX=(panel.Selector.X+16)*HudScale;JournalPreviousY=(panel.Selector.Y+button/2)*HudScale;JournalNextX=(panel.Selector.X+panel.Selector.Z-16)*HudScale;JournalNextY=JournalPreviousY;
		Rect(journalBodyPrevious,panel.Previous);Rect(journalBodyNext,panel.Next);Rect(journalBodyPageLabel,panel.Page);Ui.SetText(journalBodyPageLabel,"Page "+JournalBodyPage+" / "+pages.Count);
		SetHudActive(journalBodyPrevious,pages.Count>1);SetHudActive(journalBodyNext,pages.Count>1);journalBodyPageLabel.SetActive(pages.Count>1);
		SetHudInteractable(journalBodyPrevious,journalBodyPage>0);SetHudInteractable(journalBodyNext,journalBodyPage+1<pages.Count);
		JournalBodyPreviousX=(panel.Previous.X+panel.Previous.Z/2)*HudScale;JournalBodyPreviousY=(panel.Previous.Y+panel.Previous.W/2)*HudScale;JournalBodyNextX=(panel.Next.X+panel.Next.Z/2)*HudScale;JournalBodyNextY=JournalBodyPreviousY;
		SetHudActive(journeyTrack,trackable);StylePrimary(journeyTrack);if(hudSkins.TryGetValue(journeyTrack,out HudSkin? trackSkin))Ui.SetText(trackSkin.Label,selected==null && goal.Destination=="bag" ? "Open backpack" : "Show on map");JourneyTrackX=(panel.Action.X+panel.Action.Z/2)*HudScale;JourneyTrackY=(panel.Action.Y+panel.Action.W/2)*HudScale;
		if(journalInput && Ui.WasActivated(journeyTrack)){TrackedStory=selected?.Id ?? "";ShowJourneyOnMap();}
	}
}
