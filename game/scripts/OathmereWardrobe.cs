using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	public bool GearOpen,AppearanceOpen,SuppliesOpen,AppearanceSaving;
	public string EquippedHead="",EquippedBody="",EquippedLegs="",EquippedFeet="",AppearanceChoices="",ShopFeedback="";
	public float GearToggleX,GearToggleY,AppearanceToggleX,AppearanceToggleY,SuppliesToggleX,SuppliesToggleY,AppearanceApplyX,AppearanceApplyY,AppearanceCancelX,AppearanceCancelY;
	public float HeadSlotX,HeadSlotY,BodySlotX,BodySlotY,LegsSlotX,LegsSlotY,FeetSlotX,FeetSlotY;
	public float AppearanceChoiceX,AppearanceChoiceY,AppearanceChoiceStep,ShopBuyX,ShopBuyY,ShopBuyStep;
	private bool appearancePreviewActive,wardrobeReady;
	private readonly AvatarPortraitVisibility portraitVisibility=new();
	private Entity appearanceRenderCamera,appearancePreviousRenderRoot,appearanceRenderRoot;
	private bool CanPreviewAppearance=>Connected && connection!=null && actors.TryGetValue(PlayerId,out Actor? player) && World.IsValid(player.Entity);
	private void RestoreAppearancePortrait()
	{
		portraitVisibility.Restore();
		if(appearanceRenderCamera.IsValid && World.IsValid(appearanceRenderCamera))Camera.SetRenderRoot(appearanceRenderCamera,World.IsValid(appearancePreviousRenderRoot) ? appearancePreviousRenderRoot : default);
		appearanceRenderCamera=appearancePreviousRenderRoot=appearanceRenderRoot=default;
	}
	private void UpdateAppearancePortrait()
	{
		if(!AppearanceOpen || !appearancePreviewActive || !CanPreviewAppearance){RestoreAppearancePortrait();return;}
		Entity player=actors[PlayerId].Entity;
		if(appearanceRenderCamera!=camera || appearanceRenderRoot!=player)
		{
			RestoreAppearancePortrait();
			appearanceRenderCamera=camera;appearancePreviousRenderRoot=Camera.GetRenderRoot(camera);appearanceRenderRoot=player;
			Camera.SetRenderRoot(camera,player);
		}
		portraitVisibility.Hide(player,toolsOnly:true);
	}
	private AvatarStyle appearancePreview,pendingAppearance;
	private Entity gearToggle,gearPanel,gearTitle,gearClose,appearanceToggle,suppliesToggle,appearancePanel,appearanceTitle,appearanceApply,appearanceCancel,suppliesPanel,suppliesTitle,suppliesClose,shopStatus,shopWalk;
	private Entity appearanceHint;
	private Entity appearanceCanvas;
	private readonly Entity[] gearRows=new Entity[5],gearIcons=new Entity[5],gearLabels=new Entity[5],appearanceButtons=new Entity[6],shopIcons=new Entity[4],shopLabels=new Entity[4],shopButtons=new Entity[4];
	private readonly List<(string Item,int Price)> shopStock=new();
	private int shopNpc=101;
	private WardrobeLayout wardrobeLayout;
	private string draggedEquipmentSlot="weapon",dragEquipmentTarget="";
	public float WardrobeLiveActorX=>(AppearanceOpen ? WardrobeUiLogic.PreviewCenter(wardrobeLayout,new(HudWidth,HudHeight)).X : HudWidth/2)*HudScale;
	private void ReadWardrobeWorld(JsonElement root)
	{
		shopStock.Clear();
		if(!root.TryGetProperty("shop",out JsonElement shop))return;
		shopNpc=Integer(shop,"npc");
		foreach(JsonElement stock in shop.GetProperty("stock").EnumerateArray())
			if(shopStock.Count<4 && InventoryUiLogic.IsEquipment(Text(stock,"item")))shopStock.Add((Text(stock,"item"),Integer(stock,"price")));
	}
	private void BuildWardrobeHud()
	{
		gearToggle=Button("Gear",Vector2.Zero,0,0,50,21);
		gearPanel=FramedPanel(Vector2.Zero,0,0,1,1);gearTitle=TextElement(Vector2.Zero,0,0,1,1,"WORN GEAR",13,Gold);gearClose=Button("Close",Vector2.Zero,0,0,44,22);
		for(int i=0;i<5;i++){gearRows[i]=FramedPanel(Vector2.Zero,0,0,1,1);gearIcons[i]=ItemImage(canvas);gearLabels[i]=TextElement(Vector2.Zero,0,0,1,1,"",11,Cream);}
		appearanceToggle=Button("Appearance",Vector2.Zero,0,0,1,1);suppliesToggle=Button("Elowen's supplies",Vector2.Zero,0,0,1,1);
		Entity gameplayCanvas=canvas;appearanceCanvas=hudWidgets.Own(Ui.CreateCanvas());ConfigureHudCanvas(appearanceCanvas);
		if(!Ui.SetCanvasSortBias(appearanceCanvas,20))throw new InvalidOperationException("Appearance canvas layer is unavailable");
		try
		{
			canvas=appearanceCanvas;
			appearancePanel=FramedPanel(Vector2.Zero,0,0,1,1);appearanceTitle=TextElement(Vector2.Zero,0,0,1,1,"APPEARANCE",13,Gold);
			for(int i=0;i<6;i++)appearanceButtons[i]=Button("",Vector2.Zero,0,0,1,1);
			appearanceApply=Button("Apply",Vector2.Zero,0,0,1,1);appearanceCancel=Button("Cancel",Vector2.Zero,0,0,1,1);
			StylePrimary(appearanceApply);
			appearanceHint=TextElement(Vector2.Zero,0,0,1,1,"Preview your base outfit.\nWorn gear returns when you finish.",12,HudTheme.Muted);
		}
		finally {canvas=gameplayCanvas;}
		suppliesPanel=FramedPanel(Vector2.Zero,0,0,1,1);suppliesTitle=TextElement(Vector2.Zero,0,0,1,1,"ELOWEN'S SUPPLIES",12,Gold);suppliesClose=Button("Close",Vector2.Zero,0,0,1,1);
		for(int i=0;i<4;i++){shopIcons[i]=ItemImage(canvas);shopLabels[i]=TextElement(Vector2.Zero,0,0,1,1,"",10,Cream);shopButtons[i]=Button("Buy",Vector2.Zero,0,0,1,1);}
		shopStatus=TextElement(Vector2.Zero,0,0,1,1,"",10,Cream);shopWalk=Button("Walk to Elowen",Vector2.Zero,0,0,1,1);
		foreach(Entity title in new[]{gearTitle,appearanceTitle,suppliesTitle})Ui.SetFont(title,HudTheme.HeadingFont);
		wardrobeReady=true;LayoutWardrobeHud();UpdateWardrobeHud();
	}
	private void WardrobeRect(Entity entity,Vector4 r)=>Place(entity,Vector2.Zero,r.X,r.Y,r.Z,r.W);
	private void LayoutWardrobeHud()
	{
		if(!wardrobeReady)return;
		CancelInventoryGesture();wardrobeLayout=WardrobeUiLogic.Layout(HudWidth,HudHeight);Vector4 p=wardrobeLayout.Panel;
		WardrobeRect(gearToggle,wardrobeLayout.GearButton);
		foreach(Entity panel in new[]{gearPanel,appearancePanel,suppliesPanel})WardrobeRect(panel,p);
		bool compact=wardrobeLayout.Compact;float padding=wardrobeLayout.Padding;
		// The heading face is wider than its row in compact; shrink all three titles to fit the longest
		float titleSize=compact ? 15 : 20,titleRoom=p.Z-padding*2-62;Ui.SetFontSize(suppliesTitle,titleSize);
		float titleWidth=Ui.MeasureTextWidth(suppliesTitle,"ELOWEN'S SUPPLIES");if(titleWidth>titleRoom)titleSize*=titleRoom/titleWidth;
		foreach(Entity title in new[]{gearTitle,appearanceTitle,suppliesTitle})
		{
			WardrobeRect(title,new(p.X+padding,p.Y+padding+2,titleRoom,compact ? 28 : 34));Ui.SetFontSize(title,titleSize);Ui.SetTextWrap(title,false);
		}
		WardrobeRect(gearClose,wardrobeLayout.Close);WardrobeRect(suppliesClose,wardrobeLayout.Close);
		for(int i=0;i<5;i++)
		{
			Vector4 r=wardrobeLayout.Slot(i);WardrobeRect(gearRows[i],r);float icon=MathF.Min(compact ? 28 : 40,r.W-4);
			WardrobeRect(gearIcons[i],new(r.X+5,r.Y+(r.W-icon)/2,icon,icon));WardrobeRect(gearLabels[i],new(r.X+icon+14,r.Y+1,r.Z-icon-20,r.W-2));Ui.SetFontSize(gearLabels[i],compact ? 12 : 14);Ui.SetTextLineHeight(gearLabels[i],compact ? 14 : 18);
		}
		WardrobeRect(appearanceToggle,wardrobeLayout.Appearance);WardrobeRect(suppliesToggle,wardrobeLayout.Supplies);
		for(int i=0;i<6;i++)WardrobeRect(appearanceButtons[i],wardrobeLayout.Choice(i));
		WardrobeRect(appearanceApply,wardrobeLayout.Apply);WardrobeRect(appearanceCancel,wardrobeLayout.Cancel);
		WardrobeRect(appearanceHint,wardrobeLayout.PreviewHint);Ui.SetFontSize(appearanceHint,compact ? 12 : 14);Ui.SetTextLineHeight(appearanceHint,compact ? 14 : 18);Ui.SetTextWrap(appearanceHint,false);
		if(Ui.MeasureTextWidth(appearanceHint,"M")>=0)Ui.SetText(appearanceHint,string.Join("\n",ChatUiLogic.WrapMeasured("Preview your base outfit.\nWorn gear returns when you finish.",wardrobeLayout.PreviewHint.Z,text=>Ui.MeasureTextWidth(appearanceHint,text))));
		for(int i=0;i<4;i++)
		{
			Vector4 r=wardrobeLayout.Slot(i);float icon=MathF.Min(compact ? 26 : 36,r.W-4),button=compact ? 56 : 64;
			// Fit the widest buy state ("Need coins") so no label overflows its button
			if(hudSkins.TryGetValue(shopButtons[i],out HudSkin? buySkin))button=MathF.Max(button,Ui.MeasureTextWidth(buySkin.Label,"Need coins")+16);
			WardrobeRect(shopIcons[i],new(r.X,r.Y+2,icon,icon));WardrobeRect(shopLabels[i],new(r.X+icon+8,r.Y+1,r.Z-icon-button-16,r.W-2));WardrobeRect(shopButtons[i],new(r.X+r.Z-button,r.Y+2,button,r.W-4));Ui.SetFontSize(shopLabels[i],compact ? 12 : 14);Ui.SetTextLineHeight(shopLabels[i],compact ? 14 : 18);
		}
		Vector4 status=wardrobeLayout.Slot(4);WardrobeRect(shopStatus,status);WardrobeRect(shopWalk,wardrobeLayout.Supplies);
		Ui.SetFontSize(shopStatus,compact ? 12 : 14);
		void Center(Vector4 r,out float x,out float y){x=(r.X+r.Z/2)*HudScale;y=(r.Y+r.W/2)*HudScale;}
		Center(wardrobeLayout.GearButton,out GearToggleX,out GearToggleY);Center(wardrobeLayout.Appearance,out AppearanceToggleX,out AppearanceToggleY);Center(wardrobeLayout.Supplies,out SuppliesToggleX,out SuppliesToggleY);Center(wardrobeLayout.Apply,out AppearanceApplyX,out AppearanceApplyY);Center(wardrobeLayout.Cancel,out AppearanceCancelX,out AppearanceCancelY);
		Center(wardrobeLayout.Slot(1),out HeadSlotX,out HeadSlotY);Center(wardrobeLayout.Slot(2),out BodySlotX,out BodySlotY);Center(wardrobeLayout.Slot(3),out LegsSlotX,out LegsSlotY);Center(wardrobeLayout.Slot(4),out FeetSlotX,out FeetSlotY);
		Center(wardrobeLayout.Choice(0),out AppearanceChoiceX,out AppearanceChoiceY);AppearanceChoiceStep=(wardrobeLayout.Choice(1).Y-wardrobeLayout.Choice(0).Y)*HudScale;
		Vector4 buy=wardrobeLayout.Slot(0);ShopBuyX=(buy.X+buy.Z-(compact ? 28 : 32))*HudScale;ShopBuyY=(buy.Y+buy.W/2)*HudScale;ShopBuyStep=wardrobeLayout.Step*HudScale;
	}
	private string EquipmentSlotUnderPointer()
	{
		if(GearOpen && !AppearanceOpen && !SuppliesOpen)for(int i=0;i<5;i++)if(Contains(wardrobeLayout.Slot(i),HudPointer))return AvatarRules.Slots[i];
		return !CompactOverlay && Contains(backpackLayout.Weapon,HudPointer) ? "weapon" : "";
	}
	private Vector4 EquipmentRect(string slot)=>GearOpen && !AppearanceOpen && !SuppliesOpen ? wardrobeLayout.Slot(Math.Max(0,Array.IndexOf(AvatarRules.Slots,slot))) : backpackLayout.Weapon;
	private bool PointerOnWardrobe()=>AppearanceOpen || SuppliesOpen || Contains(wardrobeLayout.GearButton,HudPointer) || GearOpen && Contains(wardrobeLayout.Panel,HudPointer);
	private void UpdateWardrobeHud()
	{
		if(!wardrobeReady)return;
		if(AppearanceOpen && !CanPreviewAppearance){AppearanceOpen=appearancePreviewActive=AppearanceSaving=false;RestoreAppearancePortrait();}
		bool hudVisible=!AppearanceOpen && !DialogueOpen;if(canvas.ActiveInHierarchy!=hudVisible)Ui.ClearFocus();canvas.SetActive(hudVisible);appearanceCanvas.SetActive(AppearanceOpen);
		SetHudInteractable(appearanceToggle,CanPreviewAppearance);
		if(hudSkins.TryGetValue(appearanceToggle,out HudSkin? opener))Ui.SetText(opener.Label,CanPreviewAppearance ? "Appearance" : Connected ? "Waiting for player" : "Reconnect to edit");
		EquippedHead=EquipmentAt("head");EquippedBody=EquipmentAt("body");EquippedLegs=EquipmentAt("legs");EquippedFeet=EquipmentAt("feet");
		bool gear=GearOpen && !AppearanceOpen && !SuppliesOpen;
		StyleTab(gearToggle,GearOpen || AppearanceOpen || SuppliesOpen);if(hudSkins.TryGetValue(gearToggle,out HudSkin? gearTab))Ui.SetFontSize(gearTab.Label,CompactHud ? 12 : 13);
		SetHudActive(gearToggle,!MapExpanded);SetHudActive(gearPanel,gear);gearTitle.SetActive(gear);SetHudActive(gearClose,gear);SetHudActive(appearanceToggle,gear);SetHudActive(suppliesToggle,gear);
		for(int i=0;i<5;i++)
		{
			string slot=AvatarRules.Slots[i],item=EquipmentAt(slot);
			SetHudActive(gearRows[i],gear);StyleTab(gearRows[i],InventoryDragging && dragEquipmentTarget==slot);
			string icon=item.Length>0 ? item : i switch{0=>"bronze_sword",1=>"ranger_hood",2=>"ranger_body",3=>"ranger_legs",_=>"ranger_boots"};
			SetIcon(gearIcons[i],icon);Ui.SetImageColor(gearIcons[i],new(1,1,1,item.Length>0 ? 1 : .24f));gearIcons[i].SetActive(gear);
			gearLabels[i].SetActive(gear);Ui.SetText(gearLabels[i],char.ToUpperInvariant(slot[0])+slot[1..]+"\n"+(item.Length>0 ? ItemName(item) : "Not equipped"));Ui.SetTextColor(gearLabels[i],item.Length>0 ? Cream : HudTheme.Muted);
		}
		SetHudActive(appearancePanel,AppearanceOpen);appearanceTitle.SetActive(AppearanceOpen);SetHudActive(appearanceApply,AppearanceOpen);SetHudActive(appearanceCancel,AppearanceOpen);appearanceHint.SetActive(AppearanceOpen);
		AvatarStyle a=appearancePreview;string[] choices={"Body: "+(a.BodyType==0 ? "Broad" : "Lean"),"Hair: "+new[]{"Bald","Buzzed","Parted","Buns","Long","Cropped"}[a.Hair],"Skin tone: "+(a.Skin+1),"Hair colour: "+(a.HairColor+1),"Clothing palette: "+(a.Clothing+1),"Beard: "+(a.Beard ? "Yes" : "No")};AppearanceChoices=string.Join(" | ",choices);
		for(int i=0;i<6;i++){SetHudActive(appearanceButtons[i],AppearanceOpen);if(hudSkins.TryGetValue(appearanceButtons[i],out HudSkin? skin))Ui.SetText(skin.Label,choices[i]+"  >");}
		Ui.SetText(appearanceTitle,AppearanceSaving ? "SAVING..." : "APPEARANCE");
		SetHudInteractable(appearanceApply,Connected && !AppearanceSaving);
		SetHudActive(suppliesPanel,SuppliesOpen);suppliesTitle.SetActive(SuppliesOpen);SetHudActive(suppliesClose,SuppliesOpen);shopStatus.SetActive(SuppliesOpen);SetHudActive(shopWalk,SuppliesOpen && !NearShop());
		for(int i=0;i<4;i++)
		{
			bool show=SuppliesOpen && i<shopStock.Count;SetHudActive(shopButtons[i],show);shopLabels[i].SetActive(show);
			if(i<shopStock.Count)
			{
				var stock=shopStock[i];SetIcon(shopIcons[i],stock.Item);Ui.SetText(shopLabels[i],ItemName(stock.Item)+"\n"+stock.Price+" coins");
				if(hudSkins.TryGetValue(shopButtons[i],out HudSkin? buy))Ui.SetText(buy.Label,!NearShop() ? "Too far" : Coins<stock.Price ? "Need coins" : !ShopHasSpace(stock.Price) ? "Bag full" : "Buy");
				SetHudInteractable(shopButtons[i],Connected && NearShop() && Coins>=stock.Price && ShopHasSpace(stock.Price));
			}
			shopIcons[i].SetActive(show);
		}
		Ui.SetText(shopStatus,ShopFeedback.Length>0 ? ShopFeedback : NearShop() ? Coins+" coins available\nItems go into your backpack." : Coins+" coins available\nSpeak with Elowen to trade.");
		UpdateAppearancePortrait();
	}
	private bool NearShop()=>actors.TryGetValue(PlayerId,out Actor? actor) && guide!=null && Vector3.Distance(actor.Target,guide.Target)<=2;
	private bool ShopHasSpace(int price)=>InventorySlotsUsed-(Coins==price ? 1 : 0)<28;
	private void OpenSupplies(){RestoreAppearancePortrait();CancelInventoryGesture();CloseContext();SuppliesOpen=true;AppearanceOpen=appearancePreviewActive=false;AppearanceSaving=false;GearOpen=false;ShopFeedback="";}
	// The Gear button and the G key.
	private void ToggleGear(){RestoreAppearancePortrait();CancelInventoryGesture();CloseContext();SelectedItem="";selectedItemSlot=-1;GearOpen=!GearOpen;AppearanceOpen=SuppliesOpen=appearancePreviewActive=AppearanceSaving=false;SkillsOpen=JournalOpen=false;}
	private bool HandleWardrobeInput()
	{
		if(!wardrobeReady || MapExpanded)return false;
		if(AppearanceOpen && !CanPreviewAppearance){AppearanceOpen=appearancePreviewActive=AppearanceSaving=false;RestoreAppearancePortrait();return true;}
		if(ContextOpen || inventoryGesture.Active && Input.IsKeyPressed(Key.Escape))return HandleItemInput();
		if(!CompactFullModal && Ui.WasActivated(gearToggle)){ToggleGear();return true;}
		if((AppearanceOpen || SuppliesOpen || GearOpen) && Input.IsKeyPressed(Key.Escape))
		{
			if(AppearanceOpen){AppearanceOpen=appearancePreviewActive=AppearanceSaving=false;RestoreAppearancePortrait();GearOpen=true;}
			else if(SuppliesOpen){SuppliesOpen=false;GearOpen=true;}
			else GearOpen=false;
			CancelInventoryGesture();return true;
		}
		if(AppearanceOpen)
		{
			if(Ui.WasActivated(appearanceCancel)){AppearanceOpen=appearancePreviewActive=AppearanceSaving=false;RestoreAppearancePortrait();return true;}
			if(!AppearanceSaving && Connected)
			{
				for(int i=0;i<6;i++)if(Ui.WasActivated(appearanceButtons[i]))appearancePreview=i switch{0=>appearancePreview with{BodyType=1-appearancePreview.BodyType},1=>appearancePreview with{Hair=(appearancePreview.Hair+1)%6},2=>appearancePreview with{Skin=(appearancePreview.Skin+1)%4},3=>appearancePreview with{HairColor=(appearancePreview.HairColor+1)%4},4=>appearancePreview with{Clothing=1-appearancePreview.Clothing},_=>appearancePreview with{Beard=!appearancePreview.Beard}};
				if(Ui.WasActivated(appearanceApply) && connection!=null){pendingAppearance=appearancePreview;AppearanceSaving=true;CommandSequence=++sequence;if(!connection.Send("{\"v\":1,\"type\":\"appearance\",\"seq\":"+sequence+",\"appearance\":"+AvatarRules.StyleJson(pendingAppearance)+"}"))LoseConnection("Send failed: "+connection.LastError);}
			}
			return true;
		}
		if(SuppliesOpen)
		{
			if(Ui.WasActivated(suppliesClose)){SuppliesOpen=false;GearOpen=true;return true;}
			if(Ui.WasActivated(shopWalk) && guide!=null){SendCommand("move",ground:new(guide.Target.X+1,guide.Target.Z+1));ShopFeedback="Walking to Elowen...";}
			for(int i=0;i<shopStock.Count;i++)if(Ui.WasActivated(shopButtons[i]))
			{
				var stock=shopStock[i];if(!NearShop()){ShopFeedback="Move within 2m of Elowen first.";continue;}
				if(Coins<stock.Price){ShopFeedback="You need "+(stock.Price-Coins)+" more coins for "+ItemName(stock.Item)+".";continue;}
				if(!ShopHasSpace(stock.Price)){ShopFeedback="Make space in your backpack before buying.";continue;}
				ShopFeedback="Requested "+ItemName(stock.Item)+".";SendItemCommand("trade",stock.Item,target:shopNpc);
			}
			return true;
		}
		if(GearOpen)
		{
			if(Ui.WasActivated(gearClose)){CancelInventoryGesture();GearOpen=false;return true;}
			if(Ui.WasActivated(appearanceToggle)){if(!CanPreviewAppearance)return true;CancelInventoryGesture();CloseContext();AppearanceOpen=appearancePreviewActive=true;appearancePreview=localAppearance;AppearanceSaving=false;return true;}
			if(Ui.WasActivated(suppliesToggle)){OpenSupplies();return true;}
			if(ContextOpen || inventoryGesture.Active)return false;
			string slot=EquipmentSlotUnderPointer();bool inside=Contains(wardrobeLayout.Panel,HudPointer);
			if(inside && slot.Length>0 && EquipmentAt(slot).Length>0){if(Input.IsMousePressed(MouseButton.Right)){OpenInventoryMenu(EquipmentAt(slot),1,true,equipmentSlot:slot);return true;}if(Input.IsMousePressed(MouseButton.Left)){draggedEquipmentSlot=slot;return HandleInventoryGesture(-1,true);}}
			if(inside)return Input.IsMousePressed(MouseButton.Left) || Input.IsMousePressed(MouseButton.Right) || Input.IsMouseReleased(MouseButton.Left);
		}
		return false;
	}
	private void OnWardrobeSnapshot(AvatarStyle style){if(AppearanceSaving && style==pendingAppearance){AppearanceSaving=false;AppearanceOpen=appearancePreviewActive=false;RestoreAppearancePortrait();}}
	private void RejectWardrobeCommand(){if(AppearanceSaving){AppearanceSaving=false;appearancePreviewActive=false;AppearanceOpen=false;RestoreAppearancePortrait();}}
	private void ResetWardrobe(){RestoreAppearancePortrait();GearOpen=AppearanceOpen=SuppliesOpen=AppearanceSaving=appearancePreviewActive=false;ShopFeedback="";CancelInventoryGesture();}
}
