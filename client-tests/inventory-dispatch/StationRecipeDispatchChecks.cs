using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	private bool PartyRosterOpen;
	private Entity sessionToggle,stopButton;
	private void ChooseRecipe(string id)
	{
		int row=visibleStationRecipes.FindIndex(recipe=>recipe.Id==id);
		while(row<RecipeFirstRow){Ui.Activated=recipePrevious.Id;HandleStationRecipeInput();}
		while(row>=RecipeFirstRow+RecipeVisibleRows){Ui.Activated=recipeNext.Id;HandleStationRecipeInput();}
		Ui.Activated=recipeRows[row-RecipeFirstRow].Id;HandleStationRecipeInput();Ui.Activated=null;
	}
	private JsonElement Last(){using var sent=JsonDocument.Parse(connection!.Sent[^1]);return sent.RootElement.Clone();}
	private void Press(int order){Ui.Activated=recipeOrders[order].Id;HandleStationRecipeInput();Ui.Activated=null;}
	private void Accept(){using var ack=JsonDocument.Parse("{\"type\":\"command_result\",\"seq\":"+recipePendingSequence+",\"accepted\":true}");ReadStationRecipeResult(ack.RootElement);}
	// One, five or all; the bag as a station; two items used on each other; a burning fire as a hearth.
	private void CheckQuantities()
	{
		static void Check(bool condition,string message){if(!condition)throw new Exception("Quantities: "+message);}
		void Forge(int bars){CloseStationRecipes();inventory["copper_bar"]=bars;TryOpenStationRecipes(602);ChooseRecipe("copper_sword");UpdateStationRecipeHud();}
		int each=stationRecipeCatalog.First(recipe=>recipe.Id=="copper_sword")!.Inputs["copper_bar"];
		Forge(each*12);Check(recipeCounts.SequenceEqual(new[]{1,5,12}) && recipeOrders.All(button=>button.ActiveInHierarchy),"materials for twelve offer one, five and all");
		Press(2);JsonElement sent=Last();Check(sent.GetProperty("type").GetString()=="interact" && sent.GetProperty("target").GetInt32()==602 && sent.GetProperty("count").GetInt32()==12,"All orders everything the bag allows");Accept();
		Forge(each*12);Press(1);Check(Last().GetProperty("count").GetInt32()==5,"the middle button orders five");Accept();
		Forge(each*3);Check(recipeCounts.SequenceEqual(new[]{1,3}),"fewer than five offers one and all");
		Forge(each);Check(recipeCounts.SequenceEqual(new[]{1}),"materials for one keep a single button");Press(0);Check(!Last().TryGetProperty("count",out _),"a single piece sends the plain command");Accept();CloseStationRecipes();
		int before=connection!.Sent.Count;inventory["tinderbox"]=inventory["knife"]=1;inventory["log"]=10;
		Check(TryCombine("tinderbox","log") && !RecipeOpen && connection.Sent.Count==before+1 && Last().GetProperty("type").GetString()=="work" && Last().GetProperty("recipe").GetString()=="light_softwood","tinder on logs lights them without a window");
		Check(TryCombine("log","knife") && RecipeOpen && RecipeStation==0 && visibleStationRecipes.Count>1 && visibleStationRecipes.All(recipe=>recipe.Involves("knife") && recipe.Involves("log")),"a knife on logs lists only what the two make, in either order");CloseStationRecipes();
		before=connection.Sent.Count;Check(!TryCombine("bread","log") && !RecipeOpen && connection.Sent.Count==before,"unrelated items do nothing");
		inventory["knife"]=0;StationRecipe shafts=stationRecipeCatalog.First(recipe=>recipe.Tool=="knife")!;Check(StationRecipeUiLogic.Blocked(shafts,inventory,50,99).Contains("knife"),"a missing tool is named");
		fires[900001]=new(){Position=default,Tier=1,Seconds=30};
		Check(TryOpenStationRecipes(900001) && RecipeStation==900001 && visibleStationRecipes.Count>0 && visibleStationRecipes.All(recipe=>recipe.Target==605),"a campfire cooks the hearth's recipes");
		StationRecipe meal=visibleStationRecipes.Find(recipe=>recipe.Level==1)!;foreach(var input in meal.Inputs)inventory[input.Key]=input.Value*2;ChooseRecipe(meal.Id);UpdateStationRecipeHud();Press(1);
		sent=Last();Check(sent.GetProperty("type").GetString()=="work" && sent.GetProperty("target").GetInt32()==900001 && sent.GetProperty("recipe").GetString()==meal.Id && sent.GetProperty("count").GetInt32()==2,"cooking there names the fire and the recipe");Accept();CloseStationRecipes();
		foreach(var input in meal.Inputs)inventory.Remove(input.Key);fires.Clear();inventory["log"]=20;inventory["copper_bar"]=20;inventory["tinderbox"]=0;
	}
	public void CheckLevelUps()
	{
		static void Check(bool condition,string message){if(!condition)throw new Exception("Level up: "+message);}
		canvas=Ui.CreateCanvas();connection=new();Connected=true;HudWidth=1280;HudHeight=720;BuildItemHud();BuildWardrobeHud();BuildSkillsHud();ReadShippedSkills();
		int[] xp=new int[SkillUiLogic.Count];skillLogic.Observe(xp);xp[0]=skillLogic.Thresholds[9];xp[1]=skillLogic.Thresholds[1];
		foreach(SkillLevelUp gained in skillLogic.Observe(xp))QueueLevelUp(gained);
		SetSkillsOpen(true);UpdateLevelUp(.05f);Check(LevelUpTitle=="","an open board holds the banner back");SetSkillsOpen(false);
		UpdateLevelUp(.05f);Check(LevelUpTitle=="Woodcutting 10" && LevelUpUnlocks=="Oak" && levelUpCanvas.ActiveInHierarchy && SelectedSkill==skillLogic.Skills[0].Id,"the banner names the level and what it opened");
		Input.Left=true;Input.MousePosition=new(levelUpButton.X-200,levelUpButton.Y);Check(!HandleLevelUpInput(),"clicks beside the medallion reach the world");
		Input.MousePosition=new(levelUpButton.X+levelUpButton.Z/2,levelUpButton.Y+levelUpButton.W/2);Check(HandleLevelUpInput() && SkillsOpen,"the medallion opens that skill");Input.Left=false;SetSkillsOpen(false);
		for(int i=0;i<40 && LevelUpTitle=="Woodcutting 10";i++)UpdateLevelUp(.1f);
		UpdateLevelUp(.05f);Check(LevelUpTitle=="Mining 2" && LevelUpUnlocks=="","levels gained together are shown one after another");
		for(int i=0;i<60;i++)UpdateLevelUp(.1f);Check(LevelUpTitle=="" && !levelUpCanvas.ActiveInHierarchy,"the banner leaves by itself");
		QueueLevelUp(new(0,2,Array.Empty<SkillUnlock>(),default));ClearLevelUps();UpdateLevelUp(.05f);Check(LevelUpTitle=="","leaving the world drops waiting banners");
		foreach(Vector2 size in new[]{new Vector2(416,234),new Vector2(834,469)}){HudWidth=size.X;HudHeight=size.Y;QueueLevelUp(new(4,10,skillLogic.Skills[4].Unlocks,default));UpdateLevelUp(.05f);Check(levelUpButton.Y>=0 && levelUpButton.Y+levelUpButton.W<size.Y,"small screens keep the medallion on screen "+size);ClearLevelUps();}
		Console.WriteLine("Level-up queue, banner, medallion and small screens passed.");
	}
	public void CheckStationRecipeDispatch()
	{
		static void Check(bool condition,string message){if(!condition)throw new Exception("Station recipe dispatch: "+message);}
		using var world=JsonDocument.Parse(File.ReadAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../../game/assets/world/world.json"))));
		ReadSkillsWorld(world.RootElement);canvas=Ui.CreateCanvas();connection=new();Connected=true;BuildItemHud();BuildWardrobeHud();
		inventory["copper_bar"]=20;inventory["coin"]=100;inventory["ore"]=20;inventory["log"]=20;
		foreach(Vector2 size in new[]{new Vector2(416,234),new Vector2(834,469),new Vector2(1280,720)})
		{
			HudWidth=size.X;HudHeight=size.Y;CurrentAction="gather";int before=connection.Sent.Count;
			Check(TryOpenStationRecipes(602)&&RecipeOpen,"anvil opens authored recipe view");Check(connection.Sent.Count==before&&CurrentAction=="gather","opening does not stop or replace existing activity");
			Check(visibleStationRecipes.Count==41&&visibleStationRecipes[0].Command=="interact"&&visibleStationRecipes.Zip(visibleStationRecipes.Skip(1)).All(pair=>pair.First.Level<=pair.Second.Level),"the anvil lists every recipe, easiest first");
			Check(RecipeDetail==!CompactHud,"compact starts with list; normal exposes list and detail");
			Check(recipePrevious.ActiveInHierarchy&&recipeNext.ActiveInHierarchy&&recipePageLabel.ActiveInHierarchy,"a list longer than its rows shows the pager");
			if(CompactHud){Ui.Activated=recipeCraft.Id;HandleStationRecipeInput();Ui.Activated=null;Check(connection.Sent.Count==before,"hidden Craft cannot activate underneath the compact list");}
			ChooseRecipe("tempered_sword");
			Check(SelectedRecipe=="tempered_sword"&&RecipeDetail&&connection.Sent.Count==before,"locked recipe selection remains inspectable without commands");
			if(size.X>416){Check(RecipePages==1,"all six current requirements fit beside the list");Ui.Activated=recipeNext.Id;HandleStationRecipeInput();Ui.Activated=null;Check(RecipePage==0&&SelectedRecipe=="tempered_sword"&&(CompactHud||RecipeFirstRow>0),"the wide pager turns the list and keeps the selection");}
			if(CompactHud){Ui.Activated=recipeRows[0].Id;HandleStationRecipeInput();Ui.Activated=null;Check(SelectedRecipe=="tempered_sword","hidden list rows cannot change compact detail selection");}
			if(size.X==416){RecipePage=1;UpdateStationRecipeHud();Check(RecipePages>1,"tiny locked detail is genuinely on a later page");}
			Ui.Activated=recipeCraft.Id;HandleStationRecipeInput();Ui.Activated=null;Check(connection.Sent.Count==before&&RecipeStatus.Contains("Smithing 2"),"locked Craft never bypasses skill authority");
			if(size.X==416)Check(RecipePage==0&&Ui.TextValues[recipeBody.Id].Contains("Requires Smithing 2"),"blocked Craft returns to visible first-page reason");
			CloseStationRecipes();TryOpenStationRecipes(602);Check(SelectedRecipe=="tempered_sword","last recipe selection survives closing without becoming automatic unlock selection");
			Input.Escape=true;HandleStationRecipeInput();Input.Escape=false;Check(!RecipeOpen&&connection.Sent.Count==before,"Escape dismisses without Stop");
			TryOpenStationRecipes(601);Ui.Activated=recipeRows[0].Id;HandleStationRecipeInput();Ui.Activated=null;
			Ui.Activated=recipeCraft.Id;HandleStationRecipeInput();HandleStationRecipeInput();Ui.Activated=null;
			Check(RecipePending&&RecipeOpen&&connection.Sent.Count==before+1,"one Craft request remains pending and repeated activation cannot duplicate it");
			using(var sent=JsonDocument.Parse(connection.Sent[^1]))Check(sent.RootElement.GetProperty("type").GetString()=="interact"&&sent.RootElement.GetProperty("target").GetInt32()==601,"base recipe uses exact existing interact command");
			int pending=recipePendingSequence;
			using(var other=JsonDocument.Parse("{\"type\":\"error\",\"seq\":"+(pending+1)+",\"message\":\"Unrelated chat rejection\"}"))ReadStationRecipeResult(other.RootElement);
			Check(RecipePending,"unrelated command failure cannot reject the craft");
			if(size.X==416){RecipePage=1;UpdateStationRecipeHud();Check(!Ui.TextValues[recipeBody.Id].Contains("Your backpack is full"),"new rejection has not previously appeared in the body");}
			using(var rejected=JsonDocument.Parse("{\"type\":\"error\",\"seq\":"+pending+",\"message\":\"Your backpack is full\"}"))ReadStationRecipeResult(rejected.RootElement);
			UpdateStationRecipeHud();Check(RecipeOpen&&!RecipePending&&RecipeSummary.Contains("Your backpack is full"),"exact server rejection keeps readable reason and route back");
			if(size.X==416)Check(RecipePage==0&&Ui.TextValues[recipeBody.Id].Contains("Your backpack is full"),"new matched server reason is actually displayed rather than stored off-page");
			Ui.Activated=recipeCraft.Id;HandleStationRecipeInput();Ui.Activated=null;int accepted=recipePendingSequence;
			using(var ack=JsonDocument.Parse("{\"type\":\"command_result\",\"seq\":"+accepted+",\"accepted\":true}"))ReadStationRecipeResult(ack.RootElement);
			Check(!RecipeOpen&&!RecipePending,"exact accepted intent closes view without inventing completed reward");
			skillXp[SkillUiLogic.Smithing]=skillLogic.Thresholds[1];TryOpenStationRecipes(602);ChooseRecipe("tempered_sword");Ui.Activated=recipeCraft.Id;HandleStationRecipeInput();Ui.Activated=null;
			using(var sent=JsonDocument.Parse(connection.Sent[^1]))Check(sent.RootElement.GetProperty("type").GetString()=="work"&&sent.RootElement.GetProperty("target").GetInt32()==602&&sent.RootElement.GetProperty("recipe").GetString()=="tempered_sword","earned level uses exact existing specialty work identity");CloseStationRecipes();skillXp[SkillUiLogic.Smithing]=0;
			TryOpenStationRecipes(601);Ui.Activated=recipeRows[0].Id;HandleStationRecipeInput();Ui.Activated=recipeCraft.Id;HandleStationRecipeInput();Ui.Activated=null;int stale=recipePendingSequence;CloseStationRecipes();TryOpenStationRecipes(602);
			using(var ack=JsonDocument.Parse("{\"type\":\"command_result\",\"seq\":"+stale+",\"accepted\":true}"))ReadStationRecipeResult(ack.RootElement);
			Check(RecipeOpen&&RecipeStation==602&&!RecipePending,"late dismissed receipt does not close or reopen a later view");
			CheckQuantities();
			int commands=connection.Sent.Count;CloseStationRecipes();TryOpenStationRecipes(601);inventory["log"]=0;Ui.Activated=recipeRows[0].Id;HandleStationRecipeInput();Ui.Activated=recipeCraft.Id;HandleStationRecipeInput();Ui.Activated=null;Check(connection.Sent.Count==commands&&!RecipePending,"inventory changing after selection is rechecked before command");inventory["log"]=20;
			Health=90;DismissStationRecipeForState();Check(!RecipeOpen,"actual damage dismisses recipe modal for urgent play");Health=100;
			TryOpenStationRecipes(601);Connected=false;DismissStationRecipeForState();Check(!RecipeOpen,"disconnect removes pending modal without grants");Connected=true;
		}
		foreach((float height,int rows) in new[]{(210f,1),(234f,2)})
		{
			HudWidth=416;HudHeight=height;const int visibleRecipeTotal=26;int before=connection.Sent.Count;
			for(int desired=0;desired<visibleRecipeTotal;desired++)
			{
				TryOpenStationRecipes(602);Check(RecipeVisibleRows==rows,"actual small viewport exposes only readable rows");
				while(RecipeFirstRow>desired){Ui.Activated=recipePrevious.Id;HandleStationRecipeInput();Ui.Activated=null;}while(desired>=RecipeFirstRow+RecipeVisibleRows){Ui.Activated=recipeNext.Id;HandleStationRecipeInput();Ui.Activated=null;}
				for(int i=RecipeVisibleRows;i<recipeRows.Length;i++)Check(!recipeRows[i].ActiveInHierarchy,"remaining row entities are inactive rather than clipped targets");
				Ui.Activated=recipeRows[desired-RecipeFirstRow].Id;HandleStationRecipeInput();Ui.Activated=null;
				Check(RecipeDetail&&SelectedRecipe==visibleStationRecipes[desired].Id&&connection.Sent.Count==before,"ordinary one/two-row paging reaches every recipe without commands");
				Ui.Activated=recipeBack.Id;HandleStationRecipeInput();Ui.Activated=recipePrevious.Id;HandleStationRecipeInput();Ui.Activated=null;Check(RecipeFirstRow==Math.Max(0,desired/rows*rows-rows),"Back restores list and Previous uses actual visible row count");CloseStationRecipes();
			}
		}
		Console.WriteLine("Actual station recipe open/select/craft/reject/ack/dismiss dispatch passed for normal, compact and tiny layouts.");
	}
}
