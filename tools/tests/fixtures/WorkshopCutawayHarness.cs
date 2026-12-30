using System;
using System.Collections.Generic;
using System.Numerics;
using System.Linq;
namespace AetherCore {class Entity {}}

public class Entity
{
 public string Name="";public Vector3 Position;public List<Entity> Children=new();public bool Visible=true;public bool Valid=true;
 public bool ActiveInHierarchy=>Valid;public int ChildCount=>Children.Count;public Entity GetChild(int i)=>Children[i];
}
static class World {public static bool IsValid(Entity? e)=>e!=null&&e.Valid;}
static class Scene {public static Entity Root=new();public static Entity Find(string name)=>Root;}
static class MeshRenderer {public static void SetVisible(Entity e,bool visible)=>e.Visible=visible;}
enum MouseButton {Middle}
static class Input {public static Vector2 MousePosition;public static bool IsMouseDown(MouseButton b)=>false;}
static class AdventureUiLogic {public static string StationAction(int id)=>"Smelt copper";}
class History {public void Reset(){}}
class Label {public void Track(Vector3 p,string text){}}
class Actor {public object? Animation=new();public Entity Entity=new();public string Name="Enemy";public Vector3 Target;public History Positions=new(),Motion=new();public Label Label=new();public readonly Queue<(int Tick,string Action)> PendingActions=new();}
class Resource {public string Kind="",Name="",Yield="ore";public bool Depleted,CanopyHidden;public float TrunkHalfX,TrunkHalfZ,PickHalfX,PickHalfZ,TrunkHeight,PickHeight;public Vector3 Position;public int Id;}
class GroundDrop {public Vector3 Position;public int Id;public string Item="";}
class Foe {public required int Id;public string Kind="rat";public required Actor Actor;public bool Alive,Seen;}
class Station {public Vector3 Position;public int Id;}

