using System;
using System.Collections.Generic;
using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	private sealed class HudSkin {public Entity Body,Label,Trim,Shadow;public bool Button,Primary,Enabled=true;}
	private readonly Dictionary<Entity,HudSkin> hudSkins=new();
	private Entity healthTrack,healthFill,weaponSocket,coinsText,levelUpPanel;
	private void Skin(Entity entity,bool button=false,string label="")
	{
		Entity shadow=hudWidgets.Own(Ui.CreateImage(canvas)),trim=hudWidgets.Own(Ui.CreateImage(canvas)),body=hudWidgets.Own(Ui.CreateImage(canvas));
		Ui.SetImageColor(shadow,new(0,0,0,.26f));
		Ui.SetImageColor(trim,HudTheme.Trim);Ui.SetImageColor(body,HudTheme.Body);
		Ui.SetImageTexture(body,"");
		Ui.SetImageCornerRadius(trim,0);Ui.SetImageCornerRadius(body,0);
		Entity text=default;
		if(button) {Ui.SetButtonLabel(entity,"");text=hudWidgets.Own(Ui.CreateText(canvas,label));Ui.SetTextColor(text,HudTheme.Text);Ui.SetTextAlign(text,UiHAlign.Center,UiVAlign.Middle);Ui.SetTextWrap(text,false);Ui.SetFont(text,"Roboto");Ui.SetFontSize(text,13);}
		else Ui.SetImageColor(entity,Vector4.Zero);
		hudSkins[entity]=new(){Body=body,Label=text,Trim=trim,Shadow=shadow,Button=button};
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
		Ui.SetAnchors(skin.Shadow,anchor,anchor);Ui.SetPivot(skin.Shadow,Vector2.Zero);Ui.SetRect(skin.Shadow,x+2,y+3,width,height);
		if(skin.Button) {Child(skin.Label,3);Ui.SetFontSize(skin.Label,HudHeight<400 || width<60 ? 11 : 13);}
	}
	private void SetHudActive(Entity entity,bool active)
	{
		entity.SetActive(active);
		if(!hudSkins.TryGetValue(entity,out HudSkin? skin)) return;
		skin.Shadow.SetActive(active);skin.Trim.SetActive(active);skin.Body.SetActive(active);if(skin.Button) skin.Label.SetActive(active);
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
			bool hover=skin.Enabled && Ui.IsHovered(entity),focus=skin.Enabled && Ui.IsFocused(entity);selected&=skin.Enabled;
			Ui.SetImageColor(skin.Trim,selected || hover || focus ? HudTheme.Accent : HudTheme.Trim);
			Ui.SetImageColor(skin.Body,hover && Input.IsMouseDown(MouseButton.Left) ? HudTheme.Pressed : hover || focus ? HudTheme.Hover : selected ? HudTheme.Primary : HudTheme.Inset);
			if(skin.Button) Ui.SetTextColor(skin.Label,selected ? HudTheme.Accent : hover || focus ? HudTheme.Text : HudTheme.Muted);
		}
	}
	private void UpdateHudSkins()
	{
		foreach(var pair in hudSkins)
		{
			HudSkin skin=pair.Value;bool active=pair.Key.ActiveInHierarchy;skin.Shadow.SetActive(active);skin.Trim.SetActive(active);skin.Body.SetActive(active);if(skin.Button) skin.Label.SetActive(active);
			if(!skin.Button || pair.Key==bagToggle || pair.Key==skillsToggle || pair.Key==journalToggle || pair.Key==runToggle) continue;
			bool enabled=skin.Enabled && (pair.Key!=disconnectButton && pair.Key!=stopButton || Connected);
			bool hover=Ui.IsHovered(pair.Key),focus=Ui.IsFocused(pair.Key),pressed=hover && Input.IsMouseDown(MouseButton.Left);
			Ui.SetImageColor(skin.Body,!enabled ? HudTheme.Inset : pressed ? HudTheme.Pressed : hover || focus ? HudTheme.Hover : skin.Primary ? HudTheme.Primary : HudTheme.Body);
			Ui.SetImageColor(skin.Trim,enabled && (focus || hover || skin.Primary) ? HudTheme.Accent : HudTheme.Trim);Ui.SetTextColor(skin.Label,enabled ? HudTheme.Text : HudTheme.Muted);
			Ui.SetFontSize(skin.Label,HudHeight<400 ? skin.Primary ? 12 : 11 : skin.Primary ? 14 : 13);
		}
	}
	private void BuildPlayerHeader()
	{
		healthTrack=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(healthTrack,HudTheme.Inset);
		healthFill=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(healthFill,HudTheme.Health);
		weaponSocket=FramedPanel(Vector2.Zero,0,0,1,1);coinsText=TextElement(Vector2.Zero,0,0,1,1,"",11,Gold);
	}
	private void LayoutPlayerHeader()
	{
		HudLayout layout=HudLayout.Calculate(HudWidth,HudHeight);Vector4 panel=layout.Sidebar,bar=layout.HealthBar,socket=layout.Equipment;
		Place(healthTrack,Vector2.Zero,bar.X,bar.Y,bar.Z,bar.W);Place(healthFill,Vector2.Zero,bar.X,bar.Y,bar.Z*HudLayout.HealthFill(Health,MaxHealth),bar.W);
		Ui.SetImageColor(healthFill,Health>0 && HudLayout.HealthFill(Health,MaxHealth)<=.25f ? HudTheme.Error : HudTheme.Health);
		Place(weaponSocket,Vector2.Zero,socket.X-2,socket.Y-2,socket.Z+4,socket.W+4);
		Place(coinsText,Vector2.Zero,panel.X+panel.Z/2,panel.Y+panel.W-18,panel.Z/2-12,layout.Small ? 16 : 14);
		Ui.SetText(coinsText,PendingCoins>0 ? $"{CompactCount(Coins)} +{CompactCount(PendingCoins)} held" : $"Coins {CompactCount(Coins)}");Ui.SetFontSize(coinsText,layout.Small ? 10 : 11);
	}
}
