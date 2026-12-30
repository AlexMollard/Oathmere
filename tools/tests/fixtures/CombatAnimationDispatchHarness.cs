using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using AetherCore;

OathmereClient.RunChecks();

public sealed class OathmereClient
{
	public static void RunChecks()
	{
		static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
		static JsonElement Source(ulong death,ulong hit,int damage)=>JsonDocument.Parse("{\"id\":1000,\"melee\":{\"phase\":\"idle\",\"target\":0,\"sequence\":0,\"startTick\":0,\"impactTick\":0,\"recoveryEndTick\":0,\"outcome\":\"none\",\"damage\":0},\"lastDeathTick\":"+death+",\"hit\":{\"tick\":"+hit+",\"damage\":"+damage+"}}").RootElement.Clone();
		var recoveryClient=new OathmereClient();recoveryClient.PlayerId=1000;recoveryClient.presentationTime.Tick=100;
		Actor life=new(){Player=true,Hp=100,Target=new(2,0,2)};recoveryClient.actors[1000]=life;
		life.Positions.Observe(100,life.Target);recoveryClient.ObserveCombat(life,100,true,Source(0,0,0));
		life.Hp=4;life.Positions.Observe(101,life.Target);recoveryClient.ObserveCombat(life,101,true,Source(0,101,96));
		life.Motion.ObserveSnapshot(100,100,"idle");life.Motion.ObserveSnapshot(101,4,"idle");life.Motion.Step(.01f,Vector3.Zero,"");
		recoveryClient.combatBadges.Add(new(){Target=1000,StartTick=101,EndTick=125,Active=true});
		recoveryClient.combatBadges.Add(new(){Target=2000,StartTick=101,EndTick=125,Active=true});
		recoveryClient.combatBadges.Add(new(){Target=1000,StartTick=104,EndTick=128,Active=true});
		Vector3 spawn=new(.5f,0,-.5f);life.Hp=100;life.Target=spawn;life.Positions.Observe(103,spawn);recoveryClient.ObserveCombat(life,103,true,Source(102,102,4));
		Check(life.Positions.Sample(100).Position==spawn,"short recovery teleport retains pre-life movement history");
		recoveryClient.SampleCombat(life);recoveryClient.UpdateAnimation(life,.05f,Vector3.Zero,true,.05f);recoveryClient.DrainCombat(life,true);
		Check(life.CombatFrame.Hp==100&&life.CombatFrame.Tick==103,"spawn displays pre-recovery HP instead of the exact recovered snapshot");
		Check(life.Animation!.Pose==CharacterPose.Idle&&float.IsNaN(life.Animation.Authored)&&life.Animation.Resets==1,"recovery does not immediately reset the stale hit/swing visual once");
		Check(recoveryClient.recoveryNotice.Count==1&&!recoveryClient.combatBadges[0].Active,"recovery cue or stale victim badge does not share the discontinuity");
		Check(recoveryClient.combatBadges[1].Active,"recovery cleared another victim's badge");
		Check(recoveryClient.combatBadges[2].Active,"recovery cleared a later-life victim badge");
		recoveryClient.presentationTime.Tick=102;recoveryClient.SampleCombat(life);recoveryClient.DrainCombat(life,true);
		Check(life.CombatFrame.Tick==103&&recoveryClient.CombatHitsShown==0&&recoveryClient.recoveryNotice.Count==1&&life.Animation.Resets==1,"fatal pending impact replays at spawn or recovery repeats");
		recoveryClient.ShowImpact(new(1000,90,101,8,"hit"));recoveryClient.ShowImpact(new(1000,90,101,0,"miss"));Check(recoveryClient.CombatHitsShown==0&&recoveryClient.CombatMissesShown==0,"legacy attacker impact bypasses victim recovery boundary");
		life.Hp=92;life.Positions.Observe(104,spawn);recoveryClient.ObserveCombat(life,104,true,Source(102,104,8));
		recoveryClient.presentationTime.Tick=101;recoveryClient.SampleCombat(life);Check(life.CombatFrame.Tick==103&&life.CombatFrame.Hp==100,"recovered actor time rewinds while global catches up");
		recoveryClient.presentationTime.Tick=104;recoveryClient.SampleCombat(life);recoveryClient.DrainCombat(life,true);
		Check(life.CombatFrame.Hp==92&&recoveryClient.CombatHitsShown==1,"legitimate post-recovery damage was suppressed");
		Actor firstInterest=new(){Player=true,Hp=100};recoveryClient.ObserveCombat(firstInterest,110,true,Source(102,102,4));recoveryClient.SampleCombat(firstInterest);recoveryClient.DrainCombat(firstInterest,true);
		Check(firstInterest.Animation!.Resets==0&&recoveryClient.recoveryNotice.Count==1,"historical first-interest recovery replays reset/cue");
		Actor normal=new(){Player=true,Hp=100};recoveryClient.ObserveCombat(normal,200,true,Source(0,0,0));normal.Hp=92;recoveryClient.ObserveCombat(normal,203,true,Source(0,203,8));
		recoveryClient.presentationTime.Tick=200;recoveryClient.SampleCombat(normal);Check(normal.CombatFrame.Hp==100,"normal player damage lost its delayed presentation clock");
		recoveryClient.presentationTime.Tick=203;recoveryClient.SampleCombat(normal);Check(normal.CombatFrame.Hp==92,"normal delayed impact HP did not advance");
		Actor creature=new(){Hp=4};recoveryClient.ObserveCombat(creature,200,true,Source(0,0,0));creature.Hp=0;recoveryClient.ObserveCombat(creature,203,false,Source(0,203,4));
		recoveryClient.presentationTime.Tick=200;recoveryClient.SampleCombat(creature);Check(creature.CombatFrame.Alive&&creature.CombatFrame.Hp==4,"enemy corpse clock changed with player recovery");
		recoveryClient.presentationTime.Tick=203;recoveryClient.SampleCombat(creature);Check(!creature.CombatFrame.Alive&&creature.CombatFrame.DeathTick==203,"enemy corpse death epoch changed");
		Actor batched=new(){Player=true,Hp=4,Target=new(2,0,2)};batched.Positions.Observe(300,batched.Target);recoveryClient.ObserveCombat(batched,300,true,Source(0,0,0));
		batched.Hp=100;batched.Target=spawn;batched.Positions.Observe(303,spawn);recoveryClient.ObserveCombat(batched,303,true,Source(302,302,4));
		Vector3 moved=spawn+Vector3.UnitX;batched.Hp=92;batched.Target=moved;batched.Positions.Observe(304,moved);recoveryClient.ObserveCombat(batched,304,true,Source(302,304,8));
		recoveryClient.presentationTime.Tick=300;recoveryClient.SampleCombat(batched);
		Check(batched.CombatFrame.Tick==303&&batched.CombatFrame.Hp==100&&batched.Positions.Sample(batched.CombatFrame.Tick).Position==spawn,"packet batch recovery floor incorrectly selects later damage or movement");
		var client=new OathmereClient();client.presentationTime.Tick=110;
		MeleeCycle cycle=new("recovery",202,100,100,109,132,"hit",10);
		Actor remote=new(){Player=true,CombatObserved=true,CombatFrame=new(110,100,100,true,"attack",cycle,0),Action="attack"};remote.Motion.ObserveSnapshot(110,100,"attack");
		client.UpdateAnimation(remote,.05f,Vector3.Zero,false,.05f);
		Check(remote.Animation!.Pose==CharacterPose.Attack&&remote.Animation.Tool=="ToolSword","unknown private remote equipment must retain public generic attack, never infer unarmed");
		foreach(var family in new[]{("sword","ToolSword"),("axe","ToolAxe"),("pickaxe","ToolPickaxe"),("unarmed",""),("body",""),("bow","ToolBow")})
		{
			Actor publicActor=new(){Player=true,CombatObserved=true,CombatFrame=new(110,100,100,true,"attack",cycle with{Style=family.Item1},0),Action="attack"};publicActor.Motion.ObserveSnapshot(110,100,"attack");
			client.UpdateAnimation(publicActor,.05f,Vector3.Zero,false,.05f);
			Check(publicActor.Animation!.Pose==(family.Item1 switch{"unarmed"=>CharacterPose.UnarmedAttack,"bow"=>CharacterPose.Shoot,_=>CharacterPose.Attack})&&publicActor.Animation.Tool==family.Item2,"public style selects actual attack family and tool without private equipment: "+family.Item1);
		}
		Check(client.flights==1,"only the bow sends an arrow");
		Check(!CharacterAnimationState.StringDrawn(.2f)&&CharacterAnimationState.StringDrawn(.5f)&&!CharacterAnimationState.StringDrawn(.82f),"the drawn bow shows from nock to release");
		Actor localEmpty=new(){Player=true,CombatObserved=true,CombatFrame=new(110,100,100,true,"attack",cycle,0),Action="attack"};localEmpty.Motion.ObserveSnapshot(110,100,"attack");
		client.UpdateAnimation(localEmpty,.05f,Vector3.Zero,true,.05f);Check(localEmpty.Animation!.Pose==CharacterPose.UnarmedAttack&&localEmpty.Animation.Tool=="","known local empty equipment retains unarmed fallback for legacy descriptor");
		Actor moving=new(){Player=true,CombatObserved=true,CombatFrame=new(110,100,100,true,"move",cycle,0),Action="move"};moving.Motion.ObserveSnapshot(110,100,"move");moving.Equipment["weapon"]="bronze_sword";
		client.UpdateAnimation(moving,.05f,new(2.6f,0,0),true,.05f);
		Check(moving.Animation!.Pose==CharacterPose.Walk&&float.IsNaN(moving.Animation.Authored),"walking through latched recovery must not seek attack time or stop its playback");
		Actor recovering=new(){Player=true,CombatObserved=true,Action="idle"};
		using var empty=JsonDocument.Parse("{\"id\":1000,\"melee\":{\"phase\":\"idle\",\"target\":0,\"sequence\":0,\"startTick\":0,\"impactTick\":0,\"recoveryEndTick\":0,\"outcome\":\"none\",\"damage\":0},\"lastDeathTick\":0}");
		recovering.Combat.Observe(100,100,100,true,"attack",empty.RootElement);recovering.Combat.Observe(101,10,100,true,"attack",empty.RootElement);
		recovering.Motion.ObserveSnapshot(100,100,"attack");recovering.Motion.ObserveSnapshot(101,10,"attack");recovering.Motion.Step(.01f,Vector3.Zero,"");
		using var died=JsonDocument.Parse(empty.RootElement.GetRawText().Replace("\"lastDeathTick\":0","\"lastDeathTick\":102"));recovering.Combat.Observe(102,100,100,true,"idle",died.RootElement);
		client.presentationTime.Tick=102;client.SampleCombat(recovering);client.UpdateAnimation(recovering,.05f,Vector3.Zero,true,.05f);
		Check(recovering.Animation!.Pose==CharacterPose.Idle,"authoritative instant respawn clears pending predeath Hit before selecting the new pose");
		client.SampleCombat(recovering);Check(recovering.RecoveryEpoch==102,"recovery epoch is consumed once independently of feedback queue");
		Check(recovering.Combat.TryTakeRecovery(102,out ulong recovery)&&recovery==102,"pose reset leaves the authoritative UI recovery event available");
		Actor retained=new(){Player=true,CombatObserved=true,CombatFrame=new(111,100,100,true,"idle",cycle with{Style="sword"},0,110),Action="idle"};retained.Motion.ObserveSnapshot(111,100,"idle");client.presentationTime.Tick=111;
		client.UpdateAnimation(retained,.05f,Vector3.Zero,true,.05f);
		Check(retained.Animation!.Pose==CharacterPose.Idle&&float.IsNaN(retained.Animation.Authored)&&retained.Animation.Tool=="","respawn must not reactivate a retained predeath resolved swing or its tool pose");
		MeleeCycle afterRecovery=new("windup",202,120,120,129,152,"none",0,"sword");retained.CombatFrame=new(121,100,100,true,"attack",afterRecovery,0,110);retained.Action="attack";retained.Motion.ObserveSnapshot(121,100,"attack");retained.Equipment["weapon"]="bronze_sword";client.presentationTime.Tick=121;
		client.UpdateAnimation(retained,.05f,Vector3.Zero,true,.05f);
		Check(retained.Animation.Pose==CharacterPose.Attack&&float.IsFinite(retained.Animation.Authored)&&retained.Animation.Tool=="ToolSword","a legitimate new post-recovery attack cycle still starts normally");
		Actor boss=new(){CombatObserved=true,CombatFrame=new(106,80,80,true,"idle",MeleeCycle.Idle,0),Action="idle"};boss.Motion.ObserveSnapshot(106,80,"idle");client.warden=boss;client.wardenCombat=new();client.presentationTime.Tick=106;
		client.UpdateAnimation(boss,.05f,Vector3.Zero,false,.05f);
		Check(boss.Animation!.Pose==CharacterPose.Attack&&boss.Animation.Authored==.2f,"Slam body samples delayed presentation time rather than current urgent cue time");
		Console.WriteLine("Actual combat animation/sample dispatch: unknown remote gear, moving recovery, exact recovery reset and delayed Slam body passed.");
	}
	private sealed class Actor
	{
		public Entity Entity=new();public Vector3 Target;public int Hp=100,MaxHp=100;public string Action="idle",NpcWorkKind="";public bool Player,CombatObserved;
		public ulong RecoveryEpoch;public int CombatTick=-1;public readonly AuthoritativeMotion Positions=new();public float Facing;public float? TurnTo;public readonly CharacterAnimationState Motion=new();public readonly ActorCombatTimeline Combat=new();public CombatPoseSample CombatFrame;
		public readonly Dictionary<string,string> Equipment=new();public FakeAnimation? Animation=new();public FakeGrounding? Grounding;public readonly Conversation Conversation=new();public HeldGear? Avatar;
	}
	private sealed class HeldGear{public void Hold(string tool,string item,bool working){}}private string HeldItem(Actor actor,string tool,bool local)=>"";
	private sealed class FakeAnimation
	{
		public CharacterPose Pose;public float Authored;public string Tool="";public int Resets;public void Reset()=>Resets++;public int ClipCount=>11;public int Clip=0,Transitions=0;public float Time=>Authored;public float Speed=>1;public uint ModelId=>1;
		public void Step(float dt,CharacterPose pose,float speed,string tool,float sim,float authored){Pose=pose;Authored=authored;Tool=tool;}
	}
	private sealed class FakeGrounding{public bool Ready=>false;public int OverrideCount=>0;public string ContactSummary=>"";public void Reset(){}public void Step(float dt,float sim,CharacterPose pose,Func<Vector3,GroundContact?> ground,bool diagnostics){}}
	private sealed class Conversation{public Vector3 Direction(Vector3 p,string action)=>Vector3.Zero;}
	private sealed class Resource{public string Kind="";public Vector3 Position;public float GatherReach;}
	private sealed class Station{public int Id;public Vector3 Position;}
	private sealed class FakeWarden
	{
		public string Phase=>"recovery";public float AnimationTime=>.99f;public bool AimAtTarget=>false;public Vector3 Target=>Vector3.Zero;
		public bool AnimationActiveAt(double tick)=>true;public float AnimationTimeAt(double tick)=>.2f;public double Clock=>0;
	}
	private readonly Dictionary<int,Resource> resourcesById=new();private readonly List<Resource> resources=new();private readonly List<Station> stations=new();private readonly Dictionary<int,Actor> actors=new();
	private Actor guide=new(),slime=new();private Actor? warden;private FakeWarden? wardenCombat;private int ActionTarget,PlayerId,flights;private int LocalWorkTarget()=>ActionTarget;private void UpdateArrow(Actor actor,MeleeCycle shot,double tick,bool shooting){if(shooting)flights++;}
	private sealed class Clock{public double Tick;}private readonly Clock presentationTime=new();
	private int AnimatedActorCount,ReadyAnimatedActorCount,GroundedActorCount,FootIkReadyActors,FootIkOverrideCount,FootIkSolvedActors,RemoteAnimationPlayerId,RemoteAnimationClip,AnimationState,AnimationClip,AnimationClipCount,AnimationTransitions,AnimationHitCount,AnimationModelId;
	private float RemoteAnimationTime,AnimationTime,AnimationSpeed,AnimationFacing,CombatAuthoredTime;private ulong CombatTarget,CombatSequence;private string LocalFootIkSummary="",CreatureFootIkSummary="",CombatPhase="idle",AnimationPose="Idle",RemoteAnimationPose="Idle";
	private Func<Vector3,GroundContact?>? groundingContact;
	private static GroundContact? SampleGroundContact(Vector3 p)=>null;
	private static void ApplyActorAppearance(Actor actor,bool local){}
	private Actor? CombatActor(ulong id)=>id<=int.MaxValue&&actors.TryGetValue((int)id,out var actor)?actor:null;
	private sealed class Notice{public int Count;public void Show(string text)=>Count++;}private readonly Notice recoveryNotice=new();
	private sealed class CombatBadge{public Entity Body=new(),Text=new();public Vector3 Position;public double StartTick,EndTick;public bool Active;public string Value="";public ulong Target;}
	private readonly List<CombatBadge> combatBadges=new();private int CombatHitsShown,CombatMissesShown;private static readonly Vector4 Cream=Vector4.One;
	private static Entity Panel(Vector2 a,float x,float y,float w,float h)=>new();
	private static Entity TextElement(Vector2 a,float x,float y,float w,float h,string text,float size,Vector4 color)=>new();
	/* RECOVERY_HELPERS */
	/* ACTUAL_OBSERVE_COMBAT */
	/* ACTUAL_DRAIN_COMBAT */
	/* ACTUAL_SHOW_IMPACT */
	/* ACTUAL_SAMPLE_COMBAT */
	/* ACTUAL_UPDATE_ANIMATION */
}

namespace AetherCore
{
	public sealed class Entity{public Vector3 Position,EulerDegrees;public bool IsValid=true,Active;public void SetActive(bool active)=>Active=active;}
	public enum UiHAlign{Center}public enum UiVAlign{Middle}
	public static class Ui{public static void SetImageCornerRadius(Entity e,float r){}public static void SetTextAlign(Entity e,UiHAlign h,UiVAlign v){}public static void SetTextWrap(Entity e,bool b){}public static void SetText(Entity e,string s){}public static void SetFontSize(Entity e,float f){}public static void SetImageColor(Entity e,Vector4 c){}}
	public readonly record struct GroundContact(Vector3 Position,Vector3 Normal);
}
