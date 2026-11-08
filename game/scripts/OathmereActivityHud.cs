using System;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	public bool RunEnabled,Running;
	public int RunEnergy=100,ActionTarget,ActionProgressTicks,ActionTotalTicks;
	public string ActionPhase="idle",ActionName="",ActivityFeedback="",EarnedFeedback="";
	public float ActivityProgress,RunToggleX,RunToggleY,ActivityX,ActivityY,ActivityWidth,ActivityHeight;
	private Entity activityPanel,activityIcon,activityTitle,activityDetail,activityTrack,activityFill,activityReceipt,runToggle,runEnergyText;
	private bool activityHudReady;
	private readonly ActivityReceiptTracker activityReceipts=new();
	private readonly VillageNotice receiptNotice=new();
	private void BuildActivityHud()
	{
		activityPanel=FramedPanel(Vector2.Zero,0,0,1,1);activityIcon=ItemImage(canvas);
		activityTitle=TextElement(Vector2.Zero,0,0,1,1,"",11,Gold);activityDetail=TextElement(Vector2.Zero,0,0,1,1,"",10,Cream);
		activityTrack=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(activityTrack,HudTheme.Inset);
		activityFill=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(activityFill,HudTheme.Health);
		activityReceipt=TextElement(Vector2.Zero,0,0,1,1,"",9,Gold);
		runToggle=Button("Run",Vector2.Zero,0,0,1,1);runEnergyText=TextElement(Vector2.Zero,0,0,1,1,"",9,Cream);
		activityHudReady=true;LayoutActivityHud();
	}
	private void LayoutActivityHud()
	{
		if(!activityHudReady) return;ActivityLayout layout=ActivityUiLogic.Calculate(HudLayout.Calculate(HudWidth,HudHeight));
		void Rect(Entity entity,Vector4 rect)=>Place(entity,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);
		Rect(activityPanel,layout.Panel);Rect(activityIcon,layout.Icon);Rect(activityTitle,layout.Title);Rect(activityDetail,layout.Detail);Rect(activityTrack,layout.Progress);Rect(activityReceipt,layout.Receipt);Rect(runToggle,layout.Run);Rect(runEnergyText,layout.Energy);
		ActivityX=layout.Panel.X;ActivityY=layout.Panel.Y;ActivityWidth=layout.Panel.Z;ActivityHeight=layout.Panel.W;
		RunToggleX=layout.Run.X+layout.Run.Z/2;RunToggleY=layout.Run.Y+layout.Run.W/2;
		Ui.SetFontSize(activityTitle,HudHeight<400 ? 9 : 11);Ui.SetFontSize(activityDetail,HudHeight<400 ? 9 : 10);Ui.SetFontSize(activityReceipt,HudHeight<400 ? 8 : 9);
	}
	private bool ActivityContainsPointer()=>activityHudReady && Contains(ActivityUiLogic.Calculate(HudLayout.Calculate(HudWidth,HudHeight)).Panel,Input.MousePosition);
	private bool HandleActivityInput()
	{
		if(!activityHudReady || ContextOpen || inventoryGesture.Active) return false;
		if(Ui.WasActivated(runToggle)) {SendRunCommand(!RunEnabled);return true;}
		return ActivityContainsPointer() && (Input.IsMousePressed(MouseButton.Left) || Input.IsMouseReleased(MouseButton.Left));
	}
	private void SendRunCommand(bool enabled)
	{
		if(!Connected || connection==null) return;CommandSequence=++sequence;
		if(!connection.Send(ActivityUiLogic.RunPacket(sequence,enabled))) LoseConnection("Send failed: "+connection.LastError);
	}
	private void TickActivityHud(float deltaTime)=>receiptNotice.Tick(deltaTime);
	private void ReadActivitySnapshot(JsonElement root)
	{
		if(root.TryGetProperty("movement",out JsonElement movement)) {RunEnabled=movement.GetProperty("runEnabled").GetBoolean();RunEnergy=Integer(movement,"energy");Running=movement.GetProperty("running").GetBoolean();}
		else {RunEnabled=Running=false;RunEnergy=100;}
		if(root.TryGetProperty("action",out JsonElement action)) {ActionTarget=Integer(action,"target");ActionName=Text(action,"name");ActionPhase=Text(action,"phase");ActionProgressTicks=Integer(action,"progressTicks");ActionTotalTicks=Integer(action,"totalTicks");}
		else {ActionTarget=ActionProgressTicks=ActionTotalTicks=0;ActionName="";ActionPhase="idle";}
		string receipt=activityReceipts.Observe(inventory,skillXp);if(receipt.Length>0) receiptNotice.Show(receipt);
	}
	private void ResetActivityHud()
	{
		RunEnabled=Running=false;RunEnergy=100;ActionTarget=ActionProgressTicks=ActionTotalTicks=0;ActionPhase="idle";ActionName=ActivityFeedback=EarnedFeedback="";ActivityProgress=0;activityReceipts.Reset();receiptNotice.Clear();
	}
	private void UpdateActivityHud()
	{
		if(!activityHudReady) return;LayoutActivityHud();
		ActivityLayout layout=ActivityUiLogic.Calculate(HudLayout.Calculate(HudWidth,HudHeight));
		ActivityProgress=Connected ? ActivityUiLogic.Progress(ActionPhase,ActionProgressTicks,ActionTotalTicks) : 0;
		bool active=Connected && ActionPhase=="active" && ActionTotalTicks>0 && CurrentAction is "gather" or "work" or "interact";activityTrack.SetActive(active);activityFill.SetActive(active);
		Place(activityFill,Vector2.Zero,layout.Progress.X,layout.Progress.Y,layout.Progress.Z*ActivityProgress,layout.Progress.W);
		string heading=Connected ? ActivityUiLogic.Heading(ActionPhase,CurrentAction,ActionName,ActionTarget) : AutoReconnectPending ? "RECONNECTING" : "OFFLINE",detail=!Connected ? AutoReconnectPending ? "Retrying the village..." : "Reconnect to explore" : ActionPhase=="idle" ? "Choose a world activity" : ActivityUiLogic.Detail(ActionName,ActionTarget,CurrentAction);
		if(LevelUpFeedback.Length>0)
		{
			heading="LEVEL UP";detail=LevelUpFeedback.Replace("Level up! ","");if(detail.Length>48) {int split=detail.IndexOf(" / ",StringComparison.Ordinal);detail=(split>=0 ? detail[..split] : "New skill level")+" / See Skills";}
		}
		Ui.SetText(activityTitle,heading);Ui.SetText(activityDetail,detail);ActivityFeedback=heading+" / "+detail;
		SetIcon(activityIcon,ActivityUiLogic.IconFor(ActionName,ActionTarget));
		EarnedFeedback=receiptNotice.TextFor("");Ui.SetText(activityReceipt,EarnedFeedback.Replace("Woodcutting","Wood").Replace("Smithing","Smith").Replace("Mining","Mine").Replace("copper bar","bar"));
		Ui.SetText(runEnergyText,$"Energy {RunEnergy}%\n"+(Connected ? ActivityUiLogic.MovementText(RunEnabled,RunEnergy,Running) : "Walking"));
		Ui.SetTextColor(runEnergyText,RunEnabled && RunEnergy<5 ? HudTheme.Error : Cream);StyleTab(runToggle,RunEnabled);
	}
}
