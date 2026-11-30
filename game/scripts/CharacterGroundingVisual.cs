using System;
using System.Collections.Generic;
using System.Numerics;
using AetherCore;

// One pose sample and one solver per actor, shared by clothing and held meshes.
// This changes presentation only; server-authoritative entity positions stay intact.
public sealed class CharacterGroundingVisual
{
	private readonly Entity root;
	private readonly CharacterAnimationVisual animation;
	private readonly bool creature;
	private FootPlacementAnimator? controller;
	private ReadOnlySpan<Matrix4x4> pose=>controller==null ? default : controller.SampledPose;
	private AvatarFootContactProfile? profile;
	private FootPlacementLeg[] legs=Array.Empty<FootPlacementLeg>();
	private int pelvisJoint;
	private float retry;
	private float diagnosticDelay;
	private int diagnosticSample;
	private readonly Dictionary<int,(Matrix4x4 Inverse,Matrix4x4 Submitted)> diagnosticAnchors=new();
	private readonly Dictionary<(int Joint,int Anchor),Matrix4x4> diagnosticTransforms=new();
	public bool Ready {get;private set;}
	public int OverrideCount {get;private set;}
	public string ContactSummary {get;private set;}="";

	public CharacterGroundingVisual(Entity root,CharacterAnimationVisual animation,bool creature=false)
	{
		this.root=root;this.animation=animation;this.creature=creature;
	}
	public void Configure(AvatarFootContactProfile? contacts)
	{
		if(ReferenceEquals(profile,contacts))return;
		controller?.Clear();profile=contacts;controller=null;retry=0;
	}
	public void Reset()
	{
		// Clear owns the existing public SDK contact/override reset primitive.
		// Retain good rig/profile bindings, including the Warden's null profile.
		controller?.Clear();Ready=false;OverrideCount=0;ContactSummary="";
		retry=diagnosticDelay=0;diagnosticSample=0;
		diagnosticAnchors.Clear();diagnosticTransforms.Clear();
	}

	public void Step(float deltaTime,float simulationDeltaTime,CharacterPose activity,Func<Vector3,GroundContact?> ground,bool diagnostics=false)
	{
		bool previous=Ready;
		Ready=false;OverrideCount=0;diagnosticDelay-=MathF.Max(0,deltaTime);
		if(animation.ClipCount<=0)
		{
			ContactSummary="";if(previous){controller?.Clear();}return;
		}
		Entity model=animation.Model;
		if(controller==null)
		{
			retry-=MathF.Max(0,deltaTime);
			if(retry>0)return;
			retry=.5f;
			int Joint(string name)=>Animation.FindJoint(model,name);
			int pelvis=Joint("pelvis");
			FootPlacementSoleVertex[]? Resolve(AvatarFootInfluence[][]? vertices)
			{
				if(vertices==null || vertices.Length==0)return null;
				FootPlacementSoleVertex[] output=new FootPlacementSoleVertex[vertices.Length];
				for(int i=0;i<vertices.Length;i++)
				{
					FootPlacementInfluence[] influences=new FootPlacementInfluence[vertices[i].Length];
					for(int j=0;j<influences.Length;j++)
					{
						AvatarFootInfluence source=vertices[i][j];int joint=Joint(source.Joint),anchor=Joint(source.Anchor);
						if(joint<0 || anchor<0)return null;
						influences[j]=new(joint,source.Position,source.Weight,anchor);
					}
					output[i]=new(influences);
				}
				return output;
			}
			FootPlacementLeg Leg(string side)
			{
				bool left=side=="l";float height=profile==null ? creature ? .144f : .0923f : left ? profile.LeftSoleHeight : profile.RightSoleHeight;
				// Weighted vertices describe the complete sole; rigid samples are a fallback.
				FootPlacementSoleVertex[]? vertices=Resolve(left ? profile?.LeftVertices : profile?.RightVertices);
				return new(Joint("thigh_"+side),Joint("calf_"+side),Joint("foot_"+side),Joint("ball_"+side),height)
				{
					SolePoints=vertices==null ? (left ? profile?.Left : profile?.Right) : null,
					SoleVertices=vertices
				};
			}
			FootPlacementLeg left=Leg("l"),right=Leg("r");
			if(pelvis<0 || left.Hip<0 || left.Knee<0 || left.Ankle<0 || right.Hip<0 || right.Knee<0 || right.Ankle<0)
			{
				Animation.SetPoseOverrides(root,ReadOnlySpan<JointPoseOverride>.Empty);return;
			}
			controller=new(root,model,new(pelvis,left,right){MaximumStep=creature ? .32f : .4f,MaximumPelvisOffset=creature ? .16f : .22f});
			pelvisJoint=pelvis;
			legs=new[]{left,right};
		}
		float advance=float.IsFinite(simulationDeltaTime) ? Math.Clamp(simulationDeltaTime,0,1) : 0;
		if(!controller.Update(deltaTime,advance,ground,activity!=CharacterPose.Death))
		{
			ContactSummary="";return;
		}
		ReadOnlySpan<JointPoseOverride> offsets=controller.Overrides;
		OverrideCount=offsets.Length;Ready=true;
		if(diagnostics && diagnosticDelay<=0){DescribeContacts(pose.Length,controller.ModelToWorld,offsets,ground);diagnosticDelay=.2f;}
	}

