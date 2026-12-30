using System.Numerics;
using AetherCore;

int checks=0;
void Check(bool value,string message){checks++;if(!value)throw new Exception(message);}
void Near(Vector3 a,Vector3 b,float epsilon,string message)=>Check(Vector3.Distance(a,b)<=epsilon,message+" "+a+" / "+b);
GroundContact? Flat(Vector3 point)=>new(new(point.X,0,point.Z),Vector3.UnitY);
Vector3[] contacts={new(0,.005f,0),new(-.48f,.0165f,.08f),new(.46f,.0165f,.06f),new(-.30f,.0165f,-.35f),new(.28f,.0165f,-.33f)};
SlimeCombatVisual.Timing attack=new(true,0,true,100,106,120);
SlimeCombatVisual.Timing idle=new(true,0,false,0,0,0);
Vector3 grounded=new(3,-.005f,4),euler=Vector3.Zero,scale=Vector3.One,target=new(3,0,8);
SlimeCombatVisual.Pose Calculate(double tick,SlimeCombatVisual.Timing timing,Vector3? position=null,Vector3? angles=null,Func<Vector3,GroundContact?>? ground=null)
{
	Check(SlimeCombatVisual.TryCalculate(position??grounded,angles??euler,scale,target,tick,timing,ground??Flat,out var pose),"valid deformation");
	return pose;
}
Quaternion Rotation(Vector3 angles)=>Quaternion.CreateFromYawPitchRoll(angles.Y*MathF.PI/180,angles.X*MathF.PI/180,angles.Z*MathF.PI/180);
void Supported(SlimeCombatVisual.Pose pose,Func<Vector3,GroundContact?> ground)
{
	foreach(Vector3 contact in contacts)
	{
		Vector3 point=pose.Position+Vector3.Transform(contact*pose.Scale,Rotation(pose.EulerDegrees));
		Check(point.Y>=ground(point)!.Value.Position.Y-2e-5f,"actual scaled body contact remains supported");
	}
}

