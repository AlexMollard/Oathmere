using System.Numerics;
using System.Text.Json;
using System.Text.RegularExpressions;
using AetherCore;

DirectoryInfo? directory=new(AppContext.BaseDirectory);
while(directory!=null && !File.Exists(Path.Combine(directory.FullName,"game/assets/vendor/quaternius/import-manifest.json")))directory=directory.Parent;
string repository=directory?.FullName ?? throw new Exception("Cannot locate actual avatar assets.");
string folder=Path.Combine(repository,"game/assets/vendor/quaternius");
string text=File.ReadAllText(Path.Combine(folder,"import-manifest.json"));
using JsonDocument source=JsonDocument.Parse(text);
JsonElement manifest=source.RootElement;
ModularAvatarManifest data=ModularAvatarManifest.Read(text) ?? throw new Exception("Manifest missing.");
var parts=manifest.GetProperty("parts").EnumerateArray().ToArray();
int checks=0;
void Check(bool condition,string message){checks++;if(!condition)throw new Exception(message);}
Check(parts.Length==75 && data.Parts.Count==66,"actual model has 66 body parts and nine tools");
using JsonDocument model=JsonDocument.Parse(File.ReadAllText(Path.Combine(folder,"OathmereAdultModular.gltf")));
Animation.Names=model.RootElement.GetProperty("animations").EnumerateArray().Select(x=>x.GetProperty("name").GetString()!).ToArray();
Check(Animation.Names.Length==14&&Animation.Names[12]=="Shoot"&&Animation.Names[13]=="Kindle"&&Animation.Names[11]=="Fish"&&Animation.Names[10]=="UnarmedAttack"&&Animation.Names.Take(10).SequenceEqual(new[]{"Idle","Walk","Run","Chop","Mine","Attack","Hit","Work","Hammer","Death"}),"actual runtime model retains ten established motions and appends UnarmedAttack and Fish");

