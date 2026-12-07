using System;
using System.Numerics;
using System.Text.Json;
using AetherCore;

// Two ordinary skinned meshes: every sigil vertex follows the playable surface.
internal sealed class WardenCombatVisual
{
	private sealed class Ring
	{
		public Entity Root,Model;
		public int[]? Joints;
		public readonly JointPoseOverride[] Pose=new JointPoseOverride[WardenCombatCue.SigilVertexCount];
	}
	private readonly WardenCombatCue cue=new();
	private readonly Entity canvas;
	private readonly Func<float,float,float> height;
	private Ring? outer,inner;
	private WorldLabel? label;
	public bool AnimationActive=>cue.Active || cue.Striking;
	public bool AimAtTarget=>cue.Active;
	public float AnimationTime=>cue.AnimationTime;
	public bool AnimationActiveAt(double tick)=>cue.AnimationActiveAt(tick);
	public float AnimationTimeAt(double tick)=>cue.AnimationTimeAt(tick);
	public double Clock=>cue.Clock;
	public Vector3 Target=>new(cue.Center.X,height(cue.Center.X,cue.Center.Y),cue.Center.Y);
	public string Phase=>cue.Windup ? "windup" : cue.Recovery ? "recovery" : "idle";
	public float SecondsRemaining=>cue.Remaining;
	public bool Contains(Vector3 point)=>cue.Windup && Vector2.DistanceSquared(new(point.X,point.Z),cue.Center)<=cue.Radius*cue.Radius;
	public WardenCombatVisual(Entity canvas,Func<float,float,float> height){this.canvas=canvas;this.height=height;}
	public void Observe(int tick,bool alive,JsonElement enemy)
	{
		cue.Observe(tick,alive,enemy);if(!alive)DestroyPieces();
	}
	public void Step(float deltaTime,bool connected)
	{
		if(!connected){Reset();return;}
		cue.Advance(deltaTime);
		if(!cue.Active){HidePieces();return;}
		EnsurePieces();
		bool windup=cue.Windup;float pulse=cue.ImpactAge;
		DrawRing(outer!,windup ? cue.Radius : cue.Radius*Math.Clamp(pulse/.22f,.05f,1.25f),windup || pulse<.38f);
		DrawRing(inner!,cue.Radius*(1-cue.Progress),windup && cue.Progress<.96f);
		string text=windup ? "SLAM - MOVE! "+cue.Remaining.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+"s" : "OPENING - STRIKE!";
		label!.Track(Target+Vector3.UnitY*.65f,text);
	}
	private Ring CreateRing()
	{
		Ring ring=new(){Root=Scene.Instantiate("WardenSigil")};
		if(!ring.Root.IsValid)throw new InvalidOperationException("Missing WardenSigil prefab");
		for(int i=0;i<ring.Root.ChildCount;i++)if(ring.Root.GetChild(i).Name=="Model")ring.Model=ring.Root.GetChild(i);
		if(!ring.Model.IsValid){ring.Root.Destroy();throw new InvalidOperationException("Missing WardenSigil model");}
		MeshRenderer.SetCastShadows(ring.Model,false);ring.Root.SetActive(false);return ring;
	}
	private void EnsurePieces()
	{
		if(outer!=null)return;
		outer=CreateRing();inner=CreateRing();
		label=new(230,28,canvas,outlineWidth:1.5f);label.SetFontSize(14);label.SetColor(new(1,.8f,.35f,1));
	}
	private void DrawRing(Ring ring,float radius,bool visible)
	{
		if(!visible){ring.Root.SetActive(false);return;}
		ring.Root.SetTransform(Target+Vector3.UnitY*.06f,Vector3.Zero,new(radius,1,radius));
		ring.Root.SetActive(true);
		if(ring.Joints==null)
		{
			if(Animation.ClipCount(ring.Model)<=0)return;
			int[] joints=new int[WardenCombatCue.SigilVertexCount];
			for(int index=0;index<joints.Length;index++){joints[index]=Animation.FindJoint(ring.Model,"Sigil"+index);if(joints[index]<0)return;}
			ring.Joints=joints;
		}
		if(!Animation.TryGetModelToWorld(ring.Model,out Matrix4x4 world) || !Matrix4x4.Invert(world,out Matrix4x4 inverse)){ring.Root.SetActive(false);return;}
		for(int index=0;index<ring.Pose.Length;index++)
		{
			Vector3 local=WardenCombatCue.SigilVertex(index),point=Vector3.Transform(local,world);
			point.Y=height(point.X,point.Z)+.06f;
			ring.Pose[index]=new(ring.Joints[index],Matrix4x4.CreateTranslation(Vector3.Transform(point,inverse)-local));
		}
		ring.Root.SetActive(Animation.SetPoseOverrides(ring.Model,ring.Pose));
	}
	public void Reset(){cue.Reset();DestroyPieces();}
	// Keep the rings between slams so each slam doesn't instantiate prefabs and rediscover joints mid fight
	private void HidePieces()
	{
		if(outer==null)return;
		outer.Root.SetActive(false);inner!.Root.SetActive(false);label!.Track(Target,"");
	}
	private void DestroyPieces()
	{
		if(outer!=null && outer.Root.IsValid)outer.Root.Destroy();
		if(inner!=null && inner.Root.IsValid)inner.Root.Destroy();
		outer=inner=null;label?.Destroy();label=null;
	}
	public void Destroy()=>Reset();
}
