using System;
using System.Numerics;

// Pose for the four-legged creatures, which are single meshes without a skeleton.
// Snapshot-clocked presentation only, like SlimeCombatVisual.
public static class CreatureCombatVisual
{
	public readonly record struct Pose(Vector3 Position,Vector3 EulerDegrees,Vector3 Scale);
	private static float Smooth(float value){value=Math.Clamp(value,0,1);return value*value*(3-2*value);}
	public static Pose Calculate(Vector3 ground,float facing,float halfWidth,double tick,SlimeCombatVisual.Timing timing)
	{
		if(!double.IsFinite(tick))return new(ground,new(0,facing,0),Vector3.One);
		if(!timing.Alive)
		{
			// Rolls onto its side about the ground, lifted so the flank rests on it instead of sinking.
			float fall=timing.DeathTick==0 ? 1 : Smooth((float)Math.Clamp((tick-timing.DeathTick)/12,0,1));
			return new(ground+Vector3.UnitY*(MathF.Sin(fall*MathF.PI/2)*halfWidth),new(0,facing,fall*90),Vector3.One);
		}
		float reach=0,pitch=0;
		if(timing.Attacking && timing.StartTick<timing.ImpactTick && timing.ImpactTick<timing.RecoveryEndTick && tick>=timing.StartTick && tick<timing.RecoveryEndTick)
		{
			if(tick<=timing.ImpactTick)
			{
				float windup=(float)((tick-timing.StartTick)/(timing.ImpactTick-timing.StartTick)),crouch=Smooth(windup/.65f),leap=Smooth((windup-.65f)/.35f);
				reach=-.14f*crouch+.52f*leap;pitch=7*crouch-19*leap;
			}
			else
			{
				float settle=Smooth((float)((tick-timing.ImpactTick)/(timing.RecoveryEndTick-timing.ImpactTick))/.6f);
				reach=.38f*(1-settle);pitch=-12*(1-settle);
			}
		}
		float angle=facing*MathF.PI/180,breath=1+.014f*MathF.Sin((float)(tick%80/80)*MathF.Tau);
		return new(ground+new Vector3(MathF.Sin(angle)*reach,0,MathF.Cos(angle)*reach),new(pitch,facing,0),new(1,breath,1));
	}
}
