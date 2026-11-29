using System.Numerics;
using System.Text.Json;

static class LocalStoryChecks
{
	public static void Run()
	{
		static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
		static void Reject(Action action){try{action();}catch(JsonException){return;}throw new Exception("Malformed story data accepted");}
		using var source=JsonDocument.Parse("""
		{"localStories":[{"id":"hearth","title":"The Empty Hearth","giver":102,"intro":"The carrier has not arrived.","rewardCoins":10,"rewardXp":25,"rewardSkill":"woodcutting","steps":[{"id":"feed_team","resident":105,"text":"Bring two loaves to Oren.","items":{"bread":2}}]}]}
		""");
		var stories=LocalStoryRules.ReadDefinitions(source.RootElement);
		Check(stories.Count==1 && LocalStoryRules.Target(stories[0],"")==102,"unaccepted story tracks its giver");
		Check(LocalStoryRules.Target(stories[0],"feed_team")==105 && LocalStoryRules.Target(stories[0],"complete")==0,"accepted story tracks its actual next resident; completed story has no target");
		using var command=JsonDocument.Parse(LocalStoryRules.Command(4,"hearth","feed_team"));
		Check(command.RootElement.GetProperty("step").GetString()=="feed_team" && command.RootElement.GetProperty("type").GetString()=="story","turn-in carries an expected stable step");
		Reject(()=>LocalStoryRules.Command(4,"hearth\"bad","feed_team"));
		using var duplicate=JsonDocument.Parse("""{"residents":[{"id":105,"x":1,"z":2,"action":"idle"},{"id":105,"x":2,"z":3,"action":"walking"}]}""");
		Reject(()=>LocalStoryRules.ValidateSnapshot(duplicate.RootElement));
		using var privateNpc=JsonDocument.Parse("""{"residents":[{"id":105,"x":1,"z":2,"action":"idle","localStories":[]}]}""");
		Reject(()=>LocalStoryRules.ValidateSnapshot(privateNpc.RootElement));
		using var invalid=JsonDocument.Parse("""{"localStories":[{"id":"hearth","step":""}]}""");
		Reject(()=>LocalStoryRules.ValidateSnapshot(invalid.RootElement));
		foreach(Vector2 size in new[]{new Vector2(1280,720),new Vector2(640,360)})
		{
			var layout=StoryDialogueLayout.Calculate(size.X,size.Y);
			foreach(Vector4 rect in new[]{layout.Panel,layout.Body,layout.Action,layout.About,layout.Close})Check(rect.X>=0 && rect.Y>=0 && rect.X+rect.Z<=size.X && rect.Y+rect.W<=size.Y,"conversation stays within actual canvas");
			Check(layout.Body.Y+layout.Body.W<=layout.Action.Y-4 && layout.Action.Y+layout.Action.W<=layout.About.Y-4,"body and actions reserve separate readable rows");
		}
		Console.WriteLine("Local story target/command, bounded private snapshots and conversation layout checks passed.");
	}
}
