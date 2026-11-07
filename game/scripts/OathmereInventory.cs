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
	public string BackpackItems="";
	private sealed class ItemInfo
	{
		public string Id="",Name="",Description="",Icon="";
		public int Damage,Value;
		public float Weight;
	}
	private sealed class SceneryInfo
	{
		public string Name="",Examine="",Kind="";
		public Vector4 Bounds;
	}
	private sealed class GroundDrop
	{
		public int Id,Count;
		public string Item="";
		public Vector3 Position;
		public Entity Icon;
		public WorldLabel Label=null!;
	}
	private readonly record struct MenuAction(string Label,string Command,string Item="",int Target=0,int Count=0,Vector2 Ground=default);
	private readonly Dictionary<string,ItemInfo> itemCatalog=new();
	private readonly Dictionary<string,int> inventory=new();
	private readonly List<SceneryInfo> scenery=new();
	private readonly Dictionary<int,GroundDrop> groundItems=new();
	private readonly UiTextureAssignmentCache<Entity> iconTextures=new();
	private readonly UiWidgetOwnership<Entity> hudWidgets=new(),contextWidgets=new();
	private readonly List<BackpackSlot> displayedSlots=new();
	private readonly List<MenuAction> contextActions=new();
	private readonly Entity[] slotBackground=new Entity[28],slotIcon=new Entity[28],slotCount=new Entity[28];
	private Entity weaponIcon,weaponText,bagPageText,bagPrevious,bagNext,tooltipPanel,tooltipText,contextPanel;
	private BackpackLayout backpackLayout;
	private Vector2 contextGround;
	private bool itemHudReady;
	private bool contextClosedForResize;
	private string ItemName(string id) => itemCatalog.TryGetValue(id,out ItemInfo? info) ? info.Name : id;
	private string ItemExamine(string id) => itemCatalog.TryGetValue(id,out ItemInfo? info) ? info.Description+$"\nValue {info.Value} coins / Weight {info.Weight:0.#}"+(info.Damage>0 ? $" / Damage {info.Damage}" : "") : "An unfamiliar item.";
	private void ReadItemsAndScenery(JsonElement root)
	{
		foreach(JsonElement item in root.GetProperty("items").EnumerateArray())
		{
			string id=Text(item,"id");
			if (!InventoryUiLogic.IsKnown(id)) continue;
			itemCatalog[id]=new() {Id=id,Name=Text(item,"name"),Description=Text(item,"description"),Icon=Text(item,"icon"),Damage=Integer(item,"attackDamage"),Value=Integer(item,"value"),Weight=Number(item,"weight")};
		}
		foreach(string key in new[]{"buildings","water","scenery"})
		{
			if (!root.TryGetProperty(key,out JsonElement values)) continue;
			foreach(JsonElement value in values.EnumerateArray())
			{
				Vector4 bounds;
				if(value.TryGetProperty("minX",out _)) bounds=new(Number(value,"minX"),Number(value,"minZ"),Number(value,"maxX"),Number(value,"maxZ"));
				else
				{
					float radius=value.TryGetProperty("radius",out JsonElement r) ? r.GetSingle() : 1;
					float x=Number(value,"x"),z=Number(value,"z"); bounds=new(x-radius,z-radius,x+radius,z+radius);
				}
				scenery.Add(new() {Name=Text(value,"name"),Kind=value.TryGetProperty("kind",out JsonElement kind) ? kind.GetString() ?? key : key,Examine=value.TryGetProperty("examine",out JsonElement examine) ? examine.GetString() ?? "" : key=="water" ? "Willows trail their leaves over the quiet water. The mere cannot be crossed on foot." : "Stone and timber shelter the people of Willowmere.",Bounds=bounds});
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
		for(int i=0;i<28;i++)
		{
			slotBackground[i]=hudWidgets.Own(Ui.CreateImage(canvas));Ui.SetImageColor(slotBackground[i],new(.27f,.20f,.12f,1));
			slotIcon[i]=ItemImage(canvas);
			slotCount[i]=TextElement(Vector2.Zero,0,0,30,16,"",11,Gold);
		}
		weaponIcon=ItemImage(canvas);
		weaponText=TextElement(Vector2.Zero,0,0,120,34,"Unarmed\nDamage 2",12,Cream);
		bagPageText=TextElement(Vector2.Zero,0,0,100,18,"",11,Gold);
		bagPrevious=Button("<",Vector2.Zero,0,0,22,18);bagNext=Button(">",Vector2.Zero,0,0,22,18);
		tooltipPanel=Panel(Vector2.Zero,0,0,260,94);tooltipText=TextElement(Vector2.Zero,0,0,240,82,"",12,Cream);
		tooltipPanel.SetActive(false);tooltipText.SetActive(false);
		itemHudReady=true;LayoutItemHud();
	}
	private void LayoutItemHud()
	{
		if(!itemHudReady) return;
		backpackLayout=InventoryUiLogic.Layout(HudWidth,HudHeight);
		Vector4 panel=backpackLayout.Panel;
		void Rect(Entity entity,Vector4 rect)=>Place(entity,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);
		Rect(statsPanel,panel);
		Rect(journalText,new(panel.X+12,panel.Y+9,panel.Z-24,18));Ui.SetFontSize(journalText,13);Ui.SetText(journalText,"TRAVELLER");
		Rect(healthText,new(panel.X+12,panel.Y+26,panel.Z-24,27));Ui.SetFontSize(healthText,11);
		Rect(questText,new(panel.X+12,panel.Y+54,panel.Z-24,15));Ui.SetFontSize(questText,10);
		Rect(inventoryText,new(panel.X+12,panel.Y+95,panel.Z-24,13));Ui.SetFontSize(inventoryText,10);
		Rect(weaponIcon,backpackLayout.Weapon);
		Rect(weaponText,new(panel.X+42,panel.Y+70,panel.Z-54,24));Ui.SetFontSize(weaponText,10);
		for(int i=0;i<28;i++)
		{
			Vector4 r=backpackLayout.Slot(i);Rect(slotBackground[i],r);
			float iconSize=MathF.Min(r.Z,r.W)-4;
			Rect(slotIcon[i],new(r.X+(r.Z-iconSize)/2,r.Y+2,iconSize,iconSize));
			Rect(slotCount[i],new(r.X+1,r.Y+MathF.Max(0,r.W-13),r.Z-2,13));Ui.SetFontSize(slotCount[i],backpackLayout.Cell<24 ? 9 : 11);
		}
		Rect(bagPageText,new(panel.X+44,panel.Y+panel.W-17,panel.Z-88,15));
		Rect(bagPrevious,new(panel.X+12,panel.Y+panel.W-19,24,17));Rect(bagNext,new(panel.X+panel.Z-36,panel.Y+panel.W-19,24,17));
		Vector4 first=backpackLayout.Slot(0);FirstSlotX=first.X+first.Z/2;FirstSlotY=first.Y+first.W/2;
		WeaponX=backpackLayout.Weapon.X+11;WeaponY=backpackLayout.Weapon.Y+11;
		SlotStepX=(panel.Z-24)/4;SlotStepY=backpackLayout.Cell;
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
		List<BackpackSlot> all=InventoryUiLogic.Slots(inventory,BackpackPage*28,28);
		displayedSlots.Clear();
		for(int i=0;i<28;i++)
		{
			int index=i;string item=index<all.Count ? all[index].Item : "";
			if(index<all.Count) displayedSlots.Add(all[index]);
			SetIcon(slotIcon[i],item);Ui.SetText(slotCount[i],index<all.Count && all[index].Count>1 ? CompactCount(all[index].Count) : "");
			Ui.SetImageColor(slotBackground[i],SelectedItem==item && item.Length>0 ? new(.55f,.41f,.17f,1) : new(.27f,.20f,.12f,1));
		}
		BackpackItems=string.Join("|",displayedSlots.ConvertAll(slot=>slot.Item));
		SetIcon(weaponIcon,EquippedWeapon);
		Ui.SetText(weaponText,EquippedWeapon.Length>0 ? ItemName(EquippedWeapon)+"\nEquipped / right-click" : "Unarmed / Damage 2");
		Ui.SetText(bagPageText,pages>1 ? $"Page {BackpackPage+1}/{pages}" : "28 physical slots");
		bagPrevious.SetActive(pages>1);bagNext.SetActive(pages>1);
		if(PendingCoins>0) Ui.SetText(inventoryText,$"BAG {InventorySlotsUsed}/28  Pending coins {PendingCoins}");
		if(SelectedItem.Length>0) Ui.SetText(hoverText,"Use "+ItemName(SelectedItem)+" on a world target / Esc: cancel");
		foreach(GroundDrop drop in groundItems.Values)
		{
			Vector2 screen=Camera.WorldToScreen(drop.Position+Vector3.UnitY*.35f);
			bool show=Connected && screen.X>=0 && screen.Y>=0;
			drop.Icon.SetActive(show);if(show) Place(drop.Icon,Vector2.Zero,screen.X-10,screen.Y-10,20,20);
			drop.Label.Track(drop.Position+Vector3.UnitY*.7f,show && ShowTarget(drop.Id,drop.Position) ? ItemName(drop.Item)+(drop.Count>1 ? $" x{drop.Count}" : "") : "");
		}
		UpdateTooltip();
	}
	private bool Contains(Vector4 rect,Vector2 point)=>point.X>=rect.X && point.Y>=rect.Y && point.X<rect.X+rect.Z && point.Y<rect.Y+rect.W;
	private int SlotUnderPointer()
	{
		for(int i=0;i<displayedSlots.Count;i++) if(Contains(backpackLayout.Slot(i),Input.MousePosition)) return i;
		return -1;
	}
	private void UpdateTooltip()
	{
		int slot=SlotUnderPointer();HoverItem=slot>=0 ? displayedSlots[slot].Item : Contains(backpackLayout.Weapon,Input.MousePosition) ? EquippedWeapon : "";
		bool show=HoverItem.Length>0 && !ContextOpen;
		tooltipPanel.SetActive(show);tooltipText.SetActive(show);
		if(!show) return;
		Vector4 rect=InventoryUiLogic.ClampPopup(Input.MousePosition+new Vector2(16,20),new(270,100),new(HudWidth,HudHeight));
		Place(tooltipPanel,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);
		Place(tooltipText,Vector2.Zero,rect.X+9,rect.Y+7,rect.Z-18,rect.W-14);
		Ui.SetText(tooltipText,ItemName(HoverItem)+(inventory.TryGetValue(HoverItem,out int amount) ? $" / Backpack {amount}" : " / Equipped")+"\n"+ItemExamine(HoverItem));
	}
	private bool HandleItemInput()
	{
		if(!itemHudReady) return false;
		if(contextClosedForResize) {contextClosedForResize=false;return true;}
		if(Input.IsKeyPressed(Key.Escape))
		{
			bool consumed=ContextOpen || SelectedItem.Length>0;CloseContext();SelectedItem="";return consumed;
		}
		if(ContextOpen)
		{
			if(Input.IsMousePressed(MouseButton.Left))
			{
				int row=(int)((Input.MousePosition.Y-ContextY-25)/24);
				if(Contains(new(ContextX,ContextY+25,ContextWidth,ContextHeight-25),Input.MousePosition) && row>=0 && row<contextActions.Count)
				{
					MenuAction action=contextActions[row];CloseContext();RunMenuAction(action);
				}
				else CloseContext();
				return true;
			}
			if(Input.IsMousePressed(MouseButton.Right)) { CloseContext();return true; }
			return true;
		}
		if(Ui.WasActivated(bagPrevious)) { BackpackPage=Math.Max(0,BackpackPage-1);return true; }
		if(Ui.WasActivated(bagNext)) { BackpackPage++;return true; }
		int slot=SlotUnderPointer();bool weapon=Contains(backpackLayout.Weapon,Input.MousePosition) && EquippedWeapon.Length>0;
		if(Input.IsMousePressed(MouseButton.Right))
		{
			if(slot>=0) OpenInventoryMenu(displayedSlots[slot].Item,displayedSlots[slot].Count,false);
			else if(weapon) OpenInventoryMenu(EquippedWeapon,1,true);
			else if(!PointerOnHud()) { Pick();OpenWorldMenu(); }
			else OpenContext("Traveller's journal",new() {new("Examine","world-examine","A 28-slot backpack and a record of your travels. Right-click an item for its actions."),new("Cancel","cancel")});
			return true;
		}
		if(Input.IsMousePressed(MouseButton.Left) && (slot>=0 || weapon))
		{
			if(weapon) SendItemCommand("unequip",EquippedWeapon);
			else
			{
				string item=displayedSlots[slot].Item;
				if(SelectedItem.Length>0) { commandNotice.Show("Those items cannot be combined.");SelectedItem=""; }
				else if(InventoryUiLogic.IsWeapon(item)) SendItemCommand("equip",item);
				else {SelectedItem=item;commandNotice.Show("Use "+ItemName(item)+" on a world target.");}
			}
			return true;
		}
		return false;
	}
	private void OpenInventoryMenu(string item,int count,bool equipped)
	{
		List<MenuAction> actions=new();
		if(equipped) actions.Add(new("Unequip","unequip",item));
		else
		{
			if(InventoryUiLogic.IsWeapon(item)) actions.Add(new("Equip","equip",item));
			actions.Add(new("Use","select",item));actions.Add(new("Drop one","drop",item,Count:1));
			if(count>1) actions.Add(new("Drop stack","drop",item,Count:count));
		}
		actions.Add(new("Examine","examine",item));actions.Add(new("Cancel","cancel"));OpenContext(ItemName(item),actions);
	}
	private void OpenWorldMenu()
	{
		List<MenuAction> actions=new();string title="Ground",description="Grass and well-worn paths surround Willowmere.";
		bool groundHit=TryGround(Input.MousePosition,out contextGround);
		foreach(Resource resource in resources) if(resource.Id==hoverTarget)
		{
			title=resource.Kind=="tree" ? "Willow tree" : "Copper rock";description=resource.Kind=="tree" ? "Long leaves shelter a supply of flexible willow wood." : "Copper glints between the rock's rough edges.";
			if(resource.Available) actions.Add(new(resource.Kind=="tree" ? "Chop" : "Mine","gather",Target:resource.Id));
		}
		if(hoverTarget==guideId) {title=guide.Name;description="Elowen welcomes travellers and needs five willow logs.";actions.Add(new("Talk-to","talk",Target:guideId));}
		else if(hoverTarget==slimeId && slimeAlive) {title=slime.Name;description="A restless creature from the meadow.";actions.Add(new("Attack","attack",Target:slimeId));}
		else if(groundItems.TryGetValue(hoverTarget,out GroundDrop? drop)) {title=ItemName(drop.Item);description=ItemExamine(drop.Item);actions.Add(new("Take","pickup",Target:drop.Id));}
		if(title=="Ground")
		{
			foreach(var actor in actors) if(actor.Key!=PlayerId && Vector2.Distance(Input.MousePosition,Camera.WorldToScreen(actor.Value.Entity.Position+Vector3.UnitY))<28)
			{title=actor.Value.Name;description="A fellow traveller in Oathmere.";break;}
			foreach(SceneryInfo prop in scenery) if(title=="Ground" && groundHit && contextGround.X>=prop.Bounds.X && contextGround.X<prop.Bounds.Z && contextGround.Y>=prop.Bounds.Y && contextGround.Y<prop.Bounds.W)
			{title=prop.Name;description=prop.Examine;if(prop.Kind=="ground") actions.Add(new("Walk here","move",Ground:contextGround));break;}
			if(title=="Ground" && groundHit && contextGround.X>=minBounds.X && contextGround.X<maxBounds.X && contextGround.Y>=minBounds.Y && contextGround.Y<maxBounds.Y) actions.Add(new("Walk here","move",Ground:contextGround));
		}
		if(SelectedItem.Length>0) actions.Insert(0,new("Use "+ItemName(SelectedItem)+" -> "+title,"use",SelectedItem,hoverTarget));
		actions.Add(new("Examine","world-examine",description));actions.Add(new("Cancel","cancel"));OpenContext(title,actions);
	}
	private void OpenContext(string title,List<MenuAction> actions)
	{
		CloseContext();ContextTitle=title;contextActions.AddRange(actions);ContextActions=string.Join(" | ",actions.ConvertAll(a=>a.Label));
		Vector4 rect=InventoryUiLogic.ClampPopup(Input.MousePosition,new(250,25+24*actions.Count),new(HudWidth,HudHeight));
		ContextX=rect.X;ContextY=rect.Y;ContextWidth=rect.Z;ContextHeight=rect.W;
		contextPanel=contextWidgets.Own(Ui.CreateImage(canvas));contextPanel.Name="Oathmere context panel";Place(contextPanel,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);Ui.SetImageColor(contextPanel,Ink);Ui.SetImageCornerRadius(contextPanel,0);
		Vector4 headingRect=InventoryUiLogic.ContextTextRect(rect,-1);
		Entity heading=contextWidgets.Own(Ui.CreateText(canvas,title));heading.Name="Oathmere context heading";Place(heading,Vector2.Zero,headingRect.X,headingRect.Y,headingRect.Z,headingRect.W);Ui.SetTextColor(heading,Gold);Ui.SetFontSize(heading,13);
		for(int i=0;i<actions.Count;i++)
		{
			Vector4 actionRect=InventoryUiLogic.ContextTextRect(rect,i);
			Entity label=contextWidgets.Own(Ui.CreateText(canvas,actions[i].Label));label.Name="Oathmere context action";Place(label,Vector2.Zero,actionRect.X,actionRect.Y,actionRect.Z,actionRect.W);Ui.SetTextColor(label,Cream);Ui.SetFontSize(label,13);
		}
		ContextOpen=true;CameraDragging=false;
	}
	private void CloseContext()
	{
		contextWidgets.DestroyAll(DestroyOwned);contextPanel=default;ContextOpen=false;contextActions.Clear();ContextTitle=ContextActions="";
	}
	private void RunMenuAction(MenuAction action)
	{
		switch(action.Command)
		{
			case "cancel":return;
			case "examine":commandNotice.Show(ItemName(action.Item)+": "+ItemExamine(action.Item));return;
			case "world-examine":commandNotice.Show(action.Item);return;
			case "select":SelectedItem=action.Item;commandNotice.Show("Use "+ItemName(action.Item)+" on a world target.");return;
			case "equip":case "unequip":case "drop":SendItemCommand(action.Command,action.Item,action.Count);return;
			case "use":SelectedItem=action.Item;UseSelected(action.Target);return;
			default:SendCommand(action.Command,action.Target,action.Ground);return;
		}
	}
	private void UseSelected(int target)
	{
		if(target<=0) {commandNotice.Show("That item cannot be used there.");SelectedItem="";return;}
		SendItemCommand("use",SelectedItem,0,target);SelectedItem="";
	}
	private static string CompactCount(int count)=>count>=1000000000 ? (count/1000000000f).ToString("0.#")+"b" : count>=1000000 ? (count/1000000f).ToString("0.#")+"m" : count>=10000 ? (count/1000f).ToString("0.#")+"k" : count.ToString();
	private void SendItemCommand(string type,string item,int count=0,int target=0)
	{
		if(!Connected || connection==null) return;
		string extra=type=="unequip" ? ",\"slot\":\"weapon\"" : ",\"item\":"+Quote(item);
		if(type=="drop") extra+=",\"count\":"+count;
		if(type=="use") extra+=",\"target\":"+target;
		CommandSequence=++sequence;
		if(!connection.Send("{\"v\":1,\"type\":"+Quote(type)+",\"seq\":"+sequence+extra+"}")) Leave("Send failed: "+connection.LastError);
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
