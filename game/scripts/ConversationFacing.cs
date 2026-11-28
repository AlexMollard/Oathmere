using System.Numerics;

public sealed class ConversationFacing
{
	private Vector3? target;

	public void Begin(Vector3? destination)
	{
		target=destination is Vector3 value && float.IsFinite(value.X) && float.IsFinite(value.Z) ? value : null;
	}

	public void Clear()=>target=null;

	public void ObserveAction(string action,Vector3? destination=null)
	{
		if(action=="talk") Begin(destination);
		else if(action!="idle") Clear();
	}

	public Vector3 Direction(Vector3 position,string action)
		=> action is "idle" or "talk" && target is Vector3 destination ? new(destination.X-position.X,0,destination.Z-position.Z) : Vector3.Zero;
}
