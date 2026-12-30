using System;
using System.Collections.Generic;
using System.Text.Json;

public readonly record struct MeleeCycle(string Phase,ulong Target,ulong Sequence,ulong StartTick,ulong ImpactTick,ulong RecoveryEndTick,string Outcome,int Damage,string Style="")
{
	public static MeleeCycle Idle=>new("idle",0,0,0,0,0,"none",0);
	public static bool TryRead(JsonElement value,out MeleeCycle cycle)
	{
		cycle=Idle;
		if(value.ValueKind!=JsonValueKind.Object)return false;
		int fields=0;foreach(var _ in value.EnumerateObject())fields++;if(fields is not (8 or 9))return false;
		string style="";
		if(fields==9)
		{
			if(!value.TryGetProperty("style",out var styleValue)||styleValue.ValueKind!=JsonValueKind.String)return false;
			style=styleValue.GetString()!;if(style is not ("unarmed" or "sword" or "axe" or "pickaxe" or "bow" or "body"))return false;
		}
		if(!value.TryGetProperty("phase",out var phaseValue)||phaseValue.ValueKind!=JsonValueKind.String||!value.TryGetProperty("outcome",out var outcomeValue)||outcomeValue.ValueKind!=JsonValueKind.String)return false;
		string phase=phaseValue.GetString()!,outcome=outcomeValue.GetString()!;
		if(phase is not ("idle" or "windup" or "recovery")||outcome is not ("none" or "hit" or "miss" or "cancelled"))return false;
		if(!Unsigned(value,"target",out ulong target)||!Unsigned(value,"sequence",out ulong sequence)||!Unsigned(value,"startTick",out ulong start)||!Unsigned(value,"impactTick",out ulong impact)||!Unsigned(value,"recoveryEndTick",out ulong end))return false;
		if(!value.TryGetProperty("damage",out var damageValue)||damageValue.ValueKind!=JsonValueKind.Number||!damageValue.TryGetInt32(out int damage)||damage<0||damage>1000000||(outcome=="hit" ? damage==0 : damage!=0))return false;
		if(sequence==0)
		{
			if(phase!="idle"||target!=0||start!=0||impact!=0||end!=0||outcome!="none")return false;
		}
		else if(target==0||sequence!=start||impact<=start||end<=impact||end-start>200||phase=="windup"&&outcome!="none"||outcome=="cancelled"&&phase!="idle")return false;
		cycle=new(phase,target,sequence,start,impact,end,outcome,damage,style);return true;
	}
	private static bool Unsigned(JsonElement value,string key,out ulong number)
	{
		number=0;return value.TryGetProperty(key,out var field)&&field.ValueKind==JsonValueKind.Number&&field.TryGetUInt64(out number);
	}
	public bool IsActiveAt(double tick)=>Sequence>0&&Outcome!="cancelled"&&double.IsFinite(tick)&&tick>=StartTick&&tick<RecoveryEndTick;
	public float AuthoredTime(double tick,float contact,float duration)
	{
		if(Sequence==0||Outcome=="cancelled"||!double.IsFinite(tick)||!float.IsFinite(contact)||!float.IsFinite(duration)||contact<=0||duration<=contact||ImpactTick<=StartTick||RecoveryEndTick<=ImpactTick)return 0;
		double time=tick<=ImpactTick ? Math.Clamp((tick-StartTick)/(ImpactTick-StartTick),0,1)*contact : contact+Math.Clamp((tick-ImpactTick)/(RecoveryEndTick-ImpactTick),0,1)*(duration-contact);
		return Math.Clamp((float)time,0,MathF.BitDecrement(duration));
	}
}

public readonly record struct CombatPoseSample(double Tick,int Hp,int MaxHp,bool Alive,string Action,MeleeCycle Melee,ulong DeathTick,ulong LastDeathTick=0);
public readonly record struct MeleeImpact(ulong Target,ulong Sequence,ulong Tick,int Damage,string Outcome);

