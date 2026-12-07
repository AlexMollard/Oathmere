using System;
using System.Collections.Generic;
using System.Numerics;

// The engine may cap simulation dt while rendering slowly. Online presentation
// follows a monotonic real clock, independently of simulation stepping.
public sealed class PresentationFrameClock
{
	private float previous;
	private bool initialized;
	public void Reset(float realTime)
	{
		initialized=float.IsFinite(realTime);previous=initialized ? realTime : 0;
	}
	public float Advance(float realTime,float simulationDelta)
	{
		if(!float.IsFinite(realTime)) return float.IsFinite(simulationDelta) ? MathF.Max(0,simulationDelta) : 0;
		float elapsed=initialized ? (float)Math.Max(0,(double)realTime-previous) : MathF.Max(0,simulationDelta);
		previous=realTime;initialized=true;
		return elapsed;
	}
	public static float AnimationMultiplier(float realDelta,float simulationDelta)
	{
		if(!float.IsFinite(realDelta) || realDelta<0 || !float.IsFinite(simulationDelta) || simulationDelta<=0) return 1;
		return (float)Math.Min(float.MaxValue/2,(double)realDelta/simulationDelta);
	}
}

// Playback only. Every displayed point lies on received authoritative segments;
// exhaustion holds the last position, and clicks never modify this history.
public sealed class AuthoritativeMotion
{
	private readonly record struct Snapshot(int Tick,Vector3 Position);
	private readonly List<Snapshot> history=new(32);
	public void Reset()=>history.Clear();
	public readonly record struct SampledMotion(Vector3 Position,Vector3 Velocity);
	public void Observe(int tick,Vector3 position)
	{
		if(!float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(position.Z)) return;
		if(history.Count>0)
		{
			Snapshot last=history[^1];
			if(tick<=last.Tick) return;
			if(Vector3.DistanceSquared(last.Position,position)>64) history.Clear();
		}
		if(history.Count==32) history.RemoveAt(0);
		history.Add(new(tick,position));
	}
	public SampledMotion Sample(double tick)
	{
		if(history.Count==0) return default;
		if(tick<history[0].Tick) return new(history[0].Position,Vector3.Zero);
		for(int i=1;i<history.Count;i++)
		{
			Snapshot a=history[i-1],b=history[i];
			if(tick>=b.Tick) continue;
			float duration=(b.Tick-a.Tick)/20f;
			return new(Vector3.Lerp(a.Position,b.Position,(float)((tick-a.Tick)/(b.Tick-a.Tick))),(b.Position-a.Position)/duration);
		}
		return new(history[^1].Position,Vector3.Zero);
	}
}

public sealed class SnapshotTimeline
{
	private const double DelayTicks=3;
	private int latest=-1;
	private bool phaseEstablishedThisFrame;
	public double Tick { get; private set; }
	public bool Started=>latest>=0;
	public void Reset() {latest=-1;Tick=0;phaseEstablishedThisFrame=false;}
	public void Observe(int tick)
	{
		if(tick<=latest) return;
		bool first=latest<0;
		latest=tick;
		if(first || phaseEstablishedThisFrame || Tick<tick-8 || Tick>tick)
		{
			Tick=tick-DelayTicks;
			phaseEstablishedThisFrame=true;
		}
	}
	public void Advance(float deltaTime)
	{
		if(latest<0 || !float.IsFinite(deltaTime)) return;
		// Observe establishes a phase at the current frame after the packet batch.
		// Its preceding elapsed interval must not be applied to that new phase again.
		if(phaseEstablishedThisFrame) {phaseEstablishedThisFrame=false;return;}
		double elapsedTicks=Math.Max(0,(double)deltaTime)*20;
		double predicted=Tick+elapsedTicks;
		double error=latest-DelayTicks-predicted;
		double rate=error>1 ? 1.04 : error< -1 ? .96 : 1;
		// Playback time must consume real elapsed time even below 10 FPS. Capping
		// each frame here falls behind and repeatedly trips Observe's recovery jump.
		// Received authority is the upper bound; a long stall never extrapolates.
		Tick=Math.Min(latest,Tick+elapsedTicks*rate);
	}
}
