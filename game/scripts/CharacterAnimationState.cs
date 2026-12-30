using System;
using System.Numerics;

public enum CharacterPose { Idle, Walk, Chop, Mine, Attack, Hit, Run, Work, Hammer, Death, UnarmedAttack, Fish, Shoot, Kindle }

// Presentation only: snapshots, never input, select the activity. Translation stays
// exclusively in the client's interpolation of authoritative server positions.
public sealed class CharacterAnimationState
{
	public const int KindleTarget=-1;
	private const float MovingSpeed=.12f, RunEnterSpeed=3.3f, RunExitSpeed=2.6f, IdleHoldSeconds=.15f;
	private int tick=-1, health;
	private string action="idle";
	private float hitRemaining, hitCooldown, stillTime;
	private bool freshHit;
	public int HitCount { get; private set; }
	public CharacterPose Pose { get; private set; }
	public void Reset(){tick=-1;health=0;action="idle";hitRemaining=hitCooldown=stillTime=0;freshHit=false;Pose=CharacterPose.Idle;}

	public void ObserveSnapshot(int snapshotTick,int hp,string receivedAction)
	{
		if(snapshotTick<=tick) return;
		if(tick>=0 && hp<health && hitCooldown<=0)
		{
			hitRemaining=.4f; hitCooldown=.7f; HitCount++;freshHit=true;
		}
		if(hp<=0 || health<=0&&hp>0){hitRemaining=0;freshHit=false;}
		tick=snapshotTick; health=hp; action=receivedAction;
	}

	public CharacterPose Step(float deltaTime,Vector3 velocity,string nearbyResourceKind,int activityTarget=0)
	{
		float dt=float.IsFinite(deltaTime) ? MathF.Max(0,deltaTime) : 0;
		if(freshHit)freshHit=false;
		else {hitRemaining=MathF.Max(0,hitRemaining-dt);hitCooldown=MathF.Max(0,hitCooldown-dt);}
		float speed=new Vector2(velocity.X,velocity.Z).Length();
		CharacterPose next=tick>=0 && health<=0 ? CharacterPose.Death : speed>RunEnterSpeed ? CharacterPose.Run : speed>MovingSpeed ? CharacterPose.Walk :
			action=="attack" ? CharacterPose.Attack : hitRemaining>0 ? CharacterPose.Hit : action=="gather" && nearbyResourceKind=="tree" ? CharacterPose.Chop :
			action=="gather" && nearbyResourceKind=="ore" ? CharacterPose.Mine : action=="gather" && nearbyResourceKind=="fish" ? CharacterPose.Fish : action is "interact" or "work" ? activityTarget==602 ? CharacterPose.Hammer : activityTarget==KindleTarget ? CharacterPose.Kindle : CharacterPose.Work : CharacterPose.Idle;
		// A late snapshot or a path corner briefly drops sampled velocity, ride that out instead of blipping Idle or Walk
		stillTime=speed>MovingSpeed ? 0 : stillTime+dt;
		if(next==CharacterPose.Idle && Pose is CharacterPose.Walk or CharacterPose.Run && stillTime<IdleHoldSeconds) next=Pose;
		if(next==CharacterPose.Walk && Pose==CharacterPose.Run && speed>RunExitSpeed) next=CharacterPose.Run;
		Pose=next;
		return Pose;
	}

	public static float WalkSpeed(float metresPerSecond) => Math.Clamp(metresPerSecond/2.6f,.45f,1.8f);
	public static float RunSpeed(float metresPerSecond) => Math.Clamp(metresPerSecond/4.16f,.45f,1.8f);
	public static int NearestWorkStation(string action,Vector3 position,ReadOnlySpan<Vector3> stationPositions)
	{
		if(action is not ("interact" or "work")) return -1;
		int nearest=-1;float best=1.8f*1.8f;
		for(int i=0;i<stationPositions.Length;i++)
		{
			float distance=Vector3.DistanceSquared(position,stationPositions[i]);
			if(distance<=best) {best=distance;nearest=i;}
		}
		return nearest;
	}
	public static string Tool(CharacterPose pose,string equipped,bool local) => pose switch
	{
		CharacterPose.Chop=>"ToolAxe",CharacterPose.Mine=>"ToolPickaxe",CharacterPose.Hammer=>"ToolHammer",CharacterPose.Fish=>"ToolRod",
		CharacterPose.Work or CharacterPose.Kindle or CharacterPose.Death or CharacterPose.UnarmedAttack=>"",
		_=>local ? Held(equipped) : pose==CharacterPose.Attack ? "ToolSword" : ""
	};
	// A mace borrows the axe swing, so the worn weapon decides the model, not the swing.
	public static string Swung(string style,string? weapon)=>style is not ("sword" or "axe" or "pickaxe" or "bow") ? "" : Held(string.IsNullOrEmpty(weapon) ? style : weapon);
	public static string Held(string weapon)=>weapon.Length==0 ? "" : weapon[(weapon.LastIndexOf('_')+1)..] switch {"axe"=>"ToolAxe","pickaxe"=>"ToolPickaxe","mace"=>"ToolMace","dagger"=>"ToolDagger","rod"=>"ToolRod","bow"=>"ToolBow",_=>"ToolSword"};
	// The drawing hand holds the string from the nock to the release of the two second Shoot clip.
	public static bool StringDrawn(float time)=>time is >=.32f and <.82f;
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
	public void Reset()=>current=-1;
	// Clips is indexed by pose so per-frame selection allocates nothing
	public int Transition(CharacterPose pose,ReadOnlySpan<int> clips)
	{
		int clip=clips[(int)pose];
		if(clip<0) clip=clips[(int)CharacterPose.Idle];
		if(clip<0 || clip==current) return -1;
		current=clip;
		return clip;
	}
}
