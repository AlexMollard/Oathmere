using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	public void CheckCompactModalVisibility()
	{
		static void Check(bool value,string message){if(!value)throw new Exception(message);}
		static bool Active(Entity entity)=>Entity.Visibility.GetValueOrDefault(entity.Id,true);
		Connected=itemHudReady=true;connection=new();HudWidth=640;HudHeight=360;canvas=Ui.CreateCanvas();
		BuildItemHud();BuildWardrobeHud();BuildActivityHud();
		Entity[] persistent={topPanel=Ui.CreateImage(canvas),titleText=Ui.CreateText(canvas,"Willowmere"),adventurePanel=Ui.CreateImage(canvas),adventureText=Ui.CreateText(canvas,"Gather logs"),statusText=Ui.CreateText(canvas,"Online"),vitalsPanel=Ui.CreateImage(canvas),playerNameText=Ui.CreateText(canvas,"Rowan"),healthText=Ui.CreateText(canvas,"100 HP"),healthTrack=Ui.CreateImage(canvas),healthFill=Ui.CreateImage(canvas),weaponSocket=Ui.CreateImage(canvas)};
		Entity[] tabs={bagToggle,skillsToggle,journalToggle,gearToggle};
		void Reset(){SkillsOpen=JournalOpen=DialogueOpen=SessionOpen=GearOpen=AppearanceOpen=SuppliesOpen=MapExpanded=BackpackOpen=false;Input.Left=Input.K=Input.Escape=false;Ui.Activated=null;}
		// A conversation keeps the compact HUD up beside its slab (Ember dialogue decision 3); only the tiny tier hides it
		Reset();DialogueOpen=true;UpdateDockVisibility();
		foreach(Entity entity in persistent)Check(Active(entity),"a compact conversation keeps every persistent panel and text binding visible");
		foreach(Entity entity in tabs)Check(Active(entity),"a compact conversation keeps the tab row usable");
		WardenLocalThreat=true;WardenAttackPhase="windup";PrioritizeCompactDanger();Check(!DialogueOpen,"the warden's windup still closes a compact conversation");WardenLocalThreat=false;WardenAttackPhase="idle";
		HudWidth=426.6667f;HudHeight=240;Reset();DialogueOpen=true;UpdateDockVisibility();Check(CompactFullModal && !Active(vitalsPanel) && !Active(bagToggle),"the tiny tier still hides the HUD behind the conversation");
		HudWidth=640;HudHeight=360;
		Action[] modes={()=>SkillsOpen=true,()=>JournalOpen=true,()=>SessionOpen=true,()=>GearOpen=true,()=>AppearanceOpen=true,()=>SuppliesOpen=true,()=>MapExpanded=true};
		foreach(Action mode in modes)
		{
			Reset();mode();UpdateDockVisibility();
			foreach(Entity entity in persistent)Check(!Active(entity),"compact full-modal suppresses each actual persistent panel AND text binding");
			foreach(Entity entity in tabs)Check(!Active(entity),"compact full-modal suppresses every actual tab binding");
			UpdateActivityHud();Check(!Active(runToggle) && !Active(activityPanel) && !Active(activityTitle) && !Active(activityDetail),"activity cannot reappear above compact modal");
			Reset();UpdateDockVisibility();foreach(Entity entity in persistent)Check(Active(entity),"closing modal restores every persistent binding");foreach(Entity entity in tabs)Check(Active(entity),"closing modal restores every tab");
		}
		SkillsOpen=true;UpdateDockVisibility();Ui.Activated=bagToggle.Id;HandleItemInput();Ui.Activated=null;
		Reset();BackpackOpen=true;EquippedWeapon="copper_sword";UpdateDockVisibility();
		foreach(Entity entity in new[]{vitalsPanel,playerNameText,healthText,healthTrack,healthFill,weaponSocket,weaponIcon})Check(!Active(entity),"open compact backpack hides every vitals image, slot, icon and text binding");
		Vector4 socket=HudLayout.Calculate(HudWidth,HudHeight).Equipment;Input.MousePosition=new(socket.X+socket.Z/2,socket.Y+socket.W/2);Check(EquipmentSlotUnderPointer()=="","hidden equipment shortcut has no ghost hit target");
		Reset();UpdateDockVisibility();foreach(Entity entity in new[]{vitalsPanel,playerNameText,healthText,healthTrack,healthFill,weaponSocket,weaponIcon})Check(Active(entity),"closing compact backpack restores all vitals children");
		SkillsOpen=true;Ui.Activated=bagToggle.Id;HandleItemInput();Ui.Activated=null;
		Check(SkillsOpen && !BackpackOpen && connection.Sent.Count==0,"hidden native tab activation cannot switch modal or send gameplay");
		Vector4 hidden=HudLayout.Calculate(HudWidth,HudHeight).Tab(0);Input.MousePosition=new(hidden.X+4,hidden.Y+4);Input.Left=true;HandleItemInput();Input.Left=false;
		Check(SkillsOpen && connection.Sent.Count==0,"custom pointer math ignores hidden compact tabs");
		Vector4 objective=HudLayout.Calculate(HudWidth,HudHeight).Objective;Input.MousePosition=new(objective.X+4,objective.Y+4);Input.Left=true;HandleItemInput();Input.Left=false;Check(SkillsOpen && !JournalOpen,"hidden objective hit rectangle cannot replace the compact Skills modal");
		Input.Escape=true;HandleItemInput();Input.Escape=false;UpdateDockVisibility();Check(!SkillsOpen && Active(titleText) && Active(bagToggle),"Escape closes compact detail and restores HUD");
		SkillsOpen=true;WardenLocalThreat=true;WardenAttackPhase="windup";PrioritizeCompactDanger();Check(!SkillsOpen && !CompactFullModal,"actual imminent marked slam dismisses compact modal so warning and movement remain available");WardenLocalThreat=false;WardenAttackPhase="idle";
		HudWidth=1280;HudHeight=720;SkillsOpen=true;UpdateDockVisibility();Check(Active(titleText) && Active(bagToggle),"desktop detail retains unobscured persistent HUD");
		Reset();Ui.CanvasPhysicalSize=new(2034,1144);Ui.DisplayScale=2.00024585f;RefreshHudViewport();RefreshHudViewport();
		HudLayout responsive=HudLayout.Calculate(HudWidth,HudHeight);Check(CompactHud && MathF.Abs(HudWidth-1016.875f)<.02f,"actual DPR2 failing viewport resolves shared compact fit");
		Vector4 skills=responsive.Tab(1);Input.MousePosition=HudScreen(new Vector2(skills.X+skills.Z/2,skills.Y+skills.W/2));
		Check(!Contains(responsive.Map,HudPointer),"real Skills click cannot be intercepted as a minimap move");
		nameBox=Ui.CreateText(canvas,"Rowan draft");Ui.SetText(nameBox,"Rowan draft");Ui.Editing=true;Input.Left=true;int sent=connection.Sent.Count;Check(HandleItemInput(),"responsive visible Skills tab consumes actual item UI dispatch");Input.Left=false;Ui.Editing=false;
		Check(SkillsOpen && connection.Sent.Count==sent && Ui.TextValues[nameBox.Id]=="Rowan draft","pointer tab opens Skills without submitting a draft or world intent");
		Ui.DisplayScale=1;Ui.CanvasPhysicalSize=new(1280,720);
		Reset();HudWidth=416;HudHeight=234;hudViewport=HudViewport.FromScreen(new(416,234));HudScale=1;Health=MaxHealth=100;ActionPhase="idle";CurrentAction="idle";UpdateDockVisibility();
		foreach(Entity entity in new[]{topPanel,titleText,adventurePanel,adventureText})Check(!Active(entity),"tiny tracker hides every panel/text binding");
		foreach(Entity entity in new[]{vitalsPanel,playerNameText,healthText,healthTrack,healthFill,weaponSocket,bagToggle,skillsToggle,journalToggle,gearToggle})Check(Active(entity),"tiny essentials remain visible");
		// The old quest rectangle overlaps the real chat header at this canvas size.
		Input.MousePosition=new(24,104);Input.Left=true;HandleSkillsInput();Input.Left=false;Check(!JournalOpen && !SkillsOpen,"hidden tiny objective cannot steal a chat/world click");
		Input.MousePosition=Vector2.Zero;Input.Left=true;HandleSkillsInput();Input.Left=false;Check(!JournalOpen,"empty tiny objective has no corner hit target");
		Vector4 journal=HudLayout.Calculate(HudWidth,HudHeight).Tab(2);Input.MousePosition=new(journal.X+4,journal.Y+4);Input.Left=true;HandleSkillsInput();Input.Left=false;Check(JournalOpen,"collapsed tiny tracker content remains accessible through actual Journal tab");
		Reset();Health=20;ActionPhase="active";CurrentAction="gather";UpdateActivityHud();UpdateDockVisibility();
		Check(Active(activityPanel) && Active(activityTitle) && !Active(statusText) && !Active(activityDetail) && !Active(activityReceipt) && !Active(activityIcon) && !Active(activityStop) && !Active(activityTrack),"tiny warning replaces online status without old full-card children");
		Check(Ui.FontSizes[activityTitle.Id]==16 && Ui.TextValues[activityTitle.Id]=="LOW HEALTH","tiny warning retains approved heading font and meaningful copy");
		int beforeHiddenStop=connection.Sent.Count;Ui.Activated=activityStop.Id;HandleActivityInput();Ui.Activated=null;Check(connection.Sent.Count==beforeHiddenStop,"hidden tiny activity Stop cannot issue gameplay commands");
		BackpackOpen=true;UpdateActivityHud();UpdateDockVisibility();Check(!Active(activityPanel) && !Active(runToggle),"tiny warning/run cannot appear over backpack modal");
		Reset();HudWidth=834;HudHeight=469;Health=MaxHealth=100;ActionPhase="active";CurrentAction="gather";UpdateActivityHud();
		ActivityLayout compactActivity=CurrentActivityLayout();Check(compactActivity.Panel.Z==300 && compactActivity.Panel.W==108 && Active(activityDetail) && !Active(activityStop),"actual compact activity keeps readable details without duplicate Stop");
		Check(Ui.FontSizes[activityTitle.Id]==16 && Ui.FontSizes[activityDetail.Id]==14 && Ui.FontSizes[activityReceipt.Id]==12 && Ui.LineHeights[activityDetail.Id]==18,"compact reduction preserves approved fonts/line height");
		Ui.Activated=activityStop.Id;HandleActivityInput();Ui.Activated=null;Check(connection.Sent.Count==beforeHiddenStop,"hidden compact duplicate Stop cannot issue gameplay commands");
		Reset();HudWidth=1280;HudHeight=720;
		RecoveryFeedback=LevelUpFeedback="";receiptNotice.Clear();Health=MaxHealth=100;ActionTarget=0;ActionName="";ActionPhase="approaching";CurrentAction="walking";UpdateActivityHud();
		Check(!Active(activityPanel)&&!Active(activityDetail)&&!Active(activityReceipt)&&!Active(activityProgressText),"plain movement uses vitals and header Stop without a redundant activity card");
		resourcesById[999]=new(){Id=999,Kind="ore"};ActionTarget=999;ActionName="Copper ore";UpdateActivityHud();
		Check(Active(activityPanel)&&Active(activityProgressText)&&Ui.TextValues[activityTitle.Id]=="APPROACHING","walking to an actual resource retains the approach card");resourcesById.Remove(999);
		stations.Add(new(){Id=999});ActionTarget=999;UpdateActivityHud();Check(Active(activityPanel),"walking to an actual refining station retains the approach card");stations.RemoveAt(stations.Count-1);
		ActionTarget=201;ActionPhase="active";CurrentAction="attack";UpdateActivityHud();Check(!Active(activityPanel),"plain combat uses target plate/vitals instead of an activity card");
		ActionTarget=0;ActionPhase="idle";CurrentAction="idle";receiptNotice.Show("+2 coin / +30 Combat XP");UpdateActivityHud();
		Check(Active(activityPanel)&&Ui.TextValues[activityTitle.Id]=="GAINED"&&Ui.TextValues[activityDetail.Id]=="+2 coin / +30 Combat XP","reward-only idle shows actual receipt instead of Walking");
		ActivityLayout brief=CurrentActivityLayout();Check(brief.Panel.Z<=300&&brief.Panel.W<=76&&!Active(activityIcon)&&!Active(activityTrack)&&!Active(activityProgressText)&&!Active(activityReceipt)&&!Active(activityStop),"brief reward has no blank progress, icon gutter, repeated receipt or Stop");
		Input.MousePosition=HudScreen(new Vector2(brief.Panel.X+brief.Panel.Z+4,brief.Panel.Y+30));Input.Left=true;Check(!HandleActivityInput(),"removed normal card area does not intercept world input");
		Input.MousePosition=HudScreen(new Vector2(brief.Panel.X+20,brief.Panel.Y+30));Check(HandleActivityInput(),"visible brief message still consumes its actual pointer rectangle");Input.Left=false;
		string bar=ItemIconText.Token("copper_bar"),sword=ItemIconText.Token("copper_sword");
		receiptNotice.Show($"+2 {bar} / +1 {sword} / +60 Smithing XP");UpdateActivityHud();
		var rewardLines=ChatUiLogic.WrapMeasured(Ui.TextValues[activityDetail.Id],brief.Detail.Z,line=>Ui.MeasureTextWidth(activityDetail,line));
		Check(rewardLines.Count<=2&&Ui.TextValues[activityDetail.Id]==$"+2 {bar} / +1 {sword} / +60 Smith XP"&&Ui.FontSizes[activityDetail.Id]==14,"long actual reward copy fits two wrapped readable lines without discarding quantities");
		receiptNotice.Clear();RecoveryFeedback="Recovered in Willowmere / belongings kept";UpdateActivityHud();
		Check(Ui.TextValues[activityTitle.Id]=="RECOVERED"&&Ui.TextValues[activityDetail.Id].Contains("belongings kept")&&!Active(activityReceipt),"recovery message is shown once in the compact brief card");
		RecoveryFeedback="";LevelUpFeedback="Level up! Mining level 3 / Faster copper mining";UpdateActivityHud();
		Check(Ui.TextValues[activityTitle.Id]=="LEVEL UP"&&CurrentActivityLayout().Panel.W==76&&!Active(activityProgressText),"level-up feedback uses the brief layout without work rows");LevelUpFeedback="";
		RecoveryFeedback="";itemCatalog["ore"]=new(){Id="ore",Icon="ore.png"};CurrentAction="gather";ActionPhase="active";ActionName="Copper ore";ActionTotalTicks=20;ActionProgressTicks=10;UpdateActivityHud();
		ActivityLayout work=CurrentActivityLayout();Check(work.Panel.Z<=320&&work.Panel.W<=108&&Active(activityIcon)&&Active(activityTrack)&&Active(activityProgressText)&&!Active(activityStop),"normal gathering retains real progress and readable compact card");
		Check(Ui.FontSizes[activityTitle.Id]==16&&Ui.FontSizes[activityDetail.Id]==14&&Ui.FontSizes[activityReceipt.Id]==12,"normal work card preserves approved font sizes");
		Ui.Activated=activityStop.Id;int beforeNormalStop=connection.Sent.Count;HandleActivityInput();Ui.Activated=null;Check(connection.Sent.Count==beforeNormalStop,"removed normal card Stop has no ghost command binding");
		Health=20;UpdateActivityHud();Check(CurrentActivityLayout().Panel.W<=76&&Ui.TextValues[activityTitle.Id]=="LOW HEALTH"&&!Active(activityTrack)&&!Active(activityProgressText),"danger uses a brief readable warning instead of blank work rows");
		Health=100;ActionPhase="idle";CurrentAction="idle";ActionTotalTicks=ActionProgressTicks=0;UpdateActivityHud();
		Console.WriteLine("Actual compact modal panel/text/tab visibility, hidden-input guards, restore and critical-danger priority passed.");
	}
}
