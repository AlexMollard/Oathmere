using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using AetherCore;

// RsParty: the Ember party board. Geometry and text rules live in PartyPanelLayout.cs; this file only builds and paints.
public sealed partial class OathmereClient
{
	private const int PartySlots=PartyBoardLayout.Capacity;
	private Entity partyMeasure,partyRuleLeft,partyRuleRight,partyTitle,partyCount,partyInviteCard,partyInviteLine,partyChatIcon;
	private readonly Entity[] partyCards=new Entity[PartySlots],partyPortraits=new Entity[PartySlots],partyInitials=new Entity[PartySlots],partyCrowns=new Entity[PartySlots],partyNames=new Entity[PartySlots],partyHpTracks=new Entity[PartySlots],partyHpFills=new Entity[PartySlots],partyPins=new Entity[PartySlots],partyWheres=new Entity[PartySlots],partySlotCards=new Entity[PartySlots],partySlotTexts=new Entity[PartySlots];
	private readonly List<Entity> partyPool=new();
	private string partyBoardKey="";
	private bool partyBoardShown;
	// Portrait tints from the mockup (radial, lit top left); the traveller's own is the ember one
	private static readonly (int Top,int Bottom)[] PartyTints={(0x3a4a6b,0x1c1918),(0x6b3a3a,0x1c1918),(0x5a4a7a,0x221f1d),(0x7a5a3a,0x221f1d)};
	private static readonly (int Top,int Bottom) PartySelfTint=(0x853703,0x321501);
	private bool PartyMetricsReady=>partyMeasure.IsValid && Ui.MeasureTextWidth(partyMeasure,"M")>=0;
	private Entity PartyImage(Vector4 color,float radius){Entity e=SkillImage(color,radius);partyPool.Add(e);return e;}
	private Entity PartyText(float size,Vector4 color,UiHAlign align,string font){Entity e=SkillText(size,color,align,font);partyPool.Add(e);return e;}
	private Entity PartyGlyph(string glyph,float size,Vector4 color){Entity e=SkillGlyph(glyph,size,color);partyPool.Add(e);return e;}
	// Creation order is draw order: board, title, invite card, cards, slots, then every button above them.
	private void BuildPartyBoard()
	{
		StyleForgeBoard(partyPanel,false);
		partyMeasure=ShellText("",14,Vector4.Zero,HudTheme.BoldFont);Ui.SetText(partyMeasure,"");
		partyRuleLeft=PartyImage(Vector4.One,0);StyleTitleRule(partyRuleLeft,true);partyRuleRight=PartyImage(Vector4.One,0);StyleTitleRule(partyRuleRight,false);
		partyTitle=PartyText(14,HudTheme.TextBright,UiHAlign.Center,HudTheme.HeadingFont);Ui.SetText(partyTitle,"PARTY");Ui.SetTextShadow(partyTitle,new(0,0,0,1),new(0,-1));
		partyCount=PartyText(12,HudTheme.Accent,UiHAlign.Left,HudTheme.BoldFont);
		partyClose=GlyphButton(OathmereIcons.Close);
		partyInviteCard=PartyImage(Vector4.One,3);partyInviteLine=PartyText(14,HudTheme.Text,UiHAlign.Left,HudTheme.BodyFont);Ui.SetClip(partyInviteLine,true);
		for(int i=0;i<PartySlots;i++)
		{
			partyCards[i]=PartyImage(Vector4.One,3);partyPortraits[i]=PartyImage(Vector4.One,20);partyInitials[i]=PartyText(16,HudTheme.TextBright,UiHAlign.Center,HudTheme.HeadingFont);
			partyCrowns[i]=PartyGlyph(OathmereIcons.Crown,16,HudTheme.CoinGold);
			partyNames[i]=PartyText(14,HudTheme.Text,UiHAlign.Left,HudTheme.BoldFont);Ui.SetTextAlign(partyNames[i],UiHAlign.Left,UiVAlign.Top);Ui.SetClip(partyNames[i],true);
			partyHpTracks[i]=PartyImage(HudTheme.Outer,3);partyHpFills[i]=PartyImage(Vector4.One,3);
			partyPins[i]=PartyGlyph(OathmereIcons.Pin,11,HudTheme.Muted);partyWheres[i]=PartyText(12,HudTheme.Muted,UiHAlign.Left,HudTheme.BodyFont);Ui.SetClip(partyWheres[i],true);
		}
		for(int i=0;i<PartySlots;i++)
		{
			partySlotCards[i]=PartyImage(Vector4.One,3);partySlotTexts[i]=PartyText(13,HudTheme.Muted,UiHAlign.Center,HudTheme.BoldFont);Ui.SetClip(partySlotTexts[i],true);
		}
		partyAccept=Button("Accept",Vector2.Zero,0,0,1,1);StylePrimary(partyAccept);partyDecline=Button("Decline",Vector2.Zero,0,0,1,1);partyNext=Button("Next",Vector2.Zero,0,0,1,1);
		partyChat=Button("Party chat",Vector2.Zero,0,0,1,1);partyLeave=GlyphButton(OathmereIcons.Leave);StyleDanger(partyLeave);
		partyChatIcon=PartyGlyph(OathmereIcons.Chat,15,HudTheme.Text);
		HidePartyBoard();
	}
	private void HidePartyBoard()
	{
		partyBoardShown=false;partyBoardKey="";
		foreach(Entity e in partyPool)SetHudActive(e,false);
		foreach(Entity e in new[]{partyPanel,partyClose,partyAccept,partyDecline,partyNext,partyChat,partyLeave})SetHudActive(e,false);
	}
	// The mockup's two HP ramps: more than half red, half or less amber; a member who dropped shows a flat grey bar
	private static void StylePartyHp(Entity fill,bool high,bool online)
	{
		Ui.SetImageColor(fill,Vector4.One);
		if(!online){Ui.SetImageGradient(fill,UiGradient.None,Vector4.Zero,Vector4.Zero);Ui.SetImageColor(fill,HudTheme.SlotEdge);return;}
		Ui.SetImageGradient(fill,UiGradient.Linear,high ? Hex(0xb8463b) : Hex(0xa8582a),high ? Hex(0xe0675a) : Hex(0xe0b34a),90);
	}
	private void RenderPartyBoard(bool open)
	{
		if(!partyMeasure.IsValid)return;
		if(!open){if(partyBoardShown)HidePartyBoard();return;}
		PartyBoardLayout b=partyBoard;if(b.Lines==null)return;
		int members=social.Members.Count;bool invited=social.Invites.Count>0;
		SocialInvite invite=invited ? social.Invites[partyInviteIndex%social.Invites.Count] : default;
		int countdown=invited ? PartyUiLogic.Countdown(invite.ExpiresTick,(ulong)Math.Max(0,ServerTick)) : 0;
		StringBuilder key=new();key.Append(partyRect).Append('#').Append(b.Compact).Append('#').Append(b.Slots).Append('#').Append(social.Leader).Append('#').Append(PartyMetricsReady).Append('#').Append(invited ? invite.Name+countdown+social.Invites.Count : "");
		SocialMember[] list=new SocialMember[members];bool[] near=new bool[members];string[] region=new string[members];
		for(int i=0;i<members;i++)
		{
			list[i]=social.Members[i];near[i]=list[i].Online && list[i].Id<=int.MaxValue && actors.ContainsKey((int)list[i].Id);region[i]=RegionAt(list[i].Position);
			key.Append('|').Append(list[i].Id).Append(',').Append(list[i].Name).Append(',').Append(list[i].Health).Append(',').Append(list[i].Online).Append(',').Append(near[i]).Append(',').Append(region[i]);
		}
		if(partyBoardShown && key.ToString()==partyBoardKey)return;
		partyBoardKey=key.ToString();partyBoardShown=true;
		void Rect(Entity e,Vector4 r)=>Place(e,Vector2.Zero,r.X,r.Y,r.Z,r.W);
		void Show(bool on,params Entity[] es){foreach(Entity e in es)SetHudActive(e,on);}
		float Width(Entity e,string text){float w=Ui.MeasureTextWidth(e,text);return w>=0 ? w : text.Length*7;}
		void ButtonFont(Entity button,float size){if(hudSkins.TryGetValue(button,out HudSkin? skin)){Ui.SetFontSize(skin.Label,size);Ui.SetFont(skin.Label,HudTheme.BoldFont);}}
		foreach(Entity e in partyPool)SetHudActive(e,false);
		float buttonFont=b.Compact ? 12 : 13;
		// Title row: PARTY and its count between two hairlines, then the close button
		Show(b.Titled,partyRuleLeft,partyRuleRight,partyTitle,partyCount);
		if(b.Titled)
		{
			Ui.SetText(partyCount,members+"/"+PartyBoardLayout.Capacity);Ui.SetFontSize(partyCount,b.Compact ? 11 : 12);
			Track(partyTitle,b.Compact ? 13 : 14,HudTheme.TitleTracking);
			float titleWidth=Width(partyTitle,"PARTY"),countWidth=Width(partyCount,members+"/"+PartyBoardLayout.Capacity);
			var row=b.TitleRow(titleWidth+4,countWidth+2);
			Rect(partyRuleLeft,row.Left);Rect(partyTitle,row.Title);Rect(partyCount,row.Count);Rect(partyRuleRight,row.Right);Rect(partyClose,b.Close);
			if(hudSkins.TryGetValue(partyClose,out HudSkin? closeSkin))Ui.SetFontSize(closeSkin.Label,b.Compact ? 12 : 14);
		}
		// Pending invitation: card, the countdown line and the three original actions
		Show(invited,partyInviteCard,partyInviteLine);
		if(invited)
		{
			Vector4 card=b.InviteCard,line=b.InviteLine;Rect(partyInviteCard,card);Rect(partyInviteLine,line);
			Ui.SetImageGradient(partyInviteCard,UiGradient.Radial,Fade(HudTheme.Accent,.12f),SkillBandBottom);Ui.SetImageStroke(partyInviteCard,1,HudTheme.Ember);
			Ui.SetFontSize(partyInviteLine,b.NameFont);
			string head="Invite: ",tail=" ("+countdown+"s)";
			string name=PartyUiLogic.Fit(invite.Name,MathF.Max(0,line.Z-Width(partyMeasure,head+tail)-2),t=>PartyMeasure(t,b.NameFont));
			Ui.SetText(partyInviteLine,head+name+tail);
			int headBytes=Encoding.UTF8.GetByteCount(head),nameBytes=Encoding.UTF8.GetByteCount(name);
			Ui.SetTextRunColors(partyInviteLine,new TextColorRun[]{new(0,headBytes,HudTheme.Muted),new(headBytes,nameBytes,HudTheme.TextBright),new(headBytes+nameBytes,Encoding.UTF8.GetByteCount(tail),HudTheme.Muted)});
			Ui.SetTextRunFonts(partyInviteLine,new TextFontRun[]{new(headBytes,nameBytes,HudTheme.BoldFont)});
			int buttons=social.Invites.Count>1 ? 3 : 2;
			Rect(partyAccept,b.InviteButton(0,buttons));Rect(partyDecline,b.InviteButton(1,buttons));
			if(buttons==3)Rect(partyNext,b.InviteButton(2,buttons));
			ButtonFont(partyAccept,buttonFont);ButtonFont(partyDecline,buttonFont);ButtonFont(partyNext,buttonFont);
		}
		// Member cards: initial disc, crown for the leader, wrapped name, HP bar and place
		for(int i=0;i<members;i++)
		{
			SocialMember m=list[i];bool you=m.Id==(ulong)PlayerId,leader=m.Id==social.Leader;
			Vector4 card=b.Card(i),disc=b.Portrait(i),hp=b.Hp(i),pin=b.WherePin(i);
			Show(true,partyCards[i],partyPortraits[i],partyInitials[i],partyNames[i],partyHpTracks[i],partyHpFills[i],partyPins[i],partyWheres[i]);Show(leader,partyCrowns[i]);
			Rect(partyCards[i],card);Ui.SetImageColor(partyCards[i],Vector4.One);
			if(you){Ui.SetImageGradient(partyCards[i],UiGradient.Radial,Fade(HudTheme.Accent,.12f),SkillBandBottom);Ui.SetImageStroke(partyCards[i],1,HudTheme.Ember);}
			else{Ui.SetImageGradient(partyCards[i],UiGradient.Linear,SkillTileTop,SkillBandBottom,180);Ui.SetImageStroke(partyCards[i],1,HudTheme.Outer);}
			(int Top,int Bottom) tint=you ? PartySelfTint : PartyTints[(int)(m.Id%(ulong)PartyTints.Length)];
			Rect(partyPortraits[i],disc);Ui.SetImageCornerRadius(partyPortraits[i],disc.Z/2);Ui.SetImageGradient(partyPortraits[i],UiGradient.Radial,Hex(tint.Top),Hex(tint.Bottom));
			Ui.SetImageStroke(partyPortraits[i],2,near[i] ? HudTheme.SlotEdge : HudTheme.TileEdge);
			Rect(partyInitials[i],disc);Ui.SetFontSize(partyInitials[i],b.Compact ? 13 : 16);Ui.SetText(partyInitials[i],PartyUiLogic.Initial(m.Name));
			Rect(partyCrowns[i],b.Crown(i));Ui.SetFontSize(partyCrowns[i],b.Compact ? 14 : 16);
			List<string> lines=PartyUiLogic.WrapName(PartyUiLogic.MemberName(m.Name,you),b.TextWidth(i),PartyBoardLayout.NameLines,t=>PartyMeasure(t,b.NameFont));
			Rect(partyNames[i],b.Name(i));Ui.SetFontSize(partyNames[i],b.NameFont);Ui.SetTextLineHeight(partyNames[i],b.NameLine);Ui.SetText(partyNames[i],string.Join("\n",lines));
			Rect(partyHpTracks[i],hp);Rect(partyHpFills[i],HudTheme.ProgressFill(hp,PartyUiLogic.HpFraction(m.Health,m.MaxHealth)));StylePartyHp(partyHpFills[i],PartyUiLogic.HpHigh(m.Health),m.Online);
			Vector4 spot=near[i] ? HudTheme.Accent : HudTheme.Muted;
			Rect(partyPins[i],pin);Ui.SetFontSize(partyPins[i],b.WhereFont-1);Ui.SetTextColor(partyPins[i],spot);
			Vector4 where=b.Where(i);Rect(partyWheres[i],where);Ui.SetFontSize(partyWheres[i],b.WhereFont);Ui.SetTextColor(partyWheres[i],spot);
			Ui.SetText(partyWheres[i],PartyUiLogic.Fit(PartyUiLogic.Where(m.Online,near[i],region[i]),where.Z,t=>PartyMeasure(t,b.WhereFont)));
		}
		// Empty slots (or the single hint when nobody is in a party); invites stay the world right-click action
		for(int j=0;j<b.Slots;j++)
		{
			Vector4 slot=b.Slot(j);Show(true,partySlotCards[j],partySlotTexts[j]);Rect(partySlotCards[j],slot);Rect(partySlotTexts[j],b.SlotText(j));
			// shortcut: the engine draws no dashed stroke, so the slot wears a thinner, dimmer solid one; upgrade when images gain dashes
			Ui.SetImageGradient(partySlotCards[j],UiGradient.None,Vector4.Zero,Vector4.Zero);Ui.SetImageColor(partySlotCards[j],Fade(HudTheme.Accent,.05f));Ui.SetImageStroke(partySlotCards[j],1,Fade(HudTheme.Ember,.55f));
			Ui.SetFontSize(partySlotTexts[j],buttonFont);Ui.SetText(partySlotTexts[j],PartyUiLogic.Fit(PartyUiLogic.EmptyHint,b.SlotText(j).Z,t=>PartyMeasure(t,buttonFont)));
		}
		// Footer: Party chat (the Party tab) and Leave
		if(b.InParty)
		{
			Rect(partyChat,b.Chat);ButtonFont(partyChat,buttonFont);Rect(partyLeave,b.Leave);
			if(hudSkins.TryGetValue(partyLeave,out HudSkin? leaveSkin))Ui.SetFontSize(leaveSkin.Label,b.Compact ? 14 : 16);
			Show(true,partyChatIcon);
			var content=b.ChatContent(PartyMeasure("Party chat",buttonFont));Rect(partyChatIcon,content.Icon);Ui.SetFontSize(partyChatIcon,content.Icon.Z);
			if(hudSkins.TryGetValue(partyChat,out HudSkin? chatSkin))Place(chatSkin.Label,Vector2.Zero,content.Label.X,content.Label.Y,content.Label.Z,content.Label.W);
		}
	}
}
