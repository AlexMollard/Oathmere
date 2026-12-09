using System;
using System.Collections.Generic;
using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	private sealed class HudSkin
	{
		public Entity Body,Label,Trim,Shadow,Highlight,Grain,Badge,BadgeText;public Entity[] Studs=Array.Empty<Entity>();
		public bool Button,Primary,Danger,Selected,Enabled=true,ShowStuds,Flat,TopStuds,BoldLabel=true,OuterRing,ForgeStuds,AllStuds,Row,Quiet;
		public float RowSize=16,BadgeSize;
		// RsChat carries studs on its top corners only; studs 0 and 1 are the top pair. Corners run TL, TR, BR, BL.
		public bool StudShown(int corner)=>ShowStuds && (!TopStuds || corner<2) && (!ForgeStuds || AllStuds || corner!=1);
		public IEnumerable<Entity> Layers()
		{
			yield return Shadow;yield return Trim;yield return Body;yield return Highlight;
			if(Grain.IsValid) yield return Grain;
			if(Button) yield return Label;
			if(Badge.IsValid){yield return Badge;yield return BadgeText;}
		}
	}
	private readonly Dictionary<Entity,HudSkin> hudSkins=new();
	// RsDialogue's lit number diamond ink (#291101)
	private static readonly Vector4 RowBadgeInk=new(41/255f,17/255f,1/255f,1);
	private Entity healthTrack,healthFill,weaponSocket,coinsText,levelUpPanel,vitalsPanel,playerNameText;
	private void Skin(Entity entity,bool button=false,string label="")
	{
		Entity shadow=hudWidgets.Own(Ui.CreateImage(canvas)),trim=hudWidgets.Own(Ui.CreateImage(canvas)),body=hudWidgets.Own(Ui.CreateImage(canvas));
		Entity grain=button ? default : hudWidgets.Own(Ui.CreateImage(canvas));
		Entity highlight=hudWidgets.Own(Ui.CreateImage(canvas));
		HudSkin skin=new(){Body=body,Trim=trim,Shadow=shadow,Highlight=highlight,Grain=grain,Button=button};
		Ui.SetImageTexture(body,"");Ui.SetImageColor(highlight,HudTheme.Highlight);
		if(button)
		{
			// One contour of radius 4 covers the native UIButton background beneath it.
			Ui.SetImageCornerRadius(shadow,4);Ui.SetImageCornerRadius(trim,4);Ui.SetImageCornerRadius(body,3);
			Ui.SetImageColor(shadow,HudTheme.Outer);Ui.SetImageShadow(shadow,new(0,0,0,.5f),new(0,2),4);
			Ui.SetImageColor(trim,HudTheme.TileEdge);Ui.SetImageColor(body,HudTheme.Body);
			// The colour carries the state; this gradient only shades it from top to bottom.
			Ui.SetImageGradient(body,UiGradient.Linear,Vector4.One,new(.72f,.72f,.72f,1),180);
			Ui.SetButtonLabel(entity,"");Entity text=ItemTextLabel(hudWidgets.Own(Ui.CreateText(canvas,label)));skin.Label=text;
			// An empty CreateText shows the engine's placeholder; glyph-only buttons clear it explicitly.
			if(label.Length==0)Ui.SetText(text,"");
			Ui.SetTextColor(text,HudTheme.Text);Ui.SetTextAlign(text,UiHAlign.Center,UiVAlign.Middle);Ui.SetTextWrap(text,false);Ui.SetClip(text,true);Ui.SetFont(text,HudTheme.BoldFont);Ui.SetFontSize(text,HudTheme.ButtonFont);
			Ui.SetTextShadow(text,new(0,0,0,.6f),new(0,1));
		}
		else
		{
			Ui.SetImageCornerRadius(shadow,4);Ui.SetImageCornerRadius(trim,3);Ui.SetImageCornerRadius(body,2);Ui.SetImageCornerRadius(grain,1);
			Ui.SetImageColor(shadow,HudTheme.Outer);Ui.SetImageShadow(shadow,HudTheme.PanelShadow,new(0,10),22);
			Ui.SetImageColor(trim,HudTheme.Trim);
			Ui.SetImageColor(body,Vector4.One);Ui.SetImageGradient(body,UiGradient.Linear,HudTheme.PanelTop,HudTheme.Body,HudTheme.PanelBottom,.55f,170);
			Ui.SetImageStroke(body,1,HudTheme.Outer);Ui.SetImageShadow(body,HudTheme.InsetShade,new(0,-2),0,0,true);
			// shortcut: UI images have no UV tiling, so the grain tile stretches per panel; tile it once the engine can.
			Ui.SetImageTexture(grain,HudTheme.IronTexture);Ui.SetImageColor(grain,HudTheme.Grain);
			Ui.SetImageColor(entity,Vector4.Zero);
			skin.Studs=new Entity[4];
			for(int i=0;i<4;i++)
			{
				Entity stud=skin.Studs[i]=hudWidgets.Own(Ui.CreateImage(canvas));
				Ui.SetImageColor(stud,HudTheme.Accent);Ui.SetRotation(stud,45);Ui.SetImageShadow(stud,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.9f),Vector2.Zero,6);
			}
		}
		hudSkins[entity]=skin;
	}
	private Entity FramedPanel(Vector2 anchor,float x,float y,float w,float h)
	{
		Entity entity=Panel(anchor,x,y,w,h);Skin(entity);Place(entity,anchor,x,y,w,h);return entity;
	}
	private void PlaceSkin(Entity entity,Vector2 anchor,float x,float y,float width,float height)
	{
		if(!hudSkins.TryGetValue(entity,out HudSkin? skin)) return;
		void Put(Entity child,Vector4 rect) {Ui.SetAnchors(child,anchor,anchor);Ui.SetPivot(child,Vector2.Zero);Ui.SetRect(child,rect.X,rect.Y,rect.Z,rect.W);}
		Vector4 rect=new(x,y,width,height);
		Put(skin.Shadow,rect);
		if(skin.Button)
		{
			Put(skin.Trim,rect);Put(skin.Body,HudTheme.ButtonBody(rect));Put(skin.Highlight,HudTheme.ButtonHighlight(rect));
			// RsDialogue response rows: left-aligned text at the mockup's 10 unit padding and the tier's row size; a numbered row
			// carries its diamond badge (24 units at desktop) in the padding, the text 10 units after it
			if(skin.Row)
			{
				float badge=skin.BadgeSize,k=badge/24,inset=skin.Badge.IsValid ? 1+20*k+badge : 10;
				Put(skin.Label,new(rect.X+inset,rect.Y,MathF.Max(0,rect.Z-inset-10),rect.W));Ui.SetFontSize(skin.Label,skin.RowSize);
				if(skin.Badge.IsValid)
				{
					Vector2 centre=new(rect.X+1+10*k+badge/2,rect.Y+rect.W/2);
					Put(skin.Badge,new(centre.X-badge/2,centre.Y-badge/2,badge,badge));
					Put(skin.BadgeText,new(centre.X-badge/2,centre.Y-badge/2,badge,badge));Ui.SetFontSize(skin.BadgeText,MathF.Round(13*k));
				}
				return;
			}
			Put(skin.Label,HudTheme.ButtonLabel(rect));Ui.SetFontSize(skin.Label,HudHeight<570 ? HudTheme.CompactButtonFont : HudTheme.ButtonFont);
			return;
		}
		// An outer-ring board keeps its body on the mockup's box and wears the ring and studs outside it, as RsGear and RsSkills do.
		Vector4 frame=skin.OuterRing ? HudTheme.Shrink(rect,-HudTheme.BodyInset) : rect;
		Put(skin.Shadow,frame);Put(skin.Trim,HudTheme.PanelTrim(frame));Put(skin.Body,HudTheme.PanelBody(frame));Put(skin.Grain,HudTheme.PanelGrain(frame));Put(skin.Highlight,HudTheme.PanelHighlight(frame));
		skin.ShowStuds=HudTheme.HasStuds(rect);
		for(int i=0;i<skin.Studs.Length;i++)
		{
			Vector2 center=skin.ForgeStuds ? HudTheme.OuterStudCenter(skin.OuterRing ? rect : HudTheme.PanelGrain(rect),i) : HudTheme.StudCenter(rect,i);Entity stud=skin.Studs[i];
			Ui.SetAnchors(stud,anchor,anchor);Ui.SetPivot(stud,new(.5f,.5f));float size=skin.ForgeStuds ? 8 : HudTheme.StudSize;Ui.SetRect(stud,center.X,center.Y,size,size);
			stud.SetActive(skin.StudShown(i) && entity.ActiveInHierarchy);
		}
	}
	private static void SetSkinActive(HudSkin skin,bool active)
	{
		foreach(Entity layer in skin.Layers()) layer.SetActive(active);
		for(int i=0;i<skin.Studs.Length;i++) skin.Studs[i].SetActive(active && skin.StudShown(i));
	}
	private void SetHudActive(Entity entity,bool active)
	{
		entity.SetActive(active);
		if(hudSkins.TryGetValue(entity,out HudSkin? skin)) SetSkinActive(skin,active);
	}
	private void StylePrimary(Entity entity)
	{
		if(hudSkins.TryGetValue(entity,out HudSkin? skin))skin.Primary=true;
	}
	private void StyleDanger(Entity entity)
	{
		if(hudSkins.TryGetValue(entity,out HudSkin? skin))skin.Danger=true;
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
	// A text tab without the native button behind it: UIButton's fill has no script setter, so a selectable image carries the click.
	private Entity FlatButton(string label)
	{
		Entity entity=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(entity,Vector4.Zero);Ui.SetSelectable(entity);
		Skin(entity,true,label);StyleFlat(entity);
		// RsChat's active tab: the ember wash fades in from the top (linear-gradient 180deg, transparent to 14%).
		if(hudSkins.TryGetValue(entity,out HudSkin? skin)){Ui.SetImageGradient(skin.Body,UiGradient.Linear,new(1,1,1,0),Vector4.One,180);Ui.SetTextShadow(skin.Label,Vector4.Zero,Vector2.Zero);}
		return entity;
	}
	// RsChat's board: its own 170 degree stops (ember of #3a3f44, #282c30, #1e2124), no hammered grain, studs on the top corners.
	// shortcut: opaque, because the skin's trim band sits under the body; the mockup's 94% only shows on very bright ground.
	private void StyleChatPanel(Entity panel)
	{
		if(!hudSkins.TryGetValue(panel,out HudSkin? skin))return;
		skin.TopStuds=true;Ui.SetImageColor(skin.Grain,Vector4.Zero);
		Ui.SetImageGradient(skin.Body,UiGradient.Linear,new(56/255f,50/255f,48/255f,1),new(39/255f,35/255f,33/255f,1),new(29/255f,26/255f,25/255f,1),.55f,170);
	}
	// RsGear/RsSkills boards: the 1 dark, 2 iron, 1 dark ring sits outside the mockup's box, and 8 unit studs ride 5 units
	// outside its corners, all but the close button's. A rect that is the mockup box itself (Gear) wears the ring outside;
	// one sized to box plus ring (Skills) keeps the inward ring and only moves its studs.
	private void StyleForgeBoard(Entity panel,bool ringOutside)
	{
		if(hudSkins.TryGetValue(panel,out HudSkin? skin)){skin.ForgeStuds=true;skin.OuterRing=ringOutside;}
	}
	// RsDialogue's slab: the Gear ring outside the box, a stud on all four corners, and no hammered grain.
	private void StyleDialogueSlab(Entity panel)
	{
		if(!hudSkins.TryGetValue(panel,out HudSkin? skin))return;
		skin.ForgeStuds=skin.OuterRing=skin.AllStuds=true;Ui.SetImageColor(skin.Grain,Vector4.Zero);
	}
	// RsDialogue response rows: a 1 unit outline over a dark wash; the lit row (the story action, hover or focus) takes the ember gradient and glow.
	// A key ("1") adds the reply's number diamond of the given size, created once on the canvas being built.
	private void StyleDialogueRow(Entity entity,float size,bool quiet,string key="",float badge=0)
	{
		if(!hudSkins.TryGetValue(entity,out HudSkin? skin))return;
		skin.RowSize=size;skin.Quiet=quiet;skin.BadgeSize=badge;if(skin.Row)return;
		if(key.Length>0)
		{
			// A four-sided polygon with a vertex down is the mockup's diamond (a rotated square drew round in native QA)
			skin.Badge=hudWidgets.Own(Ui.CreateImage(canvas));Ui.SetImageShape(skin.Badge,UiImageShape.Polygon,new(4,45,0,0));
			skin.BadgeText=hudWidgets.Own(Ui.CreateText(canvas,key));Ui.SetFont(skin.BadgeText,HudTheme.BoldFont);Ui.SetTextAlign(skin.BadgeText,UiHAlign.Center,UiVAlign.Middle);Ui.SetTextWrap(skin.BadgeText,false);
		}
		skin.Row=true;skin.BoldLabel=false;Ui.SetFont(skin.Label,HudTheme.BodyFont);Ui.SetTextAlign(skin.Label,UiHAlign.Left,UiVAlign.Middle);Ui.SetTextShadow(skin.Label,Vector4.Zero,Vector2.Zero);
		Ui.SetImageColor(skin.Shadow,Vector4.Zero);Ui.SetImageColor(skin.Trim,Vector4.Zero);Ui.SetImageColor(skin.Highlight,Vector4.Zero);
		Ui.SetImageCornerRadius(skin.Shadow,3);Ui.SetImageCornerRadius(skin.Trim,3);Ui.SetImageCornerRadius(skin.Body,2);
	}
	// Text tabs without chrome (RsChat channels): a faint ember wash marks hover and selection.
	private void StyleFlat(Entity entity)
	{
		if(!hudSkins.TryGetValue(entity,out HudSkin? skin))return;
		skin.Flat=true;Ui.SetImageColor(skin.Shadow,Vector4.Zero);Ui.SetImageShadow(skin.Shadow,Vector4.Zero,Vector2.Zero,0);Ui.SetImageGradient(skin.Body,UiGradient.None,Vector4.Zero,Vector4.Zero);
		Ui.SetImageCornerRadius(skin.Trim,0);Ui.SetImageCornerRadius(skin.Body,0);
	}
	private void PaintButton(Entity entity,HudSkin skin)
	{
		bool enabled=skin.Enabled && (entity!=disconnectButton && entity!=stopButton || Connected);
		bool hover=enabled && Ui.IsHovered(entity),focus=enabled && Ui.IsFocused(entity),pressed=hover && Input.IsMouseDown(MouseButton.Left),selected=enabled && skin.Selected;
		if(skin.Flat)
		{
			Ui.SetImageColor(skin.Trim,Vector4.Zero);Ui.SetImageColor(skin.Highlight,Vector4.Zero);
			Ui.SetImageColor(skin.Body,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,selected ? .14f : hover || focus ? .06f : 0));
			Ui.SetTextColor(skin.Label,!enabled ? HudTheme.Muted : selected ? HudTheme.TextBright : hover || focus ? HudTheme.Text : HudTheme.Muted);
			// RsChat's active tab is 700, the others 600
			if(skin.BoldLabel!=selected){skin.BoldLabel=selected;Ui.SetFont(skin.Label,selected ? HudTheme.BoldFont : HudTheme.SemiBoldFont);}
			return;
		}
		if(skin.Row)
		{
			static Vector4 Ember(float alpha)=>new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,alpha);
			bool lit=enabled && (skin.Primary || hover || focus);
			Ui.SetImageStroke(skin.Trim,1,lit ? HudTheme.Accent : HudTheme.Outer);Ui.SetImageShadow(skin.Shadow,lit ? Ember(.3f) : Vector4.Zero,Vector2.Zero,10);
			if(lit){Ui.SetImageColor(skin.Body,Vector4.One);Ui.SetImageGradient(skin.Body,UiGradient.Linear,Ember(pressed ? .3f : .2f),Ember(.04f),90);}
			else{Ui.SetImageGradient(skin.Body,UiGradient.None,Vector4.Zero,Vector4.Zero);Ui.SetImageColor(skin.Body,pressed ? HudTheme.Pressed : new(11/255f,7/255f,6/255f,.45f));}
			Ui.SetTextColor(skin.Label,!enabled || skin.Quiet && !lit ? HudTheme.Muted : lit ? HudTheme.TextBright : HudTheme.MenuText);
			if(skin.BoldLabel!=lit){skin.BoldLabel=lit;Ui.SetFont(skin.Label,lit ? HudTheme.SemiBoldFont : HudTheme.BodyFont);}
			// The number diamond lights with its row: ember with dark ink, else iron with the row's text colour
			if(skin.Badge.IsValid){Ui.SetImageColor(skin.Badge,lit ? HudTheme.Accent : HudTheme.Trim);Ui.SetTextColor(skin.BadgeText,lit ? RowBadgeInk : enabled ? HudTheme.MenuText : HudTheme.Muted);}
			return;
		}
		Vector4 rest=skin.Danger ? HudTheme.Danger : selected ? HudTheme.Selected : skin.Primary ? HudTheme.Primary : HudTheme.Body;
		Vector4 edge=skin.Danger ? HudTheme.DangerEdge : skin.Primary ? HudTheme.Ember : HudTheme.TileEdge;
		Ui.SetImageColor(skin.Body,!enabled ? HudTheme.Inset : pressed ? HudTheme.Pressed : hover || focus ? HudTheme.Hover : rest);
		Ui.SetImageColor(skin.Trim,enabled && (focus || hover || selected) ? HudTheme.Accent : enabled ? edge : HudTheme.Trim);
		Ui.SetImageColor(skin.Highlight,pressed || !enabled ? Vector4.Zero : HudTheme.Highlight);
		Ui.SetTextColor(skin.Label,!enabled ? HudTheme.Muted : selected ? HudTheme.Accent : skin.Danger ? HudTheme.DangerText : HudTheme.Text);
	}
	private void UpdateHudSkins()
	{
		foreach(var pair in hudSkins)
		{
			HudSkin skin=pair.Value;SetSkinActive(skin,pair.Key.ActiveInHierarchy);
			if(!skin.Button) continue;
			PaintButton(pair.Key,skin);
		}
	}
	// Shared Ember forge parts for single images; screens adopt them as they are ported.
	private static void StyleOctagonSlot(Entity image,bool selected)
	{
		Ui.SetImageShape(image,UiImageShape.Polygon,HudTheme.Octagon);Ui.SetImageColor(image,Vector4.One);
		Ui.SetImageGradient(image,UiGradient.Linear,HudTheme.SlotEdge,HudTheme.Tile,160);
		Ui.SetImageStroke(image,1,selected ? HudTheme.Accent : HudTheme.Outer);
		Ui.SetImageShadow(image,selected ? new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.5f) : Vector4.Zero,Vector2.Zero,8);
	}
	private static void StyleSegmentTrack(Entity image)
	{
		Ui.SetImageColor(image,HudTheme.Inset);Ui.SetImageCornerRadius(image,3);Ui.SetImageShadow(image,new(0,0,0,.7f),new(0,1),3,0,true);
	}
	private static void StyleSegment(Entity image,bool selected)
	{
		Ui.SetImageCornerRadius(image,2);Ui.SetImageColor(image,selected ? new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.16f) : Vector4.Zero);
		Ui.SetImageStroke(image,selected ? 1 : 0,HudTheme.Accent);
	}
	private static void StyleProgressBar(Entity track,Entity fill)
	{
		Ui.SetImageColor(track,HudTheme.Inset);Ui.SetImageCornerRadius(track,3);Ui.SetImageShadow(track,new(0,0,0,1),new(0,1),2,0,true);
		// White-to-dimmed stops keep the fill's own colour as the state while it reads as lit metal.
		Ui.SetImageCornerRadius(fill,3);Ui.SetImageGradient(fill,UiGradient.Linear,new(.8f,.8f,.8f,1),Vector4.One,90);
	}
	private static void StyleStatTile(Entity image)
	{
		Ui.SetImageColor(image,HudTheme.Tile);Ui.SetImageCornerRadius(image,3);Ui.SetImageStroke(image,1,HudTheme.TileEdge);
	}
	private static void StyleToast(Entity image)
	{
		Ui.SetImageColor(image,new(18/255f,11/255f,9/255f,.92f));Ui.SetImageCornerRadius(image,4);
		Ui.SetImageStroke(image,1,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.35f));Ui.SetImageShadow(image,HudTheme.PanelShadow,new(0,6),14);
	}
	private static void StyleChip(Entity image,Vector4 rect)
	{
		Ui.SetImageColor(image,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.14f));Ui.SetImageCornerRadius(image,HudTheme.PillRadius(rect));
		Ui.SetImageStroke(image,1,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.4f));
	}
	private static void StyleBadge(Entity image,Vector4 rect)
	{
		Ui.SetImageColor(image,HudTheme.Accent);Ui.SetImageCornerRadius(image,HudTheme.PillRadius(rect));Ui.SetImageShadow(image,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.6f),Vector2.Zero,6);
	}
	// RsBag slot well: a dark radial pit with an inner shadow; hover rings it in ember and the armed item glows (RsInventory).
	private static void StyleBagWell(Entity well,bool hover,bool selected)
	{
		Ui.SetImageColor(well,Vector4.One);Ui.SetImageCornerRadius(well,3);
		Ui.SetImageGradient(well,UiGradient.Radial,HudTheme.WellCentre,HudTheme.WellEdge);
		Ui.SetImageStroke(well,selected ? 2 : 1,selected || hover ? HudTheme.Accent : HudTheme.Outer);
		Ui.SetImageShadow(well,selected ? new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.4f) : new(0,0,0,.7f),selected ? Vector2.Zero : new(0,2),selected ? 10 : 4,0,!selected);
	}
	private static void StyleDropTarget(Entity image)
	{
		Ui.SetImageColor(image,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.18f));Ui.SetImageCornerRadius(image,3);Ui.SetImageStroke(image,2,HudTheme.Accent);
	}
	// The title's hairlines fade in from the panel edge towards the heading.
	private static void StyleTitleRule(Entity rule,bool towardsRight)
	{
		Vector4 lit=new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.6f),clear=new(lit.X,lit.Y,lit.Z,0);
		Ui.SetImageColor(rule,Vector4.One);Ui.SetImageGradient(rule,UiGradient.Linear,towardsRight ? clear : lit,towardsRight ? lit : clear,90);
	}
	private static void StyleUsePill(Entity image)
	{
		Ui.SetImageColor(image,new(18/255f,11/255f,9/255f,.9f));Ui.SetImageCornerRadius(image,3);Ui.SetImageStroke(image,2,HudTheme.Ember);
		Ui.SetImageShadow(image,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.3f),Vector2.Zero,14);
	}
	private Entity GlyphButton(string glyph)
	{
		Entity button=Button("",Vector2.Zero,0,0,1,1);
		if(hudSkins.TryGetValue(button,out HudSkin? skin)){Ui.SetText(skin.Label,glyph);Ui.SetFont(skin.Label,OathmereIcons.Family);}
		return button;
	}
	private void BuildPlayerHeader()
	{
		vitalsPanel=FramedPanel(Vector2.Zero,0,0,1,1);
		playerNameText=TextElement(Vector2.Zero,0,0,1,1,"Traveller",14,HudTheme.Text);Ui.SetTextWrap(playerNameText,false);Ui.SetClip(playerNameText,true);
		// The legacy label predates this surface in canvas draw order. Retire it and
		// keep the existing field/API pointing to a correctly layered, owned label.
		if(healthText.IsValid)healthText.SetActive(false);
		healthText=TextElement(Vector2.Zero,0,0,1,1,"",13,HudTheme.Text);Ui.SetTextWrap(healthText,false);Ui.SetClip(healthText,true);
		healthTrack=Panel(Vector2.Zero,0,0,1,1);healthFill=Panel(Vector2.Zero,0,0,1,1);StyleProgressBar(healthTrack,healthFill);Ui.SetImageColor(healthFill,HudTheme.Health);
		weaponSocket=FramedPanel(Vector2.Zero,0,0,1,1);coinsText=TextElement(Vector2.Zero,0,0,1,1,"",13,Gold);Ui.SetFont(coinsText,HudTheme.BoldFont);Ui.SetTextWrap(coinsText,false);Ui.SetClip(coinsText,true);
	}
	private void LayoutPlayerHeader()
	{
		HudLayout layout=HudLayout.Calculate(HudWidth,HudHeight);Vector4 bar=layout.HealthBar,socket=layout.Equipment;
		Vector4 vitals=layout.Vitals;Place(vitalsPanel,Vector2.Zero,vitals.X,vitals.Y,vitals.Z,vitals.W);
		Place(playerNameText,Vector2.Zero,vitals.X+48,vitals.Y+6,MathF.Max(0,vitals.Z-60),18);Ui.SetFontSize(playerNameText,layout.Compact ? 13 : 14);
		var hp=LocalPresentedHealth();
		Place(healthTrack,Vector2.Zero,bar.X,bar.Y,bar.Z,bar.W);Place(healthFill,Vector2.Zero,bar.X,bar.Y,bar.Z*HudLayout.HealthFill(hp.Hp,hp.MaxHp),bar.W);
		Ui.SetImageColor(healthFill,Health>0 && HudLayout.HealthFill(Health,MaxHealth)<=.25f ? HudTheme.Error : HudTheme.Health);
		Place(weaponSocket,Vector2.Zero,socket.X-2,socket.Y-2,socket.Z+4,socket.W+4);
	}
}
