using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	public void CheckApprovedMenuOverflow()
	{
		static void Check(bool value,string message){if(!value)throw new Exception(message);}
		Connected=itemHudReady=true;connection=new();HudWidth=574;HudHeight=323;
		itemCatalog["bronze_pickaxe"]=new ItemInfo{Name="Bronze pickaxe"};
		Check(InventoryUiLogic.EquipmentFeedback("Equipped bronze_pickaxe.",ItemName)=="Equipped Bronze pickaxe.","actual item-catalog display name is used for system equipment feedback");
		Input.Left=Input.Right=Input.Held=Input.Released=Input.Escape=Input.K=false;Input.ScrollDelta=Vector2.Zero;Ui.Activated=null;
		Input.MousePosition=new(560,310);
		var actions=new List<MenuAction>();for(int i=0;i<25;i++)actions.Add(new("Examine wide WWW ancient inscription WWW weathered memorial WWW fallen ancestors "+i,"cancel"));
		HudWidth=1280;HudHeight=720;Input.MousePosition=new(100,10);OpenContext("Weathered monument",actions);
		Vector4 desktopAnchor=contextRect;Input.MousePosition=new(contextRect.X+20,contextRect.Y+contextHeaderHeight+5);Input.ScrollDelta=new(0,-1);HandleItemInput();
		Check(ContextScroll==1 && contextRect==desktopAnchor,"scrolling an unconstrained menu keeps its original screen position");
		CloseContext();HudWidth=574;HudHeight=323;Input.ScrollDelta=Vector2.Zero;Input.MousePosition=new(560,310);
		OpenContext("Weathered WWW village monument",actions);
		Check(ContextOpen && ContextVisibleRows>0 && ContextVisibleRows<actions.Count,"compact long-action menus bound their rendered row count");
		Check(contextRect.X>=0 && contextRect.Y>=0 && contextRect.X+contextRect.Z<=HudWidth && contextRect.Y+contextRect.W<=HudHeight,"measured multiline menu stays within the actual viewport");
		Check(contextRowHeight>=50,"wide action labels receive separate measured lines instead of clipping");
		Vector4 anchored=contextRect;float anchoredX=ContextX,anchoredY=ContextY;
		Input.MousePosition=new(contextRect.X+8,contextRect.Y+contextHeaderHeight+5);Input.ScrollDelta=new(0,-1);
		Check(HandleItemInput() && ContextScroll==1 && connection.Sent.Count==0,"wheel scrolls menu content without gameplay or camera input");
		Check(contextRect==anchored && ContextX==anchoredX && ContextY==anchoredY,"scrolling preserves the original panel and public hit-test anchor");
		for(int i=0;i<40;i++){Input.MousePosition=new(contextRect.X+8,contextRect.Y+contextHeaderHeight+5);HandleItemInput();}
		Input.ScrollDelta=Vector2.Zero;
		Check(ContextScroll+ContextVisibleRows==actions.Count,"all long-menu actions remain reachable at the final scroll boundary");
		Input.MousePosition=new(contextRect.X+8,contextRect.Y+contextRect.W-3);Input.Left=true;HandleItemInput();Input.Left=false;
		Check(connection.Sent.Count==0,"menu overflow footer cannot dispatch a hidden action");
		CloseContext();BackpackOpen=true;inventory["log"]=1;authoritativeBagSlots=Enumerable.Repeat("",28).ToArray();authoritativeBagSlots[0]="log";RefreshDisplayedSlots();BuildItemHud();LayoutItemHud();
		Vector4 slot=backpackLayout.Slot(0);Input.MousePosition=new(slot.X+slot.Z/2,slot.Y+slot.W/2);inventoryUiClock=0;UpdateTooltip();inventoryUiClock=1;UpdateTooltip();
		Check(tooltipShowing && Ui.FontSizes[tooltipText.Id]==14 && Ui.LineHeights[tooltipText.Id]==20,"actual delayed tooltip uses readable measured body rows");
		foreach(string line in tooltipBodyLines)Check(Ui.MeasureTextWidth(tooltipText,line)<=tooltipWidth-28+.01f,"every tooltip line fits actual proportional glyph advances");
		Console.WriteLine("Actual measured context overflow, final-action access, footer safety and readable tooltip checks passed.");
	}
}