var rest=Calculate(99,idle);Near(rest.Position,grounded,0,"idle preserves exact grounded position");Near(rest.Scale,scale,0,"no idle drift");
var squash=Calculate(103.6,attack);Check(squash.Scale.Y<.85f&&squash.Scale.X>1.08f,"windup is visibly squashed");Supported(squash,Flat);
var impact=Calculate(106,attack);Check(impact.Position.Z>grounded.Z+.14f&&impact.Position.Z<=grounded.Z+.181f,"small visible impact lunge");Check(impact.Scale.Y>1.08f,"impact releases squash into stretch");Supported(impact,Flat);
Check(SlimeCombatVisual.TryCalculate(grounded,euler,scale,new(0,0,4),106,attack,Flat,out var west),"alternate target direction valid");Check(west.Position.X<grounded.X-.17f&&west.Position.Z==grounded.Z,"lunge faces supplied target instead of a fixed world axis");
int supportCalls=0;Check(SlimeCombatVisual.TryCalculate(grounded,euler,scale,target,106,attack,p=>{supportCalls++;return Flat(p);},out _),"full support query succeeds");Check(supportCalls==5,"all five authored support contacts are queried");
var settled=Calculate(120,attack);Near(settled.Position,grounded,0,"recovery ends at supplied ground");Near(settled.Scale,scale,0,"recovery ends at authored scale");
Near(Calculate(10000,attack).Scale,scale,0,"stale snapshot never repeats old attack");Near(Calculate(50,attack).Scale,scale,0,"future cycle cannot animate early");
Near(Calculate(104,attack with{Attacking=false}).Scale,scale,0,"cancelled cycle settles immediately");
Near(Calculate(104,attack with{ImpactTick=100}).Scale,scale,0,"invalid interval does not divide by zero");
Near(Calculate(104,attack with{RecoveryEndTick=500}).Scale,scale,0,"unbounded interval rejected as idle");
Near(Calculate(106,attack).Scale,Calculate(106,attack).Scale,0,"same snapshot produces same pose");
float previousY=1;
for(int i=0;i<=240;i++)
{
	var death=Calculate(200+i*.1,new(false,200,false,0,0,0));
	Check(death.Scale.Y<=previousY+1e-6f,"death shrinks once without repeating");previousY=death.Scale.Y;Supported(death,Flat);
}
var dead=Calculate(224,new(false,200,false,0,0,0));Check(dead.Scale.Y<.2f&&dead.Scale.X<.8f,"death has soft flat remnant");
Near(Calculate(999,new(false,200,false,0,0,0)).Scale,dead.Scale,0,"death end holds without an idle oscillation");
Near(Calculate(999,new(false,0,false,0,0,0)).Scale,dead.Scale,0,"joining an already dead slime does not replay death");
Near(Calculate(999,idle).Scale,scale,0,"respawn restores authored scale");
foreach(var terrain in new Func<Vector3,GroundContact?>[]{p=>new(new(p.X,.2f*p.X-.13f*p.Z,p.Z),Vector3.Normalize(new(-.2f,1,.13f))),p=>new(new(p.X,.04f*p.X*p.X+.03f*p.Z*p.Z,p.Z),Vector3.Normalize(new(-.08f*p.X,1,-.06f*p.Z)))})
{
	var placement=new SurfaceBodyPlacement(contacts);Check(placement.Step(new(2,0,3),.016f,terrain),"existing grounding solves source support");
	for(double tick=100;tick<=120;tick+=.125)Supported(Calculate(tick,attack,placement.Position,placement.EulerDegrees,terrain),terrain);
	Supported(Calculate(214,new(false,200,false,0,0,0),placement.Position,placement.EulerDegrees,terrain),terrain);
}
SlimeCombatVisual.Pose before=Calculate(100,attack);
for(double tick=100.02;tick<=120;tick+=.02)
{
	var next=Calculate(tick,attack);Check(Vector3.Distance(before.Scale,next.Scale)<.025f,"phase joins are continuous");
	Check(Vector3.Distance(before.Position,next.Position)<.025f,"impact and recovery do not teleport");
	Check(next.Scale.X>=.7f&&next.Scale.X<=1.13f&&next.Scale.Y>=.15f&&next.Scale.Y<=1.13f,"bounded readable scale");Supported(next,Flat);before=next;
}
Check(!SlimeCombatVisual.TryCalculate(grounded,euler,scale,target,double.NaN,attack,Flat,out _),"nonfinite tick rejected");
Check(!SlimeCombatVisual.TryCalculate(new(float.NaN,0,0),euler,scale,target,106,attack,Flat,out _),"nonfinite ground rejected");
Check(!SlimeCombatVisual.TryCalculate(grounded,euler,new(1,0,1),target,106,attack,Flat,out _),"singular base scale rejected");
Check(!SlimeCombatVisual.TryCalculate(grounded,euler,scale,target,106,attack,_=>null,out _),"unknown support cannot manufacture a height");
Check(!SlimeCombatVisual.TryCalculate(grounded,euler,scale,target,106,attack,p=>new(new(p.X,100,p.Z),Vector3.UnitY),out _),"short visual lunge cannot climb an oracle cliff");
Check(!SlimeCombatVisual.TryCalculate(grounded,euler,scale,target,106,attack,p=>new(p,new(float.NaN,1,0)),out _),"nonfinite oracle normal rejected");
Check(!SlimeCombatVisual.TryCalculate(grounded,euler,scale,target,106,attack,p=>new(p,-Vector3.UnitY),out _),"inverted oracle normal rejected");
Check(!SlimeCombatVisual.TryCalculate(grounded,euler,scale,target,106,attack,p=>new(p,new(float.MaxValue,1,float.MaxValue)),out _),"overflowing oracle normal rejected");
Check(SlimeCombatVisual.TryCalculate(grounded,euler,scale,new(float.NaN,0,0),106,attack,Flat,out var noTarget),"unknown aim can still squash without a nonfinite lunge");Near(new(noTarget.Position.X,0,noTarget.Position.Z),new(grounded.X,0,grounded.Z),0,"unknown aim never changes planar placement");
var originalTarget=target;Calculate(106,attack);Near(target,originalTarget,0,"pure helper leaves authoritative target unchanged");

