using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	// Bottom centers of the authored soft body and its four supporting lobes.
	private readonly SurfaceBodyPlacement slimeGrounding=new(new(0,.005f,0),new(-.48f,.0165f,.08f),new(.46f,.0165f,.06f),new(-.30f,.0165f,-.35f),new(.28f,.0165f,-.33f));
	private GroundContact? SampleGroundContact(Vector3 point)
	{
		if(!terrainSurface.TrySample(point.X,point.Z,out float height,out Vector3 normal))return null;
		height+=HouseFloorHeight(point);
		return new(new(point.X,height,point.Z),normal);
	}
	private void UpdateSlimeGrounding(float deltaTime)
	{
		if(slime==null || !slimeAlive){slimeGrounding.Reset();return;}
		if(slimeGrounding.Step(slime.Target,deltaTime,groundingContact ??= SampleGroundContact))
		{
			slime.Entity.SetTransform(slimeGrounding.Position,slimeGrounding.EulerDegrees,slime.Entity.Scale);
		}
	}
}