public sealed partial class OathmereClient
{
 /* HOUSE_TYPES */
 private sealed class SceneryInfo {public int Id,InteractionTarget;public string Name="",Kind="";public Vector4 Bounds;public float? BaseY;public HouseShell? Shell;public float Height;}
 class Campfire {public Vector3 Position;public int Seconds;}readonly Dictionary<int,Campfire> fires=new();
 float TerrainDistance(Vector3 origin,Vector3 direction)=>float.PositiveInfinity;bool TryGround(Vector2 pointer,out Vector2 point){point=default;return true;}
 readonly List<VillageHouse> houses=new();readonly Dictionary<int,Actor> actors=new(),residents=new();readonly HashSet<int> observedResidents=new();
 bool Connected=true;int PlayerId=1,InsideHouseId,HiddenRoofCount;float houseDiscoveryRetry;
 float CameraX,CameraY,CameraZ,CameraYaw=225,CameraPitch=42,CameraFov=45,ScreenWidth=1374,ScreenHeight=773;
 bool CameraDragging,slimeAlive,WardenAlive;int slimeId=2,wardenId=3,guideId=4,hoverTarget;string hoverCommand="",hoverName="";
 Actor? slime,warden;Actor guide=new(){Target=new(100,0,100)};
 List<Resource> resources=new();Dictionary<int,Resource> resourcesById=new();Dictionary<int,GroundDrop> groundItems=new();List<Station> stations=new();List<SceneryInfo> scenery=new();
 bool PointerOnHud()=>false;bool TryCombatPlateTarget(out int id){id=0;return false;}Actor? CombatActor(ulong id)=>null;
 bool TrySocialLabel(out int id){id=0;return false;}
 /* SOCIAL_BODY */
 void PickResidents(Action<Vector3,int,string,string,float,Vector3> candidate){}string ItemName(string item)=>item;string ItemIcon(string item)=>item;
 bool TryInteractionRay(out Vector3 origin,out Vector3 direction){origin=new(CameraX,CameraY,CameraZ);return PerspectiveCameraMath.TryRay(Input.MousePosition,new(ScreenWidth,ScreenHeight),origin,CameraYaw,CameraPitch,CameraFov,out direction);}
 float InteractionGroundHeight(float x,float z)=>0;void ResetStories(){}
 /* DISCOVER */
 /* CUTAWAYS */
 /* WALL_PICK */
 /* RESET */
 /* FOES */
 /* PICK */
 /* SCENERY_PICK */
 /* HOUSE_CONSTANTS */
 void Occupancy(float deltaTime){/* OCCUPANCY */}
 static int checks;
 static void Check(bool condition,string text){checks++;if(!condition)throw new Exception(text);}
 void Camera(float x,float z){CameraX=x;CameraZ=z;CameraY=12.88435f;UpdateHouseCutaways();}
 void Run()
 {
  VillageHouse house=new(){Id=303,Bounds=new(9,-6,15,0)};houses.Add(house);
  Scene.Root=new(){Name="House_303"};
  foreach(string name in new[]{"Roof_roof","Structure_woodlight","Cutaway_West_stone","Cutaway_East_stone","Cutaway_North_stone","Cutaway_South_stone"})Scene.Root.Children.Add(new(){Name=name});
  Actor local=new(){Entity=new(){Position=new(11.529369f,.04f,-3.869729f)}};actors[1]=local;
  Occupancy(.1f);Camera(2.07068f,-13.328418f);
  Check(InsideHouseId==303&&house.Hidden&&house.Walls.Count==4,"actual inside dispatch/discovery");
  Check(!Scene.Root.Children[0].Visible&&Scene.Root.Children[1].Visible,"roof hidden, floor retained");
  Check(!house.Walls[0].Entity.Visible&&!house.Walls[2].Entity.Visible&&house.Walls[1].Entity.Visible&&house.Walls[3].Entity.Visible,"baseline near walls only");
  // Camera azimuth crosses the axis by tiny amounts: no alternating visibility.
  for(int i=0;i<100;i++){Camera(12+(i%2==0 ? .001f : -.001f),-13);Check(house.Walls[0].Hidden,"axis hysteresis");}
  Camera(22,7);Check(!house.Walls[0].Hidden&&house.Walls[1].Hidden&&!house.Walls[2].Hidden&&house.Walls[3].Hidden,"opposing orbit restores old wall");
  Camera(2.07068f,-13.328418f);
  // Execute the actual production projection and station priority, followed by
  // the actual context scenery method using this same pointer/ray.
  stations.Add(new(){Id=601,Position=new(13,0,-4.5f)});
  scenery.Add(new(){Id=601,Bounds=new(11.885f,-5.13f,14.115f,-3.87f),Height=1.6f,BaseY=0});
  Vector3 at=stations[0].Position+Vector3.UnitY*.7f;
  Check(PerspectiveCameraMath.TryProject(at,new(ScreenWidth,ScreenHeight),new(CameraX,CameraY,CameraZ),CameraYaw,CameraPitch,CameraFov,out Vector2 pointer),"furnace projects");
  Input.MousePosition=pointer;Pick();Check(hoverTarget==601&&hoverCommand=="interact","actual Pick selects visible furnace");
  scenery.Add(new(){Id=303,Kind="building",Bounds=house.Bounds,Height=4});
  Check(TryWorkshopWallPick(new(8,1,-3),Vector3.UnitX,out float beyondDoor)&&beyondDoor>6,"west doorway is clear to the far wall");
  Check(TryWorkshopWallPick(new(8,.4f,-5),Vector3.UnitX,out float lower)&&lower<2,"lower wall remains examinable");
  Check(!TryWorkshopWallPick(new(8,1,-5),Vector3.UnitX*.1f+new Vector3(0,1,0),out _),"hidden upper wall does not form proxy");
  // A projected point on the near lower north band hits the same actual context
  // dispatch, not a duplicate mathematical predicate.
  at=new(11,.5f,-6);PerspectiveCameraMath.TryProject(at,new(ScreenWidth,ScreenHeight),new(CameraX,CameraY,CameraZ),CameraYaw,CameraPitch,CameraFov,out pointer);Input.MousePosition=pointer;
  Check(PickSceneryVolume()?.Id==303,"actual context lower-wall Examine");
  local.Entity.Position=new(8,0,-3);Occupancy(.1f);UpdateHouseCutaways();Check(Scene.Root.Children.All(e=>e.Visible),"exit exterior restoration");
  local.Entity.Position=new(11,0,-3);Occupancy(.1f);UpdateHouseCutaways();Connected=false;Occupancy(.1f);UpdateHouseCutaways();Check(Scene.Root.Children.All(e=>e.Visible),"disconnect restoration");
  Connected=true;Occupancy(.1f);UpdateHouseCutaways();ResetHouses();Check(Scene.Root.Children.All(e=>e.Visible)&&house.Walls.All(w=>!w.Hidden),"detach/reset restoration");
  // Rebind a scene after invalidating its old root; no old hidden state leaks.
  Scene.Root.Valid=false;Scene.Root=new(){Name="House_303",Children=new(){new(){Name="Cutaway_West_stone"},new(){Name="Roof_roof"}}};houseDiscoveryRetry=0;Occupancy(.1f);UpdateHouseCutaways();Check(house.Walls.Count==1&&house.Walls[0].Hidden,"scene rediscovery applies current camera");
  Console.WriteLine($"Actual workshop visibility/picking: {checks} checks passed");
 }
 static void Main()=>new OathmereClient().Run();
}
