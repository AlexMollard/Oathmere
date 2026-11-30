using System;
using System.Collections.Generic;
using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	private sealed class HudSkin {public Entity Body,Label,Trim,Shadow,Highlight;public bool Button,Primary,Selected,Enabled=true;}
	private readonly Dictionary<Entity,HudSkin> hudSkins=new();
	private Entity healthTrack,healthFill,weaponSocket,coinsText,levelUpPanel,vitalsPanel,playerNameText;
	private void Skin(Entity entity,bool button=false,string label="")
	{
		Entity shadow=hudWidgets.Own(Ui.CreateImage(canvas)),trim=hudWidgets.Own(Ui.CreateImage(canvas)),body=hudWidgets.Own(Ui.CreateImage(canvas)),highlight=hudWidgets.Own(Ui.CreateImage(canvas));
		Ui.SetImageColor(shadow,new(0,0,0,.32f));Ui.SetImageCornerRadius(shadow,5);
		Ui.SetImageColor(trim,HudTheme.Trim);Ui.SetImageColor(body,HudTheme.Body);
		Ui.SetImageColor(highlight,HudTheme.Highlight);
		Ui.SetImageTexture(body,"");
		// Solid untextured layers share their contour; no square texture leaks into corners.
		// Four matches the underlying native UIButton's contour without changing its hit box.
		Ui.SetImageCornerRadius(trim,4);Ui.SetImageCornerRadius(body,3);
		Entity text=default;
		if(button) {Ui.SetButtonLabel(entity,"");text=hudWidgets.Own(Ui.CreateText(canvas,label));Ui.SetTextColor(text,HudTheme.Text);Ui.SetTextAlign(text,UiHAlign.Center,UiVAlign.Middle);Ui.SetTextWrap(text,false);Ui.SetClip(text,true);Ui.SetFont(text,"Roboto");Ui.SetFontSize(text,HudTheme.ButtonFont);}
		else Ui.SetImageColor(entity,Vector4.Zero);
		hudSkins[entity]=new(){Body=body,Label=text,Trim=trim,Shadow=shadow,Highlight=highlight,Button=button};
	}
	private Entity FramedPanel(Vector2 anchor,float x,float y,float w,float h)
	{
		Entity entity=Panel(anchor,x,y,w,h);Skin(entity);Place(entity,anchor,x,y,w,h);return entity;
	}
	private void PlaceSkin(Entity entity,Vector2 anchor,float x,float y,float width,float height)
	{
		if(!hudSkins.TryGetValue(entity,out HudSkin? skin)) return;
		void Child(Entity child,float inset) {Ui.SetAnchors(child,anchor,anchor);Ui.SetPivot(child,Vector2.Zero);Ui.SetRect(child,x+inset,y+inset,MathF.Max(0,width-inset*2),MathF.Max(0,height-inset*2));}
		Child(skin.Trim,skin.Button ? 0 : 1);Child(skin.Body,skin.Button ? 1 : 2);
		Ui.SetAnchors(skin.Highlight,anchor,anchor);Ui.SetPivot(skin.Highlight,Vector2.Zero);Ui.SetRect(skin.Highlight,x+5,y+2,MathF.Max(0,width-10),1);
		Ui.SetAnchors(skin.Shadow,anchor,anchor);Ui.SetPivot(skin.Shadow,Vector2.Zero);Ui.SetRect(skin.Shadow,x+2,y+3,width,height);
		if(skin.Button) {Child(skin.Label,3);Ui.SetFontSize(skin.Label,HudHeight<570 ? HudTheme.CompactButtonFont : HudTheme.ButtonFont);}
	}
	private void SetHudActive(Entity entity,bool active)
	{
		entity.SetActive(active);
		if(!hudSkins.TryGetValue(entity,out HudSkin? skin)) return;
		skin.Shadow.SetActive(active);skin.Trim.SetActive(active);skin.Body.SetActive(active);skin.Highlight.SetActive(active);if(skin.Button) skin.Label.SetActive(active);
	}
	private void StylePrimary(Entity entity)
	{
		if(hudSkins.TryGetValue(entity,out HudSkin? skin))skin.Primary=true;
	}
	private void SetHudInteractable(Entity entity,bool enabled)
	{
		Ui.SetInteractable(entity,enabled);
		if(hudSkins.TryGetValue(entity,out HudSkin? skin))skin.Enabled=enabled;
	}
	private void StyleTab(Entity entity,bool selected)
	{
		if(hudSkins.TryGetValue(entity,out HudSkin? skin))
		{
			skin.Selected=selected;PaintButton(entity,skin);
		}
	}
	private void PaintButton(Entity entity,HudSkin skin)
	{
		bool enabled=skin.Enabled && (entity!=disconnectButton && entity!=stopButton || Connected);
		bool hover=enabled && Ui.IsHovered(entity),focus=enabled && Ui.IsFocused(entity),pressed=hover && Input.IsMouseDown(MouseButton.Left),selected=enabled && skin.Selected;
		Ui.SetImageColor(skin.Body,!enabled ? HudTheme.Inset : pressed ? HudTheme.Pressed : hover || focus ? HudTheme.Hover : selected || skin.Primary ? HudTheme.Primary : HudTheme.Body);
		Ui.SetImageColor(skin.Trim,enabled && (focus || hover || selected || skin.Primary) ? HudTheme.Accent : HudTheme.Trim);
		Ui.SetImageColor(skin.Highlight,pressed || !enabled ? HudTheme.Inset : HudTheme.Highlight);
		Ui.SetTextColor(skin.Label,!enabled ? HudTheme.Muted : selected ? HudTheme.Accent : HudTheme.Text);
	}
	private void UpdateHudSkins()
	{
		foreach(var pair in hudSkins)
		{
			HudSkin skin=pair.Value;bool active=pair.Key.ActiveInHierarchy;skin.Shadow.SetActive(active);skin.Trim.SetActive(active);skin.Body.SetActive(active);skin.Highlight.SetActive(active);if(skin.Button) skin.Label.SetActive(active);
			if(!skin.Button) continue;
			PaintButton(pair.Key,skin);
		}
	}
	private void BuildPlayerHeader()
	{
		vitalsPanel=FramedPanel(Vector2.Zero,0,0,1,1);
		playerNameText=TextElement(Vector2.Zero,0,0,1,1,"Traveller",14,HudTheme.Text);Ui.SetTextWrap(playerNameText,false);Ui.SetClip(playerNameText,true);
		// The legacy label predates this surface in canvas draw order. Retire it and
		// keep the existing field/API pointing to a correctly layered, owned label.
		if(healthText.IsValid)healthText.SetActive(false);
		healthText=TextElement(Vector2.Zero,0,0,1,1,"",13,HudTheme.Text);Ui.SetTextWrap(healthText,false);Ui.SetClip(healthText,true);
		healthTrack=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(healthTrack,HudTheme.Inset);
		healthFill=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(healthFill,HudTheme.Health);
		Ui.SetImageCornerRadius(healthTrack,3);Ui.SetImageCornerRadius(healthFill,3);
		weaponSocket=FramedPanel(Vector2.Zero,0,0,1,1);coinsText=TextElement(Vector2.Zero,0,0,1,1,"",13,Gold);Ui.SetTextWrap(coinsText,false);Ui.SetClip(coinsText,true);
	}
	private void LayoutPlayerHeader()
	{
		HudLayout layout=HudLayout.Calculate(HudWidth,HudHeight);Vector4 panel=layout.Sidebar,bar=layout.HealthBar,socket=layout.Equipment;
		Vector4 vitals=layout.Vitals;Place(vitalsPanel,Vector2.Zero,vitals.X,vitals.Y,vitals.Z,vitals.W);
		Place(playerNameText,Vector2.Zero,vitals.X+48,vitals.Y+6,MathF.Max(0,vitals.Z-60),18);Ui.SetFontSize(playerNameText,layout.Compact ? 13 : 14);
		var hp=LocalPresentedHealth();
		Place(healthTrack,Vector2.Zero,bar.X,bar.Y,bar.Z,bar.W);Place(healthFill,Vector2.Zero,bar.X,bar.Y,bar.Z*HudLayout.HealthFill(hp.Hp,hp.MaxHp),bar.W);
		Ui.SetImageColor(healthFill,Health>0 && HudLayout.HealthFill(Health,MaxHealth)<=.25f ? HudTheme.Error : HudTheme.Health);
		Place(weaponSocket,Vector2.Zero,socket.X-2,socket.Y-2,socket.Z+4,socket.W+4);
		Place(coinsText,Vector2.Zero,panel.X+panel.Z/2,panel.Y+panel.W-28,panel.Z/2-12,24);
		Ui.SetText(coinsText,PendingCoins>0 ? $"{CompactCount(Coins)} +{CompactCount(PendingCoins)} held" : $"Coins {CompactCount(Coins)}");Ui.SetFontSize(coinsText,layout.Compact ? 12 : 13);
	}
}
