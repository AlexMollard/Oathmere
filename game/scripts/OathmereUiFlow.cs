using System;
using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	public bool SessionOpen;
	public float SessionToggleX,SessionToggleY;
	public string FeedbackHeading="VILLAGE",FeedbackBody="";
	private bool WorldLabelsVisible=>!RecipeOpen && !DialogueOpen && !MapExpanded && !SessionOpen && !GearOpen && !AppearanceOpen && !SuppliesOpen && !ContextOpen && !SkillsOpen && !JournalOpen && HoverItem.Length==0;
	private Entity sessionToggle,sessionPanel,sessionTitle,sessionDetail,sessionNameLabel,feedbackHeading;
	private void BuildSessionHud()
	{
		sessionToggle=Button("Menu",Vector2.Zero,0,0,78,22);
		sessionPanel=FramedPanel(Vector2.Zero,0,0,1,1);
		sessionTitle=TextElement(Vector2.Zero,0,0,1,1,"WORLD CONNECTION",14,Gold);
		sessionDetail=TextElement(Vector2.Zero,0,0,1,1,"",14,HudTheme.Text);
		sessionNameLabel=TextElement(Vector2.Zero,0,0,1,1,"TRAVELLER NAME",12,HudTheme.Muted);
		feedbackHeading=TextElement(Vector2.Zero,0,0,1,1,"VILLAGE",12,Gold);
	}
	private void LayoutSessionHud()
	{
		HudLayout layout=HudLayout.Calculate(HudWidth,HudHeight);Vector4 p=layout.Session,t=layout.SessionToggle,b=layout.Bottom;
		StylePrimary(reconnectButton);StyleDanger(disconnectButton);Ui.SetFont(sessionTitle,HudTheme.HeadingFont);
		Place(sessionToggle,Vector2.Zero,t.X,t.Y,t.Z,t.W);SessionToggleX=(t.X+t.Z/2)*HudScale;SessionToggleY=(t.Y+t.W/2)*HudScale;
		Place(sessionPanel,Vector2.Zero,p.X,p.Y,p.Z,p.W);
		bool compact=layout.Compact;Vector4 name=layout.Control(0);
		Place(sessionTitle,Vector2.Zero,p.X+12,p.Y+8,p.Z-24,compact ? 18 : 23);
		Place(sessionDetail,Vector2.Zero,p.X+12,p.Y+(compact ? 29 : 35),p.Z-24,compact ? 32 : 40);
		Place(sessionNameLabel,Vector2.Zero,name.X,name.Y-(compact ? 16 : 19),name.Z,compact ? 15 : 18);
		Ui.SetFontSize(sessionTitle,compact ? 14 : 18);Ui.SetFontSize(sessionDetail,compact ? 12 : 14);Ui.SetFontSize(sessionNameLabel,12);
		Ui.SetFontSize(feedbackHeading,compact ? 12 : 15);Ui.SetFontSize(messageText,compact ? 12 : 14);
		Place(feedbackHeading,Vector2.Zero,b.X+10,b.Y+8,MathF.Max(20,b.Z-184),layout.Compact ? 17 : 22);
		Place(stopButton,Vector2.Zero,t.X-76,t.Y,70,t.W);StopActionX=(t.X-41)*HudScale;StopActionY=(t.Y+t.W/2)*HudScale;
	}
	private bool HandleSessionInput()
	{
		if(ContextOpen || AppearanceOpen || SuppliesOpen || GearOpen || MapExpanded)return false;
		if(Ui.WasActivated(sessionToggle))
		{
			CancelInventoryGesture();SelectedItem="";selectedItemSlot=-1;SessionOpen=!SessionOpen;if(SessionOpen){SetSkillsOpen(false);BackpackOpen=false;}Ui.ClearFocus();return true;
		}
		if(!SessionOpen)
		{
			if(Ui.WasActivated(stopButton) && Connected){SendCommand("stop");return true;}
			return false;
		}
		if(Input.IsKeyPressed(Key.Escape)){SessionOpen=false;Ui.ClearFocus();return true;}
		if(Connected && (Ui.WasActivated(reconnectButton) || Ui.WasSubmitted(nameBox))){ApplyDisplayName();return true;}
		if(!Connected && (Ui.WasActivated(reconnectButton) || Ui.WasSubmitted(nameBox))){Join();SessionOpen=false;return true;}
		if((Connected || AutoReconnectPending) && Ui.WasActivated(disconnectButton)){Leave("Disconnected. Your progress is saved. Reconnect when ready.");return true;}
		return true;
	}
	private void UpdateSessionHud()
	{
		SetHudActive(sessionPanel,SessionOpen);sessionTitle.SetActive(SessionOpen);sessionDetail.SetActive(SessionOpen);sessionNameLabel.SetActive(SessionOpen);nameBox.SetActive(SessionOpen);
		SetHudActive(reconnectButton,SessionOpen);SetHudActive(disconnectButton,SessionOpen && (Connected || AutoReconnectPending));
		if(hudSkins.TryGetValue(reconnectButton,out HudSkin? primary))Ui.SetText(primary.Label,Connected ? "Apply name" : "Reconnect");
		SetHudActive(stopButton,Connected && !SessionOpen && CurrentAction is not ("idle" or ""));
		if(hudSkins.TryGetValue(sessionToggle,out HudSkin? toggle))Ui.SetText(toggle.Label,ribbonShown ? "" : SessionOpen ? "Close" : "Menu");
		Ui.SetText(sessionDetail,Connected ? SocialOnlineCount+" travellers online / "+SocialNearbyCount+" nearby\nYour progress saves with this world." : AutoReconnectPending ? "Reconnecting in "+MathF.Ceiling(ReconnectIn)+"s\nDisconnect to stop retries." : "You are offline.\nReconnect to your saved character.");
		int colon=Feedback.IndexOf(':');bool speaker=colon>0 && colon<28 && (Feedback.StartsWith("Elowen:",StringComparison.Ordinal) || Feedback.StartsWith("Mara:",StringComparison.Ordinal));
		if(!speaker && colon>0 && colon<28)foreach(Actor resident in residents.Values)if(Feedback[..colon]==resident.Name){speaker=true;break;}
		FeedbackHeading=ContextOpen ? ContextTitle : speaker ? Feedback[..colon].ToUpperInvariant() : "WORLD";
		FeedbackBody=ContextOpen && ContextPreview.Length>0 ? ContextPreview : speaker ? Feedback[(colon+1)..].Trim() : Feedback;
		Ui.SetText(feedbackHeading,FeedbackHeading);Ui.SetText(messageText,FeedbackBody.Length>0 ? FeedbackBody : "A light still burns in Willowmere. Speak with Elowen to begin.");
		if(!SkillsOpen && !JournalOpen && Contains(backpackLayout.Panel,HudPointer) && SelectedItem.Length==0)Ui.SetText(hoverText,"Click to use / Drag to arrange / Right-click: actions");
	}
}
