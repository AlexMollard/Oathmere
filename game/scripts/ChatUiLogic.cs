using System;
using System.Numerics;
using System.Text;
using System.Collections.Generic;

public readonly record struct ChatLayout(Vector4 Panel,Vector4 Log,Vector4 Input,Vector4 Expand,int Lines,float Font)
{
	public Vector4 Channel(int index){float width=Panel.Z<400 ? 34 : 44;return new(Panel.X+8+index*width,Panel.Y+7,width-2,24);}
}
public static class ChatUiLogic
{
	private static readonly ChatChannelOption[] Channels={new("Near","nearby","nearby"),new("World","world","world"),new("Party","party","party"),new("All","nearby","all")};
	public static ChatChannelOption Channel(int index)=>Channels[index];
	private static readonly UTF8Encoding Utf8=new(false,true);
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
	public static ChatLayout Layout(float width,float height,bool expanded)
	{
		HudLayout hud=HudLayout.Calculate(width,height);Vector4 bottom=hud.Bottom;float extra=expanded ? hud.Compact ? 60 : 96 : 0;
		Vector4 panel=new(bottom.X,bottom.Y-extra,bottom.Z,bottom.W+extra);
		float font=hud.Compact ? 10 : 12,inputHeight=hud.Compact ? 24 : 28;
		Vector4 input=new(panel.X+8,panel.Y+panel.W-inputHeight-6,MathF.Max(24,panel.Z-72),inputHeight);
		Vector4 expand=new(input.X+input.Z+4,input.Y,52,inputHeight);
		Vector4 log=new(panel.X+8,panel.Y+32,panel.Z-16,MathF.Max(24,input.Y-panel.Y-34));
		return new(panel,log,input,expand,Math.Max(2,(int)(log.W/(font+2))),font);
	}
	public static string Clip(string text,int characters)
	{
		if(text.Length<=characters)return text;if(characters<4)return "...";
		int length=characters-3;if(length>0 && char.IsHighSurrogate(text[length-1]) && char.IsLowSurrogate(text[length]))length--;
		return text[..length]+"...";
	}
	public static List<string> HistoryLines(IReadOnlyList<SocialMessage> messages,string filter,Func<ulong,bool> muted,ulong self,int columns)
	{
		List<string> lines=new();columns=Math.Max(8,columns);
		foreach(SocialMessage message in messages)
		{
			if(muted(message.Player) || message.Kind!="system" && filter!="all" && message.Channel!=filter)continue;
			string text=message.Kind=="system" ? "[System] "+message.Text : message.Kind=="greet" ? message.Name+" greets "+(message.Target==self ? "you." : "a traveller.") : "["+(message.Channel=="nearby" ? "N" : message.Channel=="world" ? "W" : "P")+"] "+message.Name+": "+message.Text;
			while(text.Length>columns)
			{
				int length=columns;if(char.IsHighSurrogate(text[length-1]) && char.IsLowSurrogate(text[length]))length--;
				int space=text.LastIndexOf(' ',length-1,length);if(space>=columns/3)length=space;
				lines.Add(text[..length]);text=text[length..].TrimStart();
			}
			if(text.Length>0)lines.Add(text);
		}
		return lines;
	}
	public static ChatPage Page(IReadOnlyList<string> lines,int rows,int offset)
	{
		rows=Math.Max(1,rows);offset=Math.Clamp(offset,0,Math.Max(0,lines.Count-rows));int start=Math.Max(0,lines.Count-rows-offset);
		List<string> visible=new();for(int i=start;i<lines.Count && visible.Count<rows;i++)visible.Add(lines[i]);
		return new(string.Join("\n",visible),offset,lines.Count);
	}
}
public readonly record struct ChatChannelOption(string Label,string Wire,string Filter);
public readonly record struct ChatPage(string Text,int Offset,int TotalLines);
public readonly record struct ChatFocusPolicy(bool ModalBlocked,bool AnotherEditor,bool KeyboardUiFocused)
{
	public bool PointerControlsAllowed=>!ModalBlocked;
	public bool EnterToChatAllowed=>!ModalBlocked && !AnotherEditor && !KeyboardUiFocused;
}
