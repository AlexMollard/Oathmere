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
		button.SetActive(true);Ui.Hovered.Add(button);UpdateHudSkins();Check(Ui.Colors[skin.Body]==HudTheme.Hover,"hover has a visible slate surface");
		Input.Down=true;UpdateHudSkins();Check(Ui.Colors[skin.Body]==HudTheme.Pressed,"pressed state differs from hover");Input.Down=false;
		Ui.Hovered.Clear();Ui.Focused.Add(button);UpdateHudSkins();Check(Ui.Colors[skin.Trim]==HudTheme.Accent,"keyboard focus receives the bronze outline");
		SetHudInteractable(button,false);UpdateHudSkins();Check(Ui.TextColors[skin.Label]==HudTheme.Muted,"disabled state ignores focus and keeps a readable muted label");
		Check(Ui.Clipped.Contains(skin.Label),"long button labels are clipped to their own safe inset");
		SetHudInteractable(button,true);Ui.Focused.Clear();StyleTab(button,true);UpdateHudSkins();Check(Ui.TextColors[skin.Label]==HudTheme.Accent,"selected tab survives per-frame state painting");
		Check(Ui.Rects[button]==new Vector4(-224,8,224,500),"ornament never changes the actual hit rectangle");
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
	public enum UiHAlign {Center} public enum UiVAlign {Middle} public enum MouseButton {Left}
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
		public static void SetPivot(Entity e,Vector2 pivot){}
		public static void SetRect(Entity e,float x,float y,float w,float h)=>Rects[e]=new(x,y,w,h);
		public static void SetImageColor(Entity e,Vector4 color)=>Colors[e]=color;public static void SetButtonLabel(Entity e,string text){}
		public static void SetImageCornerRadius(Entity e,float radius)=>Radii[e]=radius;
		public static void SetTextColor(Entity e,Vector4 color)=>TextColors[e]=color;public static void SetTextAlign(Entity e,UiHAlign h,UiVAlign v){}
		public static void SetFontSize(Entity e,float size)=>FontSizes[e]=size;public static bool IsHovered(Entity e)=>Hovered.Contains(e);public static bool IsFocused(Entity e)=>Focused.Contains(e);
		public static void SetClip(Entity e,bool enabled,float padding=0){if(enabled)Clipped.Add(e);else Clipped.Remove(e);}
		public static void SetText(Entity e,string text){}
		public static void SetFont(Entity e,string font){}public static void SetTextWrap(Entity e,bool wrap){}public static void SetImageTexture(Entity e,string path){}public static void SetInteractable(Entity e,bool enabled){}
	}
}
