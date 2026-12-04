using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

// What the roster holds: each member's display name (self already carries " (you)"), how many invites wait, and whether a party exists.
public readonly record struct PartyRoster(IReadOnlyList<string> Names,int Invites,bool InParty)
{
	public int Members=>Names.Count;
	public static PartyRoster Empty=>new(Array.Empty<string>(),0,false);
	// The worst case the old callers meant by "not empty": a full party with one invite waiting
	public static PartyRoster Full=>new(new[]{"A","B","C","D"},1,true);
}

// RsParty: the PARTY board (240x464 mockup box plus the skin's 4 unit outline). Desktop spacing follows the mockup; compact
// tiers shrink it. Without the mockup's Nearby list the board is only as tall as its rows, anchored at the bottom.
public readonly record struct PartyBoardLayout(Vector4 Panel,bool Compact,IReadOnlyList<int> Lines,int Slots,int Invites,bool InParty,bool Titled=true,bool Anchored=false)
{
	public const int Capacity=4,NameLines=2;
	public const float Width=248,Outline=4;
	public int Members=>Lines?.Count ?? 0;
	public float Pad=>Compact ? 8 : 12;
	// Where even the compact tier cannot hold its rows, the heading row (and its close button) goes; Esc, P and the toggle still close it.
	public float TitleHeight=>!Titled ? 0 : Compact ? 22 : 24;
	public float CloseSize=>Titled ? TitleHeight : 0;
	public float TitleGap=>!Titled ? 0 : Compact ? 6 : 10;
	private float FooterGap=>Compact ? 6 : 10;
	public float Between=>Compact ? 4 : 6;
	public float NameFont=>Compact ? 13 : 14;
	public float NameLine=>Compact ? 15 : 16;
	public float WhereFont=>Compact ? 11 : 12;
	public float WhereLine=>Compact ? 13 : 14;
	public float Disc=>Compact ? 30 : 40;
	public float HpHeight=>Compact ? 5 : 6;
	private float StackGap=>Compact ? 2 : 4;
	private float CardPad=>Compact ? 4 : 6;
	private float CardMin=>Compact ? 44 : 58;
	public float SlotHeight=>Compact ? 30 : 44;
	public float FooterHeight=>Compact ? 28 : 32;
	private float LeaveWidth=>Compact ? 40 : 44;
	private float InvitePad=>Compact ? 8 : 10;
	private float InviteLineHeight=>Compact ? 16 : 18;
	private float ButtonHeight=>Compact ? 24 : 28;
	public float InviteHeight=>2*InvitePad+InviteLineHeight+(Compact ? 6 : 8)+ButtonHeight;
	public static float NameWidth(float panelWidth,bool compact)=>MathF.Max(40,panelWidth-2*Outline-2*(compact ? 8 : 12)-16-(compact ? 30 : 40)-10);
	private float Stack(int lines)=>lines*NameLine+StackGap+HpHeight+StackGap+WhereLine;
	public float CardHeight(int index)=>MathF.Max(CardMin,Stack(Math.Max(1,Lines[index]))+2*CardPad);
	// The rows the board must hold, top to bottom, with the title and footer
	public static float Height(bool compact,IReadOnlyList<int> lines,int slots,int invites,bool inParty,bool titled=true)
	{
		PartyBoardLayout probe=new(default,compact,lines,slots,invites,inParty,titled);
		float height=2*Outline+2*probe.Pad+probe.TitleHeight+probe.TitleGap;int rows=0;
		if(invites>0){height+=probe.InviteHeight;rows++;}
		for(int i=0;i<lines.Count;i++){height+=probe.CardHeight(i);rows++;}
		height+=slots*probe.SlotHeight;rows+=slots;
		if(rows>1)height+=(rows-1)*probe.Between;
		if(inParty)height+=probe.FooterGap+probe.FooterHeight;
		return height;
	}
	private static Vector4 Shrink(Vector4 r,float a)=>new(r.X+a,r.Y+a,r.Z-2*a,r.W-2*a);
	public Vector4 Box=>Shrink(Panel,Outline);
	private float X0=>Box.X+Pad;
	private float W0=>Box.Z-2*Pad;
	private float Top=>Box.Y+Pad;
	public Vector4 Close=>new(X0+W0-CloseSize,Top,CloseSize,CloseSize);
	// Two hairlines flank the heading and its count, as the mockup's flex row does: every gap is 8 and the rules share what is left.
	public (Vector4 Left,Vector4 Title,Vector4 Count,Vector4 Right) TitleRow(float titleWidth,float countWidth)
	{
		float rule=MathF.Max(0,(W0-CloseSize-titleWidth-countWidth-4*8)/2),y=Top+TitleHeight/2,x=X0;
		Vector4 left=new(x,y,rule,1);x+=rule+8;
		Vector4 title=new(x,Top,titleWidth,TitleHeight);x+=titleWidth+8;
		Vector4 count=new(x,Top,countWidth,TitleHeight);x+=countWidth+8;
		return (left,title,count,new(x,y,rule,1));
	}
	private float RowsTop=>Top+TitleHeight+TitleGap;
	public Vector4 InviteCard=>Invites>0 ? new(X0,RowsTop,W0,InviteHeight) : default;
	public Vector4 InviteLine=>Invites>0 ? new(X0+InvitePad,RowsTop+InvitePad,W0-2*InvitePad,InviteLineHeight) : default;
	public Vector4 InviteButton(int index,int count)
	{
		float gap=6,w=(W0-2*InvitePad-gap*(count-1))/Math.Max(1,count);
		return new(X0+InvitePad+index*(w+gap),RowsTop+InvitePad+InviteLineHeight+(Compact ? 6 : 8),w,ButtonHeight);
	}
	private float CardsTop=>RowsTop+(Invites>0 ? InviteHeight+Between : 0);
	public Vector4 Card(int index)
	{
		float y=CardsTop;for(int i=0;i<index;i++)y+=CardHeight(i)+Between;
		return new(X0,y,W0,CardHeight(index));
	}
	public Vector4 Portrait(int index){Vector4 c=Card(index);return new(c.X+8,c.Y+(c.W-Disc)/2,Disc,Disc);}
	public Vector4 Crown(int index){Vector4 p=Portrait(index);float s=Compact ? 14 : 16;return new(p.X-5,p.Y-7,s,s);}
	private float StackTop(int index){Vector4 c=Card(index);return c.Y+(c.W-Stack(Lines[index]))/2;}
	private float TextX(int index){Vector4 p=Portrait(index);return p.X+p.Z+10;}
	public float TextWidth(int index){Vector4 c=Card(index);return MathF.Max(0,c.X+c.Z-8-TextX(index));}
	public Vector4 Name(int index)=>new(TextX(index),StackTop(index),TextWidth(index),Lines[index]*NameLine);
	public Vector4 Hp(int index){Vector4 n=Name(index);return new(n.X,n.Y+n.W+StackGap,n.Z,HpHeight);}
	public Vector4 WherePin(int index){Vector4 h=Hp(index);return new(h.X,h.Y+h.W+StackGap,WhereLine,WhereLine);}
	public Vector4 Where(int index){Vector4 h=Hp(index);float pin=WhereLine;return new(h.X+pin+2,h.Y+h.W+StackGap,MathF.Max(0,h.Z-pin-2),WhereLine);}
	public Vector4 Slot(int index)
	{
		float y=CardsTop;for(int i=0;i<Members;i++)y+=CardHeight(i)+Between;
		y+=index*(SlotHeight+Between);
		return new(X0,y,W0,SlotHeight);
	}
	public Vector4 SlotText(int index){Vector4 s=Slot(index);return new(s.X+8,s.Y,MathF.Max(0,s.Z-16),s.W);}
	private float FooterY=>Box.Y+Box.W-Pad-FooterHeight;
	public Vector4 Chat=>InParty ? new(X0,FooterY,W0-LeaveWidth-6,FooterHeight) : default;
	public Vector4 Leave=>InParty ? new(X0+W0-LeaveWidth,FooterY,LeaveWidth,FooterHeight) : default;
	// Chat icon and its label centre together inside the button (mockup: 15 icon, 6 gap)
	public (Vector4 Icon,Vector4 Label) ChatContent(float labelWidth)
	{
		Vector4 b=Chat;float icon=Compact ? 13 : 15,total=icon+6+labelWidth,x=b.X+(b.Z-total)/2;
		return (new(x,b.Y+(b.W-icon)/2,icon,icon),new(x+icon+6,b.Y,labelWidth+2,b.W));
	}
	public Vector4 LeaveIcon{get{Vector4 b=Leave;float s=Compact ? 14 : 16;return new(b.X+(b.Z-s)/2,b.Y+(b.W-s)/2,s,s);}}
}

