using System;
using System.Collections.Generic;
using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	private int socialLogRevision=-1,socialLogFilter=-1,socialLogScroll=-1,socialLogLines=-1,socialLogReadRows=-1;
	private readonly List<string> socialVisualLines=new();
	private float socialLogWidth=-1;
	private float socialLogFont=-1;
	private int chatPinnedRows;
	private ChatVisualRow? chatReadingAnchor;
	private bool ChatReaderActive=>chatScroll>0 || chatReadingAnchor.HasValue;
	private int ChatReaderRows=>ChatReaderActive && chatPinnedRows>0 ? chatPinnedRows : chatLayout.Lines;
	private bool socialMetricsReady;
	private List<ChatVisualRow> socialVisualRows=new();
	private ulong socialHistoryVersion;
	private int chatUnread;
	private int chatFilter=3,chatScroll;
	private string partyLayoutKey="";
	// RsChat's Party unread pill (client-only); the measures wrap chat rows in the body weights without the log's own font runs
	public int ChatPartyUnread;
	private ulong partySeenVersion;
	private Entity chatPartyBadge,chatPartyBadgeText,chatMeasure,chatMeasureBold;
	// RsChat: "Party", a 6 unit gap, then the pill, centred on the label; the label centres in the tab's unbadged width.
	private void LayoutPartyBadge(string badgeText,float badgeWidth)
	{
		Ui.SetText(chatPartyBadgeText,badgeText);
		if(badgeWidth<=0 || !hudSkins.TryGetValue(chatChannels[2],out HudSkin? skin)){Place(chatPartyBadge,Vector2.Zero,0,0,0,0);Place(chatPartyBadgeText,Vector2.Zero,0,0,0,0);return;}
		Vector4 label=HudTheme.ButtonLabel(chatLayout.PartyLabel(badgeWidth));Place(skin.Label,Vector2.Zero,label.X,label.Y,label.Z,label.W);
		float text=MathF.Max(0,Ui.MeasureTextWidth(skin.Label,ChatUiLogic.TabLabel(2,CompactHud)));
		Vector4 pill=chatLayout.BadgePill(badgeWidth,text);Ui.SetImageCornerRadius(chatPartyBadge,pill.W/2);
		Place(chatPartyBadge,Vector2.Zero,pill.X,pill.Y,pill.Z,pill.W);Place(chatPartyBadgeText,Vector2.Zero,pill.X,pill.Y,pill.Z,pill.W);
	}
	// Counts party lines that land while another tab is open; opening Party clears the pill.
	private void UpdatePartyUnread()
	{
		bool partyOpen=chatFilter==2;
		if(partySeenVersion==social.HistoryVersion && !(partyOpen && ChatPartyUnread>0))return;
		string before=ChatUiLogic.BadgeText(ChatPartyUnread);
		ulong firstKey=social.HistoryVersion-(ulong)social.Messages.Count+1;
		ChatPartyUnread=ChatUiLogic.PartyUnread(ChatPartyUnread,social.Messages,firstKey,partySeenVersion,partyOpen,(ulong)PlayerId,social.IsMuted);
		partySeenVersion=social.HistoryVersion;
		if(ChatUiLogic.BadgeText(ChatPartyUnread)!=before)LayoutSocialHud();
	}
	// Closed on desktop, the chat leaves one button that counts what other travellers have said since.
	private void SetChatCollapsed(bool collapsed)
	{
		if(ChatCollapsed==collapsed)return;
		ChatCollapsed=collapsed;chatClosedVersion=social.HistoryVersion;SavePanels();
	}
	private void UpdateChatOpenButton(bool away)
	{
		SetHudActive(chatOpen,away);chatOpenIcon.SetActive(away);
		ulong firstKey=social.HistoryVersion-(ulong)social.Messages.Count+1;
		ChatAwayUnread=ChatAway ? ChatUiLogic.UnreadSince(social.Messages,firstKey,chatClosedVersion,(ulong)PlayerId,social.IsMuted) : 0;
		string count=ChatUiLogic.BadgeText(ChatAwayUnread);bool badge=away && count.Length>0;
		chatOpenBadge.SetActive(badge);chatOpenCount.SetActive(badge);Ui.SetText(chatOpenCount,count);if(!away)return;
		Vector4 r=ChatUiLogic.OpenButton(HudLayout.Calculate(HudWidth,HudHeight));Vector4 pill=new(r.X+r.Z-12,r.Y-4,18,16);
		Place(chatOpen,Vector2.Zero,r.X,r.Y,r.Z,r.W);Place(chatOpenIcon,Vector2.Zero,r.X,r.Y,r.Z,r.W);
		Place(chatOpenBadge,Vector2.Zero,pill.X,pill.Y,pill.Z,pill.W);Place(chatOpenCount,Vector2.Zero,pill.X,pill.Y,pill.Z,pill.W);
		ChatOpenX=(r.X+r.Z/2)*HudScale;ChatOpenY=(r.Y+r.W/2)*HudScale;
	}
	// The action hint normally borrows the chat's input row; without one it sits beside the button.
	private void PlaceAwayHint()
	{
		Vector4 r=ChatUiLogic.OpenButton(HudLayout.Calculate(HudWidth,HudHeight));float x=r.X+r.Z+8;
		Place(chatWell,Vector2.Zero,x,r.Y+3,340,34);Place(hoverText,Vector2.Zero,x+12,r.Y+3,316,34);
	}
	private void ResumeSocialChat()
	{
		CloseAllPanels();if(ChatAway)SetChatCollapsed(false);
		LayoutSocialHud();Ui.BeginEdit(chatInput);socialCaptureFrame=true;ChatEditing=true;
	}
	private bool HandleSocialInput()
	{
		socialCaptureFrame=false;socialHeaderPassFrame=false;if(!socialReady)return false;
		if(partyLayoutKey!=PartyLayoutKey())LayoutSocialHud();
		if(ChatUiLogic.HeaderPassThrough(Ui.WasActivated(sessionToggle),Ui.WasActivated(stopButton) || Ui.WasActivated(activityStop)))
		{
			socialHeaderPassFrame=true;ReleaseSocialFocus();ChatEditing=false;return false;
		}
		bool editing=Ui.IsEditing(chatInput),submitted=Ui.WasSubmitted(chatInput),cancelled=Ui.WasCancelled(chatInput),opened=false;
		bool click=socialDock.Visible && Input.IsMousePressed(MouseButton.Left) && Contains(socialDock.Input,HudPointer);
		if(ChatUiLogic.ResumeFromModal(SocialModalOpen,!ContextOpen && Input.IsKeyPressed(Key.Enter),click,Ui.IsEditing(nameBox) || Ui.WasSubmitted(nameBox),submitted)){ResumeSocialChat();return true;}
		if(submitted)
		{
			string draft=Ui.GetTextBoxText(chatInput);
			if(draft.Trim().Length>0)
			{
				if(!ChatUiLogic.TryMessage(draft,out string text,out string error)){commandNotice.Show(error);Ui.BeginEdit(chatInput);}
				else if(text.Equals("/unmuteall",StringComparison.OrdinalIgnoreCase)){ClearAllMuted();Ui.SetTextBoxText(chatInput,"");ReleaseSocialFocus();}
				else if(ChatChannel=="party" && social.PartyId==0){commandNotice.Show("Join a party before using party chat.");Ui.BeginEdit(chatInput);}
				else {SendSocial("chat",",\"channel\":"+Quote(ChatChannel)+",\"text\":"+Quote(text));Ui.SetTextBoxText(chatInput,"");ReleaseSocialFocus();}
			}
			else ReleaseSocialFocus();
		}
		if(cancelled){Ui.SetTextBoxText(chatInput,"");ReleaseSocialFocus();}
		ChatFocusPolicy focus=new(SocialModalOpen || ContextOpen,Ui.IsEditing(nameBox) || editing,keyboardUiMode && Ui.HasFocus);
		if(Input.IsKeyPressed(Key.Enter) && focus.EnterToChatAllowed && !submitted)
		{
			if(ChatAway){SetChatCollapsed(false);LayoutSocialHud();}
			Ui.BeginEdit(chatInput);opened=true;
		}
		socialCaptureFrame=ChatUiLogic.CaptureKeys(editing,opened,submitted,cancelled);ChatEditing=Ui.IsEditing(chatInput);
		if(socialCaptureFrame)return true;
		if(!focus.PointerControlsAllowed){PartyRosterOpen=false;return false;}
		if(ChatAway && Ui.WasActivated(chatOpen)){SetChatCollapsed(false);LayoutSocialHud();LayoutActivityHud();ReleaseSocialFocus();return true;}
		// Collapsing returns the reader to the latest line so expanding shows the newest history.
		if(socialDock.HistoryVisible && Ui.WasActivated(chatCollapse)){SetChatCollapsed(!ChatCollapsed);ScrollChat(0);if(ChatAway)LayoutSocialHud();LayoutActivityHud();ReleaseSocialFocus();return true;}
		if(socialDock.HistoryVisible && !ChatCollapsed && Ui.WasActivated(chatExpand)){ChatExpanded=!ChatExpanded;LayoutSocialHud();LayoutActivityHud();ReleaseSocialFocus();return true;}
		if(socialDock.HistoryVisible && ChatExpanded && Ui.WasActivated(chatOlder)){ScrollChat(chatScroll+ChatReaderRows);ReleaseSocialFocus();return true;}
		if(socialDock.HistoryVisible && ChatExpanded && Ui.WasActivated(chatNewer)){ScrollChat(chatScroll-ChatReaderRows);ReleaseSocialFocus();return true;}
		if(socialDock.HistoryVisible && ChatReaderActive && Ui.WasActivated(chatLatest)){ScrollChat(0);ReleaseSocialFocus();return true;}
		// The board's Party chat button picks the same Party tab (index 2) as the tab itself.
		int picked=-1;for(int i=0;i<chatChannels.Length;i++)if(Ui.WasActivated(chatChannels[i]))picked=i;
		if(PartyRosterOpen && Ui.WasActivated(partyChat))picked=2;
		if(picked>=0)
		{
			chatFilter=picked;ChatChannel=ChatUiLogic.Channel(picked).Wire;chatScroll=chatUnread=chatPinnedRows=0;chatReadingAnchor=null;LayoutSocialHud();
			Ui.SetPlaceholder(chatInput,"["+ChatChannel+"] Enter to chat...");ReleaseSocialFocus();return true;
		}
		if(Ui.WasActivated(partyToggle)){PartyRosterOpen=!PartyRosterOpen;ReleaseSocialFocus();return true;}
		if(PartyRosterOpen)
		{
			if(Input.IsKeyPressed(Key.Escape) || Ui.WasActivated(partyClose)){PartyRosterOpen=false;ReleaseSocialFocus();return true;}
			if(Ui.WasActivated(partyLeave)){SendSocial("party_leave");ReleaseSocialFocus();return true;}
			if(social.Invites.Count>0)
			{
				SocialInvite invite=social.Invites[partyInviteIndex%social.Invites.Count];
				if(Ui.WasActivated(partyAccept)){SendSocial("party_accept",",\"invite\":"+invite.Id);ReleaseSocialFocus();return true;}
				if(Ui.WasActivated(partyDecline)){SendSocial("party_decline",",\"invite\":"+invite.Id);ReleaseSocialFocus();return true;}
				if(Ui.WasActivated(partyNext)){partyInviteIndex=(partyInviteIndex+1)%social.Invites.Count;ReleaseSocialFocus();return true;}
			}
			if(Input.IsMousePressed(MouseButton.Left) && !Contains(partyRect,HudPointer) && !Ui.Contains(partyToggle,Input.MousePosition))PartyRosterOpen=false;
		}
		if(!ChatCollapsed && Contains(chatLayout.Log,HudPointer) && Input.ScrollDelta.Y!=0)
		{
			ScrollChat(chatScroll+(int)MathF.Sign(Input.ScrollDelta.Y)*3);return true;
		}
		return SocialContainsPointer() && (Input.IsMousePressed(MouseButton.Left) || Input.IsMouseReleased(MouseButton.Left) || Input.IsMousePressed(MouseButton.Right));
	}
	private void ScrollChat(int offset)
	{
		int count=socialVisualRows.Count,rows=ChatReaderRows,first=Math.Max(0,count-rows-chatScroll);
		if(offset<=0){chatScroll=chatPinnedRows=chatUnread=0;chatReadingAnchor=null;}
		else
		{
			if(!ChatReaderActive && first==0)return;
			first=Math.Clamp(count-rows-offset,0,Math.Max(0,count-1));
			int visible=Math.Min(chatLayout.Lines,Math.Max(1,count-first-1));
			chatScroll=Math.Max(0,count-visible-first);chatPinnedRows=visible<chatLayout.Lines ? visible : 0;
			chatReadingAnchor=count>0 ? socialVisualRows[first] : null;
		}
		LayoutSocialHud();
	}
	private void UpdateChatReaderControls(bool history)
	{
		ChatHistoryOffset=chatScroll;ChatUnreadCount=chatUnread;ChatHistoryRows=socialVisualLines.Count;ChatVisibleRows=chatLayout.Lines;ChatDisplayedRows=Math.Min(socialVisualLines.Count,ChatReaderRows);ChatReading=ChatReaderActive;
		ChatCanOlder=Math.Max(0,socialVisualLines.Count-ChatReaderRows-chatScroll)>0;ChatCanNewer=ChatReaderActive;
		SetHudActive(chatOlder,history && chatLayout.Expanded);SetHudActive(chatNewer,history && chatLayout.Expanded);SetHudActive(chatLatest,history && chatLayout.Reading);
		SetHudInteractable(chatOlder,ChatCanOlder);SetHudInteractable(chatNewer,ChatCanNewer);
		if(hudSkins.TryGetValue(chatExpand,out HudSkin? expand))Ui.SetText(expand.Label,ChatExpanded ? "Less" : "More");
		if(hudSkins.TryGetValue(chatLatest,out HudSkin? latest))Ui.SetText(latest.Label,chatUnread>0 ? "Latest +"+chatUnread : "Latest");
	}
	private void UpdateSocial(float deltaTime)
	{
		if(!socialReady)return;
		ChatEditing=Ui.IsEditing(chatInput);ChatMessageCount=social.Messages.Count;
		if(Feedback.Length>0 && Feedback!=socialLastFeedback){socialLastFeedback=Feedback;social.AddSystem(ItemText(Feedback));}
		feedbackHeading.SetActive(false);messageText.SetActive(false);
		if(socialDockModal!=SocialModalOpen || socialDockFullscreen!=(MapExpanded || AppearanceOpen || DialogueOpen) || chatLayout.Reading!=(ChatReaderActive && !ChatCollapsed))LayoutSocialHud();
		bool visible=socialDock.Visible,history=socialDock.HistoryVisible;
		SetHudActive(bottomPanel,visible);chatLog.SetActive(history && !ChatCollapsed);chatInput.SetActive(visible);SetHudActive(chatExpand,history && !ChatCollapsed);
		SetHudActive(chatCollapse,history);chatCollapseIcon.SetActive(history);
		SetHudActive(sessionToggle,socialDock.HeaderVisible);SetHudActive(stopButton,StopAvailable && !ribbonShown);
		// Reuse the inactive input row for the world's existing hover/action hint.
		// Clicking it still starts the real textbox; editing always shows the draft.
		bool away=ChatAway && !socialDockModal;UpdateChatOpenButton(away);
		bool hint=(history || away) && !ChatEditing && Ui.GetTextBoxText(chatInput).Length==0 && (hoverName.Length>0 || InventoryActionHint.Length>0 || DragItem.Length>0 || SelectedItem.Length>0);
		hoverText.SetActive(hint);Place(hoverText,Vector2.Zero,chatTextRect.X+TextBoxPadding,chatTextRect.Y,MathF.Max(0,chatTextRect.Z-2*TextBoxPadding),chatTextRect.W);Ui.SetFontSize(hoverText,chatLayout.Font);Ui.SetTextWrap(hoverText,false);Ui.SetClip(hoverText,true);
		if(hint && away)PlaceAwayHint();
		Ui.SetPlaceholder(chatInput,hint ? "" : ribbonShown ? "Press Enter to chat" : "["+ChatChannel+"] Enter to chat...");
		for(int i=0;i<chatChannels.Length;i++){SetHudActive(chatChannels[i],history);StyleTab(chatChannels[i],chatFilter==i);}
		UpdatePartyUnread();chatPartyBadge.SetActive(history && ChatPartyUnread>0);chatPartyBadgeText.SetActive(history && ChatPartyUnread>0);
		chatTabRule.SetActive(history);chatUnderline.SetActive(history);chatWell.SetActive(visible || hint && away);chatChip.SetActive(visible);chatChipText.SetActive(visible);chatSpeaker.SetActive(visible);
		chatTabGlint.SetActive(history && chatLayout.Desktop);
		// RsChat's 2 unit underline is the active tab's bottom border.
		if(history){Vector4 tab=chatLayout.Channel(chatFilter);Place(chatUnderline,Vector2.Zero,tab.X,tab.Y+tab.W-2,tab.Z,2);}
		LayoutChatInputRow();
		if(hudSkins.TryGetValue(sessionToggle,out HudSkin? menu))Ui.SetText(menu.Label,ribbonShown ? "" : SessionOpen ? "Close" : "Menu");
		if(!socialMetricsReady)socialMetricsReady=Ui.MeasureTextWidth(chatMeasure,"M")>=0 && Ui.MeasureTextWidth(chatMeasureBold,"M")>=0;
		if(!socialMetricsReady)
		{
			socialLogRevision=-1;Ui.SetText(chatLog,"Loading chat font...");Ui.SetTextRunColors(chatLog,ReadOnlySpan<TextColorRun>.Empty);Ui.SetTextRunFonts(chatLog,ReadOnlySpan<TextFontRun>.Empty);UpdateChatReaderControls(history);UpdatePartyUi();return;
		}
		bool rebuilt=socialLogRevision!=social.Revision || socialLogFilter!=chatFilter || socialLogWidth!=chatLayout.Log.Z || socialLogLines!=chatLayout.Lines || socialLogFont!=chatLayout.Font;
		if(rebuilt)
		{
			ulong firstKey=social.HistoryVersion-(ulong)social.Messages.Count+1;
			var current=ChatUiLogic.HistoryRows(social.Messages,ChatUiLogic.Channel(chatFilter).Filter,social.IsMuted,(ulong)PlayerId,chatLayout.Log.Z,text=>Ui.MeasureTextWidth(chatMeasure,text),firstKey,text=>Ui.MeasureTextWidth(chatMeasureBold,text));
			if(ChatReaderActive)
			{
				bool retained=false;if(chatReadingAnchor.HasValue)foreach(ChatVisualRow row in current)if(row.Message==chatReadingAnchor.Value.Message){retained=true;break;}
				ChatReaderAnchor reader=ChatUiLogic.PreserveReader(socialVisualRows,current,Math.Max(1,socialLogReadRows),chatLayout.Lines,chatScroll,chatReadingAnchor);chatScroll=reader.Offset;chatPinnedRows=reader.Rows<chatLayout.Lines ? reader.Rows : 0;
				if(!retained)chatReadingAnchor=null;
				ulong lastNew=0;foreach(ChatVisualRow row in current)if(row.Message>socialHistoryVersion && row.Message!=lastNew){chatUnread=Math.Min(64,chatUnread+1);lastNew=row.Message;}
			}
			socialVisualRows=current;socialVisualLines.Clear();foreach(ChatVisualRow row in current)socialVisualLines.Add(row.Text);
			socialHistoryVersion=social.HistoryVersion;socialLogRevision=social.Revision;socialLogFilter=chatFilter;socialLogWidth=chatLayout.Log.Z;socialLogLines=chatLayout.Lines;socialLogFont=chatLayout.Font;
		}
		int displayed=ChatReaderRows;
		if(rebuilt || socialLogScroll!=chatScroll || socialLogReadRows!=displayed)
		{
			ChatPage page=ChatUiLogic.Page(socialVisualLines,displayed,chatScroll);chatScroll=page.Offset;ChatPreview=page.Text;Ui.SetText(chatLog,ChatPreview);socialLogScroll=chatScroll;socialLogReadRows=displayed;
			ApplyChatRuns(ChatUiLogic.Runs(socialVisualRows,displayed,chatScroll));
			if(!ChatReaderActive){chatUnread=chatPinnedRows=0;chatReadingAnchor=null;}
			else if(!chatReadingAnchor.HasValue && socialVisualRows.Count>0)chatReadingAnchor=socialVisualRows[Math.Max(0,socialVisualRows.Count-displayed-chatScroll)];
		}
		if(chatLayout.Reading!=(ChatReaderActive && !ChatCollapsed))LayoutSocialHud();
		UpdateChatReaderControls(history);
		UpdatePartyUi();
		foreach(var pair in actors)
		{
			if(pair.Key==PlayerId)continue;bool party=IsSocialPartyMember(pair.Key);
			if(!socialNameColors.TryGetValue(pair.Key,out var previous) || previous.Entity!=pair.Value.Entity.Id || previous.Party!=party)
			{
				pair.Value.Label.SetColor(party ? new(.4f,.88f,.98f,1) : Cream);socialNameColors[pair.Key]=(pair.Value.Entity.Id,party);
			}
		}
	}
	// Chat resumption, Shift+Esc and the ribbon's Close all share one set: every panel the game can open.
	private void CloseAllPanels()
	{
		CloseStationRecipes();
		if(DialogueOpen){if(storyPending>0)SendCommand("stop");CloseDialogue();}
		SessionOpen=false;BackpackOpen=false;PartyRosterOpen=false;
		ResetWardrobe();SetMapExpanded(false);SetSkillsOpen(false);CloseContext();CancelInventoryGesture();
	}
	private void UpdatePartyUi()
	{
		if(partyLayoutKey!=PartyLayoutKey())LayoutSocialHud();
		bool visible=socialDock.HistoryVisible || ChatAway && !socialDockModal,open=PartyRosterOpen && visible;
		if(hudSkins.TryGetValue(partyToggle,out HudSkin? toggle))Ui.SetText(toggle.Label,"Party "+social.Members.Count+"/4"+(social.Invites.Count>0 ? " !" : ""));
		SetHudActive(partyToggle,Connected && visible && !ribbonShown);SetHudActive(partyPanel,open);SetHudActive(partyClose,open && partyBoard.Titled);
		// Party chat and Leave only mean something inside a party
		SetHudActive(partyLeave,open && social.PartyId>0);SetHudActive(partyChat,open && social.PartyId>0);
		bool invited=open && social.Invites.Count>0;
		SetHudActive(partyAccept,invited);SetHudActive(partyDecline,invited);SetHudActive(partyNext,invited && social.Invites.Count>1);
		// Plain-text roster for the QA state API and ordinary-input routes; the board draws the same data.
		List<string> rows=new(){"PARTY "+social.Members.Count+"/4 (* leader)"};
		if(social.Members.Count==0 && social.Invites.Count==0)rows.Add("Right-click player: Invite");
		foreach(SocialMember member in social.Members)rows.Add((member.Id==social.Leader ? "* " : "  ")+member.Name+" / "+(member.Online ? member.Health+" HP" : "reconnecting"));
		if(social.Invites.Count>0){SocialInvite invite=social.Invites[partyInviteIndex%social.Invites.Count];rows.Add("Invite: "+invite.Name+" ("+PartyUiLogic.Countdown(invite.ExpiresTick,(ulong)Math.Max(0,ServerTick))+"s)");}
		PartySummary=string.Join("\n",rows);
		RenderPartyBoard(open);
	}
}
