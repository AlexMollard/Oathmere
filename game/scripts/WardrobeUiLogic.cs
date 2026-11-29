using System;
using System.Numerics;

public readonly record struct WardrobeLayout(Vector4 Panel,Vector4 GearButton)
{
	public bool Compact=>Panel.W<400;
	public float Padding=>Compact ? 12 : 16;
	public float Header=>Compact ? 48 : 64;
	public float Step=>MathF.Min(56,(Panel.W-132)/5);
	public Vector4 Close=>new(Panel.X+Panel.Z-Padding-52,Panel.Y+Padding,52,Compact ? 26 : 30);
	public Vector4 Slot(int index)=>new(Panel.X+Padding,Panel.Y+Header+index*Step,Panel.Z-Padding*2,Step-8);
	public Vector4 Appearance=>new(Panel.X+Padding,Panel.Y+Panel.W-88,Panel.Z-Padding*2,Compact ? 30 : 34);
	public Vector4 Supplies=>new(Panel.X+Padding,Panel.Y+Panel.W-48,Panel.Z-Padding*2,32);
	public Vector4 Choice(int index)
	{
		float step=MathF.Min(46,(Panel.W-132)/6);
		return new(Panel.X+Padding,Panel.Y+Header+index*step,Panel.Z-Padding*2,step-6);
	}
	public Vector4 PreviewHint=>new(Panel.X+Padding,Panel.Y+Panel.W-84,Panel.Z-Padding*2,Compact ? 32 : 30);
	public Vector4 Apply=>new(Panel.X+Padding,Panel.Y+Panel.W-46,(Panel.Z-Padding*2-8)/2,Compact ? 30 : 32);
	public Vector4 Cancel=>new(Apply.X+Apply.Z+8,Apply.Y,Apply.Z,Apply.W);
}
public static class WardrobeUiLogic
{
	public static WardrobeLayout Layout(float width,float height)
	{
		HudLayout hud=HudLayout.Calculate(width,height);
		bool compact=height<570;
		float w=MathF.Min(compact ? 236 : 320,hud.Sidebar.X-24),h=MathF.Min(compact ? 360 : 450,height-16);
		return new(new(MathF.Max(8,hud.Sidebar.X-w-8),8,w,h),new(hud.Sidebar.X+hud.Sidebar.Z-66,hud.Sidebar.Y+10,56,compact ? 26 : 30));
	}
	public static bool CanEquip(string item,string slot)=>slot.Length>0 && AvatarRules.EquipmentSlot(item)==slot;
}
