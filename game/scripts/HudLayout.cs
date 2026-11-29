using System;
using System.Numerics;

public readonly record struct HudLayout(float Width,float Height,Vector4 Sidebar,float Header,float SlotSize,float Pitch)
{
	public bool Small=>Height<400;
	public bool Compact=>Height<570;
	public static HudLayout Calculate(float width,float height)
	{
		width=MathF.Max(320,width);height=MathF.Max(180,height);
		float margin=height<400 ? 8 : 12,panelWidth=MathF.Min(width*.44f,height>=570 ? 272 : height>=400 ? 232 : 184);
		float header=height>=570 ? 160 : height>=400 ? 136 : height>=340 ? 108 : height>=260 ? 88 : 70;
		float gap=height>=570 ? 6 : height>=400 ? 4 : height>=340 ? 3 : height>=260 ? 2 : 1,footer=height>=400 ? 28 : 20;
		float slot=MathF.Max(6,MathF.Min(height>=570 ? 48 : height>=400 ? 34 : 26,MathF.Floor((height-2*margin-header-footer-6*gap)/7))),pitch=slot+gap;
		float panelHeight=header+6*pitch+slot+footer;
		return new(width,height,new(width-margin-panelWidth,margin,panelWidth,panelHeight),header,slot,pitch);
	}
	public Vector4 Slot(int index)=>new(Sidebar.X+(Sidebar.Z-(3*Pitch+SlotSize))/2+(index%4)*Pitch,Sidebar.Y+Header+(index/4)*Pitch,SlotSize,SlotSize);
	public Vector4 Tab(int index) {float w=(Sidebar.Z-32)/3,h=Small ? 24 : 28;return new(Sidebar.X+12+index*(w+4),Sidebar.Y+Header-h-4,w,h);}
	public Vector4 Equipment {get {float size=Small ? 24 : Compact ? 28 : 32;return new(Sidebar.X+16,Sidebar.Y+(Small ? 50 : Compact ? 62 : 78),size,size);}}
	public Vector4 HealthBar=>new(Sidebar.X+16,Sidebar.Y+(Small ? 40 : Compact ? 49 : 62),Sidebar.Z-32,Small ? 6 : 9);
	public Vector4 Content=>new(Sidebar.X+12,Sidebar.Y+Header+4,Sidebar.Z-24,MathF.Max(0,Sidebar.W-Header-12));
	public Vector4 Map {get {float size=Small ? 80 : Compact ? 100 : 128;size=MathF.Min(size,(Sidebar.X-24)*.65f);return new(8,8,size,size+18);}}
	public Vector4 Region {get {Vector4 map=Map;float w=MathF.Min(220,Sidebar.X-map.X-map.Z-24);return w>=110 ? new(map.X+map.Z+8,8,w,48) : new(8,map.Y+map.W+6,MathF.Max(0,Sidebar.X-24),32);}}
	public Vector4 Objective {get {Vector4 region=Region;return new(region.X,region.Y+region.W+6,region.Z,Small ? 58 : 64);}}
	public Vector4 Bottom=>new(12,Height-12-(Small ? 86 : 116),MathF.Min(MathF.Min(480,Width*.52f),Sidebar.X-28),Small ? 86 : 116);
	public Vector4 Session=>new(Bottom.X,MathF.Max(8,Bottom.Y-(Small ? 156 : 188)),Bottom.Z,Small ? 148 : 180);
	public Vector4 SessionToggle=>new(Bottom.X+Bottom.Z-(Small ? 82 : 100),Bottom.Y+8,Small ? 74 : 88,Small ? 24 : 30);
	public Vector4 Control(int index)
	{
		Vector4 panel=Session;float h=Small ? 24 : 30,pad=12,gap=8;
		if(index==0)return new(panel.X+pad,panel.Y+panel.W-2*h-gap-pad,panel.Z-2*pad,h);
		if(index==3)return new(SessionToggle.X-84,SessionToggle.Y,76,SessionToggle.W);
		float w=(panel.Z-2*pad-gap)/2;
		return new(panel.X+pad+(index==2 ? w+gap : 0),panel.Y+panel.W-h-pad,w,h);
	}
	public Vector4 SkillRow(int index) {Vector4 content=Content;float step=Small ? 23 : 32;return new(content.X,content.Y+index*step,content.Z,step-3);}
	public Vector4 SkillDetails {get {Vector4 content=Content;float y=4*(Small ? 23 : 32)+8;return new(content.X,content.Y+y,content.Z,MathF.Max(0,content.W-y));}}
	public static float HealthFill(int hp,int maximum)=>maximum<=0 ? 0 : Math.Clamp((float)hp/maximum,0,1);
	public static bool ShowWorldLabel(int target,int hovered,bool activeCombat=false)=>target==hovered || activeCombat;
	public static string ObjectiveCopy(int stage)=>stage switch {0=>"Repair Willowmere\nBring 5 logs to Elowen.",1=>"Prepare a blade\nForge a copper sword.",2=>"Clear the mire\nDefeat the Mire Warden.",3=>"Return to Elowen\nClaim your protector reward.",_=>"Village protector\nSupply orders await."};
}