	private void DescribeContacts(int count,Matrix4x4 modelToWorld,ReadOnlySpan<JointPoseOverride> offsets,Func<Vector3,GroundContact?> ground)
	{
		diagnosticAnchors.Clear();diagnosticTransforms.Clear();
		float scale=Vector3.TransformNormal(Vector3.UnitY,modelToWorld).Length();
		string summary=FormattableString.Invariant($"sample={++diagnosticSample};");
		for(int index=0;index<legs.Length;index++)
		{
			FootPlacementLeg leg=legs[index];
			Matrix4x4 ankle=SubmittedJoint(leg.Ankle,leg,offsets);bool corrected=false;
			foreach(JointPoseOverride offset in offsets)if(offset.Joint==leg.Ankle){corrected=true;break;}
			Vector3 worldAnkle=(ankle*modelToWorld).Translation;
			Vector3 baseAnkle=(pose[leg.Ankle]*modelToWorld).Translation;
			float lift=MathF.Max(0,baseAnkle.Y-modelToWorld.Translation.Y-leg.SoleHeight*scale);
			GroundContact? ankleHit=ground(worldAnkle);
			float clearance=ankleHit is GroundContact contact ? worldAnkle.Y-contact.Position.Y-leg.SoleHeight*scale : float.NaN;
			Vector3 toe=worldAnkle;
			if(leg.Toe>=0 && leg.Toe<count && Matrix4x4.Invert(pose[leg.Ankle],out Matrix4x4 inverse))
			{
				toe=(pose[leg.Toe]*inverse*ankle*modelToWorld).Translation;
				diagnosticAnchors[leg.Ankle]=(inverse,ankle);
			}
			GroundContact? toeHit=ground(toe);
			float toeClearance=toeHit is GroundContact toeContact ? toe.Y-toeContact.Position.Y : float.NaN;
			float minimum=float.PositiveInfinity,supportHeight=float.NaN;Vector3 support=default;
			if(leg.SoleVertices is FootPlacementSoleVertex[] vertices)foreach(FootPlacementSoleVertex vertex in vertices)
			{
				Vector3 world=Vector3.Zero;
				foreach(FootPlacementInfluence influence in vertex.Influences)
				{
					var key=(influence.Joint,influence.Anchor);
					if(!diagnosticTransforms.TryGetValue(key,out Matrix4x4 transform))
					{
						if(!diagnosticAnchors.TryGetValue(influence.Anchor,out var anchor))
						{
							if(!Matrix4x4.Invert(pose[influence.Anchor],out Matrix4x4 inverseAnchor))continue;
							anchor=(inverseAnchor,SubmittedJoint(influence.Anchor,leg,offsets));
							diagnosticAnchors[influence.Anchor]=anchor;
						}
						transform=pose[influence.Joint]*anchor.Inverse*anchor.Submitted*modelToWorld;
						diagnosticTransforms.Add(key,transform);
					}
					world+=Vector3.Transform(influence.Position,transform)*influence.Weight;
				}
				if(ground(world) is GroundContact hit && world.Y-hit.Position.Y<minimum){minimum=world.Y-hit.Position.Y;support=world;supportHeight=hit.Position.Y;}
			}
			else if(leg.SolePoints is Vector3[] solePoints)foreach(Vector3 point in solePoints)
			{
				Vector3 world=Vector3.Transform(point,ankle*modelToWorld);
				if(ground(world) is GroundContact hit && world.Y-hit.Position.Y<minimum){minimum=world.Y-hit.Position.Y;support=world;supportHeight=hit.Position.Y;}
			}
			summary+=FormattableString.Invariant($"{(index==0 ? "L" : "R")}:corrected={corrected},lift={lift:0.0000},ankle={worldAnkle.X:0.0000}/{worldAnkle.Y:0.0000}/{worldAnkle.Z:0.0000},clearance={clearance:0.0000},toe={toe.X:0.0000}/{toe.Y:0.0000}/{toe.Z:0.0000},toeClearance={toeClearance:0.0000},soleMin={minimum:0.0000},support={support.X:0.0000}/{support.Y:0.0000}/{support.Z:0.0000},supportGround={supportHeight:0.0000};");
		}
		ContactSummary=summary;
	}
	private Matrix4x4 SubmittedJoint(int joint,FootPlacementLeg leg,ReadOnlySpan<JointPoseOverride> offsets)
	{
		foreach(JointPoseOverride offset in offsets)if(offset.Joint==joint)return offset.Transform;
		if(joint==pelvisJoint)return pose[joint];
		int parent=joint==leg.Hip ? pelvisJoint : joint==leg.Knee ? leg.Hip : leg.Knee;
		return Matrix4x4.Invert(pose[parent],out Matrix4x4 inverse) ? pose[joint]*inverse*SubmittedJoint(parent,leg,offsets) : pose[joint];
	}
}
