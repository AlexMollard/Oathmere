using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	public string EquippedWeapon="", SelectedItem="", ContextTitle="", ContextActions="", HoverItem="";
	public int InventorySlotsUsed, PendingCoins, BackpackPage, GroundItemCount;
	public bool ContextOpen;
	public float ContextX, ContextY, ContextWidth, ContextHeight, FirstSlotX, FirstSlotY, WeaponX, WeaponY;
	public float SlotStepX,SlotStepY,BagCloseX,BagCloseY,UseCancelX,UseCancelY;
	public bool BackpackOpen,BackpackClosed,UsePillShown;
	private bool BackpackVisible=>!RecipeOpen && !SkillsOpen && !JournalOpen && (CompactHud ? BackpackOpen || GearOpen && !AppearanceOpen && !SuppliesOpen : !BackpackClosed || GearOpen || SuppliesOpen);
	// The desktop dock remembers being closed; gear and shop windows still bring it up, since items are dragged between them
	private bool BackpackCanClose=>BackpackVisible && (CompactHud ? BackpackOpen : !GearOpen && !SuppliesOpen);
	private void CloseBackpack(){CancelInventoryGesture();SelectedItem="";selectedItemSlot=-1;if(CompactHud)BackpackOpen=false;else SetBackpackClosed(true);}
	private void SetBackpackClosed(bool closed){if(BackpackClosed==closed)return;BackpackClosed=closed;SavePanels();}
	public float ContextHeaderHeight=32,ContextRowHeight=28;
	private Vector4 contextRect;
	private float contextHeaderHeight=32,contextRowHeight=28;
	public int ContextScroll,ContextVisibleRows;
	public int ContextSelectedIndex=-1;
	public bool ContextKeyboard;
	private Vector2 contextLastPointer;
	private Entity contextHint;
	private int contextHintRows;
	public string BackpackItems="";
	private sealed class ItemInfo
	{
		public string Id="",Name="",Description="",Icon="",EquipmentSlot="";
		public int Damage,Defense,Value,RequiredCombatLevel=1;
		public float Weight;
	}
	private sealed class SceneryInfo
	{
		public int Id,InteractionTarget;
		public string Name="",Examine="",Kind="";
		public Vector4 Bounds;
		public float Height=1.5f;
		public float? BaseY;
		public HouseShell? Shell;
	}
	private sealed class GroundDrop
	{
		public int Id,Count;
		public string Item="";
		public Vector3 Position;
		public Entity Icon;
		public WorldLabel Label=null!;
	}
	private readonly record struct MenuAction(string Label,string Command,string Item="",int Target=0,int Count=0,Vector2 Ground=default,int Slot=-1,string Equipment="weapon",string Hint="");
	public string ContextPreview="";
	private readonly Dictionary<string,ItemInfo> itemCatalog=new();
	private readonly Dictionary<string,int> inventory=new();
	private readonly List<SceneryInfo> scenery=new();
	private readonly Dictionary<int,GroundDrop> groundItems=new();
	private readonly UiTextureAssignmentCache<Entity> iconTextures=new();
	private readonly UiWidgetOwnership<Entity> hudWidgets=new(),contextWidgets=new();
	private readonly List<BackpackSlot> displayedSlots=new();
	private readonly List<MenuAction> contextActions=new();
	private readonly Entity[] slotBackground=new Entity[28],slotIcon=new Entity[28],slotCount=new Entity[28];
	// Last painted well state per slot (0 rest, 1 hover, 2 selected), so wells restyle only when it changes.
	private readonly int[] slotWellState=new int[28];
	private Entity weaponIcon,weaponText,bagPageText,bagPrevious,bagNext,tooltipPanel,tooltipTitle,tooltipText,contextPanel,contextHover,tooltipCanvas;
	private Entity iconTipCanvas,iconTipPanel,iconTipText;
	private Entity bagRuleLeft,bagRuleRight,bagClose,coinIcon,usePanel,useIcon,useText,useCancel;
	private string capacityCopy="",useCopy="";
	private BackpackLayout backpackLayout;
	private Vector2 contextGround;
	private bool itemHudReady;
	private bool contextClosedForResize;
	private string ItemName(string id) => itemCatalog.TryGetValue(id,out ItemInfo? info) ? info.Name : id;
	private readonly Dictionary<string,string> itemNames=new(),iconizedText=new();
	private readonly List<Entity> itemTextLabels=new(),contextItemLabels=new();
	private TextInlineImage[] itemInlineImages=[];
	// HUD copy names an item by its icon (ItemIconText); hovering the icon names it. Unknown items keep the name.
	private string ItemIcon(string id)=>itemCatalog.ContainsKey(id) && ItemIconText.Token(id) is {Length:>0} token ? token : ItemName(id);
	// Server-authored free text with whole item names drawn as icons. Memoised: several labels reset theirs every frame.
	private string ItemText(string text)
	{
		if(text.Length==0)return text;
		if(iconizedText.TryGetValue(text,out string? done))return done;
		if(iconizedText.Count>=128)iconizedText.Clear();
		return iconizedText[text]=ItemIconText.Iconize(text,itemNames);
	}
	// Every label that can show item copy carries the icon table, including those that only measure it.
	private Entity ItemTextLabel(Entity label,bool context=false){(context ? contextItemLabels : itemTextLabels).Add(label);Ui.SetTextInlineImages(label,itemInlineImages);return label;}
	private void ApplyItemIcons()
	{
		List<TextInlineImage> images=new();itemNames.Clear();iconizedText.Clear();
		for(int i=0;i<InventoryUiLogic.ItemOrder.Length;i++)
		{
			if(!itemCatalog.TryGetValue(InventoryUiLogic.ItemOrder[i],out ItemInfo? info))continue;
			itemNames[info.Id]=info.Name;if(info.Icon.Length>0)images.Add(new(ItemIconText.First+i,info.Icon));
		}
		itemInlineImages=images.ToArray();
		foreach(Entity label in itemTextLabels)Ui.SetTextInlineImages(label,itemInlineImages);
	}
	// The item whose icon is under the pointer in any shown HUD label, newest (topmost) first.
	private string ItemIconUnderPointer()
	{
		Vector2 pointer=Input.MousePosition;
		foreach(List<Entity> labels in new[]{contextItemLabels,itemTextLabels})
			for(int i=labels.Count-1;i>=0;i--){string item=ItemIconText.Item(Ui.TextInlineImageAt(labels[i],pointer));if(item.Length>0)return item;}
		return "";
	}
	private string ItemExamine(string id) => itemCatalog.TryGetValue(id,out ItemInfo? info) ? info.Description+$"\nValue {info.Value} coins / Weight {info.Weight:0.#}"+(info.Damage>0 ? $" / Damage {info.Damage}" : "")+(info.Defense>0 ? $" / Block {info.Defense}%" : "")+(info.RequiredCombatLevel>1 ? $"\nRequires Combat {info.RequiredCombatLevel}" : "") : "An unfamiliar item.";
	private void ReadItemsAndScenery(JsonElement root)
	{
		foreach(JsonElement item in root.GetProperty("items").EnumerateArray())
		{
			string id=Text(item,"id");
			if (!InventoryUiLogic.IsKnown(id)) continue;
			itemCatalog[id]=new() {Id=id,Name=Text(item,"name"),Description=Text(item,"description"),Icon=Text(item,"icon"),Damage=Integer(item,"attackDamage"),Value=Integer(item,"value"),Weight=Number(item,"weight")};
			if(item.TryGetProperty("equipmentSlot",out JsonElement equipment))itemCatalog[id].EquipmentSlot=equipment.GetString() ?? "";
			if(item.TryGetProperty("block",out JsonElement block))itemCatalog[id].Defense=block.GetInt32();
			if(item.TryGetProperty("requiredCombatLevel",out JsonElement required)) itemCatalog[id].RequiredCombatLevel=required.GetInt32();
		}
		ApplyItemIcons();
		HashSet<int> authoredIds=new();
		if(root.TryGetProperty("scenery",out JsonElement authored))foreach(JsonElement value in authored.EnumerateArray())
		{
			if(value.TryGetProperty("id",out JsonElement id))authoredIds.Add(id.GetInt32());
		}
		foreach(string key in new[]{"buildings","water","scenery"})
		{
			if (!root.TryGetProperty(key,out JsonElement values)) continue;
			foreach(JsonElement value in values.EnumerateArray())
			{
				// Navigation regions are fallbacks; authored visual bounds own their identity.
				if(key!="scenery" && value.TryGetProperty("id",out JsonElement regionId) && authoredIds.Contains(regionId.GetInt32()))continue;
				Vector4 bounds;
				if(value.TryGetProperty("minX",out _)) bounds=new(Number(value,"minX"),Number(value,"minZ"),Number(value,"maxX"),Number(value,"maxZ"));
				else
				{
					float radius=value.TryGetProperty("radius",out JsonElement r) ? r.GetSingle() : 1;
					float x=Number(value,"x"),z=Number(value,"z"); bounds=new(x-radius,z-radius,x+radius,z+radius);
				}
				string kind=value.TryGetProperty("kind",out JsonElement type) ? type.GetString() ?? key : key;
				if(kind=="buildings")kind="building";
				if(value.TryGetProperty("pickHalfX",out var halfX) && value.TryGetProperty("pickHalfZ",out var halfZ))
				{
					float x=Number(value,"x"),z=Number(value,"z");bounds=new(x-halfX.GetSingle(),z-halfZ.GetSingle(),x+halfX.GetSingle(),z+halfZ.GetSingle());
				}
				scenery.Add(new() {Id=value.TryGetProperty("id",out var id) ? id.GetInt32() : 0,InteractionTarget=ReadSceneryInteractionTarget(value,root),Name=Text(value,"name"),Kind=kind,Examine=value.TryGetProperty("examine",out JsonElement examine) ? examine.GetString() ?? "" : key=="water" ? "Willows trail their leaves over the quiet water. The mere cannot be crossed on foot." : "Stone and timber shelter the people of Willowmere.",Bounds=bounds,
					Height=value.TryGetProperty("pickHeight",out var height) ? height.GetSingle() : kind=="building" ? (value.TryGetProperty("wallHeight",out var wall) ? wall.GetSingle() : 2.6f)+1.35f : kind=="water" ? .04f : 1.5f,
					BaseY=value.TryGetProperty("pickBaseY",out var baseY) ? baseY.GetSingle() : null,
					Shell=value.TryGetProperty("pickShell",out var shell) ? new HouseShell(shell) : null});
			}
		}
		scenery.Sort((a,b)=>
		{
			if(a.Kind=="ground" && b.Kind!="ground") return 1;
			if(b.Kind=="ground" && a.Kind!="ground") return -1;
			return ((a.Bounds.Z-a.Bounds.X)*(a.Bounds.W-a.Bounds.Y)).CompareTo((b.Bounds.Z-b.Bounds.X)*(b.Bounds.W-b.Bounds.Y));
		});
	}
	private Entity ItemImage(Entity parent,bool hudOwned=true)
	{
		Entity icon=Ui.CreateImage(parent);if(hudOwned) hudWidgets.Own(icon);Ui.SetImageColor(icon,Vector4.One);Ui.SetImagePixelArt(icon,true);return icon;
	}
	private void BuildItemHud()
	{
		iconTextures.Clear();
		BuildPlayerHeader();
		// Ember forge backpack (RsBag): heading between ember hairlines, slot wells, coin and capacity footer.
		Ui.SetFont(journalText,HudTheme.HeadingFont);Ui.SetTextColor(journalText,HudTheme.Text);Ui.SetTextAlign(journalText,UiHAlign.Center,UiVAlign.Middle);
		Ui.SetTextWrap(journalText,false);Ui.SetTextShadow(journalText,new(0,0,0,1),new(0,-1));
		bagRuleLeft=Panel(Vector2.Zero,0,0,1,1);StyleTitleRule(bagRuleLeft,true);bagRuleRight=Panel(Vector2.Zero,0,0,1,1);StyleTitleRule(bagRuleRight,false);
		bagClose=GlyphButton(OathmereIcons.Close);
		for(int i=0;i<28;i++)
		{
			slotBackground[i]=hudWidgets.Own(Ui.CreateImage(canvas));StyleBagWell(slotBackground[i],false,false);slotWellState[i]=0;
			slotIcon[i]=ItemImage(canvas);
			slotCount[i]=TextElement(Vector2.Zero,0,0,30,16,"",13,HudTheme.CoinGold);Ui.SetFont(slotCount[i],HudTheme.BoldFont);Ui.SetTextWrap(slotCount[i],false);Ui.SetTextShadow(slotCount[i],new(0,0,0,1),new(0,1));
		}
		coinIcon=ItemImage(canvas);
		weaponIcon=ItemImage(canvas);
		weaponText=TextElement(Vector2.Zero,0,0,120,34,"Unarmed\nDamage 2",12,Cream);
		bagPageText=TextElement(Vector2.Zero,0,0,100,18,"",11,Gold);
		bagPrevious=Button("<",Vector2.Zero,0,0,22,18);bagNext=Button(">",Vector2.Zero,0,0,22,18);
		// RsInventory's use-mode banner over the world, beneath the XP pill and target frame.
		usePanel=Panel(Vector2.Zero,0,0,1,1);StyleUsePill(usePanel);useIcon=ItemImage(canvas);
		useText=TextElement(Vector2.Zero,0,0,1,1,"",14,HudTheme.Text);Ui.SetTextWrap(useText,false);Ui.SetClip(useText,true);Ui.SetTextAlign(useText,UiHAlign.Left,UiVAlign.Middle);
		useCancel=Button("Esc · cancel",Vector2.Zero,0,0,1,1);
		SetHudActive(usePanel,false);useIcon.SetActive(false);useText.SetActive(false);SetHudActive(useCancel,false);
		Entity gameplayCanvas=canvas;tooltipCanvas=hudWidgets.Own(Ui.CreateCanvas());ConfigureHudCanvas(tooltipCanvas);
		if(!Ui.SetCanvasSortBias(tooltipCanvas,10))throw new InvalidOperationException("Tooltip canvas layer is unavailable");
		// The item-icon name tip sits above the conversation and recipe layers (15), whose text shows icons too
		iconTipCanvas=hudWidgets.Own(Ui.CreateCanvas());ConfigureHudCanvas(iconTipCanvas);
		if(!Ui.SetCanvasSortBias(iconTipCanvas,22))throw new InvalidOperationException("Item name tip layer is unavailable");
		try {canvas=tooltipCanvas;tooltipPanel=FramedPanel(Vector2.Zero,0,0,260,94);tooltipTitle=TextElement(Vector2.Zero,0,0,240,22,"",15,Gold);tooltipText=TextElement(Vector2.Zero,0,0,240,82,"",13,Cream);
			canvas=iconTipCanvas;iconTipPanel=FramedPanel(Vector2.Zero,0,0,120,40);iconTipText=TextElement(Vector2.Zero,0,0,100,22,"",15,Gold);Ui.SetTextWrap(iconTipText,false);}
		finally {canvas=gameplayCanvas;}
		tooltipCanvas.SetActive(false);iconTipCanvas.SetActive(false);
		SetHudActive(tooltipPanel,false);tooltipTitle.SetActive(false);tooltipText.SetActive(false);
		BuildSkillsHud();BuildInventoryGestureHud();itemHudReady=true;LayoutItemHud();
	}
	private void LayoutItemHud()
	{
		if(!itemHudReady) return;
		if(inventoryGesture.Active) CancelInventoryGesture();
		backpackLayout=InventoryUiLogic.Layout(HudWidth,HudHeight);
		Vector4 panel=backpackLayout.Panel;
		HudLayout themeLayout=HudLayout.Calculate(HudWidth,HudHeight);
		void Rect(Entity entity,Vector4 rect)=>Place(entity,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);
		Rect(statsPanel,panel);
		Track(journalText,backpackLayout.TitleFont,HudTheme.TitleTracking);
		float titleWidth=Ui.MeasureTextWidth(journalText,"BACKPACK");titleWidth=titleWidth>0 ? titleWidth+4 : backpackLayout.TitleFont*7;
		Rect(journalText,backpackLayout.Title(titleWidth));Rect(bagRuleLeft,backpackLayout.LeftRule(titleWidth));Rect(bagRuleRight,backpackLayout.RightRule(titleWidth));
		Rect(bagClose,backpackLayout.Close);Vector4 close=HudScreen(backpackLayout.Close);BagCloseX=close.X+close.Z/2;BagCloseY=close.Y+close.W/2;
		Vector4 vitals=themeLayout.Vitals;
		Rect(healthText,new(vitals.X+48,vitals.Y+24,vitals.Z-60,16));Ui.SetFontSize(healthText,13);Ui.SetTextWrap(healthText,false);
		questText.SetActive(false);weaponText.SetActive(false);
		Rect(coinIcon,backpackLayout.CoinIcon);
		Rect(coinsText,backpackLayout.Coins);Ui.SetFontSize(coinsText,backpackLayout.FooterFont);Ui.SetTextColor(coinsText,HudTheme.CoinGold);Ui.SetTextAlign(coinsText,UiHAlign.Left,UiVAlign.Middle);
		Rect(inventoryText,backpackLayout.Capacity);Ui.SetFontSize(inventoryText,backpackLayout.FooterFont);Ui.SetTextColor(inventoryText,HudTheme.Muted);Ui.SetTextAlign(inventoryText,UiHAlign.Right,UiVAlign.Middle);Ui.SetTextWrap(inventoryText,false);
		Rect(weaponIcon,backpackLayout.Weapon);
		for(int i=0;i<28;i++)
		{
			Rect(slotBackground[i],backpackLayout.Slot(i));Rect(slotIcon[i],backpackLayout.Icon(i));
			Rect(slotCount[i],backpackLayout.Count(i));Ui.SetFontSize(slotCount[i],backpackLayout.CountFont);Ui.SetTextAlign(slotCount[i],UiHAlign.Left,UiVAlign.Top);
		}
		Rect(bagPageText,backpackLayout.PageText);Ui.SetFontSize(bagPageText,12);Ui.SetTextAlign(bagPageText,UiHAlign.Center,UiVAlign.Middle);
		Rect(bagPrevious,backpackLayout.PagePrevious);Rect(bagNext,backpackLayout.PageNext);
		Vector4 first=backpackLayout.Slot(0);FirstSlotX=(first.X+first.Z/2)*HudScale;FirstSlotY=(first.Y+first.W/2)*HudScale;
		WeaponX=(backpackLayout.Weapon.X+backpackLayout.Weapon.Z/2)*HudScale;WeaponY=(backpackLayout.Weapon.Y+backpackLayout.Weapon.W/2)*HudScale;
		SlotStepX=backpackLayout.StepX*HudScale;SlotStepY=backpackLayout.Cell*HudScale;
		LayoutSkillsHud();
		LayoutPlayerHeader();UpdateDockVisibility();
	}
	private void SetIcon(Entity entity,string item)
	{
		bool present=itemCatalog.TryGetValue(item,out ItemInfo? info);entity.SetActive(present);
		if(present) iconTextures.Assign(entity,info!.Icon,Ui.SetImageTexture);
	}
	private void UpdateItemHud()
	{
		int total=InventoryUiLogic.SlotCount(inventory);
		int pages=(int)Math.Max(1,((long)total+27)/28);BackpackPage=Math.Clamp(BackpackPage,0,pages-1);
		RefreshDisplayedSlots();
		// The armed Use item lights its own authoritative slot, not every copy of the item.
		int selectedSlot=SelectedItem.Length==0 ? -1 : selectedItemSlot>=0 ? BackpackPage==0 ? selectedItemSlot : -1 : displayedSlots.FindIndex(slot=>slot.Item==SelectedItem);
		for(int i=0;i<28;i++)
		{
			string item=displayedSlots[i].Item;
			SetIcon(slotIcon[i],item);Ui.SetText(slotCount[i],displayedSlots[i].Count>1 ? CompactCount(displayedSlots[i].Count) : "");
			bool source=inventoryGesture.Active && !DragFromEquipment && DragSourceSlot==i;
			bool hover=!ContextOpen && !InventoryDragging && item.Length>0 && Contains(backpackLayout.Slot(i),HudPointer);
			int well=i==selectedSlot && item.Length>0 ? 2 : hover && !source ? 1 : 0;
			if(slotWellState[i]!=well){slotWellState[i]=well;StyleBagWell(slotBackground[i],well==1,well==2);}
			Ui.SetImageColor(slotIcon[i],source && InventoryDragging ? new(1,1,1,.35f) : Vector4.One);
			slotBackground[i].SetActive(BackpackVisible);slotIcon[i].SetActive(BackpackVisible && item.Length>0);slotCount[i].SetActive(BackpackVisible);
		}
		SetHudActive(statsPanel,BackpackVisible);journalText.SetActive(BackpackVisible);Ui.SetText(journalText,"BACKPACK");weaponText.SetActive(false);
		bagRuleLeft.SetActive(BackpackVisible);bagRuleRight.SetActive(BackpackVisible);SetHudActive(bagClose,BackpackCanClose);
		BackpackItems=string.Join("|",displayedSlots.ConvertAll(slot=>slot.Item));
		SetIcon(weaponIcon,EquippedWeapon);
		Ui.SetImageColor(weaponIcon,InventoryDragging && DragFromEquipment && draggedEquipmentSlot=="weapon" ? new(1,1,1,.35f) : Vector4.One);
		Ui.SetText(weaponText,EquippedWeapon.Length>0 ? ItemIcon(EquippedWeapon)+"\nEquipped" : "Unarmed\nWeapon slot");
		Ui.SetText(bagPageText,pages>1 ? $"{BackpackPage+1}/{pages}"+(BackpackPage>0 ? " / no drag" : "") : "");
		SetHudActive(bagPrevious,BackpackVisible && pages>1);SetHudActive(bagNext,BackpackVisible && pages>1);bagPageText.SetActive(BackpackVisible && pages>1);inventoryText.SetActive(pages==1 && BackpackVisible);coinsText.SetActive(pages==1 && BackpackVisible);
		SetIcon(coinIcon,"coin");if(pages>1 || !BackpackVisible)coinIcon.SetActive(false);
		Ui.SetText(coinsText,PendingCoins>0 ? $"{CompactCount(Coins)} +{CompactCount(PendingCoins)} held" : CompactCount(Coins));
		string capacity=$"{InventorySlotsUsed} / 28";
		if(capacity!=capacityCopy){capacityCopy=capacity;Ui.SetText(inventoryText,capacity);Ui.SetTextRunColors(inventoryText,[new TextColorRun(0,capacity.IndexOf(' '),HudTheme.Text)]);Ui.SetTextRunFonts(inventoryText,[new TextFontRun(0,capacity.IndexOf(' '),HudTheme.BoldFont)]);}
		if(SelectedItem.Length>0) Ui.SetText(hoverText,"Use "+ItemIcon(SelectedItem)+" on another item or the world / Esc: cancel");
		UpdateUsePill();
		foreach(GroundDrop drop in groundItems.Values)
		{
			Vector2 screen=Camera.WorldToScreen(drop.Position+Vector3.UnitY*.35f);
			bool show=Connected && WorldLabelsVisible && screen.X>=0 && screen.Y>=0;
			drop.Icon.SetActive(show);if(show) Place(drop.Icon,Vector2.Zero,hudViewport.ScreenToCanvas(screen).X-10,hudViewport.ScreenToCanvas(screen).Y-10,20,20);
			drop.Label.Track(drop.Position+Vector3.UnitY*.7f,show && ShowTarget(drop.Id,drop.Position) ? ItemName(drop.Item)+(drop.Count>1 ? $" x{drop.Count}" : "") : "");
		}
		UpdateTooltip();
		UpdateSkillsHud();
		UpdateInventoryGestureHud();
		LayoutPlayerHeader();UpdateDockVisibility();
	}
	private bool Contains(Vector4 rect,Vector2 point)=>point.X>=rect.X && point.Y>=rect.Y && point.X<rect.X+rect.Z && point.Y<rect.Y+rect.W;
	private Vector4 usePillRect;
	private void UpdateUsePill()
	{
		UsePillShown=SelectedItem.Length>0 && Connected && !CompactFullModal && !MapExpanded && !DialogueOpen;
		SetHudActive(usePanel,UsePillShown);useText.SetActive(UsePillShown);SetHudActive(useCancel,UsePillShown);
		if(!UsePillShown){useIcon.SetActive(false);usePillRect=default;UseCancelX=UseCancelY=0;return;}
		string name=ItemIcon(SelectedItem),copy="Use "+name+" on...";
		if(copy!=useCopy){useCopy=copy;Ui.SetText(useText,copy);Ui.SetTextRunColors(useText,[new TextColorRun(4,System.Text.Encoding.UTF8.GetByteCount(name),HudTheme.Accent)]);}
		float width=Ui.MeasureTextWidth(useText,copy);
		UsePillLayout pill=UsePillLayout.For(HudLayout.Calculate(HudWidth,HudHeight),width>0 ? width+4 : copy.Length*8);usePillRect=pill.Panel;
		void Rect(Entity entity,Vector4 rect)=>Place(entity,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);
		Rect(usePanel,pill.Panel);Rect(useIcon,pill.Icon);Rect(useText,pill.Text);Rect(useCancel,pill.Cancel);SetIcon(useIcon,SelectedItem);
		Vector4 cancel=HudScreen(pill.Cancel);UseCancelX=cancel.X+cancel.Z/2;UseCancelY=cancel.Y+cancel.W/2;
	}
	private bool UsePillContainsPointer()=>UsePillShown && Contains(usePillRect,HudPointer);
	private int SlotUnderPointer()
	{
		if(!BackpackVisible)return -1;
		if(MapExpanded || SessionOpen || AppearanceOpen || SuppliesOpen || SkillsOpen || JournalOpen) return -1;
		for(int i=0;i<displayedSlots.Count;i++) if(displayedSlots[i].Item.Length>0 && Contains(backpackLayout.Slot(i),HudPointer)) return i;
		return -1;
	}
	private bool tooltipShowing;
	private int tooltipScroll;
	private string tooltipCopy="";
	private float tooltipWidth;
	private readonly List<string> tooltipBodyLines=new(),tooltipTitleLines=new();
	private void UpdateTooltip()
	{
		int slot=SlotUnderPointer();HoverItem=slot>=0 ? displayedSlots[slot].Item : !CompactOverlay && Contains(backpackLayout.Weapon,HudPointer) ? EquippedWeapon : "";
		string gearSlot=EquipmentSlotUnderPointer();if(GearOpen && gearSlot.Length>0 && Contains(wardrobeLayout.Board,HudPointer))HoverItem=EquipmentAt(gearSlot);
		if(HoverItem!=previousHover || slot!=previousHoverSlot) {previousHover=HoverItem;previousHoverSlot=slot;hoverStarted=inventoryUiClock;tooltipScroll=0;}
		InventoryActionHint=HoverItem.Length==0 || ContextOpen || inventoryGesture.Active ? "" : (slot<0 ? "Unequip" : InventoryUiLogic.IsEquipment(HoverItem) ? "Equip" : InventoryUiLogic.IsFood(HoverItem) ? "Eat" : "Use")+" "+ItemIcon(HoverItem)+" / right-click for more";
		if(InventoryActionHint.Length>0) Ui.SetText(hoverText,InventoryActionHint);
		IconTooltip=HoverItem.Length==0 && !inventoryGesture.Active && !UiHidden ? ItemNameTip() : "";iconTipCanvas.SetActive(IconTooltip.Length>0);
		bool show=HoverItem.Length>0 && !DialogueCoversHud && !MapExpanded && !SessionOpen && !AppearanceOpen && !SuppliesOpen && !ContextOpen && !inventoryGesture.Active && inventoryUiClock-hoverStarted>=.3f;
		// A worn piece on the Gear board gets RsGear's item card instead of the plain tooltip
		bool card=show && GearOpen && gearSlot.Length>0 && Contains(wardrobeLayout.Board,HudPointer);
		SetHudActive(tooltipPanel,show && !card);tooltipTitle.SetActive(show && !card);tooltipText.SetActive(show && !card);tooltipCanvas.SetActive(show);
		ShowGearCard(card ? gearSlot : "");
		tooltipShowing=show;if(!show || card) return;
		float width=MathF.Min(316,HudWidth-16);
		string copy=ItemText(ItemExamine(HoverItem))+(inventory.TryGetValue(HoverItem,out int amount) ? amount>1 ? $"\n\nCarrying {amount}" : "" : "\n\nEquipped");
		Ui.SetFontSize(tooltipTitle,16);Ui.SetFontSize(tooltipText,14);
		if(Ui.MeasureTextWidth(tooltipTitle,"M")<0 || Ui.MeasureTextWidth(tooltipText,"M")<0){tooltipCanvas.SetActive(false);tooltipShowing=false;return;}
		string key=ItemName(HoverItem)+"\n"+copy;
		if(tooltipCopy!=key || tooltipWidth!=width)
		{
			tooltipCopy=key;tooltipWidth=width;tooltipScroll=0;
			tooltipTitleLines.Clear();tooltipTitleLines.AddRange(ChatUiLogic.WrapMeasured(ItemName(HoverItem),width-28,text=>Ui.MeasureTextWidth(tooltipTitle,text)));
			tooltipBodyLines.Clear();tooltipBodyLines.AddRange(ChatUiLogic.WrapMeasured(copy,width-28,text=>Ui.MeasureTextWidth(tooltipText,text)));
		}
		float titleHeight=tooltipTitleLines.Count*22,available=MathF.Max(20,HudHeight-16-titleHeight-36);
		int rows=Math.Max(1,(int)(available/20));bool overflow=tooltipBodyLines.Count>rows;
		if(overflow)rows=Math.Max(1,rows-1);
		rows=Math.Min(rows,tooltipBodyLines.Count);tooltipScroll=Math.Clamp(tooltipScroll,0,Math.Max(0,tooltipBodyLines.Count-rows));
		float height=titleHeight+36+rows*20+(overflow ? 20 : 0);
		Vector2 tooltipAt=new(MathF.Max(8,backpackLayout.Panel.X-width-12),Math.Clamp(HudPointer.Y+16,8,MathF.Max(8,HudHeight-height-8)));
		Vector4 rect=InventoryUiLogic.ClampPopup(tooltipAt,new(width,height),new(HudWidth,HudHeight));
		Place(tooltipPanel,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);
		Place(tooltipTitle,Vector2.Zero,rect.X+14,rect.Y+12,rect.Z-28,titleHeight);
		Ui.SetTextLineHeight(tooltipTitle,22);Ui.SetTextWrap(tooltipTitle,false);Ui.SetText(tooltipTitle,string.Join("\n",tooltipTitleLines));
		Place(tooltipText,Vector2.Zero,rect.X+14,rect.Y+20+titleHeight,rect.Z-28,rows*20+(overflow ? 20 : 0));
		Ui.SetTextLineHeight(tooltipText,20);Ui.SetTextWrap(tooltipText,false);
		Ui.SetText(tooltipText,string.Join("\n",tooltipBodyLines.GetRange(tooltipScroll,rows))+(overflow ? "\nWheel over item for more" : ""));

	}
	// An item icon inside HUD text names its item in a small tip beside the pointer.
	public string IconTooltip="";
	private string ItemNameTip()
	{
		string item=ItemIconUnderPointer();if(item.Length==0)return "";
		string name=ItemName(item);Ui.SetFontSize(iconTipText,16);float measured=Ui.MeasureTextWidth(iconTipText,name);
		if(measured<0)return "";
		Vector4 rect=InventoryUiLogic.ClampPopup(HudPointer+new Vector2(14,18),new(MathF.Min(measured+28,HudWidth-16),40),new(HudWidth,HudHeight));
		Place(iconTipPanel,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);Place(iconTipText,Vector2.Zero,rect.X+14,rect.Y+9,rect.Z-28,22);
		Ui.SetTextLineHeight(iconTipText,22);Ui.SetText(iconTipText,name);
		return name;
	}
	private bool HandleItemInput()
	{
		if(!itemHudReady) return false;
		if(tooltipShowing && !ContextOpen && Input.ScrollDelta.Y!=0 && SlotUnderPointer()>=0){tooltipScroll=Math.Clamp(tooltipScroll-(int)MathF.Sign(Input.ScrollDelta.Y),0,Math.Max(0,tooltipBodyLines.Count-1));return true;}
		if(inventoryGesture.Active && (Input.IsKeyPressed(Key.Escape) || Input.IsMousePressed(MouseButton.Right))) {CancelInventoryGesture();return true;}
		if(!Connected && inventoryGesture.Active) CancelInventoryGesture();
		if(contextClosedForResize) {contextClosedForResize=false;return true;}
		if(Input.IsKeyPressed(Key.Escape))
		{
			if(ContextOpen){CloseContext();return true;}
			if(SelectedItem.Length>0){SelectedItem="";selectedItemSlot=-1;return true;}
			if(SkillsOpen || JournalOpen){SetSkillsOpen(false);return true;}
			return false;
		}
		if(ContextOpen)
		{
			if(HandleContextKeyboard())return true;
			UpdateContextHover();
			if(Input.ScrollDelta.Y!=0 && Contains(contextRect,HudPointer)){var actions=new List<MenuAction>(contextActions);OpenContext(ContextTitle,actions,ContextScroll-(int)MathF.Sign(Input.ScrollDelta.Y),new(contextRect.X,contextRect.Y));return true;}
			if(Input.IsMousePressed(MouseButton.Left))
			{
				int row=(int)((HudPointer.Y-contextRect.Y-contextHeaderHeight)/contextRowHeight);
				if(Contains(new(contextRect.X,contextRect.Y+contextHeaderHeight,contextRect.Z,ContextVisibleRows*contextRowHeight),HudPointer) && row>=0 && row<ContextVisibleRows)
				{
					MenuAction action=contextActions[ContextScroll+row];CloseContext();RunMenuAction(action);
				}
				else CloseContext();
				return true;
			}
			if(Input.IsMousePressed(MouseButton.Right)) { CloseContext();return true; }
			return true;
		}
		if(HandleSkillsInput()) return true;
		// Both mirror existing keys: the pill's cancel is Esc, the backpack's close is its Bag tab.
		if(UsePillShown && Ui.WasActivated(useCancel)) {SelectedItem="";selectedItemSlot=-1;return true;}
		if(BackpackCanClose && Ui.WasActivated(bagClose)) {CloseBackpack();return true;}
		if(!SkillsOpen && !JournalOpen && Ui.WasActivated(bagPrevious)) {CancelInventoryGesture();BackpackPage=Math.Max(0,BackpackPage-1);RefreshDisplayedSlots();return true;}
		if(!SkillsOpen && !JournalOpen && Ui.WasActivated(bagNext)) {CancelInventoryGesture();BackpackPage++;RefreshDisplayedSlots();return true;}
		int slot=SlotUnderPointer();bool weapon=!CompactOverlay && Contains(backpackLayout.Weapon,HudPointer) && EquippedWeapon.Length>0;
		if(Input.IsMousePressed(MouseButton.Right))
		{
			if(slot>=0) OpenInventoryMenu(displayedSlots[slot].Item,displayedSlots[slot].Count,false,authoritativeBagSlots!=null && BackpackPage==0 ? slot : -1);
			else if(weapon) OpenInventoryMenu(EquippedWeapon,1,true);
			else if(!PointerOnHud()) { Pick();OpenWorldMenu(); }
			else OpenContext("Traveller's journal",new() {new("Examine","world-examine","A 28-slot backpack and a record of your travels. Right-click an item for its actions."),new("Cancel","cancel")});
			return true;
		}
		if(!inventoryGesture.Active && weapon)draggedEquipmentSlot="weapon";
		if(HandleInventoryGesture(slot,weapon)) return true;
		return false;
	}
	private void OpenInventoryMenu(string item,int count,bool equipped,int slot=-1,string equipmentSlot="weapon")
	{
		List<MenuAction> actions=new();
		if(equipped) actions.Add(new("Unequip","unequip",item,Equipment:equipmentSlot));
		else
		{
			if(InventoryUiLogic.IsEquipment(item)) actions.Add(new("Equip","equip",item,Slot:slot));
			if(InventoryUiLogic.IsFood(item)) actions.Add(new("Eat","eat",item,Slot:slot));
			if(HasBagRecipe(item)) actions.Add(new("Craft","craft",item));
			actions.Add(new("Use","select",item,Slot:slot));actions.Add(new("Drop one","drop",item,Count:1,Slot:slot));
			if(count>1) actions.Add(new("Drop stack","drop",item,Count:count,Slot:slot));
		}
		actions.Add(new("Examine","examine",item));actions.Add(new("Cancel","cancel"));OpenContext(ItemIcon(item),actions);
	}
	private void OpenWorldMenu()
	{
		// Right-click is processed before the normal update's Pick; resolve this
		// pointer now rather than borrowing last frame's hover identity.
		Pick();
		List<MenuAction> actions=new();string title="Ground",description="Grass and well-worn paths surround Willowmere.";bool playerTarget=false;
		bool groundHit=TryWalkPoint(out contextGround);
		// Visible player text is an explicit target, even above a nearby resource.
		if(TrySocialLabel(out int labelledPlayer))
		{
			actions.Add(new("Greet","social-greet",Target:labelledPlayer));actions.Add(new("Invite to party","social-invite",Target:labelledPlayer));
			actions.Add(new(social.IsMuted((ulong)labelledPlayer) ? "Unmute" : "Mute","social-mute",Target:labelledPlayer));
			if(groundHit && contextGround.X>=minBounds.X && contextGround.X<maxBounds.X && contextGround.Y>=minBounds.Y && contextGround.Y<maxBounds.Y)actions.Add(new("Walk here","move",Ground:contextGround));
			actions.Add(new("Examine","world-examine","A fellow traveller in Oathmere."));actions.Add(new("Cancel","cancel"));OpenContext(actors[labelledPlayer].Name,actions);return;
		}
		if(!groundHit){title="Sky";description="Clouds drift over Oathmere. Cold air and distant haze soften the horizon.";}
		foreach(Resource resource in resources) if(resource.Id==hoverTarget)
		{
			title=resource.Name;description=resource.Description;
			if(!resource.Depleted) actions.Add(new(GatherVerb(resource.Kind),"gather",Target:resource.Id));
		}
		if(hoverTarget==guideId) {title=guide.Name;description="Elowen welcomes travellers and needs five logs.";actions.Add(new("Talk-to","talk",Target:guideId));actions.Add(new("Trade","shop",Target:guideId));}
		else if(TryResident(hoverTarget,out Actor? resident)) {title=resident.Name;description=ResidentDescription(hoverTarget);actions.Add(new("Talk-to","talk",Target:hoverTarget));}
		else if(hoverTarget==slimeId && slimeAlive) {title=slime.Name;description="A restless creature from the meadow.";actions.Add(new("Attack","attack",Target:slimeId));}
		else if(hoverTarget==wardenId && WardenAlive && warden!=null) {title=warden.Name;description="The Mire Warden guards the southeast mire. Speak with Elowen, then equip a copper sword or an unlocked stronger blade.";actions.Add(new("Attack","attack",Target:wardenId));}
		else if(hoverTarget==slimeId && slime!=null && slime.Entity.ActiveInHierarchy){title="Meadow Slime remains";description="The restless creature has fallen. The meadow is quiet again, for now.";}
		else if(hoverTarget==wardenId && warden!=null && warden.Entity.ActiveInHierarchy){title="Mire Warden remains";description="The old guardian lies still. A brief opening of peace in the mire.";}
		else if(DescribeFoe(hoverTarget,out string foeName,out string foeDescription,out bool foeAlive)){title=foeName;description=foeDescription;if(foeAlive)actions.Add(new("Attack","attack",Target:hoverTarget));}
		else if(groundItems.TryGetValue(hoverTarget,out GroundDrop? drop)) {title=ItemIcon(drop.Item);description=ItemExamine(drop.Item);actions.Add(new("Take","pickup",Target:drop.Id));}
		foreach(Station station in stations) if(hoverTarget==station.Id) 
		{
			title=station.Name;description=station.Description;
			if(HasRecipeWindow(station.Id))actions.Add(new(station.Id switch{601=>"Smelt",602=>"Forge",605=>"Cook",_=>"Cure"},"recipes",Target:station.Id,Hint:station.Description));
			else {actions.Add(new(AdventureUiLogic.StationAction(station.Id),"interact",Target:station.Id,Hint:station.Description));AddSpecialtyActions(station.Id,actions);}
		}
		if(fires.TryGetValue(hoverTarget,out Campfire? fire)) {title="Campfire";description=$"It will burn for about {fire.Seconds} more seconds.";actions.Add(new("Cook","recipes",Target:hoverTarget));}
		if(title is "Ground" or "Sky")
		{
			if(hoverScenery!=null){title=hoverScenery.Name;description=hoverScenery.Examine;}
			else if(hoverTarget!=PlayerId && actors.ContainsKey(hoverTarget))
			{
				int player=hoverTarget;
				title=actors[player].Name;description="A fellow traveller in Oathmere.";playerTarget=true;
				actions.Add(new("Greet","social-greet",Target:player));actions.Add(new("Invite to party","social-invite",Target:player));
				actions.Add(new(social.IsMuted((ulong)player) ? "Unmute" : "Mute","social-mute",Target:player));
			}
		}
		if(groundHit && contextGround.X>=minBounds.X && contextGround.X<maxBounds.X && contextGround.Y>=minBounds.Y && contextGround.Y<maxBounds.Y) actions.Add(new("Walk here","move",Ground:contextGround));
		if(SelectedItem.Length>0 && title!="Sky" && !playerTarget) actions.Insert(0,new("Use "+ItemIcon(SelectedItem)+" -> "+title,"use",SelectedItem,hoverTarget));
		actions.Add(new("Examine","world-examine",description));actions.Add(new("Cancel","cancel"));OpenContext(title,actions);
	}
	private SceneryInfo? PickSceneryVolume()
	{
		if(!TryInteractionRay(out Vector3 origin,out Vector3 direction))return null;
		return TryPickWorldVolume(origin,direction,out WorldPick picked) ? picked.Scenery : null;
	}
	private void OpenContext(string title,List<MenuAction> actions,int scroll=0,Vector2? anchor=null,int selected=-1,bool keyboard=false)
	{
		// Measure with the fonts that draw: tracked heading for the title, SemiBold for the default row, Regular for the rest
		Ui.SetFont(tooltipTitle,HudTheme.HeadingFont);Track(tooltipTitle,InventoryUiLogic.ContextTitleSize,HudTheme.LabelTracking);
		Ui.SetFont(tooltipText,HudTheme.BodyFont);Ui.SetFontSize(tooltipText,InventoryUiLogic.ContextRowSize);
		float titleWidth=Ui.MeasureTextWidth(tooltipTitle,title);
		float RowWidth(int index,string text){Ui.SetFont(tooltipText,index==0 ? HudTheme.SemiBoldFont : HudTheme.BodyFont);return Ui.MeasureTextWidth(tooltipText,text);}
		List<string> titleRows,hintLines=new();List<List<string>> wrapped=new();int maxLines=1,hintRows=0;float width;
		try
		{
			if(titleWidth<0 || RowWidth(1,"M")<0)return;
			List<float> labelWidths=new();for(int i=0;i<actions.Count;i++)labelWidths.Add(RowWidth(i,actions[i].Label));
			width=InventoryUiLogic.ContextWidth(HudWidth,titleWidth,labelWidths);float inner=width-2*InventoryUiLogic.ContextPadX;
			titleRows=ChatUiLogic.WrapMeasured(title,inner,text=>Ui.MeasureTextWidth(tooltipTitle,text));
			for(int i=0;i<actions.Count;i++){var lines=ChatUiLogic.WrapMeasured(actions[i].Label,inner,text=>RowWidth(i,text));wrapped.Add(lines);maxLines=Math.Max(maxLines,lines.Count);}
			Ui.SetFont(tooltipText,HudTheme.BodyFont);Ui.SetFontSize(tooltipText,InventoryUiLogic.ContextHintSize);
			foreach(MenuAction action in actions)if(action.Hint.Length>0)hintRows=Math.Max(hintRows,ChatUiLogic.WrapMeasured(ItemText(action.Hint),inner,text=>Ui.MeasureTextWidth(tooltipText,text)).Count);
			hintRows=InventoryUiLogic.ContextHintRows(hintRows,HudHeight,titleRows.Count,maxLines);
		}
		finally{Ui.SetTextLetterSpacing(tooltipTitle,0);Ui.SetFontSize(tooltipTitle,16);Ui.SetFont(tooltipText,HudTheme.BodyFont);Ui.SetFontSize(tooltipText,14);}
		ContextMenuLayout menu=InventoryUiLogic.ContextPanel(anchor ?? HudPointer,actions.Count,new(HudWidth,HudHeight),width,titleRows.Count,maxLines,scroll,hintRows);
		CloseContext();ContextTitle=title;contextActions.AddRange(actions);ContextActions=string.Join(" | ",actions.ConvertAll(action=>action.Label));
		contextRect=menu.Panel;contextHeaderHeight=menu.HeaderHeight;contextRowHeight=menu.RowHeight;ContextScroll=menu.Scroll;ContextVisibleRows=menu.VisibleRows;
		contextHintRows=hintRows;ContextSelectedIndex=selected;ContextKeyboard=keyboard;contextLastPointer=HudPointer;
		Vector4 rect=menu.Panel,screenRect=HudScreen(rect);ContextX=screenRect.X;ContextY=screenRect.Y;ContextWidth=screenRect.Z;ContextHeight=screenRect.W;ContextHeaderHeight=contextHeaderHeight*HudScale;ContextRowHeight=contextRowHeight*HudScale;
		// Ring stack drawn outside the box, outermost first: 3 dark (with the drop shadow), 2 iron, 1 dark, then the body
		Entity ring3=contextPanel=contextWidgets.Own(Ui.CreateImage(canvas));Place(ring3,Vector2.Zero,rect.X-3,rect.Y-3,rect.Z+6,rect.W+6);Ui.SetImageColor(ring3,HudTheme.Outer);Ui.SetImageCornerRadius(ring3,6);Ui.SetImageShadow(ring3,HudTheme.MenuShadow,new(0,8),18);
		Entity ring2=contextWidgets.Own(Ui.CreateImage(canvas));Place(ring2,Vector2.Zero,rect.X-2,rect.Y-2,rect.Z+4,rect.W+4);Ui.SetImageColor(ring2,HudTheme.Trim);Ui.SetImageCornerRadius(ring2,5);
		Entity ring1=contextWidgets.Own(Ui.CreateImage(canvas));Place(ring1,Vector2.Zero,rect.X-1,rect.Y-1,rect.Z+2,rect.W+2);Ui.SetImageColor(ring1,HudTheme.Outer);Ui.SetImageCornerRadius(ring1,4);
		Entity body=contextWidgets.Own(Ui.CreateImage(canvas));Place(body,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);Ui.SetImageColor(body,HudTheme.MenuBody);Ui.SetImageCornerRadius(body,3);
		Entity band=contextWidgets.Own(Ui.CreateImage(canvas));Place(band,Vector2.Zero,rect.X,rect.Y,rect.Z,menu.HeaderHeight);Ui.SetImageColor(band,Vector4.One);Ui.SetImageCornerRadius(band,3);Ui.SetImageGradient(band,UiGradient.Linear,HudTheme.MenuHeaderTop,HudTheme.MenuHeaderBottom,180);
		Entity rule=contextWidgets.Own(Ui.CreateImage(canvas));Place(rule,Vector2.Zero,rect.X,rect.Y+menu.HeaderHeight-1,rect.Z,1);Ui.SetImageColor(rule,HudTheme.Outer);
		contextHover=contextWidgets.Own(Ui.CreateImage(canvas));Ui.SetImageColor(contextHover,HudTheme.MenuTint);Ui.SetImageCornerRadius(contextHover,0);contextHover.SetActive(false);
		float padX=InventoryUiLogic.ContextPadX,textWidth=rect.Z-2*padX;
		Entity heading=ItemTextLabel(contextWidgets.Own(Ui.CreateText(canvas,string.Join("\n",titleRows))),true);heading.Name="Oathmere context heading";Place(heading,Vector2.Zero,rect.X+padX,rect.Y+6,textWidth,InventoryUiLogic.ContextTitleLine*titleRows.Count);Ui.SetTextColor(heading,HudTheme.Accent);Ui.SetFont(heading,HudTheme.HeadingFont);Track(heading,InventoryUiLogic.ContextTitleSize,HudTheme.LabelTracking);Ui.SetTextLineHeight(heading,InventoryUiLogic.ContextTitleLine);Ui.SetTextWrap(heading,false);
		contextHint=ItemTextLabel(contextWidgets.Own(Ui.CreateText(canvas,"")),true);contextHint.Name="Oathmere context hint";Ui.SetFont(contextHint,HudTheme.BodyFont);Place(contextHint,Vector2.Zero,rect.X+padX,rect.Y+6+InventoryUiLogic.ContextTitleLine*titleRows.Count+InventoryUiLogic.ContextHintGap,textWidth,hintRows*InventoryUiLogic.ContextHintLine);Ui.SetFontSize(contextHint,InventoryUiLogic.ContextHintSize);Ui.SetTextLineHeight(contextHint,InventoryUiLogic.ContextHintLine);Ui.SetTextColor(contextHint,HudTheme.Muted);Ui.SetTextWrap(contextHint,false);Ui.SetClip(contextHint,true);
		for(int row=0;row<menu.VisibleRows;row++)
		{
			int index=menu.Scroll+row;MenuAction action=actions[index];Vector4 at=menu.Row(row);
			if(action.Command=="cancel"){Entity split=contextWidgets.Own(Ui.CreateImage(canvas));Place(split,Vector2.Zero,at.X,at.Y,at.Z,1);Ui.SetImageColor(split,HudTheme.MenuHeaderTop);}
			Entity label=ItemTextLabel(contextWidgets.Own(Ui.CreateText(canvas,string.Join("\n",wrapped[index]))),true);label.Name="Oathmere context action";Ui.SetFont(label,index==0 ? HudTheme.SemiBoldFont : HudTheme.BodyFont);Place(label,Vector2.Zero,at.X+padX,at.Y+InventoryUiLogic.ContextRowPad,textWidth,at.W-2*InventoryUiLogic.ContextRowPad);Ui.SetTextColor(label,ContextRowColor(action.Command,index));Ui.SetFontSize(label,InventoryUiLogic.ContextRowSize);Ui.SetTextLineHeight(label,InventoryUiLogic.ContextRowLine);Ui.SetTextWrap(label,false);
			if(InventoryUiLogic.ContextTargetRun(action.Label,wrapped[index],title) is {} run)Ui.SetTextRunColors(label,new TextColorRun[]{new(run.Start,run.Length,HudTheme.ItemOrange)});
		}
		if(menu.FooterHeight>0)
		{
			Entity footer=contextWidgets.Own(Ui.CreateText(canvas,$"Wheel / arrows / Enter / {menu.Scroll+1}-{menu.Scroll+menu.VisibleRows} of {actions.Count}"));Ui.SetFont(footer,HudTheme.BodyFont);Place(footer,Vector2.Zero,rect.X+padX,rect.Y+rect.W-menu.FooterHeight+2,textWidth,18);Ui.SetFontSize(footer,InventoryUiLogic.ContextHintSize);Ui.SetTextColor(footer,HudTheme.Muted);
		}
		ContextOpen=true;CameraDragging=false;Ui.ClearFocus();UpdateContextHover();
	}
	// Drop stays red, a deliberate deviation from the mockup
	private static Vector4 ContextRowColor(string command,int index)=>command=="drop" ? HudTheme.Error : command=="cancel" ? HudTheme.Muted : index==0 ? HudTheme.TextBright : HudTheme.MenuText;
	private void UpdateContextHover()
	{
		if(HudPointer!=contextLastPointer){ContextKeyboard=false;contextLastPointer=HudPointer;}
		int row=(int)((HudPointer.Y-contextRect.Y-contextHeaderHeight)/contextRowHeight);bool hover=Contains(new(contextRect.X,contextRect.Y+contextHeaderHeight,contextRect.Z,ContextVisibleRows*contextRowHeight),HudPointer) && row>=0 && row<ContextVisibleRows;
		// The header keeps the last row's preview so the pointer can reach its item icons
		bool header=Contains(new(contextRect.X,contextRect.Y,contextRect.Z,contextHeaderHeight),HudPointer);
		if(!ContextKeyboard && !header)ContextSelectedIndex=hover ? ContextScroll+row : -1;
		int selected=ContextSelectedIndex-ContextScroll;bool highlighted=ContextSelectedIndex>=0 && selected>=0 && selected<ContextVisibleRows;
		// One tint: the hovered or keyboard row, else the default row (RsHud shows it tinted at rest)
		int tinted=highlighted ? selected : ContextSelectedIndex<0 && ContextScroll==0 ? 0 : -1;
		contextHover.SetActive(tinted>=0);if(tinted>=0)Place(contextHover,Vector2.Zero,contextRect.X,contextRect.Y+contextHeaderHeight+tinted*contextRowHeight,contextRect.Z,contextRowHeight);
		ContextPreview=ContextSelectedIndex>=0 && ContextSelectedIndex<contextActions.Count ? contextActions[ContextSelectedIndex].Hint : "";
		contextHint.SetActive(contextHintRows>0 && ContextPreview.Length>0);
		if(contextHintRows>0){float hintWidth=contextRect.Z-2*InventoryUiLogic.ContextPadX;var lines=ChatUiLogic.WrapMeasured(ItemText(ContextPreview),hintWidth,text=>Ui.MeasureTextWidth(contextHint,text));Ui.SetText(contextHint,StoryPanelLayout.Preview(lines,contextHintRows,hintWidth,text=>Ui.MeasureTextWidth(contextHint,text)));}
	}
	private bool HandleContextKeyboard()
	{
		if(Ui.IsEditing(nameBox))return false;
		int selected=ContextSelectedIndex;bool navigate=true;
		if(Input.IsKeyPressed(Key.Home))selected=0;
		else if(Input.IsKeyPressed(Key.End))selected=contextActions.Count-1;
		else if(Input.IsKeyPressed(Key.Down))selected=selected<0 ? 0 : Math.Min(contextActions.Count-1,selected+1);
		else if(Input.IsKeyPressed(Key.Up))selected=selected<0 ? contextActions.Count-1 : Math.Max(0,selected-1);
		else navigate=false;
		if(navigate && contextActions.Count>0)
		{
			int scroll=ContextScroll;if(selected<scroll)scroll=selected;else if(selected>=scroll+ContextVisibleRows)scroll=selected-ContextVisibleRows+1;
			if(scroll!=ContextScroll)OpenContext(ContextTitle,new List<MenuAction>(contextActions),scroll,new(contextRect.X,contextRect.Y),selected,true);
			else {ContextSelectedIndex=selected;ContextKeyboard=true;contextLastPointer=HudPointer;UpdateContextHover();}
			return true;
		}
		if(Input.IsKeyPressed(Key.Enter))
		{
			if(selected>=0 && selected<contextActions.Count){MenuAction action=contextActions[selected];CloseContext();RunMenuAction(action);}return true;
		}
		return false;
	}
	private void CloseContext()
	{
		contextWidgets.DestroyAll(DestroyOwned);contextItemLabels.Clear();contextPanel=contextHint=default;ContextOpen=ContextKeyboard=false;ContextSelectedIndex=-1;contextHintRows=0;contextActions.Clear();ContextTitle=ContextActions=ContextPreview="";
	}
	private void RunMenuAction(MenuAction action)
	{
		switch(action.Command)
		{
			case "cancel":return;
			case "social-greet":GreetPlayer(action.Target);return;
			case "social-invite":InvitePlayer(action.Target);return;
			case "social-mute":ToggleMuted(action.Target);return;
			case "shop":OpenSupplies();return;
			case "examine":commandNotice.Show(ItemIcon(action.Item)+": "+ItemExamine(action.Item));return;
			case "world-examine":commandNotice.Show(action.Item);return;
			case "select":SelectedItem=action.Item;selectedItemSlot=action.Slot;commandNotice.Show("Use "+ItemIcon(action.Item)+" on another item or something in the world.");return;
			case "craft":TryOpenStationRecipes(0,action.Item);return;
			case "recipes":TryOpenStationRecipes(action.Target);return;
			case "equip":case "unequip":case "drop":case "eat":SendItemCommand(action.Command,action.Item,action.Count,slotHint:action.Slot,equipmentSlot:action.Equipment);return;
			case "use":SelectedItem=action.Item;UseSelected(action.Target);return;
			case "work":SendWorkCommand(action.Target,action.Item);return;
			default:SendCommand(action.Command,action.Target,action.Ground);return;
		}
	}
	private void UseSelected(int target)
	{
		if(target<=0) {commandNotice.Show("That item cannot be used there.");SelectedItem="";return;}
		if((fires.ContainsKey(target) || target!=0 && HasRecipeWindow(target)) && TryOpenStationRecipes(target,SelectedItem)){SelectedItem="";selectedItemSlot=-1;return;}
		SendItemCommand("use",SelectedItem,0,target,selectedItemSlot);SelectedItem="";selectedItemSlot=-1;
	}
	private static string CompactCount(int count)=>count>=1000000000 ? (count/1000000000f).ToString("0.#")+"b" : count>=1000000 ? (count/1000000f).ToString("0.#")+"m" : count>=10000 ? (count/1000f).ToString("0.#")+"k" : count.ToString();
	private void SendItemCommand(string type,string item,int count=0,int target=0,int slotHint=-1,string equipmentSlot="weapon")
	{
		if(!Connected || connection==null) return;
		string extra=type=="unequip" ? slotHint>=0 ? ",\"slot\":"+slotHint : equipmentSlot=="weapon" ? ",\"slot\":\"weapon\"" : "" : ",\"item\":"+Quote(item)+(slotHint>=0 ? ",\"slot\":"+slotHint : "");
		if(type=="unequip" && equipmentSlot!="weapon")extra+=",\"equipment\":"+Quote(equipmentSlot);
		if(type=="trade")extra+=",\"target\":"+target;
		if(type=="drop") extra+=",\"count\":"+count;
		if(type=="use") extra+=",\"target\":"+target;
		CommandSequence=++sequence;
		if(!connection.Send("{\"v\":1,\"type\":"+Quote(type)+",\"seq\":"+sequence+extra+"}")) LoseConnection("Send failed: "+connection.LastError);
		else CancelConversationFacing();
	}
	private void ReadGroundItems(JsonElement root)
	{
		HashSet<int> live=new();
		if(root.TryGetProperty("groundItems",out JsonElement array)) foreach(JsonElement item in array.EnumerateArray())
		{
			int id=Integer(item,"id");live.Add(id);
			if(!groundItems.TryGetValue(id,out GroundDrop? drop))
			{
				drop=new() {Id=id,Icon=ItemImage(canvas,false),Label=Label(12)};groundItems.Add(id,drop);
			}
			drop.Item=Text(item,"item");drop.Count=Integer(item,"count");drop.Position=Position(item);SetIcon(drop.Icon,drop.Item);
		}
		List<int> remove=new();foreach(int id in groundItems.Keys) if(!live.Contains(id)) remove.Add(id);
		foreach(int id in remove) {GroundDrop drop=groundItems[id];iconTextures.Forget(drop.Icon);DestroyOwned(drop.Icon);drop.Label.Destroy();groundItems.Remove(id);}
		GroundItemCount=groundItems.Count;
	}
	private void ClearGroundItems()
	{
		foreach(GroundDrop drop in groundItems.Values) {iconTextures.Forget(drop.Icon);DestroyOwned(drop.Icon);drop.Label.Destroy();}
		groundItems.Clear();GroundItemCount=0;
	}
}
