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
		foreach(Vector2 size in new[]{new Vector2(574,323),new Vector2(640,360),new Vector2(834,469),new Vector2(1280,720)})
		{
			string shortText="The road is quiet today.",normalText=string.Concat(Enumerable.Repeat("The carrier needs a warm meal before the road home. ",6));
			string longText=string.Concat(Enumerable.Repeat("Wide WWW glyphs, a long unbroken_token_abcdefghijklmnopqrstuvwxyz and a traveller's story.\n\n",30));
			var shortLayout=StoryDialogueLayout.Calculate(size.X,size.Y,shortText,"The Empty Hearth");
			var normalLayout=StoryDialogueLayout.Calculate(size.X,size.Y,normalText,"The Empty Hearth");
			var longLayout=StoryDialogueLayout.Calculate(size.X,size.Y,longText,new string('W',96));
			Check(shortLayout.Panel.W<normalLayout.Panel.W && normalLayout.Panel.W<=longLayout.Panel.W,"conversation height grows with content");
			foreach(var layout in new[]{shortLayout,normalLayout,longLayout})
			{
				foreach(Vector4 rect in new[]{layout.Panel,layout.Title,layout.Role,layout.Story,layout.Body,layout.Action,layout.About,layout.Close})
					Check(rect.X>=12 && rect.Y>=12 && rect.Z>0 && rect.W>0 && rect.X+rect.Z<=size.X-12 && rect.Y+rect.W<=size.Y-12,"content-sized conversation stays inside the canvas inset");
				Check(layout.Panel.Z<=520 && layout.Panel.W<=size.Y-24,"dialogue width and height remain bounded");
				Check(layout.Title.Y+layout.Title.W<=layout.Role.Y && layout.Role.Y+layout.Role.W<=layout.Story.Y && layout.Story.Y+layout.Story.W<=layout.Body.Y-4,"speaker, role, story metadata and prose never overlap");
				Check(layout.Body.Y+layout.Body.W<=layout.Action.Y-4 && layout.Action.Y+layout.Action.W<=layout.About.Y-4,"content-sized body reserves separate action rows");
			}
			var pages=StoryDialogueLayout.Pages(longText,longLayout.Body.Z,StoryDialogueLayout.BodyFont(size.Y),longLayout.Body.W);
			Check(pages.Count>1 && string.Concat(pages)==longText && pages.All(page=>page.Length>0),"long dialogue paging retains every character in order");
			Check(longLayout.Body.Y+longLayout.Body.W<=longLayout.Previous.Y && longLayout.Previous.Y+longLayout.Previous.W<=longLayout.Action.Y,"paging owns a row between prose and the primary action");
			Check(StoryDialogueLayout.Pages(shortText,shortLayout.Body.Z,StoryDialogueLayout.BodyFont(size.Y),shortLayout.Body.W).Count==1,"short conversations need no pager");
			string unicode=string.Concat(Enumerable.Repeat("A \U0001F33F traveller speaks.\n",80));
			foreach(string page in StoryDialogueLayout.Pages(unicode,longLayout.Body.Z,StoryDialogueLayout.BodyFont(size.Y),longLayout.Body.W))
				Check(!char.IsHighSurrogate(page[^1]) && !char.IsLowSurrogate(page[0]),"paging never splits a Unicode scalar");
		}
		Console.WriteLine("Local story target/command, bounded private snapshots and conversation layout checks passed.");
	}
}
