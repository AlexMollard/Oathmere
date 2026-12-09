using System.Numerics;
using AetherCore;

new OathmereClient().CheckSkins();
Console.WriteLine("Actual HUD skin canvas, absolute anchor/rect placement and visibility checks passed.");

public sealed partial class OathmereClient
{
	public void CheckSkins()
	{
		static void Check(bool ok,string why) {if(!ok) throw new Exception(why);}
		Entity button=new(200);Skin(button,true,"Reconnect");
		Check(Ui.Created.All(entry=>entry.Canvas==canvas),"skin uses actual canvas, not arbitrary owner as canvas");
		Place(button,new(1,0),-224,8,224,500);
		HudSkin skin=hudSkins[button];
		Check(Ui.Radii.GetValueOrDefault(skin.Trim)==4 && Ui.Radii.GetValueOrDefault(skin.Body)==3,"untextured bronze and slate contours share matching rounded corners");
		Check(Ui.FontSizes[skin.Label]>=15,"desktop buttons retain readable body type");
		Check(Ui.Rects[skin.Body].X==-223 && Ui.Rects[skin.Body].Y==9,"skin body tracks absolute owner position rather than canvas origin");
		Check(Ui.Anchors[skin.Body]==new Vector2(1,0),"skin keeps owner anchor");
		Check(Ui.Rects[skin.Label].Z==218 && Ui.Rects[skin.Label].W==494,"skin label respects inset dimensions");
		Check(Ui.Rects[skin.Trim]==new Vector4(-224,8,224,500),"button skin covers entire default UIButton background");
		Check(Ui.Rects[skin.Highlight]==new Vector4(-219,10,214,1),"thin inner light stays inside its bronze frame");
		SetHudActive(button,false);Check(!skin.Shadow.ActiveInHierarchy && !skin.Body.ActiveInHierarchy && !skin.Trim.ActiveInHierarchy && !skin.Label.ActiveInHierarchy && !skin.Highlight.ActiveInHierarchy,"hiding canvas owner also hides separate skin roots");
		SetHudActive(button,true);Check(skin.Body.ActiveInHierarchy && skin.Trim.ActiveInHierarchy && skin.Label.ActiveInHierarchy,"showing owner restores reused skin roots");
		int count=Ui.Created.Count;button.SetActive(false);UpdateHudSkins();Check(!skin.Body.ActiveInHierarchy && Ui.Created.Count==count,"state sync reuses entities and follows owner visibility");
		Entity panel=FramedPanel(Vector2.Zero,20,30,180,90);
		Check(Ui.Colors.GetValueOrDefault(panel)==Vector4.Zero,"framed window has no square opaque backing behind clipped corners");
		HudSkin frame=hudSkins[panel];
		Check(Ui.Rects[frame.Shadow]==new Vector4(20,30,180,90) && Ui.Rects[frame.Trim]==new Vector4(21,31,178,88) && Ui.Rects[frame.Body]==new Vector4(23,33,174,84) && Ui.Rects[frame.Grain]==new Vector4(24,34,172,82),"Ember 1/3/4 outline stack stays inside the panel's own rectangle");
		Check(Ui.Gradients[frame.Body].Angle==170 && Ui.Strokes[frame.Body]==(1,HudTheme.Outer) && Ui.InsetShadows.ContainsKey(frame.Body) && Ui.Shadows[frame.Shadow].Offset==new Vector2(0,10),"panel body has the 170 degree gradient, inner ring, inset shade and drop shadow");
		Check(Ui.Textures[frame.Grain]==HudTheme.IronTexture && Ui.Colors[frame.Grain].W<.5f,"hammered iron is a faint texture layer over the body");
		Check(frame.Studs.Length==4 && frame.Studs.All(stud=>Ui.Rotations[stud]==45 && Ui.Pivots[stud]==new Vector2(.5f,.5f) && stud.ActiveInHierarchy),"four rune studs turn about their own centres");
		Check(Ui.Rects[frame.Studs[2]]==new Vector4(196,116,7,7),"bottom-right stud sits on its corner");
		SetHudActive(panel,false);Check(frame.Studs.All(stud=>!stud.ActiveInHierarchy) && !frame.Grain.ActiveInHierarchy,"hiding a panel hides its studs and grain");
		SetHudActive(panel,true);Check(frame.Studs.All(stud=>stud.ActiveInHierarchy),"showing a panel restores its studs");
		Entity small=FramedPanel(Vector2.Zero,0,0,60,40);Check(hudSkins[small].Studs.All(stud=>!stud.ActiveInHierarchy),"small sockets stay plain");
		Check(!hudSkins[button].Grain.IsValid && hudSkins[button].Studs.Length==0,"buttons carry no panel ornament");
		button.SetActive(true);Ui.Hovered.Add(button);UpdateHudSkins();Check(Ui.Colors[skin.Body]==HudTheme.Hover,"hover has a visible slate surface");
		Input.Down=true;UpdateHudSkins();Check(Ui.Colors[skin.Body]==HudTheme.Pressed,"pressed state differs from hover");Input.Down=false;
		Ui.Hovered.Clear();Ui.Focused.Add(button);UpdateHudSkins();Check(Ui.Colors[skin.Trim]==HudTheme.Accent,"keyboard focus receives the bronze outline");
		SetHudInteractable(button,false);UpdateHudSkins();Check(Ui.TextColors[skin.Label]==HudTheme.Muted,"disabled state ignores focus and keeps a readable muted label");
		Check(Ui.Clipped.Contains(skin.Label),"long button labels are clipped to their own safe inset");
		SetHudInteractable(button,true);Ui.Focused.Clear();StyleTab(button,true);UpdateHudSkins();Check(Ui.TextColors[skin.Label]==HudTheme.Accent,"selected tab survives per-frame state painting");
		Check(Ui.Rects[button]==new Vector4(-224,8,224,500),"ornament never changes the actual hit rectangle");
		StyleTab(button,false);StylePrimary(button);UpdateHudSkins();Check(Ui.Colors[skin.Body]==HudTheme.Primary && Ui.Colors[skin.Trim]==HudTheme.Ember,"primary buttons rest on an ember edge");
		Entity danger=new(201);Skin(danger,true,"Disconnect");Place(danger,Vector2.Zero,0,0,120,24);StyleDanger(danger);UpdateHudSkins();
		Check(Ui.Colors[hudSkins[danger].Body]==HudTheme.Danger && Ui.Colors[hudSkins[danger].Trim]==HudTheme.DangerEdge && Ui.TextColors[hudSkins[danger].Label]==HudTheme.DangerText,"danger buttons keep their warning colours");
		Check(Ui.Gradients[skin.Body].Angle==180 && Ui.Shadows.ContainsKey(skin.Shadow),"buttons shade top to bottom over a soft shadow");
		// RsDialogue response rows and slab
		Entity row=new(202);Skin(row,true,"About this place");StyleDialogueRow(row,16,false);Place(row,Vector2.Zero,100,400,358,40);HudSkin rowSkin=hudSkins[row];
		Check(Ui.Rects[rowSkin.Label]==new Vector4(110,400,338,40) && Ui.FontSizes[rowSkin.Label]==16,"row text sits at the mockup's 10 unit padding in the row's own size");
		Check(Ui.Colors[rowSkin.Shadow]==Vector4.Zero && Ui.Colors[rowSkin.Trim]==Vector4.Zero,"row has no opaque backing beneath its translucent wash");
		UpdateHudSkins();
		Check(Ui.Strokes[rowSkin.Trim]==(1,HudTheme.Outer) && Ui.Colors[rowSkin.Body].W==.45f && Ui.TextColors[rowSkin.Label]==HudTheme.MenuText && Ui.Fonts[rowSkin.Label]==HudTheme.BodyFont,"resting row: dark outline over a dark wash, Regular text");
		Ui.Hovered.Add(row);UpdateHudSkins();
		Check(Ui.Strokes[rowSkin.Trim]==(1,HudTheme.Accent) && Ui.Gradients[rowSkin.Body].Angle==90 && Ui.Colors[rowSkin.Body]==Vector4.One && Ui.Shadows[rowSkin.Shadow].Color.W==.3f && Ui.TextColors[rowSkin.Label]==HudTheme.TextBright && Ui.Fonts[rowSkin.Label]==HudTheme.SemiBoldFont,"hovered row lights with the ember outline, gradient, glow and SemiBold");
		Ui.Hovered.Clear();StylePrimary(row);UpdateHudSkins();Check(Ui.Strokes[rowSkin.Trim]==(1,HudTheme.Accent),"the story action rests lit, as the mockup's first reply");
		SetHudInteractable(row,false);UpdateHudSkins();Check(Ui.Strokes[rowSkin.Trim]==(1,HudTheme.Outer) && Ui.TextColors[rowSkin.Label]==HudTheme.Muted && Ui.Shadows[rowSkin.Shadow].Color.W==0,"a pending or offline action is unlit and muted");
		Entity bye=new(203);Skin(bye,true,"Goodbye");StyleDialogueRow(bye,16,true);Place(bye,Vector2.Zero,0,0,358,40);UpdateHudSkins();
		Check(Ui.TextColors[hudSkins[bye].Label]==HudTheme.Muted,"Goodbye rests in the quiet text colour");
		// RsDialogue's number diamond: 24 units at 1+10 into the row, the text 10 after it; it lights with the row
		Entity numbered=new(204);Skin(numbered,true,"Offer help");StyleDialogueRow(numbered,16,false,"1",24);StylePrimary(numbered);Place(numbered,Vector2.Zero,100,500,358,42);UpdateHudSkins();HudSkin numberedSkin=hudSkins[numbered];
		Check(Ui.Rects[numberedSkin.Label]==new Vector4(145,500,303,42) && Ui.Rects[numberedSkin.Badge]==new Vector4(111,509,24,24) && Ui.Rects[numberedSkin.BadgeText]==new Vector4(111,509,24,24),"the badge sits in the row's padding with the text 10 units after it");
		Check(Ui.Colors[numberedSkin.Badge]==HudTheme.Accent && Ui.FontSizes[numberedSkin.BadgeText]==13 && Ui.Fonts[numberedSkin.BadgeText]==HudTheme.BoldFont,"the lit row's badge is ember with Bold 13 digits");
		SetHudInteractable(numbered,false);UpdateHudSkins();Check(Ui.Colors[numberedSkin.Badge]==HudTheme.Trim && Ui.TextColors[numberedSkin.BadgeText]==HudTheme.Muted,"a disabled reply's badge dims with it");
		Entity slab=FramedPanel(Vector2.Zero,200,300,762,240);StyleDialogueSlab(slab);Place(slab,Vector2.Zero,200,300,762,240);HudSkin slabSkin=hudSkins[slab];
		Check(slabSkin.Studs.All(stud=>stud.ActiveInHierarchy) && Ui.Rects[slabSkin.Studs[1]]==new Vector4(963,299,8,8) && Ui.Rects[slabSkin.Shadow]==new Vector4(196,296,770,248) && Ui.Colors[slabSkin.Grain].W==0,"slab wears the outer ring, all four corner studs and no grain");
		healthText=TextElement(Vector2.Zero,0,0,1,1,"Legacy health",13,Gold);Entity legacyHealth=healthText;
		BuildPlayerHeader();LayoutPlayerHeader();HudLayout layout=HudLayout.Calculate(HudWidth,HudHeight);
		Check(healthText!=legacyHealth && !legacyHealth.ActiveInHierarchy,"old health label is retired when the new vitals panel is built");
		Check(Ui.Created.FindIndex(entry=>entry.Entity==healthText)>Ui.Created.FindIndex(entry=>entry.Entity==hudSkins[vitalsPanel].Body),"health copy is drawn after its opaque vitals surface");
		Check(Ui.Rects[vitalsPanel]==layout.Vitals,"vitals own a separate panel outside the backpack");
		Check(Ui.Rects[playerNameText].Y+Ui.Rects[playerNameText].W<=layout.HealthBar.Y-14,"player name leaves a distinct health-copy row above the bar");
		Check(Ui.Rects[weaponSocket].X==layout.Equipment.X-2,"equipment shortcut follows vitals geometry");
		Health=20;MaxHealth=100;presentedHealth=(75,100);LayoutPlayerHeader();
		Check(Ui.Rects[healthTrack]==layout.HealthBar,"health track keeps the complete authored bar rectangle");
		Check(MathF.Abs(Ui.Rects[healthFill].Z-layout.HealthBar.Z*.75f)<.001f,"health fill uses configured presented HP rather than the latest authoritative 20 HP");
		Check(Ui.Colors[healthFill]==HudTheme.Error,"urgent danger color still follows latest authoritative health");
		Health=80;presentedHealth=(25,50);LayoutPlayerHeader();
		Check(MathF.Abs(Ui.Rects[healthFill].Z-layout.HealthBar.Z*.5f)<.001f,"health fill uses both presented health and presented maximum instead of authoritative 80/100");
		Check(Ui.Colors[healthFill]==HudTheme.Health,"healthy authoritative state clears the urgent danger color independently of presentation");
		Health=100;presentedHealth=(100,100);LayoutPlayerHeader();
		foreach(Entity child in new[]{vitalsPanel,playerNameText,healthText,healthTrack,healthFill,weaponSocket})SetHudActive(child,false);
		HudSkin socketSkin=hudSkins[weaponSocket];
		Check(!healthTrack.ActiveInHierarchy && !healthFill.ActiveInHierarchy && !weaponSocket.ActiveInHierarchy && !socketSkin.Shadow.ActiveInHierarchy && !socketSkin.Trim.ActiveInHierarchy && !socketSkin.Body.ActiveInHierarchy && !socketSkin.Highlight.ActiveInHierarchy,"vitals image suppression includes every equipment-slot skin layer");
		foreach(Entity child in new[]{vitalsPanel,playerNameText,healthText,healthTrack,healthFill,weaponSocket})SetHudActive(child,true);
		Check(healthTrack.ActiveInHierarchy && healthFill.ActiveInHierarchy && socketSkin.Trim.ActiveInHierarchy && socketSkin.Body.ActiveInHierarchy,"vitals images and slot skins restore together");
		hudWidgets.DestroyAll(widget=>widget.Destroy());Check(Ui.Created.All(entry=>Ui.Destroyed.Contains(entry.Entity)),"every skin layer including highlight is released by the existing owner");
	}
	private readonly Entity canvas=new(100);
	private readonly UiWidgetOwnership<Entity> hudWidgets=new();
	private Entity bagToggle,skillsToggle,journalToggle,disconnectButton,stopButton,runToggle,healthText;
	private bool Connected;
	private int HudWidth=1136,HudHeight=639,Health=100,MaxHealth=100,Coins,PendingCoins;
	// This fixture configures the presentation boundary; timeline dispatch and
	// authoritative fallback are tested against the actual extracted helper.
	private (int Hp,int MaxHp) presentedHealth=(100,100);
	private (int Hp,int MaxHp) LocalPresentedHealth()=>presentedHealth;
	private static readonly Vector4 Gold=HudTheme.Accent;
	private Entity Panel(Vector2 a,float x,float y,float w,float h){Entity e=hudWidgets.Own(Ui.CreateImage(canvas));Place(e,a,x,y,w,h);return e;}
	private Entity TextElement(Vector2 a,float x,float y,float w,float h,string text,float size,Vector4 color){Entity e=hudWidgets.Own(Ui.CreateText(canvas,text));Place(e,a,x,y,w,h);Ui.SetFontSize(e,size);return e;}
	private static Entity ItemTextLabel(Entity label,bool context=false)=>label;
	// Mirrors OathmereClient.Button for the glyph button helper; the image stands in for the native UIButton.
	private Entity Button(string label,Vector2 a,float x,float y,float w,float h){Entity e=hudWidgets.Own(Ui.CreateImage(canvas));Skin(e,true,label);Place(e,a,x,y,w,h);return e;}
	private static string CompactCount(int count)=>count.ToString();
	private void Place(Entity e,Vector2 anchor,float x,float y,float w,float h)
	{
		Ui.SetAnchors(e,anchor,anchor);Ui.SetPivot(e,Vector2.Zero);Ui.SetRect(e,x,y,w,h);PlaceSkin(e,anchor,x,y,w,h);
	}
}

