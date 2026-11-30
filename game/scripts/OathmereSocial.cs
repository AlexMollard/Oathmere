using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	private readonly SocialState social=new();
	private readonly DisplayNameState displayIdentity=new();
	public string DisplayName="Traveller";
	public int SocialOnlineCount,SocialNearbyCount,ChatMessageCount,PartyMemberCount,PartyInviteCount;
	public bool ChatEditing,ChatExpanded,PartyRosterOpen;
	public string ChatChannel="nearby",ChatPreview="",PartySummary="";
	public float ChatInputX,ChatInputY,ChatExpandX,ChatExpandY,PartyToggleX,PartyToggleY,PartyAcceptX,PartyAcceptY,PartyDeclineX,PartyDeclineY,PartyLeaveX,PartyLeaveY;
	private bool socialCaptureFrame,socialReady,socialHeaderPassFrame;
	private int socialProfile,partyInviteIndex;
	private string socialLastFeedback="";
	private Entity chatLog,chatInput,chatExpand,partyToggle,partyPanel,partyText,partyAccept,partyDecline,partyNext,partyLeave;
	private readonly Entity[] chatChannels=new Entity[4];
	private ChatLayout chatLayout;
	private Vector4 partyRect;
	private readonly Dictionary<ulong,Speech> speech=new();
	private readonly Dictionary<int,(uint Entity,bool Party)> socialNameColors=new();
	private sealed class Speech {public required WorldLabel Label;public string Text="";public float Remaining;}
	public bool SocialKeyboardCaptured=>ChatUiLogic.KeyboardCaptured(socialHeaderPassFrame,socialCaptureFrame,chatInput.IsValid && Ui.IsEditing(chatInput));
	public float SocialChatExtraHeight=>ChatExpanded ? HudLayout.Calculate(HudWidth,HudHeight).Compact ? 60 : 96 : 0;
	public float SocialPanelTop=>chatLayout.Panel.Y;
	private bool SocialContainsPointer()=>socialReady && (Contains(chatLayout.Panel,Input.MousePosition) || PartyRosterOpen && Contains(partyRect,Input.MousePosition) || Ui.Contains(partyToggle,Input.MousePosition));
	private void BuildSocialHud()
	{
		RestorePreferredName();
		chatLog=TextElement(Vector2.Zero,0,0,1,1,"",12,Cream);Ui.SetClip(chatLog,true);Ui.SetTextWrap(chatLog,false);
		chatInput=hudWidgets.Own(Ui.CreateTextBox(canvas));Ui.SetPlaceholder(chatInput,"[Nearby] Enter to chat...");Ui.SetMaxLength(chatInput,240);Ui.SetContentType(chatInput,UiContentType.Any);Ui.SetFontSize(chatInput,12);Ui.SetTextColor(chatInput,Cream);
		chatExpand=Button("More",Vector2.Zero,0,0,1,1);
		for(int i=0;i<4;i++)chatChannels[i]=Button(ChatUiLogic.Channel(i).Label,Vector2.Zero,0,0,1,1);
		partyToggle=Button("Party",Vector2.Zero,0,0,1,1);partyPanel=FramedPanel(Vector2.Zero,0,0,1,1);partyText=TextElement(Vector2.Zero,0,0,1,1,"",12,Cream);
		partyAccept=Button("Accept",Vector2.Zero,0,0,1,1);partyDecline=Button("Decline",Vector2.Zero,0,0,1,1);partyNext=Button("Next",Vector2.Zero,0,0,1,1);partyLeave=Button("Leave",Vector2.Zero,0,0,1,1);
		socialReady=true;LayoutSocialHud();
	}
	private void LayoutSocialHud()
	{
		if(!socialReady)return;
		chatLayout=ChatUiLogic.Layout(HudWidth,HudHeight,ChatExpanded);
		void Put(Entity entity,Vector4 rect)=>Place(entity,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);
		Put(bottomPanel,chatLayout.Panel);Put(chatLog,chatLayout.Log);Put(chatInput,chatLayout.Input);Put(chatExpand,chatLayout.Expand);
		Ui.SetFontSize(chatLog,chatLayout.Font);Ui.SetFontSize(chatInput,chatLayout.Font);Ui.SetTextWrap(chatLog,false);
		for(int i=0;i<4;i++){Put(chatChannels[i],chatLayout.Channel(i));if(hudSkins.TryGetValue(chatChannels[i],out HudSkin? skin))Ui.SetFontSize(skin.Label,10);}
		ChatInputX=chatLayout.Input.X+chatLayout.Input.Z/2;ChatInputY=chatLayout.Input.Y+chatLayout.Input.W/2;ChatExpandX=chatLayout.Expand.X+chatLayout.Expand.Z/2;ChatExpandY=chatLayout.Expand.Y+chatLayout.Expand.W/2;
		// Keep the existing Stop and connection controls in the chat's header.
		Vector4 toggle=HudLayout.Calculate(HudWidth,HudHeight).SessionToggle;toggle.Y=chatLayout.Panel.Y+6;Put(sessionToggle,toggle);SessionToggleX=toggle.X+toggle.Z/2;SessionToggleY=toggle.Y+toggle.W/2;
		Place(stopButton,Vector2.Zero,toggle.X-76,toggle.Y,70,toggle.W);StopActionX=toggle.X-41;StopActionY=toggle.Y+toggle.W/2;
		bool compact=HudLayout.Calculate(HudWidth,HudHeight).Compact;Vector4 map=HudLayout.Calculate(HudWidth,HudHeight).Map;
		Vector4 region=HudLayout.Calculate(HudWidth,HudHeight).Region;
		Vector4 partyButton=compact ? new(region.X+region.Z-76,region.Y+region.W-25,74,22) : new(8,map.Y+map.W+6,114,24);Put(partyToggle,partyButton);PartyToggleX=partyButton.X+partyButton.Z/2;PartyToggleY=partyButton.Y+partyButton.W/2;
		if(compact)Place(statusText,Vector2.Zero,region.X+12,region.Y+29,MathF.Max(24,region.Z-96),14);
		partyRect=compact ? new(8,8,MathF.Min(260,HudWidth-24),116) : new(8,partyButton.Y+28,260,162);Put(partyPanel,partyRect);
		Place(partyText,Vector2.Zero,partyRect.X+8,partyRect.Y+6,partyRect.Z-16,partyRect.W-12);Ui.SetFontSize(partyText,compact ? 10 : 12);Ui.SetClip(partyText,true);
		Place(partyLeave,Vector2.Zero,partyRect.X+partyRect.Z-60,partyRect.Y+4,52,22);PartyLeaveX=partyRect.X+partyRect.Z-34;PartyLeaveY=partyRect.Y+15;
		float y=partyRect.Y+partyRect.W-26,w=(partyRect.Z-24)/3;Place(partyAccept,Vector2.Zero,partyRect.X+6,y,w,22);Place(partyDecline,Vector2.Zero,partyRect.X+12+w,y,w,22);Place(partyNext,Vector2.Zero,partyRect.X+18+w*2,y,w,22);
		PartyAcceptX=partyRect.X+6+w/2;PartyAcceptY=y+11;PartyDeclineX=partyRect.X+12+w+w/2;PartyDeclineY=y+11;
	}
	private void SocialWelcome()
	{
		social.NewConnection();socialCaptureFrame=false;
		if(socialProfile==PlayerId)return;
		socialProfile=PlayerId;social.ClearMuted();
		try
		{
			if(SaveData.TryRead("oathmere_mutes_"+PlayerId,out string text))
			{
				using JsonDocument saved=JsonDocument.Parse(text);if(saved.RootElement.ValueKind==JsonValueKind.Array && saved.RootElement.GetArrayLength()<=128)
					foreach(JsonElement id in saved.RootElement.EnumerateArray())if(id.TryGetUInt64(out ulong value) && value>0)social.SetMuted(value,true);
			}
		}
		catch(Exception error) when(error is JsonException or System.IO.IOException or InvalidOperationException or FormatException){commandNotice.Show("Muted names could not be restored.");}
	}
	private bool ReadSocialPacket(JsonElement root)
	{
		if(!root.TryGetProperty("type",out JsonElement type))return false;
		if(type.GetString()=="welcome"){social.NewConnection();return false;}
		if(type.GetString()!="social")return false;
		if(!Connected)return true;
		if(socialProfile!=PlayerId)SocialWelcome();
		SocialMessage message=SocialProtocol.ReadMessage(root);
		if(!social.Add(message))return true;
		if(message.Channel=="nearby" && message.Player<=int.MaxValue && (speech.Count<16 || speech.ContainsKey(message.Player)))
		{
			if(!speech.TryGetValue(message.Player,out Speech? bubble))
			{
				bubble=new(){Label=new WorldLabel(270,28,canvas,outlineWidth:1.25f)};bubble.Label.SetFontSize(13);bubble.Label.SetColor(new(.98f,.95f,.82f,1));speech.Add(message.Player,bubble);
			}
			bubble.Remaining=4;bubble.Text=ChatUiLogic.Clip(message.Kind=="greet" ? "Hello!" : message.Text,48);
		}
		return true;
	}
	private void ReadSocialSnapshot(JsonElement root)
	{
		ReadDisplayName();
		if(socialProfile!=PlayerId)SocialWelcome();
		ulong previousParty=social.PartyId;int previousInvites=social.Invites.Count;
		social.ReadSnapshot(root,Math.Max(0,actors.Count-1));SocialOnlineCount=social.OnlineCount;SocialNearbyCount=social.NearbyCount;
		PartyMemberCount=social.Members.Count;PartyInviteCount=social.Invites.Count;
		if(!HudLayout.Calculate(HudWidth,HudHeight).Compact && (social.PartyId!=previousParty && social.PartyId>0 || PartyInviteCount>previousInvites))PartyRosterOpen=true;
	}
	private void SendSocial(string type,string extra="")
	{
		if(!Connected || connection==null){commandNotice.Show("Connect to speak with other travellers.");return;}
		CommandSequence=++sequence;
		if(!connection.Send("{\"v\":1,\"type\":"+Quote(type)+",\"seq\":"+sequence+extra+"}"))LoseConnection("Send failed: "+connection.LastError);
	}
	private void ReleaseSocialFocus(){Ui.ClearFocus();keyboardUiMode=false;}
	private void InvitePlayer(int id){SendSocial("party_invite",",\"target\":"+id);ReleaseSocialFocus();}
	private void GreetPlayer(int id){SendSocial("greet",",\"target\":"+id);ReleaseSocialFocus();}
	private void ToggleMuted(int id)
	{
		bool muted=!social.IsMuted((ulong)id);if(!social.SetMuted((ulong)id,muted)){commandNotice.Show("Mute list full. Type /unmuteall in chat to clear it.");ReleaseSocialFocus();return;}
		if(speech.Remove((ulong)id,out Speech? bubble))bubble.Label.Destroy();
		List<string> ids=new();foreach(ulong value in social.Muted)ids.Add(value.ToString(CultureInfo.InvariantCulture));
		string notice=muted ? "Traveller muted. Right-click them to unmute." : "Traveller unmuted.";
		try{SaveData.Write("oathmere_mutes_"+PlayerId,"["+string.Join(",",ids)+"]");}catch(System.IO.IOException){notice+=" This change could not be saved.";}
		commandNotice.Show(notice);ReleaseSocialFocus();
	}
	private void ClearAllMuted()
	{
		social.ClearMuted();string notice="Muted travellers cleared.";
		try{SaveData.Write("oathmere_mutes_"+PlayerId,"[]");}catch(System.IO.IOException){notice+=" This change could not be saved.";}
		commandNotice.Show(notice);
	}
	private void SocialDisconnected()
	{
		displayIdentity.ResetConnection();
		socialNameColors.Clear();
		social.NewConnection();SocialOnlineCount=SocialNearbyCount=PartyMemberCount=PartyInviteCount=0;PartyRosterOpen=false;
		foreach(Speech bubble in speech.Values)bubble.Label.Destroy();speech.Clear();
		socialLabelPlacements.Clear();
		if(chatInput.IsValid){Ui.SetTextBoxText(chatInput,"");Ui.ClearFocus();}ChatEditing=false;socialCaptureFrame=false;
	}
	private void DestroySocial(){SocialDisconnected();socialReady=false;}
	private void RestorePreferredName()
	{
		string? saved=null;
		try{if(SaveData.TryRead("oathmere_name",out string value))saved=value;}catch(System.IO.IOException){saveWarning="This device could not read its preferred name.";}
		pendingName=DisplayName=DisplayNameState.Preferred(saved);Ui.SetTextBoxText(nameBox,pendingName);
	}
	private void ReadDisplayName()
	{
		if(!actors.TryGetValue(PlayerId,out Actor? own))return;
		DisplayNameObservation observed=displayIdentity.Observe(PlayerId,own.Name,Ui.GetTextBoxText(nameBox),Ui.IsEditing(nameBox),Ui.WasSubmitted(nameBox),Ui.WasActivated(reconnectButton));
		if(!observed.Changed)return;
		pendingName=DisplayName=own.Name;if(observed.ReplaceDraft)Ui.SetTextBoxText(nameBox,own.Name);
		try{SaveData.Write("oathmere_name",own.Name);}catch(System.IO.IOException){saveWarning="Your name is saved on the world, but this device could not remember it.";}
	}
	private void ApplyDisplayName()
	{
		if(!VillageProtocol.TryNickname(Ui.GetTextBoxText(nameBox),out string name,out string error)){commandNotice.Show(error);Ui.BeginEdit(nameBox);return;}
		SendSocial("rename",",\"name\":"+Quote(name));commandNotice.Show("Applying name...");ReleaseSocialFocus();
	}
}
