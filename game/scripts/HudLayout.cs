using System;
using System.Collections.Generic;
using System.Numerics;

public readonly record struct HudLayout(float Width,float Height,Vector4 Sidebar,float Header,float SlotSize,float Pitch)
{
	private const float NormalMargin=12,NormalMapSize=144,MapTitleHeight=18,StatusGap=6,StatusHeight=18,NormalHeader=80,NormalSlot=42,NormalGap=4,NormalFooter=40,DockGap=12;
	// Ember forge ribbon (RsRibbon): 40 unit buttons in a 52 unit column, seven panels, a rule, then Close all and Hide UI
	public const float RibbonWidth=52,RibbonButton=40,RibbonGap=4,RibbonPad=6,RibbonRule=13,RibbonDockGap=8;
	public const int RibbonButtons=9;
	public const float RibbonHeight=RibbonPad*2+RibbonButtons*RibbonButton+(RibbonButtons-1)*RibbonGap+RibbonRule-RibbonGap;
	public const float MinimumDesktopHeight=2*NormalMargin+NormalMapSize+MapTitleHeight+StatusGap+StatusHeight+DockGap+NormalHeader+7*NormalSlot+6*NormalGap+NormalFooter;
	public bool Small=>Height<400;
	public bool Tiny=>Width<560 || Height<320;
	public bool Compact=>Height<MinimumDesktopHeight;
	// The ribbon replaces the dock tabs only where the desktop backpack is docked; compact and tiny keep their tab row.
	public bool HasRibbon=>!Compact && !Tiny;
	public static HudLayout Calculate(float width,float height)
	{
		width=MathF.Max(320,width);height=MathF.Max(180,height);
		bool compact=height<MinimumDesktopHeight,small=height<400,ribbon=!compact && !(width<560 || height<320);float margin=compact ? 8 : NormalMargin;
		// Ember title row (RsBag): pad, 24 unit row, gap. The tab row without a ribbon keeps the old header; the tier threshold above keeps it too.
		float panelWidth=compact ? 212 : 224,gap=small ? 2 : NormalGap,header=ribbon || compact ? (small ? 40 : BagHeader) : NormalHeader,footer=compact ? 26 : NormalFooter;
		float available=height-2*margin-(compact ? 36 : 0);
		float slot=MathF.Min(compact ? 32 : NormalSlot,MathF.Floor((available-header-footer-6*gap)/7));
		slot=MathF.Max(16,slot);float panelHeight=header+7*slot+6*gap+footer;
		float right=width-margin-(ribbon ? RibbonWidth+RibbonDockGap : 0);
		return new(width,height,new(right-panelWidth,height-margin-(compact ? 36 : 0)-panelHeight,panelWidth,panelHeight),header,slot,slot+gap);
	}
	// RsBag fills the panel with four columns of 51x44 wells; a well keeps that ratio where the panel is wider.
	public const float BagPad=12,BagHeader=44;
	public float SlotGap=>Pitch-SlotSize;
	public float SlotWidth=>MathF.Min(MathF.Floor((Sidebar.Z-2*BagPad-3*SlotGap)/4),MathF.Round(SlotSize*51/44));
	public Vector4 Slot(int index)=>new(Sidebar.X+(Sidebar.Z-(4*SlotWidth+3*SlotGap))/2+(index%4)*(SlotWidth+SlotGap),Sidebar.Y+Header+(index/4)*Pitch,SlotWidth,SlotSize);
	public Vector4 Ribbon=>HasRibbon ? new(Width-NormalMargin-RibbonWidth,Height-NormalMargin-RibbonHeight,RibbonWidth,RibbonHeight) : default;
	// 0 Backpack, 1 Skills, 2 Gear, 3 Journal, 4 Party, 5 Atlas, 6 Game menu, 7 Close all, 8 Hide UI (mockup order)
	public Vector4 RibbonSlot(int index)
	{
		if(index<0 || index>=RibbonButtons)throw new ArgumentOutOfRangeException(nameof(index));
		if(!HasRibbon)return default;
		Vector4 ribbon=Ribbon;float y=ribbon.Y+RibbonPad+index*(RibbonButton+RibbonGap)+(index>=7 ? RibbonRule-RibbonGap : 0);
		return new(ribbon.X+RibbonPad,y,RibbonButton,RibbonButton);
	}
	public Vector4 RibbonDivider {get {if(!HasRibbon)return default;Vector4 last=RibbonSlot(6);return new(Ribbon.X+11,last.Y+last.W+(RibbonRule-1)/2,30,1);}}
	public Vector4 Tab(int index)
	{
		if(HasRibbon)return RibbonSlot(index switch {0=>0,1=>1,2=>3,3=>2,_=>throw new ArgumentOutOfRangeException(nameof(index))});
		float bag=Compact ? 36 : 44,skills=Compact ? 44 : 48,y=Compact ? Height-36 : Sidebar.Y+8,x=Sidebar.X+12;
		return index switch {0=>new(x,y,bag,28),1=>new(x+bag+4,y,skills,28),2=>new(x+bag+skills+8,y,56,28),3=>new(x+bag+skills+68,y,40,28),_=>throw new ArgumentOutOfRangeException(nameof(index))};
	}
	public Vector4 Equipment=>new(Vitals.X+8,Vitals.Y+8,32,32);
	public Vector4 HealthBar=>new(Vitals.X+48,Vitals.Y+42,Vitals.Z-60,6);
	// The run toggle is the minimap's run-energy gem (RsMinimap sockets).
	public Vector4 RunControl=>MinimapLayout.For(this).RunButton;
	// The XP pill takes the mockup's top-centre spot; the combat target frame sits directly beneath it.
	public Vector4 CombatTarget=>Tiny ? new(8,8,112,35) : new((Width-156)/2,(Compact ? 8 : 12)+XpPillHeight+8,156,35);
	public const float XpPillWidth=340,XpPillHeight=46,XpPillMinimum=220;
	public Vector4 XpPill
	{
		get
		{
			if(Tiny)return default;
			float top=Compact ? 8 : 12,left=Objective.X+Objective.Z+12,right=Vitals.X-12,width=MathF.Min(XpPillWidth,right-left);
			if(width<XpPillMinimum)return default;
			return new(Math.Clamp((Width-width)/2,left,right-width),top,width,XpPillHeight);
		}
	}
	// Name, weapon socket and exact HP; the run row moved onto the minimap's gem.
	// Desktop narrows from 212 so the XP pill stays centred beside the wider ring.
	public const float VitalsHeight=56,VitalsWidth=200,CompactVitalsWidth=180;
	public Vector4 Vitals=>new(Map.X-8-(Compact ? CompactVitalsWidth : VitalsWidth),Compact ? 8 : 12,Compact ? CompactVitalsWidth : VitalsWidth,VitalsHeight);
	// Desktop shrinks the ring towards the fit boundary so the status row and gap still clear the docked backpack.
	public float MinimapScale=>Compact || Tiny ? MinimapLayout.ScaleFor(Compact,Tiny) : MathF.Min(MinimapLayout.ScaleFor(false,false),(Sidebar.Y-DockGap-StatusHeight-StatusGap-NormalMargin)/MinimapLayout.Height);
	// The forged ring's 236x204 box; the desktop fit boundary above still uses the approved map stack.
	public Vector4 Map {get {float s=MinimapScale;return new(Width-(Compact ? 8 : NormalMargin)-MinimapLayout.Width*s,Compact ? 8 : NormalMargin,MinimapLayout.Width*s,MinimapLayout.Height*s);}}
	public Vector4 Status=>new(Map.X-68,Map.Y+Map.W+StatusGap,Map.Z+68,StatusHeight);
	// Boards docked to the right edge start below the status line so it never peeks out above them.
	// Compact and tiny HUDs hide the map and status while a board is open, so they reserve nothing.
	public float DockedTop=>Compact || Tiny ? 0 : Status.Y+Status.W+4;
	// Desktop follows RsQuest: a 330 unit rail with the region name above it; compact keeps the approved 260 unit box.
	public const float TrackerWidth=330,TrackerMaximum=184;
	public Vector4 Region=>Tiny ? default : new(Compact ? 8 : NormalMargin,Compact ? 8 : NormalMargin,MathF.Min(260,MathF.Max(160,Vitals.X-24)),28);
	public Vector4 Objective=>Tiny ? default : Compact ? new(Region.X,Region.Y+Region.W+8,Region.Z,72) : new(Region.X,Region.Y+Region.W+6,MathF.Min(TrackerWidth,MathF.Max(Region.Z,Vitals.X-24)),TrackerMaximum);
	// Desktop is RsChat's 500x236 board plus the 4 unit outline the skin draws inward (was 500x210).
	public Vector4 Bottom {get {float width=MathF.Min(Compact ? 512 : 508,Compact ? Width-Sidebar.Z-32 : Sidebar.X-2*NormalMargin),height=Compact ? 123 : 244;return new(Compact ? 8 : 12,Height-(Compact ? 8 : 12)-height,width,height);}}
	public Vector4 Detail=>new(MathF.Max(8,(Width-MathF.Min(520,Width-16))/2),MathF.Max(8,(Height-MathF.Min(560,Height-16))/2),MathF.Min(520,Width-16),MathF.Min(560,Height-16));
	public Vector4 Content=>new(Detail.X+16,Detail.Y+44,Detail.Z-32,Detail.W-60);
	public Vector4 Session=>new(MathF.Max(8,(Width-MathF.Min(460,Width-24))/2),MathF.Max(8,(Height-236)/2),MathF.Min(460,Width-24),MathF.Min(236,Height-16));
	public Vector4 SessionToggle=>HasRibbon ? RibbonSlot(6) : HeaderToggle;
	// Without a ribbon, Party, Menu and Stop share a row above the dock tabs, so RsChat's header keeps only its tabs (was the chat header on compact).
	private Vector4 HeaderToggle=>new(Sidebar.X+104,Height-72,52,24);
	public Vector4 Control(int index)
	{
		Vector4 panel=Session;float h=32,pad=16,gap=8;
		if(index==0)return new(panel.X+pad,panel.Y+panel.W-2*h-gap-pad,panel.Z-2*pad,h);
		if(index==3)return new(HeaderToggle.X+56,HeaderToggle.Y,44,24);
		float w=(panel.Z-2*pad-gap)/2;
		return new(panel.X+pad+(index==2 ? w+gap : 0),panel.Y+panel.W-h-pad,w,h);
	}
	public Vector4 SkillRow(int index)=>new(Content.X,Content.Y+index*36,Content.Z,32);
	public Vector4 SkillDetails=>new(Content.X,Content.Y+152,Content.Z,MathF.Max(80,Content.W-152));
	public static float HealthFill(int hp,int maximum)=>maximum<=0 ? 0 : Math.Clamp((float)hp/maximum,0,1);
	public static bool ShowWorldLabel(int target,int hovered,bool activeCombat=false)=>target==hovered || activeCombat;
	public static string ObjectiveCopy(int stage)=>stage switch {0=>"Repair Willowmere\nBring 5 logs to Elowen.",1=>"Prepare a blade\nForge a copper sword.",2=>"Clear the mire\nDefeat the Mire Warden.",3=>"Return to Elowen\nClaim your protector reward.",_=>"Village protector\nSupply orders await."};
}

