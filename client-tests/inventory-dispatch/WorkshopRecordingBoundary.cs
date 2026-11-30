using System.Numerics;

public sealed partial class OathmereClient
{
	// This fixture has no workshop walls. Actual wall picking is exercised by
	// test_workshop_dispatch.py with the production helper and input methods.
	private bool TryWorkshopWallPick(Vector3 origin,Vector3 direction,out float distance){distance=float.PositiveInfinity;return false;}
}
