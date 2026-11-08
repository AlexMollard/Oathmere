using System;
using System.Numerics;

public readonly record struct HudLayout(float Width,float Height,Vector4 Sidebar,float Header,float SlotSize,float Pitch)
{
	public bool Small=>Height<400;
	public bool Compact=>Height<570;
	public static HudLayout Calculate(float width,float height)
	{
		width=MathF.Max(320,width);height=MathF.Max(180,height);
		float panelWidth=MathF.Min(width*.44f,height>=570 ? 224 : height>=400 ? 208 : 180);
		float header=height>=570 ? 170 : height>=400 ? 142 : 100,slot=height>=570 ? 40 : height>=400 ? 34 : 26,pitch=height>=570 ? 44 : height>=400 ? 38 : 27;
		if(height<320) {header=88;slot=MathF.Max(6,MathF.Floor((height-16-header-22-6)/7));pitch=slot+1;}
		float panelHeight=header+6*pitch+slot+(height<400 ? 16 : 26);
		return new(width,height,new(width-8-panelWidth,8,panelWidth,MathF.Min(height-16,panelHeight)),header,slot,pitch);
	}
	public Vector4 Slot(int index)=>new(Sidebar.X+(Sidebar.Z-(3*Pitch+SlotSize))/2+(index%4)*Pitch,Sidebar.Y+Header+(index/4)*Pitch,SlotSize,SlotSize);
	public Vector4 Tab(int index) {float w=(Sidebar.Z-32)/3;return new(Sidebar.X+12+index*(w+4),Sidebar.Y+Header-26,w,22);}
	public Vector4 Equipment {get {float size=Small ? 22 : Compact ? 30 : 36;return new(Sidebar.X+12,Sidebar.Y+(Small ? 46 : Compact ? 58 : 76),size,size);}}
	public Vector4 HealthBar=>new(Sidebar.X+12,Sidebar.Y+(Small ? 36 : Compact ? 44 : 52),Sidebar.Z-24,Small ? 5 : 8);
	public Vector4 Content=>new(Sidebar.X+12,Sidebar.Y+Header+4,Sidebar.Z-24,MathF.Max(0,Sidebar.W-Header-12));
	public Vector4 Map {get {float size=Small ? 80 : Compact ? 100 : 128;size=MathF.Min(size,(Sidebar.X-24)*.65f);return new(8,8,size,size+18);}}
	public Vector4 Region {get {Vector4 map=Map;float w=MathF.Min(220,Sidebar.X-map.X-map.Z-24);return w>=110 ? new(map.X+map.Z+8,8,w,48) : new(8,map.Y+map.W+6,MathF.Max(0,Sidebar.X-24),32);}}
	public Vector4 Objective {get {Vector4 region=Region;return new(region.X,region.Y+region.W+6,region.Z,Small ? 58 : 64);}}
	public Vector4 Bottom=>new(8,Height-8-(Compact ? 80 : 94),MathF.Min(MathF.Min(460,Width*.45f),Sidebar.X-24),Compact ? 80 : 94);
	public Vector4 Control(int index)
	{
		Vector4 panel=Bottom;float space=panel.Z-28,name=space*.31f,reconnect=space*.25f,disconnect=space*.25f;
		float x=panel.X+8+(index==0 ? 0 : index==1 ? name+4 : index==2 ? name+reconnect+8 : name+reconnect+disconnect+12);
		float w=index==0 ? name : index==1 ? reconnect : index==2 ? disconnect : space-name-reconnect-disconnect;
		return new(x,panel.Y+panel.W-30,w,22);
	}
	public Vector4 SkillRow(int index) {Vector4 content=Content;float step=Small ? 23 : 32;return new(content.X,content.Y+index*step,content.Z,step-3);}
	public Vector4 SkillDetails {get {Vector4 content=Content;float y=4*(Small ? 23 : 32)+8;return new(content.X,content.Y+y,content.Z,MathF.Max(0,content.W-y));}}
	public static float HealthFill(int hp,int maximum)=>maximum<=0 ? 0 : Math.Clamp((float)hp/maximum,0,1);
	public static bool ShowWorldLabel(int target,int hovered,bool activeCombat=false)=>target==hovered || activeCombat;
	public static string ObjectiveCopy(int stage)=>stage switch {0=>"Repair Willowmere\nBring 5 logs to Elowen.",1=>"Prepare a blade\nForge a copper sword.",2=>"Clear the mire\nDefeat the Mire Warden.",3=>"Return to Elowen\nClaim your protector reward.",_=>"Village protector\nSupply orders await."};
}