public enum TrackerRowState {Done,Current,Upcoming}
public readonly record struct TrackerRow(string Text,string Hint,TrackerRowState State);
// RsQuest story tracker over the game's real story stages; it never invents steps beyond them.
public static class QuestTracker
{
	public const string MainStory="A Light in the Mire";
	public const int MainStages=4;
	public static string Heading(bool connected,bool mainStory,int stage,string localTitle)=>!connected || mainStory && stage<MainStages ? MainStory : mainStory ? HudLayout.ObjectiveCopy(stage).Split('\n')[0] : localTitle;
	public static List<TrackerRow> Rows(bool connected,bool mainStory,int stage,string goalTitle,string goalHint,bool compact)
	{
		if(!connected)return new(){new("Offline","Reconnect to continue your adventure.",TrackerRowState.Current)};
		TrackerRow current=new(goalTitle,goalHint,TrackerRowState.Current);
		if(compact || !mainStory || stage<0 || stage>=MainStages)return new(){current};
		List<TrackerRow> rows=new();
		for(int i=0;i<MainStages;i++)rows.Add(i==stage ? current : new(HudLayout.ObjectiveCopy(i).Split('\n')[0],"",i<stage ? TrackerRowState.Done : TrackerRowState.Upcoming));
		return rows;
	}
	// Vertical metrics of the tracker body; desktop follows the mockup's 15/19 rows and 13 unit hint.
	public readonly record struct Metrics(float Pad,float Kicker,float Title,float TitleGap,float Row,float Hint,float RowGap,float Bottom,float Font,float HintFont,float TitleFont);
	public static Metrics For(bool compact)=>compact ? new(5,0,18,3,17,16,3,5,13,12,15) : new(10,16,26,6,19,17,5,12,15,13,19);
	public static float Height(IReadOnlyList<TrackerRow> rows,bool compact)
	{
		Metrics m=For(compact);float height=m.Pad+m.Kicker+m.Title+m.TitleGap+m.Bottom;
		for(int i=0;i<rows.Count;i++)height+=m.Row+(rows[i].Hint.Length>0 ? m.Hint : 0)+(i>0 ? m.RowGap : 0);
		return height;
	}
	public static Vector4 Rect(HudLayout hud,IReadOnlyList<TrackerRow> rows)
	{
		Vector4 limit=hud.Objective;if(limit.Z<=0)return default;
		return new(limit.X,limit.Y,limit.Z,MathF.Min(limit.W,Height(rows,hud.Compact)));
	}
}

