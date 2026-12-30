using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	// Bottom centers of the authored soft body and its four supporting lobes.
	private readonly SurfaceBodyPlacement slimeGrounding=SlimePlacement();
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
				SlimeCombatVisual.Timing timing=CombatTiming(slime);
				Vector3 target=CombatActor(melee.Target)?.Entity.Position ?? slime.Target+Vector3.UnitZ;
				slimeCombatVisual.Apply(slimeGrounding.Position,slimeGrounding.EulerDegrees,target,presentationTime.Tick,timing,groundingContact);
			}
			else slime.Entity.SetTransform(slimeGrounding.Position,slimeGrounding.EulerDegrees,slimeCombatVisual.AuthoredScale);
		}
	}
}