namespace AetherCore
{
	public readonly record struct Entity(int Id)
	{
		public bool IsValid=>Id!=0;
		public bool ActiveInHierarchy=>!Ui.Active.TryGetValue(this,out bool active) || active;
		public void SetActive(bool active)=>Ui.Active[this]=active;
		public void Destroy(){Ui.Destroyed.Add(this);SetActive(false);}
	}
	public enum UiHAlign {Left,Center} public enum UiVAlign {Middle} public enum MouseButton {Left}
	public enum UiGradient {None,Linear,Radial} public enum UiImageShape {Rect,Circle,Polygon,Ring}
	public static class Input {public static bool Down;public static bool IsMouseDown(MouseButton button)=>Down;}
	public static class Ui
	{
		private static int next=1000;
		public static readonly List<(Entity Entity,Entity Canvas)> Created=new();
		public static readonly Dictionary<Entity,Vector4> Rects=new();
		public static readonly Dictionary<Entity,Vector2> Anchors=new();
		public static readonly Dictionary<Entity,bool> Active=new();
		public static readonly Dictionary<Entity,float> Radii=new();
		public static readonly Dictionary<Entity,Vector4> Colors=new();
		public static readonly Dictionary<Entity,float> FontSizes=new();
		public static readonly Dictionary<Entity,Vector4> TextColors=new();
		public static readonly HashSet<Entity> Hovered=new(),Focused=new(),Clipped=new();
		public static readonly HashSet<Entity> Destroyed=new();
		public static Entity CreateImage(Entity canvas) {Entity entity=new(next++);Created.Add((entity,canvas));return entity;}
		public static Entity CreateText(Entity canvas,string text)=>CreateImage(canvas);
		public static void SetAnchors(Entity e,Vector2 min,Vector2 max)=>Anchors[e]=min;
		public static void SetPivot(Entity e,Vector2 pivot)=>Pivots[e]=pivot;
		public static void SetRect(Entity e,float x,float y,float w,float h)=>Rects[e]=new(x,y,w,h);
		public static void SetImageColor(Entity e,Vector4 color)=>Colors[e]=color;public static void SetButtonLabel(Entity e,string text){}
		public static void SetImageCornerRadius(Entity e,float radius)=>Radii[e]=radius;
		public static void SetTextColor(Entity e,Vector4 color)=>TextColors[e]=color;public static void SetTextAlign(Entity e,UiHAlign h,UiVAlign v){}
		public static void SetFontSize(Entity e,float size)=>FontSizes[e]=size;public static bool IsHovered(Entity e)=>Hovered.Contains(e);public static bool IsFocused(Entity e)=>Focused.Contains(e);
		public static void SetClip(Entity e,bool enabled,float padding=0){if(enabled)Clipped.Add(e);else Clipped.Remove(e);}
		public static void SetText(Entity e,string text){}
		public static readonly Dictionary<Entity,string> Fonts=new();
		public static void SetFont(Entity e,string font)=>Fonts[e]=font;public static void SetTextWrap(Entity e,bool wrap){}public static void SetInteractable(Entity e,bool enabled){}
		public static readonly Dictionary<Entity,string> Textures=new();
		public static readonly Dictionary<Entity,(Vector4 Start,Vector4 End,float Angle)> Gradients=new();
		public static readonly Dictionary<Entity,(float Width,Vector4 Color)> Strokes=new();
		public static readonly Dictionary<Entity,(Vector4 Color,Vector2 Offset,float Blur)> Shadows=new(),InsetShadows=new();
		public static readonly Dictionary<Entity,float> Rotations=new();
		public static readonly Dictionary<Entity,Vector2> Pivots=new();
		public static void SetImageTexture(Entity e,string path)=>Textures[e]=path;
		public static void SetImageGradient(Entity e,UiGradient kind,Vector4 start,Vector4 end,float angle=180)=>Gradients[e]=(start,end,angle);
		public static void SetImageGradient(Entity e,UiGradient kind,Vector4 start,Vector4 middle,Vector4 end,float middleStop=.5f,float angle=180)=>Gradients[e]=(start,end,angle);
		public static void SetImageStroke(Entity e,float width,Vector4 color)=>Strokes[e]=(width,color);
		public static void SetImageShadow(Entity e,Vector4 color,Vector2 offset,float blur,float spread=0,bool inset=false)=>(inset ? InsetShadows : Shadows)[e]=(color,offset,blur);
		public static void SetImageShape(Entity e,UiImageShape shape,Vector4 parameters=default){}
		public static void SetRotation(Entity e,float degrees)=>Rotations[e]=degrees;
		public static void SetTextShadow(Entity e,Vector4 color,Vector2 offset){}
		public static readonly HashSet<Entity> Selectable=new();
		public static void SetSelectable(Entity e,bool selectable=true){if(selectable)Selectable.Add(e);else Selectable.Remove(e);}
	}
}
