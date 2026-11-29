using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	public bool DialogueOpen;
	public int DialogueTarget,LocalStoryCount,LocalStoriesCompleted,JournalSelection;
	public string DialogueSpeaker="",DialogueBody="",DialogueAction="",LocalStoryProgress="",TrackedStory="";
	public float DialogueActionX,DialogueActionY,DialogueAboutX,DialogueAboutY,DialogueCloseX,DialogueCloseY;
	public float JournalPreviousX,JournalPreviousY,JournalNextX,JournalNextY;
	private readonly List<LocalStoryDefinition> localStories=new();
	private readonly Dictionary<string,string> localStoryStates=new();
	private readonly Dictionary<int,string> residentDescriptions=new();
	private Entity dialogueCanvas,dialoguePanel,dialogueTitle,dialogueText,dialogueAction,dialogueAbout,dialogueClose,journalPrevious,journalNext,journalPage;
	private ulong dialogueRevision;
	private float storyPending;
	private bool dialogueAboutPlace;
	private string conversationText="";
	private string StoryState(LocalStoryDefinition story)=>localStoryStates.TryGetValue(story.Id,out string? state) ? state : "";
	private string ResidentName(int id)=>residents.TryGetValue(id,out Actor? resident) ? resident.Name : "Resident";
	private string ResidentDescription(int id)=>residentDescriptions.TryGetValue(id,out string? description) ? description : "A resident of Willowmere.";
	private void ReadLocalStories(JsonElement world)
	{
		localStories.Clear();localStories.AddRange(LocalStoryRules.ReadDefinitions(world));LocalStoryCount=localStories.Count;
		residentDescriptions.Clear();if(world.TryGetProperty("residents",out var authored))foreach(var resident in authored.EnumerateArray())residentDescriptions[Integer(resident,"id")]=Text(resident,"dialogue");
	}
	private void BuildStoriesHud()
	{
		journalPrevious=Button("<",Vector2.Zero,0,0,1,1);journalNext=Button(">",Vector2.Zero,0,0,1,1);journalPage=TextElement(Vector2.Zero,0,0,1,1,"Main story",12,HudTheme.Muted);
		Entity original=canvas;dialogueCanvas=hudWidgets.Own(Ui.CreateCanvas());
		if(!Ui.SetCanvasSortBias(dialogueCanvas,15))throw new InvalidOperationException("Conversation layer is unavailable");
		canvas=dialogueCanvas;
		dialoguePanel=FramedPanel(Vector2.Zero,0,0,1,1);dialogueTitle=TextElement(Vector2.Zero,0,0,1,1,"",20,Gold);Ui.SetFont(dialogueTitle,"Cinzel");
		dialogueText=TextElement(Vector2.Zero,0,0,1,1,"",14,Cream);Ui.SetClip(dialogueText,true);
		dialogueAction=Button("Offer help",Vector2.Zero,0,0,1,1);dialogueAbout=Button("About this place",Vector2.Zero,0,0,1,1);dialogueClose=Button("Goodbye",Vector2.Zero,0,0,1,1);
		canvas=original;dialogueCanvas.SetActive(false);LayoutStoriesHud();
	}
	private void LayoutStoriesHud()
	{
		if(!dialogueCanvas.IsValid)return;
		var layout=StoryDialogueLayout.Calculate(HudWidth,HudHeight);bool small=HudHeight<400;
		void Rect(Entity entity,Vector4 r)=>Place(entity,Vector2.Zero,r.X,r.Y,r.Z,r.W);
		Rect(dialoguePanel,layout.Panel);Place(dialogueTitle,Vector2.Zero,layout.Panel.X+18,layout.Panel.Y+12,layout.Panel.Z-36,28);
		Rect(dialogueText,layout.Body);Rect(dialogueAction,layout.Action);Rect(dialogueAbout,layout.About);Rect(dialogueClose,layout.Close);
		Ui.SetFontSize(dialogueTitle,small ? 15 : 20);Ui.SetFontSize(dialogueText,small ? 11 : 14);
		DialogueActionX=layout.Action.X+layout.Action.Z/2;DialogueActionY=layout.Action.Y+layout.Action.W/2;
		DialogueAboutX=layout.About.X+layout.About.Z/2;DialogueAboutY=layout.About.Y+layout.About.W/2;
		DialogueCloseX=layout.Close.X+layout.Close.Z/2;DialogueCloseY=layout.Close.Y+layout.Close.W/2;
	}
	private void CloseDialogue()
	{
		if(sequence>0)dialogueRevision=Math.Max(dialogueRevision,(ulong)sequence);
		DialogueOpen=false;storyPending=0;if(dialogueCanvas.IsValid)dialogueCanvas.SetActive(false);if(canvas.IsValid)canvas.SetActive(!AppearanceOpen);Ui.ClearFocus();
	}
	private LocalStoryDefinition? ConversationStory()
	{
		foreach(var story in localStories)if(StoryState(story)!="complete" && LocalStoryRules.Target(story,StoryState(story))==DialogueTarget)return story;
		return null;
	}
	private void ReadStorySnapshot(JsonElement root)
	{
		localStoryStates.Clear();LocalStoriesCompleted=0;
		if(root.TryGetProperty("localStories",out var stories))foreach(var state in stories.EnumerateArray())
		{
			string id=Text(state,"id"),step=Text(state,"step");var definition=localStories.Find(s=>s.Id==id) ?? throw new JsonException("Unknown private local story");
			LocalStoryRules.Target(definition,step);localStoryStates.Add(id,step);if(step=="complete")LocalStoriesCompleted++;
		}
		List<string> progress=new();foreach(var story in localStories)progress.Add(story.Id+":"+StoryState(story));LocalStoryProgress=string.Join("|",progress);
		if(root.TryGetProperty("conversation",out var conversation) && conversation.ValueKind!=JsonValueKind.Null)
		{
			ulong revision=conversation.GetProperty("revision").GetUInt64();
			if(revision>dialogueRevision)
			{
				dialogueRevision=revision;DialogueTarget=Integer(conversation,"target");if(!residents.ContainsKey(DialogueTarget))throw new JsonException("Unknown conversation resident");
				conversationText=Text(conversation,"text");dialogueAboutPlace=false;storyPending=0;
				ResetWardrobe();SetMapExpanded(false);SessionOpen=false;CloseContext();CancelInventoryGesture();SelectedItem="";CameraDragging=false;DialogueOpen=true;Ui.ClearFocus();
			}
		}
	}
	private void UpdateDialogue(float deltaTime)
	{
		if(!dialogueCanvas.IsValid)return;
		if(!Connected && DialogueOpen)CloseDialogue();
		dialogueCanvas.SetActive(DialogueOpen);if(!DialogueOpen)return;
		DialogueSpeaker=ResidentName(DialogueTarget);DialogueBody=dialogueAboutPlace ? ResidentDescription(DialogueTarget) : conversationText;
		LocalStoryDefinition? story=ConversationStory();DialogueAction="Open journal";
		if(story!=null)
		{
			string state=StoryState(story);var step=LocalStoryRules.Step(story,state);
			DialogueAction=state.Length==0 ? "Offer help: "+story.Title : step!.Items.Count>0 ? "Hand over supplies" : "Continue: "+story.Title;
			if(!dialogueAboutPlace)
			{
				string prompt=state.Length==0 ? story.Intro : step!.Text;if(!DialogueBody.Contains(prompt,StringComparison.Ordinal))DialogueBody+="\n\n"+prompt;
				if(step!=null && step.Items.Count>0)foreach(var item in step.Items)DialogueBody+="\n"+ItemName(item.Key)+": "+(inventory.TryGetValue(item.Key,out int amount) ? Math.Min(amount,item.Value) : 0)+" / "+item.Value;
			}
		}
		Ui.SetText(dialogueTitle,DialogueSpeaker);Ui.SetText(dialogueText,DialogueBody);
		if(hudSkins.TryGetValue(dialogueAction,out HudSkin? skin))Ui.SetText(skin.Label,storyPending>0 ? "Waiting for the world..." : DialogueAction);StylePrimary(dialogueAction);
	}
	private bool HandleDialogueInput()
	{
		if(!DialogueOpen)return false;
		if(Input.IsKeyPressed(Key.Escape) || Ui.WasActivated(dialogueClose))
		{
			if(storyPending>0)SendCommand("stop");
			CloseDialogue();return true;
		}
		if(Ui.WasActivated(dialogueAbout)){dialogueAboutPlace=!dialogueAboutPlace;return true;}
		if(Ui.WasActivated(dialogueAction) && storyPending<=0)
		{
			var story=ConversationStory();
			if(story==null){CloseDialogue();SetSkillsOpen(false);JournalOpen=true;return true;}
			if(!Connected || connection==null)return true;
			CommandSequence=sequence+1;
			if(!connection.Send(LocalStoryRules.Command(++sequence,story.Id,StoryState(story)))){LoseConnection("Story action send failed");return true;}
			TrackedStory=story.Id;JournalSelection=localStories.IndexOf(story)+1;storyPending=4;
		}
		return true;
	}
	private JourneyGoal? TrackedLocalJourney()
	{
		var story=localStories.Find(s=>s.Id==TrackedStory);if(story==null || StoryState(story)=="complete")return null;
		string state=StoryState(story);return new(story.Title,state.Length==0 ? "Speak with "+ResidentName(story.Giver) : LocalStoryRules.Step(story,state)!.Text,"resident:"+LocalStoryRules.Target(story,state),"coin");
	}
	private bool TryLocalJourneyDestination(out Vector2 destination)
	{
		destination=default;var story=localStories.Find(s=>s.Id==TrackedStory);if(story==null)return false;
		int target=LocalStoryRules.Target(story,StoryState(story));if(!residents.TryGetValue(target,out Actor? resident))return false;
		destination=new(resident.Target.X,resident.Target.Z);return true;
	}
	private void ResetStories()
	{
		CloseDialogue();dialogueRevision=0;localStoryStates.Clear();LocalStoriesCompleted=0;
	}
}
