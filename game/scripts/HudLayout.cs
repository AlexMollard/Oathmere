using System;
using System.Numerics;

public readonly record struct HudLayout(float Width,float Height,Vector4 Sidebar,float Header,float SlotSize,float Pitch)
{
	private const float NormalMargin=12,NormalMapSize=144,MapTitleHeight=18,StatusGap=6,StatusHeight=18,NormalHeader=80,NormalSlot=42,NormalGap=4,NormalFooter=40,DockGap=12;
	public const float MinimumDesktopHeight=2*NormalMargin+NormalMapSize+MapTitleHeight+StatusGap+StatusHeight+DockGap+NormalHeader+7*NormalSlot+6*NormalGap+NormalFooter;
	public bool Small=>Height<400;
	public bool Tiny=>Width<560 || Height<320;
	public bool Compact=>Height<MinimumDesktopHeight;
	public static HudLayout Calculate(float width,float height)
	{
		width=MathF.Max(320,width);height=MathF.Max(180,height);
		bool compact=height<MinimumDesktopHeight,small=height<400;float margin=compact ? 8 : NormalMargin;
		float panelWidth=compact ? 212 : 224,gap=small ? 2 : NormalGap,header=small ? 48 : compact ? 60 : NormalHeader,footer=compact ? 26 : NormalFooter;
		float available=height-2*margin-(compact ? 36 : 0);
		float slot=MathF.Min(compact ? 32 : NormalSlot,MathF.Floor((available-header-footer-6*gap)/7));
		slot=MathF.Max(16,slot);float panelHeight=header+7*slot+6*gap+footer;
		return new(width,height,new(width-margin-panelWidth,height-margin-(compact ? 36 : 0)-panelHeight,panelWidth,panelHeight),header,slot,slot+gap);
	}
	public Vector4 Slot(int index)=>new(Sidebar.X+(Sidebar.Z-(3*Pitch+SlotSize))/2+(index%4)*Pitch,Sidebar.Y+Header+(index/4)*Pitch,SlotSize,SlotSize);
	public Vector4 Tab(int index)
	{
		float bag=Compact ? 36 : 44,skills=Compact ? 44 : 48,y=Compact ? Height-36 : Sidebar.Y+8,x=Sidebar.X+12;
		return index switch {0=>new(x,y,bag,28),1=>new(x+bag+4,y,skills,28),2=>new(x+bag+skills+8,y,56,28),3=>new(x+bag+skills+68,y,40,28),_=>throw new ArgumentOutOfRangeException(nameof(index))};
	}
	public Vector4 Equipment=>new(Vitals.X+8,Vitals.Y+8,32,32);
	public Vector4 HealthBar=>new(Vitals.X+48,Vitals.Y+42,Vitals.Z-60,6);
	public Vector4 RunControl=>new(Vitals.X+8,Vitals.Y+52,Vitals.Z-16,22);
	public Vector4 CombatTarget=>Tiny ? new(8,8,112,35) : new((Width-156)/2,12,156,35);
	public Vector4 Vitals=>new(Map.X-8-(Compact ? 180 : 212),Compact ? 8 : 12,Compact ? 180 : 212,80);
	public Vector4 Map {get {float size=Compact ? 88 : NormalMapSize;return new(Width-(Compact ? 8 : NormalMargin)-size,Compact ? 8 : NormalMargin,size,size+MapTitleHeight);}}
	public Vector4 Status=>new(Map.X-68,Map.Y+Map.W+StatusGap,Map.Z+68,StatusHeight);
	public Vector4 Region=>Tiny ? default : new(Compact ? 8 : 12,Compact ? 8 : 12,MathF.Min(260,MathF.Max(160,Vitals.X-24)),28);
	public Vector4 Objective=>Tiny ? default : new(Region.X,Region.Y+Region.W+8,Region.Z,Compact ? 72 : 60);
	public Vector4 Bottom {get {float width=MathF.Min(Compact ? 512 : 568,Compact ? Width-Sidebar.Z-32 : Width-Sidebar.Z-48),height=Compact ? 123 : 210;return new(Compact ? 8 : 12,Height-(Compact ? 8 : 12)-height,width,height);}}
	public Vector4 Detail=>new(MathF.Max(8,(Width-MathF.Min(520,Width-16))/2),MathF.Max(8,(Height-MathF.Min(560,Height-16))/2),MathF.Min(520,Width-16),MathF.Min(560,Height-16));
	public Vector4 Content=>new(Detail.X+16,Detail.Y+44,Detail.Z-32,Detail.W-60);
	public Vector4 Session=>new(MathF.Max(8,(Width-MathF.Min(460,Width-24))/2),MathF.Max(8,(Height-236)/2),MathF.Min(460,Width-24),MathF.Min(236,Height-16));
	public Vector4 SessionToggle=>Tiny ? new(Sidebar.X+104,Height-72,52,24) : new(Bottom.X+(Compact ? MathF.Min(Bottom.Z,MathF.Max(340,Width*.42f)) : Bottom.Z)-108,Bottom.Y+4,52,24);
	public Vector4 Control(int index)
	{
		Vector4 panel=Session;float h=32,pad=16,gap=8;
		if(index==0)return new(panel.X+pad,panel.Y+panel.W-2*h-gap-pad,panel.Z-2*pad,h);
		if(index==3)return new(SessionToggle.X+56,SessionToggle.Y,44,24);
		float w=(panel.Z-2*pad-gap)/2;
		return new(panel.X+pad+(index==2 ? w+gap : 0),panel.Y+panel.W-h-pad,w,h);
	}
	public Vector4 SkillRow(int index)=>new(Content.X,Content.Y+index*36,Content.Z,32);
	public Vector4 SkillDetails=>new(Content.X,Content.Y+152,Content.Z,MathF.Max(80,Content.W-152));
	public static float HealthFill(int hp,int maximum)=>maximum<=0 ? 0 : Math.Clamp((float)hp/maximum,0,1);
	public static bool ShowWorldLabel(int target,int hovered,bool activeCombat=false)=>target==hovered || activeCombat;
	public static string ObjectiveCopy(int stage)=>stage switch {0=>"Repair Willowmere\nBring 5 logs to Elowen.",1=>"Prepare a blade\nForge a copper sword.",2=>"Clear the mire\nDefeat the Mire Warden.",3=>"Return to Elowen\nClaim your protector reward.",_=>"Village protector\nSupply orders await."};
}
