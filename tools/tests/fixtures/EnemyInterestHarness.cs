using System.Numerics;
using System.Text.Json;
using AetherCore;

OathmereClient.Run();

public sealed partial class OathmereClient
{
	private sealed class Actor
	{
		public Entity Entity=new();public Label Label=new();public Vector3 Target;
		public int Hp,MaxHp,CombatTick=-1;public string Action="idle";
		public bool EnemyPresent,CombatObserved,Player;public ulong RecoveryEpoch;
		public readonly AuthoritativeMotion Positions=new();
		public readonly ActorCombatTimeline Combat=new();public CombatPoseSample CombatFrame;
		public readonly CharacterAnimationState Motion=new();
		public Grounding Grounding=new();public Animator? Animation=new();
	}
	private sealed class Label{public void Track(Vector3 position,string text){}}
	private sealed class Grounding{public int Resets;public void Reset()=>Resets++;}
	private sealed class Animator{public float Duration=1.5f;public int Resets;public void Reset()=>Resets++;}
	private sealed class Resettable{public int Resets;public void Reset()=>Resets++;public void Observe(int tick,bool alive,JsonElement enemy){}}
	private sealed class Clock{public double Tick;}
	private Actor slime=new(){Animation=null},warden=new();private int slimeId=201,wardenId=202;
	private bool slimeAlive,WardenAlive,Connected=true,QuestComplete;
	private int AdventureStage,ContractsCompleted,CopperBars,CopperSwords,Bread,WardenHealth;
	private readonly Dictionary<string,int> inventory=new();
	private readonly Clock presentationTime=new();
	private int ClearedRecoveryBadges;private void ClearRecoveredBadges(Actor actor,ulong recovery)=>ClearedRecoveryBadges++;
	private readonly Resettable slimeGrounding=new(),slimeCombatVisual=new(),wardenCombat=new();
	private string SlimeCombatPhase="idle";
	private static int Integer(JsonElement value,string key)=>value.GetProperty(key).GetInt32();
	private static Vector3 Position(JsonElement value)=>new(value.GetProperty("x").GetSingle(),0,value.GetProperty("z").GetSingle());
	private void ReceiveSlime(JsonElement root)
	{
		int tick=Integer(root,"tick");
		/* ACTUAL_SLIME_DISPATCH */
	}
	private sealed class Foe{public required int Id;public required Actor Actor;public bool Alive,Seen;}private readonly List<Foe> foes=new(){new(){Id=205,Actor=new()}};
	/* ACTUAL_FOES */
	/* ACTUAL_WARDEN_DISPATCH */
	/* ACTUAL_OBSERVE_COMBAT */
	/* ACTUAL_SAMPLE_COMBAT */
	/* ACTUAL_VISIBILITY */
	/* ACTUAL_RESET_INTEREST */
	private void Apply(JsonElement packet,double? display=null)
	{
		ReceiveSlime(packet);ReadAdventureSnapshot(packet);Display(display??Integer(packet,"tick"));
	}
	private void Display(double tick)
	{
		presentationTime.Tick=tick;SampleCombat(slime);SampleCombat(warden);
		slime.Entity.SetActive(EnemyCombatVisible(slime,slimeAlive));warden.Entity.SetActive(EnemyCombatVisible(warden,WardenAlive));
	}
	private static Dictionary<string,object> Enemy(int id,bool alive,int hp,int hitTick=0,int damage=0,bool legacy=false)
	{
		var value=new Dictionary<string,object>{{"id",id},{"alive",alive},{"hp",hp},{"maxHp",id==201?30:80},{"x",2f},{"z",3f}};
		if(!legacy)
		{
			value["melee"]=new{phase="idle",target=0,sequence=0,startTick=0,impactTick=0,recoveryEndTick=0,outcome="none",damage=0};
			value["hit"]=new{tick=hitTick,damage};
		}
		return value;
	}
	private static JsonElement Packet(int tick,params Dictionary<string,object>[] enemies)
	{
		using var document=JsonDocument.Parse(JsonSerializer.Serialize(new{tick,enemies}));return document.RootElement.Clone();
	}
	private bool EnemyAliveNow(int id)=>TryFoe((ulong)id,out Foe? foe)&&foe.Alive;
	public static void Run()
	{
		int checks=0;void Check(bool test,string message){checks++;if(!test)throw new Exception(message);}
		var client=new OathmereClient();client.Apply(Packet(90));
		Check(!client.slime.Entity.ActiveInHierarchy&&!client.warden.Entity.ActiveInHierarchy,"fresh zero-max placeholders remain hidden without invalid observations");
		client.Apply(Packet(100,Enemy(201,true,30,99,2),Enemy(202,true,80,99,2)));
		Check(client.slime.Entity.ActiveInHierarchy&&client.warden.Entity.ActiveInHierarchy,"parsed alive actors are visible");
		Check(!client.slime.Combat.TryTakeImpact(100,out _),"initial retained hit is suppressed");
		client.Apply(Packet(101,Enemy(201,true,24,101,6),Enemy(202,true,74,101,6)));
		client.Apply(Packet(102));
		Check(!client.slime.Entity.ActiveInHierarchy&&!client.warden.Entity.ActiveInHierarchy,"omission hides cached last-alive enemies instead of displaying ghosts");
		foreach(Actor actor in new[]{client.slime,client.warden})
		{
			Check(!actor.EnemyPresent&&!actor.CombatObserved&&actor.CombatTick==-1,"omission resets interest epoch");
			Check(!actor.Combat.TryTakeImpact(999,out _)&&actor.Motion.Step(0,Vector3.Zero,"")==CharacterPose.Idle,"omission clears queued feedback and hit reaction");
			Check(actor.Grounding.Resets==1,"null-profile creature grounding is explicitly reset");
			Check(actor.Animation==null||actor.Animation.Resets==1,"interest reset retains an old Death/Attack crossfade for alive reentry");
		}
		Check(client.slimeGrounding.Resets==1&&client.slimeCombatVisual.Resets==1&&client.wardenCombat.Resets==1,"both creature visual/controller histories reset");
		client.Apply(Packet(103));Check(client.slimeGrounding.Resets==1&&client.wardenCombat.Resets==1&&client.warden.Animation!.Resets==1,"repeated omission does not rebuild/reset controllers every snapshot");
		client.Apply(Packet(104,Enemy(201,false,0,101,6),Enemy(202,false,0,101,6)));
		Check(!client.slime.Entity.ActiveInHierarchy&&!client.warden.Entity.ActiveInHierarchy,"already-dead reentry does not invent historical corpses");
		foreach(Actor actor in new[]{client.slime,client.warden})Check(actor.EnemyPresent&&actor.CombatFrame.DeathTick==0&&!actor.Combat.TryTakeImpact(999,out _),"fresh dead interest ignores old hit and death history");
		client.Apply(Packet(105,Enemy(201,true,30),Enemy(202,true,80)));
		Check(client.slime.Entity.ActiveInHierarchy&&client.warden.Entity.ActiveInHierarchy,"alive respawn becomes visible after dead entry");
		client.Apply(Packet(106,Enemy(201,true,24,106,6),Enemy(202,true,74,106,6)));
		client.Apply(Packet(107,Enemy(201,false,0,107,24),Enemy(202,false,0,107,74)),106.5);
		Check(client.slime.Entity.ActiveInHierarchy&&client.slime.CombatFrame.Alive,"explicit future death waits for delayed display clock");
		client.Display(107);Check(client.slime.Entity.ActiveInHierarchy&&!client.slime.CombatFrame.Alive&&client.slime.CombatFrame.DeathTick==107,"observed death retains its actual display corpse hold");
		client.Display(135.99);Check(client.slime.Entity.ActiveInHierarchy,"slime death hold persists until deadline");
		client.Display(136.01);Check(!client.slime.Entity.ActiveInHierarchy,"slime corpse disappears at hold deadline");
		client.Display(141.99);Check(client.warden.Entity.ActiveInHierarchy,"Warden one-shot hold remains independent from slime");
		client.Display(142.01);Check(!client.warden.Entity.ActiveInHierarchy,"Warden corpse does not loop forever");
		client.Apply(Packet(150));client.Apply(Packet(200,Enemy(201,true,30,107,24),Enemy(202,true,80,107,74)));
		foreach(Actor actor in new[]{client.slime,client.warden})Check(actor.CombatFrame.Alive&&actor.CombatFrame.DeathTick==0&&!actor.Combat.TryTakeImpact(999,out _),"alive reentry discards prior lifecycle and latched damage");
		client.Apply(Packet(201,Enemy(201,true,30,107,24),Enemy(202,true,80,107,74)));
		Check(!client.slime.Combat.TryTakeImpact(999,out _),"repeated retained hit remains deduplicated after reentry");
		client.Apply(Packet(202,Enemy(201,true,25,202,5),Enemy(202,true,75,202,5)));
		Check(client.slime.Combat.TryTakeImpact(202,out var fresh)&&fresh.Damage==5&&!client.slime.Combat.TryTakeImpact(999,out _),"new current hit still emits exactly once");
		var legacy=new OathmereClient();legacy.Apply(Packet(1,Enemy(201,true,30,legacy:true),Enemy(202,true,80,legacy:true)));
		Check(legacy.slime.Entity.ActiveInHierarchy&&legacy.warden.Entity.ActiveInHierarchy,"old host without combat fields still displays present alive enemies");
		legacy.Apply(Packet(2));Check(!legacy.slime.Entity.ActiveInHierarchy&&!legacy.warden.Entity.ActiveInHierarchy,"legacy omission hides and resets motion too");
		legacy.Apply(Packet(3,Enemy(201,true,30,legacy:true),Enemy(202,true,80,legacy:true)));
		Check(legacy.slime.Entity.ActiveInHierarchy&&legacy.warden.Entity.ActiveInHierarchy,"legacy alive reentry remains compatible");
		Check(client.ClearedRecoveryBadges==0&&legacy.ClearedRecoveryBadges==0,"enemy/global histories do not trigger player recovery boundaries");
		client.Apply(Packet(400,Enemy(205,true,24)));Check(client.EnemyAliveNow(205)&&client.foes[0].Actor.EnemyPresent&&client.foes[0].Actor.Hp==24,"a listed creature takes its state from the same snapshot");
		client.Apply(Packet(401));Check(!client.EnemyAliveNow(205)&&!client.foes[0].Actor.EnemyPresent,"a creature out of range is forgotten");
		client.Apply(Packet(402,Enemy(999,true,5)));Check(!client.EnemyAliveNow(205),"an unknown creature is ignored");
		Console.WriteLine($"Actual enemy snapshot dispatch: {checks} checks passed");
	}
}

namespace AetherCore
{
	public sealed class Entity
	{
		public bool ActiveInHierarchy;public Vector3 Position;
		public void SetActive(bool value)=>ActiveInHierarchy=value;
	}
}
