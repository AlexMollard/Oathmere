using System;
using System.Numerics;
using System.Text.Json;

static class CombatTimelineChecks
{
	private static JsonElement Actor(string melee,ulong death=0)=>JsonDocument.Parse("{\"melee\":"+melee+",\"lastDeathTick\":"+death+"}").RootElement.Clone();
	private static string Cycle(ulong start,string phase="windup",string outcome="none",int damage=0,ulong target=202)=>"{\"phase\":\""+phase+"\",\"target\":"+target+",\"sequence\":"+start+",\"startTick\":"+start+",\"impactTick\":"+(start+9)+",\"recoveryEndTick\":"+(start+32)+",\"outcome\":\""+outcome+"\",\"damage\":"+damage+"}";
	private const string Idle="{\"phase\":\"idle\",\"target\":0,\"sequence\":0,\"startTick\":0,\"impactTick\":0,\"recoveryEndTick\":0,\"outcome\":\"none\",\"damage\":0}";
	private static JsonElement Victim(string melee,ulong tick,int damage,ulong id=ulong.MaxValue)=>JsonDocument.Parse("{\"id\":"+id+",\"melee\":"+melee+",\"hit\":{\"tick\":"+tick+",\"damage\":"+damage+"}}").RootElement.Clone();
	public static void Run()
	{
		static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
		static bool Read(string text,out MeleeCycle cycle){using var doc=JsonDocument.Parse(text);return MeleeCycle.TryRead(doc.RootElement,out cycle);}
		Check(Read(Idle,out var idle)&&!idle.IsActiveAt(0),"all-zero idle accepted without an active cycle");
		Check(Read(Cycle(100),out var swing),"bounded windup parsed");
		Check(!swing.IsActiveAt(99)&&swing.IsActiveAt(100)&&swing.IsActiveAt(131.99)&&!swing.IsActiveAt(132),"cycle activity uses exact half-open tick interval");
		Check(MathF.Abs(swing.AuthoredTime(109,.432655f,1.533333f)-.432655f)<.000001f,"authored contact aligns exactly to impact tick");
		Check(swing.AuthoredTime(100,.432655f,1.533333f)==0&&swing.AuthoredTime(132,.432655f,1.533333f)<1.533333f,"authored end clamps before looping endpoint");
		Check(swing.AuthoredTime(double.NaN,.4f,1)==0&&swing.AuthoredTime(110,2,1)==0,"invalid authored time inputs are finite-safe");
		foreach(string bad in new[]{Cycle(100).Replace("109","100"),Cycle(100).Replace("132","301"),Cycle(100).Replace("\"damage\":0","\"damage\":1"),Cycle(100,"recovery","hit",0),Cycle(100).Replace("\"target\":202","\"target\":-1"),Cycle(100).Replace("\"sequence\":100","\"sequence\":101")})Check(!Read(bad,out _),"malformed melee rejected atomically");
		Check(Read(Cycle(100,"idle","cancelled"),out var cancelled)&&!cancelled.IsActiveAt(105),"latched idle cancellation is never an active swing");
		Check(Read(Cycle(100,"idle","hit",10),out var latched)&&latched.IsActiveAt(120),"resolved idle retains ongoing recovery for presentation");
		var timeline=new ActorCombatTimeline();
		Check(timeline.Observe(100,100,100,true,"attack",Actor(Cycle(100))),"first windup accepted");
		Check(timeline.Observe(109,90,100,true,"attack",Actor(Cycle(100,"recovery","hit",10))),"resolved impact accepted");
		Check(timeline.Sample(106).Hp==100&&timeline.Sample(109).Hp==90,"health changes only when delayed presentation reaches snapshot");
		Check(!timeline.TryTakeImpact(108.99,out _)&&timeline.TryTakeImpact(109,out var impact)&&impact.Target==202&&impact.Sequence==100&&impact.Tick==109&&impact.Damage==10&&impact.Outcome=="hit","one authoritative impact releases at contact, never from HP delta");
		Check(!timeline.TryTakeImpact(120,out _),"impact emitted once");
		Check(!timeline.Observe(109,1,100,true,"idle",Actor(Idle))&&timeline.Sample(109).Hp==90,"duplicate snapshot cannot mutate health or action");
		Check(!timeline.Observe(110,1,100,true,"idle",Actor(Cycle(100,"recovery","hit",10,201)))&&timeline.Sample(200).Hp==90,"changed target in same cycle rejected without mutation");
		Check(timeline.Sample(-100).Tick==100&&timeline.Sample(999).Tick==109,"samples clamp without extrapolation");
		Check(timeline.Sample(double.NaN).Tick==109&&!timeline.TryTakeImpact(double.NaN,out _),"nonfinite presentation queries remain safe without emitting events");
		Check(!timeline.Observe(108,1,100,true,"idle",Actor(Idle)),"out-of-order packet cannot rewind accepted actor history");
		Check(!timeline.Observe(110,1,100,true,"idle",Actor(Cycle(110,"recovery","hit",10))),"future unresolved impact cannot claim resolved damage");
		Check(timeline.Observe(110,90,100,true,"idle",Actor(Cycle(100,"idle","hit",10)))&&!timeline.TryTakeImpact(999,out _),"latched recovery/stop outcome cannot replay an already consumed impact");
		timeline.Reset();timeline.Observe(120,70,100,true,"idle",Actor(Cycle(100,"idle","hit",10),110));
		Check(timeline.Sample(120).Melee.IsActiveAt(120)&&!timeline.TryTakeImpact(999,out _)&&!timeline.TryTakeRecovery(999,out _),"interest entry samples current recovery but never replays historical effects");
		timeline.Observe(121,60,100,true,"idle",Actor(Idle,110));Check(!timeline.TryTakeImpact(999,out _),"health delta alone never invents an impact");
		timeline.Observe(130,100,100,true,"idle",Actor(Idle,129));
		Check(!timeline.TryTakeRecovery(128,out _)&&timeline.TryTakeRecovery(129,out var death)&&death==129&&!timeline.TryTakeRecovery(999,out _),"instant respawn recovery triggers once from new death identity at presentation time");
		timeline.Reset();timeline.Observe(200,0,80,false,"idle",Actor(Idle));Check(timeline.Sample(200).DeathTick==0,"first already dead interest state does not invent a corpse timeline");
		timeline.Observe(201,80,80,true,"idle",Actor(Idle));timeline.Observe(202,0,80,false,"idle",Actor(Idle));timeline.Observe(203,0,80,false,"idle",Actor(Idle));
		Check(timeline.Sample(203).DeathTick==202,"alive to dead records a single stable death tick");
		timeline.Observe(204,80,80,true,"idle",Actor(Idle));Check(timeline.Sample(204).DeathTick==0,"respawn clears corpse timeline");
		timeline.Reset();timeline.Observe(1,100,100,true,"idle",Actor(Idle));
		for(ulong n=2;n<102;n++)timeline.Observe((int)n,100,100,true,"idle",Actor(Idle,n));
		int recovered=0;while(timeline.TryTakeRecovery(999,out _))recovered++;Check(recovered==64,"instant-recovery identity queue is bounded under stalled presentation");
		timeline.Reset();timeline.Observe(1,100,100,true,"idle",Actor(Idle));
		for(ulong start=2;start<102;start++){timeline.Observe((int)start*40,100,100,true,"idle",Actor(Cycle(start*40-10,"idle",start%2==0?"hit":"miss",start%2==0?10:0)));}
		int events=0;while(timeline.TryTakeImpact(99999,out _))events++;Check(events==64,"impact queue remains bounded under late catch-up");
		Check(timeline.Sample(0).Tick==38*40,"only64 bounded actor snapshots retained");
		timeline.Reset();timeline.Observe(100,100,100,true,"attack",Actor(Cycle(100)));timeline.Observe(105,100,100,true,"idle",Actor(Cycle(100,"idle","cancelled")));Check(!timeline.TryTakeImpact(999,out _),"cancelled swing emits no hit or miss splat");
		Check(!timeline.Observe(110,100,100,true,"idle",Actor(Cycle(100,"idle","hit",10))),"a cancelled identity cannot later become a fabricated hit");
		Check(Read(Cycle(100,"recovery","hit",10,ulong.MaxValue),out var largeTarget)&&largeTarget.Target==ulong.MaxValue,"public melee target preserves full unsigned identity without narrowing");
		foreach(string style in new[]{"unarmed","sword","axe","pickaxe","body"})Check(Read(Cycle(100).TrimEnd('}')+",\"style\":\""+style+"\"}",out var styled)&&styled.Style==style,"bounded public weapon family parsed without private item metadata");
		Check(!Read(Cycle(100).TrimEnd('}')+",\"style\":\"bronze_sword\"}",out _),"private item IDs are not public style families");
		var family=new ActorCombatTimeline();family.Observe(100,100,100,true,"attack",Actor(Cycle(100).TrimEnd('}')+",\"style\":\"sword\"}"));
		Check(!family.Observe(109,90,100,true,"attack",Actor(Cycle(100,"recovery","hit",10).TrimEnd('}')+",\"style\":\"axe\"}")),"public style cannot change inside a latched sequence");
		var victim=new ActorCombatTimeline();victim.Observe(100,100,100,true,"attack",Victim(Cycle(100),0,0));
		Check(victim.Observe(109,82,100,true,"attack",Victim(Cycle(100,"recovery","hit",10),109,18)),"actual victim normal-hit aggregate accepted");
		Check(!victim.TryTakeImpact(108.99,out _)&&victim.TryTakeImpact(109,out var incoming)&&incoming.Target==ulong.MaxValue&&incoming.Sequence==109&&incoming.Damage==18,"two same-tick hits use the server-provided victim aggregate, not outgoing damage or HP guesses");
		Check(!victim.TryTakeImpact(999,out _),"victim descriptor suppresses duplicate outgoing melee-hit splat");
		Check(victim.Observe(120,70,100,true,"idle",Victim(Idle,120,12))&&victim.TryTakeImpact(120,out var slam)&&slam.Target==ulong.MaxValue&&slam.Damage==12,"slam without an outgoing melee cycle produces actual victim feedback");
		victim.Observe(130,100,100,true,"idle",Victim(Idle,130,22));
		Check(victim.TryTakeImpact(130,out var healed)&&healed.Damage==22,"server hit amount remains authoritative even when observed HP increased");
		victim.Observe(131,100,100,true,"idle",Victim(Idle,130,22));Check(!victim.TryTakeImpact(999,out _),"latched same hit tick across later snapshots emits once");
		victim.Observe(132,100,100,true,"idle",Victim(Idle,0,0));victim.Observe(133,100,100,true,"idle",Victim(Idle,130,22));Check(!victim.TryTakeImpact(999,out _),"optional zero reset cannot replay an older hit identity");
		Check(victim.Observe(149,100,100,true,"idle",Actor(Cycle(140,"idle","hit",10)))&&!victim.TryTakeImpact(999,out _),"omitting hit after advertising victim feedback cannot re-enable outgoing hit duplicates");
		victim.Observe(160,100,100,true,"idle",Victim(Cycle(151,"recovery","miss"),0,0));Check(victim.TryTakeImpact(160,out var miss)&&miss.Target==202&&miss.Outcome=="miss"&&miss.Damage==0,"outgoing misses remain a target-specific presentation event");
		Check(!victim.Observe(170,100,100,true,"idle",Victim(Idle,171,1)),"future victim hit rejected atomically");
		Check(!victim.Observe(170,100,100,true,"idle",Victim(Idle,170,0))&&!victim.Observe(170,100,100,true,"idle",Victim(Idle,0,1)),"only paired all-zero victim hit is a valid empty descriptor");
		Check(!victim.Observe(170,100,100,true,"idle",Victim(Idle,170,1,42)),"victim identity cannot change inside an actor timeline");
		using(var malformed=JsonDocument.Parse(Victim(Idle,170,1).GetRawText().Replace("\"tick\":170","\"tick\":-1")))Check(!victim.Observe(170,100,100,true,"idle",malformed.RootElement),"negative victim hit tick rejected");
		Check(!victim.Observe(170,100,100,true,"idle",Victim(Idle,170,1,0)),"zero victim identity rejected");
		foreach(string malformed in new[]{Victim(Idle,170,1).GetRawText().Replace("\"damage\":1","\"damage\":1.5"),Victim(Idle,170,1).GetRawText().Replace("\"damage\":1","\"damage\":-1"),Victim(Idle,170,1).GetRawText().Replace("\"tick\":170","\"tick\":170.5")})
		{
			using var packet=JsonDocument.Parse(malformed);Check(!victim.Observe(170,100,100,true,"idle",packet.RootElement),"fractional and negative victim damage/tick fields rejected");
		}
		Check(victim.Observe(170,100,100,true,"idle",Victim(Idle,170,int.MaxValue))&&victim.TryTakeImpact(170,out var boundedInteger)&&boundedInteger.Damage==int.MaxValue,"rejected descriptors do not consume snapshot identity; positive Int32 actual aggregate is preserved");
		victim.Reset();victim.Observe(200,100,100,true,"idle",Victim(Idle,199,5));Check(!victim.TryTakeImpact(999,out _),"interest entry/reconnect never replays a retained historical victim hit");
		victim.Observe(201,100,100,true,"idle",Victim(Idle,199,5));Check(!victim.TryTakeImpact(999,out _),"first observed victim hit stays deduplicated after reconnect");
		Check(timeline.LastRecoveryAt(999)==0,"reset timeline cannot replay a previous recovery epoch");
		var recoveryEpoch=new ActorCombatTimeline();recoveryEpoch.Observe(100,100,100,true,"idle",Actor(Idle,90));recoveryEpoch.Observe(110,100,100,true,"idle",Actor(Idle,109));
		Check(recoveryEpoch.LastRecoveryAt(108)==0&&recoveryEpoch.LastRecoveryAt(109)==109&&recoveryEpoch.LastRecoveryAt(110)==109,"body can reset at exact death epoch before delayed HP snapshot, without consuming feedback");
		Check(recoveryEpoch.TryTakeRecovery(109,out var recoveryNotice)&&recoveryNotice==109&&recoveryEpoch.LastRecoveryAt(110)==109,"recovery epoch lookup is independent from one-shot UI consumption");
		victim.Reset();victim.Observe(100,100,100,true,"idle",Victim(Idle,0,0));victim.Observe(120,97,100,true,"idle",Victim(Cycle(110,"recovery","miss"),118,3));
		Check(victim.TryTakeImpact(118,out var earlier)&&earlier.Tick==118&&earlier.Outcome=="hit"&&!victim.TryTakeImpact(118,out _)&&victim.TryTakeImpact(119,out var later)&&later.Outcome=="miss","late catch-up sorts victim damage and outgoing miss by actual contact tick");
		var state=new CharacterAnimationState();state.ObserveSnapshot(1,100,"attack");state.ObserveSnapshot(2,90,"attack");Check(state.Step(.01f,Vector3.Zero,"")==CharacterPose.Attack&&state.HitCount==1,"damage records feedback without interrupting attack");
		var moving=new CharacterAnimationState();moving.ObserveSnapshot(1,100,"idle");moving.ObserveSnapshot(2,90,"idle");Check(moving.Step(.01f,new(2.6f,0,0),"")==CharacterPose.Walk,"damage never stalls locomotion");
		var fresh=new CharacterAnimationState();fresh.ObserveSnapshot(1,100,"idle");fresh.ObserveSnapshot(2,90,"idle");Check(fresh.Step(.5f,Vector3.Zero,"")==CharacterPose.Hit,"fresh snapshot hit does not consume elapsed time before its first frame");Check(fresh.Step(.4f,Vector3.Zero,"")==CharacterPose.Idle,"idle hit reaction completes once");
		JsonElement Slam(string phase)=>JsonDocument.Parse("{\"attack\":{\"kind\":\"slam\",\"phase\":\""+phase+"\",\"sequence\":100,\"startTick\":100,\"impactTick\":124,\"recoveryEndTick\":144,\"x\":0,\"z\":0,\"radius\":1.8}}").RootElement.Clone();
		var cue=new WardenCombatCue();cue.Observe(100,true,Slam("windup"));cue.Observe(124,true,Slam("recovery"));
		Check(cue.AnimationTime>=.625f&&cue.AnimationTimeAt(121)<.625f&&MathF.Abs(cue.AnimationTimeAt(124)-.625f)<.000001f,"Slam body contact waits the three-tick presentation delay while urgent warning clock remains current");
		cue.Observe(144,true,Slam("idle"));Check(!cue.Active&&cue.AnimationActiveAt(141)&&cue.AnimationTimeAt(141)<1.25f&&!cue.AnimationActiveAt(144),"body retains last active descriptor across delayed natural idle boundary only");
		cue.Observe(145,false,Slam("idle"));Check(!cue.AnimationActiveAt(141)&&float.IsNaN(cue.AnimationTimeAt(141)),"authoritative death clears delayed Slam body override");
		cue.Reset();cue.Observe(100,true,Slam("windup"));cue.Observe(110,true,Slam("idle"));Check(cue.AnimationActiveAt(107)&&!cue.AnimationActiveAt(110),"interrupted Slam body stops at delayed cancellation snapshot instead of its old deadline");
		var discontinuity=new ActorCombatTimeline();
		discontinuity.Observe(100,4,100,true,"idle",Actor(Idle));
		Check(discontinuity.RecoverySnapshotTick==-1&&discontinuity.PlayerPresentationTick(100)==100,"normal first interest has no recovery floor");
		discontinuity.Observe(103,100,100,true,"idle",Actor(Idle,102));
		Check(discontinuity.RecoverySnapshotTick==103&&discontinuity.PlayerPresentationTick(100)==103&&discontinuity.Sample(discontinuity.PlayerPresentationTick(101)).Hp==100,"player recovery floors at carrying snapshot103, not death identity102");
		discontinuity.Observe(104,92,100,true,"idle",Actor(Idle,102));
		Check(discontinuity.PlayerPresentationTick(102)==103&&discontinuity.PlayerPresentationTick(104)==104&&discontinuity.PlayerPresentationTick(101)==104,"player-local recovery clock never rewinds while global catches up");
		Check(discontinuity.TryTakeRecovery(103,out var discontinuityCue)&&discontinuityCue==102&&!discontinuity.TryTakeRecovery(103,out _),"recovery discontinuity cue remains exactly once");
		discontinuity.Reset();discontinuity.Observe(110,100,100,true,"idle",Actor(Idle,102));
		Check(discontinuity.RecoverySnapshotTick==-1&&!discontinuity.TryTakeRecovery(999,out _),"first-interest historical recovery does not create a discontinuity or cue");
		discontinuity.Reset();Check(discontinuity.PlayerPresentationTick(100)==0&&discontinuity.RecoverySnapshotTick==-1,"reset clears actor-local presentation history");
		Console.WriteLine("Authoritative bounded combat timeline, impact/recovery identity and delayed health checks passed.");
	}
}
