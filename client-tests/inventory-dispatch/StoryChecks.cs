using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	private readonly Dictionary<int,Actor> residents=new();
	private int Logs,Ore,CopperBars,CopperSwords;
	private sealed class MapLocation {public int Target;public Vector2 Position;}
	private readonly List<MapLocation> mapLocations=new();
	private WorldMapView? atlasView;
	private string MapSelectionName="",MapInspection="";
	private int storyMapOpenCalls;
	private Vector2 storyMapDestination;
	private Vector2 MapPlayer()=>Vector2.Zero;
	private void SetMapExpanded(bool expanded){MapExpanded=expanded;if(expanded)storyMapOpenCalls++;}
	private void SelectMapDestination(Vector2 point)=>storyMapDestination=point;

	public void CheckStoryAcknowledgementsAndJournalModals()
	{
		static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
		static string Words(string text)=>string.Join(" ",text.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries));
		Input.Left=Input.Right=Input.K=Input.J=Input.Held=Input.Released=Input.Escape=false;Ui.Activated=null;Ui.Editing=false;
		Connected=itemHudReady=true;connection=new();HudWidth=640;HudHeight=360;canvas=Ui.CreateCanvas();
		BuildItemHud();BuildWardrobeHud();BuildStoriesHud();
		residents[102]=new(){Name="Mara",Target=new(4,0,2)};
		localStories.Add(new("hearth","A warm hearth",102,"Will you help?",7,25,"woodcutting",
			new[]{new LocalStoryStep("bring_logs",102,"Bring two logs.",new Dictionary<string,int>{{"log",2}})}));
		void Snapshot(ulong revision,string? step=null)
		{
			var states=step==null ? Array.Empty<Dictionary<string,string>>() : new[]{new Dictionary<string,string>{{"id","hearth"},{"step",step}}};
			using var document=JsonDocument.Parse(JsonSerializer.Serialize(new{localStories=states,conversation=new{target=102,revision,text="Mara speaks about the hearth."}}));
			ReadStorySnapshot(document.RootElement);
		}
		sequence=10;Snapshot(10);Check(DialogueOpen && dialogueRevision==10,"a fresh Talk revision opens the actual dialogue");
		residentRoles[102]="innkeeper";residentDescriptions[102]="The inn welcomes travellers.";
		UpdateDialogue(0);Check(DialogueAction=="Offer help" && dialogueStoryTitle=="A warm hearth" && DialoguePageCount==1,"actual dialogue separates story metadata from its short primary action");
		string originalConversation=conversationText;
		conversationText=string.Concat(Enumerable.Repeat("The carrier is waiting by the road. ",58));UpdateDialogue(0);
		string entireBody=DialogueBody;int pages=DialoguePageCount;Check(pages>1 && Words(string.Join('\n',dialoguePages))==Words(entireBody),"actual measured long conversation preserves every word in order through local pages");
		DialogueType type=StoryPanelLayout.DialogueText(HudWidth,HudHeight);
		Check(Ui.FontSizes[dialogueText.Id]==type.BodySize && Ui.LineHeights[dialogueText.Id]==type.BodyLine && type.BodySize==14 && type.BodyLine==19,"small dialogue binds readable measured body size and line advance");
		// Ember dialogue: the fonts and tracking that draw are the ones that measured, the role is tracked upper case, rows take the tier's size
		Check(Ui.Fonts[dialogueTitle.Id]==HudTheme.HeadingFont && Ui.Spacings[dialogueTitle.Id]==0 && Ui.FontSizes[dialogueTitle.Id]==type.NameSize,"speaker name measures in the untracked heading face it draws in, as the mockup");
		Check(Ui.Fonts[dialogueRole.Id]==HudTheme.BoldFont && MathF.Abs(Ui.Spacings[dialogueRole.Id]-type.RoleSize*HudTheme.TownTracking)<.001f && Ui.TextValues[dialogueRole.Id]=="INNKEEPER","role line is the tracked Bold upper-case style");
		Check(Ui.Fonts[dialogueStory.Id]==HudTheme.SemiBoldFont && Ui.TextValues[dialogueStory.Id]=="A warm hearth","story title keeps its own line");
		Check(DialogueRowStyles[dialogueAction.Id]==(type.RowSize,false,"1",type.Badge) && DialogueRowStyles[dialogueAbout.Id]==(type.RowSize,false,"2",type.Badge) && DialogueRowStyles[dialogueClose.Id]==(type.RowSize,true,"3",type.Badge),"the three real actions take numbered response rows in the game's order, Goodbye quiet");
		Check(Ui.TextValues[dialogueFooter.Id]=="Esc to leave" && Ui.RunColors[dialogueFooter.Id].Single()==new TextColorRun(0,3,HudTheme.Muted),"footer right keeps the Esc hint, its key brighter");
		Check(Ui.TextValues[dialogueHint.Id]=="Press 1-3 or click to reply" && Ui.RunColors[dialogueHint.Id].Single()==new TextColorRun(6,3,HudTheme.Muted),"footer left names the real 1-3 keys in a glyph the baked font carries");
		Check(Ui.Textures[dialoguePortrait.Id]==DialoguePortraitBust && Ui.Shapes[dialoguePortrait.Id]==UiImageShape.Polygon && !DialoguePortraitLive,"the portrait shows the octagon-clipped generic bust until a live render arrives");
		Check(Ui.Outlines[dialogueTitle.Id]==(type.NameSize/48,HudTheme.TextBright),"the speaker name takes the mockup's synthetic bold as a same-colour outline");
		Entity portraitCamera=new(900);SetDialoguePortraitCamera(portraitCamera);
		Check(Ui.ImageCameras[dialoguePortrait.Id]==portraitCamera && DialoguePortraitLive && Ui.Textures[dialoguePortrait.Id]==DialoguePortraitBust && DialoguePortraitRect==dialogueLayout.Portrait,"a live camera feeds the portrait over the bust it falls back to");
		SetDialoguePortraitCamera(default);Check(!Ui.ImageCameras[dialoguePortrait.Id].IsValid && !DialoguePortraitLive,"clearing the live camera restores the bust");
		// The HUD stays up beside the conversation at this small tier; only the tiny tier hides it
		UpdateWardrobeHud();Check(canvas.ActiveInHierarchy && !DialogueCoversHud,"the HUD canvas stays visible during a conversation");
		for(int page=1;page<pages;page++)
		{
			Ui.Activated=dialogueNext.Id;HandleDialogueInput();Ui.Activated=null;UpdateDialogue(0);
			Check(DialoguePage==page+1 && DialoguePageText==dialoguePages[page],"Next advances the actual modal text page");
		}
		Ui.Activated=dialoguePrevious.Id;HandleDialogueInput();Ui.Activated=null;UpdateDialogue(0);Check(DialoguePage==pages-1,"Previous returns to the preceding text page");
		Ui.Activated=dialogueAbout.Id;HandleDialogueInput();Ui.Activated=null;UpdateDialogue(0);
		Check(DialogueBody==residentDescriptions[102] && DialoguePage==1,"About this place shows authored resident prose from its first page");
		Ui.Activated=dialogueAbout.Id;HandleDialogueInput();Ui.Activated=null;UpdateDialogue(0);
		Check(DialogueBody==entireBody && DialoguePage==1 && sequence==10 && connection.Sent.Count==0,"Back to story restores the complete text without issuing a world command");
		// Number keys: 2 toggles About (keypad too); digits typed into chat never answer
		Input.PressedKeys.Add(Key.Num2);Check(HandleDialogueInput() && dialogueAboutPlace,"2 opens About this place");Input.PressedKeys.Clear();
		Input.PressedKeys.Add(Key.Keypad2);HandleDialogueInput();Input.PressedKeys.Clear();Check(!dialogueAboutPlace,"keypad 2 returns to the story");
		Ui.Editing=true;Input.PressedKeys.Add(Key.Num3);HandleDialogueInput();Input.PressedKeys.Clear();Ui.Editing=false;Check(DialogueOpen,"digits typed into a text box never answer");
		// The slab owns the pointer over itself and its portrait; elsewhere the visible HUD's handlers keep running
		Vector4 slab=dialogueLayout.Panel;Input.MousePosition=HudScreen(new Vector2(slab.X+slab.Z/2,slab.Y+slab.W/2));Check(HandleDialogueInput(),"the slab owns presses on itself");
		Input.MousePosition=HudScreen(new Vector2(HudWidth-4,4));Check(!HandleDialogueInput() && DialogueOpen,"off the slab the HUD keeps its input and the conversation stays");
		conversationText=originalConversation;UpdateDialogue(0);

		Ui.Activated=dialogueAction.Id;Check(HandleDialogueInput(),"actual offer button owns the input");Ui.Activated=null;
		Check(sequence==11 && connection.Sent.Count==1 && localStoryStates.Count==0,"offer sends once without predicting story progress");
		Input.PressedKeys.Add(Key.Num1);HandleDialogueInput();Input.PressedKeys.Clear();Check(connection.Sent.Count==1 && storyPending>0,"a pending action ignores its 1 key");
		using(var packet=JsonDocument.Parse(connection.Sent[0]))
		{
			var root=packet.RootElement;Check(root.EnumerateObject().Count()==5 && root.GetProperty("type").GetString()=="story" && root.GetProperty("seq").GetInt32()==11 && root.GetProperty("story").GetString()=="hearth" && root.GetProperty("step").GetString()=="","actual offer uses the server's expected-state command contract");
		}
		Ui.Activated=dialogueClose.Id;Check(HandleDialogueInput() && !DialogueOpen,"Goodbye closes while the offer acknowledgement is in flight");Ui.Activated=null;
		Snapshot(11,"bring_logs");Check(!DialogueOpen && localStoryStates["hearth"]=="bring_logs","late acknowledgement updates authority without reopening dismissed dialogue");
		Snapshot(11,"bring_logs");Check(!DialogueOpen,"repeated acknowledgement stays dismissed");
		sequence=12;Snapshot(12,"bring_logs");Check(DialogueOpen,"a new deliberate Talk can reopen after dismissal");
		Input.Escape=true;HandleDialogueInput();Input.Escape=false;Snapshot(12,"bring_logs");Check(!DialogueOpen,"Escape also suppresses the current conversation revision");
		ResetStories();sequence=0;Snapshot(1);Check(DialogueOpen,"a new connection can receive low conversation revisions after reset");
		Input.PressedKeys.Add(Key.Num3);HandleDialogueInput();Input.PressedKeys.Clear();Snapshot(1);Check(!DialogueOpen,"3 says Goodbye and suppresses the current revision");
		sequence=2;Snapshot(2);SkillsOpen=true;UpdateDialogue(0);Check(!DialogueOpen,"opening a board beside the conversation closes it");SkillsOpen=false;
		sequence=3;Snapshot(3);Check(DialogueOpen,"a fresh Talk opens the conversation");Input.PressedKeys.Add(Key.Num1);HandleDialogueInput();Input.PressedKeys.Clear();
		Check(sequence==4 && connection.Sent.Count==2 && storyPending>0,"1 sends the story action as its row does");CloseDialogue();

		void ClearModals(){DialogueOpen=AppearanceOpen=SuppliesOpen=MapExpanded=SessionOpen=ContextOpen=false;}
		var modals=new Action[]{()=>DialogueOpen=true,()=>AppearanceOpen=true,()=>SuppliesOpen=true,()=>MapExpanded=true,()=>SessionOpen=true,()=>ContextOpen=true};
		foreach(Action modal in modals)
		{
			ClearModals();JournalOpen=true;JournalSelection=1;modal();int mapCalls=storyMapOpenCalls;
			Ui.Activated=journalNext.Id;UpdateJourneyHud();Check(JournalSelection==1,"a higher-priority modal suppresses journal Next activation");
			Check(!Entity.Visibility[journalPage.Id] && !Entity.Visibility[journalPrevious.Id] && !Entity.Visibility[journalNext.Id] && !Entity.Visibility[journalBodyPrevious.Id] && !Entity.Visibility[journalBodyNext.Id] && !Entity.Visibility[journeyTitle.Id],"journal labels and both paging controls stay hidden beneath a higher-priority modal");
			Ui.Activated=journalPrevious.Id;UpdateJourneyHud();Check(JournalSelection==1,"a higher-priority modal suppresses journal Previous activation");
			TrackedStory="";Ui.Activated=journeyTrack.Id;UpdateJourneyHud();Check(storyMapOpenCalls==mapCalls && TrackedStory=="","a higher-priority modal suppresses journal Track activation");
		}
		ClearModals();JournalOpen=true;JournalSelection=0;
		Ui.Activated=journalNext.Id;UpdateJourneyHud();Check(JournalSelection==1,"journal paging remains usable with no modal");
		int sent=connection.Sent.Count,opened=storyMapOpenCalls;Ui.Activated=journeyTrack.Id;UpdateJourneyHud();
		Check(TrackedStory=="hearth" && storyMapOpenCalls==opened+1 && storyMapDestination==new Vector2(4,2),"unblocked Track selects the actual story and current resident position");
		ClearModals();residents[102].Target=new(7,0,5);Ui.Activated=journeyTrack.Id;UpdateJourneyHud();Ui.Activated=null;
		Check(storyMapDestination==new Vector2(7,5) && connection.Sent.Count==sent,"tracking a moving resident refreshes the preview without world commands");
		ClearModals();JournalOpen=true;JournalSelection=1;localStoryStates["hearth"]="bring_logs";inventory["log"]=1;
		string narrative=string.Join(" ",Enumerable.Repeat("Mara remembers the old road and asks for timber to restore the hearth.",35));
		string longIntro=string.Join(" ",Enumerable.Repeat("Mara tells the whole long story of the winter flood.",8));
		localStories[0]=localStories[0] with {Intro=longIntro,Steps=new[]{new LocalStoryStep("bring_logs",102,narrative,new Dictionary<string,int>{{"log",2}})}};
		UpdateJourneyHud();Check(JournalBodyPageCount>1 && JournalBodyPage==1,"actual long local story opens a bounded first Journal page");
		// The supply counts and the receiver are chips and the card title; the paged text is the authored narrative
		string expectedLocal=narrative;
		Check(Ui.TextValues[journalCardTitle.Id]=="Deliver to Mara" && Ui.TextValues[journalChipHave[0].Id]=="1" && Ui.TextValues[journalChipNeed[0].Id]=="/ 2","local step shows its receiver and have-of-need chip");
		Check(Ui.TextValues[journeyQuest.Id]==localStories[0].Title && Ui.TextValues[journalRewardLabels[0].Id]==localStories[0].Coins+" coins" && Ui.TextValues[journalGiver.Id]=="Given by Mara","local story shows its own title, payout and giver");
		List<string> journalPages=new(){Ui.TextValues[journalBodyText.Id]},quotePages=new(){Ui.TextValues[journalQuote.Id]};
		for(int page=1;page<JournalBodyPageCount;page++)
		{
			Ui.Activated=journalBodyNext.Id;UpdateJourneyHud();Ui.Activated=null;journalPages.Add(Ui.TextValues[journalBodyText.Id]);quotePages.Add(Entity.Visibility[journalQuote.Id] ? Ui.TextValues[journalQuote.Id] : "");
			Check(JournalBodyPage==page+1,"Next advances actual Journal body independently of the selected story");
		}
		Check(Words(string.Join('\n',quotePages))==Words("\""+longIntro+"\"") && !string.Join(' ',quotePages).Contains("..."),"the whole intro quote is shown across the pages, never truncated");
		Check(Words(string.Join('\n',journalPages))==Words(expectedLocal),"full authored local narrative and actual supply counts remain accessible");
		Ui.Activated=journalBodyPrevious.Id;UpdateJourneyHud();Ui.Activated=null;Check(JournalBodyPage==JournalBodyPageCount-1,"Journal Previous returns to its preceding body page");
		Check(TrackedLocalJourney()!.Value.Instruction.Contains(ItemName("log")+" 1/2",StringComparison.Ordinal),"tracked objective exposes current item progress instead of long narrative");
		Check(Ui.FontSizes[journalBodyText.Id]==12 && Ui.LineHeights[journalBodyText.Id]==17,"compact Journal retains body12 and line17");
		JournalSelection=0;JournalObjective="Main story\n"+narrative+"\nFurnace: 2 ore + 1 log per bar.\nReward: 5 coins";UpdateJourneyHud();
		Check(JournalBodyPage==1,"changing selected story resets Journal body to first page");
		journalPages=new(){Ui.TextValues[journalBodyText.Id]};
		for(int page=1;page<JournalBodyPageCount;page++){Ui.Activated=journalBodyNext.Id;UpdateJourneyHud();Ui.Activated=null;journalPages.Add(Ui.TextValues[journalBodyText.Id]);}
		Check(Words(string.Join('\n',journalPages))==Words(MainJourney().Instruction+"\n"+narrative+"\nFurnace: 2 ore + 1 log per bar."),"main Journal retains all actual requirements separately from reward/footer");
		HudWidth=1280;HudHeight=720;UpdateJourneyHud();Check(Ui.FontSizes[journalBodyText.Id]==14 && Ui.LineHeights[journalBodyText.Id]==20,"normal Journal binds measured body14 and line20 after resize");
		HudWidth=640;HudHeight=360;TrackedStory="";AdventureStage=2;inventory["copper_sword"]=1;EquippedWeapon="";BackpackOpen=false;JournalOpen=true;
		Entity trackLabel=new(Ui.NextId++);hudSkins[journeyTrack]=new(){Label=trackLabel};UpdateJourneyHud();
		Check(Ui.TextValues[trackLabel.Id]=="Open backpack","equip objective names its real footer destination");
		Ui.Activated=journeyTrack.Id;UpdateJourneyHud();Ui.Activated=null;
		Check(BackpackOpen && !JournalOpen && !SkillsOpen,"actual equip-objective footer opens compact backpack instead of closing into hidden bag");
		ClearModals();JournalOpen=true;JournalSelection=0;HudWidth=1280;HudHeight=720;UpdateJourneyHud();
		Vector4 row=JournalBoardLayout.Calculate(HudLayout.Calculate(HudWidth,HudHeight)).Row(localStories.Count);
		Input.MousePosition=new(row.X+20,row.Y+20);Input.Left=true;HandleSkillsInput();Input.Left=false;
		Check(JournalSelection==localStories.Count && JournalOpen,"pressing a story row selects it without closing the journal");
		foreach((int w,int h) in new[]{(1280,720),(640,360)})
		{
			HudWidth=w;HudHeight=h;ClearModals();JournalOpen=true;
			for(int s=0;s<=localStories.Count;s++)
			{
				JournalSelection=s;UpdateJourneyHud();string want=s==0 ? QuestTracker.MainStory : localStories[s-1].Title;
				Check(Ui.TextValues[journeyQuest.Id]==want,"the full story title is drawn untruncated at "+w+"x"+h+": "+want);
			}
		}
		HudWidth=1280;HudHeight=720;ClearModals();JournalOpen=true;
		Ui.Activated=journalListClose.Id;HandleSkillsInput();Ui.Activated=null;Check(!JournalOpen,"the list close button closes the journal");
		Console.WriteLine("Actual story acknowledgement/dismissal and journal modal dispatch checks passed.");
	}
}
