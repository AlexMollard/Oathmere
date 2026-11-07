using System;
using System.Collections.Generic;
using System.Numerics;

public readonly record struct BackpackSlot(string Item,int Count);
public readonly record struct BackpackLayout(Vector4 Panel,float Cell)
{
	public Vector4 Slot(int index) => new(Panel.X+12+(index%4)*(Panel.Z-24)/4,Panel.Y+108+(index/4)*Cell,(Panel.Z-24)/4-3,Cell-3);
	public Vector4 Weapon => new(Panel.X+12,Panel.Y+70,22,22);
}
public static class InventoryUiLogic
{
	public static readonly string[] ItemOrder={"bronze_axe","bronze_pickaxe","bronze_sword","log","ore","coin"};
	public static bool IsKnown(string item) => Array.IndexOf(ItemOrder,item)>=0;
	public static bool IsWeapon(string item) => item is "bronze_axe" or "bronze_pickaxe" or "bronze_sword";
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
	public static BackpackLayout Layout(float width,float height)
	{
		float cell=Math.Clamp((height*.76f-138)/7,16,40);
		float panelWidth=MathF.Max(184,cell*4+24);
		return new(new(width-8-panelWidth,8,panelWidth,132+7*cell),cell);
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
