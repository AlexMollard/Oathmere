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
Check(parts.Length==52 && data.Parts.Count==48,"actual model has48 body parts and four legacy tools");
using JsonDocument model=JsonDocument.Parse(File.ReadAllText(Path.Combine(folder,"OathmereAdultModular.gltf")));
Animation.Names=model.RootElement.GetProperty("animations").EnumerateArray().Select(x=>x.GetProperty("name").GetString()!).ToArray();
Check(Animation.Names.Length==10,"actual runtime model supplies ten named motions");

Entity MakeActor(string prefab)
{
    string document=File.ReadAllText(Path.Combine(repository,"game/assets/prefabs",prefab+".prefab.toml"));
    string[] names=Regex.Matches(document,"^name = '([^']+)'",RegexOptions.Multiline).Select(m=>m.Groups[1].Value).ToArray();
    Check(names.Length==53 && names[0]==prefab,"actual prefab declares one root and52 unique children");
    Entity actor=new(prefab);foreach(string name in names.Skip(1))actor.Children.Add(new(name));return actor;
}
bool Expected(JsonElement p,AvatarStyle style,int armor)
{
    int body=p.GetProperty("bodyType").GetInt32();if(body!=style.BodyType)return false;
    string name=p.GetProperty("name").GetString()!,outfit=p.GetProperty("outfit").GetString() ?? "";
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
    AvatarVisual visual=new(root,data);Check(visual.PartCount==48,"adapter discoversall actual body parts independently of prefab default");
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
                string outfit=part.GetProperty("outfit").GetString()!;
                string texture=manifest.GetProperty("colorways").GetProperty(outfit)[clothing].GetString()!;
                Check(entity.Texture==ModularAvatarManifest.Root+texture,"actual source colorway reaches correct outfit: "+name);
                Check(File.Exists(Path.Combine(folder,texture)),"referenced clothing texture exists");
            }
        }
        Check(unrelated.Visible && unrelated.Color==Vector3.One && unrelated.Texture==null,"adapter does not change non-avatar scene children");
    }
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
Console.WriteLine($"Avatar adapter actual-manifest suite: {checks} assertions passed.");

// The production rules only need the preexisting weapon classifier here.
public static class InventoryUiLogic
{
    public static bool IsWeapon(string item)=>item is "bronze_axe" or "bronze_pickaxe" or "bronze_sword" or "copper_sword";
}
namespace AetherCore
{
    public sealed class Entity(string name)
    {
        private static uint next;
        public string Name=name;public uint Id=++next;public bool Visible=true;
        public List<Entity> Children=new();public int ChildCount=>Children.Count;public Entity GetChild(int index)=>Children[index];
        public Vector3 Color=Vector3.One;public string? Texture;public int Clip=-1;public float Time,Speed=1;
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
        public static string[] Names=[];
        public static int ClipCount(Entity entity)=>Names.Length;public static int Find(Entity entity,string name)=>Array.IndexOf(Names,name);
        public static int CurrentClip(Entity entity)=>entity.Clip;public static float GetTime(Entity entity)=>entity.Time;
        public static void SetPlaybackSpeed(Entity entity,float speed)=>entity.Speed=speed;
        public static void CrossFade(Entity entity,int clip,float duration){entity.Clip=clip;entity.Time=0;}
        public static void Tick(Entity entity,float delta)=>entity.Time+=delta*entity.Speed;
    }
}
