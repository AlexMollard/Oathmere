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
	private bool WardenCombatNearby=>Connected && WardenAlive && warden!=null && actors.TryGetValue(PlayerId,out Actor? local) && Vector3.DistanceSquared(local.Entity.Position,warden.Target)<144;
	private bool ActivityExpanded=>!Connected || WardenCombatNearby && WardenAttackPhase!="idle" || ActionPhase is not ("idle" or "") || LevelUpFeedback.Length>0 || receiptNotice.TextFor("").Length>0 || Health>0 && HudLayout.HealthFill(Health,MaxHealth)<=.25f;
	private ActivityLayout CurrentActivityLayout()
	{
		ActivityLayout layout=ActivityUiLogic.Calculate(HudLayout.Calculate(HudWidth,HudHeight),ActivityExpanded);
		float offset=MathF.Min(SocialChatExtraHeight,MathF.Max(0,layout.Panel.Y-8));
		Vector4 AboveChat(Vector4 rect)=>rect.Z>0 && rect.W>0 ? new(rect.X,rect.Y-offset,rect.Z,rect.W) : rect;
		return new(AboveChat(layout.Panel),AboveChat(layout.Run),AboveChat(layout.Energy),AboveChat(layout.Icon),AboveChat(layout.Title),AboveChat(layout.Detail),AboveChat(layout.Progress),AboveChat(layout.Receipt));
	}
	private void BuildActivityHud()
	{
		activityPanel=FramedPanel(Vector2.Zero,0,0,1,1);activityIcon=ItemImage(canvas);
		activityTitle=TextElement(Vector2.Zero,0,0,1,1,"",15,Gold);activityDetail=TextElement(Vector2.Zero,0,0,1,1,"",14,Cream);
		activityTrack=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(activityTrack,HudTheme.Inset);
		activityFill=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(activityFill,HudTheme.Health);
		activityReceipt=TextElement(Vector2.Zero,0,0,1,1,"",9,Gold);
		runToggle=Button("Run",Vector2.Zero,0,0,1,1);runEnergyText=TextElement(Vector2.Zero,0,0,1,1,"",9,Cream);
		activityHudReady=true;LayoutActivityHud();
	}
	private void LayoutActivityHud()
	{
		if(!activityHudReady) return;ActivityLayout layout=CurrentActivityLayout();
		void Rect(Entity entity,Vector4 rect)=>Place(entity,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);
		Rect(activityPanel,layout.Panel);Rect(activityIcon,layout.Icon);Rect(activityTitle,layout.Title);Rect(activityDetail,layout.Detail);Rect(activityTrack,layout.Progress);Rect(activityReceipt,layout.Receipt);Rect(runToggle,layout.Run);Rect(runEnergyText,layout.Energy);
		ActivityX=layout.Panel.X;ActivityY=layout.Panel.Y;ActivityWidth=layout.Panel.Z;ActivityHeight=layout.Panel.W;
		RunToggleX=layout.Run.X+layout.Run.Z/2;RunToggleY=layout.Run.Y+layout.Run.W/2;
		bool compact=HudLayout.Calculate(HudWidth,HudHeight).Compact;
		Ui.SetFontSize(activityTitle,compact ? 11 : 15);Ui.SetFontSize(activityDetail,compact ? 11 : 14);Ui.SetFontSize(activityReceipt,compact ? 11 : 12);Ui.SetFontSize(runEnergyText,compact ? 11 : 12);
	}
	private bool ActivityContainsPointer()=>activityHudReady && Contains(CurrentActivityLayout().Panel,Input.MousePosition);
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
		SetHudActive(activityPanel,!SessionOpen);activityTitle.SetActive(!SessionOpen);activityDetail.SetActive(!SessionOpen);activityReceipt.SetActive(!SessionOpen);runEnergyText.SetActive(!SessionOpen);SetHudActive(runToggle,!SessionOpen);
		if(SessionOpen){activityIcon.SetActive(false);activityTrack.SetActive(false);activityFill.SetActive(false);return;}
		ActivityLayout layout=CurrentActivityLayout();
		ActivityProgress=Connected ? ActivityUiLogic.Progress(ActionPhase,ActionProgressTicks,ActionTotalTicks) : 0;
		bool active=Connected && ActionPhase=="active" && ActionTotalTicks>0 && CurrentAction is "gather" or "work" or "interact";activityTrack.SetActive(active);activityFill.SetActive(active);
		Place(activityFill,Vector2.Zero,layout.Progress.X,layout.Progress.Y,layout.Progress.Z*ActivityProgress,layout.Progress.W);
		string heading=Connected ? ActivityUiLogic.Heading(ActionPhase,CurrentAction,ActionName,ActionTarget) : AutoReconnectPending ? "RECONNECTING" : "OFFLINE",detail=!Connected ? AutoReconnectPending ? "Returning to your saved character..." : "Open Connection to return" : ActionPhase=="idle" ? ActivityUiLogic.MovementText(RunEnabled,RunEnergy,Running) : ActivityUiLogic.Detail(ActionName,ActionTarget,CurrentAction);
		bool danger=Connected && Health>0 && HudLayout.HealthFill(Health,MaxHealth)<=.25f;
		if(Connected && ActionPhase=="idle"){heading="MOVEMENT";}
		if(danger){heading="LOW HEALTH";detail=Bread>0 ? "Eat bread from your bag to heal" : "Buy bread at the village bakery";}
		if(LevelUpFeedback.Length>0 && !danger)
		{
			heading="LEVEL UP";detail=LevelUpFeedback.Replace("Level up! ","");if(detail.Length>48) {int split=detail.IndexOf(" / ",StringComparison.Ordinal);detail=(split>=0 ? detail[..split] : "New skill level")+" / See Skills";}
		}
		bool slam=WardenCombatNearby && WardenAttackPhase=="windup",opening=WardenCombatNearby && WardenAttackPhase=="recovery";
		if(slam)
		{
			heading=WardenLocalThreat ? "MOVE CLEAR" : "MIRE SLAM";
			detail=(WardenLocalThreat ? "Leave the marked circle / " : "Keep clear / ")+WardenAttackRemaining.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+"s";
		}
		else if(opening){heading="WARDEN RECOVERING";detail="An opening - attack now";}
		Ui.SetText(activityTitle,heading);Ui.SetText(activityDetail,detail);ActivityFeedback=heading+" / "+detail;
		Ui.SetTextColor(activityTitle,slam && WardenLocalThreat || danger && !opening ? HudTheme.Error : Gold);
		SetIcon(activityIcon,slam || opening ? "copper_sword" : danger ? "bread" : ActionPhase=="idle" ? "" : ActivityUiLogic.IconFor(ActionName,ActionTarget));
		EarnedFeedback=receiptNotice.TextFor("");Ui.SetText(activityReceipt,EarnedFeedback.Replace("Woodcutting","Wood").Replace("Smithing","Smith").Replace("Mining","Mine").Replace("copper bar","bar"));
		Ui.SetText(runEnergyText,$"Energy {RunEnergy}%");
		Ui.SetTextColor(runEnergyText,RunEnabled && RunEnergy<5 ? HudTheme.Error : Cream);StyleTab(runToggle,RunEnabled);
		if(!ActivityExpanded){activityTitle.SetActive(false);activityDetail.SetActive(false);activityReceipt.SetActive(false);activityIcon.SetActive(false);Ui.SetText(runEnergyText,RunEnergy+"%");}
	}
}
