using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using AetherCore;
public sealed partial class OathmereClient
{
	private AvatarStyle localAppearance;
	private readonly Dictionary<string,string> localEquipment=new();
	private string EquipmentAt(string slot)=>slot=="weapon" ? EquippedWeapon : localEquipment.GetValueOrDefault(slot,"");
	private sealed class HudSkin {public Entity Label;}
	private readonly Dictionary<Entity,HudSkin> hudSkins=new();
	public void CheckWardrobeDispatch()
	{
		static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
		HudWidth=574;HudHeight=323;Connected=true;connection=new();BuildItemHud();BuildWardrobeHud();
		foreach(Vector2 size in new[]{new Vector2(574,323),new Vector2(640,360),new Vector2(1017,572),new Vector2(1280,720)})
		{
			HudWidth=size.X;HudHeight=size.Y;LayoutWardrobeHud();Vector4 hint=wardrobeLayout.PreviewHint;
			string[] rows=Ui.TextValues[appearanceHint.Id].Split('\n');float line=Ui.LineHeights[appearanceHint.Id];
			Check(Ui.FontSizes[appearanceHint.Id]>=12 && rows.Length*line<=hint.W,"actual measured appearance hint fits its readable reserved rows");
			foreach(string row in rows)Check(Ui.MeasureTextWidth(appearanceHint,row)<=hint.Z+.01f,"actual proportional hint width never triggers an extra renderer wrap");
			Check(hint.Y+hint.W<wardrobeLayout.Apply.Y && wardrobeLayout.Choice(5).Y+wardrobeLayout.Choice(5).W<=hint.Y,"actual hint has separate space between final choice and Apply/Cancel");
			AppearanceOpen=true;float center=WardrobeLiveActorX/HudScale;Check(center>0 && center<size.X && (center<wardrobeLayout.Panel.X || center>wardrobeLayout.Panel.X+wardrobeLayout.Panel.Z),"actual camera public portrait target is outside appearance controls");AppearanceOpen=false;
		}
		HudWidth=574;HudHeight=323;LayoutWardrobeHud();
		GearOpen=true;Connected=false;Ui.Activated=appearanceToggle.Id;HandleWardrobeInput();Ui.Activated=null;
		Check(!AppearanceOpen && connection.Sent.Count==0,"offline appearance cannot frame an absent player or send a command");
		Connected=true;Ui.Activated=appearanceToggle.Id;HandleWardrobeInput();Ui.Activated=null;
		Check(!AppearanceOpen,"appearance waits for an actual local actor");
		actors[PlayerId]=new(){Entity=new(Ui.NextId++),Target=new(20,0,20)};GearOpen=false;
		Ui.Activated=gearToggle.Id;Check(HandleWardrobeInput() && GearOpen,"Gear opens");Ui.Activated=null;
		localEquipment["head"]="ranger_hood";UpdateWardrobeHud();
		Input.MousePosition=new(HeadSlotX,HeadSlotY);Input.Left=true;HandleWardrobeInput();Input.Left=false;Input.Released=true;HandleItemInput();Input.Released=false;
		Check(connection.Sent.Count==1,"head click sends one unequip");
		using(var packet=JsonDocument.Parse(connection.Sent[^1]))Check(packet.RootElement.GetProperty("equipment").GetString()=="head" && !packet.RootElement.TryGetProperty("slot",out _),"head click addresses head slot without invalid legacy destination");
		Ui.Activated=appearanceToggle.Id;HandleWardrobeInput();Ui.Activated=null;
		Check(AppearanceOpen && appearancePreviewActive,"preview opens");
		Ui.Activated=appearanceButtons[0].Id;HandleWardrobeInput();Ui.Activated=null;
		Check(appearancePreview.BodyType==1 && localAppearance.BodyType==0 && connection.Sent.Count==1,"preview is local before Apply");
		Ui.Activated=appearanceApply.Id;HandleWardrobeInput();Ui.Activated=null;
		Check(AppearanceSaving && connection.Sent.Count==2,"Apply sends exactly once");
		using(var packet=JsonDocument.Parse(connection.Sent[^1]))Check(packet.RootElement.GetProperty("appearance").EnumerateObject().Count()==6,"exact six appearance fields");
		OnWardrobeSnapshot(default);Check(AppearanceSaving,"unrelated snapshots cannot acknowledge preview");OnWardrobeSnapshot(appearancePreview);Check(!AppearanceSaving && !appearancePreviewActive,"matching authority acknowledges preview");
		GearOpen=true;Ui.Activated=appearanceToggle.Id;HandleWardrobeInput();Ui.Activated=appearanceButtons[1].Id;HandleWardrobeInput();Ui.Activated=appearanceCancel.Id;HandleWardrobeInput();Ui.Activated=null;Check(connection.Sent.Count==2 && !appearancePreviewActive,"Cancel restores authority without intent");
		using(var world=JsonDocument.Parse("{\"shop\":{\"npc\":101,\"stock\":[{\"item\":\"ranger_hood\",\"price\":8},{\"item\":\"ranger_body\",\"price\":14},{\"item\":\"ranger_legs\",\"price\":10},{\"item\":\"ranger_boots\",\"price\":6}]}}"))ReadWardrobeWorld(world.RootElement);
		OpenSupplies();Input.MousePosition=new(400,220);Check(PointerOnWardrobe() && HandleWardrobeInput(),"shop blocks world input outside panel");
		Ui.Activated=shopButtons[0].Id;HandleWardrobeInput();Check(connection.Sent.Count==2 && ShopFeedback.Contains("2m"),"distant purchase sends no intent and explains distance");
		actors[PlayerId]=new(){Target=guide.Target};Coins=0;HandleWardrobeInput();Check(connection.Sent.Count==2 && ShopFeedback.Contains("more "+ItemIcon("coin")),"unaffordable purchase explains cost without sending a known-invalid intent");
		Coins=40;InventorySlotsUsed=28;HandleWardrobeInput();Check(connection.Sent.Count==2 && ShopFeedback.Contains("space"),"full bag purchase explains the free-slot requirement without an intent");
		Coins=8;HandleWardrobeInput();Check(connection.Sent.Count==3 && Coins==8,"exact payment can consume the last coin stack to free a bag slot without predicting payment");
		Coins=40;InventorySlotsUsed=0;HandleWardrobeInput();Ui.Activated=null;Check(connection.Sent.Count==4 && Coins==40,"nearby purchase sends one intent without predicted coins");
		using(var packet=JsonDocument.Parse(connection.Sent[^1]))Check(packet.RootElement.GetProperty("type").GetString()=="trade" && packet.RootElement.GetProperty("target").GetInt32()==101 && packet.RootElement.GetProperty("item").GetString()=="ranger_hood","shop uses exact configured stock and authoritative target");
		ResetWardrobe();Check(!GearOpen && !AppearanceOpen && !SuppliesOpen,"reset hides all panels");
		Console.WriteLine("Actual wardrobe click, packet, preview acknowledgement/cancel and modal dispatch checks passed.");
		CheckArmorDrags();
		CheckPortraitMasks();
	}
	private void CheckPortraitMasks()
	{
		camera=new(Ui.NextId++);Entity priorRoot=new(Ui.NextId++);Camera.SetRenderRoot(camera,priorRoot);
		static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
		Entity player=new(Ui.NextId++),tool=new(Ui.NextId++){Name="ToolSword"},other=new(Ui.NextId++),body=new(Ui.NextId++),hiddenArmor=new(Ui.NextId++),resident=new(Ui.NextId++);
		Entity.Children[player.Id]=new(){tool};Entity.Children[other.Id]=new(){body,hiddenArmor};
		MeshRenderer.SetVisible(hiddenArmor,false);
		actors.Clear();actors[PlayerId]=new(){Entity=player};actors[PlayerId+1]=new(){Entity=other};
		residents[104]=new(){Entity=resident};
		Connected=AppearanceOpen=appearancePreviewActive=true;
		UpdateAppearancePortrait();
		Check(Camera.GetRenderRoot(camera)==player && MeshRenderer.GetVisible(player) && !MeshRenderer.GetVisible(tool) && MeshRenderer.GetVisible(body) && MeshRenderer.GetVisible(resident),"camera isolates the local subtree without editing other actors' visibility");
		int rootWrites=Camera.RenderRootWrites;portraitVisibility.Restore();UpdateAppearancePortrait();
		Check(Camera.RenderRootWrites==rootWrites,"unchanged preview does not cross the camera ABI every tick");
		RestoreAppearancePortrait();
		Check(Camera.GetRenderRoot(camera)==priorRoot,"portrait exit restores the exact prior camera root");
		Check(MeshRenderer.GetVisible(tool) && MeshRenderer.GetVisible(body) && MeshRenderer.GetVisible(resident) && !MeshRenderer.GetVisible(hiddenArmor),"restore preserves originally hidden armor instead of revealing every part");
		MeshRenderer.SetVisible(hiddenArmor,true);UpdateAppearancePortrait();World.InvalidEntities.Add(priorRoot.Id);ResetWardrobe();
		Check(Camera.GetRenderRoot(camera)==default,"destroyed previous render root clears the preview root on exit");World.InvalidEntities.Remove(priorRoot.Id);
		Check(MeshRenderer.GetVisible(hiddenArmor) && !AppearanceOpen,"reset restores the latest animation visibility after a new portrait frame");
		residents.Clear();
	}

