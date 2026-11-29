using System;
using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	public string NextGoal="",NextGoalHint="";
	public float JourneyTrackX,JourneyTrackY;
	private Entity journeyTrack,journeyTitle,journeyQuest,journeyReward;
	private JourneyGoal CurrentJourney()=>TrackedLocalJourney() ?? MainJourney();
	private JourneyGoal MainJourney()
	{
		bool Blade(string item)=>item is "copper_sword" or "tempered_sword" or "warden_blade";
		bool owned=Blade(EquippedWeapon);foreach(var item in inventory)if(Blade(item.Key) && item.Value>0)owned=true;
		bool questBlade=AdventureStage==1 ? CopperSwords>0 || EquippedWeapon=="copper_sword" : owned;
		return AdventureUiLogic.NextStep(AdventureStage,Logs,Ore,CopperBars,questBlade,Blade(EquippedWeapon));
	}
	private bool TryJourneyDestination(out Vector2 destination,out string title)
	{
		JourneyGoal goal=CurrentJourney();title=goal.Title;destination=default;if(goal.Destination.StartsWith("resident:",StringComparison.Ordinal))return TryLocalJourneyDestination(out destination);
		int target=goal.Destination switch{"guide"=>guideId,"furnace"=>601,"anvil"=>602,"bakery"=>603,"contract"=>604,"warden"=>wardenId,_=>0};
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
		if(CurrentJourney().Destination=="bag"){SetSkillsOpen(false);commandNotice.Show(CurrentJourney().Instruction);return;}
		if(!TryJourneyDestination(out Vector2 point,out string title))return;SetMapExpanded(true);SelectMapDestination(point);MapSelectionName=MapInspection=title;atlasView?.Focus(point,VillageMapLayout.Calculate(HudWidth,HudHeight,true).Viewport,3);
	}
	private void BuildJourneyHud()
	{
		journeyTitle=TextElement(Vector2.Zero,0,0,1,1,"JOURNAL",20,Gold);Ui.SetFont(journeyTitle,"Cinzel");
		journeyQuest=TextElement(Vector2.Zero,0,0,1,1,"",14,Gold);
		journeyReward=TextElement(Vector2.Zero,0,0,1,1,"",13,HudTheme.Muted);
		journeyTrack=Button("Show on map",Vector2.Zero,0,0,1,1);
	}
	private void UpdateJourneyHud()
	{
		JourneyGoal tracked=CurrentJourney();NextGoal=tracked.Title;NextGoalHint=tracked.Instruction;
		JournalSelection=Math.Clamp(JournalSelection,0,localStories.Count);
		bool journalInput=JournalOpen && !DialogueOpen && !AppearanceOpen && !SuppliesOpen && !MapExpanded && !SessionOpen && !ContextOpen;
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
		if(Connected && AdventureStage>=4)body+="\nContracts completed: "+ContractsCompleted;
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
				body=step.Items.Count==0 ? step.Text : "Deliver to "+ResidentName(step.Resident)+":";
				foreach(var item in step.Items)body+="\n"+ItemName(item.Key)+" "+(inventory.TryGetValue(item.Key,out int count) ? Math.Min(count,item.Value) : 0)+" / "+item.Value;
			}
		}
		float font=small ? 11 : 14,y=content.Y,gap=small ? 3 : 8;
		void TextBlock(Entity entity,string copy,float size,Vector4 color,float height)
		{
			entity.SetActive(journalInput);Place(entity,Vector2.Zero,content.X,y,content.Z,height);Ui.SetText(entity,copy);Ui.SetFontSize(entity,size);Ui.SetTextColor(entity,color);y+=height+gap;
		}
		float LinesHeight(string copy,float size)
		{
			int count=0;float capacity=MathF.Max(1,content.Z/(size*.56f));foreach(string line in copy.Split('\n'))count+=Math.Max(1,(int)MathF.Ceiling(line.Length/capacity));return count*size*1.2f;
		}
		TextBlock(journeyTitle,"JOURNAL",small ? 15 : 20,Gold,small ? 19 : 26);
		if(journalPrevious.IsValid)
		{
			float row=small ? 24 : 28;
			Place(journalPrevious,Vector2.Zero,content.X,y,28,row);Place(journalNext,Vector2.Zero,content.X+content.Z-28,y,28,row);Place(journalPage,Vector2.Zero,content.X+36,y+3,content.Z-72,row-3);
			SetHudActive(journalPrevious,journalInput);SetHudActive(journalNext,journalInput);journalPage.SetActive(journalInput);Ui.SetText(journalPage,selected==null ? "Main story" : (small ? "Story " : "Local story ")+JournalSelection+" / "+localStories.Count);Ui.SetFontSize(journalPage,small ? 10 : 12);
			JournalPreviousX=content.X+14;JournalPreviousY=y+row/2;JournalNextX=content.X+content.Z-14;JournalNextY=y+row/2;y+=row+gap;
		}
		TextBlock(journeyQuest,title,small ? 11 : 14,Gold,LinesHeight(title,small ? 11 : 14));
		TextBlock(journalBodyText,body,font,Cream,LinesHeight(body,font));
		if(reward.Length>0)TextBlock(journeyReward,reward,small ? 11 : 13,HudTheme.Muted,LinesHeight(reward,small ? 11 : 13));else journeyReward.SetActive(false);
		SetHudActive(journeyTrack,journalInput && trackable);float height=small ? 26 : 32;Place(journeyTrack,Vector2.Zero,content.X,y,content.Z,height);StylePrimary(journeyTrack);JourneyTrackX=content.X+content.Z/2;JourneyTrackY=y+height/2;
		if(journalInput && Ui.WasActivated(journeyTrack)){TrackedStory=selected?.Id ?? "";ShowJourneyOnMap();}
	}
}
