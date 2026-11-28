using System.Numerics;

static class ConversationChecks
{
	public static void Run()
	{
		static void Check(bool ok,string what) {if(!ok) throw new Exception(what);}
		Vector3 mara=new(4,0,2),guide=new(-2,0,3);
		var local=new ConversationFacing();
		local.Begin(mara);
		Check(local.Direction(Vector3.Zero,"idle")==mara,"Talk followed immediately by idle retains its visual target");
		Check(local.Direction(Vector3.Zero,"move")==Vector3.Zero,"authoritative travel takes priority over a pending Talk turn");
		Check(local.Direction(Vector3.Zero,"idle")==mara,"cached travel cannot erase a newer local Talk intent");
		float facing=180,desired=MathF.Atan2(mara.X,mara.Z)*180/MathF.PI;
		for(int frame=0;frame<120;frame++)
		{
			Vector3 direction=local.Direction(Vector3.Zero,"idle");
			facing=CharacterAnimationState.Facing(facing,MathF.Atan2(direction.X,direction.Z)*180/MathF.PI,1f/60);
		}
		Check(MathF.Abs(facing-desired)<.1f,"retained Talk intent lets the existing smoothed turn finish after dialogue is idle");
		local.Begin(guide);
		Check(local.Direction(Vector3.Zero,"idle")==guide,"a second Talk switches NPC targets");
		var remote=new ConversationFacing();
		remote.ObserveAction("talk",mara);remote.ObserveAction("idle");
		Check(remote.Direction(Vector3.Zero,"idle")==mara,"remote observed Talk survives the next idle snapshot");
		Check(local.Direction(Vector3.Zero,"idle")==guide,"actor conversation targets remain isolated");
		remote.ObserveAction("move");
		Check(remote.Direction(Vector3.Zero,"idle")==Vector3.Zero,"remote movement cancels the previous conversation");
		foreach(string travel in new[]{"walking","running"})
		{
			remote.ObserveAction("talk",mara);remote.ObserveAction(travel);
			Check(remote.Direction(Vector3.Zero,"idle")==Vector3.Zero,travel+" snapshots cancel the previous conversation");
		}
		local.Clear();
		Check(local.Direction(Vector3.Zero,"idle")==Vector3.Zero,"a newly dispatched non-Talk intent cancels local conversation facing");
		local.Begin(new(float.NaN,0,0));
		Check(local.Direction(Vector3.Zero,"idle")==Vector3.Zero,"nonfinite conversation targets cannot poison actor rotation");
	}
}
