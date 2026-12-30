using System.Numerics;
using System.Text.Json;
using AetherCore;

var client=new OathmereClient();
client.CheckDispatch();
new OathmereClient().CheckWardrobeDispatch();
client.CheckBackpackGestures();
new OathmereClient().CheckWorldDrops();
new OathmereClient().CheckActivityInputs();
new OathmereClient().CheckConversationCancellation();
new OathmereClient().CheckOverlayDismissal();
new OathmereClient().CheckStoryAcknowledgementsAndJournalModals();
new OathmereClient().CheckSkillsHudInvalidation();
new OathmereClient().CheckAuthoredSceneryPrecedence();
new OathmereClient().CheckReferenceViewportDispatch();
new OathmereClient().CheckApprovedMenuOverflow();
new OathmereClient().CheckCompactModalVisibility();
new OathmereClient().CheckStationRecipeDispatch();
new OathmereClient().CheckLevelUps();
new OathmereClient().CheckContextKeyboardDispatch();
new OathmereClient().CheckEmberBackpack();
new OathmereClient().CheckEmberContextMenu();
new OathmereClient().CheckItemIconText();
Console.WriteLine("Actual inventory input/menu command dispatch checks passed.");

public sealed partial class OathmereClient
{
	public void CheckReferenceViewportDispatch()
	{
		static void Check(bool value,string message){if(!value)throw new Exception(message);}
		canvas=Ui.CreateCanvas();Connected=itemHudReady=true;connection=new();HudWidth=1280;HudHeight=720;BuildItemHud();BuildWardrobeHud();
		Ui.CanvasPhysicalSize=Vector2.Zero;RefreshHudViewport();
		Check(!hudViewportChanged && HudScale==1 && HudWidth==1280 && HudHeight==720,"unresolved first-frame canvas retains finite reference geometry");
		inventory["log"]=2;authoritativeBagSlots=Enumerable.Repeat("",28).ToArray();authoritativeBagSlots[0]="log";RefreshDisplayedSlots();
		foreach(Vector2 physical in new[]{new Vector2(640,360),new Vector2(1280,720),new Vector2(1920,1080),new Vector2(2560,1440),new Vector2(3440,1440)})
		{
			Input.Left=Input.Right=Input.K=Input.Held=Input.Released=Input.Escape=false;Ui.Activated=null;
			Ui.CanvasPhysicalSize=physical;
			inventoryGesture.Begin(0,"log",false,new(1,1));ContextOpen=true;
			RefreshHudViewport();
			Check(hudViewportChanged && !inventoryGesture.Active && !ContextOpen,"physical resize cancels drag/context before dispatch");
			Check(new Vector2(ScreenWidth,ScreenHeight)==physical && new Vector2(HudWidth,HudHeight)==physical/HudScale,"actual HUD adapter keeps physical viewport separate");
			RefreshHudViewport();Check(!hudViewportChanged,"same physical resize does not loop on rounded logical dimensions");
			Check(Ui.GetCanvasScale(canvas)==HudScale,"actual canvas is configured before input");
			if(CompactHud && !BackpackOpen){Ui.Activated=bagToggle.Id;HandleItemInput();Ui.Activated=null;Check(BackpackOpen,"compact Bag action expands the full28slot overlay");}
			Vector4 slot=backpackLayout.Slot(0);Input.MousePosition=HudScreen(new Vector2(slot.X+slot.Z/2,slot.Y+slot.W/2));
			Check(SlotUnderPointer()==0 && MathF.Abs(FirstSlotX-Input.MousePosition.X)<.01f && MathF.Abs(FirstSlotY-Input.MousePosition.Y)<.01f,"physical public slot probes hit actual logical slot");
			GearOpen=false;CancelInventoryGesture(false);suppressItemRelease=false;Input.Left=Input.Held=true;Input.Released=false;HandleItemInput();Input.Left=false;
			Vector4 destination=backpackLayout.Slot(1);Input.MousePosition=HudScreen(new Vector2(destination.X+destination.Z/2,destination.Y+destination.W/2));HandleItemInput();
			int before=connection.Sent.Count;Input.Held=false;Input.Released=true;HandleItemInput();Input.Released=false;
			Check(connection.Sent.Count==before+1 && connection.Sent[^1].Contains("\"reorder\""),"scaled inventory drag dispatches one authoritative reorder");
			OpenContext("Logs",new(){new("Examine","examine","log")});
			Check(ContextX==contextRect.X*HudScale && ContextWidth==contextRect.Z*HudScale && ContextHeaderHeight==contextHeaderHeight*HudScale,"context public geometry remains physical while custom row math remains logical");
			CloseContext();GearOpen=true;Vector4 gear=wardrobeLayout.Doll(WardrobeLayout.BodyPlace);Input.MousePosition=HudScreen(new Vector2(gear.X+gear.Z/2,gear.Y+gear.W/2));
			Check(EquipmentSlotUnderPointer()=="body","scaled wardrobe hit testing uses logical pointer");GearOpen=false;
		}
		Ui.CanvasPhysicalSize=new(1280,720);Ui.DisplayScale=1;RefreshHudViewport();RefreshHudViewport();
		inventoryGesture.Begin(0,"log",false,new(1,1));ContextOpen=true;Ui.DisplayScale=2;RefreshHudViewport();
		Check(hudViewportChanged && HudScale==2 && HudWidth==640 && HudHeight==360 && ScreenWidth==1280 && ScreenHeight==720,"density-only change recomputes compact layout at fixed physical viewport");
		Check(!inventoryGesture.Active && !ContextOpen && Ui.GetCanvasScale(canvas)==2,"density-only change cancels old gesture/context and configures matching scale");
		RefreshHudViewport();Check(!hudViewportChanged && !contextClosedForResize,"density-adjusted layout stabilizes on the following input frame");
		Ui.DisplayScale=.75f;Ui.CanvasPhysicalSize=new(480,270);RefreshHudViewport();
		Check(HudScale==.75f && HudWidth==640 && HudHeight==360 && Ui.GetCanvasScale(canvas)==.75f,"fractional density uses reference mode even below one");
		Ui.CanvasPhysicalSize=new(2560,1440);RefreshHudViewport();RefreshHudViewport();
		inventoryGesture.Begin(0,"log",false,new(1,1));Ui.DisplayScale=1;RefreshHudViewport();
		Check(!hudViewportChanged && inventoryGesture.Active,"density changes that leave effective layout unchanged do not cancel gestures");
		CancelInventoryGesture(false);Ui.DisplayScale=1;
		Console.WriteLine("Actual reference canvas resize, density-only changes, scaled inventory reorder/context and wardrobe dispatch passed.");
	}
	private Entity camera;
	public void CheckOverlayDismissal()
	{
		Connected=itemHudReady=true;connection=new();HudWidth=1280;HudHeight=720;BuildWardrobeHud();
		GearOpen=true;OpenContext("Copper sword",new(){new("Examine","examine","copper_sword")});
		Input.Escape=true;HandleWardrobeInput();Input.Escape=false;
		if(!GearOpen || ContextOpen)throw new Exception("Escape closes the context menu before the Gear panel beneath it");
		GearOpen=AppearanceOpen=true;Input.Escape=true;HandleWardrobeInput();Input.Escape=false;
		if(!GearOpen || AppearanceOpen)throw new Exception("Escape from appearance returns to Gear without applying changes");
		Input.MousePosition=new(HeadSlotX,HeadSlotY);Input.K=true;bool consumed=HandleWardrobeInput() || HandleItemInput();Input.K=false;
		if(!SkillsOpen)throw new Exception("Hovering Gear must not swallow the Skills keyboard shortcut");
		if(GearOpen)throw new Exception("Switching to Skills closes the auxiliary Gear panel so Escape has one clear destination");
		ResetWardrobe();MapExpanded=true;Ui.Activated=gearToggle.Id;
		if(HandleWardrobeInput() || GearOpen)throw new Exception("Expanded map must own input even where its Close overlaps Gear");
		Ui.Activated=null;MapExpanded=false;
		if(connection.Sent.Count!=0)throw new Exception("Overlay navigation cannot send world commands");
	}
	public void CheckConversationCancellation()
	{
		Connected=true;connection=new();
		SendItemCommand("use","log",target:601);
		if(conversationCancellations!=1) throw new Exception("successful item use cancels the old Talk visual intent");
		SendWorkCommand(602,"tempered_sword");
		if(conversationCancellations!=2) throw new Exception("successful work dispatch cancels the old Talk visual intent");
		Connected=false;SendItemCommand("drop","log",1);SendWorkCommand(602,"tempered_sword");
		if(conversationCancellations!=2) throw new Exception("unsent commands do not change visual intent");
	}
	private void ReadShippedSkills()
	{
		using var world=JsonDocument.Parse(File.ReadAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../../game/assets/world/world.json"))));ReadSkillsWorld(world.RootElement);
	}
	public void CheckActivityInputs()
	{
		static void Check(bool ok,string why) {if(!ok) throw new Exception(why);}
		Connected=itemHudReady=true;HudWidth=1136;HudHeight=639;connection=new();
		BuildSkillsHud();BuildActivityHud();LayoutSkillsHud();ReadShippedSkills();
		Ui.Activated=runToggle.Id;Check(HandleActivityInput(),"actual Run button consumes input");Ui.Activated=null;
		Check(connection.Sent.Count==1 && !RunEnabled,"Run toggle dispatches one intent without prediction");
		using(var packet=JsonDocument.Parse(connection.Sent[0])) {var p=packet.RootElement;Check(p.GetProperty("type").GetString()=="run" && p.GetProperty("enabled").GetBoolean() && p.EnumerateObject().Count()==4,"actual Run button emits exact boolean command");}
		using(var snapshot=JsonDocument.Parse("{\"movement\":{\"runEnabled\":true,\"energy\":80,\"running\":false},\"action\":{\"target\":1,\"name\":\"Willow tree\",\"phase\":\"active\",\"progressTicks\":10,\"totalTicks\":20,\"remaining\":0}}")) ReadActivitySnapshot(snapshot.RootElement);
		CurrentAction="gather";UpdateActivityHud();Check(RunEnabled && RunEnergy==80 && ActivityProgress==.5f && ActivityFeedback.Contains("WOODCUTTING"),"activity presents accepted server state and real progress");
		SetSkillsOpen(true);int commands=connection.Sent.Count;
		SkillPanelLayout skillPanels=SkillPanelLayout.Calculate(HudLayout.Calculate(HudWidth,HudHeight));
		Vector4 smith=skillPanels.SkillTile(SkillUiLogic.Smithing);Input.MousePosition=new(smith.X+4,smith.Y+4);Input.Left=true;HandleItemInput();Input.Left=false;UpdateSkillsHud();
		Check(SelectedSkill=="smithing" && SkillGuideText.Contains("L1  Copper sword") && !SkillGuideText.Contains("L20"),"actual skill tile opens its level guide");
		// The Next band is a real band tile under the pointer, published for the routes
		for(int i=1;i<SkillGuidePages;i++) {Input.MousePosition=new(SkillGuideNextX/HudScale,SkillGuideNextY/HudScale);Input.Left=true;HandleItemInput();Input.Left=false;UpdateSkillsHud();}
		Check(SkillGuidePage==4 && SkillGuideText=="" && connection.Sent.Count==commands,"actual band tiles reach level 50 without world intents");
		SkillGuidePage=1;UpdateSkillsHud();int inBand=OpenBand().Count;Vector4 locked=skillPanels.Tile(4,inBand);Input.MousePosition=new(locked.X+4,locked.Y+4);Input.Left=true;HandleItemInput();Input.Left=false;UpdateSkillsHud();
		Check(SkillPick==4 && SkillSelectedLevel>10 && SkillSelectedState=="Locked" && SkillSelectedName==OpenBand()[4].Label && connection.Sent.Count==commands,"an unlock tile selects locally and shows its real name and lock state");
		skillXp[SkillUiLogic.Smithing]=9500;Input.MousePosition=new(smith.X+4,smith.Y+4);Input.Left=true;HandleItemInput();Input.Left=false;UpdateSkillsHud();
		Check(SkillGuidePage==SkillPanelLayout.PageForLevel(20,SkillPanelLayout.BandLevels) && SkillPick==-1,"choosing a trained skill opens its current level page");
		Vector4 detail=skillPanels.Detail;Input.MousePosition=new(detail.X+20,detail.Y+20);Input.ScrollDelta=new(0,1);int oldPage=SkillGuidePage;HandleItemInput();Input.ScrollDelta=Vector2.Zero;
		Check(SkillGuidePage==oldPage-1 && connection.Sent.Count==commands,"scrolling the level guide pages locally without a gameplay command");
		UpdateSkillsHud();Vector4 earned=skillPanels.Tile(1,OpenBand().Count);Input.MousePosition=new(earned.X+4,earned.Y+4);Input.Left=true;HandleItemInput();Input.Left=false;UpdateSkillsHud();
		Check(SkillPick==1 && SkillSelectedState=="Unlocked" && SkillSelectedName==OpenBand()[1].Label,"an earned unlock reads Unlocked with its real name");
		ResetActivityHud();Check(!RunEnabled && EarnedFeedback=="" && ActivityProgress==0,"reconnect resets receipt and activity state");
		Health=17;MaxHealth=100;Bread=1;UpdateActivityHud();Check(ActivityFeedback.Contains("LOW HEALTH") && ActivityFeedback.Contains("Eat bread"),"low health gives an actionable food cue when bread is available");
		Bread=0;UpdateActivityHud();Check(ActivityFeedback.Contains("bakery") && !ActivityFeedback.Contains("Eat bread"),"no-food health cue does not imply food is available");
		Console.WriteLine("Actual run button, authoritative activity and icon-grid level-guide dispatch passed.");
	}
	public void CheckWorldDrops()
	{
		static void Check(bool ok,string why) {if(!ok) throw new Exception(why);}
		Connected=itemHudReady=true;HudWidth=2560;HudHeight=1421;connection=new();
		inventory["log"]=2;inventory["coin"]=42;authoritativeBagSlots=Enumerable.Repeat("",28).ToArray();
		authoritativeBagSlots[0]="log";authoritativeBagSlots[1]="coin";authoritativeBagSlots[2]="log";
		RefreshDisplayedSlots();LayoutItemHud();BuildInventoryGestureHud();
		void Drag(int source,Vector2 destination,bool cancel=false)
		{
			Vector4 rect=backpackLayout.Slot(source);Input.MousePosition=new(rect.X+rect.Z/2,rect.Y+rect.W/2);
			Input.Left=Input.Held=true;HandleItemInput();Input.Left=false;
			Input.MousePosition=destination;HandleItemInput();
			if(cancel) {Input.Escape=true;HandleItemInput();Input.Escape=false;}
			Input.Held=false;Input.Released=true;Check(HandleItemInput(),"world release consumed so it cannot also walk");Input.Released=false;
		}
		Drag(0,new(200,400));Check(connection.Sent.Count==1,"world release drops one item exactly once");
		using(var packet=JsonDocument.Parse(connection.Sent[^1])) {var p=packet.RootElement;Check(p.GetProperty("type").GetString()=="drop" && p.GetProperty("item").GetString()=="log" && p.GetProperty("count").GetInt32()==1 && p.GetProperty("slot").GetInt32()==0,"drop includes exact item quantity and authoritative source hint");}
		Check(inventory["log"]==2 && displayedSlots[0].Item=="log","drop never predicts economic or placement mutation");
		Drag(1,new(200,400));using(var packet=JsonDocument.Parse(connection.Sent[^1])) Check(packet.RootElement.GetProperty("count").GetInt32()==42,"coin slot drops its whole physical stack");
		int count=connection.Sent.Count;
		Drag(0,new(200,400),true);Check(connection.Sent.Count==count,"Escape cancels world drop");
		Drag(0,new(-1,400));Check(connection.Sent.Count==count,"release outside canvas does not drop");
		Vector4 sidebar=backpackLayout.Panel;Drag(0,new(sidebar.X+2,sidebar.Y+2));Check(connection.Sent.Count==count,"release over invalid HUD area cancels instead of dropping");
		Input.Released=true;HandleItemInput();Input.Released=false;Check(connection.Sent.Count==count,"repeated release never duplicates a drop");
		Console.WriteLine("Actual world drag-drop source/count dispatch and cancellation guards passed.");
	}
	public void CheckBackpackGestures()
	{
		static void Check(bool ok,string why) {if(!ok) throw new Exception(why);}
		Input.Left=Input.Right=Input.K=Input.Held=Input.Released=Input.Escape=false;Connected=true;SkillsOpen=false;CloseContext();CancelInventoryGesture(false);suppressItemRelease=false;
		inventory.Clear();inventory["bronze_axe"]=1;inventory["bronze_pickaxe"]=1;inventory["bronze_sword"]=1;inventory["coin"]=42;
		authoritativeBagSlots=Enumerable.Repeat("",28).ToArray();authoritativeBagSlots[0]="bronze_axe";authoritativeBagSlots[1]="bronze_pickaxe";authoritativeBagSlots[2]="bronze_sword";authoritativeBagSlots[3]="coin";EquippedWeapon="";
		RefreshDisplayedSlots();LayoutItemHud();BuildInventoryGestureHud();connection!.Sent.Clear();
		Vector2 Center(int i) {Vector4 rect=backpackLayout.Slot(i);return new(rect.X+rect.Z/2,rect.Y+rect.W/2);}
		void Press(Vector2 at) {Input.MousePosition=at;Input.Left=true;Input.Held=true;Check(HandleItemInput(),"bag/equipment press consumed");Input.Left=false;}
		void Hold(Vector2 at) {Input.MousePosition=at;Input.Held=true;Check(HandleItemInput(),"held pointer consumed");}
		void Release(Vector2 at) {Input.MousePosition=at;Input.Held=false;Input.Released=true;Check(HandleItemInput(),"release consumed");Input.Released=false;}
		void Packet(string type,int count) {Check(connection.Sent.Count==count,"one packet per completed gesture");using var packet=JsonDocument.Parse(connection.Sent[^1]);Check(packet.RootElement.GetProperty("type").GetString()==type,"gesture command "+type);}
		Press(Center(0));Hold(Center(0)+new Vector2(5,0));Check(!InventoryDragging && connection.Sent.Count==0,"subthreshold hold stays pending");
		Hold(Center(0)+new Vector2(6,0));Check(InventoryDragging && connection.Sent.Count==0,"exact6pixel threshold starts drag without click");Hold(Center(1));Check(DragTargetSlot==1,"occupied swap target highlights");Release(Center(1));Packet("reorder",1);
		using(var p=JsonDocument.Parse(connection.Sent[^1])) Check(p.RootElement.EnumerateObject().Count()==5 && p.RootElement.GetProperty("from").GetInt32()==0 && p.RootElement.GetProperty("to").GetInt32()==1,"exact reorder fields");
		Check(displayedSlots[0].Item=="bronze_axe","no predicted placement changes");
		Press(Center(0));Hold(Center(10));Check(DragTargetSlot==10,"empty move target highlights");Release(Center(10));Packet("reorder",2);
		Vector2 invalidHud=new(backpackLayout.Panel.X+2,backpackLayout.Panel.Y+2);Press(Center(0));Hold(invalidHud);Release(invalidHud);Check(connection.Sent.Count==2 && !InventoryDragging,"invalid HUD release cancels without item/world packet");
		Press(Center(0));Hold(Center(1));Input.Escape=true;Check(HandleItemInput(),"Escape cancel consumed");Input.Escape=false;Release(Center(1));Check(connection.Sent.Count==2 && !InventoryDragging,"Escape cancels pending release");
		Press(Center(0));Hold(Center(1));Input.Right=true;HandleItemInput();Input.Right=false;Release(Center(1));Check(connection.Sent.Count==2 && !ContextOpen,"rightclick cancels drag rather than opening item menu");
		Press(Center(0));Hold(Center(1));SetSkillsOpen(true);Release(Center(1));Check(connection.Sent.Count==2 && !InventoryDragging,"tab cancels ghost/release");SetSkillsOpen(false);
		Press(Center(0));Hold(Center(1));HudWidth-=20;LayoutItemHud();Release(Center(1));Check(connection.Sent.Count==2 && !InventoryDragging,"actual bag layout resize cancels gesture");
		Press(Center(0));Hold(Center(1));Connected=false;HandleItemInput();Release(Center(1));Connected=true;Check(connection.Sent.Count==2 && !InventoryDragging,"disconnect cancels pending gesture");
		Press(Center(0));Hold(Center(1));authoritativeBagSlots[0]="";RefreshDisplayedSlots();HandleItemInput();Release(Center(1));Check(connection.Sent.Count==2 && !InventoryDragging,"authoritative source change cancels");authoritativeBagSlots[0]="bronze_axe";RefreshDisplayedSlots();
		Press(Center(0));Release(Center(0));Packet("equip",3);using(var p=JsonDocument.Parse(connection.Sent[^1])) Check(p.RootElement.GetProperty("slot").GetInt32()==0,"release click has authoritative source hint");
		Press(Center(0));Hold(new(WeaponX,WeaponY));Check(DragTargetSlot==-2,"weapon target highlights");Release(new(WeaponX,WeaponY));Packet("equip",4);
		EquippedWeapon="bronze_sword";Press(new(WeaponX,WeaponY));Hold(Center(5));Check(DragFromEquipment && DragTargetSlot==5,"equipment drag onto empty bag slot");Release(Center(5));Packet("unequip",5);
		using(var p=JsonDocument.Parse(connection.Sent[^1])) Check(p.RootElement.GetProperty("slot").GetInt32()==5 && p.RootElement.EnumerateObject().Count()==4,"unequip uses exact numeric empty destination hint");
		Press(new(WeaponX,WeaponY));Hold(Center(0));Check(DragTargetSlot==-1,"equipment cannot target occupied slot");Release(Center(0));Check(connection.Sent.Count==5,"invalid equipment target cancels");
		Press(Center(0));Hold(Center(1));EquippedWeapon="";CancelInventoryGesture();Release(Center(1));
		inventory["log"]=60;BackpackPage=1;RefreshDisplayedSlots();Check(displayedSlots[0].Item=="log","legacy overflow remains accessible");Press(Center(0));Hold(Center(1));Check(!InventoryDragging,"overflow dragging disabled");Release(Center(1));Check(connection.Sent.Count==5,"overflow cannot reorder");
		BackpackPage=0;RefreshDisplayedSlots();inventoryUiClock=0;Input.MousePosition=Center(0);UpdateTooltip();Check(InventoryActionHint.StartsWith("Equip"),"hover gives immediate action hint");
		int beforeFastClick=connection.Sent.Count;Input.MousePosition=Center(0);Input.Left=Input.Released=true;Input.Held=false;HandleItemInput();Input.Left=Input.Released=false;
		Check(connection.Sent.Count==beforeFastClick+1 && !inventoryGesture.Active,"same-frame pressed+released click dispatches once and completes");
		inventory["log"]=1;authoritativeBagSlots[4]="log";RefreshDisplayedSlots();SelectedItem="log";selectedItemSlot=4;
		Press(Center(4));Hold(Center(4)+new Vector2(5,0));Check(SelectedItem=="log" && selectedItemSlot==4,"potential gesture keeps pending Use below drag threshold");
		Hold(Center(10));Check(SelectedItem=="" && selectedItemSlot==-1,"real drag clears pending Use and stale source hint");Release(Center(10));
		Check(connection.Sent.Count==beforeFastClick+2,"selected log drag sends only reorder, never use/combine");
		using(var packet=JsonDocument.Parse(connection.Sent[^1])) Check(packet.RootElement.GetProperty("type").GetString()=="reorder","selected log drag only reorders");
		SelectedItem="log";selectedItemSlot=4;var changedSlots=(string[])authoritativeBagSlots.Clone();changedSlots[4]="";changedSlots[10]="log";
		using(var snapshot=JsonDocument.Parse("{\"bagSlots\":"+JsonSerializer.Serialize(changedSlots)+"}")) ReadBagSnapshot(snapshot.RootElement);
		Check(SelectedItem=="" && selectedItemSlot==-1,"accepted placement change cancels stale pending Use selection");
		SelectedItem="log";selectedItemSlot=-1;inventory["log"]=0;
		using(var snapshot=JsonDocument.Parse("{}")) ReadBagSnapshot(snapshot.RootElement);
		Check(SelectedItem=="" && selectedItemSlot==-1,"older snapshot inventory loss also clears pending Use");
		int beforeTabs=connection.Sent.Count;Input.MousePosition=new(JournalToggleX,JournalToggleY);Input.Left=true;HandleItemInput();Input.Left=false;
		Check(JournalOpen && !SkillsOpen && SlotUnderPointer()==-1,"actual Journal tab hides Bag targets");
		Input.MousePosition=Center(0);Input.Left=true;HandleItemInput();Input.Left=false;Input.Released=true;HandleItemInput();Input.Released=false;
		Check(connection.Sent.Count==beforeTabs,"hidden Journal slot sends no packet");
		Ui.Editing=true;Input.J=Input.K=true;HandleItemInput();Input.J=Input.K=false;Check(JournalOpen && !SkillsOpen,"text focus captures both J and K");Ui.Editing=false;
		Input.K=true;HandleItemInput();Input.K=false;Check(SkillsOpen && !JournalOpen,"K selects Skills exclusively");
		Input.J=true;HandleItemInput();Input.J=false;Check(JournalOpen && !SkillsOpen,"J selects Journal exclusively");
		SetSkillsOpen(false);Vector4 objective=HudLayout.Calculate(HudWidth,HudHeight).Objective;Input.MousePosition=new(objective.X+5,objective.Y+5);Input.Left=true;HandleItemInput();Input.Left=false;
		Check(JournalOpen && connection.Sent.Count==beforeTabs,"objective click opens Journal locally");SetSkillsOpen(false);
		Console.WriteLine("Actual held/released backpack threshold, swap/holes, cancellation, equipment hints, overflow and hover checks passed.");
	}
	public void CheckDispatch()
	{
		static void Check(bool ok,string what) {if(!ok) throw new Exception(what);}
		Connected=true;connection=new();itemHudReady=true;HudWidth=2560;HudHeight=1421;
		backpackLayout=InventoryUiLogic.Layout(HudWidth,HudHeight);
		foreach(string item in new[]{"bronze_pickaxe","bronze_sword","log","coin","copper_sword","bread","bread","bread"}) displayedSlots.Add(new(item,1));
		Vector4 bread=backpackLayout.Slot(5);Input.MousePosition=new(bread.X+bread.Z/2,bread.Y+bread.W/2);Input.Left=true;
		Check(HandleItemInput(),"backpack click consumed");
		Check(connection.Sent.Count==0,"press and held item never dispatch before release");
		Input.Left=false;Input.Held=true;HandleItemInput();Check(connection.Sent.Count==0,"held without a new press is not a release");
		Input.Held=false;Input.Released=true;HandleItemInput();Input.Released=false;
		Check(CommandSequence==1 && connection.Sent.Count==1,"left food click sends once");
		using(var packet=JsonDocument.Parse(connection.Sent[0]))
		{
			var root=packet.RootElement;Check(root.GetProperty("type").GetString()=="eat" && root.GetProperty("item").GetString()=="bread","actual leftclick encodes eat bread");
			Check(root.EnumerateObject().Count()==4,"eat packet has exactly v,type,seq,item");
		}
		Input.Left=false;Input.Right=true;HandleItemInput();Input.Right=false;
		Check(ContextOpen && contextActions[0].Label=="Eat","right-click food offers Eat first");
		Input.MousePosition=new(ContextX+30,ContextY+ContextHeaderHeight+ContextRowHeight/2);Input.Left=true;HandleItemInput();
		Check(!ContextOpen && CommandSequence==2 && connection.Sent.Count==2,"actual Eat menu selection dispatches one command");
		Check(SelectedItem=="","eating leaves no use selection");
		Input.Left=false;BuildSkillsHud();LayoutSkillsHud();
		int sent=connection.Sent.Count;
		Input.MousePosition=new(SkillsToggleX,SkillsToggleY);Input.Left=true;
		Check(HandleItemInput() && SkillsOpen,"actual skills tab opens");Input.Left=false;
		Check(connection.Sent.Count==sent,"tab switch sends no world packet");
		Vector4 hidden=backpackLayout.Slot(0);Input.MousePosition=new(hidden.X+5,hidden.Y+5);Input.Left=true;HandleItemInput();Input.Left=false;
		Check(connection.Sent.Count==sent && SlotUnderPointer()==-1,"hidden bag slot cannot equip");
		Input.Right=true;HandleItemInput();Input.Right=false;
		Check(!contextActions.Any(a=>a.Command=="equip" || a.Command=="drop"),"hidden slots cannot open item action menu");CloseContext();
		Vector4 mining=SkillRowRect(1);Input.MousePosition=new(mining.X+5,mining.Y+5);Input.Left=true;
		Check(HandleItemInput() && SelectedSkill=="mining" && connection.Sent.Count==sent,"real row selection is local only");Input.Left=false;
		Ui.Editing=true;Input.K=true;HandleItemInput();Check(SkillsOpen,"K captured while editing leaves tab unchanged");Ui.Editing=false;
		HandleItemInput();Input.K=false;Check(!SkillsOpen && connection.Sent.Count==sent,"uncaptured K toggles without world packet");
		Ui.Editing=true;Input.K=true;HandleItemInput();Check(!SkillsOpen,"K does not open from bag during text capture");Ui.Editing=false;Input.K=false;
		stations.Add(new(){Id=602,Name="Anvil"});hoverTarget=602;
		using(var world=JsonDocument.Parse(File.ReadAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../../game/assets/world/world.json"))))) ReadSkillsWorld(world.RootElement);
		OpenWorldMenu();Check(contextActions[0].Command=="recipes" && contextActions[0].Label=="Forge" && !contextActions.Any(a=>a.Command is "work" or "interact"),"a workbench menu opens its recipe window instead of listing forty recipes");
		Input.MousePosition=new(ContextX+30,ContextY+ContextHeaderHeight+ContextRowHeight*.5f);Input.Left=true;HandleItemInput();Input.Left=false;
		Check(RecipeOpen && RecipeStation==602 && connection.Sent.Count==sent,"the menu row opens the forge without a command");CloseStationRecipes();
		groundAvailable=interactionRayAvailable=true;hoverTarget=-1;minBounds=new(-40,-40);maxBounds=new(40,40);
		scenery.Add(new(){Id=50001,Name="Bank stone",Kind="scenery",Bounds=new(-1,-1,1,1)});
		OpenWorldMenu();Check(ContextTitle=="Bank stone" && contextActions.Count(a=>a.Command=="move")==1,"scenery menu keeps one explicit ground walk action");
		CloseContext();groundAvailable=interactionRayAvailable=false;
		scenery.Clear();interactionRayAvailable=true;SelectedItem="";
		scenery.Add(new(){Id=50000,Name="Woodland leaves",Examine="Low leaves shelter the forest floor.",Kind="prop",Bounds=new(-1,-1,1,1),Height=.3f});
		OpenWorldMenu();Check(ContextTitle=="Woodland leaves" && contextActions.Any(a=>a.Command=="world-examine" && a.Item.Contains("forest floor")),"small visible plants expose their own Examine through volume picking");
		CloseContext();interactionRayAvailable=false;scenery.Clear();
		OpenWorldMenu();Check(ContextTitle=="Sky" && contextActions.Any(a=>a.Command=="world-examine") && !contextActions.Any(a=>a.Command=="move"),"sky clicks retain Examine without an invalid walk action");CloseContext();
		resources.Add(new(){Id=10000,Kind="tree",Name="Woodland tree",Description="Mature timber, ready to cut.",Available=true});hoverTarget=10000;
		OpenWorldMenu();Check(ContextTitle=="Woodland tree" && contextActions.Any(a=>a.Command=="gather" && a.Target==10000) && contextActions.Any(a=>a.Command=="world-examine"),"every promoted tree offers named Chop and Examine actions");CloseContext();resources.Clear();
	}
	private sealed class Actor {public string Name="";public Vector3 Target;public Entity Entity,Arrow;}
	private Actor? CombatActor(ulong id)=>null;
	private static class terrainSurface{public static float Height(float x,float z)=>0;}
	private bool TryResident(int id,[System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Actor? resident)=>residents.TryGetValue(id,out resident);
	private sealed class Resource {public int Id;public string Kind="",Name="Tree",Description="Useful timber.",Yield="log";public bool Available,Depleted,CanopyHidden;public Vector3 Position;public float PickHalfX=.9f,PickHalfZ=.9f,PickHeight=1.5f,TrunkHalfX=.55f,TrunkHalfZ=.55f,TrunkHeight=2;}
	private static string GatherVerb(string kind)=>kind switch {"tree"=>"Chop","fish"=>"Fish",_=>"Mine"};
	private static string SpentText(string kind)=>"Regrowing...";
	private static bool DescribeFoe(int id,out string title,out string description,out bool alive){title=description="";alive=false;return false;}
	private sealed class Station {public int Id;public string Name="",Description="";}
	private readonly List<Resource> resources=new();private readonly Dictionary<int,Resource> resourcesById=new();private readonly List<Station> stations=new();private readonly Dictionary<int,Actor> actors=new();
	private int InsideHouseId;
	private Actor guide=new(),slime=new();private Actor? warden;private int guideId,slimeId,wardenId,hoverTarget,PlayerId,sequence;
	private bool slimeAlive,WardenAlive,CameraDragging,Connected,AutoReconnectPending,SessionOpen,MapExpanded,UiHidden;
	private bool WorldLabelsVisible=>!MapExpanded && !SessionOpen && !GearOpen && !AppearanceOpen && !SuppliesOpen;
	public int CommandSequence,Experience,Coins;
	public OathmereClient(){tooltipTitle=new(Ui.NextId++);tooltipText=new(Ui.NextId++);}
	private float HudWidth=1280,HudHeight=720,minimapLayoutWidth;
	private bool CompactHud=>HudLayout.Calculate(HudWidth,HudHeight).Compact;
	private Entity vitalsPanel,playerNameText,topPanel,adventurePanel,statusText,titleText,adventureText,healthTrack,healthFill,weaponSocket;
	private void LayoutHud(float width,float height){HudWidth=width;HudHeight=height;LayoutItemHud();LayoutActivityHud();LayoutWardrobeHud();LayoutStoriesHud();}
	private static bool TrySocialLabel(out int id){id=0;return false;}
	private static bool TrySocialPlayer(out int id){id=0;return false;}
	private readonly SocialState social=new();
	private static void GreetPlayer(int id)=>throw new Exception("Unexpected social dispatch");
	private static void InvitePlayer(int id)=>throw new Exception("Unexpected social dispatch");
	private static void ToggleMuted(int id)=>throw new Exception("Unexpected social dispatch");
	private string WardenAttackPhase="idle";
	private bool WardenLocalThreat;
	private bool socialReady,ribbonShown;private ChatDockLayout socialDock;public float StopActionX,StopActionY;
	// Social partial double the conversation reads: the log's speaker colour
	private static readonly Vector4 NearSpeaker=new(207/255f,194/255f,179/255f,1);
	private float WardenAttackRemaining,SocialChatCanvasExtraHeight;
	private Vector2 minBounds,maxBounds;
	private Entity canvas,statsPanel,journalText,healthText,questText,inventoryText,hoverText,nameBox,coinsText;
	private string JournalObjective="",CurrentAction="idle",RecoveryFeedback="";
	private int Health=100,MaxHealth=100,Bread,AdventureStage,ContractsCompleted;
	private static void BuildPlayerHeader(){}
	private static void LayoutPlayerHeader(){}
	private static void StyleTab(Entity entity,bool selected){}
	// Ember HUD shell partial doubles: the tracker rail and hidden-UI canvas belong to OathmereHudShell.cs.
	private static void StyleProgressBar(Entity track,Entity fill){}
	private Vector4 TrackerRect()=>HudLayout.Calculate(HudWidth,HudHeight).Objective;
	// The tracker's text rows stand in as adventureText, the binding they replace.
	private void SetTrackerActive(bool active)=>adventureText.SetActive(active);
	private Entity hiddenCanvas;
	private static void StylePrimary(Entity entity){}
	// Ember backpack skin doubles (OathmereHudTheme.cs): wells, hairlines, drop target, use pill and glyph close.
	public readonly Dictionary<uint,(bool Hover,bool Selected)> BagWellStyles=new();
	private void StyleBagWell(Entity well,bool hover,bool selected)=>BagWellStyles[well.Id]=(hover,selected);
	private static void StyleTitleRule(Entity rule,bool towardsRight){}
	private static void StyleForgeBoard(Entity panel,bool ringOutside){}
	private static void StyleDialogueSlab(Entity panel){}
	public readonly Dictionary<uint,(float Size,bool Quiet,string Key,float Badge)> DialogueRowStyles=new();
	private void StyleDialogueRow(Entity entity,float size,bool quiet,string key="",float badge=0)=>DialogueRowStyles[entity.Id]=(size,quiet,key,badge);
	private static void StyleStatTile(Entity image){}
	private static void StyleDropTarget(Entity image){}
	private static void StyleUsePill(Entity image){}
	private static Entity GlyphButton(string glyph)=>new(Ui.NextId++);
	private static void UpdateHudSkins(){}
	private static void SetHudActive(Entity entity,bool active)=>entity.SetActive(active);
	private static void SetHudInteractable(Entity entity,bool enabled)=>Ui.SetInteractable(entity,enabled);
	private static Entity FramedPanel(Vector2 a,float x,float y,float w,float h)=>new(Ui.NextId++);
	private static readonly Vector4 Gold=Vector4.One,Cream=Vector4.One,Ink=Vector4.One;
	private ServerConnection? connection;
	private readonly Notice commandNotice=new();private sealed class Notice {public void Show(string text){}}
	private static string Text(JsonElement e,string key)=>e.GetProperty(key).GetString()!;
	private static int Integer(JsonElement e,string key)=>e.GetProperty(key).GetInt32();
	private static float Number(JsonElement e,string key)=>e.GetProperty(key).GetSingle();
	private static Vector3 Position(JsonElement e)=>new(Number(e,"x"),0,Number(e,"z"));
	private static string Quote(string value)=>JsonSerializer.Serialize(value);
	private static void Place(Entity e,Vector2 a,float x,float y,float w,float h){Ui.PlaceWrites[e.Id]=Ui.PlaceWrites.GetValueOrDefault(e.Id)+1;}
	private static void Track(Entity e,float size,float em){Ui.SetFontSize(e,size);Ui.SetTextLetterSpacing(e,size*em);}
	private static Entity TextElement(Vector2 a,float x,float y,float w,float h,string t,float size,Vector4 color){Entity entity=new(Ui.NextId++);Ui.SetFontSize(entity,size);Ui.SetText(entity,t);return entity;}
	private static Entity Button(string t,Vector2 a,float x,float y,float w,float h)=>new(Ui.NextId++);
	private static Entity Panel(Vector2 a,float x,float y,float w,float h)=>new(Ui.NextId++);
	private static WorldLabel Label(float size)=>new();
	private static void DestroyOwned(Entity e){}
	private static bool ShowTarget(int id,Vector3 p)=>false;
	private bool PointerOnHud() {HudLayout l=HudLayout.Calculate(HudWidth,HudHeight);return PointerOnWardrobe() || ActivityContainsPointer() || new[]{l.Sidebar,l.Map,l.Region,l.Objective,l.Bottom}.Any(r=>Contains(r,HudPointer));}
	private static bool groundAvailable;
	private static bool TryGround(Vector2 p,out Vector2 ground) {ground=default;return groundAvailable;}
	private static bool interactionRayAvailable;
	private static bool TryInteractionRay(out Vector3 origin,out Vector3 direction){origin=new(0,.1f,10);direction=-Vector3.UnitZ;return interactionRayAvailable;}
	private static float TerrainDistance(Vector3 origin,Vector3 direction)=>float.PositiveInfinity;
	private static float InteractionGroundHeight(float x,float z)=>0;
	private void Pick(){hoverScenery=null;if(hoverTarget>0&&(resources.Any(value=>value.Id==hoverTarget)||stations.Any(value=>value.Id==hoverTarget)||hoverTarget==guideId||hoverTarget==slimeId||hoverTarget==wardenId||groundItems.ContainsKey(hoverTarget)))return;if(TryInteractionRay(out Vector3 origin,out Vector3 direction)&&TryPickWorldVolume(origin,direction,out WorldPick hit)){hoverScenery=hit.Scenery;hoverTarget=hit.Target;}}
	// The other suites retain their existing external-world boundary. Recipe tests
	// record the base request here; specialty requests use the linked real sender.
	private void SendCommand(string t,int target=0,Vector2 ground=default,int count=1){if(!(RecipeOpen||recordContextCommands) || !Connected || connection==null)return;CommandSequence=++sequence;string extra=t=="move" ? ",\"x\":"+ground.X.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"z\":"+ground.Y.ToString(System.Globalization.CultureInfo.InvariantCulture) : target>0 ? ",\"target\":"+target+(count>1 ? ",\"count\":"+count : "") : "";connection.Send("{\"v\":1,\"type\":"+Quote(t)+",\"seq\":"+sequence+extra+"}");}
	private int conversationCancellations;
	private void CancelConversationFacing()=>conversationCancellations++;
	private void Leave(string reason)=>throw new Exception(reason);
	private void LoseConnection(string reason)=>Leave(reason);
}

namespace AetherCore
{
	public enum UiScaleMode {ConstantPixel,ScaleWithReference}
	public enum UiHAlign {Left,Center,Right}
	public enum UiGradient {None,Linear,Radial}
	public enum UiImageShape {Rect,Circle,Polygon,Ring}
	public enum UiVAlign {Top,Middle,Bottom}
	public record struct Entity(uint Id) {public string Name {get;set;}=""; public Vector3 Position {get;set;} public Vector3 EulerDegrees {get;set;} public void Destroy(){} public bool IsValid=>Id!=0;public bool ActiveInHierarchy=>IsValid&&Visibility.GetValueOrDefault(Id,true);public static readonly Dictionary<uint,bool> Visibility=new();public static readonly Dictionary<uint,List<Entity>> Children=new();public int ChildCount=>Children.TryGetValue(Id,out var children) ? children.Count : 0;public Entity GetChild(int index)=>Children[Id][index];public void SetActive(bool b){Visibility[Id]=b;}}
	public static class World
	{
		public static readonly HashSet<uint> InvalidEntities=new();
		public static bool IsValid(Entity entity)=>entity.IsValid && !InvalidEntities.Contains(entity.Id);
	}
	public static class MeshRenderer
	{
		private static readonly Dictionary<uint,bool> visible=new();
		public static bool GetVisible(Entity entity)=>entity.IsValid && visible.GetValueOrDefault(entity.Id,true);
		public static void SetVisible(Entity entity,bool value)=>visible[entity.Id]=value;
	}
	public enum Key {Escape,K,J,M,Up,Down,Home,End,Enter,Num1,Num2,Num3,Keypad1,Keypad2,Keypad3}
	public enum MouseButton {Left,Right}
	public static class Input
	{
		public static Vector2 MousePosition,ScrollDelta;public static bool Left,Right,K,J,Held,Released,Escape;
		public static readonly HashSet<Key> PressedKeys=new();
		public static bool IsKeyPressed(Key key)=>PressedKeys.Contains(key)||(key==Key.K ? K : key==Key.J ? J : key==Key.Escape && Escape);
		public static bool IsMousePressed(MouseButton button)=>button==MouseButton.Left ? Left : Right;
		public static bool IsMouseDown(MouseButton button)=>button==MouseButton.Left && (Held || Left);
		public static bool IsMouseReleased(MouseButton button)=>button==MouseButton.Left && Released;
	}
	public sealed class ServerConnection {public readonly List<string> Sent=new();public string LastError="";public bool Send(string packet){Sent.Add(packet);return true;}}
	public static class Scene {public static Entity Instantiate(string prefab)=>new(Ui.NextId++);}
	public static class Particles {public static void Burst(Entity entity,int count){}}
	public sealed class WorldLabel {public void Track(Vector3 p,string text){}public void Destroy(){}}
	public static class Camera
	{
		public static readonly Dictionary<uint,Entity> RenderRoots=new();
		public static int RenderRootWrites;
		public static Vector2 WorldToScreen(Vector3 p)=>default;
		public static void SetRenderRoot(Entity camera,Entity root=default){RenderRoots[camera.Id]=root;RenderRootWrites++;}
		public static Entity GetRenderRoot(Entity camera)=>RenderRoots.GetValueOrDefault(camera.Id);
	}
	public static partial class Ui
	{
		public static Vector2 CanvasPhysicalSize=new(1280,720);
		public static float DisplayScale=1;
		public static float GetDisplayScale()=>DisplayScale;
		private static readonly Dictionary<uint,(UiScaleMode Mode,Vector2 Reference)> Scaling=new();
		public static bool SetCanvasScaling(Entity entity,UiScaleMode mode,Vector2 reference){Scaling[entity.Id]=(mode,reference);return true;}
		public static float GetCanvasScale(Entity entity)=>Scaling.TryGetValue(entity.Id,out var config) && config.Mode==UiScaleMode.ScaleWithReference ? MathF.Min(CanvasPhysicalSize.X/config.Reference.X,CanvasPhysicalSize.Y/config.Reference.Y) : 1;
		public static Vector2 GetCanvasSize(Entity entity)=>CanvasPhysicalSize/GetCanvasScale(entity);
		public static readonly Dictionary<uint,int> TextWrites=new(),PlaceWrites=new();
		public static readonly Dictionary<uint,string> TextValues=new();
		public static bool Editing;public static bool IsEditing(Entity entity)=>Editing;
		public static Entity CreateImage(Entity parent)=>new(NextId++);public static Entity CreateText(Entity parent,string text)=>new(NextId++);
		public static uint NextId=1;public static uint? Activated;
		public static Entity CreateCanvas()=>new(NextId++);public static void ClearFocus()=>Editing=false;
		public static bool SetCanvasSortBias(Entity canvas,int sortBias)=>true;
		public static bool WasActivated(Entity entity)=>Activated.HasValue && entity.Id==Activated.Value;
		public static void SetImageColor(Entity e,Vector4 c){}public static void SetImagePixelArt(Entity e,bool b){}
		public static readonly Dictionary<uint,float> FontSizes=new(),LineHeights=new();
		public static void SetFontSize(Entity e,float size)=>FontSizes[e.Id]=size;
		public static bool SetTextLineHeight(Entity e,float height){LineHeights[e.Id]=height;return e.IsValid;}
		// Measurement follows the entity's own font (SemiBold and the heading run wider than Regular) and tracking, as the engine does
		public static readonly Dictionary<uint,string> Fonts=new();public static readonly Dictionary<uint,float> Spacings=new();
		public static float MeasureTextWidth(Entity e,string text)=>!e.IsValid ? -1 : text.Split('\n').Select(line=>line.Sum(c=>FontSizes.GetValueOrDefault(e.Id,14)*(c=='W' ? .95f : c=='i' ? .25f : .55f)*FontWidth(Fonts.GetValueOrDefault(e.Id,""))+Spacings.GetValueOrDefault(e.Id))).DefaultIfEmpty(0).Max();
		private static float FontWidth(string font)=>font=="SourceSans3-SemiBold" ? 1.1f : font=="Metamorphous" ? 1.3f : 1;
		public static void SetText(Entity e,string text){TextWrites[e.Id]=TextWrites.GetValueOrDefault(e.Id)+1;TextValues[e.Id]=text;}
		public static void SetFont(Entity e,string font)=>Fonts[e.Id]=font;public static void SetTextWrap(Entity e,bool wrap){}
		public static void SetClip(Entity e,bool enabled,float padding=0){}
		public static void SetTextAlign(Entity e,UiHAlign horizontal,UiVAlign vertical){}
		public static readonly Dictionary<uint,string> Textures=new();public static readonly Dictionary<uint,UiImageShape> Shapes=new();
		public static void SetImageTexture(Entity e,string text)=>Textures[e.Id]=text;public static void SetTextColor(Entity e,Vector4 c){}public static void SetInteractable(Entity e,bool enabled){}
		public static void SetImageCornerRadius(Entity e,float radius){}
		// Ember gear board doubles: shading calls only paint, so the dispatch checks ignore them.
		public static void SetImageGradient(Entity e,UiGradient kind,Vector4 start,Vector4 end,float angleDegrees=180f){}
		public static void SetImageGradient(Entity e,UiGradient kind,Vector4 start,Vector4 middle,Vector4 end,float middleStop=.5f,float angleDegrees=180f){}
		public static void SetImageStroke(Entity e,float width,Vector4 color){}
		public static void SetImageShadow(Entity e,Vector4 color,Vector2 offset,float blur,float spread=0f,bool inset=false){}
		public static void SetImageShape(Entity e,UiImageShape shape,Vector4 parameters=default)=>Shapes[e.Id]=shape;
		public static readonly Dictionary<uint,Entity> ImageCameras=new();public static readonly Dictionary<uint,(float Width,Vector4 Color)> Outlines=new();
		public static void SetImageCamera(Entity e,Entity camera=default)=>ImageCameras[e.Id]=camera;
		public static void SetTextOutline(Entity e,float width,Vector4 color)=>Outlines[e.Id]=(width,color);
		public static readonly Dictionary<uint,TextColorRun[]> RunColors=new();
		public static void SetTextShadow(Entity e,Vector4 color,Vector2 offset){}
		public static void SetTextRunColors(Entity e,ReadOnlySpan<TextColorRun> runs)=>RunColors[e.Id]=runs.ToArray();
		public static bool SetTextRunFonts(Entity e,ReadOnlySpan<TextFontRun> runs)=>e.IsValid;
		public static bool SetTextLetterSpacing(Entity e,float spacing){Spacings[e.Id]=spacing;return e.IsValid;}
		public static readonly Dictionary<uint,TextInlineImage[]> InlineImages=new();public static readonly Dictionary<uint,int> InlineImageHits=new();
		public static bool SetTextInlineImages(Entity e,ReadOnlySpan<TextInlineImage> images){InlineImages[e.Id]=images.ToArray();return e.IsValid;}
		public static int TextInlineImageAt(Entity e,Vector2 point)=>e.ActiveInHierarchy ? InlineImageHits.GetValueOrDefault(e.Id) : 0;
	}
	public readonly record struct TextInlineImage(int Codepoint,string Texture,bool PixelArt=false);
	public readonly record struct TextColorRun(int Start,int Length,Vector4 Color);
	public readonly record struct TextFontRun(int Start,int Length,string Font);
}
