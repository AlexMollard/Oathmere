using AetherCore;

int assertions=0;
CombatAnimationChecks.Run();
var runState=new CharacterAnimationState();runState.ObserveSnapshot(1,100,"walking");
Check(runState.Step(.016f,new(4.16f,0,0),"").ToString()=="Run","authoritative4.16m/s uses real Run rather than sped-up Walk");
Check(runState.Step(.016f,new(2.94f,0,0),"")==CharacterPose.Run,"a running path corner chord stays Run instead of blipping Walk");
Check(runState.Step(.016f,new(2f,0,0),"")==CharacterPose.Walk,"genuinely slower movement leaves Run");
Check(runState.Step(.05f,System.Numerics.Vector3.Zero,"")==CharacterPose.Walk,"one late snapshot holds locomotion rather than pulsing Idle");
Check(runState.Step(.15f,System.Numerics.Vector3.Zero,"")==CharacterPose.Idle,"a real stop still settles to Idle");
Entity root=new("Actor");
Entity body=new("Model"), sword=new("ToolSword");
root.Children.AddRange([body,sword]);
CharacterAnimationVisual visual=new(root);
Check(CharacterAnimationState.Tool(CharacterPose.Attack,"copper_sword",true)=="ToolSword","copper sword reuses existing sword animation visual");
Check(CharacterAnimationState.Tool(CharacterPose.Hammer,"bronze_pickaxe",true)=="ToolHammer","anvil pose holds real hammer instead of equipped pickaxe");
foreach(bool local in new[]{true,false})
{
	Check(CharacterAnimationState.Tool(CharacterPose.Chop,"bronze_pickaxe",local)=="ToolAxe","public chopping pose chooses axe independently of local equipment");
	Check(CharacterAnimationState.Tool(CharacterPose.Mine,"bronze_sword",local)=="ToolPickaxe","public mining pose chooses pickaxe independently of local equipment");
	Check(CharacterAnimationState.Tool(CharacterPose.Hammer,"bronze_sword",local)=="ToolHammer","public anvil pose chooses hammer for local and remote actors");
	Check(CharacterAnimationState.Tool(CharacterPose.Work,"bronze_pickaxe",local)=="","smelting/work hides unrelated equipped tools");
	Check(CharacterAnimationState.Tool(CharacterPose.Death,"copper_sword",local)=="","death hides unrelated held weapons");
}
foreach(var pose in new[]{CharacterPose.Idle,CharacterPose.Walk,CharacterPose.Run,CharacterPose.Attack,CharacterPose.Hit}) Check(CharacterAnimationState.Tool(pose,"tempered_sword",true)=="ToolSword","local non-work poses retain actual equipped weapon: "+pose);
Check(CharacterAnimationState.Tool(CharacterPose.Attack,"",false)=="ToolSword","remote public attack gets generic sword visual without private item tier");
Check(CharacterAnimationState.Tool(CharacterPose.Run,"copper_sword",false)=="","remote non-action movement still exposes no private equipment");
Check(!sword.Visible && sword.Active,"tool hides without disabling animation");
void Step(CharacterPose pose,string held="",float dt=.05f)
{
	visual.Step(dt,pose,2.6f,held);
	Animation.Tick(body,dt); Animation.Tick(sword,dt);
	Check(body.Clip==sword.Clip && body.Time==sword.Time && body.FadeTime==sword.FadeTime && body.FadeWeight==sword.FadeWeight,"body and hidden tool share full blended pose");
}
Step(CharacterPose.Idle);
for(int i=0;i<8;i++) Step(CharacterPose.Walk);
for(int i=0;i<8;i++) Step(CharacterPose.Idle);
int fades=sword.CrossFades;
Step(CharacterPose.Idle,"ToolSword");
Check(sword.Visible && sword.Active && sword.CrossFades==fades,"equip reveals existing pose without restart");
Step(CharacterPose.Chop);
Step(CharacterPose.Chop,"ToolSword");
Check(sword.FadeWeight>0 && sword.Visible,"reveal during crossfade stays synchronized");
var authoritative=new AuthoritativeMotion();
var motion=new CharacterAnimationState();
motion.ObserveSnapshot(1,100,"move");
for(int tick=0;tick<40;tick++) authoritative.Observe(tick,new(tick*.13f,0,0));
visual.Step(.016f,CharacterPose.Idle,0,"");
int beforeWalk=body.CrossFades;
for(float tick=10;tick<35;tick+=1f/3)
{
	var sampled=authoritative.Sample(tick);
	CharacterPose pose=motion.Step(1f/60,sampled.Velocity,"");
	Check(pose==CharacterPose.Walk,"buffered 20Hz movement never pulses idle between 60Hz frames");
	visual.Step(1f/60,pose,sampled.Velocity.Length(),"");
	Check(MathF.Abs(body.Speed-1)<.001f,"walk playback speed remains steady at authoritative 2.6m/s");
}
Check(body.CrossFades==beforeWalk+1,"continuous authoritative walk enters its clip once");
motion.ObserveSnapshot(40,90,"idle");
Check(motion.Step(.01f,System.Numerics.Vector3.Zero,"")==CharacterPose.Hit,"snapshot playback preserves genuine health-based hit reaction");
var frameClock=new PresentationFrameClock();frameClock.Reset(100);
var liveClock=new SnapshotTimeline();var liveTrack=new AuthoritativeMotion();var liveState=new CharacterAnimationState();
root=new("CappedClockActor");body=new("Model");sword=new("ToolSword");root.Children.AddRange([body,sword]);visual=new(root);
const float simulationStep=1f/30;
float lastPosition=0;
for(int frame=1;frame<=30;frame++)
{
	float realStep=frameClock.Advance(100+frame*.2f,simulationStep);
	int tick=100+frame*4;
	for(int received=tick-3;received<=tick;received++) liveTrack.Observe(received,new(received*.13f,0,0));
	liveClock.Observe(tick);liveClock.Advance(realStep);
	var sample=liveTrack.Sample(liveClock.Tick);liveState.ObserveSnapshot(tick,100,"move");
	var pose=liveState.Step(realStep,sample.Velocity,"");
	Check(pose==CharacterPose.Walk,"real 200ms frames retain Walk when simulation steps at 1/30");
	if(frame>1) Check(MathF.Abs((sample.Position.X-lastPosition)/realStep-2.6f)<.002,"real SDK clock drives authoritative positions at 2.6m/s");
	lastPosition=sample.Position.X;
	visual.Step(realStep,pose,sample.Velocity.Length(),"",simulationStep);
	Check(MathF.Abs(body.Speed-6)<.001 && MathF.Abs(visual.Speed-1)<.001,"SDK speed compensates six simulation steps while authored walk cadence stays one");
	float clipBefore=body.Time;
	Animation.Tick(body,simulationStep);Animation.Tick(sword,simulationStep);
	Check(MathF.Abs(body.Time-clipBefore-realStep)<.001,"SDK animation speed compensation advances clip by wall-clock time");
	Check(body.Time==sword.Time && body.FadeTime==sword.FadeTime,"hidden tool remains synchronized under capped simulation time");
	Check(body.FadeWeight==0,"new real-time crossfade completes within a 200ms frame");
}
for(int tick=221;tick<=232;tick++) liveTrack.Observe(tick,new(220*.13f,0,0));
liveClock.Observe(232);liveClock.Advance(.2f);
var stationary=liveTrack.Sample(liveClock.Tick);liveState.ObserveSnapshot(232,100,"idle");
Check(liveState.Step(.2f,stationary.Velocity,"")==CharacterPose.Idle,"authoritative stop returns to Idle with real rather than capped frame time");
visual.Step(.2f,CharacterPose.Idle,0,"",simulationStep);Animation.Tick(body,simulationStep);Animation.Tick(sword,simulationStep);
Check(body.Clip==0 && MathF.Abs(body.Time-.2f)<.001f && body.FadeWeight==0,"real-time stop enters Idle with a correctly timed clip and completed crossfade");
Check(body.Time==sword.Time && body.Clip==sword.Clip,"hidden tool follows the compensated Idle transition");
float VariableFrameClockError(bool scriptsBeforeAnimation)
{
	Entity actor=new("VariableFrameActor"),model=new("Model");actor.Children.Add(model);
	var adapter=new CharacterAnimationVisual(actor);
	adapter.Step(1f/60,CharacterPose.Idle,0,"",1f/60);
	float totalError=0;
	foreach(float realFrame in new[]{.2f,1f/60,.2f,1f/60,.04f,.012f,.15f,.025f})
	{
		float simFrame=MathF.Min(realFrame,1f/30),before=model.Time;
		// Explicit runtime contract: script sets this frame's rate/fade before
		// AnimationSystem consumes this same frame's capped simulation step.
		if(scriptsBeforeAnimation) adapter.Step(realFrame,CharacterPose.Idle,0,"",simFrame);
		Animation.Tick(model,simFrame);
		if(!scriptsBeforeAnimation) adapter.Step(realFrame,CharacterPose.Idle,0,"",simFrame);
		float error=MathF.Abs(model.Time-before-realFrame);totalError+=error;
		if(scriptsBeforeAnimation) Check(error<.0001f,"variable-frame script-before-animation ordering advances the full current wall-clock interval");
	}
	return totalError;
}
Check(VariableFrameClockError(false)>.1f,"old animation-before-script ordering reproduces stale-rate errors when frame duration varies");
Check(VariableFrameClockError(true)<.0001f,"new runtime ordering eliminates variable-frame playback clock error");
Check((int)CharacterPose.Idle==0 && (int)CharacterPose.Hit==5 && (int)CharacterPose.Run==6 && (int)CharacterPose.Work==7 && (int)CharacterPose.Hammer==8 && (int)CharacterPose.Death==9,"six established pose indices remain stable with four appended online clips");
Check(new CharacterAnimationState().Step(0,System.Numerics.Vector3.Zero,"")==CharacterPose.Idle,"unobserved actors do not falsely play Death");
var activities=new CharacterAnimationState();activities.ObserveSnapshot(1,100,"work");
Check(activities.Step(.01f,System.Numerics.Vector3.Zero,"",601)==CharacterPose.Work,"furnace work selects real Work clip");
Check(activities.Step(.01f,System.Numerics.Vector3.Zero,"",602)==CharacterPose.Hammer,"local anvil work selects real Hammer clip");
Check(activities.Step(.01f,System.Numerics.Vector3.Zero,"")==CharacterPose.Work,"remote private target omission still selects generic Work");
System.Numerics.Vector3[] publicStations=[new(1.5f,0,0),new(.5f,0,0)];int[] publicIds=[601,602];
int publicHint=CharacterAnimationState.NearestWorkStation("work",System.Numerics.Vector3.Zero,publicStations);
Check(publicHint==1 && activities.Step(.01f,System.Numerics.Vector3.Zero,"",publicIds[publicHint])==CharacterPose.Hammer,"remote public nearest anvil hint selects Hammer without private protocol fields");
Check(CharacterAnimationState.NearestWorkStation("idle",System.Numerics.Vector3.Zero,publicStations)==-1,"idle near station never invents work target");
Check(CharacterAnimationState.NearestWorkStation("work",new(5,0,0),publicStations)==-1,"distant public station never invents remote hammer activity");
Check(CharacterAnimationState.NearestWorkStation("interact",System.Numerics.Vector3.Zero,[new(1.8f,0,0)])==0,"public work hint uses bounded1.8m station reach");
activities.ObserveSnapshot(2,100,"interact");Check(activities.Step(.01f,System.Numerics.Vector3.Zero,"",602)==CharacterPose.Hammer,"default station interact also animates anvil work");
Check(activities.Step(.01f,new(3.3f,0,0),"",602)==CharacterPose.Walk,"exact3.3m/s remains Walk while approaching station");
Check(activities.Step(.01f,new(3.3001f,0,0),"",602)==CharacterPose.Run,"velocity above3.3 selects Run while approaching rather than premature Hammer");
activities.ObserveSnapshot(3,90,"work");Check(activities.Step(.01f,new(4.16f,0,0),"",602)==CharacterPose.Run&&activities.HitCount==1,"real damage records feedback while preserving Run locomotion");
activities.ObserveSnapshot(4,0,"idle");Check(activities.Step(.01f,new(4.16f,0,0),"")==CharacterPose.Death,"accepted zero health selects real Death");
Check(MathF.Abs(CharacterAnimationState.RunSpeed(4.16f)-1)<.001 && CharacterAnimationState.RunSpeed(0)==.45f && CharacterAnimationState.RunSpeed(100)==1.8f,"run cadence uses4.16m/s reference and bounded rates");
Entity onlineRoot=new("OnlineActor"),onlineBody=new("Model"),onlineAxe=new("ToolAxe"),onlinePick=new("ToolPickaxe"),onlineSword=new("ToolSword"),onlineHammer=new("ToolHammer");
onlineRoot.Children.AddRange([onlineBody,onlineAxe,onlinePick,onlineSword,onlineHammer]);var onlineVisual=new CharacterAnimationVisual(onlineRoot);
foreach(var pose in new[]{CharacterPose.Walk,CharacterPose.Run,CharacterPose.Work,CharacterPose.Hammer,CharacterPose.Death})
{
	float metresPerSecond=pose==CharacterPose.Run ? 4.16f : 2.6f;
	string held=CharacterAnimationState.Tool(pose,"bronze_pickaxe",true);onlineVisual.Step(.05f,pose,metresPerSecond,held);
	Check(onlineBody.Clip==Animation.Find(onlineBody,pose.ToString()) && onlineVisual.ClipCount==10,"adapter resolves canonical online clip by name despite enum/asset order differences: "+pose);
	foreach(Entity part in onlineRoot.Children) Animation.Tick(part,.05f);
	foreach(Entity tool in new[]{onlineAxe,onlinePick,onlineSword,onlineHammer})
	{
		Check(tool.Active && tool.Time==onlineBody.Time && tool.FadeTime==onlineBody.FadeTime && tool.FadeWeight==onlineBody.FadeWeight,"all weighted online tools preserve body clock through "+pose);
		Check(tool.Visible==(tool.Name==held),"actual pose-selected tool visibility matches work/run/death semantics: "+pose+" / "+tool.Name);
	}
	Check(MathF.Abs(onlineVisual.Speed-1)<.001,"authored reference cadence remains1 for "+pose);
}
onlineVisual.Step(.2f,CharacterPose.Run,4.16f,"",1f/30);Check(MathF.Abs(onlineBody.Speed-6)<.001 && MathF.Abs(onlineVisual.Speed-1)<.001,"real Run retains wall-clock compensation independently of authored cadence");
int runTransitions=onlineVisual.Transitions;onlineVisual.Step(.2f,CharacterPose.Run,4.16f,"ToolSword",1f/30);Check(onlineVisual.Transitions==runTransitions && onlineSword.Visible,"revealing tool during Run never restarts clip");
Entity lateRoot=new("LateRun"),lateBody=new("Model");lateBody.Missing.Add("Run");lateRoot.Children.Add(lateBody);var lateVisual=new CharacterAnimationVisual(lateRoot);
lateVisual.Step(.05f,CharacterPose.Run,4.16f,"");Check(lateBody.Clip==0,"temporarily unavailable Run falls back to Idle");int fallbackTransitions=lateVisual.Transitions;
lateVisual.Step(.05f,CharacterPose.Run,4.16f,"");Check(lateVisual.Transitions==fallbackTransitions,"missing Run fallback stays stable between bounded retries");
lateBody.Missing.Clear();lateVisual.Step(.5f,CharacterPose.Run,4.16f,"");Check(lateBody.Clip==Animation.Find(lateBody,"Run") && lateVisual.Transitions==fallbackTransitions+1,"same-count late online Run clip is discovered by bounded retry");
Console.WriteLine($"Animation adapter: {assertions} assertions passed");
void Check(bool condition,string message) {assertions++;if(!condition) throw new Exception(message);}

