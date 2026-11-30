using System;
using System.Numerics;

public readonly record struct PartyPanelLayout(Vector4 Button,Vector4 Panel)
{
	public static PartyPanelLayout Calculate(HudLayout hud,ChatLayout chat,bool empty=false)
	{
		float right=chat.Panel.X+chat.Panel.Z;
		Vector4 button=hud.Tiny ? new(hud.Sidebar.X+12,hud.SessionToggle.Y,84,24) : new(right-196,chat.Panel.Y+4,84,24);
		float x=right+8,width=MathF.Min(320,hud.Width-x-8);
		float wanted=empty ? 64 : 204;
		float y=hud.Compact ? hud.Map.Y+hud.Map.W+8 : MathF.Max(8,chat.Panel.Y-wanted-8);
		float height=MathF.Min(wanted,hud.Height-y-(hud.Compact ? 44 : 8));
		return new(button,new(x,y,width,height));
	}
}