// Client-only shortcuts from the Ember port (decision 2): B, G, P, Esc for the menu, Shift+Esc, F10.
public static class HudShortcuts
{
	public static bool Typing(bool chatCaptured,bool nameEditing,bool keyboardFocus)=>chatCaptured || nameEditing || keyboardFocus;
	public static bool CloseAll(bool escape,bool shift,bool typing)=>escape && shift && !typing;
	// Esc opens the menu only when no layer was open at the start of the frame, so closing a layer never reopens the menu.
	public static bool OpensMenu(bool escape,bool shift,bool typing,bool layerOpen,bool hidden)=>escape && !shift && !typing && !layerOpen && !hidden;
	public static bool Panel(bool pressed,bool typing,bool hidden)=>pressed && !typing && !hidden;
	public static bool ToggleHidden(bool pressed,bool typing)=>pressed && !typing;
	// While the UI is hidden only the restore button belongs to the HUD; everything else is world.
	public static bool PointerOnHud(bool hidden,bool overRestore,bool overVisibleHud)=>hidden ? overRestore : overVisibleHud;
	public static Vector4 RestoreButton(HudLayout hud)=>new(hud.Width-12-40,hud.Height-12-40,40,40);
	public static Vector4 HiddenToast(HudLayout hud,float width)=>new((hud.Width-width)/2,18,width,28);
}
