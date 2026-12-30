using System;
using System.Collections.Generic;
using System.Numerics;

// Pure presentation shared by both backends; all progression comes from snapshots.
public readonly record struct JourneyGoal(string Title,string Instruction,string Destination,string Icon);
public readonly record struct JourneyChip(string Item,int Have,int Need);
public static class AdventureUiLogic
{
	// The stored AdventureStage 0-3 are the story's steps; stage 4 is complete. One list feeds the Journal text and its step track.
	public static readonly string[] StageTitles={"Repair the village","Prepare a blade","Clear the mire","Return to Elowen"};
	public static string StageHeading(int stage)=>StageTitles[stage].ToUpperInvariant();
	public static string StageTitle(int stage)=>stage>=0 && stage<StageTitles.Length ? StageTitles[stage] : "Village protector";
	// The have/need pairs Journal() prints for the stage, with have capped at need as the game does for local stories.
	public static List<JourneyChip> Chips(int stage,int logs,int ore,int bars,int bread)
	{
		JourneyChip Chip(string item,int have,int need)=>new(item,Math.Clamp(have,0,need),need);
		return stage switch
		{
			0=>new(){Chip("log",logs,5)},
			1=>new(){Chip("ore",ore,4),Chip("log",logs,2),Chip("copper_bar",bars,2)},
			2=>new(){Chip("bread",bread,2)},
			3=>new(),
			_=>new(){Chip("log",logs,3),Chip("ore",ore,2)}
		};
	}
	// Reward tiles are the Reward: line's own parts (split on " / " or a line break), so no payout is ever invented.
	public static List<string> RewardTiles(string reward)
	{
		List<string> tiles=new();if(reward.StartsWith("Reward:",StringComparison.Ordinal))reward=reward[7..];
		foreach(string part in reward.Replace("\n"," / ").Split(" / ",StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries))tiles.Add(part);
		return tiles;
	}
	public static string RewardHeading(int stage)=>stage>=4 ? "PER SUPPLY ORDER" : "STAGE REWARD";
	public static JourneyGoal NextStep(int stage,int logs,int ore,int bars,bool hasBlade,bool armed,int bread=2,int coins=0)
	{
		if(stage==0)return logs<5 ? new("Repair Willowmere",$"Chop willows / {Log} {Math.Clamp(logs,0,5)}/5","tree","log") : new("Supplies ready","Bring your 5 logs to Elowen","guide","log");
		if(stage==1 || stage==2 && !hasBlade)
		{
			if(hasBlade)return new("Blade ready","Show your blade to Elowen","guide","copper_sword");
			if(bars>=2)return new("Forge a copper sword","Use 2 bars at the village anvil","anvil","copper_sword");
			int needed=Math.Max(0,2-bars);if(ore<needed*2)return new("Mine copper",$"{Ore} {Math.Max(0,ore)}/{needed*2} for your remaining bars","ore","ore");
			if(logs<needed)return new("Gather furnace fuel",$"{Log} {Math.Max(0,logs)}/{needed} for smelting","tree","log");
			return new("Smelt copper bars","At the furnace: 2 ore + 1 log per bar","furnace","copper_bar");
		}
		if(stage==2 && !armed)return new("Equip your blade","Click a copper sword or better in Bag","bag","copper_sword");
		if(stage==2 && bread<2)
		{
			int needed=2-Math.Max(0,bread);
			if(coins<needed*2)return new("Earn supply coins",$"Meadow slimes reward 2 {Coin} each","slime","bronze_sword");
			return new("Prepare for the mire",$"Buy {needed} {ItemIconText.Token("bread")} at the bakery / {needed*2} {Coin}","bakery","bread");
		}
		if(stage==2)return new("Defeat the Mire Warden","Bring 2 bread. Dodge the marked slam.","warden","copper_sword");
		if(stage==3)return new("Claim your reward","Return to Elowen in Willowmere","guide","coin");
		if(logs<3)return new("Supply the village",$"Gather {Log} {Math.Clamp(logs,0,3)}/3","tree","log");
		if(ore<2)return new("Supply the village",$"Mine {Ore} {Math.Clamp(ore,0,2)}/2","ore","ore");
		return new("Supply order ready","Deliver 3 logs + 2 ore at the board","contract","coin");
	}
	public static bool IsFood(string item)=>item is "bread" or "minnow" or "perch" or "fish_stew" or "pike" or "roast_boar" or "pike_pie";
	public static string StationAction(int id)=>id switch {601=>"Smelt "+Bar,602=>"Forge "+ItemIconText.Token("copper_sword"),603=>"Buy "+ItemIconText.Token("bread")+" (2 "+Coin+")",604=>"Deliver supplies",605=>"Cook "+ItemIconText.Token("raw_minnow"),606=>"Cure "+ItemIconText.Token("leather"),_=>""};
	// Goal counts name their item by its icon (ItemIconText); the prose around them keeps words.
	private static string Log=>ItemIconText.Token("log");
	private static string Ore=>ItemIconText.Token("ore");
	private static string Bar=>ItemIconText.Token("copper_bar");
	private static string Coin=>ItemIconText.Token("coin");
	public static string Journal(int stage,int logs,int ore,int bars,bool sword,int contracts)=>stage switch
	{
		0=>$"{StageHeading(0)}\n{Log} {Math.Min(logs,5)}/5\nBring them to Elowen by the fountain.\nReward: 5 coins / 50 XP",
		1=>$"{StageHeading(1)}\nFurnace: 2 ore + 1 log per bar.\nAnvil: 2 bars -> copper sword.\n{Log} {logs}/2 / {Ore} {ore}/4 / {Bar} {bars}/2\n{(sword ? "Show your sword to Elowen." : "Forge a sword, then visit Elowen.")}\nReward: 20 XP per bar / 30 XP sword",
		2=>StageHeading(2)+"\nEquip a blade; bring at least 2 bread.\nWarden: southeast of Willowmere.\nMire Slam: leave the marked circle.\nBread heals 25 (bakery: 2 coins).\nEat before your health is critical.\nDefeat keeps your belongings.\nReward: 15 coins / 100 XP",
		3=>StageHeading(3)+"\nThe Mire Warden is defeated.\nVisit Elowen by the fountain.\nReward: 20 coins / 100 XP",
		_=>$"STORY COMPLETE / Village protector\nSupply board south of the fountain:\nDeliver 3 logs + 2 ore per contract.\n{Log} {Math.Min(logs,3)}/3 / {Ore} {Math.Min(ore,2)}/2\nReward: 10 coins / 40 XP\nContracts completed: {contracts}"
	};
	public static Vector4 JournalRect(float width,float height)
	{
		return HudLayout.Calculate(width,height).Objective;
	}
}
