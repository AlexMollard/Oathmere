using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	private int panelSaves;
	private void SavePanels()=>panelSaves++;
	// Ember forge backpack (RsBag, RsInventory use pill): the actual item HUD paints state the game already owns and its two new controls mirror existing keys.
	public void CheckEmberBackpack()
	{
		static void Check(bool ok,string why) {if(!ok) throw new Exception(why);}
		canvas=Ui.CreateCanvas();Connected=itemHudReady=true;connection=new();HudWidth=1280;HudHeight=720;
		inventoryText=new(Ui.NextId++);coinsText=new(Ui.NextId++);hoverText=new(Ui.NextId++);
		BuildItemHud();
		inventory.Clear();inventory["log"]=3;inventory["coin"]=248;Coins=248;InventorySlotsUsed=4;
		authoritativeBagSlots=Enumerable.Repeat("",28).ToArray();authoritativeBagSlots[0]=authoritativeBagSlots[1]=authoritativeBagSlots[2]="log";authoritativeBagSlots[3]="coin";
		RefreshDisplayedSlots();LayoutItemHud();Input.MousePosition=new(-50,-50);
		UpdateItemHud();
		Check(Ui.TextValues[inventoryText.Id]=="4 / 28" && Ui.RunColors[inventoryText.Id].Length==1 && Ui.RunColors[inventoryText.Id][0]==new TextColorRun(0,1,HudTheme.Text),"footer shows used / 28 with the count in body colour");
		Check(Ui.TextValues[coinsText.Id]=="248","footer coin count beside the coin icon");
		PendingCoins=5;UpdateItemHud();Check(Ui.TextValues[coinsText.Id]=="248 +5 held","held reward coins stay in the footer");PendingCoins=0;
		Check(!UsePillShown,"no use pill without an armed item");
		Check(BackpackVisible && bagClose.ActiveInHierarchy,"the desktop dock shows its close");
		Ui.Activated=bagClose.Id;Check(HandleItemInput(),"desktop close consumed");Ui.Activated=null;UpdateItemHud();
		Check(BackpackClosed && !BackpackVisible && !statsPanel.ActiveInHierarchy && panelSaves==1,"closing hides the desktop backpack and remembers it");
		GearOpen=true;Check(BackpackVisible && !BackpackCanClose,"gear brings the backpack up without reopening it for good");GearOpen=false;Check(!BackpackVisible,"and it goes away with gear");
		ActivateBagTab();UpdateItemHud();Check(BackpackVisible && panelSaves==2,"its tab opens it again");
		ActivateBagTab();Check(!BackpackVisible,"and closes it");ActivateBagTab();
		SelectedItem="log";selectedItemSlot=1;UpdateItemHud();
		Check(BagWellStyles[slotBackground[1].Id].Selected && !BagWellStyles[slotBackground[0].Id].Selected && !BagWellStyles[slotBackground[2].Id].Selected,"armed Use lights its own authoritative slot, not every log");
		Check(UsePillShown && UseCancelX>0 && Ui.TextValues[useText.Id]=="Use log on..." && Ui.RunColors[useText.Id][0]==new TextColorRun(4,3,HudTheme.Accent),"use pill names the armed item in ember");
		Input.MousePosition=new(UseCancelX,UseCancelY);Check(UsePillContainsPointer(),"the pill is HUD, so its press never reaches the world");
		int sent=connection.Sent.Count;Ui.Activated=useCancel.Id;Check(HandleItemInput(),"pill cancel consumed");Ui.Activated=null;
		Check(SelectedItem=="" && selectedItemSlot==-1 && connection.Sent.Count==sent,"pill cancel clears the armed item locally like Esc");
		UpdateItemHud();Check(!UsePillShown && BagWellStyles[slotBackground[1].Id]==(false,false),"cleared selection returns the well and hides the pill");
		Vector4 slot=backpackLayout.Slot(2);Input.MousePosition=HudScreen(new Vector2(slot.X+slot.Z/2,slot.Y+slot.W/2));UpdateItemHud();
		Check(BagWellStyles[slotBackground[2].Id]==(true,false) && BagWellStyles[slotBackground[1].Id]==(false,false),"hover rings only the well under the pointer");
		HudWidth=1024;HudHeight=576;LayoutItemHud();BackpackOpen=true;Input.MousePosition=new(-50,-50);UpdateItemHud();
		Check(BagCloseX>0 && Contains(backpackLayout.Close,HudPointer)==false,"compact sheet publishes its close");
		Ui.Activated=bagClose.Id;Check(HandleItemInput(),"compact close consumed");Ui.Activated=null;
		Check(!BackpackOpen && connection.Sent.Count==sent,"compact close hides the sheet like its Bag tab and sends nothing");
		Console.WriteLine("Actual Ember backpack footer, armed-slot well, use pill cancel and compact close checks passed.");
	}
}
