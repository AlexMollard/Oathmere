using System;
using System.Numerics;

public readonly record struct WardrobeLayout(Vector4 Panel,Vector4 GearButton)
{
	public float Step=>MathF.Min(42,(Panel.W-94)/5);
	public Vector4 Close=>new(Panel.X+Panel.Z-52,Panel.Y+7,44,22);
	public Vector4 Slot(int index)=>new(Panel.X+10,Panel.Y+36+index*Step,Panel.Z-20,Step-3);
	public Vector4 Appearance=>new(Panel.X+10,Panel.Y+Panel.W-52,Panel.Z-20,21);
	public Vector4 Supplies=>new(Panel.X+10,Panel.Y+Panel.W-27,Panel.Z-20,21);
	public Vector4 Choice(int index)=>new(Panel.X+10,Panel.Y+36+index*MathF.Min(34,(Panel.W-102)/6),Panel.Z-20,MathF.Min(29,(Panel.W-102)/6-3));
	public Vector4 Apply=>new(Panel.X+10,Panel.Y+Panel.W-30,(Panel.Z-25)/2,23);
	public Vector4 Cancel=>new(Apply.X+Apply.Z+5,Apply.Y,Apply.Z,Apply.W);
}
public static class WardrobeUiLogic
{
	public static WardrobeLayout Layout(float width,float height)
	{
		HudLayout hud=HudLayout.Calculate(width,height);float w=MathF.Min(278,hud.Sidebar.X-24),h=MathF.Min(334,height-16);
		return new(new(8,8,w,h),new(hud.Sidebar.X+hud.Sidebar.Z-60,hud.Sidebar.Y+5,50,21));
	}
	public static bool CanEquip(string item,string slot)=>slot.Length>0 && AvatarRules.EquipmentSlot(item)==slot;
}