// Discrete public combat state shares the delayed movement clock. No health-delta
// inference or extrapolation is used for contact, rewards or recovery feedback.
public sealed class ActorCombatTimeline
{
	private readonly List<CombatPoseSample> snapshots=new(64);
	private readonly List<MeleeImpact> impacts=new(64);
	private readonly Queue<ulong> recoveries=new(64);
	private ulong highestSequence,lastResolvedSequence,lastDeathIdentity;
	private ulong actorIdentity,lastHitIdentity;
	private bool victimHitContract;
	private int entryTick;
	private double playerPresentationTick=double.NegativeInfinity;
	public int RecoverySnapshotTick { get; private set; }=-1;
	public void Reset(){snapshots.Clear();impacts.Clear();recoveries.Clear();highestSequence=lastResolvedSequence=lastDeathIdentity=actorIdentity=lastHitIdentity=0;victimHitContract=false;entryTick=0;RecoverySnapshotTick=-1;playerPresentationTick=double.NegativeInfinity;}
	private static bool TryReadHit(JsonElement actor,int tick,out bool present,out ulong id,out ulong hitTick,out int damage)
	{
		present=actor.TryGetProperty("hit",out var hit);id=hitTick=0;damage=0;
		if(!present)return true;
		if(hit.ValueKind!=JsonValueKind.Object||!actor.TryGetProperty("id",out var identity)||identity.ValueKind!=JsonValueKind.Number||!identity.TryGetUInt64(out id)||id==0)return false;
		int fields=0;foreach(var _ in hit.EnumerateObject())fields++;if(fields!=2)return false;
		return hit.TryGetProperty("tick",out var time)&&time.ValueKind==JsonValueKind.Number&&time.TryGetUInt64(out hitTick)&&hitTick<=(ulong)tick
			&&hit.TryGetProperty("damage",out var amount)&&amount.ValueKind==JsonValueKind.Number&&amount.TryGetInt32(out damage)&&damage>=0&&(hitTick==0)==(damage==0);
	}
	private void EnqueueImpact(MeleeImpact impact)
	{
		if(impacts.Count==64){if(impact.Tick<=impacts[0].Tick)return;impacts.RemoveAt(0);}
		int index=impacts.Count;while(index>0&&impacts[index-1].Tick>impact.Tick)index--;
		impacts.Insert(index,impact);
	}
	public bool Observe(int tick,int hp,int maxHp,bool alive,string action,JsonElement actor)
	{
		if(tick<0||snapshots.Count>0&&tick<=snapshots[^1].Tick||maxHp<=0||maxHp>1000000||hp<0||hp>maxHp||alive!=(hp>0)||string.IsNullOrEmpty(action)||action.Length>64||actor.ValueKind!=JsonValueKind.Object)return false;
		if(!actor.TryGetProperty("melee",out var descriptor)||!MeleeCycle.TryRead(descriptor,out var melee))return false;
		if(!TryReadHit(actor,tick,out bool hitPresent,out ulong id,out ulong hitTick,out int hitDamage)||hitPresent&&actorIdentity>0&&id!=actorIdentity)return false;
		ulong deathIdentity=0;
		if(actor.TryGetProperty("lastDeathTick",out var deathValue)&&(deathValue.ValueKind!=JsonValueKind.Number||!deathValue.TryGetUInt64(out deathIdentity)||deathIdentity>(ulong)tick))return false;
		if(melee.Sequence>0&&(melee.StartTick>(ulong)tick||melee.Sequence<highestSequence||melee.Outcome is "hit" or "miss"&&melee.ImpactTick>(ulong)tick))return false;
		bool first=snapshots.Count==0;ulong deathTick=0;
		if(!first)
		{
			CombatPoseSample previous=snapshots[^1];
			if(melee.Sequence>0&&melee.Sequence==previous.Melee.Sequence)
			{
				MeleeCycle old=previous.Melee;
				if(old.Target!=melee.Target||old.StartTick!=melee.StartTick||old.ImpactTick!=melee.ImpactTick||old.RecoveryEndTick!=melee.RecoveryEndTick||old.Style!=melee.Style||old.Outcome!="none"&&(old.Outcome!=melee.Outcome||old.Damage!=melee.Damage))return false;
			}
			if(!alive)deathTick=previous.Alive ? (ulong)tick : previous.DeathTick;
			if(deathIdentity>lastDeathIdentity)
			{
				if(recoveries.Count==64)recoveries.Dequeue();recoveries.Enqueue(deathIdentity);
				RecoverySnapshotTick=tick;
			}
		}
		else entryTick=tick;
		if(hitPresent){victimHitContract=true;actorIdentity=id;}
		lastDeathIdentity=Math.Max(lastDeathIdentity,deathIdentity);highestSequence=Math.Max(highestSequence,melee.Sequence);
		if(melee.Sequence>lastResolvedSequence&&melee.Outcome!="none")
		{
			lastResolvedSequence=melee.Sequence;
			if(!first&&melee.ImpactTick>(ulong)entryTick&&(melee.Outcome=="miss"||melee.Outcome=="hit"&&!victimHitContract))
			{
				EnqueueImpact(new(melee.Target,melee.Sequence,melee.ImpactTick,melee.Damage,melee.Outcome));
			}
		}
		if(hitPresent&&hitTick>lastHitIdentity)
		{
			lastHitIdentity=hitTick;
			if(!first&&hitTick>(ulong)entryTick)EnqueueImpact(new(id,hitTick,hitTick,hitDamage,"hit"));
		}
		if(snapshots.Count==64)snapshots.RemoveAt(0);
		snapshots.Add(new(tick,hp,maxHp,alive,action,melee,deathTick,deathIdentity));return true;
	}
	public CombatPoseSample Sample(double presentationTick)
	{
		if(snapshots.Count==0)return new(0,0,1,false,"idle",MeleeCycle.Idle,0);
		double tick=double.IsFinite(presentationTick)?Math.Clamp(presentationTick,snapshots[0].Tick,snapshots[^1].Tick):snapshots[^1].Tick;
		for(int i=snapshots.Count-1;i>=0;i--)if(snapshots[i].Tick<=tick)return snapshots[i] with{Tick=tick};
		return snapshots[0];
	}
	public double PlayerPresentationTick(double globalTick)
	{
		if(snapshots.Count==0)return 0;
		double requested=double.IsFinite(globalTick) ? globalTick : snapshots[^1].Tick;
		playerPresentationTick=Math.Clamp(Math.Max(Math.Max(playerPresentationTick,requested),RecoverySnapshotTick),snapshots[0].Tick,snapshots[^1].Tick);
		return playerPresentationTick;
	}
	public bool TryTakeImpact(double presentationTick,out MeleeImpact impact)
	{
		impact=default;if(!double.IsFinite(presentationTick)||impacts.Count==0||presentationTick<impacts[0].Tick)return false;
		impact=impacts[0];impacts.RemoveAt(0);return true;
	}
	public ulong LastRecoveryAt(double presentationTick)
	{
		if(!double.IsFinite(presentationTick))return 0;
		ulong identity=0;
		foreach(CombatPoseSample snapshot in snapshots)if(snapshot.LastDeathTick>(ulong)entryTick&&snapshot.LastDeathTick<=presentationTick)identity=Math.Max(identity,snapshot.LastDeathTick);
		return identity;
	}
	public bool TryTakeRecovery(double presentationTick,out ulong deathTick)
	{
		deathTick=0;if(!double.IsFinite(presentationTick)||recoveries.Count==0||presentationTick<recoveries.Peek())return false;
		deathTick=recoveries.Dequeue();return true;
	}
}
