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
	public int DialoguePage=>dialoguePage+1;
	public int DialoguePageCount=>dialoguePages.Count;
	public string DialoguePageText=>dialoguePages[dialoguePage];
	private readonly List<LocalStoryDefinition> localStories=new();
	private readonly Dictionary<string,string> localStoryStates=new();
	private readonly Dictionary<int,string> residentDescriptions=new(),residentRoles=new();
	private Entity dialogueCanvas,dialoguePanel,dialogueTitle,dialogueRole,dialogueStory,dialogueText,dialogueAction,dialogueAbout,dialogueClose,dialoguePrevious,dialogueNext,dialoguePageLabel,journalPrevious,journalNext,journalPage;
	private IReadOnlyList<string> dialoguePages=new[]{""};
	private int dialoguePage;
	private string dialogueStoryTitle="",dialogueLayoutText="",dialogueLayoutTitle="";
	private float dialogueLayoutWidth=-1,dialogueLayoutHeight=-1;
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
		residentDescriptions.Clear();residentRoles.Clear();
		if(world.TryGetProperty("residents",out var authored))foreach(var resident in authored.EnumerateArray())
		{
			int id=Integer(resident,"id");residentDescriptions[id]=Text(resident,"dialogue");
			residentRoles[id]=resident.TryGetProperty("role",out var role) ? role.GetString() ?? "" : "";
		}
	}
	private void BuildStoriesHud()
	{
		journalPrevious=Button("<",Vector2.Zero,0,0,1,1);journalNext=Button(">",Vector2.Zero,0,0,1,1);journalPage=TextElement(Vector2.Zero,0,0,1,1,"Main story",12,HudTheme.Muted);
		Entity original=canvas;dialogueCanvas=hudWidgets.Own(Ui.CreateCanvas());
		if(!Ui.SetCanvasSortBias(dialogueCanvas,15))throw new InvalidOperationException("Conversation layer is unavailable");
		canvas=dialogueCanvas;
		dialoguePanel=FramedPanel(Vector2.Zero,0,0,1,1);dialogueTitle=TextElement(Vector2.Zero,0,0,1,1,"",20,Gold);Ui.SetFont(dialogueTitle,"Cinzel");
		dialogueRole=TextElement(Vector2.Zero,0,0,1,1,"",12,HudTheme.Muted);dialogueStory=TextElement(Vector2.Zero,0,0,1,1,"",13,Gold);
		dialogueText=TextElement(Vector2.Zero,0,0,1,1,"",14,Cream);Ui.SetClip(dialogueText,true);
		dialoguePrevious=Button("Previous",Vector2.Zero,0,0,1,1);dialogueNext=Button("Next",Vector2.Zero,0,0,1,1);
		dialoguePageLabel=TextElement(Vector2.Zero,0,0,1,1,"",12,HudTheme.Muted);Ui.SetTextAlign(dialoguePageLabel,UiHAlign.Center,UiVAlign.Middle);
		dialogueAction=Button("Offer help",Vector2.Zero,0,0,1,1);dialogueAbout=Button("About this place",Vector2.Zero,0,0,1,1);dialogueClose=Button("Goodbye",Vector2.Zero,0,0,1,1);
		canvas=original;dialogueCanvas.SetActive(false);LayoutStoriesHud();
	}
	private void LayoutStoriesHud()
	{
		if(!dialogueCanvas.IsValid)return;
		if(dialogueLayoutWidth==HudWidth && dialogueLayoutHeight==HudHeight && dialogueLayoutText==DialogueBody && dialogueLayoutTitle==dialogueStoryTitle)return;
		if(dialogueLayoutText!=DialogueBody || dialogueLayoutTitle!=dialogueStoryTitle)dialoguePage=0;
		dialogueLayoutWidth=HudWidth;dialogueLayoutHeight=HudHeight;dialogueLayoutText=DialogueBody;dialogueLayoutTitle=dialogueStoryTitle;
		var layout=StoryDialogueLayout.Calculate(HudWidth,HudHeight,DialogueBody,dialogueStoryTitle);bool small=HudHeight<400;
		dialoguePages=StoryDialogueLayout.Pages(DialogueBody,layout.Body.Z,StoryDialogueLayout.BodyFont(HudHeight),layout.Body.W);dialoguePage=Math.Clamp(dialoguePage,0,dialoguePages.Count-1);
		void Rect(Entity entity,Vector4 r)=>Place(entity,Vector2.Zero,r.X,r.Y,r.Z,r.W);
		Rect(dialoguePanel,layout.Panel);Rect(dialogueTitle,layout.Title);Rect(dialogueRole,layout.Role);Rect(dialogueStory,layout.Story);
		Rect(dialoguePrevious,layout.Previous);Rect(dialogueNext,layout.Next);Rect(dialoguePageLabel,layout.Page);
		Rect(dialogueText,layout.Body);Rect(dialogueAction,layout.Action);Rect(dialogueAbout,layout.About);Rect(dialogueClose,layout.Close);
		Ui.SetFontSize(dialogueTitle,small ? 15 : 20);Ui.SetFontSize(dialogueText,StoryDialogueLayout.BodyFont(HudHeight));Ui.SetFontSize(dialogueRole,small ? 11 : 12);Ui.SetFontSize(dialogueStory,small ? 12 : 13);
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
				conversationText=Text(conversation,"text");dialogueAboutPlace=false;dialoguePage=0;storyPending=0;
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
			DialogueAction=state.Length==0 ? "Offer help" : step!.Items.Count>0 ? "Hand over supplies" : "Continue";
			if(!dialogueAboutPlace)
			{
				string prompt=state.Length==0 ? story.Intro : step!.Text;if(!DialogueBody.Contains(prompt,StringComparison.Ordinal))DialogueBody+="\n\n"+prompt;
				if(step!=null && step.Items.Count>0)foreach(var item in step.Items)DialogueBody+="\n"+ItemName(item.Key)+": "+(inventory.TryGetValue(item.Key,out int amount) ? Math.Min(amount,item.Value) : 0)+" / "+item.Value;
			}
		}
		dialogueStoryTitle=story?.Title ?? "";LayoutStoriesHud();
		Ui.SetText(dialogueTitle,DialogueSpeaker);
		string role=residentRoles.TryGetValue(DialogueTarget,out string? authoredRole) && authoredRole.Length>0 ? char.ToUpperInvariant(authoredRole[0])+authoredRole[1..] : "Resident";
		Ui.SetText(dialogueRole,role);Ui.SetText(dialogueStory,dialogueStoryTitle);dialogueStory.SetActive(dialogueStoryTitle.Length>0);
		Ui.SetText(dialogueText,DialoguePageText);
		bool paged=DialoguePageCount>1;SetHudActive(dialoguePrevious,paged);SetHudActive(dialogueNext,paged);dialoguePageLabel.SetActive(paged);
		SetHudInteractable(dialoguePrevious,dialoguePage>0);SetHudInteractable(dialogueNext,dialoguePage+1<DialoguePageCount);
		Ui.SetText(dialoguePageLabel,DialoguePage+" / "+DialoguePageCount);
		if(hudSkins.TryGetValue(dialogueAbout,out HudSkin? aboutSkin))Ui.SetText(aboutSkin.Label,dialogueAboutPlace ? "Back to story" : "About this place");
		SetHudInteractable(dialogueAction,storyPending<=0 && Connected);
		if(hudSkins.TryGetValue(dialogueAction,out HudSkin? skin))Ui.SetText(skin.Label,storyPending>0 ? "Approaching..." : DialogueAction);StylePrimary(dialogueAction);
	}
	private bool HandleDialogueInput()
	{
		if(!DialogueOpen)return false;
		if(Input.IsKeyPressed(Key.Escape) || Ui.WasActivated(dialogueClose))
		{
			if(storyPending>0)SendCommand("stop");
			CloseDialogue();return true;
		}
		if(Ui.WasActivated(dialogueAbout)){dialogueAboutPlace=!dialogueAboutPlace;dialoguePage=0;return true;}
		if(Ui.WasActivated(dialoguePrevious)){dialoguePage=Math.Max(0,dialoguePage-1);return true;}
		if(Ui.WasActivated(dialogueNext)){dialoguePage=Math.Min(DialoguePageCount-1,dialoguePage+1);return true;}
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
