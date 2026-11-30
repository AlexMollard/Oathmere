using System;
using System.Collections.Generic;
using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	private int socialLogRevision=-1,socialLogFilter=-1,socialLogScroll=-1,socialLogCharacters=-1,socialLogLines=-1;
	private readonly List<string> socialVisualLines=new();
	private int chatFilter=3,chatScroll;
	private bool HandleSocialInput()
	{
		socialCaptureFrame=false;socialHeaderPassFrame=false;if(!socialReady)return false;
		if(ChatUiLogic.HeaderPassThrough(Ui.WasActivated(sessionToggle),Ui.WasActivated(stopButton)))
		{
			socialHeaderPassFrame=true;ReleaseSocialFocus();ChatEditing=false;return false;
		}
		bool editing=Ui.IsEditing(chatInput),submitted=Ui.WasSubmitted(chatInput),cancelled=Ui.WasCancelled(chatInput),opened=false;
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
		ChatFocusPolicy focus=new(DialogueOpen || SessionOpen || MapExpanded || ContextOpen || AppearanceOpen || SuppliesOpen || GearOpen,Ui.IsEditing(nameBox) || editing,keyboardUiMode && Ui.HasFocus);
		if(Input.IsKeyPressed(Key.Enter) && focus.EnterToChatAllowed && !submitted)
		{
			Ui.BeginEdit(chatInput);opened=true;
		}
		socialCaptureFrame=ChatUiLogic.CaptureKeys(editing,opened,submitted,cancelled);ChatEditing=Ui.IsEditing(chatInput);
		if(socialCaptureFrame)return true;
		if(!focus.PointerControlsAllowed){PartyRosterOpen=false;return false;}
		if(Ui.WasActivated(chatExpand)){ChatExpanded=!ChatExpanded;chatScroll=0;LayoutSocialHud();LayoutActivityHud();ReleaseSocialFocus();return true;}
		for(int i=0;i<chatChannels.Length;i++)if(Ui.WasActivated(chatChannels[i]))
		{
			chatFilter=i;ChatChannel=ChatUiLogic.Channel(i).Wire;chatScroll=0;
			Ui.SetPlaceholder(chatInput,"["+ChatChannel+"] Enter to chat...");ReleaseSocialFocus();return true;
		}
		if(Ui.WasActivated(partyToggle)){PartyRosterOpen=!PartyRosterOpen;ReleaseSocialFocus();return true;}
		if(PartyRosterOpen)
		{
			if(Input.IsKeyPressed(Key.Escape)){PartyRosterOpen=false;ReleaseSocialFocus();return true;}
			if(Ui.WasActivated(partyLeave)){SendSocial("party_leave");ReleaseSocialFocus();return true;}
			if(social.Invites.Count>0)
			{
				SocialInvite invite=social.Invites[partyInviteIndex%social.Invites.Count];
				if(Ui.WasActivated(partyAccept)){SendSocial("party_accept",",\"invite\":"+invite.Id);ReleaseSocialFocus();return true;}
				if(Ui.WasActivated(partyDecline)){SendSocial("party_decline",",\"invite\":"+invite.Id);ReleaseSocialFocus();return true;}
				if(Ui.WasActivated(partyNext)){partyInviteIndex=(partyInviteIndex+1)%social.Invites.Count;ReleaseSocialFocus();return true;}
			}
			if(Input.IsMousePressed(MouseButton.Left) && !Contains(partyRect,Input.MousePosition) && !Ui.Contains(partyToggle,Input.MousePosition))PartyRosterOpen=false;
		}
		if(ChatExpanded && Contains(chatLayout.Log,Input.MousePosition) && Input.ScrollDelta.Y!=0)
		{
			chatScroll=Math.Clamp(chatScroll+(int)MathF.Sign(Input.ScrollDelta.Y)*3,0,Math.Max(0,socialVisualLines.Count-chatLayout.Lines));return true;
		}
		return SocialContainsPointer() && (Input.IsMousePressed(MouseButton.Left) || Input.IsMouseReleased(MouseButton.Left) || Input.IsMousePressed(MouseButton.Right));
	}
	private void UpdateSocial(float deltaTime)
	{
		if(!socialReady)return;
		ChatEditing=Ui.IsEditing(chatInput);ChatMessageCount=social.Messages.Count;
		if(Feedback.Length>0 && Feedback!=socialLastFeedback){socialLastFeedback=Feedback;social.AddSystem(Feedback);chatScroll=0;}
		feedbackHeading.SetActive(false);messageText.SetActive(false);
		bool visible=!SessionOpen && !DialogueOpen && !MapExpanded && !AppearanceOpen && !SuppliesOpen && !GearOpen;
		chatLog.SetActive(visible);chatInput.SetActive(visible);SetHudActive(chatExpand,visible);
		// Reuse the inactive input row for the world's existing hover/action hint.
		// Clicking it still starts the real textbox; editing always shows the draft.
		bool hint=visible && !ChatEditing && Ui.GetTextBoxText(chatInput).Length==0 && (hoverName.Length>0 || InventoryActionHint.Length>0 || DragItem.Length>0 || SelectedItem.Length>0);
		hoverText.SetActive(hint);Place(hoverText,Vector2.Zero,chatLayout.Input.X+5,chatLayout.Input.Y,chatLayout.Input.Z-10,chatLayout.Input.W);Ui.SetFontSize(hoverText,chatLayout.Font);Ui.SetTextWrap(hoverText,true);
		Ui.SetPlaceholder(chatInput,hint ? "" : "["+ChatChannel+"] Enter to chat...");
		for(int i=0;i<chatChannels.Length;i++){SetHudActive(chatChannels[i],visible);if(hudSkins.TryGetValue(chatChannels[i],out HudSkin? skin))Ui.SetTextColor(skin.Label,chatFilter==i ? Gold : HudTheme.Muted);}
		if(hudSkins.TryGetValue(chatExpand,out HudSkin? expand))Ui.SetText(expand.Label,ChatExpanded ? "Less" : "More");
		if(hudSkins.TryGetValue(sessionToggle,out HudSkin? menu))Ui.SetText(menu.Label,SessionOpen ? "Close" : "Menu");
		int characters=Math.Max(12,(int)(chatLayout.Log.Z/(chatLayout.Font*.54f)));
		if(socialLogRevision!=social.Revision || socialLogFilter!=chatFilter || socialLogScroll!=chatScroll || socialLogCharacters!=characters || socialLogLines!=chatLayout.Lines)
		{
			socialVisualLines.Clear();socialVisualLines.AddRange(ChatUiLogic.HistoryLines(social.Messages,ChatUiLogic.Channel(chatFilter).Filter,social.IsMuted,(ulong)PlayerId,characters));
			ChatPage page=ChatUiLogic.Page(socialVisualLines,chatLayout.Lines,chatScroll);chatScroll=page.Offset;ChatPreview=page.Text;Ui.SetText(chatLog,ChatPreview);
			socialLogRevision=social.Revision;socialLogFilter=chatFilter;socialLogScroll=chatScroll;socialLogCharacters=characters;socialLogLines=chatLayout.Lines;
		}
		UpdatePartyUi();
		foreach(var pair in actors)
		{
			if(pair.Key==PlayerId)continue;bool party=IsSocialPartyMember(pair.Key);
			if(!socialNameColors.TryGetValue(pair.Key,out var previous) || previous.Entity!=pair.Value.Entity.Id || previous.Party!=party)
			{
				pair.Value.Label.SetColor(party ? new(.4f,.88f,.98f,1) : Cream);socialNameColors[pair.Key]=(pair.Value.Entity.Id,party);
			}
		}
		List<ulong> expired=new();foreach(var pair in speech)
		{
			Speech bubble=pair.Value;bubble.Remaining-=MathF.Max(0,deltaTime);
			if(bubble.Remaining<=0 || social.IsMuted(pair.Key)){bubble.Label.Destroy();expired.Add(pair.Key);continue;}
			Actor? actor=null;bool present=pair.Key<=int.MaxValue && actors.TryGetValue((int)pair.Key,out actor);
			bubble.Label.Track(present ? actor!.Entity.Position+Vector3.UnitY*2.8f : Vector3.Zero,present && WorldLabelsVisible ? bubble.Text : "");
		}
		foreach(ulong id in expired)speech.Remove(id);
	}
	private void UpdatePartyUi()
	{
		bool compact=HudLayout.Calculate(HudWidth,HudHeight).Compact,visible=!SessionOpen && !DialogueOpen && !MapExpanded && !AppearanceOpen && !SuppliesOpen && !GearOpen;
		if(social.Members.Count==0 && social.Invites.Count==0)PartyRosterOpen=false;
		if(hudSkins.TryGetValue(partyToggle,out HudSkin? toggle))Ui.SetText(toggle.Label,"Party "+social.Members.Count+"/4"+(social.Invites.Count>0 ? " !" : ""));
		SetHudActive(partyToggle,Connected && visible);SetHudActive(partyPanel,PartyRosterOpen && visible);partyText.SetActive(PartyRosterOpen && visible);
		SetHudActive(partyLeave,PartyRosterOpen && social.PartyId>0 && visible);
		bool invited=PartyRosterOpen && social.Invites.Count>0 && visible;
		SetHudActive(partyAccept,invited);SetHudActive(partyDecline,invited);SetHudActive(partyNext,invited && social.Invites.Count>1);
		List<string> rows=new(){"PARTY "+social.Members.Count+"/4 (* leader)"};
		foreach(SocialMember member in social.Members)rows.Add((member.Id==social.Leader ? "* " : "  ")+ChatUiLogic.Clip(member.Name,compact ? 12 : 18)+" / "+(member.Online ? member.Health+" HP" : "reconnecting"));
		if(social.Invites.Count>0){SocialInvite invite=social.Invites[partyInviteIndex%social.Invites.Count];ulong now=(ulong)Math.Max(0,ServerTick),remaining=invite.ExpiresTick>now ? Math.Min(400,invite.ExpiresTick-now) : 0;rows.Add("Invite: "+ChatUiLogic.Clip(invite.Name,14)+" ("+((remaining+19)/20)+"s)");}
		PartySummary=string.Join("\n",rows);Ui.SetText(partyText,PartySummary);
	}
}
