using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	public int WoodcuttingXp,MiningXp,SmithingXp,CombatXp,WoodcuttingLevel=1,MiningLevel=1,SmithingLevel=1,CombatLevel=1,TotalLevel=4,LegacyExperience;
	public bool SkillsOpen;
	public bool JournalOpen;
	public float JournalToggleX,JournalToggleY,ObjectiveX,ObjectiveY;
	public string SelectedSkill="woodcutting",SkillDetails="",LevelUpFeedback="";
	public float SkillsToggleX,SkillsToggleY,BagToggleX,BagToggleY;
	public int SkillGuidePage,SkillGuidePages;
	public string SkillGuideText="";
	public float SkillGuidePreviousX,SkillGuidePreviousY,SkillGuideNextX,SkillGuideNextY;
	private readonly SkillUiLogic skillLogic=new();
	private readonly int[] skillXp=new int[4];
	private readonly Entity[] skillRows=new Entity[4],skillBars=new Entity[4],skillTracks=new Entity[4];
	private readonly Entity[] skillCards=new Entity[4],skillIcons=new Entity[4],skillNames=new Entity[4],skillGuideRows=new Entity[4];
	private Entity skillGuidePrevious,skillGuideNext,skillGuidePageText;
	private static readonly string[] SkillIcons={"bronze_axe","bronze_pickaxe","copper_bar","copper_sword"};
	private Entity skillsToggle,bagToggle,journalToggle,journalBodyText,skillDetailText,levelUpText;
	private readonly VillageNotice levelUpNotice=new();
	private readonly List<SpecialtyRecipe> specialtyRecipes=new();
	private sealed class SpecialtyRecipe {public string Id="",Name="",Skill="";public int Target,Level,Stage;}
	private void ReadSkillsWorld(JsonElement root)
	{
		skillLogic.ReadWorld(root);specialtyRecipes.Clear();
		if(root.TryGetProperty("recipes",out JsonElement recipes)) foreach(JsonElement recipe in recipes.EnumerateArray())
		{
			if(!recipe.TryGetProperty("requiredSkill",out _)) continue;
			specialtyRecipes.Add(new(){Id=Text(recipe,"id"),Name=Text(recipe,"name"),Skill=Text(recipe,"requiredSkill"),Target=Integer(recipe,"target"),Level=Integer(recipe,"requiredLevel"),Stage=Integer(recipe,"requiredAdventureStage")});
		}
	}
	private void BuildSkillsHud()
	{
		bagToggle=Button("Bag",Vector2.Zero,0,0,70,22);skillsToggle=Button("Skills",Vector2.Zero,0,0,90,22);journalToggle=Button("Journal",Vector2.Zero,0,0,90,22);
		for(int i=0;i<4;i++)
		{
			skillCards[i]=FramedPanel(Vector2.Zero,0,0,1,1);skillIcons[i]=ItemImage(canvas);
			skillTracks[i]=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(skillTracks[i],HudTheme.Inset);
			skillBars[i]=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(skillBars[i],HudTheme.Health);
			skillRows[i]=TextElement(Vector2.Zero,0,0,1,1,"",12,Cream);
			skillNames[i]=TextElement(Vector2.Zero,0,0,1,1,"",9,Cream);
			skillGuideRows[i]=TextElement(Vector2.Zero,0,0,1,1,"",11,Cream);
		}
		skillGuidePrevious=Button("<",Vector2.Zero,0,0,24,20);skillGuideNext=Button(">",Vector2.Zero,0,0,24,20);skillGuidePageText=TextElement(Vector2.Zero,0,0,1,1,"",10,Gold);
		skillDetailText=TextElement(Vector2.Zero,0,0,1,1,"",11,Cream);
		journalBodyText=TextElement(Vector2.Zero,0,0,1,1,"",12,Cream);
		levelUpPanel=FramedPanel(Vector2.Zero,0,0,1,1);
		levelUpText=TextElement(Vector2.Zero,0,0,1,1,"",13,Gold);
	}
	private Vector4 SkillRowRect(int index)=>SkillPanelLayout.Calculate(HudLayout.Calculate(HudWidth,HudHeight)).Tile(index);
	private void LayoutSkillsHud()
	{
		HudLayout layout=HudLayout.Calculate(HudWidth,HudHeight);Vector4 panel=layout.Sidebar;
		void Rect(Entity entity,Vector4 r)=>Place(entity,Vector2.Zero,r.X,r.Y,r.Z,r.W);
		Vector4 bag=layout.Tab(0),skills=layout.Tab(1),journal=layout.Tab(2);Rect(bagToggle,bag);Rect(skillsToggle,skills);Rect(journalToggle,journal);
		BagToggleX=bag.X+bag.Z/2;BagToggleY=bag.Y+bag.W/2;SkillsToggleX=skills.X+skills.Z/2;SkillsToggleY=skills.Y+skills.W/2;JournalToggleX=journal.X+journal.Z/2;JournalToggleY=journal.Y+journal.W/2;
		SkillPanelLayout skillLayout=SkillPanelLayout.Calculate(layout);
		for(int i=0;i<4;i++)
		{
			Vector4 rect=skillLayout.Tile(i);Rect(skillCards[i],rect);float icon=layout.Small ? 20 : 28;
			Place(skillIcons[i],Vector2.Zero,rect.X+4,rect.Y+(layout.Small ? 3 : 4),icon,icon);Place(skillRows[i],Vector2.Zero,rect.X+icon+8,rect.Y+4,rect.Z-icon-12,20);Ui.SetFontSize(skillRows[i],layout.Small ? 13 : 16);
			Place(skillNames[i],Vector2.Zero,rect.X+4,rect.Y+rect.W-15,rect.Z-8,14);Ui.SetFontSize(skillNames[i],layout.Small ? 9 : 10);
			Place(skillTracks[i],Vector2.Zero,rect.X+4,rect.Y+rect.W-1,rect.Z-8,1);Place(skillBars[i],Vector2.Zero,rect.X+4,rect.Y+rect.W-1,(rect.Z-8)*skillLogic.Progress(skillXp[i]),1);
			Rect(skillGuideRows[i],skillLayout.Guide(i));Ui.SetFontSize(skillGuideRows[i],layout.Small ? 9 : 11);
		}
		Rect(skillDetailText,skillLayout.Summary);Ui.SetFontSize(skillDetailText,layout.Small ? 9 : 11);Rect(journalBodyText,layout.Content);Ui.SetFontSize(journalBodyText,layout.Small ? 10 : 12);
		Rect(skillGuidePrevious,skillLayout.Previous);Rect(skillGuideNext,skillLayout.Next);Rect(skillGuidePageText,skillLayout.PageLabel);Ui.SetFontSize(skillGuidePageText,layout.Small ? 9 : 10);
		SkillGuidePreviousX=skillLayout.Previous.X+skillLayout.Previous.Z/2;SkillGuidePreviousY=skillLayout.Previous.Y+skillLayout.Previous.W/2;SkillGuideNextX=skillLayout.Next.X+skillLayout.Next.Z/2;SkillGuideNextY=skillLayout.Next.Y+skillLayout.Next.W/2;
	}
	private void UpdateSkillsHud()
	{
		if(!itemHudReady) return;
		LayoutSkillsHud();
		SkillPanelLayout layout=SkillPanelLayout.Calculate(HudLayout.Calculate(HudWidth,HudHeight));
		for(int i=0;i<4;i++)
		{
			SetHudActive(skillCards[i],SkillsOpen);SetIcon(skillIcons[i],SkillIcons[i]);skillIcons[i].SetActive(SkillsOpen);skillRows[i].SetActive(SkillsOpen);skillNames[i].SetActive(SkillsOpen);skillBars[i].SetActive(SkillsOpen);skillTracks[i].SetActive(SkillsOpen);
			Ui.SetText(skillRows[i],skillLogic.Level(skillXp[i]).ToString());Ui.SetText(skillNames[i],skillLogic.Skills[i].Name);StyleTab(skillCards[i],SelectedSkill==SkillUiLogic.Ids[i]);
		}
		skillDetailText.SetActive(SkillsOpen);int selected=Math.Max(0,Array.IndexOf(SkillUiLogic.Ids,SelectedSkill));SkillDetails=skillLogic.Detail(selected,skillXp[selected]);int level=skillLogic.Level(skillXp[selected]);
		Ui.SetText(skillDetailText,skillLogic.Skills[selected].Name+$" / {skillXp[selected]} XP\n"+(level==20 ? "Maxed / All levels unlocked" : $"{skillLogic.Thresholds[level]-skillXp[selected]} XP to level {level+1}"));
		SkillGuidePages=layout.PageCount;SkillGuidePage=Math.Clamp(SkillGuidePage,0,SkillGuidePages-1);List<string> guide=new();
		for(int i=0;i<4;i++)
		{
			int guideLevel=SkillGuidePage*layout.GuideRows+i+1;bool visible=i<layout.GuideRows && guideLevel<=20;skillGuideRows[i].SetActive(SkillsOpen && visible);if(!visible) continue;
			string copy=SkillPanelLayout.UnlockText(skillLogic.Skills[selected],guideLevel);guide.Add(copy);Ui.SetText(skillGuideRows[i],copy);Ui.SetTextColor(skillGuideRows[i],guideLevel==level ? Gold : guideLevel<level ? Cream : HudTheme.Muted);
		}
		SkillGuideText=string.Join("\n",guide);Ui.SetText(skillGuidePageText,$"Levels {SkillGuidePage*layout.GuideRows+1}-{Math.Min(20,(SkillGuidePage+1)*layout.GuideRows)} / 20");skillGuidePageText.SetActive(SkillsOpen);SetHudActive(skillGuidePrevious,SkillsOpen);SetHudActive(skillGuideNext,SkillsOpen);
		journalBodyText.SetActive(JournalOpen);Ui.SetText(journalBodyText,"JOURNAL\n\n"+JournalObjective);
		StyleTab(bagToggle,!SkillsOpen && !JournalOpen);StyleTab(skillsToggle,SkillsOpen);StyleTab(journalToggle,JournalOpen);
		LevelUpFeedback=levelUpNotice.TextFor("");levelUpText.SetActive(false);SetHudActive(levelUpPanel,false);
	}
	private void SetSkillsOpen(bool open)
	{
		CancelInventoryGesture();
		SkillsOpen=open;JournalOpen=false;SelectedItem="";selectedItemSlot=-1;CloseContext();SetHudActive(tooltipPanel,false);tooltipText.SetActive(false);LayoutItemHud();UpdateItemHud();
	}
	private void SetJournalOpen(bool open)
	{
		SetSkillsOpen(false);JournalOpen=open;UpdateItemHud();
	}
	private bool HandleSkillsInput()
	{
		if(SkillUiLogic.ToggleAllowed(Input.IsKeyPressed(Key.K),Ui.IsEditing(nameBox))) {SetSkillsOpen(!SkillsOpen);return true;}
		if(SkillUiLogic.ToggleAllowed(Input.IsKeyPressed(Key.J),Ui.IsEditing(nameBox))) {SetJournalOpen(!JournalOpen);return true;}
		HudLayout layout=HudLayout.Calculate(HudWidth,HudHeight);bool pressed=Input.IsMousePressed(MouseButton.Left);
		if(Ui.WasActivated(bagToggle) || pressed && Contains(layout.Tab(0),Input.MousePosition)) {SetSkillsOpen(false);return true;}
		if(Ui.WasActivated(skillsToggle) || pressed && Contains(layout.Tab(1),Input.MousePosition)) {SetSkillsOpen(true);return true;}
		if(Ui.WasActivated(journalToggle) || pressed && Contains(layout.Tab(2),Input.MousePosition)) {SetJournalOpen(true);return true;}
		if(!ContextOpen && pressed && Contains(layout.Objective,Input.MousePosition)) {SetJournalOpen(true);return true;}
		if(!ContextOpen && SkillsOpen)
		{
			if(Ui.WasActivated(skillGuidePrevious)) {SkillGuidePage=Math.Max(0,SkillGuidePage-1);return true;}
			if(Ui.WasActivated(skillGuideNext)) {SkillGuidePage=Math.Min(SkillGuidePages-1,SkillGuidePage+1);return true;}
			if(Input.IsMousePressed(MouseButton.Left)) for(int i=0;i<4;i++) if(Contains(SkillRowRect(i),Input.MousePosition)) {SelectedSkill=SkillUiLogic.Ids[i];SkillGuidePage=0;return true;}
		}
		return false;
	}
	private void ReadSkillsSnapshot(JsonElement root)
	{
		bool present=root.TryGetProperty("skills",out JsonElement values);
		for(int i=0;i<4;i++) skillXp[i]=present ? values.GetProperty(SkillUiLogic.Ids[i]).GetInt32() : 0;
		LegacyExperience=present ? Integer(root,"legacyXp") : Experience;
		WoodcuttingXp=skillXp[0];MiningXp=skillXp[1];SmithingXp=skillXp[2];CombatXp=skillXp[3];
		WoodcuttingLevel=skillLogic.Level(skillXp[0]);MiningLevel=skillLogic.Level(skillXp[1]);SmithingLevel=skillLogic.Level(skillXp[2]);CombatLevel=skillLogic.Level(skillXp[3]);TotalLevel=WoodcuttingLevel+MiningLevel+SmithingLevel+CombatLevel;
		if(present) {string notice=skillLogic.Observe(skillXp);if(notice.Length>0) levelUpNotice.Show("Level up! "+notice);}
	}
	private void ResetSkills()
	{
		skillLogic.Reset();Array.Clear(skillXp);WoodcuttingXp=MiningXp=SmithingXp=CombatXp=LegacyExperience=0;WoodcuttingLevel=MiningLevel=SmithingLevel=CombatLevel=1;TotalLevel=4;levelUpNotice.Clear();LevelUpFeedback="";
	}
	private void AddSpecialtyActions(int target,List<MenuAction> actions)
	{
		foreach(SpecialtyRecipe recipe in specialtyRecipes) if(recipe.Target==target) actions.Add(new(recipe.Name+" / Smithing "+recipe.Level+(recipe.Stage>0 ? " + protector" : ""),"work",recipe.Id,target));
	}
	private void SendWorkCommand(int target,string recipe)
	{
		if(!Connected || connection==null) return;
		CommandSequence=++sequence;if(!connection.Send(SkillUiLogic.WorkPacket(sequence,target,recipe))) LoseConnection("Send failed: "+connection.LastError);
		else CancelConversationFacing();
	}
}
