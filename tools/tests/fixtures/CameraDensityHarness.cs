using System;
using System.Collections.Generic;
using System.Numerics;
using AetherCore;

OathmereClient.RunChecks();

public sealed class OathmereClient
{
	public static void RunChecks()
	{
		static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
		static OathmereClient Start(float density,float hudScale=1)
		{
			Ui.DisplayScale=density;Ui.HasFocus=false;Input.Reset();
			return new(){ScreenWidth=1280*MathF.Max(1,density),ScreenHeight=720*MathF.Max(1,density),HudScale=hudScale};
		}
		foreach(float density in new[]{1f,2f,1.5f})
		{
			OathmereClient client=Start(density,3);
			client.Frame(new(200*density,200*density),true,true);
			Check(client.targetYaw==225&&client.targetPitch==42,"press anchors without turning");
			client.Frame(new(280*density,240*density),false,true);
			Check(MathF.Abs(client.targetYaw-245)<.0001f&&MathF.Abs(client.targetPitch-32)<.0001f,$"display density {density}: same display-point drag must turn20/-10, independent of authored HUD scale");
			client.Frame(new(900*density,600*density),false,false);
			Check(client.targetYaw==245&&client.targetPitch==32&&!client.CameraDragging,"release never applies pointer displacement");
			client.Frame(new(700*density,300*density),true,true);
			client.Frame(new(700*density,300*density),false,true);
			Check(client.targetYaw==245&&client.targetPitch==32,"next press and stationary hold cannot jump or drift");
			client.Frame(new(700*density,300*density),false,false,2);
			Check(client.targetDistance==14,"wheel zoom is unchanged by display density");
		}
		OathmereClient invalid=Start(0);invalid.Frame(new(100,100),true,true);invalid.Frame(new(180,140),false,true);
		Check(invalid.targetYaw==225&&invalid.targetPitch==42,"invalid display ratio cannot turn camera");
		Ui.DisplayScale=1;invalid.Frame(new(180,140),false,true);
		Check(invalid.targetYaw==225&&invalid.targetPitch==42,"recovering display ratio cannot replay ignored movement");
		invalid.Frame(new(220,180),false,true);Check(invalid.targetYaw==235&&invalid.targetPitch==32,"following valid drag resumes from current anchor");
		foreach(bool menu in new[]{true,false})
		{
			var tiny=Start(1);tiny.ScreenWidth=tiny.HudWidth=416;tiny.ScreenHeight=tiny.HudHeight=234;
			HudLayout layout=HudLayout.Calculate(416,234);Vector4 rect=menu ? layout.SessionToggle : layout.Control(3);
			Entity control=new(){IsValid=true,ActiveInHierarchy=true,Bounds=rect};
			if(menu)tiny.sessionToggle=control;else tiny.stopButton=control;
			Vector2 midpoint=new(rect.X+rect.Z/2,rect.Y+rect.W/2);
			tiny.Frame(midpoint,true,true,1);tiny.Frame(midpoint+new Vector2(8,0),false,true,1);
			Check(tiny.targetYaw==225 && tiny.targetDistance==18 && !tiny.CameraDragging,"tiny active Menu/Stop permits orbit or wheel behind UI");
			tiny.Frame(midpoint,false,false);control.ActiveInHierarchy=false;if(menu)tiny.sessionToggle=control;else tiny.stopButton=control;
			tiny.Frame(midpoint,true,true,1);tiny.Frame(midpoint+new Vector2(8,0),false,true);
			Check(tiny.targetYaw==227 && tiny.targetDistance==16,"hidden Menu/Stop blocks ordinary world input");
		}
		var context=Start(1);context.ContextOpen=true;context.targetYaw=45;context.targetPitch=20;context.targetDistance=10;Input.Keys.Add(Key.Home);Input.Axis=1;Input.ScrollDelta=new(0,1);context.UpdateCamera(1);
		Check(context.targetYaw==45&&context.targetPitch==20&&context.targetDistance==10,"context Home/arrows/wheel cannot reset, orbit or zoom the camera");
		context.ContextOpen=false;Input.Axis=0;Input.ScrollDelta=default;context.UpdateCamera(1);Check(context.targetYaw==225&&context.targetPitch==42&&context.targetDistance==18,"ordinary Home resumes after context closes");Input.Reset();
		Console.WriteLine("Actual UpdateCamera dispatch: DPI equality, authored-scale independence, press/release/hold, invalid-scale recovery, tiny controls and zoom passed.");
	}
	private void Frame(Vector2 pointer,bool pressed,bool held,float scroll=0)
	{
		Input.MousePosition=pointer;Input.Pressed=pressed;Input.Held=held;Input.ScrollDelta=new(0,scroll);UpdateCamera(0);
	}
	private bool RecipeOpen,hudViewportChanged,DialogueOpen,SessionOpen,MapExpanded,ContextOpen,AppearanceOpen,SuppliesOpen,SkillsOpen,JournalOpen,SocialKeyboardCaptured,CameraDragging,keyboardUiMode,KeyboardCaptured;
	private float targetYaw=225,targetPitch=42,targetDistance=18,CameraYaw=225,CameraPitch=42,CameraDistance=18,CameraFov=45,CameraX,CameraY,CameraZ,CameraTargetX,CameraTargetZ,ScreenWidth=1280,ScreenHeight=720,HudWidth=1280,HudHeight=720,HudScale=1,WardrobeLiveActorX;
	private Vector2 cameraDragPointer;private Vector3 cameraFocus=new(.5f,.8f,-9.5f);private float cameraFloor=float.NaN;private Entity camera,nameBox;private int PlayerId;
	private sealed class Actor{public Entity Entity;public float Facing;}
	private readonly Dictionary<int,Actor> actors=new();
	private readonly Surface terrainSurface=new();private sealed class Surface{public float Height(float x,float z)=>0;}
	private bool BackpackVisible;private Entity topPanel,statsPanel,vitalsPanel,bottomPanel,adventurePanel,minimapPanel,sessionToggle,stopButton;
	private bool PointerOnWardrobe()=>false;
	private bool SocialContainsPointer()=>false;
	private bool ActivityContainsPointer()=>false;
	// The HUD shell and minimap own these in production; the camera test only needs them to report "not over".
	private bool UiHidden;
	private bool PointerOnRestore()=>false;
	private bool PointerOnHudShell()=>false;private bool PointerOnLevelUp()=>false;
	private bool MinimapContainsPointer()=>false;
	// The backpack's use-mode pill (OathmereInventory.cs) is absent until an item is armed.
	private bool UsePillContainsPointer()=>false;
	/* ACTUAL_POINTER_ON_HUD */
	/* ACTUAL_VISIBLE_HUD_POINTER */
	/* ACTUAL_UPDATE_CAMERA */
}

