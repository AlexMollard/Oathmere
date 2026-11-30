using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	// Bottom centers of the authored soft body and its four supporting lobes.
	private readonly SurfaceBodyPlacement slimeGrounding=new(new(0,.005f,0),new(-.48f,.0165f,.08f),new(.46f,.0165f,.06f),new(-.30f,.0165f,-.35f),new(.28f,.0165f,-.33f));
	private SlimeCombatVisual? slimeCombatVisual;
	public string SlimeCombatPhase="idle";
	private GroundContact? SampleGroundContact(Vector3 point)
	{
		if(!terrainSurface.TrySample(point.X,point.Z,out float height,out Vector3 normal))return null;
		height+=HouseFloorHeight(point);
		return new(new(point.X,height,point.Z),normal);
	}
	private void UpdateSlimeGrounding(float deltaTime)
	{
		if(slime==null || !slime.Entity.ActiveInHierarchy){slimeGrounding.Reset();SlimeCombatPhase="idle";return;}
		if(slimeGrounding.Step(slime.Target,deltaTime,groundingContact ??= SampleGroundContact))
		{
			slimeCombatVisual??=new(slime.Entity);
			if(slime.CombatObserved)
			{
				CombatPoseSample frame=slime.CombatFrame;MeleeCycle melee=frame.Melee;
				bool attacking=frame.Alive && melee.IsActiveAt(presentationTime.Tick);
				SlimeCombatPhase=!frame.Alive ? "defeated" : attacking ? presentationTime.Tick<melee.ImpactTick ? "windup" : "recovery" : "idle";
				SlimeCombatVisual.Timing timing=new(frame.Alive,frame.DeathTick,attacking,melee.StartTick,melee.ImpactTick,melee.RecoveryEndTick);
				Vector3 target=CombatActor(melee.Target)?.Entity.Position ?? slime.Target+Vector3.UnitZ;
				slimeCombatVisual.Apply(slimeGrounding.Position,slimeGrounding.EulerDegrees,target,presentationTime.Tick,timing,groundingContact);
			}
			else slime.Entity.SetTransform(slimeGrounding.Position,slimeGrounding.EulerDegrees,slimeCombatVisual.AuthoredScale);
		}
	}
}
