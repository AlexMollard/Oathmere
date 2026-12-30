using System;
using System.Numerics;
using System.Text;
using System.Collections.Generic;

public readonly record struct ChatLayout(Vector4 Panel,Vector4 Log,Vector4 Input,Vector4 Expand,int Lines,float Font,bool Expanded=false,bool Reading=false,Vector4 Older=default,Vector4 Newer=default,Vector4 Latest=default,Vector4 Chevron=default,bool Collapsed=false,float PartyBadge=0,bool BadgeCorner=false)
{
	// RsChat: 15/20 lines with a 1 unit gap; the smaller tiers keep their approved pitch.
	public float LineHeight=>Font>=15 ? 21 : Font>=14 ? 19 : 17;
	public bool Desktop=>Font>=14;
	// The skin draws RsChat's outline inside the panel, so the mockup's board starts this far in.
	public const float Outline=4,DesktopTab=37,CompactTab=27;
	public float TabHeight=>Desktop ? DesktopTab : CompactTab;
	// The tab strip's 1 unit divider; desktop draws its highlight on the row beneath.
	public float Divider=>Panel.Y+Outline+TabHeight;
	// RsChat shows All first; the index keeps its wire audience (Channel(3) is All), only the slot moves.
	public static int ChannelSlot(int index)=>index==3 ? 0 : index+1;
	// Slot widths are RsChat's 14 unit text tabs with 14 unit padding (All, Near, World, Party); compact keeps N/W/P at 12 units.
	private static readonly float[] DesktopTabs={44,57,64,60},CompactTabs={36,30,32,30};
	public Vector4 Channel(int index)
	{
		float[] widths=Desktop ? DesktopTabs : CompactTabs;int slot=ChannelSlot(index);float x=Panel.X+Outline+(Desktop ? 6 : 4);
		for(int i=0;i<slot;i++)x+=widths[i];
		// Party is the last slot, so its unread badge widens it without moving the others
		return new(x,Panel.Y+Outline,widths[slot]+(slot==3 ? PartyBadge : 0),TabHeight);
	}
	// RsChat's badge: a 16 unit pill 6 units after "Party" (compact keeps 4), at least 16 wide, 4 units of padding around its count
	public static float BadgeWidth(float countWidth)=>MathF.Max(16,countWidth+8);
	public static float BadgeSpace(float badgeWidth,bool desktop)=>badgeWidth<=0 ? 0 : badgeWidth+(desktop ? 6 : 4);
	// Party's label box: the tab without the pill's space, or nudged left of a corner pill
	public Vector4 PartyLabel(float badgeWidth){Vector4 tab=Channel(2);return new(tab.X,tab.Y,BadgeCorner ? MathF.Max(10,tab.Z-badgeWidth+6) : tab.Z-PartyBadge,tab.W);}
	// The pill after the centred label text, or a 14 unit pill on the tab's top-right corner
	public Vector4 BadgePill(float badgeWidth,float textWidth)
	{
		Vector4 tab=Channel(2),label=PartyLabel(badgeWidth);
		return BadgeCorner ? new(tab.X+tab.Z-badgeWidth,tab.Y+2,badgeWidth,14) : new(label.X+label.Z/2+textWidth/2+(PartyBadge-badgeWidth),tab.Y+tab.W/2-8,badgeWidth,16);
	}
}
public static class ChatUiLogic
{
	public static ChatDockLayout Dock(HudLayout hud,ChatLayout chat,bool modal,bool fullScreen=false,bool away=false)
	{
		if(away && !modal)return new(default,default,false,false,true);
		if(!modal)return new(chat.Panel,chat.Input,true,true,true);
		if(hud.Compact || fullScreen)return new(default,default,false,false,false);
		Vector4 panel=new(chat.Panel.X,hud.Height-50,chat.Panel.Z,38);
		// Menu lives on the ribbon (was in this bar, Z-132). A desktop modal can cover the activity card's slot,
		// so Stop keeps the bar's right end while one is open; the well spans the rest.
		Vector4 stop=new(panel.X+panel.Z-8-52,panel.Y+3,52,32);
		return away ? new(default,default,false,false,true,stop) : new(panel,new(panel.X+8,panel.Y+4,panel.Z-16-56,30),true,false,true,stop);
	}
	// What is left of a closed desktop chat: one square in its corner
	public static Vector4 OpenButton(HudLayout hud)=>new(hud.Bottom.X,hud.Height-12-40,40,40);
	public static int UnreadSince(IReadOnlyList<SocialMessage> messages,ulong firstKey,ulong version,ulong self,Func<ulong,bool> muted)
	{
		int unread=0;
		for(int i=0;i<messages.Count;i++)if(firstKey+(ulong)i>version && messages[i].Kind=="chat" && messages[i].Player!=self && !muted(messages[i].Player))unread++;
		return unread;
	}
	public static string PanelState(bool backpackClosed,bool chatClosed)=>(backpackClosed ? "1" : "0")+(chatClosed ? "1" : "0");
	public static (bool Backpack,bool Chat) ReadPanelState(string value)=>value.Length==2 ? (value[0]=='1',value[1]=='1') : (false,false);
	public static bool ResumeFromModal(bool modal,bool enter,bool click,bool nameEditing,bool submitted)=>modal && (enter || click) && !nameEditing && !submitted;
	private static readonly ChatChannelOption[] Channels={new("Near","nearby","nearby"),new("World","world","world"),new("Party","party","party"),new("All","nearby","all")};
	public static ChatChannelOption Channel(int index)=>Channels[index];
	private static readonly UTF8Encoding Utf8=new(false,true);
	// Received text may hold a lone surrogate; count it as the 3-byte replacement the text upload writes instead of throwing.
	private static readonly UTF8Encoding RenderedUtf8=new(false,false);
	public static bool TryMessage(string input,out string text,out string error)
	{
		text=input.Trim();error="";
		if(text.Length==0){error="Write a message first.";return false;}
		try
		{
			if(Utf8.GetByteCount(text)>240)error="Message is too long. Please shorten it.";
			foreach(char c in text)if(char.IsControl(c))error="Messages must use one line without control characters.";
		}
		catch(EncoderFallbackException){error="Finish the incomplete character before sending.";}
		return error.Length==0;
	}
	public static bool OpenOnEnter(bool pressed,bool anotherEditor,bool blocked)=>pressed && !anotherEditor && !blocked;
	public static bool CaptureKeys(bool wasEditing,bool opened,bool submitted,bool cancelled)=>wasEditing || opened || submitted || cancelled;
	public static bool HeaderPassThrough(bool menuActivated,bool stopActivated)=>menuActivated || stopActivated;
	// Which tab label each tier shows (compact abbreviates), in index order.
	public static string TabLabel(int index,bool compact)=>compact ? new[]{"N","W","P","All"}[index] : Channels[index].Label;
	public static bool KeyboardCaptured(bool headerPassThrough,bool capturedFrame,bool stillEditing)=>!headerPassThrough && (capturedFrame || stillEditing);
	public static bool LabelHit(Vector2 pointer,Vector2 center,float width,float height)=>float.IsFinite(center.X) && float.IsFinite(center.Y) && center!=new Vector2(-1,-1) && MathF.Abs(pointer.X-center.X)<=width/2 && MathF.Abs(pointer.Y-center.Y)<=height/2;
	public static ChatLayout Layout(float width,float height,bool expanded,bool reading=false,bool collapsed=false,float partyBadge=0)
	{
		// Collapsed (the chevron, client-only) keeps the tab header and the well; the log, More, the page rail and Latest go away.
		if(collapsed){expanded=false;reading=false;}
		HudLayout hud=HudLayout.Calculate(width,height);Vector4 bottom=hud.Bottom;
		if(hud.Compact && !hud.Tiny && !expanded)bottom.Z=MathF.Min(bottom.Z,MathF.Max(340,width*.42f));
		float font=hud.Compact ? 12 : hud.HasRibbon ? 15 : 14;
		bool desktop=font>=14;
		// RsChat (desktop): 37 unit tabs, divider and highlight, 2 above the rows, 6 below, a 35 unit well 8 from the edges, 12 unit text margins.
		// Compact keeps its approved 32 unit header, 30 unit well and 8 unit margins.
		float inset=ChatLayout.Outline,header=(desktop ? ChatLayout.DesktopTab : ChatLayout.CompactTab)+1,rowsTop=desktop ? 2 : 0,rowsGap=desktop ? 6 : 4;
		float inputHeight=desktop ? 35 : 30,wellMargin=desktop ? 8 : 4,textMargin=desktop ? 12 : 4;
		float line=font>=15 ? 21 : font>=14 ? 19 : 17;
		int requested=hud.Small ? expanded ? 6 : 3 : expanded ? 12 : 7;
		// Compact work/danger feedback occupies y8..140; leave it an eight-unit gap.
		int available=hud.Compact ? Math.Max(3,(int)((height-8-148-82)/line)) : requested;
		// Lines keeps the open row count while collapsed so the wrapped history and reader anchor survive the toggle.
		int rows=Math.Min(requested,available);
		float panelHeight=collapsed ? inset+header+wellMargin+inputHeight+wellMargin+inset : inset+header+rowsTop+rows*line+rowsGap+inputHeight+wellMargin+inset;
		Vector4 panel=new(bottom.X,height-(hud.Compact ? 8 : 12)-panelHeight,bottom.Z,panelHeight);
		float left=panel.X+inset,board=panel.Z-2*inset,top=panel.Y+inset;
		// More/Less is a text tab beside the collapse chevron's 36 units; Latest takes the well's right end while reading.
		// The tiny board cannot fit tabs, More and the chevron in one row, so its chevron narrows to 28 and More joins the well's row.
		// The Party pill never moves More or the chevron: it widens Party only into room the tab row already has.
		float badge=MathF.Max(0,partyBadge),edge=desktop ? 6 : 4,tabs=edge+(desktop ? 225 : 128),expandWidth=desktop ? 58 : 46;
		bool narrow=board<tabs+expandWidth+36+edge;float chevronWidth=narrow ? 28 : 36,rowExpand=narrow && !collapsed ? 44 : 0;
		Vector4 chevron=new(left+board-edge-chevronWidth,top,chevronWidth,desktop ? ChatLayout.DesktopTab : ChatLayout.CompactTab);
		// A board without that room (tiny) keeps its tabs and wears the pill on Party's top corner instead
		bool badgeCorner=badge>0 && left+tabs+badge>chevron.X-(narrow || collapsed ? 0 : expandWidth);if(badgeCorner)badge=0;
		float latestWidth=reading ? panel.Z<300 ? 72 : 90 : 0;
		Vector4 input=new(left+wellMargin,top+panelHeight-2*inset-wellMargin-inputHeight,MathF.Max(24,board-2*wellMargin-(reading ? latestWidth+4 : 0)-(rowExpand>0 ? rowExpand+4 : 0)),inputHeight);
		Vector4 latest=reading ? new(input.X+input.Z+4,input.Y,latestWidth,inputHeight) : default;
		Vector4 expand=collapsed ? default : narrow ? new(left+board-wellMargin-rowExpand,input.Y,rowExpand,inputHeight) : new(chevron.X-expandWidth,top,expandWidth,chevron.W);
		Vector4 log=collapsed ? new(left+textMargin,input.Y,board-2*textMargin,0) : new(left+textMargin,input.Y-rowsGap-rows*line,board-2*textMargin-(expanded ? 48 : 0),rows*line);
		Vector4 older=expanded ? new(left+board-textMargin-44,log.Y,44,24) : default,newer=expanded ? new(older.X,older.Y+27,44,24) : default;
		return new(panel,log,input,expand,rows,font,expanded,reading,older,newer,latest,chevron,collapsed,badge,badgeCorner);
	}
	public static string Clip(string text,int characters)
	{
		if(text.Length<=characters)return text;if(characters<4)return "...";
		int length=characters-3;if(length>0 && char.IsHighSurrogate(text[length-1]) && char.IsLowSurrogate(text[length]))length--;
		return text[..length]+"...";
	}
	public static List<string> HistoryLines(IReadOnlyList<SocialMessage> messages,string filter,Func<ulong,bool> muted,ulong self,int columns)
		=>HistoryLines(messages,filter,muted,self,Math.Max(8,columns),text=>text.Length);
	public static List<string> HistoryLines(IReadOnlyList<SocialMessage> messages,string filter,Func<ulong,bool> muted,ulong self,float width,Func<string,float> measure)
	{
		List<string> lines=new();
		foreach(ChatVisualRow row in HistoryRows(messages,filter,muted,self,width,measure,0))lines.Add(row.Text);
		return lines;
	}
	// RsChat sets the system, world and party tags in 700; near speakers and greetings stay 400.
	public static bool BoldTone(ChatTone tone)=>tone is ChatTone.System or ChatTone.World or ChatTone.Party;
	// measureBold, when given, measures the bold tag so a wrapped first row still fits its width.
	public static List<ChatVisualRow> HistoryRows(IReadOnlyList<SocialMessage> messages,string filter,Func<ulong,bool> muted,ulong self,float width,Func<string,float> measure,ulong firstKey,Func<string,float>? measureBold=null)
	{
		List<ChatVisualRow> lines=new();
		for(int index=0;index<messages.Count;index++)
		{
			SocialMessage message=messages[index];
			if(muted(message.Player) || message.Kind!="system" && filter!="all" && message.Channel!=filter)continue;
			// RsChat: "[World] Wren:" and "[Party] Wren:" carry their channel; near speech is a plain "Wren:".
			string tag=message.Kind=="system" ? "[System]" : message.Kind=="greet" ? "" : (message.Channel=="nearby" ? "" : message.Channel=="world" ? "[World] " : "[Party] ")+message.Name+":";
			ChatTone tone=message.Kind=="system" ? ChatTone.System : message.Kind=="greet" ? ChatTone.Greet : message.Channel=="world" ? ChatTone.World : message.Channel=="party" ? ChatTone.Party : ChatTone.Nearby;
			string text=message.Kind=="system" ? tag+" "+message.Text : message.Kind=="greet" ? message.Name+" greets "+(message.Target==self ? "you." : "a traveller.") : tag+" "+message.Text;
			Func<string,float> rowMeasure=measure;
			if(measureBold!=null && BoldTone(tone) && tag.Length>0)
			{
				float extra=MathF.Max(0,measureBold(tag)-measure(tag));
				rowMeasure=value=>value.StartsWith(tag,StringComparison.Ordinal) ? measure(value)+extra : measure(value);
			}
			var wrapped=WrapMeasured(text,width,rowMeasure);int next=0;
			for(int part=0;part<wrapped.Count;part++){int start=text.IndexOf(wrapped[part],next,StringComparison.Ordinal);if(start<0)start=next;lines.Add(new(firstKey+(ulong)index,part,wrapped[part],start,tone,tone==ChatTone.Greet ? wrapped[part].Length : Math.Clamp(tag.Length-start,0,wrapped[part].Length)));next=start+wrapped[part].Length;}
		}
		return lines;
	}
	public static string BadgeText(int unread)=>unread<=0 ? "" : unread>9 ? "9+" : unread.ToString(System.Globalization.CultureInfo.InvariantCulture);
	// Party chat from other travellers that arrived after seenVersion counts while another tab is open; opening Party clears it.
	// Keys follow HistoryRows: the oldest held message is firstKey, each later one a step on.
	public static int PartyUnread(int unread,IReadOnlyList<SocialMessage> messages,ulong firstKey,ulong seenVersion,bool partyOpen,ulong self,Func<ulong,bool> muted)
	{
		if(partyOpen)return 0;
		for(int index=0;index<messages.Count;index++)
		{
			SocialMessage message=messages[index];
			if(firstKey+(ulong)index>seenVersion && message.Kind=="chat" && message.Channel=="party" && message.Player!=self && !muted(message.Player))unread++;
		}
		return Math.Min(99,unread);
	}
	public static int PreserveScroll(IReadOnlyList<ChatVisualRow> previous,IReadOnlyList<ChatVisualRow> current,int previousRows,int currentRows,int offset)
		=>PreserveReader(previous,current,previousRows,currentRows,offset).Offset;
	public static ChatReaderAnchor PreserveReader(IReadOnlyList<ChatVisualRow> previous,IReadOnlyList<ChatVisualRow> current,int previousRows,int currentRows,int offset,ChatVisualRow? readingAnchor=null)
	{
		currentRows=Math.Max(1,currentRows);if(offset<=0 && !readingAnchor.HasValue || previous.Count==0)return new(0,currentRows);
		ChatVisualRow anchor=readingAnchor ?? previous[Math.Max(0,previous.Count-previousRows-offset)];
		int found=-1;
		for(int index=0;index<current.Count;index++)if(current[index].Message==anchor.Message)
		{
			if(anchor.Start>=0 && current[index].Start>=0){if(current[index].Start<=anchor.Start)found=index;else break;}
			else if(current[index].Part==anchor.Part){found=index;break;}
		}
		if(found>=0){int visible=Math.Min(currentRows,Math.Max(1,current.Count-found-1));return new(Math.Max(0,current.Count-visible-found),visible);}
		return new(Math.Max(0,current.Count-currentRows),currentRows);
	}
	public static List<string> WrapMeasured(string text,float width,Func<string,float> measure)
	{
		if(!float.IsFinite(width) || width<=0)throw new ArgumentOutOfRangeException(nameof(width));
		List<string> rows=new();
		float Width(string value){float result=measure(value);if(!float.IsFinite(result) || result<0)throw new InvalidOperationException("Text metrics are unavailable.");return result;}
		foreach(string paragraph in text.Split('\n'))
		{
			string remaining=paragraph;
			while(remaining.Length>0)
			{
				if(Width(remaining)<=width){rows.Add(remaining);remaining="";break;}
				int low=1,high=remaining.Length,best=0;
				while(low<=high)
				{
					int mid=(low+high)/2,take=mid;
					if(take<remaining.Length && char.IsHighSurrogate(remaining[take-1]) && char.IsLowSurrogate(remaining[take]))take--;
					if(take>0 && Width(remaining[..take])<=width){best=Math.Max(best,take);low=mid+1;}else high=mid-1;
				}
				if(best==0)best=char.IsHighSurrogate(remaining[0]) && remaining.Length>1 && char.IsLowSurrogate(remaining[1]) ? 2 : 1;
				int space=remaining.LastIndexOf(' ',best-1,best);if(space>best/3)best=space;
				rows.Add(remaining[..best]);remaining=remaining[best..].TrimStart();
			}
			if(paragraph.Length==0)rows.Add("");
		}
		return rows;
	}
	public static ChatPage Page(IReadOnlyList<string> lines,int rows,int offset)
	{
		rows=Math.Max(1,rows);offset=Math.Clamp(offset,0,Math.Max(0,lines.Count-rows));int start=Math.Max(0,lines.Count-rows-offset);
		List<string> visible=new();for(int i=start;i<lines.Count && visible.Count<rows;i++)visible.Add(lines[i]);
		return new(string.Join("\n",visible),offset,lines.Count);
	}
	// Coloured spans for the text Page() shows: UTF-8 byte ranges into the joined page, '\n' separators included.
	public static List<ChatRun> Runs(IReadOnlyList<ChatVisualRow> lines,int rows,int offset)
	{
		rows=Math.Max(1,rows);offset=Math.Clamp(offset,0,Math.Max(0,lines.Count-rows));int start=Math.Max(0,lines.Count-rows-offset);
		List<ChatRun> runs=new();int bytes=0;
		for(int i=start,shown=0;i<lines.Count && shown<rows;i++,shown++)
		{
			ChatVisualRow row=lines[i];if(shown>0)bytes++;
			int tag=Math.Clamp(row.TagLength,0,row.Text.Length);
			if(tag>0 && row.Tone!=ChatTone.Plain)runs.Add(new(bytes,RenderedUtf8.GetByteCount(row.Text.AsSpan(0,tag)),row.Tone));
			bytes+=RenderedUtf8.GetByteCount(row.Text);
		}
		return runs;
	}
}
public enum ChatTone {Plain,System,Nearby,World,Party,Greet}
public readonly record struct ChatRun(int Start,int Length,ChatTone Tone)
{
	public bool Bold=>ChatUiLogic.BoldTone(Tone);
}
public readonly record struct ChatChannelOption(string Label,string Wire,string Filter);
public readonly record struct ChatDockLayout(Vector4 Panel,Vector4 Input,bool Visible,bool HistoryVisible,bool HeaderVisible,Vector4 Stop=default);
public readonly record struct ChatPage(string Text,int Offset,int TotalLines);
public readonly record struct ChatVisualRow(ulong Message,int Part,string Text,int Start=-1,ChatTone Tone=ChatTone.Plain,int TagLength=0);
public readonly record struct ChatReaderAnchor(int Offset,int Rows);
public readonly record struct ChatFocusPolicy(bool ModalBlocked,bool AnotherEditor,bool KeyboardUiFocused)
{
	public bool PointerControlsAllowed=>!ModalBlocked;
	public bool EnterToChatAllowed=>!ModalBlocked && !AnotherEditor && !KeyboardUiFocused;
}
