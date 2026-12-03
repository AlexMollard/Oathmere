using System;
using System.Collections.Generic;
using System.Numerics;

public readonly record struct BackpackSlot(string Item,int Count);
public readonly record struct ContextMenuLayout(Vector4 Panel,float HeaderHeight,float RowHeight,int Scroll,int VisibleRows,float FooterHeight)
{
	public Vector4 Row(int visibleIndex)=>new(Panel.X+12,Panel.Y+HeaderHeight+visibleIndex*RowHeight,Panel.Z-24,RowHeight);
}
public readonly record struct BackpackLayout(HudLayout Hud)
{
	public Vector4 Panel=>Hud.Sidebar;
	public float Cell=>Hud.Pitch;
	public float Header=>Hud.Header;
	public float SlotSize=>Hud.SlotSize;
	public Vector4 Slot(int index)=>Hud.Slot(index);
	public Vector4 Weapon=>Hud.Equipment;
	// Ember forge backpack (RsBag) parts, relative to the docked panel the tiers already place.
	public float SlotWidth=>Hud.SlotWidth;
	public float StepX=>Hud.SlotWidth+Hud.SlotGap;
	public float TitleFont=>Hud.Small ? 13 : 14;
	public float FooterFont=>Hud.Compact ? 12 : 13;
	public float CountFont=>Hud.Compact ? 11 : 13;
	// Only the compact sheet can be closed; the desktop dock has no closed state.
	public bool HasClose=>Hud.Compact;
	public Vector4 TitleRow=>new(Panel.X+HudLayout.BagPad,Panel.Y+(Hud.Small ? 8 : HudLayout.BagPad),Panel.Z-2*HudLayout.BagPad,24);
	public Vector4 Close=>HasClose ? new(TitleRow.X+TitleRow.Z-24,TitleRow.Y,24,24) : default;
	// Rule, gap, title, gap, rule, then the close button: the title is centred between the row start and the close.
	public Vector4 Title(float textWidth)
	{
		float end=HasClose ? Close.X-8 : TitleRow.X+TitleRow.Z,width=MathF.Min(MathF.Max(0,textWidth),end-TitleRow.X);
		return new(TitleRow.X+(end-TitleRow.X-width)/2,TitleRow.Y,width,TitleRow.W);
	}
	public Vector4 LeftRule(float textWidth)
	{
		Vector4 title=Title(textWidth);return new(TitleRow.X,TitleRow.Y+TitleRow.W/2,MathF.Max(0,title.X-8-TitleRow.X),1);
	}
	public Vector4 RightRule(float textWidth)
	{
		Vector4 title=Title(textWidth);float start=title.X+title.Z+8,end=HasClose ? Close.X-8 : TitleRow.X+TitleRow.Z;
		return new(start,TitleRow.Y+TitleRow.W/2,MathF.Max(0,end-start),1);
	}
	public float GridBottom=>Slot(27).Y+Slot(27).W;
	public Vector4 Footer=>new(Panel.X+HudLayout.BagPad,GridBottom+MathF.Max(0,(Panel.Y+Panel.W-GridBottom-18)/2),Panel.Z-2*HudLayout.BagPad,18);
	public Vector4 CoinIcon=>new(Footer.X,Footer.Y+1,16,16);
	public Vector4 Coins=>new(Footer.X+20,Footer.Y,Footer.Z*.6f-20,Footer.W);
	public Vector4 Capacity=>new(Footer.X+Footer.Z*.6f,Footer.Y,Footer.Z*.4f,Footer.W);
	public Vector4 PagePrevious=>new(Footer.X,Footer.Y-2,24,22);
	public Vector4 PageNext=>new(Footer.X+Footer.Z-24,Footer.Y-2,24,22);
	public Vector4 PageText=>new(Footer.X+30,Footer.Y,Footer.Z-60,Footer.W);
	// RsBag: a 34 unit icon in a 44 unit well, and the count badge in the top-left corner.
	public Vector4 Icon(int index)
	{
		Vector4 cell=Slot(index);float size=MathF.Round(cell.W*34/44);return new(cell.X+(cell.Z-size)/2,cell.Y+(cell.W-size)/2,size,size);
	}
	public Vector4 Count(int index)
	{
		Vector4 cell=Slot(index);return new(cell.X+4,cell.Y+1,MathF.Max(0,cell.Z-8),16);
	}
}
// RsInventory's use-mode banner: the armed item and an Esc cancel, beneath the XP pill and the combat target frame.
public readonly record struct UsePillLayout(Vector4 Panel,Vector4 Icon,Vector4 Text,Vector4 Cancel)
{
	public const float Height=40,CancelWidth=104,CancelHeight=26;
	public static UsePillLayout For(HudLayout hud,float textWidth)
	{
		// Centred over the world left of the compact backpack sheet, then pushed below whatever top furniture it meets.
		float right=hud.Compact ? hud.Sidebar.X-8 : hud.Width-8,width=MathF.Min(10+28+10+MathF.Max(0,textWidth)+10+CancelWidth+8,right-8);
		Vector4 target=hud.CombatTarget;
		Vector4 panel=new(8+(right-8-width)/2,target.Y+target.W+8,width,Height);
		Vector4[] above={hud.XpPill,target,hud.Vitals,hud.Map,hud.Status,hud.Region,hud.Objective};
		for(bool moved=true;moved;)
		{
			moved=false;
			foreach(Vector4 other in above)if(other.Z>0 && other.W>0 && panel.X<other.X+other.Z && other.X<panel.X+panel.Z && panel.Y<other.Y+other.W && other.Y<panel.Y+panel.W){panel.Y=other.Y+other.W+8;moved=true;}
		}
		Vector4 cancel=new(panel.X+panel.Z-8-CancelWidth,panel.Y+(Height-CancelHeight)/2,CancelWidth,CancelHeight);
		return new(panel,new(panel.X+10,panel.Y+6,28,28),new(panel.X+48,panel.Y,MathF.Max(0,cancel.X-10-panel.X-48),Height),cancel);
	}
}
public static class InventoryUiLogic
{
	public static string EquipmentFeedback(string feedback,Func<string,string?> itemName)
	{
		string prefix=feedback.StartsWith("Equipped ",StringComparison.Ordinal) ? "Equipped " : feedback.StartsWith("Unequipped ",StringComparison.Ordinal) ? "Unequipped " : "";
		if(prefix.Length==0 || !feedback.EndsWith(".",StringComparison.Ordinal))return feedback;
		string id=feedback[prefix.Length..^1];string? name=itemName(id);
		return string.IsNullOrEmpty(name) || name==id ? feedback : prefix+name+".";
	}
	public static ContextMenuLayout ContextPanel(Vector2 pointer,int rows,Vector2 viewport,float width=284,int titleLines=1,int actionLines=1,int scroll=0,int hintRows=0)
	{
		float header=12+22*Math.Max(1,titleLines)+(hintRows>0 ? 8+16*hintRows : 0),row=10+20*Math.Max(1,actionLines);
		int maximum=Math.Max(1,(int)((viewport.Y-16-header-4)/row));bool more=rows>maximum;float footer=more ? 20 : 0;
		int visible=Math.Min(rows,Math.Max(1,(int)((viewport.Y-16-header-footer-4)/row)));
		scroll=Math.Clamp(scroll,0,Math.Max(0,rows-visible));
		Vector4 panel=ClampPopup(pointer,new(MathF.Min(width,viewport.X-16),header+visible*row+footer+4),viewport);
		return new(panel,header,row,scroll,visible,footer);
	}
	public static readonly string[] ItemOrder={"bronze_axe","bronze_pickaxe","bronze_sword","log","ore","coin","copper_bar","copper_sword","bread","tempered_sword","warden_blade","ranger_hood","ranger_body","ranger_legs","ranger_boots"};
	public static bool IsKnown(string item) => Array.IndexOf(ItemOrder,item)>=0;
	public static bool IsWeapon(string item) => item is "bronze_axe" or "bronze_pickaxe" or "bronze_sword" or "copper_sword" or "tempered_sword" or "warden_blade";
	public static bool IsEquipment(string item) => IsWeapon(item) || item is "ranger_hood" or "ranger_body" or "ranger_legs" or "ranger_boots";
	public static bool IsFood(string item) => AdventureUiLogic.IsFood(item);
	public static int SlotCount(IReadOnlyDictionary<string,int> inventory)
	{
		long count=0;
		foreach(string item in ItemOrder) if(inventory.TryGetValue(item,out int amount) && amount>0) count+=item=="coin" ? 1 : amount;
		return (int)Math.Min(int.MaxValue,count);
	}
	public static List<BackpackSlot> Slots(IReadOnlyDictionary<string,int> inventory,int offset=0,int limit=10000)
	{
		List<BackpackSlot> result=new();
		foreach(string item in ItemOrder)
		{
			if (!inventory.TryGetValue(item,out int count) || count<=0) continue;
			int physical=item=="coin" ? 1 : count;
			if(offset>=physical) {offset-=physical;continue;}
			int take=Math.Min(physical-offset,limit-result.Count);offset=0;
			for(int i=0;i<take;i++) result.Add(new(item,item=="coin" ? count : 1));
			if(result.Count>=limit) break;
		}
		return result;
	}
	public static List<BackpackSlot> DisplaySlots(IReadOnlyDictionary<string,int> inventory,string[]? placement,int page)
	{
		List<BackpackSlot> result;
		if(placement==null) result=Slots(inventory,page*28,28);
		else if(page==0)
		{
			result=new(28);foreach(string item in placement) result.Add(new(item,item.Length==0 ? 0 : item=="coin" && inventory.TryGetValue(item,out int coins) ? coins : 1));
		}
		else
		{
			Dictionary<string,int> remaining=new();foreach(var pair in inventory) remaining[pair.Key]=pair.Value;
			foreach(string item in placement) if(item.Length>0 && remaining.TryGetValue(item,out int count)) remaining[item]=item=="coin" ? 0 : count-1;
			result=Slots(remaining,(page-1)*28,28);
		}
		while(result.Count<28) result.Add(new("",0));return result;
	}
	public static BackpackLayout Layout(float width,float height)
	{
		HudLayout layout=HudLayout.Calculate(width,height);
		return new(layout);
	}
	public static Vector4 ClampPopup(Vector2 pointer,Vector2 popup,Vector2 viewport)
	{
		float width=MathF.Min(popup.X,viewport.X),height=MathF.Min(popup.Y,viewport.Y);
		return new(Math.Clamp(pointer.X,0,MathF.Max(0,viewport.X-width)),Math.Clamp(pointer.Y,0,MathF.Max(0,viewport.Y-height)),width,height);
	}
	public static bool WorldInputAllowed(bool menuOpen,bool consumed) => !menuOpen && !consumed;
	public static bool CloseContextOnResize(bool menuOpen,Vector2 previousSize,Vector2 currentSize) => menuOpen && previousSize!=currentSize;
	public static Vector4 ContextTextRect(Vector4 panel,int row,float header=34,float rowHeight=30)=>row<0 ? new(panel.X+12,panel.Y+6,panel.Z-24,header-10) : new(panel.X+16,panel.Y+header+4+row*rowHeight,panel.Z-32,rowHeight-6);
}
