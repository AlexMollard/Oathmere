using System.Numerics;
using System.Text.Json;

static class AdventureChecks
{
	public static void Run()
	{
		static void Check(bool value,string message) {if(!value) throw new Exception(message);}
		foreach(string item in new[]{"bread","copper_bar","copper_sword"}) Check(InventoryUiLogic.IsKnown(item),"adventure item accepted: "+item);
		Check(InventoryUiLogic.IsWeapon("copper_sword") && !InventoryUiLogic.IsWeapon("bread"),"new equipment and food categories");
		Check(InventoryUiLogic.IsFood("bread"),"bread has Eat action");
		Check(InventoryUiLogic.SlotCount(new Dictionary<string,int>{{"bread",3},{"copper_bar",2},{"coin",200}})==6,"new items occupy physical slots");
		for(int stage=0;stage<=4;stage++)
		{
			string journal=AdventureUiLogic.Journal(stage,3,1,0,false,2);
			Check(journal.Contains("XP") && journal.Contains("\n"),"every objective includes readable reward and destination");
		}
		Check(AdventureUiLogic.Journal(0,3,0,0,false,0).Contains("3/5"),"repair amount shown");
		Check(AdventureUiLogic.Journal(1,2,4,1,false,0).Contains("Furnace"),"crafting destination shown");
		Check(AdventureUiLogic.Journal(2,0,0,0,true,0).Contains("bread"),"combat retry and food guidance shown");
		Check(AdventureUiLogic.Journal(4,3,2,0,true,7).Contains("STORY COMPLETE"),"completion remains visible");
		// Journal step track, requirement chips and reward tiles come from the same real data as the text
		Check(AdventureUiLogic.StageTitles.Length==4 && AdventureUiLogic.StageTitles[3]=="Return to Elowen" && AdventureUiLogic.StageTitle(4)=="Village protector","journal track keeps the four real stages incl. Return to Elowen");
		for(int stage=0;stage<4;stage++)Check(AdventureUiLogic.Journal(stage,0,0,0,false,0).StartsWith(AdventureUiLogic.StageTitles[stage].ToUpperInvariant()+"\n"),"journal text heading shares the stage title");
		var logChip=AdventureUiLogic.Chips(0,9,0,0,0);Check(logChip.Count==1 && logChip[0]==new JourneyChip("log",5,5),"stage 0 logs chip is capped at its need of 5");
		var blade=AdventureUiLogic.Chips(1,1,9,0,0);Check(blade.Count==3 && blade[0]==new JourneyChip("ore",4,4) && blade[1]==new JourneyChip("log",1,2) && blade[2]==new JourneyChip("copper_bar",0,2),"stage 1 chips mirror the Journal's logs, ore and bars");
		Check(AdventureUiLogic.Chips(2,0,0,0,1)[0]==new JourneyChip("bread",1,2) && AdventureUiLogic.Chips(3,0,0,0,0).Count==0,"mire needs 2 bread and the return needs nothing");
		Check(AdventureUiLogic.Chips(4,7,1,0,0).Count==2 && AdventureUiLogic.Chips(4,7,1,0,0)[1].Have==1,"supply order chips are logs and ore");
		Check(string.Join("|",AdventureUiLogic.RewardTiles("Reward: 5 coins / 50 XP"))=="5 coins|50 XP","reward tiles split the Reward line");
		Check(string.Join("|",AdventureUiLogic.RewardTiles("Reward: 20 XP per bar / 30 XP sword"))=="20 XP per bar|30 XP sword","stage 1 pays per bar and for the sword, not coins");
		Check(string.Join("|",AdventureUiLogic.RewardTiles("Reward: 3 coins\n25 Woodcutting XP"))=="3 coins|25 Woodcutting XP" && AdventureUiLogic.RewardTiles("").Count==0,"local rewards and an empty line");
		for(int stage=0;stage<=4;stage++)foreach(string line in AdventureUiLogic.Journal(stage,0,0,0,false,0).Split('\n'))if(line.StartsWith("Reward:"))Check(AdventureUiLogic.RewardTiles(line).Count>=2 && !line.Contains("Warden blade"),"main story shows only what the code pays");
		foreach(int id in new[]{601,602,603,604,605,606}) Check(AdventureUiLogic.StationAction(id).Length>0,"station primary action");
		Check(AdventureUiLogic.StationAction(999)=="","unknown station has no primary action");
		foreach(var size in new[]{new Vector2(640,360),new Vector2(800,450),new Vector2(1280,720)})
		{
			Vector4 journal=AdventureUiLogic.JournalRect(size.X,size.Y),bag=InventoryUiLogic.Layout(size.X,size.Y).Panel,bottom=VillagePresentation.Layout(size.X,size.Y).Bottom;
			Check(journal.X+journal.Z<=bag.X && journal.Y+journal.W<=bottom.Y,"journal avoids backpack and controls");
			var top=VillagePresentation.Layout(size.X,size.Y).Top;
			Check(journal.Y>=top.Y+top.W,"journal avoids connection header");
			Check(journal.Y+journal.W<size.Y/2,"journal preserves central world picking");
		}
		const string state="{\"v\":1,\"type\":\"state\",\"tick\":1,\"you\":1,\"players\":[{\"id\":1,\"name\":\"a\",\"x\":0,\"z\":0,\"hp\":100,\"maxHp\":100,\"action\":\"idle\",\"xp\":0,\"inventory\":[]}],\"resources\":[],\"enemies\":[],\"message\":\"\",\"questComplete\":true}";
		static void Valid(string packet) {using var doc=JsonDocument.Parse(packet);VillageProtocol.Validate(doc.RootElement,1);}
		static void Reject(string packet) {try {Valid(packet);} catch(JsonException) {return;} throw new Exception("accepted invalid adventure fields");}
		Valid(state);Valid(state.Replace("\"tick\":1","\"adventureStage\":4,\"contractsCompleted\":1000000,\"tick\":1"));
		foreach(string value in new[]{"-1","5","1.5","\"2\"","null"}) Reject(state.Replace("\"tick\":1","\"adventureStage\":"+value+",\"tick\":1"));
		foreach(string value in new[]{"-1","1000001","1.2","\"0\""}) Reject(state.Replace("\"tick\":1","\"contractsCompleted\":"+value+",\"tick\":1"));
		foreach(string field in new[]{"\"adventureStage\":2","\"contractsCompleted\":1"})
			Reject(state.Replace("\"xp\":0",field+",\"xp\":0"));
		Console.WriteLine("Adventure objectives, station actions, inventory, compact layout and protocol bounds/privacy passed.");
	}
}