Entity MakeActor(string prefab)
{
    string document=File.ReadAllText(Path.Combine(repository,"game/assets/prefabs",prefab+".prefab.toml"));
    string[] names=Regex.Matches(document,"^name = '([^']+)'",RegexOptions.Multiline).Select(m=>m.Groups[1].Value).ToArray();
    Check(names.Length==76 && names[0]==prefab,"actual prefab declares one root and 75 unique children");
    Entity actor=new(prefab);foreach(string name in names.Skip(1))actor.Children.Add(new(name));return actor;
}
bool Expected(JsonElement p,AvatarStyle style,int armor)
{
    string name=p.GetProperty("name").GetString()!,outfit=p.GetProperty("outfit").GetString() ?? "";
    if(outfit is "Plate" or "Leather" || p.GetProperty("slot").GetString()=="hands")return false;
    int body=p.GetProperty("bodyType").GetInt32();if(body!=style.BodyType)return false;
    string slot=p.GetProperty("slot").GetString() ?? "";
    int bit=slot switch{"head"=>1,"body"=>2,"legs"=>4,"feet"=>8,_=>0};
    if(outfit=="Peasant")return (armor&bit)==0;
    if(outfit=="Ranger")return (armor&bit)!=0;
    if(p.GetProperty("hair").ValueKind==JsonValueKind.Number)return (armor&1)==0 && p.GetProperty("hair").GetInt32()==style.Hair;
    if(name.EndsWith("Beard",StringComparison.Ordinal))return style.Beard && (armor&1)==0;
    return true; // Body-specific head, eyes and brows are always present.
}
Dictionary<string,string> Gear(int armor)
{
    Dictionary<string,string> gear=new();
    foreach(var item in new[]{(1,"head","ranger_hood"),(2,"body","ranger_body"),(4,"legs","ranger_legs"),(8,"feet","ranger_boots")})if((armor&item.Item1)!=0)gear[item.Item2]=item.Item3;
    if((armor&2)==0)gear["weapon"]="bronze_axe";return gear;
}
foreach(string prefab in new[]{"TravellerAnimated","GuideAnimated"})
{
    Entity root=MakeActor(prefab);Entity unrelated=new("UnrelatedFixture");root.Children.Add(unrelated);
    AvatarVisual visual=new(root,data);Check(visual.PartCount==66,"adapter discoversall actual body parts independently of prefab default");
    var entities=root.Children.ToDictionary(x=>x.Name,StringComparer.Ordinal);
    CharacterAnimationVisual animation=new(root,data.BodyNames,visual.IsVisible);
    for(int body=0;body<2;body++)for(int hair=0;hair<6;hair++)for(int skin=0;skin<4;skin++)for(int clothing=0;clothing<2;clothing++)for(int armor=0;armor<16;armor++)
    {
        AvatarStyle style=new(body,hair,skin,(skin+1)%4,clothing,(hair&1)==1);var gear=Gear(armor);visual.Apply(style,gear);
        animation.Step(1f/60,CharacterPose.Idle,0,"");
        foreach(JsonElement part in parts)
        {
            string name=part.GetProperty("name").GetString()!;Entity entity=entities[name];
            if(name.StartsWith("Tool",StringComparison.Ordinal)){Check(!entity.Visible,"body visibility never reveals a hidden tool");continue;}
            bool expected=Expected(part,style,armor);
            Check(entity.Visible==expected && visual.IsVisible(name)==expected,$"actual part {name}, body{body}, hair{hair}, armor{armor}: expected {expected}");
            string tint=part.GetProperty("colorRole").GetString() ?? "";
            if(tint is "skin" or "hair")
            {
                JsonElement color=manifest.GetProperty(tint=="skin" ? "skinColors" : "hairColors")[tint=="skin" ? skin : style.HairColor];
                Vector3 expectedColor=new(color[0].GetSingle(),color[1].GetSingle(),color[2].GetSingle());
                Check(entity.Color==expectedColor,"skin/hair isolated palette reaches actual material: "+name);
                Check(entity.Texture==null,"skin/hair UV textures never replaced with clothing atlas: "+name);
            }
            else if(tint=="clothing")
            {
                string outfit=part.GetProperty("outfit").GetString()!;if(outfit=="Plate")outfit="Peasant";
                string texture=manifest.GetProperty("colorways").GetProperty(outfit)[clothing].GetString()!;
                Check(entity.Texture==ModularAvatarManifest.Root+texture,"actual source colorway reaches correct outfit: "+name);
                Check(File.Exists(Path.Combine(folder,texture)),"referenced clothing texture exists");
            }
        }
        Check(unrelated.Visible && unrelated.Color==Vector3.One && unrelated.Texture==null,"adapter does not change non-avatar scene children");
    }
    var plate=new Dictionary<string,string>{["head"]="iron_helm",["body"]="copper_body",["hands"]="hound_gloves",["legs"]="hound_legs",["feet"]="iron_boots",["offhand"]="copper_shield",["trinket"]="iron_charm",["weapon"]="iron_mace"};
    visual.Apply(new(0,0,0,0,0,true),plate);visual.Hold("ToolMace","iron_mace",false);
    string Sheet(string name)=>ModularAvatarManifest.Root+manifest.GetProperty("gearSheets").GetProperty(name).GetString();
    foreach((string name,bool shown) in new[]{("MalePlateHead",true),("MaleHair0",false),("MaleBeard",true),("MalePlateBody",true),("MalePlateShirt",true),("MalePeasantBody",false),("MalePeasantArms",true),("MaleLeatherGloves",true),("MaleRangerArmsBracer",true),("MalePlateHands",false),("MaleRangerLegs",true),("MalePeasantLegs",false),("MalePlateLegs",false),("MalePlateFeet",true),("MalePeasantFeet",true),("Shield",true),("Ward",true),("FemalePlateBody",false)})
        Check(visual.IsVisible(name)==shown,"mixed plate and leather shows the worn pieces only: "+name);
    foreach((string name,string sheet) in new[]{("MalePlateHead","iron"),("MalePlateBody","copper"),("MaleLeatherGloves","hound"),("MalePlateFeet","iron"),("Shield","copper"),("Ward","iron"),("ToolMace","iron")})
        Check(entities[name].Texture==Sheet(sheet) && File.Exists(Path.Combine(folder,Path.GetFileName(Sheet(sheet)))),"each piece wears its own material: "+name);
    Check(entities["MaleRangerLegs"].Texture==ModularAvatarManifest.Root+manifest.GetProperty("colorways").GetProperty("Hound")[0].GetString(),"hound leather dyes the ranger cut");
    visual.Hold("ToolAxe","bronze_axe",true);Check(!visual.IsVisible("Shield") && entities["ToolAxe"].Texture==Sheet("worn"),"the shield is put away while both hands work");visual.Hold("","",false);Check(visual.IsVisible("Shield"),"the shield returns after work");
    AvatarStyle selected=new(1,4,3,2,1,true);var selectedGear=Gear(15);visual.Apply(selected,selectedGear);
    int materialWrites=Material.Writes,visibilityWrites=MeshRenderer.Writes;visual.Apply(selected,new Dictionary<string,string>(selectedGear));
    Check(Material.Writes==materialWrites && MeshRenderer.Writes==visibilityWrites,"identical public snapshots avoid repeated SDK changes");
    string before=visual.VisibleParts;visual.Apply(selected with{Skin=4},selectedGear);
    Check(visual.VisibleParts==before && Material.Writes==materialWrites,"invalid appearance leaves current complete visual intact");
    var authoritativeGear=new Dictionary<string,string>(selectedGear);
    visual.Apply(selected,AvatarPortraitVisibility.Equipment(true,selectedGear));
    animation.Step(.05f,CharacterPose.Idle,0,"ToolSword");
    foreach(JsonElement part in parts.Where(p=>!p.GetProperty("name").GetString()!.StartsWith("Tool",StringComparison.Ordinal)))
        Check(entities[part.GetProperty("name").GetString()!].Visible==Expected(part,selected,0),"portrait displays the selected hair and base clothing beneath every armor slot");
    Check(selectedGear.OrderBy(p=>p.Key).SequenceEqual(authoritativeGear.OrderBy(p=>p.Key)),"portrait never mutates authoritative equipment");
    AvatarPortraitVisibility mask=new();mask.Hide(root,toolsOnly:true);
    Check(!entities["ToolSword"].Visible,"portrait hides held equipment without changing its authoritative slot");
    mask.Restore();Check(entities["ToolSword"].Visible,"closing the portrait restores the previously visible held tool");
    visual.Apply(selected,AvatarPortraitVisibility.Equipment(false,selectedGear));
    foreach(JsonElement part in parts.Where(p=>!p.GetProperty("name").GetString()!.StartsWith("Tool",StringComparison.Ordinal)))
        Check(entities[part.GetProperty("name").GetString()!].Visible==Expected(part,selected,15),"closing the portrait restores current armor through the real adapter");
    // Switching bodies during every existing pose keeps hidden and visible parts
    // on the same full animation timeline; callbacks cannot resurrect old armor.
    foreach(CharacterPose pose in Enum.GetValues<CharacterPose>())
    {
        selected=selected with{BodyType=1-selected.BodyType};visual.Apply(selected,Gear((int)pose%16));
        animation.Step(.05f,pose,pose==CharacterPose.Run ? 4.16f : 2.6f,"ToolSword");
        foreach(Entity entity in root.Children.Where(e=>data.Parts.ContainsKey(e.Name)||e.Name.StartsWith("Tool",StringComparison.Ordinal)))Animation.Tick(entity,.05f);
        Entity probe=entities["Model"];
        foreach(Entity entity in root.Children.Where(e=>data.Parts.ContainsKey(e.Name)||e.Name.StartsWith("Tool",StringComparison.Ordinal)))
        {
            Check(entity.Clip==Array.IndexOf(Animation.Names,pose.ToString()),"actual clip names resolve for every body and hidden part: "+pose+" / "+entity.Name);
            Check(entity.Time==probe.Time,"hidden/visible parts and tools keep identical clocks after body switch");
            if(data.Parts.ContainsKey(entity.Name))Check(entity.Visible==visual.IsVisible(entity.Name),"animation callback preserves appearance visibility");
            else Check(entity.Visible==(entity.Name=="ToolSword"),"equipment tool visibility remains separate from appearance");
        }
    }
}
Check(ModularAvatarManifest.Read(null)==null && ModularAvatarManifest.Read("{}") ==null,"legacy fixtures retain explicit non-modular fallback");
{
    Entity root=MakeActor("TravellerAnimated");CharacterAnimationVisual visual=new(root,data.BodyNames);
    visual.Step(1f/60,CharacterPose.Attack,0,"",1f/60,.4f);
    foreach(Entity part in root.Children.Where(e=>data.Parts.ContainsKey(e.Name)||e.Name.StartsWith("Tool",StringComparison.Ordinal)))
    {
        Check(part.Time==.4f && part.Speed==0,"authored attack timeline reaches all visible/hidden primitives before IK");
        Animation.Tick(part,1f/60);Check(part.Time==.4f,"engine advance cannot drift held server-phase pose");
    }
    visual.Step(1f/60,CharacterPose.Idle,0,"",1f/60);
    Check(root.Children.First(e=>e.Name=="Model").Speed==1,"ordinary playback resumes after encounter timeline ends");
    uint recoveryModelId=visual.ModelId;
    visual.Step(1f/60,CharacterPose.Attack,0,"ToolSword",1f/60,.5f);
    visual.Reset();visual.Step(1f/60,CharacterPose.Idle,0,"",1f/60);
    foreach(Entity part in root.Children.Where(e=>data.Parts.ContainsKey(e.Name)||e.Name.StartsWith("Tool",StringComparison.Ordinal)))
        Check(part.Clip==Array.IndexOf(Animation.Names,"Idle") && part.FadeDuration==0 && part.Time==0 && part.Speed==1,"recovery snaps every body/hidden primitive to neutral without blending an old swing");
    Check(visual.ModelId==recoveryModelId,"recovery reset preserves the existing model binding");
    visual.Reset();visual.Step(1f/60,CharacterPose.Idle,0,"",1f/60);
    Check(root.Children.First(e=>e.Name=="Model").FadeDuration==0,"same-pose recovery still clears an in-flight transition");
    visual.Step(1f/60,CharacterPose.Walk,2.6f,"",1f/60);
    Check(root.Children.First(e=>e.Name=="Model").FadeDuration>0,"ordinary pose transitions retain crossfades after recovery");
}
Entity groundedRoot=MakeActor("TravellerAnimated");
CharacterAnimationVisual groundedAnimation=new(groundedRoot,data.BodyNames);
groundedAnimation.Step(1f/60,CharacterPose.Idle,0,"");
CharacterGroundingVisual grounding=new(groundedRoot,groundedAnimation);
grounding.Configure(data.FootContacts[0]);
int samples=Animation.PoseSamples;
for(int frame=0;frame<60;frame++)grounding.Step(1f/60,.02f,CharacterPose.Idle,point=>new GroundContact(new(point.X,.15f*point.X,point.Z),Vector3.Normalize(new(-.15f,1,0))));
Check(grounding.Ready && grounding.OverrideCount==7,"real FootPlacement solver supplies pelvis and both three-joint legs through game adapter");
Check(Animation.PoseSamples-samples==60 && Animation.LastAdvance==.02f,"game samples once per actor with the simulation delta for displayed-frame prediction");
Check(Animation.OverrideRoot==groundedRoot && Animation.LastOverrides.Length==7,"same skeleton corrections are submitted at actor root for all modular primitives");
GroundContact? DiagnosticGround(Vector3 point)=>new(new(point.X,.15f*point.X+.03f*point.Z,point.Z),Vector3.Normalize(new(-.15f,1,-.03f)));
void CheckContactDiagnostics(AvatarFootContactProfile profile,Matrix4x4 modelWorld)
{
    Animation.ModelWorld=modelWorld;grounding.Configure(profile);
    for(int frame=0;frame<60;frame++)grounding.Step(1f/60,.02f,CharacterPose.Idle,DiagnosticGround);
    grounding.Step(.25f,.02f,CharacterPose.Idle,DiagnosticGround,true);
    Check(grounding.Ready,"diagnostic source pose remains available after model or profile changes");
    Matrix4x4[] baseline=new Matrix4x4[11];Animation.SamplePose(groundedAnimation.Model,baseline,.02f);
    float[] reported=Regex.Matches(grounding.ContactSummary,"soleMin=([^,;]+)").Select(match=>float.Parse(match.Groups[1].Value,System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    Check(reported.Length==2,"diagnostics retain both complete weighted soles");
    AvatarFootInfluence[][][] soles={profile.LeftVertices!,profile.RightVertices!};
    for(int side=0;side<soles.Length;side++)
    {
        float minimum=float.PositiveInfinity;
        foreach(AvatarFootInfluence[] vertex in soles[side])
        {
            Vector3 world=Vector3.Zero;
            foreach(AvatarFootInfluence influence in vertex)
            {
                int joint=Animation.FindJoint(groundedAnimation.Model,influence.Joint),anchor=Animation.FindJoint(groundedAnimation.Model,influence.Anchor);
                Check(Matrix4x4.Invert(baseline[anchor],out Matrix4x4 inverse),"reference contact anchor is invertible");
                Matrix4x4 submitted=baseline[anchor];
                foreach(JointPoseOverride item in Animation.LastOverrides)if(item.Joint==anchor){submitted=item.Transform;break;}
                world+=Vector3.Transform(influence.Position,baseline[joint]*inverse*submitted*modelWorld)*influence.Weight;
            }
            minimum=MathF.Min(minimum,world.Y-DiagnosticGround(world)!.Value.Position.Y);
        }
        Check(float.IsFinite(reported[side]) && MathF.Abs(reported[side]-minimum)<.00006f,"cached diagnostic matrices match independent current-pose skinning after transform/profile changes");
    }
}
AvatarFootContactProfile diagnosticBase=data.FootContacts[0] ?? throw new Exception("Actual base-foot profile is missing.");
AvatarFootContactProfile diagnosticOutfit=data.FootContacts[^1] ?? throw new Exception("Actual outfit-foot profile is missing.");
CheckContactDiagnostics(diagnosticBase,Matrix4x4.Identity);
CheckContactDiagnostics(diagnosticBase,Matrix4x4.CreateRotationY(.4f)*Matrix4x4.CreateTranslation(2,.8f,-1));
CheckContactDiagnostics(diagnosticOutfit,Matrix4x4.Identity);
Animation.ModelWorld=Matrix4x4.Identity;
for(int frame=0;frame<60;frame++)grounding.Step(1f/60,.02f,CharacterPose.Idle,_=>null);
Check(grounding.OverrideCount==0 && Animation.LastOverrides.Length==0,"missing support fades and clears procedural offsets rather than freezing stale feet");
Animation.PoseReady=false;grounding.Step(1f/60,.02f,CharacterPose.Idle,_=>new GroundContact(Vector3.Zero,Vector3.UnitY));
Check(!grounding.Ready && Animation.LastOverrides.Length==0,"unloaded pose leaves no stale character correction");Animation.PoseReady=true;
Entity creatureRoot=new("MireWarden");creatureRoot.Children.Add(new("MireWarden stone"));creatureRoot.Children.Add(new("MireWarden wood"));
Animation.Names=Animation.Names.Take(10).ToArray();
CharacterAnimationVisual creatureAnimation=new(creatureRoot,new HashSet<string>{"MireWarden stone","MireWarden wood"});
creatureAnimation.Step(1f/60,CharacterPose.Idle,0,"");
Check(creatureAnimation.Model==creatureRoot.Children[0] && creatureAnimation.ClipCount==10,"creature material primitives share one discovered pose driver without modular clothing rules");
foreach(CharacterPose hiddenPose in new[]{CharacterPose.Attack,CharacterPose.Death})
{
    creatureAnimation.Step(1f/60,hiddenPose,0,"");creatureAnimation.Step(1f/60,CharacterPose.Idle,0,"");
    Check(creatureRoot.Children.All(e=>e.FadeDuration>0),"retained offscreen creature pose otherwise blends into alive reentry");
    uint retainedModel=creatureAnimation.ModelId;creatureAnimation.Step(1f/60,hiddenPose,0,"");creatureAnimation.Reset();creatureAnimation.Step(1f/60,CharacterPose.Idle,0,"");
    Check(creatureRoot.Children.All(e=>e.FadeDuration==0&&e.Clip==Array.IndexOf(Animation.Names,"Idle")),"interest reset prevents old Death/Attack from blending onto alive creature");
    Check(creatureAnimation.ModelId==retainedModel,"interest visual reset retains creature model bindings");
}
CharacterGroundingVisual creatureGrounding=new(creatureRoot,creatureAnimation,true);
GroundContact? CreaturePlane(Vector3 point)=>new(new(point.X,0,point.Z),Vector3.UnitY);
for(int frame=0;frame<60;frame++)creatureGrounding.Step(1f/60,.02f,CharacterPose.Idle,CreaturePlane,true);
Check(creatureGrounding.Ready && creatureGrounding.OverrideCount==7 && creatureGrounding.ContactSummary.Length>0,"null-profile Warden obtains owned procedural corrections and diagnostics");
var controllerField=typeof(CharacterGroundingVisual).GetField("controller",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!;
object? boundController=controllerField.GetValue(creatureGrounding);
creatureGrounding.Configure(null);creatureGrounding.Reset();
Check(!creatureGrounding.Ready && creatureGrounding.OverrideCount==0 && creatureGrounding.ContactSummary=="" && Animation.LastOverrides.Length==0,"interest reset clears null-profile Warden contacts, owned pose overrides and diagnostics");
Check(boundController!=null && ReferenceEquals(boundController,controllerField.GetValue(creatureGrounding)),"interest reset retains valid rig bindings instead of reallocating the controller");
creatureGrounding.Step(1f/60,.02f,CharacterPose.Idle,CreaturePlane,true);
Check(creatureGrounding.Ready && creatureGrounding.OverrideCount==7 && Animation.OverrideRoot==creatureRoot,"same bound Warden rig resumes cleanly after reentry");
SurfaceBodyPlacement slimeBody=new(new(0,.005f,0),new(-.48f,.0165f,.08f),new(.46f,.0165f,.06f));
GroundContact? Plane(Vector3 point)=>new GroundContact(new(point.X,.3f*point.X+.12f*point.Z,point.Z),Vector3.Normalize(new(-.3f,1,-.12f)));
Check(slimeBody.Step(Vector3.Zero,1f/60,Plane),"legless slime accepts a sloping support plane");
Quaternion tilt=Quaternion.CreateFromYawPitchRoll(0,slimeBody.EulerDegrees.X*MathF.PI/180,slimeBody.EulerDegrees.Z*MathF.PI/180);
Check(Vector3.Distance(Vector3.Transform(Vector3.UnitY,tilt),Plane(Vector3.Zero)!.Value.Normal)<.00001f,"legless body tilts onto the actual surface normal");
foreach(Vector3 contact in new[]{new Vector3(0,.005f,0),new Vector3(-.48f,.0165f,.08f),new Vector3(.46f,.0165f,.06f)})
{
    Vector3 world=Vector3.Transform(contact,tilt)+slimeBody.Position;
    Check(world.Y>=Plane(world)!.Value.Position.Y-.00001f,"legless creature contact remains above support after body tilt");
}
Check(!slimeBody.Step(Vector3.Zero,.016f,_=>null),"missing slime support does not fabricate a contact");
Console.WriteLine($"Avatar adapter actual-manifest suite: {checks} assertions passed.");

namespace AetherCore
{
    public struct JointPoseOverride {public int Joint;public Matrix4x4 Transform;public JointPoseOverride(int joint,Matrix4x4 transform){Joint=joint;Transform=transform;}}
    public sealed class Entity(string name)
    {
        private static uint next;
        public string Name=name;public uint Id=++next;public bool Visible=true;
        public List<Entity> Children=new();public int ChildCount=>Children.Count;public Entity GetChild(int index)=>Children[index];
        public Vector3 Color=Vector3.One;public string? Texture;public int Clip=-1;public float Time,Speed=1,FadeDuration;
    }
    public static class World {public static bool IsValid(Entity entity)=>entity!=null;}
    public static class MeshRenderer
    {
        public static bool GetVisible(Entity entity)=>entity.Visible;
        public static int Writes;public static void SetVisible(Entity entity,bool visible){Writes++;entity.Visible=visible;}
    }
    public static class Material
    {
        public static int Writes;
        public static void SetColor(Entity entity,Vector3 color){Writes++;entity.Color=color;}
        public static void SetTexture(Entity entity,string texture){Writes++;entity.Texture=texture;}
    }
    public static class Animation
    {
        public static Matrix4x4 ModelWorld=Matrix4x4.Identity;
        public static bool PoseReady=true;
        public static int PoseSamples;public static float LastAdvance;
        public static Entity? OverrideRoot;public static JointPoseOverride[] LastOverrides=[];
        private static readonly string[] Joints={"pelvis","thigh_l","calf_l","foot_l","ball_l","thigh_r","calf_r","foot_r","ball_r","ball_leaf_l","ball_leaf_r"};
        public static int FindJoint(Entity entity,string name)=>Array.IndexOf(Joints,name);
        public static int SamplePose(Entity entity,Span<Matrix4x4> pose,float advanceSeconds=0)
        {
            PoseSamples++;LastAdvance=advanceSeconds;if(!PoseReady)return 0;
            if(pose.Length<11)return 11;
            Vector3[] positions={new(0,.95f,0),new(.1f,.9f,0),new(.1f,.5f,.12f),new(.1f,.0923f,0),new(.1f,.025f,.18f),new(-.1f,.9f,0),new(-.1f,.5f,.12f),new(-.1f,.0923f,0),new(-.1f,.025f,.18f),new(.1f,.025f,.25f),new(-.1f,.025f,.25f)};
            for(int i=0;i<11;i++)pose[i]=Matrix4x4.CreateTranslation(positions[i]);return 11;
        }
        public static bool TryGetModelToWorld(Entity entity,out Matrix4x4 world){world=ModelWorld;return true;}
        public static bool SetPoseOverrides(Entity entity,ReadOnlySpan<JointPoseOverride> corrections){OverrideRoot=entity;LastOverrides=corrections.ToArray();return true;}
        public static string[] Names=[];
        public static int ClipCount(Entity entity)=>Names.Length;public static int Find(Entity entity,string name)=>Array.IndexOf(Names,name);
        public static int CurrentClip(Entity entity)=>entity.Clip;public static float GetTime(Entity entity)=>entity.Time;
        public static float ClipDuration(Entity entity)=>1;
        public static void SetPlaybackSpeed(Entity entity,float speed)=>entity.Speed=speed;
        public static void SetTime(Entity entity,float seconds)=>entity.Time=seconds;
        public static void CrossFade(Entity entity,int clip,float duration){entity.Clip=clip;entity.Time=0;entity.FadeDuration=duration;}
        public static void Tick(Entity entity,float delta)=>entity.Time+=delta*entity.Speed;
    }
}
