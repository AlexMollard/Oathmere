using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	public int WoodcuttingXp,MiningXp,FishingXp,CookingXp,SmithingXp,LeatherworkingXp,FletchingXp,FiremakingXp,CombatXp,WoodcuttingLevel=1,MiningLevel=1,FishingLevel=1,CookingLevel=1,SmithingLevel=1,LeatherworkingLevel=1,FletchingLevel=1,FiremakingLevel=1,CombatLevel=1,TotalLevel=SkillUiLogic.Count,LegacyExperience;
	public bool SkillsOpen;
	public bool JournalOpen;
	public float JournalToggleX,JournalToggleY,ObjectiveX,ObjectiveY;
	public string SelectedSkill="woodcutting",SkillDetails="";
	public float SkillsToggleX,SkillsToggleY,BagToggleX,BagToggleY;
	// The guide's pages are the level bands; Previous and Next are the neighbouring band tiles.
	public int SkillGuidePage,SkillGuidePages;
	public string SkillGuideText="";
	public float SkillGuidePreviousX,SkillGuidePreviousY,SkillGuideNextX,SkillGuideNextY;
	// The picked unlock in the open band (-1 is the band's default pick) and what the bar under the tiles shows
	public int SkillPick=-1,SkillSelectedLevel;
	private int skillGuideOffset;
	public string SkillSelectedName="",SkillSelectedState="",SkillSpotlightText="";
	public float SkillsCloseX,SkillsCloseY;
	private readonly SkillUiLogic skillLogic=new();
	private readonly int[] skillXp=new int[SkillUiLogic.Count];
	private (bool Open,bool Journal,float Width,float Height,string Skill,int Page,int Pick,int Offset,int XpHash,int Hover)? skillHudState;
	private static readonly string[] GroupGlyphs={OathmereIcons.Farming,OathmereIcons.Smithing,OathmereIcons.Combat};
	// RsSkills colours after the Ember mapping (tools/render_ember_mockup.mjs) of the mockup's own values
	private static Vector4 Hex(int value,float alpha=1)=>new(((value>>16)&255)/255f,((value>>8)&255)/255f,(value&255)/255f,alpha);
	private static Vector4 Fade(Vector4 color,float alpha)=>new(color.X,color.Y,color.Z,alpha);
	private static readonly Vector4 SkillDim=Hex(0x786c66),SkillWell=Hex(0x151312),SkillTileTop=Hex(0x282422),SkillTileBottom=Hex(0x161413),SkillBandBottom=Hex(0x1a1716),SkillBandEdge=Hex(0x221f1d),SkillEarnedEdge=Hex(0x8e3b04);
	private static readonly Vector4 RingTrack=Hex(0x3f1a02),RingCentre=Hex(0x5e2702),RingEdge=Hex(0x0f0d0d),GoldDeep=Hex(0xb8642a),GoldInk=Hex(0x2a2408),PickEdge=Hex(0x37322f),PickWell=Hex(0x292523),BadgeInk=Hex(0x0b0706,.85f);
	private Entity skillListPanel,skillListTitle,skillListRuleLeft,skillListRuleRight,skillListClose,skillDetailPanel,skillDetailClose;
	private readonly Entity[] skillGroupGlyphs=new Entity[3],skillGroupTitles=new Entity[3];
	private readonly Entity[] skillCards=new Entity[SkillUiLogic.Count],skillIcons=new Entity[SkillUiLogic.Count],skillRows=new Entity[SkillUiLogic.Count],skillTracks=new Entity[SkillUiLogic.Count],skillBars=new Entity[SkillUiLogic.Count],skillReady=new Entity[SkillUiLogic.Count];
	private Entity skillFooterRule,skillFooterStar,skillFooterTotal,skillFooterCombatGlyph,skillFooterCombat;
	private Entity skillRingHalo,skillRingIron,skillRingTrack,skillRingFill,skillRingDisc,skillRingPicture,skillRingPlate,skillRingLevel,skillHeadingText,skillGroupTag;
	private readonly Entity[] skillChips=new Entity[2],skillChipGlyphs=new Entity[2],skillChipTexts=new Entity[2];
	private Entity skillBandStrip,skillSpot,skillSpotWell,skillSpotPicture,skillSpotDiamond,skillSpotLevel,skillDetailText,skillSpotTrack,skillSpotFill,skillSpotToGo,skillGridWell,skillGridEmpty;
	private readonly Entity[] skillBands=new Entity[SkillPanelLayout.Bands],skillBandCounts=new Entity[SkillPanelLayout.Bands],skillBandTracks=new Entity[SkillPanelLayout.Bands],skillBandFills=new Entity[SkillPanelLayout.Bands],skillBandLabels=new Entity[SkillPanelLayout.Bands];
	// One tile per unlock of the band, with skillGuideRows as their level badges
	private readonly Entity[] skillLevelTiles=new Entity[SkillPanelLayout.MaxTiles],skillLevelPictures=new Entity[SkillPanelLayout.MaxTiles],skillLevelBadges=new Entity[SkillPanelLayout.MaxTiles],skillGuideRows=new Entity[SkillPanelLayout.MaxTiles],skillLevelLocks=new Entity[SkillPanelLayout.MaxTiles];
	private Entity skillPickBar,skillPickWell,skillPickPicture,skillPickName,skillPickSubGlyph,skillPickSub,skillPickPill,skillPickStatus;
	private Entity detailPanel,detailTitle,detailClose;
	private Entity skillsToggle,bagToggle,journalToggle,journalBodyText;
	private readonly List<SpecialtyRecipe> specialtyRecipes=new();
	private sealed class SpecialtyRecipe {public string Id="",Name="",Skill="";public int Target,Level,Stage;public readonly Dictionary<string,int> Inputs=new();}
	private void ReadSkillsWorld(JsonElement root)
	{
		skillHudState=null;
		skillLogic.ReadWorld(root);specialtyRecipes.Clear();stationRecipeCatalog=StationRecipeUiLogic.Read(root);
		if(root.TryGetProperty("recipes",out JsonElement recipes)) foreach(JsonElement recipe in recipes.EnumerateArray())
		{
			if(!recipe.TryGetProperty("requiredSkill",out _) || Text(recipe,"command")!="work") continue;
			SpecialtyRecipe entry=new(){Id=Text(recipe,"id"),Name=Text(recipe,"name"),Skill=Text(recipe,"requiredSkill"),Target=Integer(recipe,"target"),Level=Integer(recipe,"requiredLevel"),Stage=Integer(recipe,"requiredAdventureStage")};
			if(recipe.TryGetProperty("inputs",out JsonElement inputs))foreach(JsonProperty input in inputs.EnumerateObject())entry.Inputs[input.Name]=input.Value.GetInt32();
			specialtyRecipes.Add(entry);
		}
	}
	private Entity SkillText(float size,Vector4 color,UiHAlign align=UiHAlign.Left,string font="")
	{
		Entity e=TextElement(Vector2.Zero,0,0,1,1,"",size,color);Ui.SetText(e,"");Ui.SetTextWrap(e,false);Ui.SetTextAlign(e,align,UiVAlign.Middle);
		if(font.Length>0)Ui.SetFont(e,font);
		return e;
	}
	private Entity SkillGlyph(string glyph,float size,Vector4 color)
	{
		Entity e=SkillText(size,color,UiHAlign.Center,OathmereIcons.Family);Ui.SetText(e,glyph);return e;
	}
	private Entity SkillImage(Vector4 color,float radius)
	{
		Entity e=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(e,color);Ui.SetImageCornerRadius(e,radius);return e;
	}
	private Entity SkillPicture(){Entity e=hudWidgets.Own(Ui.CreateImage(canvas));Ui.SetImageColor(e,Vector4.One);return e;}
	private void SetSkillPicture(Entity entity,int skill)=>iconTextures.Assign(entity,SkillUiLogic.Icon(skill),Ui.SetImageTexture);
	private static void StyleDiamond(Entity e,Vector4 color)
	{
		Ui.SetImageColor(e,color);Ui.SetImageShape(e,UiImageShape.Polygon,new(4,45,0,0));
	}
	private static void StyleSkillInset(Entity e,float blur)
	{
		Ui.SetImageColor(e,HudTheme.Inset);Ui.SetImageCornerRadius(e,3);Ui.SetImageShadow(e,new(0,0,0,.75f),new(0,2),blur,0,true);
	}
	private void BuildSkillsHud()
	{
		skillHudState=null;
		detailPanel=FramedPanel(Vector2.Zero,0,0,1,1);detailTitle=TextElement(Vector2.Zero,0,0,1,1,"JOURNAL",20,Gold);Ui.SetFont(detailTitle,HudTheme.HeadingFont);detailClose=Button("X",Vector2.Zero,0,0,28,28);
		bagToggle=Button("Bag",Vector2.Zero,0,0,70,22);skillsToggle=Button("Skills",Vector2.Zero,0,0,90,22);journalToggle=Button("Journal",Vector2.Zero,0,0,90,22);
		BuildSkillDetail();BuildSkillList();
		BuildJourneyHud();
	}
	private void BuildSkillList()
	{
		skillListPanel=FramedPanel(Vector2.Zero,0,0,1,1);StyleForgeBoard(skillListPanel,false);
		skillListRuleLeft=Panel(Vector2.Zero,0,0,1,1);StyleTitleRule(skillListRuleLeft,true);skillListRuleRight=Panel(Vector2.Zero,0,0,1,1);StyleTitleRule(skillListRuleRight,false);
		skillListTitle=SkillText(14,HudTheme.TextBright,UiHAlign.Center,HudTheme.HeadingFont);Ui.SetText(skillListTitle,"SKILLS");Ui.SetTextShadow(skillListTitle,new(0,0,0,1),new(0,-1));
		skillListClose=GlyphButton(OathmereIcons.Close);
		for(int g=0;g<3;g++)
		{
			skillGroupGlyphs[g]=SkillGlyph(GroupGlyphs[g],12,SkillDim);
			skillGroupTitles[g]=SkillText(10,SkillDim,UiHAlign.Left,HudTheme.HeadingFont);Ui.SetText(skillGroupTitles[g],SkillPanelLayout.Groups[g].Title);
		}
		for(int i=0;i<SkillUiLogic.Count;i++)
		{
			skillCards[i]=Panel(Vector2.Zero,0,0,1,1);skillIcons[i]=SkillPicture();SetSkillPicture(skillIcons[i],i);
			skillRows[i]=SkillText(16,HudTheme.TextBright,UiHAlign.Right,HudTheme.HeadingFont);Ui.SetTextShadow(skillRows[i],new(0,0,0,1),new(0,-1));
			skillTracks[i]=SkillImage(HudTheme.Outer,2);
			skillBars[i]=SkillImage(Vector4.One,2);Ui.SetImageGradient(skillBars[i],UiGradient.Linear,HudTheme.Ember,HudTheme.Accent,90);
			skillReady[i]=Panel(Vector2.Zero,0,0,1,1);StyleDiamond(skillReady[i],LevelUpGlow);Ui.SetImageShadow(skillReady[i],LevelUpGlow,Vector2.Zero,6);
		}
		skillFooterRule=SkillImage(HudTheme.Outer,0);
		skillFooterStar=SkillGlyph(OathmereIcons.StarFilled,14,LevelUpGlow);skillFooterTotal=SkillText(13,HudTheme.Text,UiHAlign.Left,HudTheme.BoldFont);
		skillFooterCombatGlyph=SkillGlyph(OathmereIcons.Combat,14,HudTheme.Error);skillFooterCombat=SkillText(13,HudTheme.Text,UiHAlign.Right,HudTheme.BoldFont);
	}
	private void BuildSkillDetail()
	{
		skillDetailPanel=FramedPanel(Vector2.Zero,0,0,1,1);StyleForgeBoard(skillDetailPanel,false);skillDetailClose=GlyphButton(OathmereIcons.Close);
		// Level ring: the 1/2/1 outline rings, the conic track and fill, then the dark disc holding glyph and level
		skillRingHalo=SkillImage(HudTheme.Outer,0);Ui.SetImageShape(skillRingHalo,UiImageShape.Circle);Ui.SetImageShadow(skillRingHalo,Fade(HudTheme.Accent,.35f),Vector2.Zero,16);
		skillRingIron=SkillImage(HudTheme.Trim,0);
		skillRingTrack=SkillImage(RingTrack,0);skillRingFill=SkillImage(HudTheme.Accent,0);
		skillRingDisc=SkillImage(Vector4.One,0);Ui.SetImageShape(skillRingDisc,UiImageShape.Circle);Ui.SetImageGradient(skillRingDisc,UiGradient.Radial,RingCentre,RingEdge);Ui.SetImageShadow(skillRingDisc,new(0,0,0,.8f),new(0,2),6,0,true);
		skillRingPicture=SkillPicture();skillRingPlate=SkillImage(BadgeInk,3);Ui.SetImageStroke(skillRingPlate,1,HudTheme.Accent);
		skillRingLevel=SkillText(20,HudTheme.TextBright,UiHAlign.Center,HudTheme.HeadingFont);Ui.SetTextShadow(skillRingLevel,Fade(HudTheme.Accent,.5f),Vector2.Zero);
		skillHeadingText=SkillText(24,HudTheme.TextBright,UiHAlign.Left,HudTheme.HeadingFont);Ui.SetTextShadow(skillHeadingText,new(0,0,0,1),new(0,-1));
		skillGroupTag=SkillText(10,HudTheme.Accent,UiHAlign.Left,HudTheme.HeadingFont);
		string[] chipGlyphs={OathmereIcons.StarFilled,OathmereIcons.ArrowUp};Vector4[] chipColors={LevelUpGlow,HudTheme.Accent};
		for(int c=0;c<2;c++)
		{
			skillChips[c]=SkillImage(SkillWell,13);Ui.SetImageShadow(skillChips[c],new(0,0,0,.7f),new(0,1),3,0,true);
			skillChipGlyphs[c]=SkillGlyph(chipGlyphs[c],14,chipColors[c]);skillChipTexts[c]=SkillText(13,c==0 ? HudTheme.Text : HudTheme.Accent);
		}
		skillBandStrip=Panel(Vector2.Zero,0,0,1,1);StyleSkillInset(skillBandStrip,5);
		for(int b=0;b<SkillPanelLayout.Bands;b++)
		{
			skillBands[b]=Panel(Vector2.Zero,0,0,1,1);skillBandCounts[b]=SkillText(11,HudTheme.Muted,UiHAlign.Center);
			skillBandTracks[b]=SkillImage(HudTheme.Outer,3);skillBandFills[b]=SkillImage(Vector4.One,3);skillBandLabels[b]=SkillText(10,SkillDim,UiHAlign.Center);
		}
		skillSpot=SkillImage(Vector4.One,3);Ui.SetImageGradient(skillSpot,UiGradient.Linear,Fade(LevelUpGlow,.16f),Fade(LevelUpGlow,.02f),Fade(LevelUpGlow,.02f),.7f,90);
		Ui.SetImageStroke(skillSpot,1,Fade(LevelUpGlow,.55f));Ui.SetImageShadow(skillSpot,Fade(LevelUpGlow,.18f),Vector2.Zero,14);
		skillSpotWell=SkillImage(Vector4.One,4);Ui.SetImageGradient(skillSpotWell,UiGradient.Radial,Fade(LevelUpGlow,.28f),SkillTileBottom);Ui.SetImageStroke(skillSpotWell,1,LevelUpGlow);Ui.SetImageShadow(skillSpotWell,Fade(LevelUpGlow,.45f),Vector2.Zero,12);
		skillSpotPicture=SkillPicture();
		skillSpotDiamond=Panel(Vector2.Zero,0,0,1,1);StyleDiamond(skillSpotDiamond,LevelUpGlow);skillSpotLevel=SkillText(11,GoldInk,UiHAlign.Center,HudTheme.HeadingFont);
		skillDetailText=SkillText(16,HudTheme.TextBright);Ui.SetClip(skillDetailText,true);
		skillSpotTrack=SkillImage(HudTheme.Outer,3);skillSpotFill=SkillImage(Vector4.One,3);Ui.SetImageGradient(skillSpotFill,UiGradient.Linear,GoldDeep,LevelUpGlow,90);Ui.SetImageShadow(skillSpotFill,Fade(LevelUpGlow,.5f),Vector2.Zero,6);
		skillSpotToGo=SkillText(13,LevelUpGlow,UiHAlign.Right);
		skillGridWell=Panel(Vector2.Zero,0,0,1,1);StyleSkillInset(skillGridWell,5);skillGridEmpty=SkillText(13,HudTheme.Muted,UiHAlign.Center);
		for(int j=0;j<SkillPanelLayout.MaxTiles;j++)
		{
			skillLevelTiles[j]=SkillImage(Vector4.One,3);skillLevelPictures[j]=SkillPicture();
			skillLevelBadges[j]=SkillImage(BadgeInk,2);skillGuideRows[j]=SkillText(10,HudTheme.Accent,UiHAlign.Center);
			skillLevelLocks[j]=SkillGlyph(OathmereIcons.LockSmall,11,HudTheme.Muted);
		}
		skillPickBar=SkillImage(SkillBandBottom,3);Ui.SetImageStroke(skillPickBar,2,PickEdge);
		skillPickWell=SkillImage(Vector4.One,3);Ui.SetImageGradient(skillPickWell,UiGradient.Radial,PickWell,HudTheme.Inset);
		skillPickPicture=SkillPicture();
		skillPickName=SkillText(15,HudTheme.TextBright);Ui.SetClip(skillPickName,true);
		skillPickSubGlyph=SkillText(12,HudTheme.Muted,UiHAlign.Center,OathmereIcons.Family);skillPickSub=SkillText(12,HudTheme.Muted);Ui.SetClip(skillPickSub,true);
		skillPickPill=SkillImage(HudTheme.Inset,13);skillPickStatus=SkillText(13,HudTheme.Muted,UiHAlign.Center);
	}
	private Vector4 SkillRowRect(int index)=>SkillPanelLayout.Calculate(HudLayout.Calculate(HudWidth,HudHeight)).SkillTile(index);
	private void LayoutSkillsHud()
	{
		HudLayout layout=HudLayout.Calculate(HudWidth,HudHeight);Vector4 panel=layout.Detail;
		void Rect(Entity entity,Vector4 r)=>Place(entity,Vector2.Zero,r.X,r.Y,r.Z,r.W);
		Rect(detailPanel,panel);Rect(detailTitle,new(panel.X+16,panel.Y+10,panel.Z-80,26));Rect(detailClose,new(panel.X+panel.Z-44,panel.Y+8,28,28));
		Vector4 bag=layout.Tab(0),skills=layout.Tab(1),journal=layout.Tab(2);Rect(bagToggle,bag);Rect(skillsToggle,skills);Rect(journalToggle,journal);
		if(hudSkins.TryGetValue(bagToggle,out HudSkin? bagSkin))Ui.SetFontSize(bagSkin.Label,layout.Compact ? 12 : 13);if(hudSkins.TryGetValue(skillsToggle,out HudSkin? skillSkin))Ui.SetFontSize(skillSkin.Label,layout.Compact ? 12 : 13);if(hudSkins.TryGetValue(journalToggle,out HudSkin? journalSkin))Ui.SetFontSize(journalSkin.Label,layout.Compact ? 12 : 13);
		BagToggleX=(bag.X+bag.Z/2)*HudScale;BagToggleY=(bag.Y+bag.W/2)*HudScale;SkillsToggleX=(skills.X+skills.Z/2)*HudScale;SkillsToggleY=(skills.Y+skills.W/2)*HudScale;JournalToggleX=(journal.X+journal.Z/2)*HudScale;JournalToggleY=(journal.Y+journal.W/2)*HudScale;
		SkillPanelLayout l=SkillPanelLayout.Calculate(layout);
		void Font(Entity e,float size)=>Ui.SetFontSize(e,l.Font(size));
		Rect(skillListPanel,l.List);Rect(skillListClose,l.ListClose);Track(skillListTitle,l.Font(14),HudTheme.TitleTracking);
		float titleWidth=Ui.MeasureTextWidth(skillListTitle,"SKILLS");titleWidth=titleWidth>0 ? titleWidth+4 : 70;
		Rect(skillListTitle,l.Title(titleWidth));Rect(skillListRuleLeft,l.LeftRule(titleWidth));Rect(skillListRuleRight,l.RightRule(titleWidth));
		for(int g=0;g<3;g++){Rect(skillGroupGlyphs[g],l.GroupGlyph(g));Font(skillGroupGlyphs[g],12);Rect(skillGroupTitles[g],l.GroupTitle(g));Track(skillGroupTitles[g],l.Font(10),HudTheme.HeadingTracking);}
		for(int i=0;i<SkillUiLogic.Count;i++)
		{
			Rect(skillCards[i],l.SkillTile(i));Rect(skillIcons[i],l.SkillPicture(i));Rect(skillRows[i],l.SkillLevel(i));Font(skillRows[i],16);
			Rect(skillTracks[i],l.SkillTrack(i));Rect(skillReady[i],l.SkillReady(i));
		}
		Rect(skillFooterRule,l.FooterRule);Rect(skillFooterStar,l.FooterStar);Font(skillFooterStar,14);Rect(skillFooterTotal,l.FooterTotal);Font(skillFooterTotal,13);Font(skillFooterCombat,13);Font(skillFooterCombatGlyph,14);
		Rect(skillDetailPanel,l.Detail);Rect(skillDetailClose,l.Close);
		Vector4 ring=l.Ring;Rect(skillRingHalo,new(ring.X-l.K*4,ring.Y-l.K*4,ring.Z+l.K*8,ring.W+l.K*8));
		Rect(skillRingIron,new(ring.X-l.K*3,ring.Y-l.K*3,ring.Z+l.K*6,ring.W+l.K*6));Ui.SetImageShape(skillRingIron,UiImageShape.Ring,new(l.K*2,0,360,0));
		Rect(skillRingTrack,ring);Ui.SetImageShape(skillRingTrack,UiImageShape.Ring,new(l.K*8,0,360,0));Rect(skillRingFill,ring);
		Rect(skillRingDisc,l.RingDisc);Rect(skillRingPicture,l.RingPicture);Rect(skillRingPlate,l.RingLevel);Rect(skillRingLevel,l.RingLevel);Font(skillRingLevel,20);
		Rect(skillHeadingText,l.Name);Font(skillHeadingText,24);Track(skillGroupTag,l.Font(10),HudTheme.TagTracking);
		for(int c=0;c<2;c++){Font(skillChipGlyphs[c],14);Font(skillChipTexts[c],13);Ui.SetImageCornerRadius(skillChips[c],l.Chips.W/2);}
		Rect(skillBandStrip,l.BandStrip);
		for(int b=0;b<SkillPanelLayout.Bands;b++){Rect(skillBands[b],l.Band(b));Rect(skillBandCounts[b],l.BandCount(b));Font(skillBandCounts[b],11);Rect(skillBandTracks[b],l.BandTrack(b));Rect(skillBandLabels[b],l.BandLabel(b));Font(skillBandLabels[b],10);}
		Rect(skillSpot,l.Spot);Rect(skillSpotWell,l.SpotWell);Rect(skillSpotPicture,SkillPanelLayout.TilePicture(l.SpotWell));Rect(skillSpotDiamond,l.SpotDiamond);Rect(skillSpotLevel,l.SpotDiamond);Font(skillSpotLevel,11);Font(skillDetailText,16);Font(skillSpotToGo,13);
		Rect(skillGridWell,l.Grid);Rect(skillGridEmpty,l.Grid);Font(skillGridEmpty,13);
		for(int j=0;j<SkillPanelLayout.MaxTiles;j++){Font(skillLevelLocks[j],11);Font(skillGuideRows[j],11);}
		// The mockup's 2px ring is a box-shadow outside the bar, so the stroked image grows by it.
		Rect(skillPickBar,new(l.Selected.X-2*l.K,l.Selected.Y-2*l.K,l.Selected.Z+4*l.K,l.Selected.W+4*l.K));Rect(skillPickWell,l.SelectedWell);Rect(skillPickPicture,SkillPanelLayout.TilePicture(l.SelectedWell));Rect(skillPickSubGlyph,l.SelectedSubGlyph);Font(skillPickSubGlyph,12);
		Font(skillPickName,15);Font(skillPickSub,12);Font(skillPickStatus,13);
		void Center(Vector4 r,out float x,out float y){x=(r.X+r.Z/2)*HudScale;y=(r.Y+r.W/2)*HudScale;}
		Center(l.Band(Math.Max(0,SkillGuidePage-1)),out SkillGuidePreviousX,out SkillGuidePreviousY);Center(l.Band(Math.Min(l.PageCount-1,SkillGuidePage+1)),out SkillGuideNextX,out SkillGuideNextY);
		Center(l.Close,out SkillsCloseX,out SkillsCloseY);
	}
	// RsSkills hover is CSS brightness(1.25); the image colour tints every gradient stop, so it lifts the fill the same way.
	private static Vector4 Lift(Vector4 color,bool hover)=>hover ? new(color.X*1.25f,color.Y*1.25f,color.Z*1.25f,color.W) : color;
	private static void StyleSkillCard(Entity card,bool selected,bool hover=false)
	{
		Ui.SetImageColor(card,Lift(Vector4.One,hover));Ui.SetImageCornerRadius(card,3);
		if(selected){Ui.SetImageGradient(card,UiGradient.Radial,Fade(HudTheme.Accent,.22f),SkillBandBottom);Ui.SetImageStroke(card,1,HudTheme.Accent);Ui.SetImageShadow(card,Fade(HudTheme.Accent,.4f),Vector2.Zero,10);}
		else{Ui.SetImageGradient(card,UiGradient.Radial,SkillTileTop,SkillTileBottom);Ui.SetImageStroke(card,1,HudTheme.Outer);Ui.SetImageShadow(card,new(0,0,0,.6f),new(0,2),4,0,true);}
	}
	private static void StyleSkillBand(Entity band,bool selected,bool hover=false)
	{
		Ui.SetImageColor(band,Lift(Vector4.One,hover));Ui.SetImageCornerRadius(band,3);
		if(selected){Ui.SetImageGradient(band,UiGradient.Radial,Fade(HudTheme.Accent,.25f),SkillBandBottom);Ui.SetImageStroke(band,1,HudTheme.Accent);Ui.SetImageShadow(band,Fade(HudTheme.Accent,.35f),Vector2.Zero,8);}
		else{Ui.SetImageGradient(band,UiGradient.Linear,SkillTileTop,SkillBandBottom,180);Ui.SetImageStroke(band,1,SkillBandEdge);Ui.SetImageShadow(band,Vector4.Zero,Vector2.Zero,0);}
	}
	// Unlock tiles: earned ones glow faintly, the newest are ringed in ember, the next in gold and the pick in bone.
	private static void StyleLevelTile(Entity tile,SkillLevelState state,bool next,bool picked,bool hover=false)
	{
		bool earned=state!=SkillLevelState.Locked;
		Ui.SetImageColor(tile,Lift(earned || next ? Vector4.One : SkillWell,hover));
		if(earned || next)Ui.SetImageGradient(tile,UiGradient.Radial,earned ? Fade(HudTheme.Accent,.14f) : Fade(LevelUpGlow,.2f),SkillTileBottom);
		else Ui.SetImageGradient(tile,UiGradient.None,Vector4.Zero,Vector4.Zero);
		Vector4 edge=picked ? HudTheme.TextBright : state==SkillLevelState.Current ? HudTheme.Accent : next ? LevelUpGlow : earned ? SkillEarnedEdge : SkillBandEdge;
		Ui.SetImageStroke(tile,picked ? 2 : 1,edge);
		Vector4 glow=picked ? Fade(HudTheme.TextBright,.35f) : state==SkillLevelState.Current ? Fade(HudTheme.Accent,.4f) : next ? Fade(LevelUpGlow,.5f) : Vector4.Zero;
		Ui.SetImageShadow(tile,glow,Vector2.Zero,glow.W>0 ? 10 : 0);
	}
	private static Vector4 StateColor(SkillLevelState state,bool next)=>state!=SkillLevelState.Locked ? HudTheme.Accent : next ? LevelUpGlow : SkillDim;
	private List<SkillUnlock> OpenBand()=>SkillUiLogic.BandUnlocks(skillLogic.Skills[Math.Max(0,Array.IndexOf(SkillUiLogic.Ids,SelectedSkill))],SkillGuidePage);
	private int SkillTileAt(SkillPanelLayout l,Vector2 point)
	{
		int count=OpenBand().Count,shown=Math.Min(count,l.Guide(count).Capacity);
		for(int j=0;j<shown;j++)if(Contains(l.Tile(j,count),point))return j;
		return -1;
	}
	// The skill tile, band (10+) or level tile (20+) under the pointer, or -1
	private int SkillHoverTarget()
	{
		if(!SkillsOpen || ContextOpen)return -1;
		SkillPanelLayout l=SkillPanelLayout.Calculate(HudLayout.Calculate(HudWidth,HudHeight));Vector2 p=HudPointer;
		for(int i=0;i<SkillUiLogic.Count;i++)if(Contains(l.SkillTile(i),p))return i;
		for(int b=0;b<SkillPanelLayout.Bands;b++)if(Contains(l.Band(b),p))return 10+b;
		int tile=SkillTileAt(l,p);if(tile>=0)return 20+tile;
		return -1;
	}
	private void UpdateSkillsHud()
	{
		if(!itemHudReady) return;
		// Hover, transient notices and journal input remain responsive every frame; the journal draws its own boards.
		StyleTab(bagToggle,!SkillsOpen && !JournalOpen && (CompactHud || !BackpackClosed));SetHudActive(detailPanel,false);detailTitle.SetActive(false);SetHudActive(detailClose,false);StyleTab(skillsToggle,SkillsOpen);StyleTab(journalToggle,JournalOpen);
		UpdateJourneyHud();
		int hover=SkillHoverTarget();
		int xpHash=0;foreach(int value in skillXp)xpHash=HashCode.Combine(xpHash,value);
		var presentation=(SkillsOpen,JournalOpen,HudWidth,HudHeight,SelectedSkill,SkillGuidePage,SkillPick,skillGuideOffset,xpHash,hover);
		if(skillHudState==presentation)return;
		LayoutSkillsHud();
		SkillPanelLayout l=SkillPanelLayout.Calculate(HudLayout.Calculate(HudWidth,HudHeight));
		bool open=SkillsOpen,list=open && !l.Inline,spot=open && l.Spotlight;
		void Show(bool on,params Entity[] entities){foreach(Entity e in entities)SetHudActive(e,on);}
		void Rect(Entity entity,Vector4 r)=>Place(entity,Vector2.Zero,r.X,r.Y,r.Z,r.W);
		float Width(Entity e,string text){float w=Ui.MeasureTextWidth(e,text);return w>0 ? w : text.Length*7*l.K;}
		Show(list,skillListPanel,skillListTitle,skillListRuleLeft,skillListRuleRight,skillListClose,skillFooterRule,skillFooterStar,skillFooterTotal,skillFooterCombatGlyph,skillFooterCombat);
		Show(list,skillGroupGlyphs);Show(list,skillGroupTitles);
		int selected=Math.Max(0,Array.IndexOf(SkillUiLogic.Ids,SelectedSkill));SkillDefinition skill=skillLogic.Skills[selected];int xp=skillXp[selected],level=skillLogic.Level(xp);
		for(int i=0;i<SkillUiLogic.Count;i++)
		{
			int tileLevel=skillLogic.Level(skillXp[i]);float progress=skillLogic.Progress(skillXp[i]);
			Show(open,skillCards[i],skillIcons[i],skillRows[i],skillTracks[i],skillBars[i]);Show(open && progress>=.85f && tileLevel<SkillUiLogic.MaxLevel,skillReady[i]);
			StyleSkillCard(skillCards[i],i==selected,hover==i);
			Ui.SetText(skillRows[i],tileLevel.ToString());
			Rect(skillBars[i],HudTheme.ProgressFill(l.SkillTrack(i),progress));
		}
		int total=TotalLevel;string totalText=total+" / "+SkillUiLogic.MaxTotal;Ui.SetText(skillFooterTotal,totalText);
		Ui.SetTextRunColors(skillFooterTotal,new TextColorRun[]{new(0,total.ToString().Length,HudTheme.Text),new(total.ToString().Length,totalText.Length-total.ToString().Length,SkillDim)});
		string combat=CombatLevel.ToString();Ui.SetText(skillFooterCombat,combat);float combatWidth=Width(skillFooterCombat,combat);Rect(skillFooterCombat,l.FooterCombat(combatWidth));Rect(skillFooterCombatGlyph,l.FooterCombatGlyph(combatWidth));
		// Detail: hero ring, name and group, XP chips
		Show(open,skillDetailPanel,skillDetailClose,skillRingHalo,skillRingIron,skillRingTrack,skillRingDisc,skillRingPicture,skillRingPlate,skillRingLevel,skillHeadingText,skillGroupTag,skillBandStrip,skillGridWell,skillPickBar,skillPickWell,skillPickName);
		float ringProgress=skillLogic.Progress(xp);Show(open && ringProgress>0,skillRingFill);Ui.SetImageShape(skillRingFill,UiImageShape.Ring,new(l.K*8,0,ringProgress*360,0));
		SetSkillPicture(skillRingPicture,selected);Ui.SetText(skillRingLevel,level.ToString());
		Ui.SetText(skillHeadingText,skill.Name);float nameWidth=Width(skillHeadingText,skill.Name);
		Ui.SetText(skillGroupTag,SkillPanelLayout.Groups[SkillPanelLayout.GroupOf(selected)].Title);
		Rect(skillGroupTag,new(l.Name.X+MathF.Min(nameWidth,l.Name.Z)+l.K*8,l.Name.Y+l.K*13,MathF.Max(0,l.Name.Z-nameWidth-l.K*8),l.K*13));
		SkillDetails=skillLogic.Detail(selected,xp);
		string[] chips={SkillUiLogic.Number(xp),level==SkillUiLogic.MaxLevel ? "Max" : SkillUiLogic.Number(skillLogic.Thresholds[level]-xp)};float chipX=l.Chips.X;
		for(int c=0;c<2;c++)
		{
			Show(open,skillChips[c],skillChipGlyphs[c],skillChipTexts[c]);Ui.SetText(skillChipTexts[c],chips[c]);
			float textWidth=Width(skillChipTexts[c],chips[c]),width=textWidth+l.K*35;Vector4 chip=new(chipX,l.Chips.Y,width,l.Chips.W);
			Rect(skillChips[c],chip);Rect(skillChipGlyphs[c],new(chip.X+l.K*8,chip.Y+l.K*6,l.K*14,l.K*14));Rect(skillChipTexts[c],new(chip.X+l.K*27,chip.Y,textWidth+l.K*2,chip.W));chipX+=width+l.K*6;
		}
		// Bands are the guide's pages
		SkillGuidePages=l.PageCount;SkillGuidePage=Math.Clamp(SkillGuidePage,0,SkillGuidePages-1);int band=SkillGuidePage,first=band*SkillPanelLayout.BandLevels+1;
		for(int b=0;b<SkillPanelLayout.Bands;b++)
		{
			Show(open,skillBands[b],skillBandCounts[b],skillBandTracks[b],skillBandLabels[b]);
			int fill=Math.Clamp(level-b*SkillPanelLayout.BandLevels,0,SkillPanelLayout.BandLevels),count=SkillUiLogic.BandUnlocks(skill,b).Count;
			StyleSkillBand(skillBands[b],b==band,hover==10+b);
			Ui.SetText(skillBandCounts[b],count==0 ? "" : count.ToString());Ui.SetTextColor(skillBandCounts[b],b==(level-1)/SkillPanelLayout.BandLevels ? LevelUpGlow : fill>=SkillPanelLayout.BandLevels ? HudTheme.Accent : HudTheme.Muted);
			Ui.SetText(skillBandLabels[b],$"{b*SkillPanelLayout.BandLevels+1}-{(b+1)*SkillPanelLayout.BandLevels}");Ui.SetTextColor(skillBandLabels[b],b==band ? HudTheme.TextBright : SkillDim);
			Show(open && fill>0,skillBandFills[b]);Rect(skillBandFills[b],HudTheme.ProgressFill(l.BandTrack(b),fill/(float)SkillPanelLayout.BandLevels));
			if(fill>=SkillPanelLayout.BandLevels)Ui.SetImageGradient(skillBandFills[b],UiGradient.None,Vector4.Zero,Vector4.Zero);else Ui.SetImageGradient(skillBandFills[b],UiGradient.Linear,HudTheme.Ember,HudTheme.Accent,90);
			Ui.SetImageColor(skillBandFills[b],fill>=SkillPanelLayout.BandLevels ? HudTheme.Ember : Vector4.One);
		}
		// An item's picture, or the skill's own where nothing single stands for it
		void SetPicture(Entity entity,string item,int own,bool on){if(itemCatalog.TryGetValue(item,out ItemInfo? info))iconTextures.Assign(entity,info.Icon,Ui.SetImageTexture);else SetSkillPicture(entity,own);entity.SetActive(on);}
		// Next-unlock spotlight, or mastery once the unlocks run out
		SkillSpotlight next=skillLogic.Spotlight(skill,xp);int nextUnlock=SkillUiLogic.NextUnlockLevel(skill,level);
		SkillSpotlightText=SkillPanelLayout.NextBenefit(skill,level);
		Show(spot,skillSpot,skillSpotWell,skillSpotPicture,skillSpotDiamond,skillSpotLevel,skillDetailText,skillSpotTrack,skillSpotToGo);Show(spot && next.Progress>0,skillSpotFill);
		SetPicture(skillSpotPicture,next.Item,selected,spot);Ui.SetText(skillSpotLevel,next.Level.ToString());Ui.SetText(skillDetailText,next.Name);Ui.SetText(skillSpotToGo,next.ToGo);
		float toGo=Width(skillSpotToGo,next.ToGo);Rect(skillSpotToGo,l.SpotToGo(toGo));Rect(skillDetailText,l.SpotName(toGo));Rect(skillSpotTrack,l.SpotTrack(toGo));Rect(skillSpotFill,HudTheme.ProgressFill(l.SpotTrack(toGo),next.Progress));
		// The band's unlocks as pictures; a band too full for its tiles ends in one that turns to the rest
		List<SkillUnlock> unlocks=OpenBand();int capacity=l.Guide(unlocks.Count).Capacity;bool more=unlocks.Count>capacity;int perPage=more ? capacity-1 : capacity;
		if(!more || skillGuideOffset>=unlocks.Count)skillGuideOffset=0;
		int pick=SkillPick>=0 && SkillPick<unlocks.Count ? SkillPick : SkillUiLogic.DefaultPick(unlocks,level);
		for(int j=0;j<SkillPanelLayout.MaxTiles;j++)
		{
			int at=skillGuideOffset+j;bool turn=more && j==perPage,shown=open && (turn || j<perPage && at<unlocks.Count);
			Show(shown,skillLevelTiles[j],skillLevelBadges[j],skillGuideRows[j]);
			if(!shown || turn){skillLevelPictures[j].SetActive(false);Show(false,skillLevelLocks[j]);}
			if(!shown)continue;
			Vector4 tile=l.Tile(j,unlocks.Count);Rect(skillLevelTiles[j],tile);
			if(turn)
			{
				int rest=unlocks.Count-at;StyleLevelTile(skillLevelTiles[j],SkillLevelState.Unlocked,false,false,hover==20+j);
				Ui.SetText(skillGuideRows[j],rest>0 ? "+"+rest : "Back");Ui.SetTextColor(skillGuideRows[j],HudTheme.TextBright);Rect(skillLevelBadges[j],default);Rect(skillGuideRows[j],tile);continue;
			}
			SkillUnlock unlock=unlocks[at];SkillLevelState state=SkillUiLogic.StateOf(unlock.Level,level);bool isNext=unlock.Level==nextUnlock,locked=state==SkillLevelState.Locked;
			StyleLevelTile(skillLevelTiles[j],state,isNext,at==pick,hover==20+j);
			Rect(skillLevelPictures[j],SkillPanelLayout.TilePicture(tile));SetPicture(skillLevelPictures[j],unlock.Item,selected,true);
			Ui.SetImageColor(skillLevelPictures[j],locked ? new(.62f,.6f,.58f,isNext ? .85f : .42f) : Vector4.One);
			Show(locked,skillLevelLocks[j]);Rect(skillLevelLocks[j],l.TileLock(tile));Ui.SetTextColor(skillLevelLocks[j],isNext ? LevelUpGlow : HudTheme.Muted);
			Ui.SetText(skillGuideRows[j],unlock.Level.ToString());Ui.SetTextColor(skillGuideRows[j],StateColor(state,isNext));
			Vector4 badge=l.TileBadge(tile,Width(skillGuideRows[j],unlock.Level.ToString()));Rect(skillLevelBadges[j],badge);Rect(skillGuideRows[j],badge);
		}
		SkillGuideText=string.Join("\n",unlocks.ConvertAll(u=>"L"+u.Level+"  "+u.Label));
		// The bar names the picked unlock and what it needs; a band with none says what its levels still give
		bool any=unlocks.Count>0;Show(open && !any,skillGridEmpty);
		Ui.SetText(skillGridEmpty,"Nothing new to make or gather at these levels yet.");
		Show(open && any,skillPickSubGlyph,skillPickSub,skillPickPill,skillPickStatus);
		SkillUnlock chosen=any ? unlocks[pick] : default;SkillSelectedLevel=chosen.Level;SetPicture(skillPickPicture,any ? chosen.Item : "",selected,open);
		SkillLevelState pickState=SkillUiLogic.StateOf(chosen.Level,level);bool pickNext=chosen.Level==nextUnlock;
		SkillSelectedName=any ? chosen.Label : skill.Perk.Length>0 ? skill.Perk+" with every level" : skill.Name;SkillSelectedState=any ? pickState.ToString() : "";
		Ui.SetText(skillPickName,SkillSelectedName);
		if(any)
		{
			string status=pickState==SkillLevelState.Locked ? SkillUiLogic.Number(skillLogic.XpTo(chosen.Level,xp))+" XP" : "Unlocked";
			Ui.SetText(skillPickSubGlyph,pickState==SkillLevelState.Locked ? OathmereIcons.LockSmall : OathmereIcons.Check);Ui.SetTextColor(skillPickSubGlyph,StateColor(pickState,pickNext));
			Ui.SetText(skillPickSub,$"Level {chosen.Level} / {chosen.Detail}");Ui.SetTextColor(skillPickSub,HudTheme.Muted);
			Ui.SetText(skillPickStatus,status);float statusWidth=Width(skillPickStatus,status);
			Vector4 pill=l.SelectedPill(statusWidth);Rect(skillPickPill,pill);Rect(skillPickStatus,pill);Rect(skillPickName,l.SelectedName(statusWidth));Rect(skillPickSub,l.SelectedSub(statusWidth));
			Ui.SetImageColor(skillPickPill,pickState!=SkillLevelState.Locked ? Fade(HudTheme.Accent,.16f) : pickNext ? Fade(LevelUpGlow,.16f) : HudTheme.Inset);
			Ui.SetTextColor(skillPickStatus,pickState!=SkillLevelState.Locked ? HudTheme.Accent : pickNext ? LevelUpGlow : HudTheme.Muted);
		}
		else{Vector4 name=l.SelectedName(-20*l.K);Rect(skillPickName,new(name.X,l.Selected.Y,name.Z,l.Selected.W));}
		skillHudState=presentation;
	}
	private void SetSkillsOpen(bool open)
	{
		CloseStationRecipes();
		CancelInventoryGesture();
		GearOpen=false;
		SkillsOpen=open;JournalOpen=false;SelectedItem="";selectedItemSlot=-1;CloseContext();SetHudActive(tooltipPanel,false);tooltipTitle.SetActive(false);tooltipText.SetActive(false);LayoutItemHud();UpdateItemHud();
	}
	private void SetJournalOpen(bool open)
	{
		SetSkillsOpen(false);JournalOpen=open;UpdateItemHud();
	}
	// The Bag tab, ribbon button and B key toggle the backpack, or bring it back from another tab.
	private void ActivateBagTab()
	{
		if(BackpackCanClose){CloseBackpack();return;}
		SetSkillsOpen(false);if(CompactHud)BackpackOpen=true;else SetBackpackClosed(false);
	}
	private void OpenSkillBand(int band){SkillGuidePage=band;SkillPick=-1;skillGuideOffset=0;}
	private void SelectSkill(int skill){SelectedSkill=SkillUiLogic.Ids[skill];OpenSkillBand(SkillPanelLayout.PageForLevel(skillLogic.Level(skillXp[skill]),SkillPanelLayout.BandLevels));}
	private bool HandleSkillsInput()
	{
		if(SkillUiLogic.ToggleAllowed(Input.IsKeyPressed(Key.K),Ui.IsEditing(nameBox))) {SetSkillsOpen(!SkillsOpen);return true;}
		if(SkillUiLogic.ToggleAllowed(Input.IsKeyPressed(Key.J),Ui.IsEditing(nameBox))) {SetJournalOpen(!JournalOpen);return true;}
		HudLayout layout=HudLayout.Calculate(HudWidth,HudHeight);bool pressed=Input.IsMousePressed(MouseButton.Left);
		if((SkillsOpen || JournalOpen) && (Ui.WasActivated(detailClose) || Ui.WasActivated(skillDetailClose) || Ui.WasActivated(skillListClose) || Ui.WasActivated(journalDetailClose) || Ui.WasActivated(journalListClose))){SetSkillsOpen(false);BackpackOpen=false;return true;}
		if(HandleJournalRowClick(layout))return true;
		if(!CompactFullModal && (Ui.WasActivated(bagToggle) || pressed && Contains(layout.Tab(0),HudPointer))) {ActivateBagTab();return true;}
		if(!CompactFullModal && (Ui.WasActivated(skillsToggle) || pressed && Contains(layout.Tab(1),HudPointer))) {SetSkillsOpen(true);return true;}
		if(!CompactFullModal && (Ui.WasActivated(journalToggle) || pressed && Contains(layout.Tab(2),HudPointer))) {SetJournalOpen(true);return true;}
		if(!CompactOverlay && !ContextOpen && pressed && Contains(TrackerRect(),HudPointer)) {SetJournalOpen(true);return true;}
		if(!ContextOpen && SkillsOpen)
		{
			SkillPanelLayout panels=SkillPanelLayout.Calculate(layout);
			if(Input.ScrollDelta.Y!=0 && panels.Contains(HudPointer)){OpenSkillBand(Math.Clamp(SkillGuidePage-(Input.ScrollDelta.Y>0 ? 1 : -1),0,SkillGuidePages-1));return true;}
			if(!pressed)return false;
			for(int i=0;i<SkillUiLogic.Count;i++) if(Contains(panels.SkillTile(i),HudPointer)) {SelectSkill(i);return true;}
			for(int b=0;b<panels.PageCount;b++) if(Contains(panels.Band(b),HudPointer)) {OpenSkillBand(b);return true;}
			int tile=SkillTileAt(panels,HudPointer);
			if(tile>=0)
			{
				int count=OpenBand().Count,capacity=panels.Guide(count).Capacity;
				if(count>capacity && tile==capacity-1){skillGuideOffset+=capacity-1;if(skillGuideOffset>=count)skillGuideOffset=0;}
				else if(skillGuideOffset+tile<count)SkillPick=skillGuideOffset+tile;
				return true;
			}
			if(panels.Spotlight && Contains(panels.Spot,HudPointer))
			{
				int index=Math.Max(0,Array.IndexOf(SkillUiLogic.Ids,SelectedSkill)),goal=skillLogic.Spotlight(skillLogic.Skills[index],skillXp[index]).Level;
				OpenSkillBand(SkillPanelLayout.PageForLevel(goal,SkillPanelLayout.BandLevels));return true;
			}
		}
		return false;
	}
	private void ReadSkillsSnapshot(JsonElement root)
	{
		bool present=root.TryGetProperty("skills",out JsonElement values);
		for(int i=0;i<SkillUiLogic.Count;i++) skillXp[i]=present ? values.GetProperty(SkillUiLogic.Ids[i]).GetInt32() : 0;
		LegacyExperience=present ? Integer(root,"legacyXp") : Experience;
		(WoodcuttingXp,MiningXp,FishingXp,CookingXp,SmithingXp,LeatherworkingXp,FletchingXp,FiremakingXp,CombatXp)=(skillXp[0],skillXp[1],skillXp[2],skillXp[3],skillXp[4],skillXp[5],skillXp[6],skillXp[7],skillXp[8]);
		ReadSkillLevels();
		if(present)foreach(SkillLevelUp gained in skillLogic.Observe(skillXp))QueueLevelUp(gained);
	}
	private void ReadSkillLevels()
	{
		int Level(int skill)=>skillLogic.Level(skillXp[skill]);
		(WoodcuttingLevel,MiningLevel,FishingLevel,CookingLevel,SmithingLevel,LeatherworkingLevel,FletchingLevel,FiremakingLevel,CombatLevel)=(Level(0),Level(1),Level(2),Level(3),Level(4),Level(5),Level(6),Level(7),Level(8));
		TotalLevel=0;for(int i=0;i<skillXp.Length;i++)TotalLevel+=Level(i);
	}
	private void ResetSkills()
	{
		skillLogic.Reset();Array.Clear(skillXp);WoodcuttingXp=MiningXp=FishingXp=CookingXp=SmithingXp=LeatherworkingXp=FletchingXp=FiremakingXp=CombatXp=LegacyExperience=0;ReadSkillLevels();ClearLevelUps();
	}
	private void AddSpecialtyActions(int target,List<MenuAction> actions)
	{
		foreach(SpecialtyRecipe recipe in specialtyRecipes) if(recipe.Target==target)
		{
			List<string> materials=new();foreach(var input in recipe.Inputs){inventory.TryGetValue(input.Key,out int owned);materials.Add(ItemIcon(input.Key)+" "+owned+"/"+input.Value);}
			int index=Array.IndexOf(SkillUiLogic.Ids,recipe.Skill);bool unlocked=index>=0 && skillLogic.Level(skillXp[index])>=recipe.Level && AdventureStage>=recipe.Stage;
			string hint=(unlocked ? "Requires " : "Locked: ")+SkillUiLogic.SkillName(recipe.Skill)+" "+recipe.Level+(recipe.Stage>0 ? " / Village protector" : "")+"\n"+string.Join(" / ",materials);
			actions.Add(new(ItemText(recipe.Name)+" / "+SkillUiLogic.SkillName(recipe.Skill)+" "+recipe.Level,"work",recipe.Id,target,Hint:hint));
		}
	}
	private void SendWorkCommand(int target,string recipe,int count=1)
	{
		if(!Connected || connection==null) return;
		CommandSequence=++sequence;if(!connection.Send(SkillUiLogic.WorkPacket(sequence,target,recipe,count))) LoseConnection("Send failed: "+connection.LastError);
		else CancelConversationFacing();
	}
}