public readonly record struct PartyPanelLayout(Vector4 Button,Vector4 Panel,PartyBoardLayout Board=default)
{
	public static PartyPanelLayout Calculate(HudLayout hud,ChatLayout chat,bool empty=false)=>Calculate(hud,chat,empty ? PartyRoster.Empty : PartyRoster.Full,(text,font)=>text.Length*font*.55f);
	static bool Overlaps(float x,float width,Vector4 r)=>r.Z>0 && x<r.X+r.Z && r.X<x+width;
	public static PartyPanelLayout Calculate(HudLayout hud,ChatLayout chat,PartyRoster roster,Func<string,float,float> measure)
	{
		float right=chat.Panel.X+chat.Panel.Z;
		// The desktop ribbon's Party button opens the roster; without a ribbon "Party n/4" sits in the row above the dock tabs (was the chat header).
		Vector4 button=hud.HasRibbon ? default : new(hud.Sidebar.X+12,hud.SessionToggle.Y,84,24);
		float x,width,top,bottom;
		if(hud.HasRibbon)
		{
			// Left of the docked backpack, on its baseline and below the status line; the bottom-centre activity card and chat stay clear.
			width=MathF.Min(PartyBoardLayout.Width,MathF.Max(120,hud.Sidebar.X-16));x=MathF.Max(8,hud.Sidebar.X-8-width);
			top=hud.DockedTop;bottom=hud.Sidebar.Y+hud.Sidebar.W;
			Vector4 card=ActivityUiLogic.Calculate(hud,true,false,true).Panel;
			if(Overlaps(x,width,card))bottom=MathF.Min(bottom,card.Y-8);
			if(Overlaps(x,width,chat.Panel))bottom=MathF.Min(bottom,chat.Panel.Y-8);
		}
		else
		{
			// Compact stops under the map and above the Party/Menu row so the Party button stays clickable.
			x=right+8;width=MathF.Min(PartyBoardLayout.Width,hud.Width-x-8);top=hud.Map.Y+hud.Map.W+8;bottom=hud.SessionToggle.Y-8;
			// The status line sits right under the map; where the board reaches it, the board starts below it.
			if(Overlaps(x,width,hud.Status))top=MathF.Max(top,hud.Status.Y+hud.Status.W+4);
		}
		// Desktop tries the mockup's tier, then the compact one, then the compact one without its heading; empty slots
		// (never the solo hint) drop before a tier is given up.
		PartyBoardLayout board=Tiers(hud,roster,measure,x,width,top,bottom,!hud.HasRibbon);
		// A cramped compact HUD has no room under the map and status line: the board then grows upward from the Party row,
		// over the minimap, rather than lose rows. Desktop never does this; it docks below the status line.
		if(!hud.HasRibbon && board.Panel.W>bottom-top+.01f)
		{
			top=8;board=Tiers(hud,roster,measure,x,width,top,bottom,false);
			// The status text starts left of the map; a board that rises to it narrows to stop short of the text instead of covering it.
			Vector4 p=board.Panel,status=hud.Status;
			if(Overlaps(p.X,p.Z,status) && p.Y<status.Y+status.W && p.Y+p.W>status.Y)
			{
				// shortcut: on canvases up to 360 logical px tall (574x323, 640x360) there is no room to narrow, so the board may still cover the status text there.
				float narrow=status.X-8-x;
				if(narrow>=160)
				{
					PartyBoardLayout slimmer=Tiers(hud,roster,measure,x,narrow,top,bottom,false);
					if(slimmer.Panel.W<=bottom-top+.01f)board=slimmer;
				}
			}
		}
		// Whatever still does not fit is clamped to the room that is left
		float room=MathF.Max(0,bottom-top);
		if(board.Panel.W>room+.01f){Vector4 p=board.Panel;board=board with {Panel=new(p.X,board.Anchored ? top : bottom-room,p.Z,room)};}
		return new(button,board.Panel,board);
	}
	private static PartyBoardLayout Tiers(HudLayout hud,PartyRoster roster,Func<string,float,float> measure,float x,float width,float top,float bottom,bool anchorTop)
	{
		float available=MathF.Max(0,bottom-top);PartyBoardLayout board=default;
		for(int pass=0;pass<3;pass++)
		{
			bool compact=!hud.HasRibbon || pass>=1;
			board=Fit(compact,pass<2,width,roster,measure,available,top,bottom,x,anchorTop);
			if(board.Panel.W<=available+.01f)break;
		}
		return board;
	}
	private static PartyBoardLayout Fit(bool compact,bool titled,float width,PartyRoster roster,Func<string,float,float> measure,float available,float top,float bottom,float x,bool anchorTop)
	{
		float font=compact ? 13 : 14,nameWidth=PartyBoardLayout.NameWidth(width,compact);int[] lines=new int[roster.Members];
		for(int i=0;i<lines.Length;i++)lines[i]=PartyUiLogic.WrapName(roster.Names[i],nameWidth,PartyBoardLayout.NameLines,t=>measure(t,font)).Count;
		int slots=roster.Members==0 ? 1 : Math.Max(0,PartyBoardLayout.Capacity-roster.Members),minimum=roster.Members==0 ? 1 : 0;
		float height=PartyBoardLayout.Height(compact,lines,slots,roster.Invites,roster.InParty,titled);
		while(height>available && slots>minimum){slots--;height=PartyBoardLayout.Height(compact,lines,slots,roster.Invites,roster.InParty,titled);}
		// Desktop sits on the backpack's baseline; compact hangs from the map so the Party button row below it stays free.
		return new(new(x,anchorTop ? top : bottom-height,width,height),compact,lines,slots,roster.Invites,roster.InParty,titled,anchorTop);
	}
}

