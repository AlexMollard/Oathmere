using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using AetherCore;
namespace AetherCore {public class Entity {public string Name="";public bool ActiveInHierarchy=true;public Vector3 Position;}}
enum MouseButton {Middle}
static class Input {public static Vector2 MousePosition;public static bool IsMouseDown(MouseButton b)=>false;}
static class AdventureUiLogic {public static string StationAction(int id)=>id==601 ? "Smelt copper bar" : "Forge copper sword";}
class Actor {public object? Animation=new();public string Name="Player";public Vector3 Target=new(100,0,100);public Entity Entity=new();}
class Resource {public int Id;public string Kind="ore",Name="Copper ore",Description="Ore",Yield="ore";public bool Depleted,CanopyHidden;public Vector3 Position;public float PickHalfX=.9f,PickHalfZ=.9f,PickHeight=1.5f,TrunkHalfX=.4f,TrunkHalfZ=.4f,TrunkHeight=2;}
class Foe {public required int Id;public string Kind="rat";public required Actor Actor;public bool Alive,Seen;}
class Station {public int Id;public string Name="Station",Description="Description";public Vector3 Position;}
class GroundDrop {public int Id;public Vector3 Position;public string Item="";}
class Social {public bool IsMuted(ulong id)=>false;}
public sealed partial class OathmereClient
{
 /* HOUSE_TYPES */
 private sealed class SceneryInfo {public int Id,InteractionTarget;public string Name="Prop",Examine="Prop description",Kind="prop";public Vector4 Bounds;public float Height=1.5f;public float? BaseY;public HouseShell? Shell;}
 class Campfire {public Vector3 Position;public int Seconds;}readonly Dictionary<int,Campfire> fires=new();
 static bool HasRecipeWindow(int id)=>id is 601 or 602 or 605 or 606;float hill=float.PositiveInfinity;float TerrainDistance(Vector3 origin,Vector3 direction)=>hill;
 readonly List<VillageHouse> houses=new();readonly Dictionary<int,Actor> actors=new();
 readonly List<Resource> resources=new();readonly Dictionary<int,Resource> resourcesById=new();readonly List<Station> stations=new();readonly List<SceneryInfo> scenery=new();readonly Dictionary<int,GroundDrop> groundItems=new();
 Actor guide=new(),slime=new();Actor? warden;int guideId=101,slimeId=201,wardenId=202,InsideHouseId;
 bool slimeAlive,WardenAlive,Connected=true,CameraDragging;string hoverName="",hoverCommand="",SelectedItem="";int hoverTarget,labelledPlayer;
 float ScreenWidth=1374,ScreenHeight=773,CameraX,CameraY,CameraZ,CameraYaw=225,CameraPitch=42,CameraFov=45;
 Vector2 minBounds=new(-120,-120),maxBounds=new(120,120),contextGround;Social social=new();
 record struct MenuAction(string Label,string Command,string Item="",int Target=0,int Count=0,Vector2 Ground=default,int Slot=-1,string Equipment="weapon",string Hint="");
 List<MenuAction> opened=new();string title="";int commands;
 bool PointerOnHud()=>false;bool TryCombatPlateTarget(out int id){id=0;return false;}Actor? CombatActor(ulong id)=>null;
 int PlayerId=998;bool WorldLabelsVisible=false;
 bool SocialLabelHit(int id,Actor actor,out float score){score=0;return false;}
 bool TrySocialLabel(out int id){id=labelledPlayer;return id!=0;}
 /* SOCIAL_BODY */
 bool TryResident(int id,out Actor? actor){actor=null;return false;}string ResidentDescription(int id)=>"";
 void PickResidents(Action<Vector3,int,string,string,float,Vector3> candidate){}string ItemName(string id)=>id;string ItemIcon(string id)=>id;string ItemExamine(string id)=>id;
 void AddSpecialtyActions(int id,List<MenuAction> actions){if(id==602)actions.Add(new("Forge tempered sword","work","tempered_sword",602));}
 void OpenContext(string heading,List<MenuAction> actions){title=heading;opened=actions;}
 bool TryGround(Vector2 pointer,out Vector2 point){point=Vector2.Zero;return true;}
 bool TryInteractionRay(out Vector3 origin,out Vector3 direction){origin=new(CameraX,CameraY,CameraZ);return PerspectiveCameraMath.TryRay(Input.MousePosition,new(ScreenWidth,ScreenHeight),origin,CameraYaw,CameraPitch,CameraFov,out direction);}
 float InteractionGroundHeight(float x,float z)=>0;
 /* FOES */
 /* PICK */
 /* MENU */
 /* SCENERY_PICK */
 /* WALL_PICK */
 static int checks;
 static void Check(bool good,string text){checks++;if(!good)throw new Exception(text);}
 void Point(Vector3 target,float density=1)
 {
  ScreenWidth=1374*density;ScreenHeight=773*density;
  Vector3 eye=PerspectiveCameraMath.Position(new(11.75f,.84f,-3.75f),225,42,18);
  CameraX=eye.X;CameraY=eye.Y;CameraZ=eye.Z;
  Check(PerspectiveCameraMath.TryProject(target,new(ScreenWidth,ScreenHeight),eye,CameraYaw,CameraPitch,CameraFov,out Vector2 point),"point projects");Input.MousePosition=point;
 }
 void Run(string worldPath)
 {
  using JsonDocument world=JsonDocument.Parse(System.IO.File.ReadAllText(worldPath));
  foreach(var value in world.RootElement.GetProperty("stations").EnumerateArray())stations.Add(new(){Id=value.GetProperty("id").GetInt32(),Name=value.GetProperty("name").GetString()!,Position=new(value.GetProperty("x").GetSingle(),0,value.GetProperty("z").GetSingle())});
  // Authored602 whole-model edge is beyond the old projected38px centre circle.
  scenery.Add(new(){Id=602,Name="Village anvil",Bounds=new(9.425f,-4.875f,12.175f,-4.125f),Height=1.2475f,BaseY=0});
  foreach(float density in new[]{1f,2f})
  {
   Point(new(12.17f,1.05f,-4.5f),density);Pick();
   Check(hoverTarget==602&&hoverCommand=="interact","visible anvil edge must resolve602 at DPR"+density);
   OpenWorldMenu();Check(opened.Count(a=>a.Command=="recipes"&&a.Target==602)==1&&!opened.Any(a=>a.Command is "interact" or "work"),"same edge context opens the recipe window");
   Check(commands==0,"hover/menu opens without sending work");
   // A nearer opaque prop blocks both hover and the actual context dispatch.
   TryInteractionRay(out Vector3 eye,out Vector3 ray);Vector3 obstruction=eye+ray*3;
   scenery.Add(new(){Id=900,Name="Opaque crate",Bounds=new(obstruction.X-.2f,obstruction.Z-.2f,obstruction.X+.2f,obstruction.Z+.2f),BaseY=obstruction.Y-.2f,Height=.4f});
   Pick();Check(hoverTarget==900&&hoverCommand=="","near opaque prop wins");OpenWorldMenu();Check(title=="Opaque crate"&&!opened.Any(a=>a.Command=="interact"),"blocked context cannot borrow station action");scenery.RemoveAt(scenery.Count-1);
   labelledPlayer=999;actors[999]=new(){Name="Visible player label"};Pick();Check(hoverTarget==999,"explicit visible label wins");OpenWorldMenu();Check(title=="Visible player label"&&opened.Any(a=>a.Command=="social-invite")&&!opened.Any(a=>a.Command=="interact"),"label menu retains priority");labelledPlayer=0;
  }
  actors.Clear();scenery.Clear();
  foreach(float density in new[]{1f,2f})
  {
   Point(new(11,1,-4.5f),density);TryInteractionRay(out Vector3 eye,out Vector3 ray);
   Vector3 body=eye+ray*8;
   actors[999]=new(){Name="Remote torso",Entity=new(){Position=body-Vector3.UnitY}};
   Vector3 wall=eye+ray*11;
   scenery.Add(new(){Id=990,Name="Behind player",Bounds=new(wall.X-.5f,wall.Z-.5f,wall.X+.5f,wall.Z+.5f),BaseY=wall.Y-1,Height=2});
   Pick();Check(hoverTarget==999&&hoverScenery==null,"visible remote torso wins hover over farther opaque prop");
   OpenWorldMenu();Check(title=="Remote torso"&&opened.Count(a=>a.Command=="social-greet")==1&&opened.Count(a=>a.Command=="social-invite")==1,"visible torso offers social actions exactly once");
   wall=eye+ray*4;scenery[0].Bounds=new(wall.X-.5f,wall.Z-.5f,wall.X+.5f,wall.Z+.5f);scenery[0].BaseY=wall.Y-1;
   Pick();Check(hoverTarget==990,"near opaque wall blocks remote body hover");
   OpenWorldMenu();Check(title=="Behind player"&&!opened.Any(a=>a.Command.StartsWith("social-")),"occluded body cannot borrow social context");
   labelledPlayer=999;Pick();OpenWorldMenu();Check(hoverTarget==999&&title=="Remote torso"&&opened.Count(a=>a.Command=="social-invite")==1,"explicit player label retains priority over nearer wall");
   labelledPlayer=0;scenery.Clear();actors.Clear();
   Vector3 guideHome=guide.Target;guide.Target=new(11.75f,0,-3.75f);Point(guide.Target+new Vector3(.3f,.1f,0),density);Pick();
   Check(hoverTarget==guideId&&hoverCommand=="talk","clicking an NPC's feet hits its body, not only a circle at its chest");guide.Target=guideHome;
  }
  // Each independently authored physical proxy keeps its collision identity but
  // resolves one functional target, even when the same-ID visual bound overlaps.
  foreach((int proxy,int target) in new[]{(7010,602),(7011,601)})
  {
   scenery.Clear();JsonElement value=world.RootElement.GetProperty("scenery").EnumerateArray().Single(v=>v.GetProperty("id").GetInt32()==proxy);
   using JsonDocument declared=JsonDocument.Parse($"{{\"id\":{proxy},\"interactionTarget\":{target}}}");
   SceneryInfo physical=new(){Id=proxy,Name="Same name is not identity",Bounds=new(value.GetProperty("minX").GetSingle(),value.GetProperty("minZ").GetSingle(),value.GetProperty("maxX").GetSingle(),value.GetProperty("maxZ").GetSingle()),Height=value.GetProperty("pickHeight").GetSingle(),BaseY=0,InteractionTarget=ReadSceneryInteractionTarget(declared.RootElement,world.RootElement)};
   scenery.Add(physical);
   foreach(float density in new[]{1f,2f})
   {
    Point(new((physical.Bounds.X+physical.Bounds.Z)/2,.7f,(physical.Bounds.Y+physical.Bounds.W)/2),density);Pick();Check(hoverTarget==target&&hoverCommand=="interact","explicit proxy target at both densities");
    TryInteractionRay(out Vector3 eye,out Vector3 ray);Check(TryPickWorldVolume(eye,ray,out WorldPick hit)&&hit.Scenery!.Id==proxy&&hit.Target==target,"physical collision identity preserved");
    OpenWorldMenu();Check(opened.Count(a=>a.Command=="recipes"&&a.Target==target)==1,"one proxy action, no duplicate target");
   }
   physical.InteractionTarget=0;Pick();Check(hoverTarget==proxy&&hoverCommand=="","no name/proximity target inference");OpenWorldMenu();Check(!opened.Any(a=>a.Command=="interact"),"unaliased scenery owns Examine");
   physical.InteractionTarget=target;
   scenery.Add(new(){Id=target,Name="Functional station",Bounds=physical.Bounds,Height=physical.Height,BaseY=0});Pick();OpenWorldMenu();Check(hoverTarget==target&&opened.Count(a=>a.Command=="recipes")==1,"overlapping functional/proxy bounds share one target");
   // Load the actual asymmetric model's wider, symmetric logical fallback too.
   JsonElement logical=world.RootElement.GetProperty("scenery").EnumerateArray().Single(v=>v.GetProperty("id").GetInt32()==target);
   SceneryInfo fallback=scenery[^1];float cx=logical.GetProperty("x").GetSingle(),cz=logical.GetProperty("z").GetSingle();
   float hx=logical.GetProperty("pickHalfX").GetSingle(),hz=logical.GetProperty("pickHalfZ").GetSingle();
   fallback.Bounds=new(cx-hx,cz-hz,cx+hx,cz+hz);fallback.Height=logical.GetProperty("pickHeight").GetSingle();
   float actualTop=target==601?1.6f:1.2475f;
   Check(!TryPickWorldVolume(new(cx,actualTop+.1f,-10),Vector3.UnitZ,out _),"empty space above serialized model cannot select alias or logical fallback");
   float emptyWest=(fallback.Bounds.X+physical.Bounds.X)/2;
   Check(!TryPickWorldVolume(new(emptyWest,.5f,-10),Vector3.UnitZ,out _),"asymmetric empty west space cannot select logical station");
   Check(TryPickWorldVolume(new(physical.Bounds.X+.001f,.5f,-10),Vector3.UnitZ,out WorldPick edge)&&edge.Target==target&&edge.Scenery!.Id==proxy,"visible physical west edge retains alias identity");
   scenery.Remove(physical);
   Check(TryPickWorldVolume(new(emptyWest,.5f,-10),Vector3.UnitZ,out WorldPick legacy)&&legacy.Target==target,"logical fallback remains available without explicit physical alias");
  }
  foreach(string alias in new[]{"0","-1","true","\"601\"","601.0","601.5","9999","603"})
  {
   using JsonDocument bad=JsonDocument.Parse("{\"id\":7011,\"interactionTarget\":"+alias+"}");bool rejected=false;try{ReadSceneryInteractionTarget(bad.RootElement,world.RootElement);}catch(JsonException){rejected=true;}Check(rejected,"malformed/unknown/noncraft alias rejected: "+alias);
  }
  using(var bad=JsonDocument.Parse("{\"id\":602,\"interactionTarget\":601}"))
  {bool rejected=false;try{ReadSceneryInteractionTarget(bad.RootElement,world.RootElement);}catch(JsonException){rejected=true;}Check(rejected,"functional station cannot alias another station");}
  using(var duplicate=JsonDocument.Parse("{\"stations\":[{\"id\":601,\"kind\":\"furnace\"},{\"id\":601,\"kind\":\"furnace\"}]}"))
  using(var alias=JsonDocument.Parse("{\"id\":7011,\"interactionTarget\":601}"))
  {bool rejected=false;try{ReadSceneryInteractionTarget(alias.RootElement,duplicate.RootElement);}catch(JsonException){rejected=true;}Check(rejected,"ambiguous alias catalog rejected");}
  // Authored ore bounds cover real model edges; depletion follows actual
  // HarvestPart.Stump .45/.18/.45 scaling and never retains a full invisible box.
  scenery.Clear();resources.Clear();Resource ore=new(){Id=4,Position=new(0,0,5)};resources.Add(ore);resourcesById[4]=ore;
  foreach(float density in new[]{1f,2f})
  {
   ore.Position=new(11,0,-4.5f);Point(new(11.89f,1.4f,-4.5f),density);Pick();Check(hoverTarget==4&&hoverCommand=="gather","actual ore edge hover at both densities");OpenWorldMenu();Check(opened.Any(a=>a.Command=="gather"&&a.Target==4),"actual ore edge context Mine");
   ore.Depleted=true;Point(new(11.4f,.26f,-4.5f),density);Pick();Check(hoverTarget==4&&hoverCommand=="","actual depleted ore hit");OpenWorldMenu();Check(title==ore.Name&&!opened.Any(a=>a.Command=="gather"),"depleted ore context is Examine only");
   Point(new(11.89f,1.4f,-4.5f),density);Pick();Check(hoverTarget!=4,"depleted old extent is not clickable at either density");ore.Depleted=false;
  }
  ore.Position=new(0,0,5);
  Check(TryPickWorldVolume(new(.89f,1.4f,0),Vector3.UnitZ,out WorldPick picked)&&picked.Target==4&&picked.Command=="gather","whole ore edge");
  scenery.Add(new(){Id=901,Name="Wall",Bounds=new(-1,2,1,3),BaseY=0,Height=2});
  Check(TryPickWorldVolume(new(.89f,1.4f,0),Vector3.UnitZ,out picked)&&picked.Target==901,"near wall blocks ore edge");scenery.Clear();
  ore.Depleted=true;Check(!TryPickWorldVolume(new(.89f,1.4f,0),Vector3.UnitZ,out _),"depleted ore old extent is empty");
  Check(TryPickWorldVolume(new(.4f,.26f,0),Vector3.UnitZ,out picked)&&picked.Target==4&&picked.Command=="","depleted visible ore stays Examine only");ore.Depleted=false;
  Resource tree=new(){Id=1,Kind="tree",Name="Willow",Position=new(0,0,3),PickHalfX=1.5f,PickHalfZ=1.5f,PickHeight=5.8f};resources.Add(tree);resourcesById[1]=tree;ore.Position=new(1.1f,0,6);
  Check(TryPickWorldVolume(new(1.1f,1,0),Vector3.UnitZ,out picked)&&picked.Target==1,"opaque canopy blocks ore");
  Check(float.IsPositiveInfinity(picked.OcclusionDistance),"canopy foliage picks the tree without hiding the actors working beside it");
  Check(TryPickWorldVolume(new(0,1,0),Vector3.UnitZ,out picked)&&picked.Target==1&&MathF.Abs(picked.OcclusionDistance-2.6f)<.001f,"the trunk inside a visible canopy still hides what stands behind it");
  tree.CanopyHidden=true;Check(TryPickWorldVolume(new(1.1f,1,0),Vector3.UnitZ,out picked)&&picked.Target==4,"hidden canopy does not block ore");
  Check(TryPickWorldVolume(new(0,1,0),Vector3.UnitZ,out picked)&&picked.Target==1,"visible trunk still blocks");
  tree.Depleted=true;Check(TryPickWorldVolume(new(.2f,.2f,0),Vector3.UnitZ,out picked)&&picked.Target==1&&picked.Command=="","visible stump remains selectable");
  tree.Depleted=false;tree.CanopyHidden=false;resources.Remove(ore);resourcesById.Remove(4);
  scenery.Add(new(){Id=602,Bounds=new(-1,6,1,7),BaseY=0,Height=1.2475f});
  Check(TryPickWorldVolume(new(0,1,0),Vector3.UnitZ,out picked)&&picked.Target==1,"near tree blocks station");
  scenery.Add(new(){Id=902,Bounds=new(-1,.5f,1,1),BaseY=0,Height=2});
  Check(TryPickWorldVolume(new(0,1,0),Vector3.UnitZ,out picked)&&picked.Target==902,"near wall blocks tree and station");
  // Execute actual workshop-band code: hidden near uppers and doorway are
  // transparent; retained low walls and far uppers remain opaque.
  resources.Clear();resourcesById.Clear();scenery.Clear();InsideHouseId=303;
  VillageHouse house=new(){Id=303,Hidden=true,Bounds=new(9,-6,15,0)};houses.Add(house);
  foreach(Vector2 normal in new[]{new Vector2(-1,0),new Vector2(1,0),new Vector2(0,-1),new Vector2(0,1)})house.Walls.Add(new(){Normal=normal,Hidden=normal.X<0||normal.Y<0});
  scenery.Add(new(){Id=303,Kind="building",Name="Village Store",Bounds=house.Bounds,Height=4});
  scenery.Add(new(){Id=602,Bounds=new(9.425f,-4.875f,12.175f,-4.125f),BaseY=0,Height=1.2475f});
  Vector3 from=new(8,1,-5),to=new(10.8f,.7f,-4.5f);
  Check(TryPickWorldVolume(from,Vector3.Normalize(to-from),out picked)&&picked.Target==602,"hidden upper wall clears station");
  house.Walls[0].Hidden=false;Check(TryPickWorldVolume(from,Vector3.Normalize(to-from),out picked)&&picked.Target==303,"restored upper wall blocks station");
  from=new(8,1.2f,-3);Check(TryPickWorldVolume(from,Vector3.Normalize(to-from),out picked)&&picked.Target==602,"real doorway clears station");
  house.Walls[0].Hidden=true;from=new(8,.3f,-5);to=new(10.8f,.3f,-4.5f);Check(TryPickWorldVolume(from,Vector3.Normalize(to-from),out picked)&&picked.Target==303,"retained low wall blocks station");
  from=new(16,1,-4.5f);to=new(10.8f,.7f,-4.5f);Check(TryPickWorldVolume(from,Vector3.Normalize(to-from),out picked)&&picked.Target==303,"far opaque upper wall blocks station");
  scenery.RemoveAt(0);houses.Clear();InsideHouseId=0;
  Point(new(12.4f,2,-4.5f));Pick();Check(hoverTarget!=602,"outside station bounds never expands a screen circle");
  // A house stops the pointer with what is drawn: closed walls and roof, open doorway, no roof while it is hidden.
  // South wall from x=-3 to 3 with a door gap of 1 m, roof slab above; 25 cm cells.
  scenery.Clear();stations.Clear();
  using(var drawn=JsonDocument.Parse("{\"x\":0,\"y\":0,\"z\":10,\"cell\":0.25,\"walls\":[-12,0,-12,-2,12,-11,2,0,-12,12,12,-11],\"roof\":[-14,12,-14,14,13,14]}"))
   scenery.Add(new(){Id=310,Kind="building",Name="House",Bounds=new(-3,7,3,13),Height=3.5f,Shell=new(drawn.RootElement)});
  ore.Depleted=false;ore.Position=new(2,0,10);resources.Add(ore);resourcesById[4]=ore;
  Check(TryPickWorldVolume(new(2,1,0),Vector3.UnitZ,out picked)&&picked.Target==310,"a wall stops a click on what stands behind it");
  ore.Position=new(0,0,10);Check(TryPickWorldVolume(new(0,1,0),Vector3.UnitZ,out picked)&&picked.Target==4,"an open doorway lets the click through");
  Vector3 down=Vector3.Normalize(new(0,-1,.2f));Check(TryPickWorldVolume(new(0,9,8.4f),down,out picked)&&picked.Target==310,"a roof stops a click from above");
  InsideHouseId=310;Check(TryPickWorldVolume(new(0,9,8.4f),down,out picked)&&picked.Target==4,"the hidden roof of the house you are in does not");InsideHouseId=0;
  fires[900001]=new(){Position=new(0,0,4)};Check(TryPickWorldVolume(new(0,.3f,0),Vector3.UnitZ,out picked)&&picked.Target==900001&&picked.Command=="interact","a campfire can be clicked");fires.Clear();
  // Walking: a click on the wall goes to the near side of it, a hill in front leaves it to the ground point.
  resources.Clear();resourcesById.Clear();CameraX=2;CameraY=9;CameraZ=-4;Vector3 eye2=new(CameraX,CameraY,CameraZ);
  float yaw=CameraYaw,pitch=CameraPitch;
  foreach(float turn in new[]{0f,90,180,270}){CameraYaw=turn;CameraPitch=30;if(PerspectiveCameraMath.TryProject(new(2,1.5f,7),new(ScreenWidth,ScreenHeight),eye2,CameraYaw,CameraPitch,CameraFov,out Vector2 at)&&at.X>0&&at.X<ScreenWidth&&at.Y>0&&at.Y<ScreenHeight){Input.MousePosition=at;break;}}
  Check(TryWalkPoint(out Vector2 step)&&step.Y<7&&step.Y>4&&MathF.Abs(step.X-2)<1,"clicking a wall walks up to the face that was clicked: "+step);
  hill=3;Check(TryWalkPoint(out step)&&step==Vector2.Zero,"a hill in front of the house keeps the ground point");hill=float.PositiveInfinity;CameraYaw=yaw;CameraPitch=pitch;
  Console.WriteLine($"Actual nearest world picking: {checks} checks passed");
 }
 static void Main(string[] args)=>new OathmereClient().Run(args[0]);
}
