using System;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	public bool RunEnabled,Running;
	public int RunEnergy=100,ActionTarget,ActionProgressTicks,ActionTotalTicks,ActionRemaining;
	public string ActionPhase="idle",ActionName="",ActivityFeedback="",EarnedFeedback="";
	public float ActivityProgress,RunToggleX,RunToggleY,ActivityX,ActivityY,ActivityWidth,ActivityHeight;
	private Entity activityPanel,activityIcon,activityTitle,activityDetail,activityTrack,activityFill,activityReceipt,runToggle,runEnergyText,activityStop,activityProgressText;
	private bool activityHudReady;
	private readonly ActivityReceiptTracker activityReceipts=new();
	private readonly VillageNotice receiptNotice=new();
	private readonly XpPillTracker xpPill=new();
	private bool WardenCombatNearby=>Connected && WardenAlive && warden!=null && actors.TryGetValue(PlayerId,out Actor? local) && Vector3.DistanceSquared(local.Entity.Position,warden.Target)<144;
	private bool ActivityWorking
	{
		get
		{
			if(ActionPhase is "idle" or "")return false;
			if(CurrentAction is "gather" or "work" or "interact")return true;
			if(ActionPhase!="approaching")return false;
			if(resourcesById.ContainsKey(ActionTarget))return true;
			foreach(Station station in stations)if(station.Id==ActionTarget)return true;
			return fires.ContainsKey(ActionTarget);
		}
	}
	private string ActionYield()
	{
		if(CurrentAction=="gather")return resourcesById.TryGetValue(ActionTarget,out Resource? resource) ? resource.Yield : "";
		if(CurrentAction is "interact" or "work")foreach(StationRecipe recipe in stationRecipeCatalog)if((recipe.Target==ActionTarget || recipe.Target==605 && fires.ContainsKey(ActionTarget)) && recipe.Name==ActionName)return recipe.Picture;
		return "";
	}
	private bool ActivityExpanded=>!Connected || WardenCombatNearby && WardenAttackPhase!="idle" || ActivityWorking || RecoveryFeedback.Length>0 || receiptNotice.TextFor("").Length>0 || Health>0 && HudLayout.HealthFill(Health,MaxHealth)<=.25f;
	private bool ActivityBrief=>!ActivityWorking || !Connected || WardenCombatNearby && WardenAttackPhase!="idle" || RecoveryFeedback.Length>0 || Health>0 && HudLayout.HealthFill(Health,MaxHealth)<=.25f;
	private ActivityLayout CurrentActivityLayout()
	{
		ActivityLayout layout=ActivityUiLogic.Calculate(HudLayout.Calculate(HudWidth,HudHeight),ActivityExpanded,ActivityBrief,StopAvailable);
		float offset=MathF.Min(SocialChatCanvasExtraHeight,MathF.Max(0,layout.Panel.Y-8));
		Vector4 AboveChat(Vector4 rect)=>rect.Z>0 && rect.W>0 ? new(rect.X,rect.Y-offset,rect.Z,rect.W) : rect;
		if(CompactHud || ActivityUiLogic.BottomCentre(HudLayout.Calculate(HudWidth,HudHeight)).Z>0)return layout;
		return new(AboveChat(layout.Panel),layout.Run,layout.Energy,AboveChat(layout.Icon),AboveChat(layout.Title),AboveChat(layout.Detail),AboveChat(layout.Progress),AboveChat(layout.Receipt),AboveChat(layout.Stop),AboveChat(layout.ProgressLabel));
	}
	private void BuildActivityHud()
	{
		activityPanel=FramedPanel(Vector2.Zero,0,0,1,1);activityIcon=ItemImage(canvas);
		activityTitle=TextElement(Vector2.Zero,0,0,1,1,"",15,Gold);Ui.SetFont(activityTitle,HudTheme.BoldFont);activityDetail=TextElement(Vector2.Zero,0,0,1,1,"",14,Cream);
		activityTrack=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(activityTrack,HudTheme.Inset);
		activityFill=Panel(Vector2.Zero,0,0,1,1);StyleProgressBar(activityTrack,activityFill);Ui.SetImageColor(activityFill,HudTheme.Accent);
		activityReceipt=TextElement(Vector2.Zero,0,0,1,1,"",12,Gold);
		activityStop=Button("Stop",Vector2.Zero,0,0,1,1);activityProgressText=TextElement(Vector2.Zero,0,0,1,1,"",12,Cream);
		runToggle=Button("Run",Vector2.Zero,0,0,1,1);runEnergyText=TextElement(Vector2.Zero,0,0,1,1,"",12,Cream);
		activityHudReady=true;LayoutActivityHud();
	}
	private void LayoutActivityHud()
	{
		if(!activityHudReady) return;ActivityLayout layout=CurrentActivityLayout();
		void Rect(Entity entity,Vector4 rect)=>Place(entity,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);
		Rect(activityPanel,layout.Panel);Rect(activityIcon,layout.Icon);Rect(activityTitle,layout.Title);Rect(activityDetail,layout.Detail);Rect(activityTrack,layout.Progress);Rect(activityReceipt,layout.Receipt);Rect(runToggle,layout.Run);Rect(runEnergyText,layout.Energy);Rect(activityStop,ActivityStopRect);Rect(activityProgressText,layout.ProgressLabel);
		// The one writer of StopActionX/Y: whichever Stop this tier shows.
		Vector4 stop=HudLayout.Calculate(HudWidth,HudHeight).HasRibbon ? ActivityStopRect : HudLayout.Calculate(HudWidth,HudHeight).Control(3);
		StopActionX=(stop.X+stop.Z/2)*HudScale;StopActionY=(stop.Y+stop.W/2)*HudScale;
		if(hudSkins.TryGetValue(activityStop,out HudSkin? stopSkin))Ui.SetFontSize(stopSkin.Label,13);
		ActivityX=(layout.Panel.X)*HudScale;ActivityY=(layout.Panel.Y)*HudScale;ActivityWidth=(layout.Panel.Z)*HudScale;ActivityHeight=(layout.Panel.W)*HudScale;
		RunToggleX=(layout.Run.X+layout.Run.Z/2)*HudScale;RunToggleY=(layout.Run.Y+layout.Run.W/2)*HudScale;
		bool compact=HudLayout.Calculate(HudWidth,HudHeight).Compact;
		Ui.SetFontSize(activityTitle,16);Ui.SetFontSize(activityDetail,14);Ui.SetTextLineHeight(activityDetail,18);Ui.SetTextWrap(activityDetail,true);Ui.SetFontSize(activityReceipt,12);Ui.SetTextWrap(activityReceipt,false);Ui.SetClip(activityReceipt,true);Ui.SetFontSize(activityProgressText,12);
		bool tiny=HudLayout.Calculate(HudWidth,HudHeight).Tiny;Ui.SetTextWrap(activityTitle,!tiny);Ui.SetClip(activityTitle,tiny);
	}
	// Stop shows whenever an action can be stopped (as the chat header's Stop did): the card's button on desktop, the row beside Menu elsewhere.
	private bool StopAvailable=>Connected && !SessionOpen && CurrentAction is not ("idle" or "") && (!socialReady || socialDock.HeaderVisible);
	// The desktop Stop keeps the card's slot even when no card is up (walking, combat, an open panel), so it never moves.
	private Vector4 ActivityStopRect
	{
		get
		{
			HudLayout hud=HudLayout.Calculate(HudWidth,HudHeight);Vector4 stop=ActivityUiLogic.StopButton(hud);
			// Under a desktop modal the docked chat bar carries Stop, clear of every modal board.
			if(hud.HasRibbon && socialReady && socialDock.Stop.Z>0)return socialDock.Stop;
			if(!hud.HasRibbon || ActivityUiLogic.BottomCentre(hud).Z>0)return stop;
			float offset=MathF.Min(SocialChatCanvasExtraHeight,MathF.Max(0,ActivityUiLogic.Calculate(hud,true,false,true).Panel.Y-8));
			return new(stop.X,stop.Y-offset,stop.Z,stop.W);
		}
	}
	private bool ActivityContainsPointer()=>activityHudReady && (ActivityExpanded && Contains(CurrentActivityLayout().Panel,HudPointer) || activityStop.ActiveInHierarchy && Contains(ActivityStopRect,HudPointer));
	private bool HandleActivityInput()
	{
		if(!activityHudReady || ContextOpen || inventoryGesture.Active) return false;
		if(!CompactOverlay && activityStop.ActiveInHierarchy && Ui.WasActivated(activityStop)){SendCommand("stop");return true;}
		if(!CompactOverlay && Ui.WasActivated(runToggle)) {SendRunCommand(!RunEnabled);return true;}
		return ActivityContainsPointer() && (Input.IsMousePressed(MouseButton.Left) || Input.IsMouseReleased(MouseButton.Left));
	}
	private void SendRunCommand(bool enabled)
	{
		if(!Connected || connection==null) return;CommandSequence=++sequence;
		if(!connection.Send(ActivityUiLogic.RunPacket(sequence,enabled))) LoseConnection("Send failed: "+connection.LastError);
	}
	private void TickActivityHud(float deltaTime){receiptNotice.Tick(deltaTime);xpPill.Tick(deltaTime);}
	private void ReadActivitySnapshot(JsonElement root)
	{
		if(root.TryGetProperty("movement",out JsonElement movement)) {RunEnabled=movement.GetProperty("runEnabled").GetBoolean();RunEnergy=Integer(movement,"energy");Running=movement.GetProperty("running").GetBoolean();}
		else {RunEnabled=Running=false;RunEnergy=100;}
		if(root.TryGetProperty("action",out JsonElement action)) {ActionTarget=Integer(action,"target");ActionName=Text(action,"name");ActionPhase=Text(action,"phase");ActionProgressTicks=Integer(action,"progressTicks");ActionTotalTicks=Integer(action,"totalTicks");ActionRemaining=Integer(action,"remaining");}
		else {ActionTarget=ActionProgressTicks=ActionTotalTicks=ActionRemaining=0;ActionName="";ActionPhase="idle";}
		string receipt=activityReceipts.Observe(inventory,skillXp);if(receipt.Length>0) receiptNotice.Show(receipt);
		xpPill.Observe(skillXp);
	}
	private void ResetActivityHud()
	{
		RunEnabled=Running=false;RunEnergy=100;ActionTarget=ActionProgressTicks=ActionTotalTicks=ActionRemaining=0;ActionPhase="idle";ActionName=ActivityFeedback=EarnedFeedback="";ActivityProgress=0;activityReceipts.Reset();receiptNotice.Clear();xpPill.Reset();
	}
	private void UpdateActivityHud()
	{
		if(!activityHudReady) return;LayoutActivityHud();
		ActivityLayout layout=CurrentActivityLayout();
		bool tiny=HudLayout.Calculate(HudWidth,HudHeight).Tiny;
		bool expanded=ActivityExpanded && !(tiny && CompactOverlay) && !RecipeOpen && !SessionOpen && !DialogueOpen && !MapExpanded && !SkillsOpen && !JournalOpen && !GearOpen && !AppearanceOpen && !SuppliesOpen;
		SetHudActive(activityPanel,expanded);activityTitle.SetActive(expanded && layout.Title.Z>0 && layout.Title.W>0);activityDetail.SetActive(expanded && layout.Detail.Z>0 && layout.Detail.W>0);activityReceipt.SetActive(false);runEnergyText.SetActive(false);SetHudActive(runToggle,!CompactOverlay && !MapExpanded);SetHudActive(activityStop,ribbonShown && StopAvailable && !CompactOverlay);activityProgressText.SetActive(false);
		if(SessionOpen){activityIcon.SetActive(false);activityTrack.SetActive(false);activityFill.SetActive(false);activityProgressText.SetActive(false);return;}
		ActivityProgress=Connected ? ActivityUiLogic.Progress(ActionPhase,ActionProgressTicks,ActionTotalTicks) : 0;
		bool active=expanded && layout.Progress.Z>0 && layout.Progress.W>0 && Connected && ActionPhase=="active" && ActionTotalTicks>0 && CurrentAction is "gather" or "work" or "interact";activityTrack.SetActive(active);activityFill.SetActive(active);
		Place(activityFill,Vector2.Zero,layout.Progress.X,layout.Progress.Y,layout.Progress.Z*ActivityProgress,layout.Progress.W);
		string heading=Connected ? ActivityUiLogic.Heading(ActionPhase,CurrentAction,resourcesById.TryGetValue(ActionTarget,out Resource? gathered) ? gathered.Kind : "",ActionTarget) : AutoReconnectPending ? "RECONNECTING" : "OFFLINE",detail=!Connected ? AutoReconnectPending ? "Returning to your saved character..." : "Open Connection to return" : ActionPhase=="idle" ? ActivityUiLogic.MovementText(RunEnabled,RunEnergy,Running) : ActivityUiLogic.Detail(ActionName,CurrentAction,ItemName(ActionYield()));
		bool danger=Connected && Health>0 && HudLayout.HealthFill(Health,MaxHealth)<=.25f;
		if(Connected && ActionPhase=="idle"){heading="MOVEMENT";}
		string receipt=receiptNotice.TextFor("").Replace("Woodcutting","Wood").Replace("Smithing","Smith").Replace("Mining","Mine").Replace("Leatherworking","Leather");
		if(!ActivityWorking && receipt.Length>0){heading="GAINED";detail=receipt;}
		if(RecoveryFeedback.Length>0 && !danger){heading="RECOVERED";detail="Back in Willowmere / belongings kept";}
		if(danger){heading="LOW HEALTH";detail=Bread>0 ? "Eat bread from your bag to heal" : "Buy bread at the village bakery";}
		bool slam=WardenCombatNearby && WardenAttackPhase=="windup",opening=WardenCombatNearby && WardenAttackPhase=="recovery";
		if(slam)
		{
			heading=WardenLocalThreat ? "MOVE CLEAR" : "MIRE SLAM";
			detail=(WardenLocalThreat ? "Leave the marked circle / " : "Keep clear / ")+WardenAttackRemaining.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+"s";
		}
		else if(opening){heading="WARDEN RECOVERING";detail="An opening - attack now";}
		if(tiny && opening)heading="OPENING";
		Ui.SetText(activityTitle,heading);Ui.SetText(activityDetail,detail);ActivityFeedback=heading+" / "+detail;
		Ui.SetTextColor(activityTitle,slam && WardenLocalThreat || danger && !opening ? HudTheme.Error : Gold);
		if(expanded && layout.Icon.Z>0 && layout.Icon.W>0)SetIcon(activityIcon,ActivityUiLogic.IconFor(CurrentAction,ActionTarget,ActionYield(),EquippedWeapon));else activityIcon.SetActive(false);
		EarnedFeedback=RecoveryFeedback.Length>0 ? RecoveryFeedback : receiptNotice.TextFor("");Ui.SetText(activityReceipt,ActivityBrief ? "" : receipt);activityReceipt.SetActive(expanded && layout.Receipt.Z>0 && layout.Receipt.W>0 && receipt.Length>0);
		Ui.SetText(activityProgressText,active ? ActivityUiLogic.OrderText(CurrentAction,ActivityProgress,ActionRemaining) : ActionPhase=="approaching" ? "Approaching target" : "");
		activityProgressText.SetActive(expanded && layout.ProgressLabel.Z>0 && layout.ProgressLabel.W>0 && (active || ActionPhase=="approaching"));
		// The run toggle is the minimap's run gem, which draws the energy and caption itself.
		Ui.SetText(runEnergyText,$"Energy {RunEnergy}%");
		Ui.SetTextColor(runEnergyText,RunEnabled && RunEnergy<5 ? HudTheme.Error : Cream);StyleTab(runToggle,RunEnabled);
		if(tiny){activityDetail.SetActive(false);activityReceipt.SetActive(false);activityIcon.SetActive(false);activityProgressText.SetActive(false);activityTrack.SetActive(false);activityFill.SetActive(false);SetHudActive(activityStop,false);}
		if(!expanded){activityTitle.SetActive(false);activityDetail.SetActive(false);activityReceipt.SetActive(false);activityIcon.SetActive(false);activityProgressText.SetActive(false);activityTrack.SetActive(false);activityFill.SetActive(false);}
	}
}
