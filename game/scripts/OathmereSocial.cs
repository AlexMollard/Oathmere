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
	public int ChatAwayUnread;
	public float ChatOpenX,ChatOpenY;
	private ulong chatClosedVersion;
	private Entity chatOpen,chatOpenIcon,chatOpenBadge,chatOpenCount;
	private bool ChatAway=>ChatCollapsed && ribbonShown;
	public bool ChatEditing,ChatExpanded,ChatCollapsed,PartyRosterOpen;
	public float ChatCollapseX,ChatCollapseY;
	public bool ChatReading,ChatCanOlder,ChatCanNewer;
	public int ChatHistoryOffset,ChatUnreadCount,ChatHistoryRows,ChatVisibleRows,ChatDisplayedRows;
	public float ChatOlderX,ChatOlderY,ChatNewerX,ChatNewerY,ChatLatestX,ChatLatestY;
	public string ChatChannel="nearby",ChatPreview="",PartySummary="";
	// Screen centres of the chat tabs in index order (Near|World|Party|All), for ordinary-input QA routes.
	public string ChatTabCentres="";
	public float ChatInputX,ChatInputY,ChatExpandX,ChatExpandY,PartyToggleX,PartyToggleY,PartyAcceptX,PartyAcceptY,PartyDeclineX,PartyDeclineY,PartyLeaveX,PartyLeaveY,PartyNextX,PartyNextY,PartyCloseX,PartyCloseY,PartyChatX,PartyChatY;
	private bool socialCaptureFrame,socialReady,socialHeaderPassFrame;
	private int socialProfile,partyInviteIndex;
	private string socialLastFeedback="";
	private Entity chatLog,chatInput,chatExpand,chatCollapse,chatCollapseIcon,chatOlder,chatNewer,chatLatest,partyToggle,partyPanel,partyAccept,partyDecline,partyNext,partyLeave,partyClose,partyChat;
	private PartyBoardLayout partyBoard;
	private readonly Entity[] chatChannels=new Entity[4];
	private ChatLayout chatLayout;
	private ChatDockLayout socialDock;
	private bool socialDockModal;
	private bool socialDockFullscreen;
	private bool SocialModalOpen=>RecipeOpen || SkillsOpen || JournalOpen || DialogueOpen || SessionOpen || MapExpanded || AppearanceOpen || SuppliesOpen || GearOpen || CompactHud && BackpackOpen;
	private Vector4 partyRect;
	private readonly Dictionary<ulong,Speech> speech=new();
	private readonly Dictionary<int,(uint Entity,bool Party)> socialNameColors=new();
	private sealed class Speech {public required WorldLabel Label;public string Text="";public float Remaining;}
	public bool SocialKeyboardCaptured=>ChatUiLogic.KeyboardCaptured(socialHeaderPassFrame,socialCaptureFrame,chatInput.IsValid && Ui.IsEditing(chatInput));
	private float SocialChatCanvasExtraHeight=>ChatExpanded && !ChatCollapsed ?ChatUiLogic.Layout(HudWidth,HudHeight,true).Panel.W-ChatUiLogic.Layout(HudWidth,HudHeight,false).Panel.W : 0;
	public float SocialChatExtraHeight=>SocialChatCanvasExtraHeight*HudScale;
	public float SocialPanelTop=>chatLayout.Panel.Y*HudScale;
	private bool SocialContainsPointer()=>socialReady && ChatAway && (chatOpen.ActiveInHierarchy && Ui.Contains(chatOpen,Input.MousePosition) || PartyRosterOpen && Contains(partyRect,HudPointer)) || socialReady && socialDock.Visible && (Contains(socialDock.Panel,HudPointer) || socialDock.HistoryVisible && (PartyRosterOpen && Contains(partyRect,HudPointer) || partyToggle.ActiveInHierarchy && Ui.Contains(partyToggle,Input.MousePosition)));
	private void BuildSocialHud()
	{
		RestorePreferredName();
		BuildChatChrome();
		// The hover/action hint shows in the input row; creation order is draw order, so it is rebuilt above the new well.
		hoverText.SetActive(false);hoverText=TextElement(new(0,1),32,-85,675,22,"",15,Gold);hoverText.SetActive(false);
		// RsChat anchors the newest line just above the input well.
		chatLog=TextElement(Vector2.Zero,0,0,1,1,"",12,Cream);Ui.SetClip(chatLog,true);Ui.SetTextWrap(chatLog,false);Ui.SetTextAlign(chatLog,UiHAlign.Left,UiVAlign.Bottom);
		// The ChatField prefab carries RsChat's transparent field and #757575 placeholder (no script setters exist); the stock box is the fallback.
		Entity field=Scene.Instantiate("ChatField");if(field.IsValid)field.SetParent(canvas);
		chatInput=hudWidgets.Own(field.IsValid ? field : Ui.CreateTextBox(canvas));Ui.SetPlaceholder(chatInput,"[Nearby] Enter to chat...");Ui.SetMaxLength(chatInput,240);Ui.SetContentType(chatInput,UiContentType.Any);Ui.SetFont(chatInput,HudTheme.BodyFont);Ui.SetFontSize(chatInput,12);Ui.SetTextColor(chatInput,Cream);
		StyleChatPanel(bottomPanel);Ui.SetTextAlign(hoverText,UiHAlign.Left,UiVAlign.Middle);
		chatExpand=FlatButton("More");
		// RsChat's header chevron: a client-only collapse to the tabs and well. The glyph is a separate label so it can turn about its centre.
		chatCollapse=FlatButton("");chatCollapseIcon=ShellText(OathmereIcons.ChevronDown,16,HudTheme.Muted,OathmereIcons.Family);Ui.SetTextAlign(chatCollapseIcon,UiHAlign.Center,UiVAlign.Middle);
		chatOpen=Button("",Vector2.Zero,0,0,1,1);chatOpenIcon=ShellText(OathmereIcons.Chat,20,HudTheme.Accent,OathmereIcons.Family);Ui.SetTextAlign(chatOpenIcon,UiHAlign.Center,UiVAlign.Middle);
		chatOpenBadge=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(chatOpenBadge,HudTheme.Error);Ui.SetImageCornerRadius(chatOpenBadge,8);
		chatOpenCount=ShellText("",11,PartyBadgeInk,HudTheme.BoldFont);Ui.SetTextAlign(chatOpenCount,UiHAlign.Center,UiVAlign.Middle);
		chatOlder=Button("Older",Vector2.Zero,0,0,1,1);chatNewer=Button("Newer",Vector2.Zero,0,0,1,1);chatLatest=FlatButton("Latest");
		for(int i=0;i<4;i++)chatChannels[i]=FlatButton(ChatUiLogic.Channel(i).Label);
		chatPartyBadge=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(chatPartyBadge,HudTheme.Error);Ui.SetImageCornerRadius(chatPartyBadge,8);
		chatPartyBadgeText=ShellText("",11,PartyBadgeInk,HudTheme.BoldFont);Ui.SetText(chatPartyBadgeText,"");Ui.SetTextAlign(chatPartyBadgeText,UiHAlign.Center,UiVAlign.Middle);
		chatMeasure=ShellText("",15,Vector4.Zero);Ui.SetText(chatMeasure,"");chatMeasureBold=ShellText("",15,Vector4.Zero,HudTheme.BoldFont);Ui.SetText(chatMeasureBold,"");
		partyToggle=Button("Party",Vector2.Zero,0,0,1,1);partyPanel=FramedPanel(Vector2.Zero,0,0,1,1);
		BuildPartyBoard();
		socialReady=true;LayoutSocialHud();
	}
	private static readonly Vector4 PartyBadgeInk=new(26/255f,13/255f,11/255f,1);
	private void LayoutSocialHud()
	{
		if(!socialReady)return;
		string badgeText=ChatUiLogic.BadgeText(ChatPartyUnread);
		float badgeWidth=badgeText.Length==0 ? 0 : ChatLayout.BadgeWidth(Ui.MeasureTextWidth(chatPartyBadgeText,badgeText));
		chatLayout=ChatUiLogic.Layout(HudWidth,HudHeight,ChatExpanded,ChatReaderActive,ChatCollapsed,ChatLayout.BadgeSpace(badgeWidth,!CompactHud));
		socialDockModal=SocialModalOpen;socialDockFullscreen=MapExpanded || AppearanceOpen || DialogueOpen;socialDock=ChatUiLogic.Dock(HudLayout.Calculate(HudWidth,HudHeight),chatLayout,socialDockModal,socialDockFullscreen,ChatAway);
		void Put(Entity entity,Vector4 rect)=>Place(entity,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);
		Put(bottomPanel,socialDock.Panel);Put(chatLog,chatLayout.Log);Put(chatInput,socialDock.Input);Put(chatExpand,chatLayout.Expand);
		Put(chatOlder,chatLayout.Older);Put(chatNewer,chatLayout.Newer);Put(chatLatest,chatLayout.Latest);Put(chatCollapse,chatLayout.Chevron);
		Vector4 chevron=chatLayout.Chevron;PlaceTurned(chatCollapseIcon,new(chevron.X+chevron.Z/2,chevron.Y+chevron.W/2),chevron.Z,chevron.W,ChatCollapsed && !ribbonShown ? 180 : 0);Ui.SetText(chatCollapseIcon,ribbonShown ? OathmereIcons.Close : OathmereIcons.ChevronDown);
		ChatCollapseX=(chevron.X+chevron.Z/2)*HudScale;ChatCollapseY=(chevron.Y+chevron.W/2)*HudScale;
		foreach(Entity control in new[]{chatExpand,chatOlder,chatNewer,chatLatest})if(hudSkins.TryGetValue(control,out HudSkin? label))Ui.SetFontSize(label.Label,control==chatExpand && !CompactHud ? 14 : 12);
		Vector2 Center(Vector4 r)=>r.Z>0 && r.W>0 ? HudScreen(new Vector2(r.X+r.Z/2,r.Y+r.W/2)) : default;
		Vector2 older=Center(chatLayout.Older),newer=Center(chatLayout.Newer),latest=Center(chatLayout.Latest);
		ChatOlderX=older.X;ChatOlderY=older.Y;ChatNewerX=newer.X;ChatNewerY=newer.Y;ChatLatestX=latest.X;ChatLatestY=latest.Y;
		Ui.SetFontSize(chatLog,chatLayout.Font);Ui.SetFontSize(chatInput,chatLayout.Font);Ui.SetTextWrap(chatLog,false);Ui.SetTextLineHeight(chatLog,chatLayout.LineHeight);
		List<string> tabCentres=new();
		for(int i=0;i<4;i++)
		{
			Vector4 tab=chatLayout.Channel(i);Put(chatChannels[i],tab);tabCentres.Add(string.Create(CultureInfo.InvariantCulture,$"{(tab.X+tab.Z/2)*HudScale:0.#},{(tab.Y+tab.W/2)*HudScale:0.#}"));
			if(hudSkins.TryGetValue(chatChannels[i],out HudSkin? skin)){Ui.SetFontSize(skin.Label,CompactHud ? 12 : 14);Ui.SetText(skin.Label,ChatUiLogic.TabLabel(i,CompactHud));}
		}
		LayoutPartyBadge(badgeText,badgeWidth);
		Ui.SetFontSize(chatMeasure,chatLayout.Font);Ui.SetFontSize(chatMeasureBold,chatLayout.Font);
		ChatTabCentres=string.Join("|",tabCentres);
		ChatInputX=(socialDock.Input.X+socialDock.Input.Z/2)*HudScale;ChatInputY=(socialDock.Input.Y+socialDock.Input.W/2)*HudScale;ChatExpandX=(chatLayout.Expand.X+chatLayout.Expand.Z/2)*HudScale;ChatExpandY=(chatLayout.Expand.Y+chatLayout.Expand.W/2)*HudScale;
		// RsChat's header holds only the tabs, More and the chevron's space: Menu is on the ribbon, or in the row above the
		// dock tabs with Party and Stop when there is no ribbon; the desktop Stop lives in the activity card (LayoutActivityHud).
		HudLayout hud=HudLayout.Calculate(HudWidth,HudHeight);Vector4 menu=hud.SessionToggle;
		Put(sessionToggle,menu);SessionToggleX=(menu.X+menu.Z/2)*HudScale;SessionToggleY=(menu.Y+menu.W/2)*HudScale;
		Put(stopButton,hud.HasRibbon ? default : hud.Control(3));
		bool compact=CompactHud;
		partyLayoutKey=PartyLayoutKey();
		PartyPanelLayout party=PartyPanelLayout.Calculate(HudLayout.Calculate(HudWidth,HudHeight),chatLayout,PartyRosterNow(),PartyMeasure);
		Vector4 partyButton=party.Button;Put(partyToggle,partyButton);PartyToggleX=(partyButton.X+partyButton.Z/2)*HudScale;PartyToggleY=(partyButton.Y+partyButton.W/2)*HudScale;
		if(hudSkins.TryGetValue(partyToggle,out HudSkin? partySkin))Ui.SetFontSize(partySkin.Label,12);
		partyRect=party.Panel;partyBoard=party.Board;Put(partyPanel,partyRect);
		// Screen centres of the board's controls, for the ordinary-input drivers; the board itself is placed by RenderPartyBoard.
		Vector2 Centre(Vector4 r)=>r.Z>0 && r.W>0 ? new((r.X+r.Z/2)*HudScale,(r.Y+r.W/2)*HudScale) : default;
		Vector2 close=Centre(partyBoard.Close),chat=Centre(partyBoard.Chat),leave=Centre(partyBoard.Leave);
		PartyCloseX=close.X;PartyCloseY=close.Y;PartyChatX=chat.X;PartyChatY=chat.Y;PartyLeaveX=leave.X;PartyLeaveY=leave.Y;
		int buttons=social.Invites.Count>1 ? 3 : 2;Vector2 accept=Centre(partyBoard.InviteButton(0,buttons)),decline=Centre(partyBoard.InviteButton(1,buttons)),next=social.Invites.Count>1 ? Centre(partyBoard.InviteButton(2,buttons)) : default;
		if(partyBoard.Invites==0)accept=decline=next=default;
		PartyAcceptX=accept.X;PartyAcceptY=accept.Y;PartyDeclineX=decline.X;PartyDeclineY=decline.Y;PartyNextX=next.X;PartyNextY=next.Y;
	}
	// Names the board shows, self marked "(you)"; the layout wraps and sizes the cards from them
	private PartyRoster PartyRosterNow()
	{
		List<string> names=new();foreach(SocialMember member in social.Members)names.Add(PartyUiLogic.MemberName(member.Name,member.Id==(ulong)PlayerId));
		return new(names,social.Invites.Count,social.PartyId>0);
	}
	private string PartyLayoutKey()=>string.Join("|",PartyRosterNow().Names)+"#"+social.Invites.Count+"#"+(social.PartyId>0)+"#"+PartyMetricsReady+"#"+HudWidth+"x"+HudHeight;
	// Width of a name in the board's bold weight at a given size; before the font loads, an estimate keeps the layout finite
	private float PartyMeasure(string text,float font)
	{
		Ui.SetFontSize(partyMeasure,font);float width=Ui.MeasureTextWidth(partyMeasure,text);return width>=0 ? width : text.Length*font*.55f;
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
		// A refused social command (an invite that expired as it was answered, a busy chat) is a notice, not a protocol violation.
		if(type.GetString()=="social_error"){if(root.TryGetProperty("message",out JsonElement refusal) && refusal.ValueKind==JsonValueKind.String)commandNotice.Show(refusal.GetString() ?? "");return true;}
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
		RestorePanels();string? saved=null;
		try{if(SaveData.TryRead("oathmere_name",out string value))saved=value;}catch(System.IO.IOException){saveWarning="This device could not read its preferred name.";}
		pendingName=DisplayName=DisplayNameState.Preferred(saved);Ui.SetTextBoxText(nameBox,pendingName);
	}
	private void SavePanels()
	{
		try{SaveData.Write("oathmere_panels",ChatUiLogic.PanelState(BackpackClosed,ChatCollapsed));}catch(System.IO.IOException){saveWarning="This device could not remember which panels you closed.";}
	}
	private void RestorePanels()
	{
		try{if(SaveData.TryRead("oathmere_panels",out string value))(BackpackClosed,ChatCollapsed)=ChatUiLogic.ReadPanelState(value);}catch(System.IO.IOException){}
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
