using System;
using System.Numerics;
using AetherCore;

// Absolute, snapshot-clocked presentation only. The server position, navigation
// and collision body never use this pose. Entity.SetTransform moves all five
// prefab material children through the SDK's cached-local subtree transform.
public sealed class SlimeCombatVisual
{
	public readonly record struct Timing(bool Alive,ulong DeathTick,bool Attacking,ulong StartTick,ulong ImpactTick,ulong RecoveryEndTick);
	public readonly record struct Pose(Vector3 Position,Vector3 EulerDegrees,Vector3 Scale);
	private readonly record struct Rest(Entity Entity,Vector3 Position,Vector3 EulerDegrees,Vector3 Scale);
	private static readonly Vector3[] Contacts={new(0,.005f,0),new(-.48f,.0165f,.08f),new(.46f,.0165f,.06f),new(-.30f,.0165f,-.35f),new(.28f,.0165f,-.33f)};
	private readonly Rest root;
	private readonly Rest[] children;
	public Vector3 AuthoredScale=>root.Scale;

	public SlimeCombatVisual(Entity entity)
	{
		if(!entity.IsValid)throw new ArgumentException("Slime root must be valid.",nameof(entity));
		root=Capture(entity);
		if(!ValidBase(root.Position,root.EulerDegrees,root.Scale))throw new ArgumentException("Slime authored transform must be finite and nonsingular.",nameof(entity));
		children=new Rest[entity.ChildCount];
		for(int i=0;i<children.Length;i++)children[i]=Capture(entity.GetChild(i));
	}

	private static Rest Capture(Entity entity)=>new(entity,entity.Position,entity.EulerDegrees,entity.Scale);
	private static bool Finite(Vector3 value)=>float.IsFinite(value.X)&&float.IsFinite(value.Y)&&float.IsFinite(value.Z);
	private static bool ValidBase(Vector3 position,Vector3 euler,Vector3 scale)=>Finite(position)&&Finite(euler)&&Finite(scale)&&scale.X>.0001f&&scale.Y>.0001f&&scale.Z>.0001f;
	private static float Smooth(float value){value=Math.Clamp(value,0,1);return value*value*(3-2*value);}

	public bool Apply(Vector3 groundedPosition,Vector3 groundedEuler,Vector3 target,double sampleTick,Timing timing,Func<Vector3,GroundContact?> ground)
	{
		if(!root.Entity.IsValid)return false;
		if(!TryCalculate(groundedPosition,groundedEuler,root.Scale,target,sampleTick,timing,ground,out Pose pose))
		{
			// A missing edge contact must not leave the last lunge or flattened
			// pose stuck on screen. The caller already supplied a grounded base.
			if(ValidBase(groundedPosition,groundedEuler,root.Scale))root.Entity.SetTransform(groundedPosition,groundedEuler,root.Scale);
			return false;
		}
		root.Entity.SetTransform(pose.Position,pose.EulerDegrees,pose.Scale);
		return true;
	}

	public void Reset()
	{
		if(root.Entity.IsValid)root.Entity.SetTransform(root.Position,root.EulerDegrees,root.Scale);
		// Preserve exact original child TRS even after an interrupted lifecycle.
		// No per-frame child writes: those would compete with subtree propagation.
		foreach(Rest child in children)if(child.Entity.IsValid)child.Entity.SetTransform(child.Position,child.EulerDegrees,child.Scale);
	}

	public static bool TryCalculate(Vector3 groundedPosition,Vector3 groundedEuler,Vector3 authoredScale,Vector3 target,double sampleTick,Timing timing,Func<Vector3,GroundContact?> ground,out Pose pose)
	{
		pose=default;
		if(!ValidBase(groundedPosition,groundedEuler,authoredScale)||!double.IsFinite(sampleTick)||ground==null)return false;
		Vector3 deformation=Vector3.One;float lunge=0;
		if(!timing.Alive)
		{
			// First observing an already-dead actor has no death epoch to replay.
			float age=timing.DeathTick==0 ? 1.2f : (float)Math.Clamp((sampleTick-timing.DeathTick)/20,0,1.2);
			deformation=Vector3.Lerp(Vector3.One,new(.72f,.16f,.72f),Smooth(age/1.2f));
		}
		else if(timing.Attacking&&timing.StartTick<timing.ImpactTick&&timing.ImpactTick<timing.RecoveryEndTick&&timing.RecoveryEndTick-timing.StartTick<=200&&sampleTick>=timing.StartTick&&sampleTick<timing.RecoveryEndTick)
		{
			if(sampleTick<=timing.ImpactTick)
			{
				float progress=(float)((sampleTick-timing.StartTick)/(timing.ImpactTick-timing.StartTick));
				if(progress<=.6f)deformation=Vector3.Lerp(Vector3.One,new(1.12f,.78f,1.12f),Smooth(progress/.6f));
				else
				{
					float release=Smooth((progress-.6f)/.4f);
					deformation=Vector3.Lerp(new(1.12f,.78f,1.12f),new(.96f,1.12f,.96f),release);lunge=.18f*release;
				}
			}
			else
			{
				float progress=(float)((sampleTick-timing.ImpactTick)/(timing.RecoveryEndTick-timing.ImpactTick));
				deformation=Vector3.Lerp(new(.96f,1.12f,.96f),Vector3.One,Smooth(progress));
				lunge=.18f*(1-Smooth(progress/.45f));
			}
		}
		if(deformation==Vector3.One&&lunge==0)
		{
			pose=new(groundedPosition,groundedEuler,authoredScale);return true;
		}
		Vector3 position=groundedPosition;
		if(lunge>0&&Finite(target))
		{
			Vector2 direction=new(target.X-groundedPosition.X,target.Z-groundedPosition.Z);
			float length=direction.Length();
			if(float.IsFinite(length)&&length>.0001f)
			{
				direction*=lunge/length;position.X+=direction.X;position.Z+=direction.Y;
			}
		}
		Vector3 scale=authoredScale*deformation;
		if(!Finite(position)||!Finite(scale))return false;
		const float radians=MathF.PI/180;
		Quaternion rotation=Quaternion.CreateFromYawPitchRoll(groundedEuler.Y%360*radians,groundedEuler.X%360*radians,groundedEuler.Z%360*radians);
		float height=float.NegativeInfinity;
		foreach(Vector3 contact in Contacts)
		{
			Vector3 offset=Vector3.Transform(contact*scale,rotation);
			GroundContact? support=ground(new(position.X+offset.X,groundedPosition.Y,position.Z+offset.Z));
			if(support is not GroundContact hit||!Finite(hit.Position)||!Finite(hit.Normal)||hit.Normal.Y<=0||!float.IsFinite(hit.Normal.LengthSquared())||hit.Normal.LengthSquared()<.0001f)return false;
			height=MathF.Max(height,hit.Position.Y-offset.Y);
		}
		// Grounding is a small support correction, never a visual teleport up an
		// unknown cliff when an attack's short lunge crosses a surface boundary.
		if(!float.IsFinite(height)||MathF.Abs(height-groundedPosition.Y)>.4f)return false;
		position.Y=height;pose=new(position,groundedEuler,scale);return true;
	}
}
