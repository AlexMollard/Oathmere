using System;
using System.Numerics;
using System.Text.Json;

// Presentation clock only. Damage and encounter state belong to the server.
internal sealed class WardenCombatCue
{
	public const int TickRate=20;
	private long snapshotTick=-1;
	private ulong sequence;
	private double clock;
	private WardenAttack attack;
	private WardenAttack animationAttack;
	private ulong animationStopTick;
	private bool alive;
	private ulong strikeTick;
	private bool observedThisFrame,phaseEstablishedThisFrame;
	public bool Active=>alive && attack.Sequence>0 && clock<attack.RecoveryEndTick && clock>=attack.StartTick;
	public bool Windup=>Active && clock<attack.ImpactTick;
	public bool Recovery=>Active && !Windup;
	public Vector2 Center=>attack.Center;
	public float Radius=>attack.Radius;
	public ulong Sequence=>sequence;
	public bool Striking=>alive && strikeTick>0 && clock>=strikeTick && clock-strikeTick<14;
	public float Remaining=>Windup ? (float)((attack.ImpactTick-clock)/TickRate) : 0;
	public float Progress=>Windup ? Math.Clamp((float)((clock-attack.StartTick)/(attack.ImpactTick-attack.StartTick)),0,1) : 1;
	public float ImpactAge=>Recovery ? (float)((clock-attack.ImpactTick)/TickRate) : -1;
	// The authored Attack raises the arm during its first half, then strikes and lowers it.
	public float AnimationTime=>Windup ? Progress*.625f : Recovery ? .625f+Math.Clamp(ImpactAge,0,1)*.625f : Striking ? (float)((clock-strikeTick)/14)*1.25f : float.NaN;
	public bool AnimationActiveAt(double tick)=>alive&&double.IsFinite(tick)&&animationAttack.Sequence>0&&tick>=animationAttack.StartTick&&tick<animationStopTick;
	public float AnimationTimeAt(double tick)
	{
		if(!AnimationActiveAt(tick))return float.NaN;
		double time=tick<=animationAttack.ImpactTick ? Math.Clamp((tick-animationAttack.StartTick)/(animationAttack.ImpactTick-animationAttack.StartTick),0,1)*.625 : .625+Math.Clamp((tick-animationAttack.ImpactTick)/(animationAttack.RecoveryEndTick-animationAttack.ImpactTick),0,1)*.625;
		return Math.Clamp((float)time,0,MathF.BitDecrement(1.25f));
	}
	public void Reset(){snapshotTick=-1;sequence=strikeTick=animationStopTick=0;clock=0;attack=animationAttack=default;alive=false;observedThisFrame=phaseEstablishedThisFrame=false;}
	public void Advance(float seconds)
	{
		if(!float.IsFinite(seconds) || seconds<0)return;
		// PollNetwork precedes this call. A catch-up packet describes the current
		// frame, so elapsed time from before that observation must not run twice.
		if(phaseEstablishedThisFrame || observedThisFrame && seconds>.4f)
		{
			clock=snapshotTick;phaseEstablishedThisFrame=observedThisFrame=false;return;
		}
		observedThisFrame=false;clock+=seconds*TickRate;
	}
	// The ring shows the real server deadline, so the arm samples this clock too rather than the delayed actor playback
	public double Clock=>clock;
	public void Observe(long tick,bool isAlive,JsonElement enemy)
	{
		if(tick<=snapshotTick)return;
		if(snapshotTick<0 || phaseEstablishedThisFrame || clock<tick-8)
		{
			clock=tick;phaseEstablishedThisFrame=true;
		}
		snapshotTick=tick;clock=Math.Max(clock,tick);alive=isAlive;observedThisFrame=true;
		if(!isAlive){attack=animationAttack=default;strikeTick=animationStopTick=0;return;}
		if(!enemy.TryGetProperty("attack",out JsonElement value) || !WardenAttack.TryRead(value,out WardenAttack next)) {attack=default;return;}
		if(next.Sequence<sequence)return;
		sequence=next.Sequence;
		if(next.Phase!="idle"){animationAttack=next;animationStopTick=next.RecoveryEndTick;}
		else if(animationAttack.Sequence==next.Sequence)animationStopTick=Math.Min(animationStopTick,(ulong)tick);
		if(value.TryGetProperty("lastStrikeTick",out JsonElement strike) && strike.TryGetUInt64(out ulong receivedStrike))strikeTick=Math.Max(strikeTick,receivedStrike);
		// Idle is authoritative even when a delayed client has not reached the deadline.
		attack=next.Phase=="idle" ? default : next;
	}
	public const int SigilVertexCount=88;
	public static Vector3 SigilVertex(int index)
	{
		float angle,radius;
		if(index<64){angle=(index/2)*MathF.Tau/32;radius=index%2==0 ? 1 : .967f;}
		else {int rune=(index-64)/3,corner=(index-64)%3;angle=rune*MathF.Tau/8+(corner==0 ? -.028f : corner==1 ? .028f : 0);radius=corner==2 ? .85f : .95f;}
		return new(MathF.Sin(angle)*radius,0,MathF.Cos(angle)*radius);
	}
}

internal readonly record struct WardenAttack(string Phase,ulong Sequence,ulong StartTick,ulong ImpactTick,ulong RecoveryEndTick,Vector2 Center,float Radius)
{
	public static bool TryRead(JsonElement value,out WardenAttack attack)
	{
		attack=default;
		if(value.ValueKind!=JsonValueKind.Object || !value.TryGetProperty("kind",out var kind) || kind.ValueKind!=JsonValueKind.String || kind.GetString()!="slam" || !value.TryGetProperty("phase",out var phaseValue) || phaseValue.ValueKind!=JsonValueKind.String)return false;
		string? phase=phaseValue.GetString();
		if(phase is not ("idle" or "windup" or "recovery"))return false;
		if(!value.TryGetProperty("sequence",out var seq) || !seq.TryGetUInt64(out ulong sequence) ||
			!value.TryGetProperty("startTick",out var start) || !start.TryGetUInt64(out ulong startTick) ||
			!value.TryGetProperty("impactTick",out var impact) || !impact.TryGetUInt64(out ulong impactTick) ||
			!value.TryGetProperty("recoveryEndTick",out var end) || !end.TryGetUInt64(out ulong endTick) ||
			!value.TryGetProperty("x",out var px) || !px.TryGetSingle(out float x) || !float.IsFinite(x) ||
			!value.TryGetProperty("z",out var pz) || !pz.TryGetSingle(out float z) || !float.IsFinite(z) ||
			!value.TryGetProperty("radius",out var radiusValue) || !radiusValue.TryGetSingle(out float radius) || !float.IsFinite(radius) || radius<=0 || radius>8)return false;
		if(phase!="idle" && (sequence==0 || startTick>=impactTick || impactTick>=endTick || endTick-startTick>200))return false;
		attack=new(phase!,sequence,startTick,impactTick,endTick,new(x,z),radius);return true;
	}
}