	private void CheckArmorDrags()
	{
		static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
		GearOpen=true;SkillsOpen=JournalOpen=false;connection!.Sent.Clear();inventory.Clear();inventory["ranger_hood"]=1;authoritativeBagSlots=Enumerable.Repeat("",28).ToArray();authoritativeBagSlots[0]="ranger_hood";RefreshDisplayedSlots();suppressItemRelease=false;
		Vector2 Bag(int index){Vector4 r=backpackLayout.Slot(index);return new(r.X+r.Z/2,r.Y+r.W/2);}
		bool Step(){return HandleWardrobeInput() || HandleItemInput();}
		void Drag(Vector2 from,Vector2 to){Input.MousePosition=from;Input.Left=Input.Held=true;Step();Input.Left=false;Input.MousePosition=to;Step();Input.Held=false;Input.Released=true;Step();Input.Released=false;}
		Drag(Bag(0),new(BodySlotX,BodySlotY));Check(connection.Sent.Count==0,"armor cannot equip into wrong gear slot");
		Drag(Bag(0),new(HeadSlotX,HeadSlotY));Check(connection.Sent.Count==1,"armor matching gear target dispatches once");
		using(var packet=JsonDocument.Parse(connection.Sent[^1]))Check(packet.RootElement.GetProperty("type").GetString()=="equip" && packet.RootElement.GetProperty("slot").GetInt32()==0,"equip preserves physical bag source");
		Drag(new(HeadSlotX,HeadSlotY),Bag(0));Check(connection.Sent.Count==1,"armor unequip cannot overwrite occupied bag slot");
		Drag(new(HeadSlotX,HeadSlotY),Bag(5));Check(connection.Sent.Count==2,"armor drags into empty bag");
		using(var packet=JsonDocument.Parse(connection.Sent[^1]))Check(packet.RootElement.GetProperty("equipment").GetString()=="head" && packet.RootElement.GetProperty("slot").GetInt32()==5,"armor unequip preserves gear source and bag destination");
		Input.MousePosition=new(HeadSlotX,HeadSlotY);Input.Right=true;HandleWardrobeInput();Input.Right=false;Check(ContextOpen && contextActions[0].Equipment=="head","head menu addresses head equipment");CloseContext();
		// Hovering a worn piece shows RsGear's card from real item data; it never takes the slot's own clicks or outlives a drag.
		itemCatalog["ranger_hood"]=new ItemInfo{Id="ranger_hood",Name="Ranger hood",Description="A light hood for long walks.",Defense=1,Value=8,Weight=.5f,EquipmentSlot="head"};
		int sent=connection.Sent.Count;Input.MousePosition=new(HeadSlotX,HeadSlotY);inventoryUiClock=0;UpdateTooltip();inventoryUiClock=1;UpdateTooltip();
		Check(GearCard=="Ranger hood|WORN - DEFENSE 1" && cardPanel.ActiveInHierarchy && !tooltipPanel.ActiveInHierarchy,"worn hover shows the gear card instead of the plain tooltip");
		Check(Ui.TextValues[cardFooter.Id]=="Value 8 coins / Weight 0.5" && Ui.TextValues[cardText.Id]=="A light hood for long walks.","card keeps the tooltip's description, value and weight");
		Input.Right=true;HandleWardrobeInput();Input.Right=false;Check(ContextOpen && connection.Sent.Count==sent,"right-click under the card still opens the slot's menu");CloseContext();
		Input.Left=Input.Held=true;HandleWardrobeInput();Input.Left=false;UpdateTooltip();Check(inventoryGesture.Active && GearCard=="" && !cardPanel.ActiveInHierarchy,"a press on the slot starts its drag and hides the card");
		CancelInventoryGesture();Input.Held=false;
		// The compact Gear modal hides ordinary tooltips but keeps its own card, clear of the hovered slot.
		HudWidth=853.3333f;HudHeight=480;LayoutWardrobeHud();Input.MousePosition=new(HeadSlotX,HeadSlotY);inventoryUiClock=0;UpdateTooltip();inventoryUiClock=1;UpdateTooltip();UpdateDockVisibility();
		Check(CompactFullModal && GearCard.Length>0 && tooltipCanvas.ActiveInHierarchy && cardPanel.ActiveInHierarchy && !tooltipPanel.ActiveInHierarchy,"compact Gear keeps its card and hides the plain tooltip");
		HudWidth=1280;HudHeight=720;LayoutWardrobeHud();
		// Try from backpack: an unlocked weapon sends one ordinary equip with its bag slot; a locked one sends nothing.
		connection.Sent.Clear();CombatLevel=1;
		itemCatalog["bronze_sword"]=new ItemInfo{Id="bronze_sword",Name="Bronze sword",Damage=6,RequiredCombatLevel=1};
		itemCatalog["tempered_sword"]=new ItemInfo{Id="tempered_sword",Name="Tempered sword",Damage=9,RequiredCombatLevel=5};
		inventory["bronze_sword"]=1;inventory["tempered_sword"]=1;authoritativeBagSlots[3]="bronze_sword";authoritativeBagSlots[4]="tempered_sword";RefreshDisplayedSlots();
		tryItems.Clear();tryItems.AddRange(new[]{"bronze_sword","tempered_sword"});
		void Try(int index){Vector4 r=wardrobeLayout.Try(index);Input.MousePosition=new(r.X+r.Z/2,r.Y+r.W/2);Input.Left=true;HandleWardrobeInput();Input.Left=false;}
		Try(1);Check(connection.Sent.Count==0,"locked try weapon sends no request");
		Try(0);Check(connection.Sent.Count==1,"try weapon dispatches one equip");
		using(var packet=JsonDocument.Parse(connection.Sent[^1]))Check(packet.RootElement.GetProperty("type").GetString()=="equip" && packet.RootElement.GetProperty("item").GetString()=="bronze_sword" && packet.RootElement.GetProperty("slot").GetInt32()==3,"try equip names the item and its authoritative bag slot");
		ResetWardrobe();Console.WriteLine("Actual armor drag matching, occupied/empty bag and context slot checks passed.");
	}
}
