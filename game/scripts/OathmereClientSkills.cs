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
	private (bool Open,bool Journal,int Width,int Height,string Skill,int Page,int Wood,int Ore,int Smith,int Combat)? skillHudState;
	private readonly Entity[] skillRows=new Entity[4],skillBars=new Entity[4],skillTracks=new Entity[4];
	private readonly Entity[] skillCards=new Entity[4],skillIcons=new Entity[4],skillNames=new Entity[4],skillGuideRows=new Entity[4],skillGuideRules=new Entity[4];
	private Entity skillGuidePrevious,skillGuideNext,skillGuidePageText,skillHeadingText;
	private static readonly string[] SkillIcons={"bronze_axe","bronze_pickaxe","copper_bar","copper_sword"};
	private Entity skillsToggle,bagToggle,journalToggle,journalBodyText,skillDetailText,levelUpText;
	private readonly VillageNotice levelUpNotice=new();
	private readonly List<SpecialtyRecipe> specialtyRecipes=new();
	private sealed class SpecialtyRecipe {public string Id="",Name="",Skill="";public int Target,Level,Stage;public readonly Dictionary<string,int> Inputs=new();}
	private void ReadSkillsWorld(JsonElement root)
	{
		skillHudState=null;
		skillLogic.ReadWorld(root);specialtyRecipes.Clear();
		if(root.TryGetProperty("recipes",out JsonElement recipes)) foreach(JsonElement recipe in recipes.EnumerateArray())
		{
			if(!recipe.TryGetProperty("requiredSkill",out _)) continue;
			SpecialtyRecipe entry=new(){Id=Text(recipe,"id"),Name=Text(recipe,"name"),Skill=Text(recipe,"requiredSkill"),Target=Integer(recipe,"target"),Level=Integer(recipe,"requiredLevel"),Stage=Integer(recipe,"requiredAdventureStage")};
			if(recipe.TryGetProperty("inputs",out JsonElement inputs))foreach(JsonProperty input in inputs.EnumerateObject())entry.Inputs[input.Name]=input.Value.GetInt32();
			specialtyRecipes.Add(entry);
		}
	}
	private void BuildSkillsHud()
	{
		skillHudState=null;
		bagToggle=Button("Bag",Vector2.Zero,0,0,70,22);skillsToggle=Button("Skills",Vector2.Zero,0,0,90,22);journalToggle=Button("Journal",Vector2.Zero,0,0,90,22);
		for(int i=0;i<4;i++)
		{
			skillCards[i]=FramedPanel(Vector2.Zero,0,0,1,1);skillIcons[i]=ItemImage(canvas);
			skillTracks[i]=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(skillTracks[i],HudTheme.Inset);
			skillBars[i]=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(skillBars[i],HudTheme.Health);
			skillRows[i]=TextElement(Vector2.Zero,0,0,1,1,"",14,Gold);
			skillNames[i]=TextElement(Vector2.Zero,0,0,1,1,"",13,Cream);
			skillGuideRows[i]=TextElement(Vector2.Zero,0,0,1,1,"",13,Cream);
			Ui.SetClip(skillGuideRows[i],true);skillGuideRules[i]=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(skillGuideRules[i],HudTheme.Trim);
		}
		skillGuidePrevious=Button("<",Vector2.Zero,0,0,24,20);skillGuideNext=Button(">",Vector2.Zero,0,0,24,20);skillGuidePageText=TextElement(Vector2.Zero,0,0,1,1,"",10,Gold);
		skillHeadingText=TextElement(Vector2.Zero,0,0,1,1,"",20,Gold);Ui.SetFont(skillHeadingText,"Cinzel");
		skillDetailText=TextElement(Vector2.Zero,0,0,1,1,"",14,Cream);
		journalBodyText=TextElement(Vector2.Zero,0,0,1,1,"",12,Cream);
		levelUpPanel=FramedPanel(Vector2.Zero,0,0,1,1);
		levelUpText=TextElement(Vector2.Zero,0,0,1,1,"",13,Gold);
		BuildJourneyHud();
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
			Vector4 rect=skillLayout.Tile(i);Rect(skillCards[i],rect);float icon=layout.Compact ? 14 : 24;
			Place(skillIcons[i],Vector2.Zero,rect.X+4,rect.Y+3,icon,icon);Place(skillRows[i],Vector2.Zero,rect.X+icon+8,rect.Y+2,rect.Z-icon-12,layout.Compact ? 14 : 23);Ui.SetFontSize(skillRows[i],layout.Compact ? 11 : 16);
			Place(skillNames[i],Vector2.Zero,rect.X+4,rect.Y+(layout.Compact ? 17 : 29),rect.Z-8,layout.Compact ? 13 : 18);Ui.SetFontSize(skillNames[i],layout.Compact ? 11 : 13);Ui.SetTextWrap(skillNames[i],false);
			Place(skillTracks[i],Vector2.Zero,rect.X+4,rect.Y+rect.W-3,rect.Z-8,3);Place(skillBars[i],Vector2.Zero,rect.X+4,rect.Y+rect.W-3,(rect.Z-8)*skillLogic.Progress(skillXp[i]),3);
			Vector4 guide=skillLayout.Guide(i);Rect(skillGuideRows[i],new(guide.X,guide.Y+3,guide.Z,guide.W-7));Ui.SetFontSize(skillGuideRows[i],layout.Compact ? 11 : 13);
			Place(skillGuideRules[i],Vector2.Zero,guide.X,guide.Y+guide.W-2,guide.Z,1);
		}
		Rect(skillHeadingText,skillLayout.Heading);Ui.SetFontSize(skillHeadingText,layout.Compact ? 15 : 20);
		Rect(skillDetailText,skillLayout.Summary);Ui.SetFontSize(skillDetailText,layout.Compact ? 11 : 14);
		Rect(skillGuidePrevious,skillLayout.Previous);Rect(skillGuideNext,skillLayout.Next);Rect(skillGuidePageText,skillLayout.PageLabel);Ui.SetFontSize(skillGuidePageText,layout.Compact ? 11 : 13);Ui.SetTextAlign(skillGuidePageText,UiHAlign.Center,UiVAlign.Middle);
		SkillGuidePreviousX=skillLayout.Previous.X+skillLayout.Previous.Z/2;SkillGuidePreviousY=skillLayout.Previous.Y+skillLayout.Previous.W/2;SkillGuideNextX=skillLayout.Next.X+skillLayout.Next.Z/2;SkillGuideNextY=skillLayout.Next.Y+skillLayout.Next.W/2;
	}
	private void UpdateSkillsHud()
	{
		if(!itemHudReady) return;
		// Hover, transient notices and journal input remain responsive every frame.
		StyleTab(bagToggle,!SkillsOpen && !JournalOpen);StyleTab(skillsToggle,SkillsOpen);StyleTab(journalToggle,JournalOpen);
		if(SkillsOpen)for(int i=0;i<4;i++)StyleTab(skillCards[i],SelectedSkill==SkillUiLogic.Ids[i]);
		LevelUpFeedback=levelUpNotice.TextFor("");levelUpText.SetActive(false);SetHudActive(levelUpPanel,false);
		UpdateJourneyHud();
		var presentation=(SkillsOpen,JournalOpen,HudWidth,HudHeight,SelectedSkill,SkillGuidePage,skillXp[0],skillXp[1],skillXp[2],skillXp[3]);
		if(skillHudState==presentation)return;
		LayoutSkillsHud();
		SkillPanelLayout layout=SkillPanelLayout.Calculate(HudLayout.Calculate(HudWidth,HudHeight));
		for(int i=0;i<4;i++)
		{
			SetHudActive(skillCards[i],SkillsOpen);SetIcon(skillIcons[i],SkillIcons[i]);skillIcons[i].SetActive(SkillsOpen);skillRows[i].SetActive(SkillsOpen);skillNames[i].SetActive(SkillsOpen);skillBars[i].SetActive(SkillsOpen);skillTracks[i].SetActive(SkillsOpen);
			Ui.SetText(skillRows[i],"Level "+skillLogic.Level(skillXp[i]));Ui.SetText(skillNames[i],skillLogic.Skills[i].Name);
		}
		skillDetailText.SetActive(SkillsOpen);int selected=Math.Max(0,Array.IndexOf(SkillUiLogic.Ids,SelectedSkill));SkillDetails=skillLogic.Detail(selected,skillXp[selected]);int level=skillLogic.Level(skillXp[selected]);
		skillHeadingText.SetActive(SkillsOpen);Ui.SetText(skillHeadingText,skillLogic.Skills[selected].Name);
		string nextBenefit=SkillPanelLayout.NextBenefit(skillLogic.Skills[selected],level);
		Ui.SetText(skillDetailText,(HudLayout.Calculate(HudWidth,HudHeight).Compact ? "" : $"{skillXp[selected]} XP / "+(level==20 ? "Level 20 mastered" : $"{skillLogic.Thresholds[level]-skillXp[selected]} to L{level+1}")+"\n")+nextBenefit);
		SkillGuidePages=layout.PageCount;SkillGuidePage=Math.Clamp(SkillGuidePage,0,SkillGuidePages-1);List<string> guide=new();
		for(int i=0;i<4;i++)
		{
			int guideLevel=SkillGuidePage*layout.GuideRows+i+1;bool visible=i<layout.GuideRows && guideLevel<=20;skillGuideRows[i].SetActive(SkillsOpen && visible);skillGuideRules[i].SetActive(SkillsOpen && visible);if(!visible) continue;
			string copy=SkillPanelLayout.UnlockText(skillLogic.Skills[selected],guideLevel);guide.Add(copy);string state=guideLevel==level ? "Current" : guideLevel<level ? "Unlocked" : "Locked";
			Ui.SetText(skillGuideRows[i],"L"+guideLevel+"  "+state+"\n"+copy[(copy.IndexOf("  ",StringComparison.Ordinal)+2)..]);Ui.SetTextColor(skillGuideRows[i],guideLevel==level ? Gold : guideLevel<level ? Cream : HudTheme.Muted);
		}
		SkillGuideText=string.Join("\n",guide);Ui.SetText(skillGuidePageText,$"Levels {SkillGuidePage*layout.GuideRows+1}-{Math.Min(20,(SkillGuidePage+1)*layout.GuideRows)} / 20");skillGuidePageText.SetActive(SkillsOpen);SetHudActive(skillGuidePrevious,SkillsOpen);SetHudActive(skillGuideNext,SkillsOpen);
		skillHudState=(SkillsOpen,JournalOpen,HudWidth,HudHeight,SelectedSkill,SkillGuidePage,skillXp[0],skillXp[1],skillXp[2],skillXp[3]);
	}
	private void SetSkillsOpen(bool open)
	{
		CancelInventoryGesture();
		GearOpen=false;
		SkillsOpen=open;JournalOpen=false;SelectedItem="";selectedItemSlot=-1;CloseContext();SetHudActive(tooltipPanel,false);tooltipTitle.SetActive(false);tooltipText.SetActive(false);LayoutItemHud();UpdateItemHud();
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
			if(Input.ScrollDelta.Y!=0 && Contains(layout.Content,Input.MousePosition)){SkillGuidePage=Math.Clamp(SkillGuidePage-(Input.ScrollDelta.Y>0 ? 1 : -1),0,SkillGuidePages-1);return true;}
			if(Ui.WasActivated(skillGuidePrevious)) {SkillGuidePage=Math.Max(0,SkillGuidePage-1);return true;}
			if(Ui.WasActivated(skillGuideNext)) {SkillGuidePage=Math.Min(SkillGuidePages-1,SkillGuidePage+1);return true;}
			if(Input.IsMousePressed(MouseButton.Left)) for(int i=0;i<4;i++) if(Contains(SkillRowRect(i),Input.MousePosition)) {SelectedSkill=SkillUiLogic.Ids[i];SkillGuidePage=SkillPanelLayout.PageForLevel(skillLogic.Level(skillXp[i]),SkillPanelLayout.Calculate(layout).GuideRows);return true;}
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
		foreach(SpecialtyRecipe recipe in specialtyRecipes) if(recipe.Target==target)
		{
			List<string> materials=new();foreach(var input in recipe.Inputs){inventory.TryGetValue(input.Key,out int owned);materials.Add(ItemName(input.Key)+" "+owned+"/"+input.Value);}
			int index=Array.IndexOf(SkillUiLogic.Ids,recipe.Skill);bool unlocked=index>=0 && skillLogic.Level(skillXp[index])>=recipe.Level && AdventureStage>=recipe.Stage;
			string hint=(unlocked ? "Requires " : "Locked: ")+"Smithing "+recipe.Level+(recipe.Stage>0 ? " / Village protector" : "")+"\n"+string.Join(" / ",materials);
			actions.Add(new(recipe.Name+" / Smithing "+recipe.Level,"work",recipe.Id,target,Hint:hint));
		}
	}
	private void SendWorkCommand(int target,string recipe)
	{
		if(!Connected || connection==null) return;
		CommandSequence=++sequence;if(!connection.Send(SkillUiLogic.WorkPacket(sequence,target,recipe))) LoseConnection("Send failed: "+connection.LastError);
		else CancelConversationFacing();
	}
}
