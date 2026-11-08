using System;
using System.Numerics;

// Pure presentation shared by both backends; all progression comes from snapshots.
public static class AdventureUiLogic
{
	public static bool IsFood(string item)=>item=="bread";
	public static string StationAction(int id)=>id switch {601=>"Smelt copper bar",602=>"Forge copper sword",603=>"Buy bread (2 coins)",604=>"Deliver supplies",_=>""};
	public static string Journal(int stage,int logs,int ore,int bars,bool sword,int contracts)=>stage switch
	{
		0=>$"REPAIR THE VILLAGE\nWillow logs {Math.Min(logs,5)}/5\nBring them to Elowen by the fountain.\nReward: 5 coins / 50 XP",
		1=>$"PREPARE A BLADE\nFurnace: 2 ore + 1 log per bar.\nAnvil: 2 bars -> copper sword.\nLogs {logs}/2 / Ore {ore}/4 / Bars {bars}/2\n{(sword ? "Show your sword to Elowen." : "Forge a sword, then visit Elowen.")}\nReward: 20 XP per bar / 30 XP sword",
		2=>"CLEAR THE MIRE\nEquip your copper sword.\nDefeat Mire Warden southeast of village.\nBaker: bread 2 coins; Eat heals 25.\nIf defeated, keep belongings and retry.\nReward: 15 coins / 100 XP",
		3=>"RETURN TO ELOWEN\nThe Mire Warden is defeated.\nVisit Elowen by the fountain.\nReward: 20 coins / 100 XP",
		_=>$"STORY COMPLETE / Village protector\nSupply board south of the fountain:\nDeliver 3 logs + 2 ore per contract.\nLogs {Math.Min(logs,3)}/3 / Ore {Math.Min(ore,2)}/2\nReward: 10 coins / 40 XP\nContracts completed: {contracts}"
	};
	public static Vector4 JournalRect(float width,float height)
	{
		return HudLayout.Calculate(width,height).Objective;
	}
}
