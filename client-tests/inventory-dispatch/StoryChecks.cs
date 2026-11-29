using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	private readonly Dictionary<int,Actor> residents=new();
	private int Logs,Ore,CopperBars,CopperSwords,ContractsCompleted;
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
		Ui.Activated=dialogueAction.Id;Check(HandleDialogueInput(),"actual offer button owns the input");Ui.Activated=null;
		Check(sequence==11 && connection.Sent.Count==1 && localStoryStates.Count==0,"offer sends once without predicting story progress");
		using(var packet=JsonDocument.Parse(connection.Sent[0]))
		{
			var root=packet.RootElement;Check(root.EnumerateObject().Count()==5 && root.GetProperty("type").GetString()=="story" && root.GetProperty("seq").GetInt32()==11 && root.GetProperty("story").GetString()=="hearth" && root.GetProperty("step").GetString()=="","actual offer uses the server's expected-state command contract");
		}
		Ui.Activated=dialogueClose.Id;Check(HandleDialogueInput() && !DialogueOpen,"Goodbye closes while the offer acknowledgement is in flight");Ui.Activated=null;
		Snapshot(11,"bring_logs");Check(!DialogueOpen && localStoryStates["hearth"]=="bring_logs","late acknowledgement updates authority without reopening dismissed dialogue");
		Snapshot(11,"bring_logs");Check(!DialogueOpen,"repeated acknowledgement stays dismissed");
		sequence=12;Snapshot(12,"bring_logs");Check(DialogueOpen,"a new deliberate Talk can reopen after dismissal");
		Input.Escape=true;HandleDialogueInput();Input.Escape=false;Snapshot(12,"bring_logs");Check(!DialogueOpen,"Escape also suppresses the current conversation revision");
		ResetStories();sequence=0;Snapshot(1);Check(DialogueOpen,"a new connection can receive low conversation revisions after reset");CloseDialogue();

		void ClearModals(){DialogueOpen=AppearanceOpen=SuppliesOpen=MapExpanded=SessionOpen=ContextOpen=false;}
		var modals=new Action[]{()=>DialogueOpen=true,()=>AppearanceOpen=true,()=>SuppliesOpen=true,()=>MapExpanded=true,()=>SessionOpen=true,()=>ContextOpen=true};
		foreach(Action modal in modals)
		{
			ClearModals();JournalOpen=true;JournalSelection=1;modal();int mapCalls=storyMapOpenCalls;
			Ui.Activated=journalNext.Id;UpdateJourneyHud();Check(JournalSelection==1,"a higher-priority modal suppresses journal Next activation");
			Check(!Entity.Visibility[journalPage.Id] && !Entity.Visibility[journalPrevious.Id] && !Entity.Visibility[journalNext.Id] && !Entity.Visibility[journeyTitle.Id],"journal labels and paging controls stay hidden beneath a higher-priority modal");
			Ui.Activated=journalPrevious.Id;UpdateJourneyHud();Check(JournalSelection==1,"a higher-priority modal suppresses journal Previous activation");
			TrackedStory="";Ui.Activated=journeyTrack.Id;UpdateJourneyHud();Check(storyMapOpenCalls==mapCalls && TrackedStory=="","a higher-priority modal suppresses journal Track activation");
		}
		ClearModals();JournalOpen=true;JournalSelection=0;
		Ui.Activated=journalNext.Id;UpdateJourneyHud();Check(JournalSelection==1,"journal paging remains usable with no modal");
		int sent=connection.Sent.Count,opened=storyMapOpenCalls;Ui.Activated=journeyTrack.Id;UpdateJourneyHud();
		Check(TrackedStory=="hearth" && storyMapOpenCalls==opened+1 && storyMapDestination==new Vector2(4,2),"unblocked Track selects the actual story and current resident position");
		ClearModals();residents[102].Target=new(7,0,5);Ui.Activated=journeyTrack.Id;UpdateJourneyHud();Ui.Activated=null;
		Check(storyMapDestination==new Vector2(7,5) && connection.Sent.Count==sent,"tracking a moving resident refreshes the preview without world commands");
		Console.WriteLine("Actual story acknowledgement/dismissal and journal modal dispatch checks passed.");
	}
}
