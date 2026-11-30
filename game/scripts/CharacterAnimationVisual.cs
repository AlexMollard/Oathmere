using System;
using System.Collections.Generic;
using AetherCore;

// Uses only the public gameplay SDK; every skinned mesh/tool has its own animator.
public sealed class CharacterAnimationVisual
{
	private sealed class Animator
	{
		public required Entity Entity;
		public string Name="";
		public readonly CharacterClipSelection Selection=new();
		public readonly int[] Clips={-1,-1,-1,-1,-1,-1,-1,-1,-1,-1};
		public int Count;
		public bool Active=true;
		public float Speed=-1;
		public float Cadence=1;
	}
	private static readonly string[] Names={"Idle","Walk","Chop","Mine","Attack","Hit","Run","Work","Hammer","Death"};
	private readonly Entity root;
	private readonly IReadOnlySet<string>? bodyParts;
	private readonly Func<string,bool>? partVisible;
	private readonly List<Animator> animators=new();
	private float retry;
	private Animator? model;
	public int Transitions { get; private set; }
	public int Clip => model==null || model.Count<=0 ? -1 : Animation.CurrentClip(model.Entity);
	public int ClipCount => model?.Count ?? 0;
	public float Time => model==null || model.Count<=0 ? -1 : Animation.GetTime(model.Entity);
	public float Speed => model?.Cadence ?? 0;
	public uint ModelId => model?.Entity.Id ?? 0;
	public Entity Model => model?.Entity ?? default!;

	public CharacterAnimationVisual(Entity entity,IReadOnlySet<string>? bodyParts=null,Func<string,bool>? partVisible=null)
	{
		root=entity;
		this.bodyParts=bodyParts;this.partVisible=partVisible;
		Discover(root);
	}

	private void Discover(Entity entity)
	{
		if(animators.Count>=128) return;
		string name=entity.Name;
		if(name=="Model" || bodyParts?.Contains(name)==true || name.StartsWith("Tool",StringComparison.Ordinal))
		{
			Animator item=new() {Entity=entity,Name=name};
			animators.Add(item);
			if(name=="Model") model=item;
			else if(model==null && bodyParts?.Contains(name)==true)model=item;
			else if(name.StartsWith("Tool",StringComparison.Ordinal)) { MeshRenderer.SetVisible(entity,false); item.Active=false; }
		}
		for(int i=0;i<entity.ChildCount;i++) Discover(entity.GetChild(i));
	}

	public void Step(float deltaTime,CharacterPose pose,float movementSpeed,string heldTool,float simulationDeltaTime=-1,float authoredTime=float.NaN)
	{
		float multiplier=PresentationFrameClock.AnimationMultiplier(deltaTime,simulationDeltaTime);
		retry-=MathF.Max(0,deltaTime);
		if(retry<=0)
		{
			if(animators.Count==0) Discover(root);
			foreach(Animator animator in animators)
			{
				int count=Animation.ClipCount(animator.Entity);
				if(count<=0 || count==animator.Count && animator.Clips[(int)pose]>=0 && animator.Clips[(int)CharacterPose.Idle]>=0) continue;
				animator.Count=count;
				for(int i=0;i<Names.Length;i++) animator.Clips[i]=Animation.Find(animator.Entity,Names[i]);
			}
			retry=.4f;
		}
		foreach(Animator animator in animators)
		{
			bool body=animator==model || bodyParts?.Contains(animator.Name)==true;
			bool visible=body ? partVisible?.Invoke(animator.Name) ?? true : animator.Name==heldTool;
			if(animator.Active!=visible) {MeshRenderer.SetVisible(animator.Entity,visible);animator.Active=visible;}
			if(animator.Count<=0) continue;
			int Find(string name) => animator.Clips[Array.IndexOf(Names,name)];
			int clip=animator.Selection.Transition(pose,Find);
			if(clip>=0)
			{
				float duration=pose==CharacterPose.Hit ? .07f : .18f;
				Animation.CrossFade(animator.Entity,clip,multiplier>0 ? duration/multiplier : duration);
				if(animator==model) Transitions++;
			}
			// Hidden tools keep ticking, including both sides of an in-flight crossfade.
			animator.Cadence=pose==CharacterPose.Run ? CharacterAnimationState.RunSpeed(movementSpeed) : pose==CharacterPose.Walk ? CharacterAnimationState.WalkSpeed(movementSpeed) : 1;
			float speed=float.IsFinite(authoredTime) ? 0 : animator.Cadence*multiplier;
			if(MathF.Abs(animator.Speed-speed)>.025f)
			{
				Animation.SetPlaybackSpeed(animator.Entity,speed);animator.Speed=speed;
			}
			if(float.IsFinite(authoredTime))Animation.SetTime(animator.Entity,MathF.Max(0,authoredTime));
		}
	}
}
