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
	public float SlotStepX,SlotStepY;
	public float ContextHeaderHeight=32,ContextRowHeight=28;
	public string BackpackItems="";
	private sealed class ItemInfo
	{
		public string Id="",Name="",Description="",Icon="",EquipmentSlot="";
		public int Damage,Defense,Value,RequiredCombatLevel=1;
		public float Weight;
	}
	private sealed class SceneryInfo
	{
		public int Id;
		public string Name="",Examine="",Kind="";
		public Vector4 Bounds;
		public float Height=1.5f;
		public float? BaseY;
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
	private readonly Entity[] slotBackground=new Entity[28],slotInset=new Entity[28],slotIcon=new Entity[28],slotCount=new Entity[28];
	private Entity weaponIcon,weaponText,bagPageText,bagPrevious,bagNext,tooltipPanel,tooltipTitle,tooltipText,contextPanel,contextHover,tooltipCanvas;
	private BackpackLayout backpackLayout;
	private Vector2 contextGround;
	private bool itemHudReady;
	private bool contextClosedForResize;
	private string ItemName(string id) => itemCatalog.TryGetValue(id,out ItemInfo? info) ? info.Name : id;
	private string ItemExamine(string id) => itemCatalog.TryGetValue(id,out ItemInfo? info) ? info.Description+$"\nValue {info.Value} coins / Weight {info.Weight:0.#}"+(info.Damage>0 ? $" / Damage {info.Damage}" : "")+(info.Defense>0 ? $" / Defense {info.Defense}" : "")+(info.RequiredCombatLevel>1 ? $"\nRequires Combat {info.RequiredCombatLevel}" : "") : "An unfamiliar item.";
	private void ReadItemsAndScenery(JsonElement root)
	{
		foreach(JsonElement item in root.GetProperty("items").EnumerateArray())
		{
			string id=Text(item,"id");
			if (!InventoryUiLogic.IsKnown(id)) continue;
			itemCatalog[id]=new() {Id=id,Name=Text(item,"name"),Description=Text(item,"description"),Icon=Text(item,"icon"),Damage=Integer(item,"attackDamage"),Value=Integer(item,"value"),Weight=Number(item,"weight")};
			if(item.TryGetProperty("equipmentSlot",out JsonElement equipment))itemCatalog[id].EquipmentSlot=equipment.GetString() ?? "";
			if(item.TryGetProperty("defense",out JsonElement defense))itemCatalog[id].Defense=defense.GetInt32();
			if(item.TryGetProperty("requiredCombatLevel",out JsonElement required)) itemCatalog[id].RequiredCombatLevel=required.GetInt32();
		}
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
				scenery.Add(new() {Id=value.TryGetProperty("id",out var id) ? id.GetInt32() : 0,Name=Text(value,"name"),Kind=kind,Examine=value.TryGetProperty("examine",out JsonElement examine) ? examine.GetString() ?? "" : key=="water" ? "Willows trail their leaves over the quiet water. The mere cannot be crossed on foot." : "Stone and timber shelter the people of Willowmere.",Bounds=bounds,
					Height=value.TryGetProperty("pickHeight",out var height) ? height.GetSingle() : kind=="building" ? (value.TryGetProperty("wallHeight",out var wall) ? wall.GetSingle() : 2.6f)+1.35f : kind=="water" ? .04f : 1.5f,
					BaseY=value.TryGetProperty("pickBaseY",out var baseY) ? baseY.GetSingle() : null});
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
		for(int i=0;i<28;i++)
		{
			slotBackground[i]=hudWidgets.Own(Ui.CreateImage(canvas));Ui.SetImageColor(slotBackground[i],HudTheme.SlotEdge);
			slotInset[i]=hudWidgets.Own(Ui.CreateImage(canvas));Ui.SetImageColor(slotInset[i],HudTheme.Inset);
			Ui.SetImageCornerRadius(slotBackground[i],4);Ui.SetImageCornerRadius(slotInset[i],3);
			slotIcon[i]=ItemImage(canvas);
			slotCount[i]=TextElement(Vector2.Zero,0,0,30,16,"",11,Gold);
		}
		weaponIcon=ItemImage(canvas);
		weaponText=TextElement(Vector2.Zero,0,0,120,34,"Unarmed\nDamage 2",12,Cream);
		bagPageText=TextElement(Vector2.Zero,0,0,100,18,"",11,Gold);
		bagPrevious=Button("<",Vector2.Zero,0,0,22,18);bagNext=Button(">",Vector2.Zero,0,0,22,18);
		Entity gameplayCanvas=canvas;tooltipCanvas=hudWidgets.Own(Ui.CreateCanvas());
		if(!Ui.SetCanvasSortBias(tooltipCanvas,10))throw new InvalidOperationException("Tooltip canvas layer is unavailable");
		try {canvas=tooltipCanvas;tooltipPanel=FramedPanel(Vector2.Zero,0,0,260,94);tooltipTitle=TextElement(Vector2.Zero,0,0,240,22,"",15,Gold);tooltipText=TextElement(Vector2.Zero,0,0,240,82,"",13,Cream);}
		finally {canvas=gameplayCanvas;}
		tooltipCanvas.SetActive(false);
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
		Rect(journalText,new(panel.X+16,panel.Y+10,panel.Z-88,24));Ui.SetFontSize(journalText,themeLayout.Small ? 12 : 16);Ui.SetTextWrap(journalText,false);
		Rect(healthText,new(panel.X+16,panel.Y+(themeLayout.Small ? 26 : themeLayout.Compact ? 30 : 40),panel.Z-(themeLayout.Small ? 88 : 32),themeLayout.Small ? 14 : 18));Ui.SetFontSize(healthText,themeLayout.Small ? 11 : 13);
		Rect(questText,new(panel.X+16,panel.Y+(themeLayout.Compact ? 99 : 116),panel.Z-32,16));Ui.SetFontSize(questText,12);questText.SetActive(!themeLayout.Small);
		Rect(inventoryText,new(panel.X+12,panel.Y+panel.W-18,panel.Z/2-12,themeLayout.Small ? 16 : 14));Ui.SetFontSize(inventoryText,themeLayout.Small ? 10 : 11);
		Rect(weaponIcon,backpackLayout.Weapon);
		Rect(weaponText,new(backpackLayout.Weapon.X+backpackLayout.Weapon.Z+10,backpackLayout.Weapon.Y,panel.Z-backpackLayout.Weapon.Z-42,36));Ui.SetFontSize(weaponText,themeLayout.Small ? 11 : 13);
		for(int i=0;i<28;i++)
		{
			Vector4 r=backpackLayout.Slot(i);Rect(slotBackground[i],r);
			Rect(slotInset[i],new(r.X+1,r.Y+1,r.Z-2,r.W-2));
			float iconSize=MathF.Min(r.Z,r.W)-4;
			Rect(slotIcon[i],new(r.X+(r.Z-iconSize)/2,r.Y+2,iconSize,iconSize));
			Rect(slotCount[i],new(r.X+1,r.Y+MathF.Max(0,r.W-13),r.Z-2,13));Ui.SetFontSize(slotCount[i],backpackLayout.Cell<24 ? 9 : 11);
		}
		Rect(bagPageText,new(panel.X+42,panel.Y+panel.W-(themeLayout.Small ? 13 : 18),panel.Z-84,themeLayout.Small ? 11 : 14));
		float pageY=panel.Y+panel.W-(themeLayout.Small ? 16 : 19);Rect(bagPrevious,new(panel.X+12,pageY,24,themeLayout.Small ? 14 : 16));Rect(bagNext,new(panel.X+panel.Z-36,pageY,24,themeLayout.Small ? 14 : 16));
		Vector4 first=backpackLayout.Slot(0);FirstSlotX=first.X+first.Z/2;FirstSlotY=first.Y+first.W/2;
		WeaponX=backpackLayout.Weapon.X+backpackLayout.Weapon.Z/2;WeaponY=backpackLayout.Weapon.Y+backpackLayout.Weapon.W/2;
		SlotStepX=SlotStepY=backpackLayout.Cell;
		LayoutSkillsHud();
		LayoutPlayerHeader();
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
		for(int i=0;i<28;i++)
		{
			string item=displayedSlots[i].Item;
			SetIcon(slotIcon[i],item);Ui.SetText(slotCount[i],displayedSlots[i].Count>1 ? CompactCount(displayedSlots[i].Count) : "");
			bool source=inventoryGesture.Active && !DragFromEquipment && DragSourceSlot==i;
			bool hover=!ContextOpen && !InventoryDragging && item.Length>0 && Contains(backpackLayout.Slot(i),Input.MousePosition);
			Ui.SetImageColor(slotBackground[i],source ? HudTheme.Outer : hover || SelectedItem==item && item.Length>0 ? HudTheme.Accent : item.Length>0 ? HudTheme.Trim : HudTheme.SlotEdge);
			Ui.SetImageColor(slotIcon[i],source && InventoryDragging ? new(1,1,1,.35f) : Vector4.One);
			slotBackground[i].SetActive(!SkillsOpen && !JournalOpen);slotInset[i].SetActive(!SkillsOpen && !JournalOpen);slotIcon[i].SetActive(!SkillsOpen && !JournalOpen && item.Length>0);slotCount[i].SetActive(!SkillsOpen && !JournalOpen);
		}
		BackpackItems=string.Join("|",displayedSlots.ConvertAll(slot=>slot.Item));
		SetIcon(weaponIcon,EquippedWeapon);
		Ui.SetImageColor(weaponIcon,InventoryDragging && DragFromEquipment && draggedEquipmentSlot=="weapon" ? new(1,1,1,.35f) : Vector4.One);
		Ui.SetText(weaponText,EquippedWeapon.Length>0 ? ItemName(EquippedWeapon)+"\nEquipped" : "Unarmed\nWeapon slot");
		Ui.SetText(bagPageText,pages>1 ? $"{BackpackPage+1}/{pages}"+(BackpackPage>0 ? " / no drag" : "") : "");
		SetHudActive(bagPrevious,!SkillsOpen && !JournalOpen && pages>1);SetHudActive(bagNext,!SkillsOpen && !JournalOpen && pages>1);bagPageText.SetActive(!SkillsOpen && !JournalOpen && pages>1);inventoryText.SetActive(pages==1 && !SkillsOpen && !JournalOpen);coinsText.SetActive(pages==1 && !SkillsOpen && !JournalOpen);
		if(PendingCoins>0) Ui.SetText(coinsText,$"{CompactCount(Coins)} +{CompactCount(PendingCoins)} pending");
		if(SelectedItem.Length>0) Ui.SetText(hoverText,"Use "+ItemName(SelectedItem)+" on a world target / Esc: cancel");
		foreach(GroundDrop drop in groundItems.Values)
		{
			Vector2 screen=Camera.WorldToScreen(drop.Position+Vector3.UnitY*.35f);
			bool show=Connected && WorldLabelsVisible && screen.X>=0 && screen.Y>=0;
			drop.Icon.SetActive(show);if(show) Place(drop.Icon,Vector2.Zero,screen.X-10,screen.Y-10,20,20);
			drop.Label.Track(drop.Position+Vector3.UnitY*.7f,show && ShowTarget(drop.Id,drop.Position) ? ItemName(drop.Item)+(drop.Count>1 ? $" x{drop.Count}" : "") : "");
		}
		UpdateTooltip();
		UpdateSkillsHud();
		UpdateInventoryGestureHud();
		LayoutPlayerHeader();
	}
	private bool Contains(Vector4 rect,Vector2 point)=>point.X>=rect.X && point.Y>=rect.Y && point.X<rect.X+rect.Z && point.Y<rect.Y+rect.W;
	private int SlotUnderPointer()
	{
		if(MapExpanded || SessionOpen || AppearanceOpen || SuppliesOpen || SkillsOpen || JournalOpen) return -1;
		for(int i=0;i<displayedSlots.Count;i++) if(displayedSlots[i].Item.Length>0 && Contains(backpackLayout.Slot(i),Input.MousePosition)) return i;
		return -1;
	}
	private void UpdateTooltip()
	{
		int slot=SlotUnderPointer();HoverItem=slot>=0 ? displayedSlots[slot].Item : Contains(backpackLayout.Weapon,Input.MousePosition) ? EquippedWeapon : "";
		string gearSlot=EquipmentSlotUnderPointer();if(GearOpen && gearSlot.Length>0 && Contains(wardrobeLayout.Panel,Input.MousePosition))HoverItem=EquipmentAt(gearSlot);
		if(HoverItem!=previousHover || slot!=previousHoverSlot) {previousHover=HoverItem;previousHoverSlot=slot;hoverStarted=inventoryUiClock;}
		InventoryActionHint=HoverItem.Length==0 || ContextOpen || inventoryGesture.Active ? "" : (slot<0 ? "Unequip" : InventoryUiLogic.IsEquipment(HoverItem) ? "Equip" : InventoryUiLogic.IsFood(HoverItem) ? "Eat" : "Use")+" "+ItemName(HoverItem)+" / right-click for more";
		if(InventoryActionHint.Length>0) Ui.SetText(hoverText,InventoryActionHint);
		bool show=HoverItem.Length>0 && !DialogueOpen && !MapExpanded && !SessionOpen && !AppearanceOpen && !SuppliesOpen && !ContextOpen && !inventoryGesture.Active && inventoryUiClock-hoverStarted>=.3f;
		SetHudActive(tooltipPanel,show);tooltipTitle.SetActive(show);tooltipText.SetActive(show);tooltipCanvas.SetActive(show);
		if(!show) return;
		bool compact=HudLayout.Calculate(HudWidth,HudHeight).Compact;float width=MathF.Min(compact ? 248 : 316,HudWidth),font=compact ? 11 : 13;
		string copy=ItemExamine(HoverItem)+(inventory.TryGetValue(HoverItem,out int amount) ? amount>1 ? $"\n\nCarrying {amount}" : "" : "\n\nEquipped");
		int lines=0;foreach(string line in copy.Split('\n'))lines+=Math.Max(1,(int)MathF.Ceiling(line.Length/MathF.Max(1,(width-28)/(font*.55f))));
		float height=MathF.Min(HudHeight-16,52+lines*font*1.25f);
		Vector2 tooltipAt=new(MathF.Max(8,backpackLayout.Panel.X-width-12),Math.Clamp(Input.MousePosition.Y+16,8,MathF.Max(8,HudHeight-height-8)));
		Vector4 rect=InventoryUiLogic.ClampPopup(tooltipAt,new(width,height),new(HudWidth,HudHeight));
		Place(tooltipPanel,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);
		Place(tooltipTitle,Vector2.Zero,rect.X+14,rect.Y+12,rect.Z-28,22);Ui.SetFontSize(tooltipTitle,compact ? 13 : 16);Ui.SetText(tooltipTitle,ItemName(HoverItem));
		Place(tooltipText,Vector2.Zero,rect.X+14,rect.Y+40,rect.Z-28,rect.W-52);Ui.SetFontSize(tooltipText,font);
		Ui.SetText(tooltipText,copy);
	}
	private bool HandleItemInput()
	{
		if(!itemHudReady) return false;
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
			UpdateContextHover();
			if(Input.IsMousePressed(MouseButton.Left))
			{
				int row=(int)((Input.MousePosition.Y-ContextY-ContextHeaderHeight)/ContextRowHeight);
				if(Contains(new(ContextX,ContextY+ContextHeaderHeight,ContextWidth,ContextHeight-ContextHeaderHeight),Input.MousePosition) && row>=0 && row<contextActions.Count)
				{
					MenuAction action=contextActions[row];CloseContext();RunMenuAction(action);
				}
				else CloseContext();
				return true;
			}
			if(Input.IsMousePressed(MouseButton.Right)) { CloseContext();return true; }
			return true;
		}
		if(HandleSkillsInput()) return true;
		if(!SkillsOpen && !JournalOpen && Ui.WasActivated(bagPrevious)) {CancelInventoryGesture();BackpackPage=Math.Max(0,BackpackPage-1);RefreshDisplayedSlots();return true;}
		if(!SkillsOpen && !JournalOpen && Ui.WasActivated(bagNext)) {CancelInventoryGesture();BackpackPage++;RefreshDisplayedSlots();return true;}
		int slot=SlotUnderPointer();bool weapon=Contains(backpackLayout.Weapon,Input.MousePosition) && EquippedWeapon.Length>0;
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
			actions.Add(new("Use","select",item,Slot:slot));actions.Add(new("Drop one","drop",item,Count:1,Slot:slot));
			if(count>1) actions.Add(new("Drop stack","drop",item,Count:count,Slot:slot));
		}
		actions.Add(new("Examine","examine",item));actions.Add(new("Cancel","cancel"));OpenContext(ItemName(item),actions);
	}
	private void OpenWorldMenu()
	{
		List<MenuAction> actions=new();string title="Ground",description="Grass and well-worn paths surround Willowmere.";bool playerTarget=false;
		bool groundHit=TryGround(Input.MousePosition,out contextGround);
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
			if(!resource.Depleted) actions.Add(new(resource.Kind=="tree" ? "Chop" : "Mine","gather",Target:resource.Id));
		}
		if(hoverTarget==guideId) {title=guide.Name;description="Elowen welcomes travellers and needs five logs.";actions.Add(new("Talk-to","talk",Target:guideId));actions.Add(new("Trade","shop",Target:guideId));}
		else if(TryResident(hoverTarget,out Actor? resident)) {title=resident.Name;description=ResidentDescription(hoverTarget);actions.Add(new("Talk-to","talk",Target:hoverTarget));}
		else if(hoverTarget==slimeId && slimeAlive) {title=slime.Name;description="A restless creature from the meadow.";actions.Add(new("Attack","attack",Target:slimeId));}
		else if(hoverTarget==wardenId && WardenAlive && warden!=null) {title=warden.Name;description="The Mire Warden guards the southeast mire. Speak with Elowen, then equip a copper sword or an unlocked stronger blade.";actions.Add(new("Attack","attack",Target:wardenId));}
		else if(groundItems.TryGetValue(hoverTarget,out GroundDrop? drop)) {title=ItemName(drop.Item);description=ItemExamine(drop.Item);actions.Add(new("Take","pickup",Target:drop.Id));}
		foreach(Station station in stations) if(hoverTarget==station.Id) {title=station.Name;description=station.Description;actions.Add(new(AdventureUiLogic.StationAction(station.Id),"interact",Target:station.Id,Hint:station.Description));AddSpecialtyActions(station.Id,actions);}
		if(title is "Ground" or "Sky")
		{
			if(TrySocialPlayer(out int player))
			{
				title=actors[player].Name;description="A fellow traveller in Oathmere.";playerTarget=true;
				actions.Add(new("Greet","social-greet",Target:player));actions.Add(new("Invite to party","social-invite",Target:player));
				actions.Add(new(social.IsMuted((ulong)player) ? "Unmute" : "Mute","social-mute",Target:player));
			}
			if(title is "Ground" or "Sky")
			{
				SceneryInfo? selected=PickSceneryVolume();
				if(selected!=null){title=selected.Name;description=selected.Examine;}
			}
			foreach(SceneryInfo prop in scenery) if(title=="Ground" && groundHit && !resourcesById.ContainsKey(prop.Id) && contextGround.X>=prop.Bounds.X && contextGround.X<prop.Bounds.Z && contextGround.Y>=prop.Bounds.Y && contextGround.Y<prop.Bounds.W)
			{title=prop.Name;description=prop.Examine;break;}
		}
		if(groundHit && contextGround.X>=minBounds.X && contextGround.X<maxBounds.X && contextGround.Y>=minBounds.Y && contextGround.Y<maxBounds.Y) actions.Add(new("Walk here","move",Ground:contextGround));
		if(SelectedItem.Length>0 && title!="Sky" && !playerTarget) actions.Insert(0,new("Use "+ItemName(SelectedItem)+" -> "+title,"use",SelectedItem,hoverTarget));
		actions.Add(new("Examine","world-examine",description));actions.Add(new("Cancel","cancel"));OpenContext(title,actions);
	}
	private SceneryInfo? PickSceneryVolume()
	{
		if(!TryInteractionRay(out Vector3 origin,out Vector3 direction))return null;
		SceneryInfo? selected=null;float nearest=float.PositiveInfinity;
		foreach(SceneryInfo prop in scenery)
		{
			if(prop.Kind=="ground" || prop.Kind=="building" && prop.Id==InsideHouseId || resourcesById.ContainsKey(prop.Id))continue;
			float y=prop.BaseY ?? InteractionGroundHeight((prop.Bounds.X+prop.Bounds.Z)/2,(prop.Bounds.Y+prop.Bounds.W)/2);
			// Water is the rendered surface plane. Its composite bank bounds must
			// never form an invisible lid over floating lilies and low bank plants.
			float top=prop.Kind=="water" ? y : y+MathF.Max(.02f,prop.Height);
			if(WorldInteractionMath.TryBounds(origin,direction,new(prop.Bounds.X,y,prop.Bounds.Y),new(prop.Bounds.Z,top,prop.Bounds.W),out float distance) && distance<nearest)
			{nearest=distance;selected=prop;}
		}
		return selected;
	}
	private void OpenContext(string title,List<MenuAction> actions)
	{
		CloseContext();ContextTitle=title;contextActions.AddRange(actions);ContextActions=string.Join(" | ",actions.ConvertAll(a=>a.Label));
		bool compact=HudLayout.Calculate(HudWidth,HudHeight).Compact;ContextHeaderHeight=compact ? 28 : 34;ContextRowHeight=compact ? 26 : 30;
		float menuWidth=MathF.Max(compact ? 236 : 284,title.Length*(compact ? 6 : 7.5f)+32);foreach(MenuAction action in actions) menuWidth=MathF.Max(menuWidth,action.Label.Length*(compact ? 6 : 7.5f)+32);
		Vector4 rect=InventoryUiLogic.ClampPopup(Input.MousePosition,new(menuWidth,ContextHeaderHeight+ContextRowHeight*actions.Count+4),new(HudWidth,HudHeight));
		ContextX=rect.X;ContextY=rect.Y;ContextWidth=rect.Z;ContextHeight=rect.W;
		contextPanel=contextWidgets.Own(Ui.CreateImage(canvas));contextPanel.Name="Oathmere context panel";Place(contextPanel,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);Ui.SetImageColor(contextPanel,Ink);Ui.SetImageCornerRadius(contextPanel,6);
		Entity contextBody=contextWidgets.Own(Ui.CreateImage(canvas));Place(contextBody,Vector2.Zero,rect.X+1,rect.Y+1,rect.Z-2,rect.W-2);Ui.SetImageColor(contextPanel,HudTheme.Trim);Ui.SetImageColor(contextBody,HudTheme.Body);
		Ui.SetImageCornerRadius(contextPanel,0);Ui.SetImageCornerRadius(contextBody,0);
		contextHover=contextWidgets.Own(Ui.CreateImage(canvas));Ui.SetImageColor(contextHover,HudTheme.Hover);contextHover.SetActive(false);
		Entity separator=contextWidgets.Own(Ui.CreateImage(canvas));Place(separator,Vector2.Zero,rect.X+12,rect.Y+ContextHeaderHeight-2,rect.Z-24,1);Ui.SetImageColor(separator,HudTheme.Trim);
		Vector4 headingRect=InventoryUiLogic.ContextTextRect(rect,-1,ContextHeaderHeight,ContextRowHeight);
		Entity heading=contextWidgets.Own(Ui.CreateText(canvas,title));heading.Name="Oathmere context heading";Place(heading,Vector2.Zero,headingRect.X,headingRect.Y,headingRect.Z,headingRect.W);Ui.SetTextColor(heading,Gold);Ui.SetFontSize(heading,compact ? 12 : 16);Ui.SetFont(heading,"Cinzel");Ui.SetTextWrap(heading,false);
		for(int i=0;i<actions.Count;i++)
		{
			Vector4 actionRect=InventoryUiLogic.ContextTextRect(rect,i,ContextHeaderHeight,ContextRowHeight);
			Entity label=contextWidgets.Own(Ui.CreateText(canvas,actions[i].Label));label.Name="Oathmere context action";Place(label,Vector2.Zero,actionRect.X,actionRect.Y,actionRect.Z,actionRect.W);Ui.SetTextColor(label,actions[i].Command=="drop" ? HudTheme.Error : actions[i].Command=="cancel" ? HudTheme.Muted : i==0 ? Gold : Cream);Ui.SetFontSize(label,compact ? 11 : 14);Ui.SetTextWrap(label,false);
		}
		ContextOpen=true;CameraDragging=false;UpdateContextHover();
	}
	private void UpdateContextHover()
	{
		int row=(int)((Input.MousePosition.Y-ContextY-ContextHeaderHeight)/ContextRowHeight);bool hover=Contains(new(ContextX,ContextY+ContextHeaderHeight,ContextWidth,ContextHeight-ContextHeaderHeight),Input.MousePosition) && row>=0 && row<contextActions.Count;
		contextHover.SetActive(hover);if(hover) Place(contextHover,Vector2.Zero,ContextX+2,ContextY+ContextHeaderHeight+row*ContextRowHeight,ContextWidth-4,ContextRowHeight);
		ContextPreview=hover ? contextActions[row].Hint : "";
	}
	private void CloseContext()
	{
		contextWidgets.DestroyAll(DestroyOwned);contextPanel=default;ContextOpen=false;contextActions.Clear();ContextTitle=ContextActions=ContextPreview="";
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
			case "examine":commandNotice.Show(ItemName(action.Item)+": "+ItemExamine(action.Item));return;
			case "world-examine":commandNotice.Show(action.Item);return;
			case "select":SelectedItem=action.Item;selectedItemSlot=action.Slot;commandNotice.Show("Use "+ItemName(action.Item)+" on a world target.");return;
			case "equip":case "unequip":case "drop":case "eat":SendItemCommand(action.Command,action.Item,action.Count,slotHint:action.Slot,equipmentSlot:action.Equipment);return;
			case "use":SelectedItem=action.Item;UseSelected(action.Target);return;
			case "work":SendWorkCommand(action.Target,action.Item);return;
			default:SendCommand(action.Command,action.Target,action.Ground);return;
		}
	}
	private void UseSelected(int target)
	{
		if(target<=0) {commandNotice.Show("That item cannot be used there.");SelectedItem="";return;}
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
