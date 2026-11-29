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
		Check(Ui.Radii.GetValueOrDefault(skin.Trim)==0 && Ui.Radii.GetValueOrDefault(skin.Body)==0,"textured stone frames use square contours without unclipped rounded corners");
		Check(Ui.Rects[skin.Body].X==-223 && Ui.Rects[skin.Body].Y==9,"skin body tracks absolute owner position rather than canvas origin");
		Check(Ui.Anchors[skin.Body]==new Vector2(1,0),"skin keeps owner anchor");
		Check(Ui.Rects[skin.Label].Z==218 && Ui.Rects[skin.Label].W==494,"skin label respects inset dimensions");
		Check(Ui.Rects[skin.Trim]==new Vector4(-224,8,224,500),"button skin covers entire default UIButton background");
		SetHudActive(button,false);Check(!skin.Shadow.ActiveInHierarchy && !skin.Body.ActiveInHierarchy && !skin.Trim.ActiveInHierarchy && !skin.Label.ActiveInHierarchy,"hiding canvas owner also hides separate skin roots");
		SetHudActive(button,true);Check(skin.Body.ActiveInHierarchy && skin.Trim.ActiveInHierarchy && skin.Label.ActiveInHierarchy,"showing owner restores reused skin roots");
		int count=Ui.Created.Count;button.SetActive(false);UpdateHudSkins();Check(!skin.Body.ActiveInHierarchy && Ui.Created.Count==count,"state sync reuses entities and follows owner visibility");
		Entity panel=FramedPanel(Vector2.Zero,20,30,180,90);
		Check(Ui.Colors.GetValueOrDefault(panel)==Vector4.Zero,"framed window has no square opaque backing behind clipped corners");
	}
	private readonly Entity canvas=new(100);
	private readonly UiWidgetOwnership<Entity> hudWidgets=new();
	private Entity bagToggle,skillsToggle,journalToggle,disconnectButton,stopButton,runToggle;
	private bool Connected;
	private int HudWidth=1136,HudHeight=639,Health=100,MaxHealth=100,Coins,PendingCoins;
	private static readonly Vector4 Gold=HudTheme.Accent;
	private Entity Panel(Vector2 a,float x,float y,float w,float h)=>new(300);
	private Entity TextElement(Vector2 a,float x,float y,float w,float h,string text,float size,Vector4 color)=>new(400);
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
		public bool ActiveInHierarchy=>!Ui.Active.TryGetValue(this,out bool active) || active;
		public void SetActive(bool active)=>Ui.Active[this]=active;
	}
	public enum UiHAlign {Center} public enum UiVAlign {Middle} public enum MouseButton {Left}
	public static class Input {public static bool IsMouseDown(MouseButton button)=>false;}
	public static class Ui
	{
		private static int next=1000;
		public static readonly List<(Entity Entity,Entity Canvas)> Created=new();
		public static readonly Dictionary<Entity,Vector4> Rects=new();
		public static readonly Dictionary<Entity,Vector2> Anchors=new();
		public static readonly Dictionary<Entity,bool> Active=new();
		public static readonly Dictionary<Entity,float> Radii=new();
		public static readonly Dictionary<Entity,Vector4> Colors=new();
		public static Entity CreateImage(Entity canvas) {Entity entity=new(next++);Created.Add((entity,canvas));return entity;}
		public static Entity CreateText(Entity canvas,string text)=>CreateImage(canvas);
		public static void SetAnchors(Entity e,Vector2 min,Vector2 max)=>Anchors[e]=min;
		public static void SetPivot(Entity e,Vector2 pivot){}
		public static void SetRect(Entity e,float x,float y,float w,float h)=>Rects[e]=new(x,y,w,h);
		public static void SetImageColor(Entity e,Vector4 color)=>Colors[e]=color;public static void SetButtonLabel(Entity e,string text){}
		public static void SetImageCornerRadius(Entity e,float radius)=>Radii[e]=radius;
		public static void SetTextColor(Entity e,Vector4 color){}public static void SetTextAlign(Entity e,UiHAlign h,UiVAlign v){}
		public static void SetFontSize(Entity e,float size){}public static bool IsHovered(Entity e)=>false;public static bool IsFocused(Entity e)=>false;
		public static void SetText(Entity e,string text){}
		public static void SetFont(Entity e,string font){}public static void SetTextWrap(Entity e,bool wrap){}public static void SetImageTexture(Entity e,string path){}public static void SetInteractable(Entity e,bool enabled){}
	}
}
