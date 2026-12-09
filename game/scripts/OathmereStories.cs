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
	public float DialogueActionX,DialogueActionY,DialogueAboutX,DialogueAboutY,DialogueCloseX,DialogueCloseY,DialoguePreviousX,DialoguePreviousY,DialogueNextX,DialogueNextY;
	public float JournalPreviousX,JournalPreviousY,JournalNextX,JournalNextY;
	public int DialoguePage=>dialoguePage+1;
	public int DialoguePageCount=>dialoguePages.Count;
	public string DialoguePageText=>dialoguePages[dialoguePage];
	private readonly List<LocalStoryDefinition> localStories=new();
	private readonly Dictionary<string,string> localStoryStates=new();
	private readonly Dictionary<int,string> residentDescriptions=new(),residentRoles=new();
	private Entity dialogueBackdrop,dialogueVignette,dialogueVignetteRadial,dialogueDivider,dialogueFooter,dialogueHint,dialogueMeasureBold;
	private Entity dialoguePortraitFrame,dialoguePortraitBackdrop,dialoguePortrait,dialogueChatBack,dialogueChatBar,dialogueChatText;
	private EmberDialogueLayout dialogueLayout;
	// The generic bust (RsDialogue's placeholder SVG, cut to the inner octagon) whenever the live render cannot show
	public const string DialoguePortraitBust="project://assets/ui/ember/portrait_bust.png";
	// True while the portrait shows the resident's live render instead of the bust (a field so control tools can read it)
	public bool DialoguePortraitLive;
	// The portrait image's rect in canvas units (multiply by HudScale for pixels): the live render's target size
	public Vector4 DialoguePortraitRect=>dialogueLayout.Portrait;
	private Entity dialogueCanvas,dialoguePanel,dialogueTitle,dialogueRole,dialogueStory,dialogueText,dialogueAction,dialogueAbout,dialogueClose,dialoguePrevious,dialogueNext,dialoguePageLabel,journalPrevious,journalNext,journalPage;
	private IReadOnlyList<string> dialoguePages=new[]{""};
	private int dialoguePage;
	private string dialogueStoryTitle="",dialogueLayoutText="",dialogueLayoutTitle="";
	private string dialogueDisplayTitle="",dialogueDisplayRole="",dialogueDisplayStory="";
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
		Entity original=canvas;
		// RsDialogue focus vignette, beneath the HUD that stays up beside the conversation: a wash from 40% down to the bottom
		// edge plus an ellipse darkening the corners
		dialogueBackdrop=hudWidgets.Own(Ui.CreateCanvas());ConfigureHudCanvas(dialogueBackdrop);
		if(!Ui.SetCanvasSortBias(dialogueBackdrop,-1))throw new InvalidOperationException("Conversation backdrop layer is unavailable");
		canvas=dialogueBackdrop;
		dialogueVignette=SkillImage(Vector4.One,0);Ui.SetImageGradient(dialogueVignette,UiGradient.Linear,Vector4.Zero,Vector4.Zero,new(0,0,0,.55f),.4f,180);
		dialogueVignetteRadial=SkillImage(Vector4.One,0);Ui.SetImageGradient(dialogueVignetteRadial,UiGradient.Radial,Vector4.Zero,Vector4.Zero,new(0,0,0,.35f),.4f);
		dialogueCanvas=hudWidgets.Own(Ui.CreateCanvas());ConfigureHudCanvas(dialogueCanvas);
		if(!Ui.SetCanvasSortBias(dialogueCanvas,15))throw new InvalidOperationException("Conversation layer is unavailable");
		canvas=dialogueCanvas;
		// The chat collapsed to its newest line under the tracker: a 2 unit ember rule and a dark wash fading to the right
		dialogueChatBack=SkillImage(Vector4.One,0);Ui.SetImageGradient(dialogueChatBack,UiGradient.Linear,new(23/255f,20/255f,19/255f,.75f),new(23/255f,20/255f,19/255f,0),90);
		dialogueChatBar=SkillImage(new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.6f),0);
		dialogueChatText=TextElement(Vector2.Zero,0,0,1,1,"",13,NearSpeaker);Ui.SetTextWrap(dialogueChatText,false);Ui.SetClip(dialogueChatText,true);Ui.SetTextAlign(dialogueChatText,UiHAlign.Left,UiVAlign.Middle);Ui.SetTextShadow(dialogueChatText,new(0,0,0,1),new(0,1));
		foreach(Entity e in new[]{dialogueChatBack,dialogueChatBar,dialogueChatText})e.SetActive(false);
		dialoguePanel=FramedPanel(Vector2.Zero,0,0,1,1);StyleDialogueSlab(dialoguePanel);
		// The octagonal portrait rides over the slab's top edge: iron frame, ember backdrop, then the image a live render feeds
		dialoguePortraitFrame=SkillImage(Vector4.One,0);Ui.SetImageShape(dialoguePortraitFrame,UiImageShape.Polygon,HudTheme.Octagon);Ui.SetImageGradient(dialoguePortraitFrame,UiGradient.Linear,HudTheme.SlotEdge,HudTheme.Tile,160);
		dialoguePortraitBackdrop=SkillImage(Vector4.One,0);Ui.SetImageShape(dialoguePortraitBackdrop,UiImageShape.Polygon,HudTheme.Octagon);Ui.SetImageGradient(dialoguePortraitBackdrop,UiGradient.Radial,new(133/255f,55/255f,3/255f,1),new(50/255f,21/255f,1/255f,1));
		// The bust stays the image's own texture; a live camera overrides it, both clipped to the octagon
		dialoguePortrait=SkillImage(Vector4.One,0);Ui.SetImageShape(dialoguePortrait,UiImageShape.Polygon,HudTheme.Octagon);Ui.SetImageTexture(dialoguePortrait,DialoguePortraitBust);
		dialogueTitle=TextElement(Vector2.Zero,0,0,1,1,"",18,HudTheme.TextBright);Ui.SetFont(dialogueTitle,HudTheme.HeadingFont);Ui.SetTextShadow(dialogueTitle,new(0,0,0,1),new(0,-1));
		dialogueRole=TextElement(Vector2.Zero,0,0,1,1,"",12,HudTheme.Accent);Ui.SetFont(dialogueRole,HudTheme.BoldFont);
		dialogueStory=TextElement(Vector2.Zero,0,0,1,1,"",14,Gold);Ui.SetFont(dialogueStory,HudTheme.SemiBoldFont);
		dialogueText=TextElement(Vector2.Zero,0,0,1,1,"",19,HudTheme.TextBright);Ui.SetClip(dialogueText,true);
		dialogueDivider=SkillImage(Vector4.One,0);Ui.SetImageGradient(dialogueDivider,UiGradient.Linear,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.5f),new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,0),90);
		dialoguePrevious=Button("Previous",Vector2.Zero,0,0,1,1);dialogueNext=Button("Next",Vector2.Zero,0,0,1,1);
		dialoguePageLabel=TextElement(Vector2.Zero,0,0,1,1,"",12,HudTheme.Muted);Ui.SetTextAlign(dialoguePageLabel,UiHAlign.Center,UiVAlign.Middle);
		dialogueAction=Button("Offer help",Vector2.Zero,0,0,1,1);dialogueAbout=Button("About this place",Vector2.Zero,0,0,1,1);dialogueClose=Button("Goodbye",Vector2.Zero,0,0,1,1);
		// The game's replies in its own order: 1 the story action, 2 About this place / Back to story, 3 Goodbye
		StyleDialogueRow(dialogueAction,16,false,"1",24);StyleDialogueRow(dialogueAbout,16,false,"2",24);StyleDialogueRow(dialogueClose,16,true,"3",24);StylePrimary(dialogueAction);
		// Keys in the brighter 700 weight, the rest in the dim hint colour (RsDialogue footer); run offsets are UTF-8 bytes
		dialogueHint=TextElement(Vector2.Zero,0,0,1,1,StoryPanelLayout.DialogueHint,13,SkillDim);Ui.SetTextWrap(dialogueHint,false);Ui.SetTextAlign(dialogueHint,UiHAlign.Left,UiVAlign.Middle);
		int lead=System.Text.Encoding.UTF8.GetByteCount(StoryPanelLayout.DialogueHintLead),keys=System.Text.Encoding.UTF8.GetByteCount(StoryPanelLayout.DialogueHintKeys);
		Ui.SetTextRunColors(dialogueHint,new TextColorRun[]{new(lead,keys,HudTheme.Muted)});Ui.SetTextRunFonts(dialogueHint,new TextFontRun[]{new(lead,keys,HudTheme.BoldFont)});
		dialogueFooter=TextElement(Vector2.Zero,0,0,1,1,StoryPanelLayout.DialogueLeave,13,SkillDim);Ui.SetTextWrap(dialogueFooter,false);Ui.SetTextAlign(dialogueFooter,UiHAlign.Right,UiVAlign.Middle);
		Ui.SetTextRunColors(dialogueFooter,new TextColorRun[]{new(0,3,HudTheme.Muted)});Ui.SetTextRunFonts(dialogueFooter,new TextFontRun[]{new(0,3,HudTheme.BoldFont)});
		// Measures the Bold key runs of both hints; it never draws
		dialogueMeasureBold=TextElement(Vector2.Zero,0,0,0,0,"",13,Vector4.Zero);Ui.SetText(dialogueMeasureBold,"");Ui.SetFont(dialogueMeasureBold,HudTheme.BoldFont);Ui.SetTextWrap(dialogueMeasureBold,false);
		canvas=original;dialogueCanvas.SetActive(false);dialogueBackdrop.SetActive(false);LayoutStoriesHud();
	}
	// Live NPC portrait seam: a camera's render texture shows in the portrait; default restores the generic bust. The frame
	// and its border are separate images, so they stay while the texture is paused.
	private void SetDialoguePortraitCamera(Entity camera)
	{
		DialoguePortraitLive=camera.IsValid;if(dialoguePortrait.IsValid)Ui.SetImageCamera(dialoguePortrait,camera);
	}
	private bool TryStoryLines(Entity entity,string copy,float width,float font,float line,out List<string> lines)
	{
		lines=new();if(!Measurable(entity,font,line))return false;
		lines=ChatUiLogic.WrapMeasured(copy,MathF.Max(1,width),text=>Ui.MeasureTextWidth(entity,text));return true;
	}
	// Binds the size and advance a text measures and draws with; false until its font can measure
	private static bool Measurable(Entity entity,float font,float line)
	{
		if(!entity.IsValid)return false;Ui.SetFontSize(entity,font);Ui.SetTextLineHeight(entity,line);Ui.SetTextWrap(entity,false);
		return Ui.MeasureTextWidth(entity,"")>=0;
	}
	private static string FirstStoryLines(List<string> lines,int count)=>string.Join("\n",lines.GetRange(0,Math.Min(lines.Count,count)));
	private bool LayoutStoriesHud()
	{
		if(!dialogueCanvas.IsValid)return false;
		string role=StoryPanelLayout.DialogueRole(residentRoles.TryGetValue(DialogueTarget,out string? authoredRole) ? authoredRole : "");
		string headingKey=DialogueSpeaker+"\n"+role+"\n"+dialogueStoryTitle;
		if(dialogueLayoutWidth==HudWidth && dialogueLayoutHeight==HudHeight && dialogueLayoutText==DialogueBody && dialogueLayoutTitle==headingKey)return true;
		DialogueType t=StoryPanelLayout.DialogueText(HudWidth,HudHeight);int cap=t.HeaderRows;
		// Measure with the fonts that draw: heading name (untracked, as the mockup), tracked Bold role, SemiBold story title,
		// Regular speech, and the footer hints in Regular with Bold keys
		Track(dialogueTitle,t.NameSize,0);Track(dialogueRole,t.RoleSize,HudTheme.TownTracking);
		// Metamorphous ships Regular only; the mockup's weight 700 is the browser's synthetic bold, which thickens each glyph
		// about a 48th of an em without changing advances: a same-colour outline does the same
		Ui.SetTextOutline(dialogueTitle,t.NameSize/48,HudTheme.TextBright);
		if(!Measurable(dialogueTitle,t.NameSize,t.NameLine) || !Measurable(dialogueRole,t.RoleSize,t.RoleLine) || !Measurable(dialogueStory,t.StorySize,t.StoryLine) || !Measurable(dialogueText,t.BodySize,t.BodyLine)
			|| !Measurable(dialogueHint,t.FooterSize,t.FooterLine) || !Measurable(dialogueMeasureBold,t.FooterSize,t.FooterLine))return false;
		Ui.SetFontSize(dialogueFooter,t.FooterSize);
		var copy=StoryPanelLayout.WrapDialogue(HudWidth,HudHeight,DialogueSpeaker,role,dialogueStoryTitle,DialogueBody,
			text=>Ui.MeasureTextWidth(dialogueTitle,text),text=>Ui.MeasureTextWidth(dialogueRole,text),text=>Ui.MeasureTextWidth(dialogueStory,text),text=>Ui.MeasureTextWidth(dialogueText,text));
		float Regular(string text)=>Ui.MeasureTextWidth(dialogueHint,text);
		float Bold(string text)=>Ui.MeasureTextWidth(dialogueMeasureBold,text);
		if(dialogueLayoutText!=DialogueBody || dialogueLayoutTitle!=headingKey)dialoguePage=0;
		dialogueLayoutWidth=HudWidth;dialogueLayoutHeight=HudHeight;dialogueLayoutText=DialogueBody;dialogueLayoutTitle=headingKey;
		var layout=dialogueLayout=StoryPanelLayout.Dialogue(HudWidth,HudHeight,copy.Name.Count,copy.Role.Count,copy.Story.Count,copy.Body.Count,StoryPanelLayout.DialogueHintWidth(Regular,Bold),StoryPanelLayout.DialogueLeaveWidth(Regular,Bold));
		dialoguePages=StoryPanelLayout.Pages(copy.Body,layout.BodyRows);dialoguePage=Math.Clamp(dialoguePage,0,dialoguePages.Count-1);
		dialogueDisplayTitle=FirstStoryLines(copy.Name,cap);dialogueDisplayRole=FirstStoryLines(copy.Role,cap);dialogueDisplayStory=FirstStoryLines(copy.Story,cap);
		StyleDialogueRow(dialogueAction,t.RowSize,false,"1",t.Badge);StyleDialogueRow(dialogueAbout,t.RowSize,false,"2",t.Badge);StyleDialogueRow(dialogueClose,t.RowSize,true,"3",t.Badge);
		Ui.SetFontSize(dialoguePageLabel,t.FooterSize);Ui.SetFontSize(dialogueChatText,t.FooterSize);
		// The name and role centre under the portrait; on tiny they sit beside the small portrait
		UiHAlign heading=t.Inline ? UiHAlign.Left : UiHAlign.Center;Ui.SetTextAlign(dialogueTitle,heading,UiVAlign.Top);Ui.SetTextAlign(dialogueRole,heading,UiVAlign.Top);
		void Rect(Entity entity,Vector4 r)=>Place(entity,Vector2.Zero,r.X,r.Y,r.Z,r.W);
		Rect(dialogueVignette,layout.Vignette);Rect(dialogueVignetteRadial,layout.Vignette);
		Rect(dialoguePanel,layout.Panel);Rect(dialoguePortraitFrame,HudTheme.OctagonFill(layout.Frame));Rect(dialoguePortraitBackdrop,HudTheme.OctagonFill(layout.Portrait));Rect(dialoguePortrait,HudTheme.OctagonFill(layout.Portrait));
		Rect(dialogueTitle,layout.Title);Rect(dialogueRole,layout.Role);Rect(dialogueStory,layout.Story);
		Rect(dialoguePrevious,layout.Previous);Rect(dialogueNext,layout.Next);Rect(dialoguePageLabel,layout.Page);Rect(dialogueDivider,layout.Divider);Rect(dialogueHint,layout.Hint);Rect(dialogueFooter,layout.Footer);
		Rect(dialogueText,layout.Body);Rect(dialogueAction,layout.Action);Rect(dialogueAbout,layout.About);Rect(dialogueClose,layout.Close);
		Vector4 chat=layout.ChatLine;Rect(dialogueChatBack,chat);Rect(dialogueChatBar,new(chat.X,chat.Y,MathF.Min(2,chat.Z),chat.W));Rect(dialogueChatText,new(chat.X+10,chat.Y,MathF.Max(0,chat.Z-20),chat.W));
		DialogueActionX=(layout.Action.X+layout.Action.Z/2)*HudScale;DialogueActionY=(layout.Action.Y+layout.Action.W/2)*HudScale;
		DialogueAboutX=(layout.About.X+layout.About.Z/2)*HudScale;DialogueAboutY=(layout.About.Y+layout.About.W/2)*HudScale;
		DialogueCloseX=(layout.Close.X+layout.Close.Z/2)*HudScale;DialogueCloseY=(layout.Close.Y+layout.Close.W/2)*HudScale;
		DialoguePreviousX=(layout.Previous.X+layout.Previous.Z/2)*HudScale;DialoguePreviousY=(layout.Previous.Y+layout.Previous.W/2)*HudScale;
		DialogueNextX=(layout.Next.X+layout.Next.Z/2)*HudScale;DialogueNextY=(layout.Next.Y+layout.Next.W/2)*HudScale;
		return true;
	}
	private void CloseDialogue()
	{
		if(sequence>0)dialogueRevision=Math.Max(dialogueRevision,(ulong)sequence);
		DialogueOpen=false;storyPending=0;if(dialogueCanvas.IsValid){dialogueCanvas.SetActive(false);dialogueBackdrop.SetActive(false);}if(canvas.IsValid)canvas.SetActive(!AppearanceOpen);Ui.ClearFocus();
	}
	// Only the tiny tier hides the HUD behind a conversation; elsewhere the HUD stays up beside the slab
	private bool DialogueCoversHud=>DialogueOpen && StoryPanelLayout.DialogueCoversHud(HudWidth,HudHeight);
	// Boards that take the screen or would cover the slab close the conversation when they open; the docked desktop bag stays
	private bool DialogueDisplaced=>SkillsOpen || JournalOpen || GearOpen || AppearanceOpen || SuppliesOpen || RecipeOpen || SessionOpen || MapExpanded || PartyRosterOpen || CompactHud && BackpackOpen;
	private bool PointerOnDialogue()=>DialogueOpen && (dialogueLayout.CoversHud || Contains(dialogueLayout.Panel,HudPointer) || Contains(dialogueLayout.Frame,HudPointer));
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
				ResetWardrobe();SetMapExpanded(false);SessionOpen=false;CloseContext();CancelInventoryGesture();SelectedItem="";CameraDragging=false;
				// The boards that would cover the slab close as it opens; the HUD and the docked bag stay
				if(SkillsOpen || JournalOpen || RecipeOpen)SetSkillsOpen(false);PartyRosterOpen=false;if(CompactHud)BackpackOpen=false;
				DialogueOpen=true;Ui.ClearFocus();
			}
		}
	}
	private void UpdateDialogue(float deltaTime)
	{
		if(!dialogueCanvas.IsValid)return;
		if(!Connected && DialogueOpen)CloseDialogue();
		if(DialogueOpen && DialogueDisplaced){if(storyPending>0)SendCommand("stop");CloseDialogue();}
		dialogueCanvas.SetActive(DialogueOpen);dialogueBackdrop.SetActive(DialogueOpen);UpdateDialoguePortrait();if(!DialogueOpen)return;
		DialogueSpeaker=ResidentName(DialogueTarget);DialogueBody=ItemText(dialogueAboutPlace ? ResidentDescription(DialogueTarget) : conversationText);
		LocalStoryDefinition? story=ConversationStory();DialogueAction="Open journal";
		if(story!=null)
		{
			string state=StoryState(story);var step=LocalStoryRules.Step(story,state);
			DialogueAction=state.Length==0 ? "Offer help" : step!.Items.Count>0 ? "Hand over supplies" : "Continue";
			if(!dialogueAboutPlace)
			{
				string prompt=ItemText(state.Length==0 ? story.Intro : step!.Text);if(!DialogueBody.Contains(prompt,StringComparison.Ordinal))DialogueBody+="\n\n"+prompt;
				if(step!=null && step.Items.Count>0)foreach(var item in step.Items)DialogueBody+="\n"+ItemIcon(item.Key)+": "+(inventory.TryGetValue(item.Key,out int amount) ? Math.Min(amount,item.Value) : 0)+" / "+item.Value;
			}
		}
		dialogueStoryTitle=story?.Title ?? "";if(!LayoutStoriesHud())return;
		Ui.SetText(dialogueTitle,dialogueDisplayTitle);Ui.SetText(dialogueRole,dialogueDisplayRole);Ui.SetText(dialogueStory,dialogueDisplayStory);dialogueStory.SetActive(dialogueStoryTitle.Length>0);
		Ui.SetText(dialogueText,DialoguePageText);
		bool paged=DialoguePageCount>1;SetHudActive(dialoguePrevious,paged);SetHudActive(dialogueNext,paged);dialoguePageLabel.SetActive(paged);
		dialogueHint.SetActive(dialogueLayout.Hint.Z>0);dialogueFooter.SetActive(dialogueLayout.Footer.Z>0);
		SetHudInteractable(dialoguePrevious,dialoguePage>0);SetHudInteractable(dialogueNext,dialoguePage+1<DialoguePageCount);
		Ui.SetText(dialoguePageLabel,DialoguePage+" / "+DialoguePageCount);
		if(hudSkins.TryGetValue(dialogueAbout,out HudSkin? aboutSkin))Ui.SetText(aboutSkin.Label,dialogueAboutPlace ? "Back to story" : "About this place");
		SetHudInteractable(dialogueAction,storyPending<=0 && Connected);
		if(hudSkins.TryGetValue(dialogueAction,out HudSkin? skin))Ui.SetText(skin.Label,storyPending>0 ? "Approaching..." : DialogueAction);StylePrimary(dialogueAction);
		UpdateDialogueChatLine();
	}
	// Implemented beside the social log (OathmereDialogueChat.cs); harnesses without chat compile the call away
	partial void UpdateDialogueChatLine();
	// Live resident portrait (OathmereDialoguePortrait.cs); harnesses without cameras compile the call away
	partial void UpdateDialoguePortrait();
	private bool HandleDialogueInput()
	{
		if(!DialogueOpen)return false;
		// Number keys reply as the rows do unless a text box is taking them; chat capture already skips this handler in Update
		bool typing=HudShortcuts.Typing(false,Ui.IsEditing(nameBox),false);
		int reply=DialogueUiLogic.Reply(Input.IsKeyPressed(Key.Num1) || Input.IsKeyPressed(Key.Keypad1),Input.IsKeyPressed(Key.Num2) || Input.IsKeyPressed(Key.Keypad2),Input.IsKeyPressed(Key.Num3) || Input.IsKeyPressed(Key.Keypad3),typing);
		if(Input.IsKeyPressed(Key.Escape) || Ui.WasActivated(dialogueClose) || reply==DialogueUiLogic.Goodbye)
		{
			if(storyPending>0)SendCommand("stop");
			CloseDialogue();return true;
		}
		if(Ui.WasActivated(dialogueAbout) || reply==DialogueUiLogic.About){dialogueAboutPlace=!dialogueAboutPlace;dialoguePage=0;return true;}
		if(Ui.WasActivated(dialoguePrevious)){dialoguePage=Math.Max(0,dialoguePage-1);return true;}
		if(Ui.WasActivated(dialogueNext)){dialoguePage=Math.Min(DialoguePageCount-1,dialoguePage+1);return true;}
		// A pending or offline action ignores its key exactly as its disabled row ignores clicks
		if(Ui.WasActivated(dialogueAction) || reply==DialogueUiLogic.Action && storyPending<=0 && Connected)
		{
			if(storyPending>0)return true;
			var story=ConversationStory();
			if(story==null){CloseDialogue();SetSkillsOpen(false);JournalOpen=true;return true;}
			if(!Connected || connection==null)return true;
			CommandSequence=sequence+1;
			if(!connection.Send(LocalStoryRules.Command(++sequence,story.Id,StoryState(story)))){LoseConnection("Story action send failed");return true;}
			TrackedStory=story.Id;JournalSelection=localStories.IndexOf(story)+1;storyPending=4;return true;
		}
		if(reply!=DialogueUiLogic.None)return true;
		// The slab owns presses on itself; elsewhere the HUD beside it keeps working (world clicks stay blocked while it is open)
		return PointerOnDialogue();
	}
	private JourneyGoal? TrackedLocalJourney()
	{
		var story=localStories.Find(s=>s.Id==TrackedStory);if(story==null || StoryState(story)=="complete")return null;
		string state=StoryState(story),instruction="Speak with "+ResidentName(LocalStoryRules.Target(story,state));
		if(state.Length>0)
		{
			var step=LocalStoryRules.Step(story,state)!;List<string> progress=new();
			foreach(var item in step.Items)progress.Add(ItemIcon(item.Key)+" "+(inventory.TryGetValue(item.Key,out int amount) ? Math.Min(amount,item.Value) : 0)+"/"+item.Value);
			if(progress.Count>0)instruction=string.Join(", ",progress)+". Bring to "+ResidentName(step.Resident)+".";
		}
		return new(story.Title,instruction,"resident:"+LocalStoryRules.Target(story,state),"coin");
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
