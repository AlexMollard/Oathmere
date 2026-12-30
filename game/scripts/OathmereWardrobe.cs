using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using System.Linq;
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
	private readonly Entity[] gearRows=new Entity[AvatarRules.Slots.Length],gearIcons=new Entity[AvatarRules.Slots.Length],gearLabels=new Entity[AvatarRules.Slots.Length],appearanceButtons=new Entity[6],shopIcons=new Entity[4],shopLabels=new Entity[4],shopButtons=new Entity[4];
	// RsGear board: stat tiles, the paper doll's decoration and the try-from-backpack strip.
	public string GearStats="",GearTries="",GearHint="";
	public float GearCloseX,GearCloseY,GearWeaponX,GearWeaponY,TryX,TryY,TryStep;
	private static readonly Vector4 GearLabel=new(0x78/255f,0x6c/255f,0x66/255f,1),GearSame=new(0xcf/255f,0xc2/255f,0xb3/255f,1),GearWorse=new(0xe0/255f,0xa3/255f,0x9a/255f,1);
	private static readonly string[] StatNames={"DAMAGE","BLOCK","HEALTH","COMBAT"},StatGlyphs={OathmereIcons.Sword,OathmereIcons.Gear,OathmereIcons.Heart,OathmereIcons.CrossedSwords};
	private static readonly Vector4[] StatColors={HudTheme.Gold,HudTheme.Mana,HudTheme.Error,HudTheme.Accent};
	private Entity gearRuleLeft,gearRuleRight,dollWell,dollRing,dollVertical,dollHorizontal,tryHeading,tryHint,statDelta;
	private readonly Entity[] statTiles=new Entity[4],statIcons=new Entity[4],statLabels=new Entity[4],statValues=new Entity[4],tryWells=new Entity[WardrobeLayout.Tries],tryIcons=new Entity[WardrobeLayout.Tries],tryLocks=new Entity[WardrobeLayout.Tries];
	private readonly int[] dollWellState=new int[AvatarRules.Slots.Length],tryWellState={-1,-1,-1};
	private readonly List<string> tryItems=new();
	private string tryKey="\n",tryHintCopy="\n";
	private int compareState=-1;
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
		BuildGearBoard();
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
	private Entity GearText(string text,float size,Vector4 color,UiHAlign align=UiHAlign.Left,string font="")
	{
		Entity e=TextElement(Vector2.Zero,0,0,1,1,text,size,color);Ui.SetTextWrap(e,false);Ui.SetTextAlign(e,align,UiVAlign.Middle);
		if(font.Length>0)Ui.SetFont(e,font);
		return e;
	}
	private void BuildGearBoard()
	{
		gearPanel=FramedPanel(Vector2.Zero,0,0,1,1);StyleForgeBoard(gearPanel,true);
		gearRuleLeft=Panel(Vector2.Zero,0,0,1,1);StyleTitleRule(gearRuleLeft,true);gearRuleRight=Panel(Vector2.Zero,0,0,1,1);StyleTitleRule(gearRuleRight,false);
		gearTitle=GearText("GEAR",14,HudTheme.Text,UiHAlign.Center,HudTheme.HeadingFont);Ui.SetTextShadow(gearTitle,new(0,0,0,1),new(0,-1));
		gearClose=GlyphButton(OathmereIcons.Close);
		for(int i=0;i<4;i++)
		{
			statTiles[i]=Panel(Vector2.Zero,0,0,1,1);StyleGearTile(statTiles[i]);
			statIcons[i]=GearText(StatGlyphs[i],14,StatColors[i],UiHAlign.Center,OathmereIcons.Family);
			statLabels[i]=GearText(StatNames[i],10,GearLabel,UiHAlign.Left,HudTheme.BoldFont);Track(statLabels[i],10,HudTheme.LabelTracking);statValues[i]=GearText("",20,HudTheme.TextBright,UiHAlign.Left,HudTheme.BoldFont);
		}
		statDelta=GearText("",12,HudTheme.Accent,UiHAlign.Left,HudTheme.BoldFont);
		// The doll's inset well with the mockup's faint crosshair and circle
		dollWell=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(dollWell,Vector4.One);Ui.SetImageCornerRadius(dollWell,3);
		Ui.SetImageGradient(dollWell,UiGradient.Radial,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.08f),new(0x15/255f,0x13/255f,0x12/255f,1));Ui.SetImageShadow(dollWell,new(0,0,0,.7f),new(0,2),6,0,true);
		dollVertical=Panel(Vector2.Zero,0,0,1,1);dollHorizontal=Panel(Vector2.Zero,0,0,1,1);
		foreach(Entity line in new[]{dollVertical,dollHorizontal})Ui.SetImageColor(line,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.25f));
		dollRing=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(dollRing,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.18f));Ui.SetImageShape(dollRing,UiImageShape.Ring,new(1,0,360,0));
		for(int i=0;i<AvatarRules.Slots.Length;i++)
		{
			gearRows[i]=hudWidgets.Own(Ui.CreateImage(canvas));gearIcons[i]=ItemImage(canvas);
			gearLabels[i]=GearText(char.ToUpperInvariant(AvatarRules.Slots[i][0])+AvatarRules.Slots[i][1..],11,GearLabel,UiHAlign.Center,HudTheme.BoldFont);
		}
		tryHeading=GearText("TRY FROM BACKPACK",10,HudTheme.Accent,UiHAlign.Left,HudTheme.HeadingFont);Track(tryHeading,10,HudTheme.HeadingTracking);
		for(int i=0;i<WardrobeLayout.Tries;i++){tryWells[i]=hudWidgets.Own(Ui.CreateImage(canvas));tryIcons[i]=ItemImage(canvas);tryLocks[i]=GearText(OathmereIcons.Lock,13,HudTheme.Gold,UiHAlign.Center,OathmereIcons.Family);}
		tryHint=GearText("",12,GearLabel);Ui.SetTextAlign(tryHint,UiHAlign.Left,UiVAlign.Top);Ui.SetClip(tryHint,true);
		appearanceToggle=Button("Appearance",Vector2.Zero,0,0,1,1);suppliesToggle=Button("Elowen's supplies",Vector2.Zero,0,0,1,1);
		// The worn-piece hover card rides the tooltip layer above the board
		Entity gameplayCanvas=canvas;
		try
		{
			canvas=tooltipCanvas;
			cardPanel=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(cardPanel,CardFill);Ui.SetImageCornerRadius(cardPanel,3);Ui.SetImageStroke(cardPanel,1,HudTheme.Trim);Ui.SetImageShadow(cardPanel,HudTheme.PanelShadow,new(0,10),22);
			cardIcon=ItemImage(tooltipCanvas);cardName=GearText("",16,HudTheme.Gold,UiHAlign.Left,HudTheme.HeadingFont);Ui.SetClip(cardName,true);cardSubtitle=GearText("",12,HudTheme.Accent,UiHAlign.Left,HudTheme.BoldFont);Track(cardSubtitle,12,HudTheme.LabelTracking);
			cardText=GearText("",14,GearSame);Ui.SetTextAlign(cardText,UiHAlign.Left,UiVAlign.Top);Ui.SetTextLineHeight(cardText,WardrobeUiLogic.CardLine);
			cardRule=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(cardRule,HudTheme.TileEdge);
			cardFooter=GearText("",13,HudTheme.Muted);Ui.SetTextAlign(cardFooter,UiHAlign.Left,UiVAlign.Top);Ui.SetTextLineHeight(cardFooter,WardrobeUiLogic.CardFootLine);
			cardNextRule=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(cardNextRule,HudTheme.TileEdge);cardNextIcon=ItemImage(tooltipCanvas);
			cardNextText=GearText("",13,NextInk);Ui.SetTextAlign(cardNextText,UiHAlign.Left,UiVAlign.Top);Ui.SetTextLineHeight(cardNextText,WardrobeUiLogic.NextLine);
		}
		finally {canvas=gameplayCanvas;}
		ShowGearCard("");
	}
	// RsGear's stat tile: a sunken dark well with no edge; a damage preview adds the ember or red ring.
	private static void StyleGearTile(Entity tile)
	{
		Ui.SetImageColor(tile,GearTileFill);Ui.SetImageCornerRadius(tile,3);Ui.SetImageStroke(tile,0,Vector4.Zero);Ui.SetImageShadow(tile,new(0,0,0,.6f),new(0,2),4,0,true);
	}
	// Worn doll slots: a bevelled well with the mockup's lighter edge; the wielded weapon glows in ember like RsGear's Weapon slot.
	private void StyleWornSlot(Entity well,bool wielded)
	{
		StyleBagWell(well,false,false);
		if(!wielded){Ui.SetImageStroke(well,1,HudTheme.SlotEdge);return;}
		Ui.SetImageGradient(well,UiGradient.Radial,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.22f),CardFill);Ui.SetImageStroke(well,1,HudTheme.Accent);
		Ui.SetImageShadow(well,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.45f),Vector2.Zero,10);
	}
	public string GearCard="";
	public string GearNext="";
	private Entity cardPanel,cardIcon,cardName,cardSubtitle,cardText,cardRule,cardFooter,cardNextRule,cardNextIcon,cardNextText;
	private string cardKey="";
	private int cardTextLines,cardFooterLines,cardNextRows;
	private static readonly Vector4 NextInk=new(0xb9/255f,0xb4/255f,0xaa/255f,1);
	private static readonly Vector4 CardFill=new(0x1a/255f,0x17/255f,0x16/255f,1),GearTileFill=new(0x15/255f,0x13/255f,0x12/255f,1);
	// The hover card for a worn piece: name, what it gives, its description, then value and weight as the item tooltip had them.
	private void ShowGearCard(string slot)
	{
		if(!cardPanel.IsValid)return;
		ItemInfo? info=null;
		bool show=slot.Length>0 && itemCatalog.TryGetValue(EquipmentAt(slot),out info) && Ui.MeasureTextWidth(cardText,"M")>=0 && Ui.MeasureTextWidth(cardFooter,"M")>=0;
		SetHudActive(cardPanel,show);foreach(Entity part in new[]{cardIcon,cardName,cardSubtitle,cardText,cardRule,cardFooter})part.SetActive(show);
		GearCard="";
		bool weapon=slot=="weapon";
		List<(string,int,int)> weapons=new();foreach(ItemInfo item in itemCatalog.Values)if(item.EquipmentSlot=="weapon")weapons.Add((item.Id,item.RequiredCombatLevel,item.Damage));
		ItemInfo? next=show && weapon && WardrobeUiLogic.NextWeapon(weapons,info!.RequiredCombatLevel) is string nextId ? itemCatalog[nextId] : null;
		foreach(Entity part in new[]{cardNextRule,cardNextIcon,cardNextText})part.SetActive(next!=null);
		GearNext=next==null ? "" : next.Id+"|"+next.RequiredCombatLevel;
		if(!show)return;
		Vector2 viewport=new(HudWidth,HudHeight);float width=WardrobeUiLogic.CardWidthFor(viewport),inner=width-2*WardrobeUiLogic.CardPad;
		string subtitle=WardrobeUiLogic.CardSubtitle(weapon,info!.Damage,info.Defense),key=info.Id+"\n"+width+"\n"+CombatLevel;
		if(key!=cardKey)
		{
			cardKey=key;
			List<string> text=ChatUiLogic.WrapMeasured(info.Description,inner,t=>Ui.MeasureTextWidth(cardText,t)),footer=ChatUiLogic.WrapMeasured(WardrobeUiLogic.CardFooter(info.Value,info.Weight,info.RequiredCombatLevel),inner,t=>Ui.MeasureTextWidth(cardFooter,t));
			cardTextLines=text.Count;cardFooterLines=footer.Count;cardNextRows=0;
			Ui.SetText(cardName,info.Name);Ui.SetText(cardSubtitle,subtitle);Ui.SetText(cardText,string.Join("\n",text));Ui.SetText(cardFooter,string.Join("\n",footer));SetIcon(cardIcon,info.Id);
			if(next!=null)
			{
				// Wrap measuring every glyph bold, an upper bound on the mixed row, so the drawn row never outgrows the wrap
				Ui.SetTextRunFonts(cardNextText,[new TextFontRun(0,4096,HudTheme.BoldFont)]);
				var rows=WardrobeUiLogic.NextRows(next.Name,next.RequiredCombatLevel,inner-WardrobeUiLogic.NextIcon-8,t=>Ui.MeasureTextWidth(cardNextText,t));
				string joined=string.Join("\n",rows.Rows);int Bytes(int chars)=>System.Text.Encoding.UTF8.GetByteCount(joined.AsSpan(0,chars));
				int nameStart=Bytes(rows.NameStart),nameBytes=Bytes(rows.NameStart+rows.NameLength)-nameStart,reqStart=Bytes(rows.RequiredStart),reqBytes=Bytes(rows.RequiredStart+rows.RequiredLength)-reqStart;
				cardNextRows=rows.Rows.Count;Ui.SetText(cardNextText,joined);SetIcon(cardNextIcon,next.Id);
				Ui.SetTextRunFonts(cardNextText,[new TextFontRun(nameStart,nameBytes,HudTheme.BoldFont),new TextFontRun(reqStart,reqBytes,HudTheme.BoldFont)]);
				Ui.SetTextRunColors(cardNextText,[new TextColorRun(nameStart,nameBytes,HudTheme.Text),new TextColorRun(reqStart,reqBytes,WardrobeUiLogic.Locked(next.RequiredCombatLevel,CombatLevel) ? HudTheme.Error : HudTheme.Accent)]);
			}
		}
		Vector4 r=WardrobeUiLogic.CardRect(wardrobeLayout.Board,wardrobeLayout.Doll(Array.IndexOf(AvatarRules.Slots,slot)),new(width,WardrobeUiLogic.CardHeight(cardTextLines,cardFooterLines,next!=null ? cardNextRows : 0)),viewport);
		float x=r.X+WardrobeUiLogic.CardPad,textTop=r.Y+12+WardrobeUiLogic.CardHeader+8,rule=textTop+cardTextLines*WardrobeUiLogic.CardLine+8;
		WardrobeRect(cardPanel,r);WardrobeRect(cardIcon,new(x,r.Y+12,36,36));WardrobeRect(cardName,new(x+46,r.Y+12,inner-46,20));WardrobeRect(cardSubtitle,new(x+46,r.Y+32,inner-46,17));
		WardrobeRect(cardText,new(x,textTop,inner,cardTextLines*WardrobeUiLogic.CardLine));WardrobeRect(cardRule,new(x,rule,inner,1));WardrobeRect(cardFooter,new(x,rule+9,inner,cardFooterLines*WardrobeUiLogic.CardFootLine));
		if(next!=null)
		{
			// RsGear: 8 margin, a 1 rule, 8 padding, then the 24 icon centred beside the wrapped row
			float top=rule+9+cardFooterLines*WardrobeUiLogic.CardFootLine+8,body=MathF.Max(WardrobeUiLogic.NextIcon,cardNextRows*WardrobeUiLogic.NextLine),textHeight=cardNextRows*WardrobeUiLogic.NextLine;
			WardrobeRect(cardNextRule,new(x,top,inner,1));WardrobeRect(cardNextIcon,new(x,top+9+(body-WardrobeUiLogic.NextIcon)/2,WardrobeUiLogic.NextIcon,WardrobeUiLogic.NextIcon));
			WardrobeRect(cardNextText,new(x+WardrobeUiLogic.NextIcon+8,top+9+(body-textHeight)/2,inner-WardrobeUiLogic.NextIcon-8,textHeight));
		}
		GearCard=info.Name+"|"+subtitle;
	}
	// Empty doll slots: a dark pit with a quiet edge (the mockup's dashed cell), no item art
	private static void StyleEmptySlot(Entity well)
	{
		Ui.SetImageColor(well,HudTheme.Inset);Ui.SetImageGradient(well,UiGradient.None,Vector4.Zero,Vector4.Zero);Ui.SetImageCornerRadius(well,3);
		Ui.SetImageStroke(well,1,HudTheme.Hover);Ui.SetImageShadow(well,Vector4.Zero,Vector2.Zero,0);
	}
	private void LayoutGearBoard()
	{
		WardrobeLayout l=wardrobeLayout;bool narrow=l.BoardNarrow;
		WardrobeRect(gearPanel,l.Board);
		Track(gearTitle,narrow ? 13 : 14,HudTheme.TitleTracking);float titleWidth=Ui.MeasureTextWidth(gearTitle,"GEAR");titleWidth=titleWidth>0 ? titleWidth+4 : 56;
		WardrobeRect(gearTitle,l.Title(titleWidth));WardrobeRect(gearRuleLeft,l.LeftRule(titleWidth));WardrobeRect(gearRuleRight,l.RightRule(titleWidth));WardrobeRect(gearClose,l.BoardClose);
		for(int i=0;i<4;i++)
		{
			Vector4 r=l.Stat(i);WardrobeRect(statTiles[i],r);
			if(l.StatGrid)
			{
				// RsGear tile: 7 8 padding, a 14 label row, 2, then the 28 value row
				WardrobeRect(statIcons[i],new(r.X+8,r.Y+7,14,14));WardrobeRect(statLabels[i],new(r.X+27,r.Y+7,r.Z-31,14));
				WardrobeRect(statValues[i],new(r.X+8,r.Y+23,r.Z-12,28));Ui.SetFontSize(statValues[i],20);Ui.SetTextAlign(statValues[i],UiHAlign.Left,UiVAlign.Middle);
			}
			else
			{
				WardrobeRect(statIcons[i],new(r.X+6,r.Y+(r.W-14)/2,14,14));WardrobeRect(statLabels[i],new(r.X+26,r.Y,r.Z-80,r.W));
				WardrobeRect(statValues[i],new(r.X+r.Z-52,r.Y,46,r.W));Ui.SetFontSize(statValues[i],r.W<24 ? 14 : 16);Ui.SetTextAlign(statValues[i],UiHAlign.Right,UiVAlign.Middle);
			}
		}
		WardrobeRect(dollWell,l.DollWell);WardrobeRect(dollVertical,l.DollVertical);WardrobeRect(dollHorizontal,l.DollHorizontal);WardrobeRect(dollRing,l.DollRing);
		for(int i=0;i<AvatarRules.Slots.Length;i++)
		{
			Vector4 cell=l.Doll(i);float icon=MathF.Round(cell.Z*40/56);
			WardrobeRect(gearRows[i],cell);WardrobeRect(gearIcons[i],new(cell.X+(cell.Z-icon)/2,cell.Y+(cell.W-icon)/2,icon,icon));WardrobeRect(gearLabels[i],l.DollSlotLabel(i));
		}
		WardrobeRect(tryHeading,l.TryHeading);
		for(int i=0;i<WardrobeLayout.Tries;i++)
		{
			Vector4 cell=l.Try(i);float icon=MathF.Round(cell.Z*34/48);
			WardrobeRect(tryWells[i],cell);WardrobeRect(tryIcons[i],new(cell.X+(cell.Z-icon)/2,cell.Y+(cell.W-icon)/2,icon,icon));WardrobeRect(tryLocks[i],new(cell.X+cell.Z-16,cell.Y+3,13,13));
		}
		WardrobeRect(tryHint,l.TryHint);Ui.SetFontSize(tryHint,narrow ? 11 : 12);Ui.SetTextLineHeight(tryHint,narrow ? 15 : 17);tryHintCopy="\n";
		WardrobeRect(appearanceToggle,l.GearAppearance);WardrobeRect(suppliesToggle,l.GearSupplies);
		Array.Fill(dollWellState,-1);Array.Fill(tryWellState,-1);compareState=-1;
	}
	private int TryUnderPointer()
	{
		if(!GearOpen || AppearanceOpen || SuppliesOpen || ContextOpen || InventoryDragging)return -1;
		for(int i=0;i<tryItems.Count;i++)if(Contains(wardrobeLayout.Try(i),HudPointer))return i;
		return -1;
	}
	private bool TryLocked(string item)=>itemCatalog.TryGetValue(item,out ItemInfo? info) && WardrobeUiLogic.Locked(info.RequiredCombatLevel,CombatLevel);
	// The ordinary equip request with its authoritative bag slot; the snapshot alone changes what is worn.
	private void WieldFromBackpack(string item)
	{
		if(!Connected || TryLocked(item))return;
		SendItemCommand("equip",item,slotHint:authoritativeBagSlots!=null ? Array.IndexOf(authoritativeBagSlots,item) : -1);
	}
	private void UpdateGearBoard(bool gear)
	{
		SetHudActive(gearPanel,gear);gearTitle.SetActive(gear);gearRuleLeft.SetActive(gear);gearRuleRight.SetActive(gear);SetHudActive(gearClose,gear);SetHudActive(appearanceToggle,gear);SetHudActive(suppliesToggle,gear);
		foreach(Entity part in new[]{dollWell,dollRing,dollVertical,dollHorizontal,tryHeading,tryHint})part.SetActive(gear);
		string key=BagSlotItems+"\n"+EquippedWeapon;
		if(key!=tryKey)
		{
			tryKey=key;tryItems.Clear();
			tryItems.AddRange(WardrobeUiLogic.TryCandidates(InventoryUiLogic.DisplaySlots(inventory,authoritativeBagSlots,0).ConvertAll(slot=>slot.Item).OrderByDescending(item=>itemCatalog.TryGetValue(item,out ItemInfo? info) ? info.Damage : 0),EquippedWeapon,InventoryUiLogic.IsWeapon));
			GearTries=string.Join("|",tryItems);
		}
		int? wielded=EquippedWeapon.Length>0 && itemCatalog.TryGetValue(EquippedWeapon,out ItemInfo? weapon) ? weapon.Damage : null;
		int defense=0;
		foreach(string slot in AvatarRules.Slots)if(itemCatalog.TryGetValue(EquipmentAt(slot),out ItemInfo? worn))defense+=worn.Defense;
		int hovered=TryUnderPointer();ItemInfo? candidate=hovered>=0 && itemCatalog.TryGetValue(tryItems[hovered],out ItemInfo? c) ? c : null;
		var hint=WardrobeUiLogic.TryHint(candidate?.Name ?? "",candidate?.Damage ?? 0,candidate?.RequiredCombatLevel ?? 1,CombatLevel,wielded,candidate!=null,tryItems.Count>0);
		bool compare=candidate!=null && hint.Tone is GearHintTone.Better or GearHintTone.Worse or GearHintTone.Same;
		int diff=compare && wielded!=null ? candidate!.Damage-wielded.Value : 0;
		string[] values={WardrobeUiLogic.StatValue(compare ? candidate!.Damage : wielded ?? 0,compare || wielded!=null),WardrobeUiLogic.StatValue(defense,Connected)+(Connected ? "%" : ""),WardrobeUiLogic.StatValue(MaxHealth,MaxHealth>0),WardrobeUiLogic.StatValue(CombatLevel,Connected)};
		GearStats=$"damage:{values[0]}|defense:{values[1]}|health:{values[2]}|combat:{values[3]}";GearHint=hint.Text;
		for(int i=0;i<4;i++)
		{
			statTiles[i].SetActive(gear);statIcons[i].SetActive(gear);statLabels[i].SetActive(gear);statValues[i].SetActive(gear);Ui.SetText(statValues[i],values[i]);
		}
		// A preview lights the damage tile and shows the difference; nothing changes until the server's snapshot does
		int highlight=diff>0 ? 1 : diff<0 ? 2 : 0;
		if(highlight!=compareState)
		{
			compareState=highlight;StyleGearTile(statTiles[0]);
			if(highlight>0)Ui.SetImageStroke(statTiles[0],1,highlight==1 ? HudTheme.Accent : HudTheme.Error);
		}
		statDelta.SetActive(gear && diff!=0);
		if(diff!=0)
		{
			Vector4 tile=wardrobeLayout.Stat(0);float width=MathF.Max(0,Ui.MeasureTextWidth(statValues[0],values[0]));
			Vector4 at=wardrobeLayout.StatGrid ? new(tile.X+8+width+5,tile.Y+29,MathF.Max(0,tile.Z-width-17),18) : new(tile.X+26,tile.Y,MathF.Max(0,tile.Z-width-38),tile.W);
			WardrobeRect(statDelta,at);Ui.SetTextAlign(statDelta,wardrobeLayout.StatGrid ? UiHAlign.Left : UiHAlign.Right,UiVAlign.Middle);
			Ui.SetText(statDelta,WardrobeUiLogic.Delta(diff));Ui.SetTextColor(statDelta,diff>0 ? HudTheme.Accent : HudTheme.Error);
		}
		for(int i=0;i<AvatarRules.Slots.Length;i++)
		{
			string slot=AvatarRules.Slots[i],item=EquipmentAt(slot);
			bool hover=item.Length>0 && !ContextOpen && !InventoryDragging && Contains(wardrobeLayout.Doll(i),HudPointer);
			// 0 empty, 1 worn, 2 hovered or a drag target, 3 the wielded weapon
			int state=item.Length==0 && !(InventoryDragging && dragEquipmentTarget==slot) ? 0 : hover || InventoryDragging && dragEquipmentTarget==slot ? 2 : slot=="weapon" ? 3 : 1;
			if(dollWellState[i]!=state){dollWellState[i]=state;if(state==0)StyleEmptySlot(gearRows[i]);else if(state==2)StyleBagWell(gearRows[i],true,false);else StyleWornSlot(gearRows[i],state==3);}
			gearRows[i].SetActive(gear);gearLabels[i].SetActive(gear);
			if(item.Length>0)SetIcon(gearIcons[i],item);
			gearIcons[i].SetActive(gear && item.Length>0);
			Ui.SetImageColor(gearIcons[i],InventoryDragging && DragFromEquipment && draggedEquipmentSlot==slot ? new(1,1,1,.35f) : Vector4.One);
			Ui.SetTextColor(gearLabels[i],hover ? HudTheme.Muted : GearLabel);
		}
		for(int i=0;i<WardrobeLayout.Tries;i++)
		{
			bool show=gear && i<tryItems.Count,locked=i<tryItems.Count && TryLocked(tryItems[i]);
			int state=i!=hovered ? 0 : locked ? 2 : 1;
			if(tryWellState[i]!=state)
			{
				// At rest RsGear's try wells carry a quiet lifted edge and no drop shadow
				tryWellState[i]=state;StyleBagWell(tryWells[i],state>0,false);
				if(state==0){Ui.SetImageStroke(tryWells[i],1,HudTheme.Hover);Ui.SetImageShadow(tryWells[i],Vector4.Zero,Vector2.Zero,0);}
				if(state==2)Ui.SetImageStroke(tryWells[i],1,HudTheme.Gold);
			}
			tryWells[i].SetActive(show);tryLocks[i].SetActive(show && locked);
			if(i<tryItems.Count)SetIcon(tryIcons[i],tryItems[i]);
			tryIcons[i].SetActive(show);Ui.SetImageColor(tryIcons[i],new(1,1,1,locked ? .55f : 1));
		}
		if(hint.Text!=tryHintCopy && Ui.MeasureTextWidth(tryHint,"M")>=0)
		{
			tryHintCopy=hint.Text;
			Ui.SetText(tryHint,string.Join("\n",ChatUiLogic.WrapMeasured(hint.Text,wardrobeLayout.TryHint.Z,text=>Ui.MeasureTextWidth(tryHint,text))));
			Ui.SetTextColor(tryHint,hint.Tone switch{GearHintTone.Locked=>HudTheme.Gold,GearHintTone.Better=>HudTheme.Accent,GearHintTone.Worse=>GearWorse,GearHintTone.Same=>GearSame,_=>GearLabel});
		}
	}
	private void WardrobeRect(Entity entity,Vector4 r)=>Place(entity,Vector2.Zero,r.X,r.Y,r.Z,r.W);
	private void LayoutWardrobeHud()
	{
		if(!wardrobeReady)return;
		CancelInventoryGesture();wardrobeLayout=WardrobeUiLogic.Layout(HudWidth,HudHeight);Vector4 p=wardrobeLayout.Panel;
		WardrobeRect(gearToggle,wardrobeLayout.GearButton);
		foreach(Entity panel in new[]{appearancePanel,suppliesPanel})WardrobeRect(panel,p);
		LayoutGearBoard();
		bool compact=wardrobeLayout.Compact;float padding=wardrobeLayout.Padding;
		// The heading face is wider than its row in compact; shrink all three titles to fit the longest
		float titleSize=compact ? 15 : 20,titleRoom=p.Z-padding*2-62;Ui.SetFontSize(suppliesTitle,titleSize);
		float titleWidth=Ui.MeasureTextWidth(suppliesTitle,"ELOWEN'S SUPPLIES");if(titleWidth>titleRoom)titleSize*=titleRoom/titleWidth;
		foreach(Entity title in new[]{appearanceTitle,suppliesTitle})
		{
			WardrobeRect(title,new(p.X+padding,p.Y+padding+2,titleRoom,compact ? 28 : 34));Ui.SetFontSize(title,titleSize);Ui.SetTextWrap(title,false);
		}
		WardrobeRect(suppliesClose,wardrobeLayout.Close);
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
		Center(wardrobeLayout.GearButton,out GearToggleX,out GearToggleY);Center(wardrobeLayout.GearAppearance,out AppearanceToggleX,out AppearanceToggleY);Center(wardrobeLayout.GearSupplies,out SuppliesToggleX,out SuppliesToggleY);Center(wardrobeLayout.Apply,out AppearanceApplyX,out AppearanceApplyY);Center(wardrobeLayout.Cancel,out AppearanceCancelX,out AppearanceCancelY);
		Center(wardrobeLayout.Doll(Array.IndexOf(AvatarRules.Slots,"head")),out HeadSlotX,out HeadSlotY);Center(wardrobeLayout.Doll(WardrobeLayout.BodyPlace),out BodySlotX,out BodySlotY);Center(wardrobeLayout.Doll(Array.IndexOf(AvatarRules.Slots,"legs")),out LegsSlotX,out LegsSlotY);Center(wardrobeLayout.Doll(Array.IndexOf(AvatarRules.Slots,"feet")),out FeetSlotX,out FeetSlotY);
		Center(wardrobeLayout.Doll(0),out GearWeaponX,out GearWeaponY);Center(wardrobeLayout.BoardClose,out GearCloseX,out GearCloseY);Center(wardrobeLayout.Try(0),out TryX,out TryY);TryStep=(wardrobeLayout.TrySize+6)*HudScale;
		Center(wardrobeLayout.Choice(0),out AppearanceChoiceX,out AppearanceChoiceY);AppearanceChoiceStep=(wardrobeLayout.Choice(1).Y-wardrobeLayout.Choice(0).Y)*HudScale;
		Vector4 buy=wardrobeLayout.Slot(0);ShopBuyX=(buy.X+buy.Z-(compact ? 28 : 32))*HudScale;ShopBuyY=(buy.Y+buy.W/2)*HudScale;ShopBuyStep=wardrobeLayout.Step*HudScale;
	}
	private string EquipmentSlotUnderPointer()
	{
		if(GearOpen && !AppearanceOpen && !SuppliesOpen)for(int i=0;i<AvatarRules.Slots.Length;i++)if(Contains(wardrobeLayout.Doll(i),HudPointer))return AvatarRules.Slots[i];
		return !CompactOverlay && Contains(backpackLayout.Weapon,HudPointer) ? "weapon" : "";
	}
	private Vector4 EquipmentRect(string slot)=>GearOpen && !AppearanceOpen && !SuppliesOpen ? wardrobeLayout.Doll(Math.Max(0,Array.IndexOf(AvatarRules.Slots,slot))) : backpackLayout.Weapon;
	private bool PointerOnWardrobe()=>AppearanceOpen || SuppliesOpen || Contains(wardrobeLayout.GearButton,HudPointer) || GearOpen && Contains(wardrobeLayout.Board,HudPointer);
	private void UpdateWardrobeHud()
	{
		if(!wardrobeReady)return;
		if(AppearanceOpen && !CanPreviewAppearance){AppearanceOpen=appearancePreviewActive=AppearanceSaving=false;RestoreAppearancePortrait();}
		bool hudVisible=!AppearanceOpen && !DialogueCoversHud;if(canvas.ActiveInHierarchy!=hudVisible)Ui.ClearFocus();canvas.SetActive(hudVisible);appearanceCanvas.SetActive(AppearanceOpen);
		SetHudInteractable(appearanceToggle,CanPreviewAppearance);
		if(hudSkins.TryGetValue(appearanceToggle,out HudSkin? opener))Ui.SetText(opener.Label,CanPreviewAppearance ? "Appearance" : Connected ? "Waiting for player" : "Reconnect to edit");
		EquippedHead=EquipmentAt("head");EquippedBody=EquipmentAt("body");EquippedLegs=EquipmentAt("legs");EquippedFeet=EquipmentAt("feet");
		bool gear=GearOpen && !AppearanceOpen && !SuppliesOpen;
		StyleTab(gearToggle,GearOpen || AppearanceOpen || SuppliesOpen);if(hudSkins.TryGetValue(gearToggle,out HudSkin? gearTab))Ui.SetFontSize(gearTab.Label,CompactHud ? 12 : 13);
		SetHudActive(gearToggle,!MapExpanded);UpdateGearBoard(gear);
		SetHudActive(appearancePanel,AppearanceOpen);appearanceTitle.SetActive(AppearanceOpen);SetHudActive(appearanceApply,AppearanceOpen);SetHudActive(appearanceCancel,AppearanceOpen);appearanceHint.SetActive(AppearanceOpen);
		AvatarStyle a=appearancePreview;string[] choices={"Body: "+(a.BodyType==0 ? "Broad" : "Lean"),"Hair: "+new[]{"Tousled","Shaggy","Swept","Ponytail","Long","Cropped"}[a.Hair],"Skin tone: "+(a.Skin+1),"Hair colour: "+(a.HairColor+1),"Clothing palette: "+(a.Clothing+1),"Beard: "+(a.Beard ? "Yes" : "No")};AppearanceChoices=string.Join(" | ",choices);
		for(int i=0;i<6;i++){SetHudActive(appearanceButtons[i],AppearanceOpen);if(hudSkins.TryGetValue(appearanceButtons[i],out HudSkin? skin))Ui.SetText(skin.Label,choices[i]+"  >");}
		Ui.SetText(appearanceTitle,AppearanceSaving ? "SAVING..." : "APPEARANCE");
		SetHudInteractable(appearanceApply,Connected && !AppearanceSaving);
		SetHudActive(suppliesPanel,SuppliesOpen);suppliesTitle.SetActive(SuppliesOpen);SetHudActive(suppliesClose,SuppliesOpen);shopStatus.SetActive(SuppliesOpen);SetHudActive(shopWalk,SuppliesOpen && !NearShop());
		for(int i=0;i<4;i++)
		{
			bool show=SuppliesOpen && i<shopStock.Count;SetHudActive(shopButtons[i],show);shopLabels[i].SetActive(show);
			if(i<shopStock.Count)
			{
				var stock=shopStock[i];SetIcon(shopIcons[i],stock.Item);Ui.SetText(shopLabels[i],ItemName(stock.Item)+"\n"+stock.Price+" "+ItemIcon("coin"));
				if(hudSkins.TryGetValue(shopButtons[i],out HudSkin? buy))Ui.SetText(buy.Label,!NearShop() ? "Too far" : Coins<stock.Price ? "Need coins" : !ShopHasSpace(stock.Price) ? "Bag full" : "Buy");
				SetHudInteractable(shopButtons[i],Connected && NearShop() && Coins>=stock.Price && ShopHasSpace(stock.Price));
			}
			shopIcons[i].SetActive(show);
		}
		Ui.SetText(shopStatus,ShopFeedback.Length>0 ? ShopFeedback : NearShop() ? Coins+" "+ItemIcon("coin")+" available\nItems go into your backpack." : Coins+" "+ItemIcon("coin")+" available\nSpeak with Elowen to trade.");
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
				if(Coins<stock.Price){ShopFeedback="You need "+(stock.Price-Coins)+" more "+ItemIcon("coin")+" for "+ItemIcon(stock.Item)+".";continue;}
				if(!ShopHasSpace(stock.Price)){ShopFeedback="Make space in your backpack before buying.";continue;}
				ShopFeedback="Requested "+ItemIcon(stock.Item)+".";SendItemCommand("trade",stock.Item,target:shopNpc);
			}
			return true;
		}
		if(GearOpen)
		{
			if(Ui.WasActivated(gearClose)){CancelInventoryGesture();GearOpen=false;return true;}
			if(Ui.WasActivated(appearanceToggle)){if(!CanPreviewAppearance)return true;CancelInventoryGesture();CloseContext();AppearanceOpen=appearancePreviewActive=true;appearancePreview=localAppearance;AppearanceSaving=false;return true;}
			if(Ui.WasActivated(suppliesToggle)){OpenSupplies();return true;}
			if(ContextOpen || inventoryGesture.Active)return false;
			int tryIndex=TryUnderPointer();
			if(tryIndex>=0 && Input.IsMousePressed(MouseButton.Left)){WieldFromBackpack(tryItems[tryIndex]);return true;}
			string slot=EquipmentSlotUnderPointer();bool inside=Contains(wardrobeLayout.Board,HudPointer);
			if(inside && slot.Length>0 && EquipmentAt(slot).Length>0){if(Input.IsMousePressed(MouseButton.Right)){OpenInventoryMenu(EquipmentAt(slot),1,true,equipmentSlot:slot);return true;}if(Input.IsMousePressed(MouseButton.Left)){draggedEquipmentSlot=slot;return HandleInventoryGesture(-1,true);}}
			if(inside)return Input.IsMousePressed(MouseButton.Left) || Input.IsMousePressed(MouseButton.Right) || Input.IsMouseReleased(MouseButton.Left);
		}
		return false;
	}
	private void OnWardrobeSnapshot(AvatarStyle style){if(AppearanceSaving && style==pendingAppearance){AppearanceSaving=false;AppearanceOpen=appearancePreviewActive=false;RestoreAppearancePortrait();}}
	private void RejectWardrobeCommand(){if(AppearanceSaving){AppearanceSaving=false;appearancePreviewActive=false;AppearanceOpen=false;RestoreAppearancePortrait();}}
	private void ResetWardrobe(){RestoreAppearancePortrait();GearOpen=AppearanceOpen=SuppliesOpen=AppearanceSaving=appearancePreviewActive=false;ShopFeedback="";CancelInventoryGesture();}
}
