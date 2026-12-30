using System;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	public string BagSlotItems="",DragItem="",InventoryActionHint="";
	public bool InventoryDragging,DragFromEquipment,DragWillDrop;
	public int DragSourceSlot=-1,DragTargetSlot=-1;
	private string[]? authoritativeBagSlots;
	private readonly InventoryGesture inventoryGesture=new();
	private Entity dragGhost,dragGhostCount,dragTargetHighlight;
	private bool suppressItemRelease;
	private int selectedItemSlot=-1;
	private float inventoryUiClock,hoverStarted;
	private string previousHover="";
	private int previousHoverSlot=-2;
	private void BuildInventoryGestureHud()
	{
		dragTargetHighlight=Panel(Vector2.Zero,0,0,1,1);StyleDropTarget(dragTargetHighlight);
		dragGhost=ItemImage(canvas);dragGhostCount=TextElement(Vector2.Zero,0,0,42,16,"",11,Gold);
		dragGhost.SetActive(false);dragGhostCount.SetActive(false);dragTargetHighlight.SetActive(false);
	}
	private void ReadBagSnapshot(JsonElement root)
	{
		if(root.TryGetProperty("bagSlots",out JsonElement slots)) {authoritativeBagSlots=new string[28];int i=0;foreach(JsonElement slot in slots.EnumerateArray()) authoritativeBagSlots[i++]=slot.GetString()!;}
		else authoritativeBagSlots=null;
		RefreshDisplayedSlots();
		if(inventoryGesture.Active && !inventoryGesture.SourceMatches(GestureSourceItem())) CancelInventoryGesture();
		if(SelectedItem.Length>0 && (!inventory.TryGetValue(SelectedItem,out int count) || count<=0 || authoritativeBagSlots!=null && selectedItemSlot>=0 && authoritativeBagSlots[selectedItemSlot]!=SelectedItem))
		{
			SelectedItem="";selectedItemSlot=-1;
		}
		if(authoritativeBagSlots==null) selectedItemSlot=-1;
	}
	private void RefreshDisplayedSlots()
	{
		int total=InventoryUiLogic.SlotCount(inventory),pages=(int)Math.Max(1,((long)total+27)/28);BackpackPage=Math.Clamp(BackpackPage,0,pages-1);
		displayedSlots.Clear();displayedSlots.AddRange(InventoryUiLogic.DisplaySlots(inventory,authoritativeBagSlots,BackpackPage));
		BagSlotItems=string.Join("|",InventoryUiLogic.DisplaySlots(inventory,authoritativeBagSlots,0).ConvertAll(slot=>slot.Item));
		BackpackItems=string.Join("|",displayedSlots.ConvertAll(slot=>slot.Item));
	}
	private int PhysicalSlotUnderPointer()
	{
		if(!BackpackVisible)return -1;
		if(SkillsOpen || JournalOpen) return -1;
		for(int i=0;i<28;i++) if(Contains(backpackLayout.Slot(i),HudPointer)) return i;return -1;
	}
	private string GestureSourceItem()=>inventoryGesture.FromEquipment ? EquipmentAt(draggedEquipmentSlot) : inventoryGesture.Source>=0 && inventoryGesture.Source<displayedSlots.Count ? displayedSlots[inventoryGesture.Source].Item : "";
	private void CancelInventoryGesture(bool swallowRelease=true)
	{
		if(inventoryGesture.Active && swallowRelease) suppressItemRelease=true;
		inventoryGesture.Cancel();InventoryDragging=DragFromEquipment=DragWillDrop=false;DragSourceSlot=DragTargetSlot=-1;DragItem="";dragEquipmentTarget="";
		dragGhost.SetActive(false);dragGhostCount.SetActive(false);dragTargetHighlight.SetActive(false);previousHover="";hoverStarted=inventoryUiClock;
	}
	private void ResetInventoryPlacement()
	{
		CancelInventoryGesture();authoritativeBagSlots=null;BagSlotItems="";selectedItemSlot=-1;
	}
	private bool HandleInventoryGesture(int slot,bool weapon)
	{
		bool pressed=Input.IsMousePressed(MouseButton.Left),held=Input.IsMouseDown(MouseButton.Left),released=Input.IsMouseReleased(MouseButton.Left);
		if(suppressItemRelease)
		{
			if(released) {suppressItemRelease=false;return true;}
			// A fresh press proves the cancelled pointer sequence has ended, even if focus lost its release.
			if(pressed) suppressItemRelease=false;
			else if(held) return true;
		}
		if(inventoryGesture.Active)
		{
			if(!Connected || SkillsOpen || JournalOpen || !inventoryGesture.SourceMatches(GestureSourceItem())) {CancelInventoryGesture();if(released) suppressItemRelease=false;return true;}
			inventoryGesture.Move(HudPointer,held,released);
			if(inventoryGesture.Dragging) {SelectedItem="";selectedItemSlot=-1;}
			if(inventoryGesture.Dragging && (BackpackPage!=0 || authoritativeBagSlots==null)) {CancelInventoryGesture();if(released) suppressItemRelease=false;return true;}
			InventoryDragging=inventoryGesture.Dragging;DragFromEquipment=inventoryGesture.FromEquipment;DragSourceSlot=inventoryGesture.Source;DragItem=inventoryGesture.Item;
			int target=PhysicalSlotUnderPointer();string equipmentTarget=EquipmentSlotUnderPointer();
			bool canPlace=BackpackPage==0 && authoritativeBagSlots!=null && target>=0 && target!=inventoryGesture.Source && (!inventoryGesture.FromEquipment || displayedSlots[target].Item.Length==0);
			bool canEquip=!inventoryGesture.FromEquipment && BackpackPage==0 && authoritativeBagSlots!=null && WardrobeUiLogic.CanEquip(inventoryGesture.Item,equipmentTarget);
			Vector2 pointer=HudPointer;
			DragWillDrop=inventoryGesture.Dragging && !inventoryGesture.FromEquipment && !PointerOnHud() && pointer.X>=0 && pointer.Y>=0 && pointer.X<HudWidth && pointer.Y<HudHeight;
			DragTargetSlot=canPlace ? target : canEquip ? -2 : -1;dragEquipmentTarget=canEquip ? equipmentTarget : "";
			if(released)
			{
				if(inventoryGesture.Dragging)
				{
					if(canPlace) {if(inventoryGesture.FromEquipment) SendItemCommand("unequip",inventoryGesture.Item,slotHint:target,equipmentSlot:draggedEquipmentSlot);else SendReorder(inventoryGesture.Source,target);}
					else if(canEquip) SendItemCommand("equip",inventoryGesture.Item,slotHint:inventoryGesture.Source);
					else if(DragWillDrop) SendItemCommand("drop",inventoryGesture.Item,InventoryUiLogic.Stacks(inventoryGesture.Item) ? displayedSlots[inventoryGesture.Source].Count : 1,slotHint:inventoryGesture.Source);
				}
				else if(inventoryGesture.FromEquipment ? EquipmentSlotUnderPointer()==draggedEquipmentSlot : slot==inventoryGesture.Source) ClickInventoryItem(inventoryGesture.Item,inventoryGesture.FromEquipment,inventoryGesture.Source);
				CancelInventoryGesture(false);return true;
			}
			return true;
		}
		if(pressed && (slot>=0 || weapon))
		{
			if(!Connected) return true;
			string item=weapon ? EquipmentAt(draggedEquipmentSlot) : displayedSlots[slot].Item;
			inventoryGesture.Begin(weapon ? -1 : slot,item,weapon,HudPointer);DragSourceSlot=weapon ? -1 : slot;DragItem=item;DragFromEquipment=weapon;
			// At low frame rates both SDK edges may arrive in one poll.
			return released ? HandleInventoryGesture(slot,weapon) : true;
		}
		return false;
	}
	private void ClickInventoryItem(string item,bool equipped,int slot)
	{
		int hint=authoritativeBagSlots!=null && BackpackPage==0 ? slot : -1;
		if(equipped) SendItemCommand("unequip",item,equipmentSlot:draggedEquipmentSlot);
		else if(SelectedItem.Length>0) {string held=SelectedItem;SelectedItem="";selectedItemSlot=-1;if(held!=item && !TryCombine(held,item))commandNotice.Show("Those items cannot be combined.");}
		else if(InventoryUiLogic.IsEquipment(item)) SendItemCommand("equip",item,slotHint:hint);
		else if(InventoryUiLogic.IsFood(item)) SendItemCommand("eat",item,slotHint:hint);
		else {SelectedItem=item;selectedItemSlot=hint;commandNotice.Show("Use "+ItemIcon(item)+" on another item or something in the world.");}
	}
	private void SendReorder(int from,int to)
	{
		if(!Connected || connection==null) return;CommandSequence=++sequence;
		if(!connection.Send("{\"v\":1,\"type\":\"reorder\",\"seq\":"+sequence+",\"from\":"+from+",\"to\":"+to+"}")) LoseConnection("Send failed: "+connection.LastError);
	}
	private void UpdateInventoryGestureHud()
	{
		bool show=inventoryGesture.Active && InventoryDragging && !SkillsOpen && !JournalOpen;
		dragGhost.SetActive(show);dragGhostCount.SetActive(show);dragTargetHighlight.SetActive(show && DragTargetSlot!=-1);
		if(!show) return;
		SetIcon(dragGhost,DragItem);Ui.SetImageColor(dragGhost,new(1,1,1,.8f));
		float size=MathF.Max(22,MathF.Min(36,backpackLayout.Cell));Vector2 at=HudPointer+new Vector2(10,10);
		Place(dragGhost,Vector2.Zero,at.X,at.Y,size,size);Place(dragGhostCount,Vector2.Zero,at.X,at.Y+size-12,90,16);
		Ui.SetText(dragGhostCount,DragWillDrop ? "Drop" : InventoryUiLogic.Stacks(DragItem) && inventory.TryGetValue(DragItem,out int coins) ? CompactCount(coins) : "");
		if(DragWillDrop) Ui.SetText(hoverText,"Release to drop "+ItemIcon(DragItem));
		if(DragTargetSlot!=-1) {Vector4 target=DragTargetSlot==-2 ? EquipmentRect(dragEquipmentTarget) : backpackLayout.Slot(DragTargetSlot);Place(dragTargetHighlight,Vector2.Zero,target.X,target.Y,target.Z,target.W);}
	}
}
