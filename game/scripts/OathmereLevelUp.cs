using System;
using System.Collections.Generic;
using System.Numerics;
using AetherCore;

// The level-up moment: a banner with the painted skill, its new level and pictures of everything it opened,
// embers rising around the traveller, and a line in chat that stays after both have gone.
public sealed partial class OathmereClient
{
	private const int LevelUpTiles=5;
	public string LevelUpTitle="",LevelUpUnlocks="";
	private readonly Queue<SkillLevelUp> levelUps=new();
	private SkillLevelUp? levelUp;
	private float levelUpAge,levelUpEffectAge=float.PositiveInfinity;
	private Entity levelUpCanvas,levelUpBand,levelUpHalo,levelUpDisc,levelUpPicture,levelUpHeading,levelUpName,levelUpPerk,levelUpNext,levelUpEffect;
	private readonly Entity[] levelUpWells=new Entity[LevelUpTiles],levelUpIcons=new Entity[LevelUpTiles],levelUpLabels=new Entity[LevelUpTiles];
	private Vector4 levelUpButton;
	private static readonly Vector4 LevelUpGlow=new(1,.66f,.30f,1);
	private static readonly Vector4 LevelUpInk=new(.035f,.026f,.02f,.62f);
	private void EnsureLevelUpHud()
	{
		if(levelUpCanvas.IsValid)return;
		Entity previous=canvas;canvas=levelUpCanvas=hudWidgets.Own(Ui.CreateCanvas());Ui.SetCanvasSortBias(levelUpCanvas,12);
		try
		{
			levelUpBand=SkillImage(Vector4.One,0);levelUpHalo=SkillImage(Vector4.One,0);Ui.SetImageShape(levelUpHalo,UiImageShape.Circle);
			levelUpDisc=SkillImage(Vector4.One,0);Ui.SetImageShape(levelUpDisc,UiImageShape.Circle);Ui.SetImageGradient(levelUpDisc,UiGradient.Radial,RingCentre,RingEdge);
			levelUpPicture=SkillPicture();
			levelUpHeading=SkillText(14,LevelUpGlow,UiHAlign.Center,HudTheme.HeadingFont);Ui.SetText(levelUpHeading,"LEVEL UP");
			levelUpName=SkillText(36,HudTheme.TextBright,UiHAlign.Center,HudTheme.HeadingFont);
			levelUpPerk=SkillText(16,HudTheme.Text,UiHAlign.Center);levelUpNext=SkillText(14,HudTheme.Muted,UiHAlign.Center);
			for(int i=0;i<LevelUpTiles;i++)
			{
				levelUpWells[i]=SkillImage(Vector4.One,3);levelUpIcons[i]=SkillPicture();levelUpLabels[i]=SkillText(13,HudTheme.TextBright,UiHAlign.Center);Ui.SetClip(levelUpLabels[i],true);
			}
		}
		finally{canvas=previous;}
	}
	private void QueueLevelUp(SkillLevelUp gained)
	{
		levelUps.Enqueue(gained);
		social.AddSystem(SkillUiLogic.LevelUpText(skillLogic.Skills[gained.Skill].Name,gained));
	}
	private void ClearLevelUps()
	{
		levelUps.Clear();levelUp=null;LevelUpTitle=LevelUpUnlocks="";levelUpButton=default;
		if(levelUpCanvas.IsValid)levelUpCanvas.SetActive(false);
		if(levelUpEffect.IsValid)levelUpEffect.SetActive(false);
		levelUpEffectAge=float.PositiveInfinity;
	}
	private float LevelUpSeconds(SkillLevelUp shown)=>levelUps.Count>0 ? 3.2f : shown.Unlocks.Count>0 ? 7 : 5;
	// Boards that fill the middle of the screen hold the moment back until they close.
	private bool LevelUpWaits=>SkillsOpen || JournalOpen || RecipeOpen || DialogueOpen || SessionOpen || MapExpanded || AppearanceOpen || GearOpen || SuppliesOpen || ContextOpen;
	private void UpdateLevelUp(float deltaTime)
	{
		UpdateLevelUpEffect(deltaTime);
		if(levelUp==null)
		{
			if(levelUps.Count==0 || LevelUpWaits || UiHidden)return;
			levelUp=levelUps.Dequeue();levelUpAge=0;SelectSkill(levelUp.Skill);BeginLevelUpEffect();
			EnsureLevelUpHud();FillLevelUp(levelUp);
		}
		if(!LevelUpWaits)levelUpAge+=MathF.Min(deltaTime,.1f);
		if(levelUpAge>=LevelUpSeconds(levelUp)){levelUp=null;levelUpButton=default;LevelUpTitle=LevelUpUnlocks="";levelUpCanvas.SetActive(false);return;}
		bool shown=!LevelUpWaits && !UiHidden;levelUpCanvas.SetActive(shown);
		if(shown)LayoutLevelUp(levelUp);else levelUpButton=default;
	}
	private void FillLevelUp(SkillLevelUp gained)
	{
		SkillDefinition skill=skillLogic.Skills[gained.Skill];LevelUpTitle=skill.Name+" "+gained.Level;
		SetSkillPicture(levelUpPicture,gained.Skill);Ui.SetText(levelUpName,LevelUpTitle);
		Ui.SetText(levelUpPerk,gained.Unlocks.Count>0 ? "You can now use" : skill.Perk);
		if(gained.Unlocks.Count>0 && gained.Skill is not (SkillUiLogic.Combat))Ui.SetText(levelUpPerk,gained.Skill<=SkillUiLogic.Fishing ? "You can now gather" : "You can now make");
		if(gained.Skill==SkillUiLogic.Firemaking && gained.Unlocks.Count>0)Ui.SetText(levelUpPerk,"You can now");
		Ui.SetText(levelUpNext,gained.Level==SkillUiLogic.MaxLevel ? "Mastered" : gained.Next.Level>0 ? $"Next: {gained.Next.Label} at level {gained.Next.Level}" : "");
		int shown=Math.Min(gained.Unlocks.Count,LevelUpTiles);List<string> names=new();
		for(int i=0;i<shown;i++)
		{
			SkillUnlock unlock=gained.Unlocks[i];bool rest=i==LevelUpTiles-1 && gained.Unlocks.Count>LevelUpTiles;
			if(itemCatalog.TryGetValue(unlock.Item,out ItemInfo? info))iconTextures.Assign(levelUpIcons[i],info.Icon,Ui.SetImageTexture);else SetSkillPicture(levelUpIcons[i],gained.Skill);
			Ui.SetText(levelUpLabels[i],rest ? $"and {gained.Unlocks.Count-i} more" : unlock.Label);names.Add(unlock.Label);
		}
		LevelUpUnlocks=string.Join(" / ",names);
	}
	private void LayoutLevelUp(SkillLevelUp gained)
	{
		ConfigureHudCanvas(levelUpCanvas);
		float age=levelUpAge,s=Math.Clamp(HudHeight/720,.55f,1.1f),centre=HudWidth/2;
		float alpha=Math.Clamp(age/.22f,0,1)*Math.Clamp((LevelUpSeconds(gained)-age)/.55f,0,1);
		// The medallion drops in past its size and settles
		float pop=1-MathF.Exp(-7*age)*MathF.Cos(12*age);
		HudLayout hud=HudLayout.Calculate(HudWidth,HudHeight);float top=MathF.Max(hud.CombatTarget.Y+hud.CombatTarget.W+6,hud.Compact || hud.Tiny ? 0 : HudHeight*.085f);
		int tiles=Math.Min(gained.Unlocks.Count,Math.Min(LevelUpTiles,Math.Max(1,(int)((HudWidth-24)/(122*s)))));
		float medal=92*s,text=top+medal+4*s,row=text+82*s,next=tiles>0 ? row+76*s : text+82*s,end=next+22*s;
		void Rect(Entity e,Vector4 r)=>Place(e,Vector2.Zero,r.X,r.Y,r.Z,r.W);
		void Circle(Entity e,float size){float d=size*pop;Rect(e,new(centre-d/2,top+medal/2-d/2,d,d));}
		void Write(Entity e,float y,float height,float size,Vector4 color){Rect(e,new(8,y,HudWidth-16,height));Ui.SetFontSize(e,MathF.Max(11,size*s));Ui.SetTextColor(e,Fade(color,alpha));}
		// A soft shadow behind the words, so nothing has an edge
		float width=MathF.Min(HudWidth,760*s),spill=70*s;Rect(levelUpBand,new(centre-width/2,top-spill*.4f,width,end-top+spill*1.4f));
		Ui.SetImageGradient(levelUpBand,UiGradient.Radial,Fade(LevelUpInk,LevelUpInk.W*alpha),Fade(LevelUpInk,.44f*alpha),Fade(LevelUpInk,0),.55f);
		Circle(levelUpHalo,medal*(1.9f+.06f*MathF.Sin(age*3)));Ui.SetImageGradient(levelUpHalo,UiGradient.Radial,Fade(LevelUpGlow,.5f*alpha),Fade(HudTheme.Accent,0));
		Circle(levelUpDisc,medal);Ui.SetImageColor(levelUpDisc,new(1,1,1,alpha));Ui.SetImageStroke(levelUpDisc,3*s,Fade(LevelUpGlow,alpha));
		Circle(levelUpPicture,medal*.84f);Ui.SetImageColor(levelUpPicture,new(1,1,1,alpha));
		Track(levelUpHeading,MathF.Max(11,14*s),HudTheme.TitleTracking);Write(levelUpHeading,text,20*s,14,LevelUpGlow);
		Write(levelUpName,text+17*s,44*s,34,HudTheme.TextBright);Write(levelUpPerk,text+58*s,20*s,15,HudTheme.Text);Write(levelUpNext,next,22*s,14,HudTheme.Muted);
		float pitch=122*s,well=50*s,left=centre-(tiles*pitch)/2;
		for(int i=0;i<LevelUpTiles;i++)
		{
			bool on=i<tiles;levelUpWells[i].SetActive(on);levelUpIcons[i].SetActive(on);levelUpLabels[i].SetActive(on);if(!on)continue;
			// The pictures arrive one after another
			float shown=alpha*Math.Clamp((age-.35f-i*.12f)/.2f,0,1),rise=(1-shown)*10*s;Vector4 tile=new(left+i*pitch+(pitch-well)/2,row+rise,well,well);
			Rect(levelUpWells[i],tile);Ui.SetImageGradient(levelUpWells[i],UiGradient.Radial,Fade(LevelUpGlow,.3f*shown),Fade(SkillTileBottom,shown));Ui.SetImageStroke(levelUpWells[i],1,Fade(LevelUpGlow,.7f*shown));
			Rect(levelUpIcons[i],SkillPanelLayout.TilePicture(tile));Ui.SetImageColor(levelUpIcons[i],new(1,1,1,shown));
			Rect(levelUpLabels[i],new(left+i*pitch+2,row+well+5*s,pitch-4,20*s));Ui.SetFontSize(levelUpLabels[i],MathF.Max(11,13*s));Ui.SetTextColor(levelUpLabels[i],Fade(HudTheme.TextBright,shown));
		}
		levelUpButton=new(centre-medal/2,top,medal,medal);
	}
	// The medallion opens that skill's guide; everything else on the banner lets clicks through to the world.
	private bool HandleLevelUpInput()
	{
		if(levelUp==null || !Input.IsMousePressed(MouseButton.Left) || !Contains(levelUpButton,HudPointer))return false;
		SetSkillsOpen(true);return true;
	}
	private bool PointerOnLevelUp()=>levelUp!=null && Contains(levelUpButton,HudPointer);
	private void BeginLevelUpEffect()
	{
		if(!actors.TryGetValue(PlayerId,out Actor? player))return;
		// The prefab runs its own burst and stream once, so every level gets a fresh one
		if(levelUpEffect.IsValid)levelUpEffect.Destroy();
		levelUpEffect=Scene.Instantiate("LevelUp");if(!levelUpEffect.IsValid)return;
		levelUpEffect.Position=player.Entity.Position;levelUpEffectAge=0;
	}
	private void UpdateLevelUpEffect(float deltaTime)
	{
		if(levelUpEffectAge>=4.2f || !levelUpEffect.IsValid)return;
		levelUpEffectAge+=deltaTime;
		if(levelUpEffectAge>=4.2f || !actors.TryGetValue(PlayerId,out Actor? player)){levelUpEffect.SetActive(false);levelUpEffectAge=float.PositiveInfinity;return;}
		levelUpEffect.Position=player.Entity.Position;
	}
}
