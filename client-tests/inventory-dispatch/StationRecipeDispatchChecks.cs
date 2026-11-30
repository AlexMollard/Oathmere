using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	private bool PartyRosterOpen;
	private Entity sessionToggle,stopButton;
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
			Check(visibleStationRecipes.Count==3&&visibleStationRecipes[0].Command=="interact"&&visibleStationRecipes[1].Command=="work","one catalog includes base plus locked specialty recipes in order");
			Check(RecipeDetail==!CompactHud,"compact starts with list; normal exposes list and detail");
			if(size.X>416)Check(!recipePrevious.ActiveInHierarchy&&!recipeNext.ActiveInHierarchy&&!recipePageLabel.ActiveInHierarchy,"single-page list/detail hides unused pager controls");
			if(CompactHud){Ui.Activated=recipeCraft.Id;HandleStationRecipeInput();Ui.Activated=null;Check(connection.Sent.Count==before,"hidden Craft cannot activate underneath the compact list");}
			Ui.Activated=recipeRows[1].Id;HandleStationRecipeInput();Ui.Activated=null;
			Check(SelectedRecipe=="tempered_sword"&&RecipeDetail&&connection.Sent.Count==before,"locked recipe selection remains inspectable without commands");
			if(size.X>416){Check(RecipePages==1&&!recipePrevious.ActiveInHierarchy&&!recipeNext.ActiveInHierarchy&&!recipePageLabel.ActiveInHierarchy,"all six current requirements fit without a redundant 1/1 pager");Ui.Activated=recipeNext.Id;HandleStationRecipeInput();Ui.Activated=null;Check(RecipePage==0,"inactive pager cannot advance hidden content");}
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
			skillXp[2]=skillLogic.Thresholds[1];TryOpenStationRecipes(602);Ui.Activated=recipeRows[1].Id;HandleStationRecipeInput();Ui.Activated=recipeCraft.Id;HandleStationRecipeInput();Ui.Activated=null;
			using(var sent=JsonDocument.Parse(connection.Sent[^1]))Check(sent.RootElement.GetProperty("type").GetString()=="work"&&sent.RootElement.GetProperty("target").GetInt32()==602&&sent.RootElement.GetProperty("recipe").GetString()=="tempered_sword","earned level uses exact existing specialty work identity");CloseStationRecipes();skillXp[2]=0;
			TryOpenStationRecipes(601);Ui.Activated=recipeRows[0].Id;HandleStationRecipeInput();Ui.Activated=recipeCraft.Id;HandleStationRecipeInput();Ui.Activated=null;int stale=recipePendingSequence;CloseStationRecipes();TryOpenStationRecipes(602);
			using(var ack=JsonDocument.Parse("{\"type\":\"command_result\",\"seq\":"+stale+",\"accepted\":true}"))ReadStationRecipeResult(ack.RootElement);
			Check(RecipeOpen&&RecipeStation==602&&!RecipePending,"late dismissed receipt does not close or reopen a later view");
			int commands=connection.Sent.Count;CloseStationRecipes();TryOpenStationRecipes(601);inventory["log"]=0;Ui.Activated=recipeRows[0].Id;HandleStationRecipeInput();Ui.Activated=recipeCraft.Id;HandleStationRecipeInput();Ui.Activated=null;Check(connection.Sent.Count==commands&&!RecipePending,"inventory changing after selection is rechecked before command");inventory["log"]=20;
			Health=90;DismissStationRecipeForState();Check(!RecipeOpen,"actual damage dismisses recipe modal for urgent play");Health=100;
			TryOpenStationRecipes(601);Connected=false;DismissStationRecipeForState();Check(!RecipeOpen,"disconnect removes pending modal without grants");Connected=true;
		}
		foreach((float height,int rows) in new[]{(210f,1),(234f,2)})
		{
			HudWidth=416;HudHeight=height;int before=connection.Sent.Count;
			for(int desired=0;desired<3;desired++)
			{
				TryOpenStationRecipes(602);Check(RecipeVisibleRows==rows,"actual small viewport exposes only readable rows");
				while(desired>=RecipeFirstRow+RecipeVisibleRows){Ui.Activated=recipeNext.Id;HandleStationRecipeInput();Ui.Activated=null;}
				for(int i=RecipeVisibleRows;i<3;i++)Check(!recipeRows[i].ActiveInHierarchy,"remaining row entities are inactive rather than clipped targets");
				Ui.Activated=recipeRows[desired-RecipeFirstRow].Id;HandleStationRecipeInput();Ui.Activated=null;
				Check(RecipeDetail&&SelectedRecipe==visibleStationRecipes[desired].Id&&connection.Sent.Count==before,"ordinary one/two-row paging reaches every recipe without commands");
				Ui.Activated=recipeBack.Id;HandleStationRecipeInput();Ui.Activated=recipePrevious.Id;HandleStationRecipeInput();Ui.Activated=null;Check(RecipeFirstRow==Math.Max(0,desired/rows*rows-rows),"Back restores list and Previous uses actual visible row count");CloseStationRecipes();
			}
		}
		Console.WriteLine("Actual station recipe open/select/craft/reject/ack/dismiss dispatch passed for normal, compact and tiny layouts.");
	}
}