namespace AetherCore
{
	public struct Entity{public Vector3 Position;public bool IsValid,ActiveInHierarchy;public Vector4 Bounds;}
	public enum Key{Tab,Home,Left,Right,Down,Up}
	public enum MouseButton{Left,Middle}
	public static class Input
	{
		public static Vector2 MousePosition,ScrollDelta;public static bool Pressed,Held;
		public static readonly HashSet<Key> Keys=new();public static float Axis;
		public static void Reset(){MousePosition=ScrollDelta=default;Pressed=Held=false;Keys.Clear();Axis=0;}
		public static bool IsKeyPressed(Key key)=>Keys.Contains(key);
		public static float GetAxisRaw(Key a,Key b)=>Axis;
		public static bool IsMousePressed(MouseButton button)=>button==MouseButton.Middle&&Pressed;
		public static bool IsMouseDown(MouseButton button)=>button==MouseButton.Middle&&Held;
	}
	public static class Ui
	{
		public static float DisplayScale;public static bool HasFocus;
		public static float GetDisplayScale()=>DisplayScale;
		public static bool Contains(Entity e,Vector2 p)=>e.Bounds.Z>0 && e.Bounds.W>0 && p.X>=e.Bounds.X && p.X<=e.Bounds.X+e.Bounds.Z && p.Y>=e.Bounds.Y && p.Y<=e.Bounds.Y+e.Bounds.W;
		public static bool IsEditing(Entity entity)=>false;
		public static bool WasSubmitted(Entity entity)=>false;
		public static bool WasCancelled(Entity entity)=>false;
		public static void ClearFocus()=>HasFocus=false;
	}
	public static class Camera{public static void SetPosition(Entity entity,Vector3 position){}public static void SetYawPitch(Entity entity,float yaw,float pitch){}}
}
