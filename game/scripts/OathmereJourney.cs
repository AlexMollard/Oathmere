using System;
using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	public string NextGoal="",NextGoalHint="";
	public float JourneyTrackX,JourneyTrackY;
	private Entity journeyTrack,journeyTitle,journeyQuest,journeyReward;
	private JourneyGoal CurrentJourney()
	{
		bool Blade(string item)=>item is "copper_sword" or "tempered_sword" or "warden_blade";
		bool owned=Blade(EquippedWeapon);foreach(var item in inventory)if(Blade(item.Key) && item.Value>0)owned=true;
		bool questBlade=AdventureStage==1 ? CopperSwords>0 || EquippedWeapon=="copper_sword" : owned;
		return AdventureUiLogic.NextStep(AdventureStage,Logs,Ore,CopperBars,questBlade,Blade(EquippedWeapon));
	}
	private bool TryJourneyDestination(out Vector2 destination,out string title)
	{
		JourneyGoal goal=CurrentJourney();title=goal.Title;destination=default;int target=goal.Destination switch{"guide"=>guideId,"furnace"=>601,"anvil"=>602,"bakery"=>603,"contract"=>604,"warden"=>wardenId,_=>0};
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
		journeyTrack=Button("Track next step",Vector2.Zero,0,0,1,1);
	}
	private void UpdateJourneyHud()
	{
		JourneyGoal goal=CurrentJourney();NextGoal=goal.Title;NextGoalHint=goal.Instruction;
		HudLayout layout=HudLayout.Calculate(HudWidth,HudHeight);Vector4 content=layout.Content;bool small=layout.Compact;
		string[] lines=JournalObjective.Split('\n');string reward="";foreach(string line in lines)if(line.StartsWith("Reward:",StringComparison.Ordinal))reward=line;
		string title=lines.Length>0 ? lines[0] : "Your journey";
		string body=Connected ? goal.Instruction : "Reconnect to continue your adventure.";
		if(Connected && AdventureStage>=4)body+="\nContracts completed: "+ContractsCompleted;
		float font=small ? 11 : 14,y=content.Y,gap=small ? 3 : 8;
		void TextBlock(Entity entity,string copy,float size,Vector4 color,float height)
		{
			entity.SetActive(JournalOpen);Place(entity,Vector2.Zero,content.X,y,content.Z,height);Ui.SetText(entity,copy);Ui.SetFontSize(entity,size);Ui.SetTextColor(entity,color);y+=height+gap;
		}
		float LinesHeight(string copy,float size)
		{
			int count=0;float capacity=MathF.Max(1,content.Z/(size*.56f));foreach(string line in copy.Split('\n'))count+=Math.Max(1,(int)MathF.Ceiling(line.Length/capacity));return count*size*1.2f;
		}
		TextBlock(journeyTitle,"JOURNAL",small ? 15 : 20,Gold,small ? 19 : 26);
		TextBlock(journeyQuest,title,small ? 11 : 14,Gold,LinesHeight(title,small ? 11 : 14));
		TextBlock(journalBodyText,body,font,Cream,LinesHeight(body,font));
		if(reward.Length>0)TextBlock(journeyReward,reward,small ? 11 : 13,HudTheme.Muted,LinesHeight(reward,small ? 11 : 13));else journeyReward.SetActive(false);
		SetHudActive(journeyTrack,JournalOpen);float height=small ? 26 : 32;Place(journeyTrack,Vector2.Zero,content.X,y,content.Z,height);StylePrimary(journeyTrack);JourneyTrackX=content.X+content.Z/2;JourneyTrackY=y+height/2;
		if(JournalOpen && !ContextOpen && Ui.WasActivated(journeyTrack))ShowJourneyOnMap();
	}
}
