using AetherCore;

int assertions=0;
Entity root=new("Actor");
Entity body=new("Model"), sword=new("ToolSword");
root.Children.AddRange([body,sword]);
CharacterAnimationVisual visual=new(root);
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
Console.WriteLine($"Animation adapter: {assertions} assertions passed");
void Check(bool condition,string message) {assertions++;if(!condition) throw new Exception(message);}

namespace AetherCore
{
	public sealed class Entity(string name)
	{
		public string Name=name; public uint Id=1; public bool Active=true,Visible=true;
		public List<Entity> Children=new(); public int ChildCount=>Children.Count;
		public Entity GetChild(int index)=>Children[index];
		public int Clip=-1,CrossFades; public float Time,FadeTime,FadeWeight,Speed=1;
		public void SetActive(bool active)=>Active=active;
	}
	public static class MeshRenderer {public static void SetVisible(Entity entity,bool visible)=>entity.Visible=visible;}
	public static class Animation
	{
		public static int ClipCount(Entity entity)=>6;
		public static int Find(Entity entity,string name)=>Array.IndexOf(new[]{"Idle","Walk","Chop","Mine","Attack","Hit"},name);
		public static int CurrentClip(Entity entity)=>entity.Clip;
		public static float GetTime(Entity entity)=>entity.Time;
		public static void SetTime(Entity entity,float time)=>entity.Time=time;
		public static void SetPlaybackSpeed(Entity entity,float speed)=>entity.Speed=speed;
		public static void CrossFade(Entity entity,int clip,float duration)
		{entity.FadeTime=entity.Time;entity.FadeWeight=1;entity.Time=0;entity.Clip=clip;entity.CrossFades++;}
		public static void Tick(Entity entity,float dt)
		{if(!entity.Active)return;entity.Time+=dt*entity.Speed;entity.FadeTime+=dt*entity.Speed;entity.FadeWeight=MathF.Max(0,entity.FadeWeight-dt/.18f);}
	}
}
