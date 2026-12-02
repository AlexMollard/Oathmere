using System;
using System.Numerics;
using System.Text;
using System.Collections.Generic;

public readonly record struct ChatLayout(Vector4 Panel,Vector4 Log,Vector4 Input,Vector4 Expand,int Lines,float Font,bool Expanded=false,bool Reading=false,Vector4 Older=default,Vector4 Newer=default,Vector4 Latest=default)
{
	public float LineHeight=>Font>=15 ? 20 : Font>=14 ? 18 : 17;
	// RsChat shows All first; the index keeps its wire audience (Channel(3) is All), only the slot moves.
	public static int ChannelSlot(int index)=>index==3 ? 0 : index+1;
	public Vector4 Channel(int index){float width=Panel.Z<400 ? 32 : 56;return new(Panel.X+8+ChannelSlot(index)*width,Panel.Y+4,width-3,24);}
}
public static class ChatUiLogic
{
	public static ChatDockLayout Dock(HudLayout hud,ChatLayout chat,bool modal,bool fullScreen=false)
	{
		if(!modal)return new(chat.Panel,chat.Input,true,true,true);
		if(hud.Compact || fullScreen)return new(default,default,false,false,false);
		Vector4 panel=new(chat.Panel.X,hud.Height-50,chat.Panel.Z,38);
		return new(panel,new(panel.X+8,panel.Y+4,panel.Z-132,30),true,false,true);
	}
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
	public static bool KeyboardCaptured(bool headerPassThrough,bool capturedFrame,bool stillEditing)=>!headerPassThrough && (capturedFrame || stillEditing);
	public static bool LabelHit(Vector2 pointer,Vector2 center,float width,float height)=>float.IsFinite(center.X) && float.IsFinite(center.Y) && center!=new Vector2(-1,-1) && MathF.Abs(pointer.X-center.X)<=width/2 && MathF.Abs(pointer.Y-center.Y)<=height/2;
	public static ChatLayout Layout(float width,float height,bool expanded,bool reading=false)
	{
		HudLayout hud=HudLayout.Calculate(width,height);Vector4 bottom=hud.Bottom;
		if(hud.Compact && !hud.Tiny && !expanded)bottom.Z=MathF.Min(bottom.Z,MathF.Max(340,width*.42f));
		float font=hud.Compact ? 12 : hud.HasRibbon ? 15 : 14,line=hud.Compact ? 17 : hud.HasRibbon ? 20 : 18,inputHeight=30;
		int requested=hud.Small ? expanded ? 6 : 3 : expanded ? 12 : 7;
		// Compact work/danger feedback occupies y8..140; leave it an eight-unit gap.
		int available=hud.Compact ? Math.Max(3,(int)((height-8-148-82)/line)) : requested;
		int rows=Math.Min(requested,available);
		float panelHeight=32+rows*line+4+inputHeight+8;
		Vector4 panel=new(bottom.X,height-(hud.Compact ? 8 : 12)-panelHeight,bottom.Z,panelHeight);
		float latestWidth=reading ? panel.Z<300 ? 72 : 90 : 0,expandWidth=MathF.Min(64,panel.Z-16-(reading ? latestWidth+4 : 0)-28);
		float inputWidth=panel.Z-16-expandWidth-4-(reading ? latestWidth+4 : 0);
		Vector4 input=new(panel.X+8,panel.Y+panel.W-inputHeight-8,MathF.Max(24,inputWidth),inputHeight);
		Vector4 latest=reading ? new(input.X+input.Z+4,input.Y,latestWidth,inputHeight) : default;
		Vector4 expand=new(panel.X+panel.Z-8-expandWidth,input.Y,expandWidth,inputHeight);
		Vector4 log=new(panel.X+8,panel.Y+32,panel.Z-16-(expanded ? 48 : 0),rows*line);
		Vector4 older=expanded ? new(panel.X+panel.Z-52,log.Y,44,24) : default,newer=expanded ? new(older.X,older.Y+27,44,24) : default;
		return new(panel,log,input,expand,rows,font,expanded,reading,older,newer,latest);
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
	public static List<ChatVisualRow> HistoryRows(IReadOnlyList<SocialMessage> messages,string filter,Func<ulong,bool> muted,ulong self,float width,Func<string,float> measure,ulong firstKey)
	{
		List<ChatVisualRow> lines=new();
		for(int index=0;index<messages.Count;index++)
		{
			SocialMessage message=messages[index];
			if(muted(message.Player) || message.Kind!="system" && filter!="all" && message.Channel!=filter)continue;
			string tag=message.Kind=="system" ? "[System]" : message.Kind=="greet" ? "" : "["+(message.Channel=="nearby" ? "N" : message.Channel=="world" ? "W" : "P")+"] "+message.Name+":";
			ChatTone tone=message.Kind=="system" ? ChatTone.System : message.Kind=="greet" ? ChatTone.Greet : message.Channel=="world" ? ChatTone.World : message.Channel=="party" ? ChatTone.Party : ChatTone.Nearby;
			string text=message.Kind=="system" ? tag+" "+message.Text : message.Kind=="greet" ? message.Name+" greets "+(message.Target==self ? "you." : "a traveller.") : tag+" "+message.Text;
			var wrapped=WrapMeasured(text,width,measure);int next=0;
			for(int part=0;part<wrapped.Count;part++){int start=text.IndexOf(wrapped[part],next,StringComparison.Ordinal);if(start<0)start=next;lines.Add(new(firstKey+(ulong)index,part,wrapped[part],start,tone,tone==ChatTone.Greet ? wrapped[part].Length : Math.Clamp(tag.Length-start,0,wrapped[part].Length)));next=start+wrapped[part].Length;}
		}
		return lines;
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
public readonly record struct ChatRun(int Start,int Length,ChatTone Tone);
public readonly record struct ChatChannelOption(string Label,string Wire,string Filter);
public readonly record struct ChatDockLayout(Vector4 Panel,Vector4 Input,bool Visible,bool HistoryVisible,bool HeaderVisible);
public readonly record struct ChatPage(string Text,int Offset,int TotalLines);
public readonly record struct ChatVisualRow(ulong Message,int Part,string Text,int Start=-1,ChatTone Tone=ChatTone.Plain,int TagLength=0);
public readonly record struct ChatReaderAnchor(int Offset,int Rows);
public readonly record struct ChatFocusPolicy(bool ModalBlocked,bool AnotherEditor,bool KeyboardUiFocused)
{
	public bool PointerControlsAllowed=>!ModalBlocked;
	public bool EnterToChatAllowed=>!ModalBlocked && !AnotherEditor && !KeyboardUiFocused;
}
