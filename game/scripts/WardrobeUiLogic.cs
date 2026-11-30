using System;
using System.Numerics;

public readonly record struct WardrobeLayout(Vector4 Panel,Vector4 GearButton)
{
	public bool Compact=>Panel.W<400;
	public float Padding=>Compact ? 12 : 16;
	public float Header=>Compact ? 42 : 64;
	public float Step=>MathF.Min(56,(Panel.W-Header-92)/5);
	public Vector4 Close=>new(Panel.X+Panel.Z-Padding-52,Panel.Y+Padding,52,Compact ? 26 : 30);
	public Vector4 Slot(int index)=>new(Panel.X+Padding,Panel.Y+Header+index*Step,Panel.Z-Padding*2,Step-(Compact ? 4 : 8));
	public Vector4 Appearance=>new(Panel.X+Padding,Panel.Y+Panel.W-88,Panel.Z-Padding*2,Compact ? 30 : 34);
	public Vector4 Supplies=>new(Panel.X+Padding,Panel.Y+Panel.W-48,Panel.Z-Padding*2,32);
	public Vector4 Choice(int index)
	{
		float step=MathF.Min(46,(Panel.W-132)/6);
		return new(Panel.X+Padding,Panel.Y+Header+index*step,Panel.Z-Padding*2,step-6);
	}
	public Vector4 PreviewHint=>new(Panel.X+Padding,Apply.Y-(Compact ? 6 : 10)-(Compact ? 42 : 54),Panel.Z-Padding*2,Compact ? 42 : 54);
	public Vector4 Apply=>new(Panel.X+Padding,Panel.Y+Panel.W-46,(Panel.Z-Padding*2-8)/2,Compact ? 30 : 32);
	public Vector4 Cancel=>new(Apply.X+Apply.Z+8,Apply.Y,Apply.Z,Apply.W);
}
public static class WardrobeUiLogic
{
	public static Vector2 PreviewCenter(WardrobeLayout layout,Vector2 viewport)
	{
		float left=layout.Panel.X,right=viewport.X-layout.Panel.X-layout.Panel.Z;
		return new(right>left ? layout.Panel.X+layout.Panel.Z+right/2 : left/2,viewport.Y/2);
	}
	public static WardrobeLayout Layout(float width,float height)
	{
		HudLayout hud=HudLayout.Calculate(width,height);
		bool compact=hud.Compact;
		float w=MathF.Min(compact ? 236 : 320,hud.Sidebar.X-24),h=MathF.Min(compact ? 360 : 450,height-16);
		return new(new(compact && width<900 ? 8 : MathF.Max(8,hud.Sidebar.X-w-8),MathF.Max(8,(height-h)/2),w,h),hud.Tab(3));
	}
	public static bool CanEquip(string item,string slot)=>slot.Length>0 && AvatarRules.EquipmentSlot(item)==slot;
}