namespace AetherCore
{
	public sealed class Entity(string name)
	{
		public string Name=name; public uint Id=1; public bool Active=true,Visible=true;
		public List<Entity> Children=new(); public int ChildCount=>Children.Count;
		public readonly HashSet<string> Missing=new();
		public Entity GetChild(int index)=>Children[index];
		public int Clip=-1,CrossFades,AvailableClips=10; public float Time,FadeTime,FadeWeight,Speed=1,FadeRate;
		public void SetActive(bool active)=>Active=active;
	}
	public static class MeshRenderer {public static void SetVisible(Entity entity,bool visible)=>entity.Visible=visible;}
	public static class Animation
	{
		public static int ClipCount(Entity entity)=>entity.AvailableClips;
		public static int Find(Entity entity,string name){int index=Array.IndexOf(new[]{"Idle","Walk","Run","Chop","Mine","Attack","Hit","Work","Hammer","Death","UnarmedAttack"},name);return entity.Missing.Contains(name)||index>=entity.AvailableClips ? -1 : index;}
		public static float ClipDuration(Entity entity)=>entity.Clip==6 ? 1f/3 : entity.Clip==9 ? 1.1f : entity.Clip==5 ? 1.533333f : 1;
		public static int CurrentClip(Entity entity)=>entity.Clip;
		public static float GetTime(Entity entity)=>entity.Time;
		public static void SetTime(Entity entity,float time)=>entity.Time=time;
		public static void SetPlaybackSpeed(Entity entity,float speed)=>entity.Speed=speed;
		public static void CrossFade(Entity entity,int clip,float duration)
		{entity.FadeTime=entity.Time;entity.FadeWeight=duration>0 ? 1 : 0;entity.FadeRate=duration>0 ? 1/duration : 0;entity.Time=0;entity.Clip=clip;entity.CrossFades++;}
		public static void Tick(Entity entity,float dt)
		{if(!entity.Active)return;entity.Time+=dt*entity.Speed;entity.FadeTime+=dt*entity.Speed;entity.FadeWeight=MathF.Max(0,entity.FadeWeight-dt*entity.FadeRate);}
	}
}
