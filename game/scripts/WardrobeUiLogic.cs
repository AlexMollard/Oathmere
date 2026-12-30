using System;
using System.Collections.Generic;
using System.Numerics;

public readonly record struct WardrobeLayout(Vector4 Panel,Vector4 GearButton,Vector4 Board)
{
	public bool Compact=>Panel.W<400;
	public float Padding=>Compact ? 12 : 16;
	public float Header=>Compact ? 42 : 64;
	public float Step=>MathF.Min(56,(Panel.W-Header-92)/5);
	// Appearance and Elowen's supplies keep their approved panel; only the Gear board (RsGear) uses Board below.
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

	// RsGear board: title row, a stats column (tiles, try-from-backpack, supplies) and the paper doll (slots, Appearance).
	// 368 is the mockup's own height once WHEN HIT and OUTFIT are left out: 12+24+8, the 272 well, 8, a 32 button, 12.
	public const float MockupWidth=422,MockupHeight=368,DollColumnWidth=216,StatsColumnWidth=170,MinStatsWidth=120,TitleRowHeight=24;
	public const int Tries=3;
	public bool BoardNarrow=>Board.Z<400;
	public float BoardPad=>BoardNarrow ? 10 : 12;
	public float BoardGap=>BoardNarrow ? 8 : 12;
	public float BoardButton=>Board.W<MockupHeight ? 28 : 32;
	public Vector4 TitleRow=>new(Board.X+BoardPad,Board.Y+BoardPad,MathF.Max(0,Board.Z-2*BoardPad),TitleRowHeight);
	public Vector4 BoardClose=>new(TitleRow.X+TitleRow.Z-24,TitleRow.Y,24,24);
	// Rule, gap, title, gap, rule, then the close button, as on the backpack.
	public Vector4 Title(float textWidth)
	{
		float end=BoardClose.X-8,width=MathF.Min(MathF.Max(0,textWidth),MathF.Max(0,end-TitleRow.X));
		return new(TitleRow.X+(end-TitleRow.X-width)/2,TitleRow.Y,width,TitleRow.W);
	}
	public Vector4 LeftRule(float textWidth)
	{
		Vector4 title=Title(textWidth);return new(TitleRow.X,TitleRow.Y+TitleRow.W/2,MathF.Max(0,title.X-8-TitleRow.X),1);
	}
	public Vector4 RightRule(float textWidth)
	{
		Vector4 title=Title(textWidth);float start=title.X+title.Z+8;return new(start,TitleRow.Y+TitleRow.W/2,MathF.Max(0,BoardClose.X-8-start),1);
	}
	private float BodyTop=>TitleRow.Y+TitleRow.W+8;
	private float BodyBottom=>Board.Y+Board.W-BoardPad;
	public float StatsWidth=>MathF.Min(StatsColumnWidth,MathF.Max(MinStatsWidth,TitleRow.Z-BoardGap-DollColumnWidth));
	public Vector4 StatsColumn=>new(TitleRow.X,BodyTop,StatsWidth,MathF.Max(0,BodyBottom-BodyTop));
	public Vector4 DollColumn=>new(TitleRow.X+StatsWidth+BoardGap,BodyTop,MathF.Max(0,TitleRow.Z-StatsWidth-BoardGap),MathF.Max(0,BodyBottom-BodyTop));
	public Vector4 GearAppearance=>new(DollColumn.X,BodyBottom-BoardButton,DollColumn.Z,BoardButton);
	public Vector4 GearSupplies=>new(StatsColumn.X,BodyBottom-BoardButton,StatsColumn.Z,BoardButton);
	// Stats: a 2x2 grid of tiles where the column is wide enough, else four stacked rows (label left, value right).
	public bool StatGrid=>StatsColumn.Z>=160;
	public float StatHeight=>StatGrid ? 58 : Board.W<300 ? 22 : 26;
	public Vector4 Stat(int index)
	{
		Vector4 c=StatsColumn;
		if(StatGrid){float w=(c.Z-6)/2;return new(c.X+(index%2)*(w+6),c.Y+(index/2)*(StatHeight+6),w,StatHeight);}
		return new(c.X,c.Y+index*(StatHeight+4),c.Z,StatHeight);
	}
	public Vector4 TryHeading=>new(StatsColumn.X,Stat(3).Y+Stat(3).W+8,StatsColumn.Z,13);
	public float TrySize=>MathF.Floor(MathF.Min(48,(StatsColumn.Z-2*6)/Tries));
	public Vector4 Try(int index)=>new(StatsColumn.X+index*(TrySize+6),TryHeading.Y+TryHeading.W+6,TrySize,TrySize);
	public Vector4 TryHint {get {float top=Try(0).Y+TrySize+6;return new(StatsColumn.X,top,StatsColumn.Z,MathF.Max(0,GearSupplies.Y-8-top));}}
	// Paper doll: the eight slots by index into AvatarRules.Slots; the mockup's first corner stays empty.
	public Vector4 DollWell=>new(DollColumn.X,DollColumn.Y,DollColumn.Z,MathF.Max(0,GearAppearance.Y-8-DollColumn.Y));
	public const float DollLabel=14;
	public float DollCell=>MathF.Floor(Math.Clamp(MathF.Min((DollWell.Z-40)/3,(DollWell.W-16-66)/3),24,56));
	private static readonly (int Column,int Row)[] DollPlaces={(0,1),(2,1),(1,0),(1,1),(0,2),(1,2),(2,2),(2,0)};
	public static readonly int BodyPlace=Array.IndexOf(AvatarRules.Slots,"body");
	public Vector4 Doll(int index)
	{
		// The mockup sits the doll 10 from the well's top and 28 from its bottom; keep that bias as the well shrinks
		float c=DollCell,ox=DollWell.X+(DollWell.Z-(3*c+24))/2,oy=DollWell.Y+MathF.Round(MathF.Max(0,DollWell.W-(3*c+24+3*DollLabel))*10/38);
		var place=DollPlaces[index];return new(ox+place.Column*(c+12),oy+place.Row*(c+12+DollLabel),c,c);
	}
	public Vector4 DollSlotLabel(int index)
	{
		Vector4 cell=Doll(index);return new(cell.X-6,cell.Y+cell.W+1,cell.Z+12,DollLabel);
	}
	public Vector4 DollRing
	{
		get {Vector4 body=Doll(BodyPlace);float r=MathF.Round(DollCell*70/56);return new(body.X+body.Z/2-r,body.Y+body.W/2-r,r*2,r*2);}
	}
	public Vector4 DollVertical=>new(Doll(BodyPlace).X+DollCell/2,DollWell.Y+20,1,MathF.Max(0,DollWell.W-40));
	public Vector4 DollHorizontal=>new(Doll(BodyPlace).X+DollCell/2-(DollCell+4),Doll(BodyPlace).Y+DollCell/2,2*(DollCell+4),1);
}
public enum GearHintTone {Muted,Better,Worse,Same,Locked}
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
		// The Gear board sits beside the backpack: bottom-aligned with the desktop dock, centred beside the compact sheet.
		float bw=MathF.Max(0,MathF.Min(WardrobeLayout.MockupWidth,hud.Sidebar.X-16)),bh=MathF.Max(0,MathF.Min(WardrobeLayout.MockupHeight,height-16));
		float by=compact ? MathF.Max(8,(height-bh)/2) : MathF.Max(8,hud.Sidebar.Y+hud.Sidebar.W-bh);
		return new(new(compact && width<900 ? 8 : MathF.Max(8,hud.Sidebar.X-w-8),MathF.Max(8,(height-h)/2),w,h),hud.Tab(3),new(MathF.Max(8,hud.Sidebar.X-8-bw),by,bw,bh));
	}
	public static bool CanEquip(string item,string slot)=>slot.Length>0 && AvatarRules.EquipmentSlot(item)==slot;
	// Weapons in the backpack other than the wielded one, in the order given, at most three; nothing is invented.
	public static List<string> TryCandidates(IEnumerable<string> bagOrder,string wielded,Func<string,bool> isWeapon)
	{
		List<string> result=new();
		foreach(string item in bagOrder)if(item.Length>0 && item!=wielded && isWeapon(item) && !result.Contains(item) && result.Count<WardrobeLayout.Tries)result.Add(item);
		return result;
	}
	public static bool Locked(int requiredCombat,int combatLevel)=>combatLevel<requiredCombat;
	// Compares only the weapons' own damage from world.json; the server's hit formula is not sent to the client.
	public static (string Text,GearHintTone Tone) TryHint(string name,int damage,int requiredCombat,int combatLevel,int? wieldedDamage,bool hovered,bool anyCandidate)
	{
		if(!hovered)return (anyCandidate ? "Hover a weapon to compare. Click to wield it." : "Weapons in your backpack appear here.",GearHintTone.Muted);
		if(Locked(requiredCombat,combatLevel))return ($"{name} needs Combat {requiredCombat}. You're Combat {combatLevel}.",GearHintTone.Locked);
		if(wieldedDamage==null)return ($"{name}: damage {damage}. Click to wield.",GearHintTone.Better);
		int diff=damage-wieldedDamage.Value;
		return diff==0 ? ($"{name}: damage {damage}, same as now. Click to wield.",GearHintTone.Same) : ($"{name}: damage {damage} ({Delta(diff)}). Click to wield.",diff>0 ? GearHintTone.Better : GearHintTone.Worse);
	}
	// RsGear hover card for a worn piece: 12 pad, a 37 header (36 icon, name, subtitle), 8, description rows of 19, then a ruled footer of 18 rows.
	public const float CardWidth=260,CardPad=14,CardHeader=37,CardLine=19,CardFootLine=18;
	// Tiny viewports narrow the card so it still fits beside the doll's outer slots
	public static float CardWidthFor(Vector2 viewport)=>MathF.Min(CardWidth,MathF.Floor(viewport.X*.45f));
	public static float CardHeight(int descriptionLines,int footerLines,int nextRows=0)=>12+CardHeader+8+descriptionLines*CardLine+(footerLines>0 ? 17+footerLines*CardFootLine : 0)+NextHeight(nextRows)+12;
	// The card's subtitle carries the stat the game models for that piece; no hit formula is invented.
	public static string CardSubtitle(bool weapon,int damage,int block)=>weapon ? $"WIELDED - DAMAGE {damage}" : $"WORN - BLOCK {block}%"+(damage>0 ? $" / DAMAGE +{damage}" : "");
	// RsGear's "Next:" row: the weapon with the lowest Combat requirement above the wielded one's (the stronger on a tie); none past the last.
	public static string? NextWeapon(IEnumerable<(string Id,int RequiredCombat,int Damage)> weapons,int wieldedRequired)
	{
		(string Id,int RequiredCombat,int Damage)? best=null;
		foreach(var w in weapons)if(w.RequiredCombat>wieldedRequired && (best==null || w.RequiredCombat<best.Value.RequiredCombat || w.RequiredCombat==best.Value.RequiredCombat && w.Damage>best.Value.Damage))best=w;
		return best?.Id;
	}
	// The Next row wrapped by measure, with the bold name and requirement mapped onto the wrapped text (breaks drop the space they replace).
	public static (List<string> Rows,int NameStart,int NameLength,int RequiredStart,int RequiredLength) NextRows(string name,int required,float width,Func<string,float> measure)
	{
		string prefix="Next: ",text=prefix+name+" - wield at Combat "+required.ToString(System.Globalization.CultureInfo.InvariantCulture);
		List<string> rows=ChatUiLogic.WrapMeasured(text,width,measure);
		int[] map=new int[text.Length];int next=0,joined=0;
		foreach(string row in rows)
		{
			int start=text.IndexOf(row,next,StringComparison.Ordinal);if(start<0)start=next;
			for(int i=0;i<row.Length && start+i<map.Length;i++)map[start+i]=joined+i;
			next=start+row.Length;joined+=row.Length+1;
		}
		int nameEnd=prefix.Length+name.Length-1,reqStart=text.LastIndexOf(' ')+1;
		return (rows,map[prefix.Length],map[nameEnd]+1-map[prefix.Length],map[reqStart],map[text.Length-1]+1-map[reqStart]);
	}
	public const float NextLine=18,NextIcon=24;
	public static float NextHeight(int rows)=>rows>0 ? 8+1+8+MathF.Max(NextIcon,rows*NextLine) : 0;
	public static string CardFooter(int value,float weight,int requiredCombat)=>$"Value {value} coins / Weight {weight:0.#}"+(requiredCombat>1 ? $"\nRequires Combat {requiredCombat}" : "");
	// Beside the board as in the mockup, centred on the hovered slot; where the board has no room on its left, beside or around the slot itself.
	public static Vector4 CardRect(Vector4 board,Vector4 slot,Vector2 size,Vector2 viewport)
	{
		const float gap=12,edge=8;
		float midY=Math.Clamp(slot.Y+slot.W/2-size.Y/2,edge,MathF.Max(edge,viewport.Y-size.Y-edge)),midX=Math.Clamp(slot.X+slot.Z/2-size.X/2,edge,MathF.Max(edge,viewport.X-size.X-edge));
		// Around the slot the gap gives way to the screen edge, down to a 2 unit margin from the slot
		float left=MathF.Max(edge,slot.X-gap-size.X),right=MathF.Min(viewport.X-edge-size.X,slot.X+slot.Z+gap),above=MathF.Max(edge,slot.Y-gap-size.Y),below=MathF.Min(viewport.Y-edge-size.Y,slot.Y+slot.W+gap);
		(Vector4 Rect,bool Clear)[] options={(new(board.X-gap-size.X,midY,size.X,size.Y),true),(new(left,midY,size.X,size.Y),left+size.X<=slot.X-2),(new(right,midY,size.X,size.Y),right>=slot.X+slot.Z+2),
			(new(midX,above,size.X,size.Y),above+size.Y<=slot.Y-2),(new(midX,below,size.X,size.Y),below>=slot.Y+slot.W+2)};
		foreach(var (r,clear) in options)if(clear && r.X>=edge && r.Y>=edge && r.X+r.Z<=viewport.X-edge && r.Y+r.W<=viewport.Y-edge)return r;
		// shortcut: a viewport too small for the card beside or around the slot clamps it on screen, over the slot; no tier is that small today.
		return new(midX,midY,size.X,size.Y);
	}
	// ASCII on purpose: the baked HUD font has no em dash (U+2014) glyph, so an unknown stat drew an empty tile
	public static string Delta(int diff)=>diff==0 ? "" : (diff>0 ? "+" : "-")+Math.Abs(diff);
	public static string StatValue(int value,bool known)=>known ? value.ToString() : "-";
}
