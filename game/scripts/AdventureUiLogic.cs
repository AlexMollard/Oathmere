using System;
using System.Numerics;

// Pure presentation shared by both backends; all progression comes from snapshots.
public readonly record struct JourneyGoal(string Title,string Instruction,string Destination,string Icon);
public static class AdventureUiLogic
{
	public static JourneyGoal NextStep(int stage,int logs,int ore,int bars,bool hasBlade,bool armed,int bread=2,int coins=0)
	{
		if(stage==0)return logs<5 ? new("Repair Willowmere",$"Chop willows / Logs {Math.Clamp(logs,0,5)}/5","tree","log") : new("Supplies ready","Bring your 5 logs to Elowen","guide","log");
		if(stage==1 || stage==2 && !hasBlade)
		{
			if(hasBlade)return new("Blade ready","Show your blade to Elowen","guide","copper_sword");
			if(bars>=2)return new("Forge a copper sword","Use 2 bars at the village anvil","anvil","copper_sword");
			int needed=Math.Max(0,2-bars);if(ore<needed*2)return new("Mine copper",$"Ore {Math.Max(0,ore)}/{needed*2} for your remaining bars","ore","ore");
			if(logs<needed)return new("Gather furnace fuel",$"Logs {Math.Max(0,logs)}/{needed} for smelting","tree","log");
			return new("Smelt copper bars","At the furnace: 2 ore + 1 log per bar","furnace","copper_bar");
		}
		if(stage==2 && !armed)return new("Equip your blade","Click a copper sword or better in Bag","bag","copper_sword");
		if(stage==2 && bread<2)
		{
			int needed=2-Math.Max(0,bread);
			if(coins<needed*2)return new("Earn supply coins","Meadow slimes reward 2 coins each","slime","bronze_sword");
			return new("Prepare for the mire",$"Buy {needed} bread at the bakery / {needed*2} coins","bakery","bread");
		}
		if(stage==2)return new("Defeat the Mire Warden","Bring 2 bread. Dodge the marked slam.","warden","copper_sword");
		if(stage==3)return new("Claim your reward","Return to Elowen in Willowmere","guide","coin");
		if(logs<3)return new("Supply the village",$"Gather logs {Math.Clamp(logs,0,3)}/3","tree","log");
		if(ore<2)return new("Supply the village",$"Mine copper ore {Math.Clamp(ore,0,2)}/2","ore","ore");
		return new("Supply order ready","Deliver 3 logs + 2 ore at the board","contract","coin");
	}
	public static bool IsFood(string item)=>item=="bread";
	public static string StationAction(int id)=>id switch {601=>"Smelt copper bar",602=>"Forge copper sword",603=>"Buy bread (2 coins)",604=>"Deliver supplies",_=>""};
	public static string Journal(int stage,int logs,int ore,int bars,bool sword,int contracts)=>stage switch
	{
		0=>$"REPAIR THE VILLAGE\nLogs {Math.Min(logs,5)}/5\nBring them to Elowen by the fountain.\nReward: 5 coins / 50 XP",
		1=>$"PREPARE A BLADE\nFurnace: 2 ore + 1 log per bar.\nAnvil: 2 bars -> copper sword.\nLogs {logs}/2 / Ore {ore}/4 / Bars {bars}/2\n{(sword ? "Show your sword to Elowen." : "Forge a sword, then visit Elowen.")}\nReward: 20 XP per bar / 30 XP sword",
		2=>"CLEAR THE MIRE\nEquip a blade; bring at least 2 bread.\nWarden: southeast of Willowmere.\nMire Slam: leave the marked circle.\nBread heals 25 (bakery: 2 coins).\nEat before your health is critical.\nDefeat keeps your belongings.\nReward: 15 coins / 100 XP",
		3=>"RETURN TO ELOWEN\nThe Mire Warden is defeated.\nVisit Elowen by the fountain.\nReward: 20 coins / 100 XP",
		_=>$"STORY COMPLETE / Village protector\nSupply board south of the fountain:\nDeliver 3 logs + 2 ore per contract.\nLogs {Math.Min(logs,3)}/3 / Ore {Math.Min(ore,2)}/2\nReward: 10 coins / 40 XP\nContracts completed: {contracts}"
	};
	public static Vector4 JournalRect(float width,float height)
	{
		return HudLayout.Calculate(width,height).Objective;
	}
}
