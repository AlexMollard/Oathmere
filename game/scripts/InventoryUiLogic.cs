using System;
using System.Collections.Generic;
using System.Numerics;

public readonly record struct BackpackSlot(string Item,int Count);
public readonly record struct BackpackLayout(Vector4 Panel,float Cell)
{
	public float Header=>Cell>=44 ? 170 : Cell>=38 ? 142 : Cell>=27 ? 100 : 88;
	public float SlotSize=>Cell>=44 ? 40 : Cell>=38 ? 34 : Cell>=27 ? 26 : Cell-1;
	public Vector4 Slot(int index) => new(Panel.X+(Panel.Z-(3*Cell+SlotSize))/2+(index%4)*Cell,Panel.Y+Header+(index/4)*Cell,SlotSize,SlotSize);
	public Vector4 Weapon {get {float size=Cell>=44 ? 36 : Cell>=38 ? 30 : 22;return new(Panel.X+12,Panel.Y+(Cell>=44 ? 76 : Cell>=38 ? 58 : 46),size,size);}}
}
public static class InventoryUiLogic
{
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
		return new(layout.Sidebar,layout.Pitch);
	}
	public static Vector4 ClampPopup(Vector2 pointer,Vector2 popup,Vector2 viewport)
	{
		float width=MathF.Min(popup.X,viewport.X),height=MathF.Min(popup.Y,viewport.Y);
		return new(Math.Clamp(pointer.X,0,MathF.Max(0,viewport.X-width)),Math.Clamp(pointer.Y,0,MathF.Max(0,viewport.Y-height)),width,height);
	}
	public static bool WorldInputAllowed(bool menuOpen,bool consumed) => !menuOpen && !consumed;
	public static bool CloseContextOnResize(bool menuOpen,Vector2 previousSize,Vector2 currentSize) => menuOpen && previousSize!=currentSize;
	public static Vector4 ContextTextRect(Vector4 panel,int row)=>row<0 ? new(panel.X+8,panel.Y+5,panel.Z-16,19) : new(panel.X+10,panel.Y+27+row*24,panel.Z-20,22);
}
