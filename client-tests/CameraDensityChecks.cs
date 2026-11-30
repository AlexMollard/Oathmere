using System;
using System.Numerics;

static class CameraDensityChecks
{
	public static void Run()
	{
		static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
		foreach(float density in new[]{.75f,1,1.25f,1.5f,2,2.0003235f,3})
		{
			Vector2 orbit=PerspectiveCameraMath.OrbitDrag(new Vector2(80,40)*density,density);
			Check(Vector2.Distance(orbit,new(20,-10))<.00001f,"equal display-point drags produce equal camera motion at every display density");
			Check(PerspectiveCameraMath.OrbitDrag(Vector2.Zero,density)==Vector2.Zero,"zero movement never drifts at any density");
			Check(PerspectiveCameraMath.OrbitDrag(new(0,-40*density),density).Y==10,"upward drag retains corrected pitch sign");
		}
		foreach(float density in new[]{0f,-1,float.NaN,float.PositiveInfinity,float.NegativeInfinity})
			Check(PerspectiveCameraMath.OrbitDrag(new(80,40),density)==Vector2.Zero,"invalid display density cannot contaminate camera targets");
		Check(PerspectiveCameraMath.OrbitDrag(new(float.NaN,10),1)==Vector2.Zero,"nonfinite movement rejected");
		Check(PerspectiveCameraMath.OrbitDrag(new(float.MaxValue,1),float.Epsilon)==Vector2.Zero,"overflowing normalization rejected");
		Check(PerspectiveCameraMath.ClampPitch(42+PerspectiveCameraMath.OrbitDrag(new(0,1000),2).Y)==15,"normalized downward drag keeps lower pitch clamp");
		Check(PerspectiveCameraMath.ClampPitch(42+PerspectiveCameraMath.OrbitDrag(new(0,-1000),2).Y)==70,"normalized upward drag keeps upper pitch clamp");
		Console.WriteLine("Camera display-density math assertions passed.");
	}
}
