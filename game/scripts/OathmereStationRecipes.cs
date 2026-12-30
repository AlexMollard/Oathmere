using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	public bool RecipeOpen,RecipeDetail,RecipePending;
	public int RecipeStation,RecipePage,RecipePages=1,RecipeFirstRow,RecipeVisibleRows;
	public string SelectedRecipe="",RecipeSummary="",RecipeStatus="";
	public float RecipeCraftX,RecipeCraftY,RecipeCloseX,RecipeCloseY,RecipeBackX,RecipeBackY,RecipeRowX,RecipeRowY,RecipeRowStep,RecipePreviousX,RecipePreviousY,RecipeNextX,RecipeNextY;
	private IReadOnlyList<StationRecipe> stationRecipeCatalog=Array.Empty<StationRecipe>();
	private readonly List<StationRecipe> visibleStationRecipes=new();
	private readonly Dictionary<int,string> stationRecipeSelections=new();
	private readonly Entity[] recipeOrders=new Entity[3];
	private int[] recipeCounts={1};
	private Entity recipeCanvas,recipePanel,recipeTitle,recipeClose,recipeBack,recipeCraft,recipeBody,recipeIcon,recipeName,recipePrevious,recipeNext,recipePageLabel;
	private readonly Entity[] recipeRows=new Entity[StationRecipeLayout.MaxRows],recipeRowIcons=new Entity[StationRecipeLayout.MaxRows];
	private StationRecipeLayout recipeLayout;
	private bool recipeReady;
	private int recipePendingSequence,recipeOpenHealth;
	private StationRecipe? SelectedStationRecipe(){foreach(StationRecipe recipe in visibleStationRecipes)if(recipe.Id==SelectedRecipe)return recipe;return null;}
	private int StationRecipeLevel(StationRecipe recipe){int index=Array.IndexOf(SkillUiLogic.Ids,recipe.Skill);return index>=0 ? skillLogic.Level(skillXp[index]) : 0;}
	private void EnsureStationRecipeHud()
	{
		if(recipeReady)return;
		Entity previous=canvas;recipeCanvas=hudWidgets.Own(Ui.CreateCanvas());ConfigureHudCanvas(recipeCanvas);
		if(!Ui.SetCanvasSortBias(recipeCanvas,15))throw new InvalidOperationException("Recipe canvas layer is unavailable.");
		try
		{
			canvas=recipeCanvas;recipePanel=FramedPanel(Vector2.Zero,0,0,1,1);recipeTitle=TextElement(Vector2.Zero,0,0,1,1,"",16,Gold);Ui.SetFont(recipeTitle,HudTheme.HeadingFont);
			recipeClose=Button("Close",Vector2.Zero,0,0,1,1);recipeBack=Button("Back",Vector2.Zero,0,0,1,1);for(int i=0;i<3;i++){recipeOrders[i]=Button("Craft",Vector2.Zero,0,0,1,1);StylePrimary(recipeOrders[i]);}recipeCraft=recipeOrders[0];
			recipeBody=TextElement(Vector2.Zero,0,0,1,1,"",14,Cream);Ui.SetTextWrap(recipeBody,false);Ui.SetClip(recipeBody,true);
			recipeName=TextElement(Vector2.Zero,0,0,1,1,"",14,Gold);Ui.SetClip(recipeName,true);Ui.SetTextWrap(recipeName,true);recipeIcon=ItemImage(canvas);
			recipePrevious=Button("<",Vector2.Zero,0,0,1,1);recipeNext=Button(">",Vector2.Zero,0,0,1,1);recipePageLabel=TextElement(Vector2.Zero,0,0,1,1,"",12,Gold);Ui.SetTextAlign(recipePageLabel,UiHAlign.Center,UiVAlign.Middle);
			for(int i=0;i<recipeRows.Length;i++){recipeRows[i]=Button("",Vector2.Zero,0,0,1,1);recipeRowIcons[i]=ItemImage(canvas);}
		}
		finally{canvas=previous;}
		recipeReady=true;
	}
	private int RecipeOrder(StationRecipe recipe){for(int i=0;i<stationRecipeCatalog.Count;i++)if(stationRecipeCatalog[i].Id==recipe.Id)return i;return -1;}
	private static bool HasRecipeWindow(int target)=>target is 0 or 601 or 602 or 605 or 606;
	// Target 0 is the bag. A burning fire cooks what the hearth does. first and second narrow the list to what uses both.
	private bool TryOpenStationRecipes(int target,string first="",string second="")
	{
		int catalogue=fires.ContainsKey(target) ? 605 : target;if(!HasRecipeWindow(catalogue))return false;
		visibleStationRecipes.Clear();foreach(StationRecipe recipe in stationRecipeCatalog)if(recipe.Target==catalogue && (first.Length==0 || recipe.Involves(first)) && (second.Length==0 || recipe.Involves(second)))visibleStationRecipes.Add(recipe);
		if(visibleStationRecipes.Count==0)return false;
		visibleStationRecipes.Sort((a,b)=>a.Level!=b.Level ? a.Level.CompareTo(b.Level) : RecipeOrder(a).CompareTo(RecipeOrder(b)));
		EnsureStationRecipeHud();CloseStationRecipes();CloseContext();CancelInventoryGesture();SetSkillsOpen(false);ResetWardrobe();SetMapExpanded(false);CloseDialogue();SessionOpen=BackpackOpen=PartyRosterOpen=false;
		RecipeStation=target;SelectedRecipe=(visibleStationRecipes.FindLast(recipe=>StationRecipeUiLogic.Blocked(recipe,inventory,StationRecipeLevel(recipe),AdventureStage,ItemIcon).Length==0) ?? visibleStationRecipes[0]).Id;
		if(stationRecipeSelections.TryGetValue(target,out string? selected))foreach(StationRecipe recipe in visibleStationRecipes)if(recipe.Id==selected)SelectedRecipe=selected;
		RecipeOpen=true;RecipeDetail=!CompactHud;RecipePage=0;RecipeFirstRow=visibleStationRecipes.FindIndex(recipe=>recipe.Id==SelectedRecipe);RecipeStatus="";recipeOpenHealth=Health;Ui.ClearFocus();UpdateStationRecipeHud();return true;
	}
	private void CloseStationRecipes()
	{
		RecipeOpen=RecipePending=false;recipePendingSequence=0;
		if(recipeCanvas.IsValid)recipeCanvas.SetActive(false);
	}
	private bool ReadStationRecipeResult(JsonElement root)
	{
		string type=Text(root,"type");if(type is not ("command_result" or "error"))return false;
		if(RecipeOpen && RecipePending && root.TryGetProperty("seq",out JsonElement seq) && seq.TryGetInt32(out int received) && received==recipePendingSequence)
		{
			if(type=="command_result" && root.TryGetProperty("accepted",out JsonElement accepted) && accepted.ValueKind==JsonValueKind.True)CloseStationRecipes();
			else {RecipePending=false;recipePendingSequence=0;RecipePage=0;RecipeStatus=root.TryGetProperty("message",out JsonElement message) ? message.GetString() ?? "Craft rejected." : "Craft rejected.";}
		}
		return type=="command_result";
	}
	private void DismissStationRecipeForState()
	{
		if(!RecipeOpen)return;
		if(!Connected || Health<=0 || Health<recipeOpenHealth || DialogueOpen || MapExpanded || SessionOpen || AppearanceOpen || GearOpen || SuppliesOpen || WardenLocalThreat && WardenAttackPhase=="windup")CloseStationRecipes();
		else recipeOpenHealth=Health;
	}
	private bool HandleStationRecipeInput()
	{
		if(!RecipeOpen)return false;
		if(Input.IsKeyPressed(Key.Escape) || Ui.WasActivated(recipeClose)){CloseStationRecipes();Ui.ClearFocus();return true;}
		if(Ui.WasActivated(sessionToggle) || Ui.WasActivated(stopButton) || Ui.WasActivated(activityStop) || Ui.WasActivated(bagToggle) || Ui.WasActivated(skillsToggle) || Ui.WasActivated(journalToggle) || Ui.WasActivated(gearToggle) || Input.IsKeyPressed(Key.K) || Input.IsKeyPressed(Key.J) || Input.IsKeyPressed(Key.M))
		{CloseStationRecipes();return false;}
		if(RecipePending)return true;
		if(Ui.WasActivated(recipeBack)){RecipeDetail=false;RecipePage=0;UpdateStationRecipeHud();return true;}
		for(int i=0;i<recipeRows.Length;i++)if(recipeRows[i].ActiveInHierarchy && Ui.WasActivated(recipeRows[i]) && RecipeFirstRow+i<visibleStationRecipes.Count)
		{
			SelectedRecipe=visibleStationRecipes[RecipeFirstRow+i].Id;stationRecipeSelections[RecipeStation]=SelectedRecipe;RecipeDetail=true;RecipePage=0;RecipeStatus="";UpdateStationRecipeHud();return true;
		}
		bool list=!recipeLayout.Compact || !RecipeDetail;
		int rowCount=Math.Max(1,recipeLayout.RowCount),lastRow=(visibleStationRecipes.Count-1)/rowCount*rowCount;
		if(recipePrevious.ActiveInHierarchy && Ui.WasActivated(recipePrevious)){if(list)RecipeFirstRow=Math.Max(0,RecipeFirstRow-rowCount);else RecipePage=Math.Max(0,RecipePage-1);UpdateStationRecipeHud();return true;}
		if(recipeNext.ActiveInHierarchy && Ui.WasActivated(recipeNext)){if(list)RecipeFirstRow=Math.Min(lastRow,RecipeFirstRow+rowCount);else RecipePage=Math.Min(RecipePages-1,RecipePage+1);UpdateStationRecipeHud();return true;}
		if(!recipeLayout.Compact && Input.ScrollDelta.Y!=0 && Contains(recipeLayout.List,HudPointer)){RecipeFirstRow=Math.Clamp(RecipeFirstRow+(Input.ScrollDelta.Y<0 ? rowCount : -rowCount),0,lastRow);UpdateStationRecipeHud();return true;}
		int order=Array.FindIndex(recipeOrders,button=>button.ActiveInHierarchy && Ui.WasActivated(button));
		if(order>=0 && order<recipeCounts.Length && SelectedStationRecipe() is StationRecipe selected)
		{
			RecipeStatus=StationRecipeUiLogic.Blocked(selected,inventory,StationRecipeLevel(selected),AdventureStage,ItemIcon);
			if(RecipeStatus.Length>0 || !Connected || Ui.MeasureTextWidth(recipeBody,"M")<0){if(RecipeStatus.Length>0)RecipePage=0;UpdateStationRecipeHud();return true;}
			int before=CommandSequence;int count=Math.Max(1,Math.Min(recipeCounts[order],StationRecipeUiLogic.Makeable(selected,inventory)));if(selected.Command=="interact" && RecipeStation==selected.Target)SendCommand("interact",selected.Target,count:count);else SendWorkCommand(RecipeStation,selected.Id,count);
			if(Connected && CommandSequence>before){RecipePending=true;recipePendingSequence=CommandSequence;RecipeStatus="Waiting for the world...";}else RecipeStatus="Not connected. Open Menu to reconnect.";
			RecipePage=0;
			UpdateStationRecipeHud();return true;
		}
		return true;
	}
	private void UpdateStationRecipeHud()
	{
		if(!recipeReady)return;
		recipeCanvas.SetActive(RecipeOpen);if(!RecipeOpen)return;
		ConfigureHudCanvas(recipeCanvas);recipeLayout=StationRecipeLayout.Calculate(HudWidth,HudHeight,RecipeDetail);StationRecipeLayout layout=recipeLayout;
		void Rect(Entity entity,Vector4 rect){Place(entity,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);SetHudActive(entity,rect.Z>0 && rect.W>0);}
		Rect(recipePanel,layout.Panel);Rect(recipeTitle,layout.Title);Rect(recipeClose,layout.Close);Rect(recipeBack,layout.Back);Rect(recipeBody,layout.Body);Rect(recipeIcon,layout.Icon);Rect(recipeName,layout.RecipeName);Rect(recipePrevious,layout.Previous);Rect(recipeNext,layout.Next);Rect(recipePageLabel,layout.Page);
		string station=RecipeStation==0 ? "Craft from the bag" : fires.ContainsKey(RecipeStation) ? "Campfire" : "Crafting";foreach(Station value in stations)if(value.Id==RecipeStation)station=value.Name;Ui.SetText(recipeTitle,station);Ui.SetFontSize(recipeTitle,layout.Compact ? 14 : 18);
		bool list=!layout.Compact || !RecipeDetail;
		if(layout.RowCount>0)RecipeFirstRow=Math.Clamp(RecipeFirstRow/layout.RowCount*layout.RowCount,0,(visibleStationRecipes.Count-1)/layout.RowCount*layout.RowCount);
		for(int i=0;i<recipeRows.Length;i++)
		{
			Vector4 row=layout.Row(i);bool visible=row.Z>0 && RecipeFirstRow+i<visibleStationRecipes.Count;Rect(recipeRows[i],visible ? row : default);
			if(!visible){recipeRowIcons[i].SetActive(false);continue;}
			StationRecipe recipe=visibleStationRecipes[RecipeFirstRow+i];float icon=MathF.Min(28,row.W-8);Rect(recipeRowIcons[i],new(row.X+5,row.Y+(row.W-icon)/2,icon,icon));SetIcon(recipeRowIcons[i],recipe.Picture);
			if(hudSkins.TryGetValue(recipeRows[i],out HudSkin? skin))
			{
				Place(skin.Label,Vector2.Zero,row.X+icon+12,row.Y+3,row.Z-icon-18,row.W-6);Ui.SetFontSize(skin.Label,12);Ui.SetTextLineHeight(skin.Label,16);Ui.SetText(skin.Label,(recipe.Output.Length>0 ? ItemName(recipe.Output) : "Fire of "+ItemName(recipe.Picture).ToLowerInvariant())+"\n"+SkillUiLogic.SkillName(recipe.Skill)+" "+recipe.Level+(StationRecipeLevel(recipe)>=recipe.Level && AdventureStage>=recipe.Stage ? " / Unlocked" : " / Locked"));
			}
			StyleTab(recipeRows[i],SelectedRecipe==recipe.Id);
		}
		if(SelectedStationRecipe() is StationRecipe selected)
		{
			Ui.SetText(recipeName,selected.Name);Ui.SetFontSize(recipeName,layout.Font);Ui.SetTextLineHeight(recipeName,layout.LineHeight);if(layout.Icon.Z>0)SetIcon(recipeIcon,selected.Picture);
			Ui.SetFontSize(recipeBody,layout.Font);Ui.SetTextLineHeight(recipeBody,layout.LineHeight);
			var lines=new List<string>(StationRecipeUiLogic.Lines(selected,inventory,StationRecipeLevel(selected),AdventureStage,ItemIcon));if(RecipeStatus.Length>0)lines.Insert(0,RecipeStatus);
			var pages=StationRecipeUiLogic.Pages(lines,layout.BodyRows,layout.Body.Z,text=>Ui.MeasureTextWidth(recipeBody,text));RecipePages=pages.Count;RecipePage=Math.Clamp(RecipePage,0,RecipePages-1);RecipeSummary=string.Join("\n",lines);
			Ui.SetText(recipeBody,Ui.MeasureTextWidth(recipeBody,"M")<0 ? "Loading recipe font..." : pages[RecipePage]);
			// One, five or everything the bag allows; the work repeats by itself until the order is done
			string verb=selected.FireSeconds>0 ? "Light " : selected.Target switch{601=>"Smelt ",602=>"Forge ",605=>"Cook ",_=>"Make "};
			int most=StationRecipeUiLogic.Makeable(selected,inventory);recipeCounts=RecipePending || most<=1 ? new[]{1} : most<=5 ? new[]{1,most} : new[]{1,5,most};
			for(int i=0;i<recipeOrders.Length;i++)
			{
				bool shown=i<recipeCounts.Length && layout.Craft.Z>0;Rect(recipeOrders[i],shown ? layout.Order(i,recipeCounts.Length) : default);
				if(shown && hudSkins.TryGetValue(recipeOrders[i],out HudSkin? craft)){Ui.SetFontSize(craft.Label,layout.Font);Ui.SetText(craft.Label,RecipePending ? "Waiting..." : recipeCounts.Length==1 ? verb+ItemIcon(selected.Picture) : i==recipeCounts.Length-1 ? "All "+most : verb+recipeCounts[i]);}
			}
		}
		int visibleRows=Math.Max(1,layout.RowCount);RecipeVisibleRows=layout.RowCount;
		int listPages=Math.Max(1,(visibleStationRecipes.Count+visibleRows-1)/visibleRows);bool paged=(list ? listPages : RecipePages)>1;
		SetHudActive(recipePrevious,paged);SetHudActive(recipeNext,paged);recipePageLabel.SetActive(paged);
		Ui.SetText(recipePageLabel,list ? (RecipeFirstRow/visibleRows+1)+" / "+listPages : (RecipePage+1)+" / "+RecipePages);
		Vector2 Center(Vector4 r)=>HudScreen(new Vector2(r.X+r.Z/2,r.Y+r.W/2));Vector2 action=Center(layout.Order(0,recipeCounts.Length)),close=Center(layout.Close),back=Center(layout.Back),first=Center(layout.Row(0));
		RecipeCraftX=action.X;RecipeCraftY=action.Y;RecipeCloseX=close.X;RecipeCloseY=close.Y;RecipeBackX=back.X;RecipeBackY=back.Y;RecipeRowX=first.X;RecipeRowY=first.Y;RecipeRowStep=layout.List.W/visibleRows*HudScale;
		Vector2 previous=Center(layout.Previous),next=Center(layout.Next);RecipePreviousX=previous.X;RecipePreviousY=previous.Y;RecipeNextX=next.X;RecipeNextY=next.Y;
	}
}
