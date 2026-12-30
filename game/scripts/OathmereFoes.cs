using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Text.Json;
using AetherCore;

// Every creature listed in the world's "enemies". The first slime and the Mire Warden keep their own quest code.
public sealed partial class OathmereClient
{
	private sealed class Foe
	{
		public required int Id;
		public required string Kind;
		public required Actor Actor;
		public bool Alive,Seen;
		public SurfaceBodyPlacement? Slime;
		public SlimeCombatVisual? SlimeVisual;
	}
	private static readonly Vector3 BeastBody=new(.55f,.45f,.55f);
	private readonly List<Foe> foes=new();
	private bool TryFoe(ulong id,[NotNullWhen(true)] out Foe? foe)
	{
		foreach(Foe candidate in foes)if((ulong)candidate.Id==id){foe=candidate;return true;}
		foe=null;return false;
	}
	private bool EnemyAlive(int id)=>id==slimeId ? slimeAlive : id==wardenId ? WardenAlive : TryFoe((ulong)id,out Foe? foe) && foe.Alive;
	private bool DescribeFoe(int id,out string title,out string description,out bool alive)
	{
		title=description="";alive=false;
		if(!TryFoe((ulong)id,out Foe? foe) || !foe.Alive && !foe.Actor.Entity.ActiveInHierarchy)return false;
		alive=foe.Alive;title=alive ? foe.Actor.Name : foe.Actor.Name+" remains";
		description=!alive ? "It will not stay down for long." : foe.Kind switch
		{
			"rat"=>"Mange and mud over too many teeth. Its hide can be cured.","hound"=>"Gone blind in the dark, but it hears you. Its hide makes strong leather.",
			"boar"=>"Something is growing in it. The hide is thick and the temper is worse.","wight"=>"One of the crew the hill kept, still in the company's mail.",
			"ghoul"=>"It wears what is left of a quarryman.",_=>"A restless thing from the mire."
		};
		return true;
	}
	private void ReadFoes(JsonElement root)
	{
		if(!root.TryGetProperty("enemies",out JsonElement enemies))return;
		foreach(JsonElement value in enemies.EnumerateArray())
		{
			int id=Integer(value,"id");string kind=Text(value,"kind");
			if(id<=0 || id==guideId || id==slimeId || TryFoe((ulong)id,out _))throw new JsonException("Invalid enemy identity.");
			Foe foe=new(){Id=id,Kind=kind,Actor=Spawn(Text(value,"prefab"),Position(value),Text(value,"name"))};
			foe.Actor.Facing=id*73%360;foe.Actor.Entity.EulerDegrees=new(0,foe.Actor.Facing,0);foe.Actor.Entity.SetActive(false);
			if(kind=="slime"){foe.Slime=SlimePlacement();foe.SlimeVisual=new(foe.Actor.Entity);}
			foes.Add(foe);
		}
	}
	private void ReadFoeSnapshot(JsonElement enemies,int tick)
	{
		foreach(Foe foe in foes)foe.Alive=foe.Seen=false;
		foreach(JsonElement enemy in enemies.EnumerateArray())
		{
			if(!TryFoe((ulong)Integer(enemy,"id"),out Foe? foe))continue;
			Actor actor=foe.Actor;foe.Seen=actor.EnemyPresent=true;foe.Alive=enemy.GetProperty("alive").GetBoolean();
			actor.Hp=Integer(enemy,"hp");actor.MaxHp=Integer(enemy,"maxHp");actor.Target=Position(enemy);
			ObserveCombat(actor,tick,foe.Alive,enemy);
		}
		foreach(Foe foe in foes)if(!foe.Seen)ResetEnemyCombatInterest(foe.Actor);
	}
	private static SurfaceBodyPlacement SlimePlacement()=>new(new(0,.005f,0),new(-.48f,.0165f,.08f),new(.46f,.0165f,.06f),new(-.30f,.0165f,-.35f),new(.28f,.0165f,-.33f));
	private SlimeCombatVisual.Timing CombatTiming(Actor actor)
	{
		CombatPoseSample frame=actor.CombatFrame;MeleeCycle melee=frame.Melee;
		return new(frame.Alive,frame.DeathTick,frame.Alive && melee.IsActiveAt(presentationTime.Tick),melee.StartTick,melee.ImpactTick,melee.RecoveryEndTick);
	}
	private void UpdateFoes(float deltaTime,float simulationDeltaTime)
	{
		foreach(Foe foe in foes)
		{
			Actor actor=foe.Actor;SampleCombat(actor);
			bool shown=EnemyCombatVisible(actor,foe.Alive);actor.Entity.SetActive(shown);
			if(shown)
			{
				if(actor.Animation!=null){actor.Entity.Position=actor.Target;UpdateAnimation(actor,deltaTime,Vector3.Zero,false,simulationDeltaTime);}
				else PoseFoe(foe,deltaTime);
			}
			else foe.Slime?.Reset();
			actor.Label.Track(actor.Target+Vector3.UnitY*(actor.Animation!=null ? 2.4f : 1.6f),WorldLabelsVisible && !CombatPlateVisible(foe.Id) && HudLayout.ShowWorldLabel(foe.Id,hoverTarget,CurrentAction=="attack" && ShowTarget(foe.Id,actor.Target)) ? EnemyHealthLabel(actor,foe.Alive,actor.Name) : "");
		}
	}
	private void PoseFoe(Foe foe,float deltaTime)
	{
		Actor actor=foe.Actor;SlimeCombatVisual.Timing timing=actor.CombatObserved ? CombatTiming(actor) : new(true,0,false,0,0,0);
		Vector3 target=CombatActor(actor.CombatFrame.Melee.Target)?.Entity.Position ?? actor.Target;
		if(foe.Slime!=null)
		{
			if(foe.Slime.Step(actor.Target,deltaTime,groundingContact ??= SampleGroundContact))foe.SlimeVisual!.Apply(foe.Slime.Position,foe.Slime.EulerDegrees,target,presentationTime.Tick,timing,groundingContact);
			return;
		}
		Vector2 direction=new(target.X-actor.Target.X,target.Z-actor.Target.Z);
		if(timing.Attacking && direction.LengthSquared()>.0001f)actor.Facing=CharacterAnimationState.Facing(actor.Facing,MathF.Atan2(direction.X,direction.Y)*180/MathF.PI,deltaTime);
		CreatureCombatVisual.Pose pose=CreatureCombatVisual.Calculate(actor.Target,actor.Facing,foe.Kind switch {"boar"=>.30f,"hound"=>.22f,_=>.16f},presentationTime.Tick,timing);
		actor.Entity.SetTransform(pose.Position,pose.EulerDegrees,pose.Scale);
	}
	private void DestroyFoes()
	{
		foreach(Foe foe in foes){foe.Actor.Label.Destroy();DestroyOwned(foe.Actor.Entity);}
		foes.Clear();
	}
}