var root=new Entity(new(2,0,3),Vector3.Zero,Vector3.One);
for(int i=0;i<5;i++)root.Children.Add(new Entity(root.Position,Vector3.Zero,new(1+i*.05f,1+i*.03f,1+i*.02f)));
var original=root.Children.Select(c=>(c.Position,c.EulerDegrees,c.Scale)).ToArray();
var visual=new SlimeCombatVisual(root);
for(int i=0;i<100;i++)
{
	Check(visual.Apply(grounded,euler,target,106,attack,Flat),"adapter applies exact clock pose");
	for(int j=0;j<5;j++)Near(root.Children[j].Scale,original[j].Scale*impact.Scale,2e-5f,"all five material children follow root deformation");
}
Check(!visual.Apply(grounded,euler,target,106,attack,_=>null),"missing support reports fallback");Near(root.Position,grounded,0,"fallback removes stale visual lunge");Near(root.Scale,scale,0,"fallback restores authored scale");
visual.Reset();Near(root.Position,new(2,0,3),0,"reset restores captured root");Near(root.Scale,scale,0,"reset restores authored root scale");
for(int i=0;i<5;i++){Near(root.Children[i].Position,original[i].Position,0,"child position restored exactly");Near(root.Children[i].EulerDegrees,original[i].EulerDegrees,0,"child rotation restored exactly");Near(root.Children[i].Scale,original[i].Scale,0,"child original scale restored exactly");}
Check(visual.Apply(new(12,-.005f,14),euler,new(12,0,15),130,idle,Flat),"new authoritative base after reset accepted");Near(root.Position,new(12,-.005f,14),0,"reset never locks subsequent authoritative target");
var beastDead=CreatureCombatVisual.Calculate(grounded,90,.2f,999,new(false,0,false,0,0,0));
Check(MathF.Abs(beastDead.EulerDegrees.Z-90)<1e-3f&&MathF.Abs(beastDead.Position.Y-grounded.Y-.2f)<1e-4f,"a dead beast lies on its flank, not in the ground");
var beastBite=CreatureCombatVisual.Calculate(grounded,90,.2f,106,attack);
Check(beastBite.Position.X>grounded.X+.3f&&MathF.Abs(beastBite.Position.Z-grounded.Z)<1e-3f,"the bite lunges the way the beast faces on the impact tick");
Near(CreatureCombatVisual.Calculate(grounded,90,.2f,119.99,attack).Position,grounded,.01f,"the lunge returns to its own ground");
for(double t=100;t<120;t+=.05)Near(CreatureCombatVisual.Calculate(grounded,0,.2f,t,attack).Position,CreatureCombatVisual.Calculate(grounded,0,.2f,t+.05,attack).Position,.05f,"the lunge never jumps");
Console.WriteLine($"Slime visual: {checks} checks passed");

namespace AetherCore
{
	public readonly record struct GroundContact(Vector3 Position,Vector3 Normal);
	// SDK-fake subtree propagation follows Entity.SetTransform/TransformEdit.hpp:
	// children remain world transforms and follow their parent's transform delta.
	public sealed class Entity(Vector3 position,Vector3 euler,Vector3 scale)
	{
		public bool IsValid=>true;
		public Vector3 Position=position,EulerDegrees=euler,Scale=scale;
		public readonly List<Entity> Children=new();public int ChildCount=>Children.Count;
		public Entity GetChild(int index)=>Children[index];
		Matrix4x4 Matrix=>Matrix4x4.CreateScale(Scale)*Matrix4x4.CreateFromQuaternion(Quaternion.CreateFromYawPitchRoll(EulerDegrees.Y*MathF.PI/180,EulerDegrees.X*MathF.PI/180,EulerDegrees.Z*MathF.PI/180))*Matrix4x4.CreateTranslation(Position);
		public void SetTransform(Vector3 position,Vector3 euler,Vector3 scale)
		{
			Matrix4x4.Invert(Matrix,out var inverse);var locals=Children.Select(c=>c.Matrix*inverse).ToArray();
			Position=position;EulerDegrees=euler;Scale=scale;var next=Matrix;
			for(int i=0;i<Children.Count;i++)
			{
				Matrix4x4.Decompose(locals[i]*next,out var childScale,out var rotation,out var childPosition);
				// This fake adapter test keeps root rotation zero. Slope rotation is
				// checked by the pure algorithm with the real SurfaceBodyPlacement.
				Children[i].SetTransform(childPosition,euler,childScale);
			}
		}
	}
}
