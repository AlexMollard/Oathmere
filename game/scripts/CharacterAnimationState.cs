using System;
using System.Numerics;

public enum CharacterPose { Idle, Walk, Chop, Mine, Attack, Hit }

// Presentation only: snapshots, never input, select the activity. Translation stays
// exclusively in the client's interpolation of authoritative server positions.
public sealed class CharacterAnimationState
{
	private int tick=-1, health;
	private string action="idle";
	private float hitRemaining, hitCooldown;
	public int HitCount { get; private set; }
	public CharacterPose Pose { get; private set; }

	public void ObserveSnapshot(int snapshotTick,int hp,string receivedAction)
	{
		if(snapshotTick<=tick) return;
		if(tick>=0 && hp<health && hitCooldown<=0)
		{
			hitRemaining=.4f; hitCooldown=.7f; HitCount++;
		}
		tick=snapshotTick; health=hp; action=receivedAction;
	}

	public CharacterPose Step(float deltaTime,Vector3 velocity,string nearbyResourceKind)
	{
		float dt=float.IsFinite(deltaTime) ? MathF.Max(0,deltaTime) : 0;
		hitRemaining=MathF.Max(0,hitRemaining-dt);
		hitCooldown=MathF.Max(0,hitCooldown-dt);
		float speed=new Vector2(velocity.X,velocity.Z).Length();
		Pose=hitRemaining>0 ? CharacterPose.Hit : speed>.12f ? CharacterPose.Walk :
			action=="attack" ? CharacterPose.Attack : action=="gather" && nearbyResourceKind=="tree" ? CharacterPose.Chop :
			action=="gather" && nearbyResourceKind=="ore" ? CharacterPose.Mine : CharacterPose.Idle;
		return Pose;
	}

	public static float WalkSpeed(float metresPerSecond) => Math.Clamp(metresPerSecond/2.6f,.45f,1.8f);
	public static string Tool(CharacterPose pose,string equipped,bool local) => local ? equipped switch
	{
		"bronze_axe"=>"ToolAxe", "bronze_pickaxe"=>"ToolPickaxe", "bronze_sword"=>"ToolSword", _=>""
	} : pose==CharacterPose.Chop ? "ToolAxe" : pose==CharacterPose.Mine ? "ToolPickaxe" : "";
	public static float Facing(float current,float desired,float deltaTime)
	{
		float arc=((desired-current+540)%360+360)%360-180;
		return current+arc*(1-MathF.Exp(-12*MathF.Max(0,deltaTime)));
	}
}

// Keeps fallback clips stable and retries a missing desired clip once it appears.
// One instance belongs to one animator and is discarded with its actor.
public sealed class CharacterClipSelection
{
	private int current=-1;
	public int Transition(CharacterPose pose,Func<string,int> find)
	{
		int clip=find(pose.ToString());
		if(clip<0) clip=find("Idle");
		if(clip<0 || clip==current) return -1;
		current=clip;
		return clip;
	}
}