// Pure text and colour rules for the party board
public static class PartyUiLogic
{
	public const string EmptyHint="Right-click a player to invite";
	public static string MemberName(string name,bool you)=>you ? name+" (you)" : name;
	public static string Initial(string name)
	{
		foreach(Rune rune in name.Trim().EnumerateRunes())return Rune.ToUpperInvariant(rune).ToString();
		return "?";
	}
	// RsParty's hpColor: more than half is the red ramp, half or less the amber one
	public static bool HpHigh(int hp)=>hp>50;
	public static float HpFraction(int hp,int maximum)=>maximum<=0 ? 0 : Math.Clamp((float)hp/maximum,0,1);
	public static string Where(bool online,bool nearby,string region)=>!online ? "Reconnecting" : nearby ? "Nearby · "+region : region;
	public static int Countdown(ulong expiresTick,ulong nowTick,int maximumTicks=400)
	{
		ulong remaining=expiresTick>nowTick ? Math.Min((ulong)maximumTicks,expiresTick-nowTick) : 0;
		return (int)((remaining+19)/20);
	}
	// Fits text to a width, ending in "..." only when it must, never splitting a surrogate pair
	public static string Fit(string text,float width,Func<string,float> measure)
	{
		if(measure(text)<=width)return text;
		const string suffix="...";if(measure(suffix)>width)return "";
		List<string> runes=new();foreach(Rune rune in text.EnumerateRunes())runes.Add(rune.ToString());
		int take=runes.Count;
		while(take>0 && measure(string.Concat(runes.GetRange(0,take)).TrimEnd()+suffix)>width)take--;
		return take==0 ? suffix : string.Concat(runes.GetRange(0,take)).TrimEnd()+suffix;
	}
	// Wraps a name at spaces, breaks a word wider than the line by character, and ends the last allowed line in "..." if text remains.
	public static List<string> WrapName(string name,float width,int maxLines,Func<string,float> measure)
	{
		maxLines=Math.Max(1,maxLines);List<string> lines=new();string text=name.Trim();int start=0;
		while(start<text.Length)
		{
			// The last allowed line takes everything left and Fit ends it in an ellipsis only if it must
			if(lines.Count==maxLines-1){lines.Add(Fit(text[start..],width,measure));break;}
			int end=start,lastSpace=-1;
			while(end<text.Length)
			{
				int next=end+(char.IsHighSurrogate(text[end]) && end+1<text.Length ? 2 : 1);
				if(end>start && measure(text[start..next].TrimEnd())>width)break;
				if(text[end]==' ')lastSpace=end;
				end=next;
			}
			if(end<text.Length && lastSpace>start)end=lastSpace;
			lines.Add(text[start..end].TrimEnd());start=end;
			while(start<text.Length && text[start]==' ')start++;
		}
		if(lines.Count==0)lines.Add("");
		return lines;
	}
}
