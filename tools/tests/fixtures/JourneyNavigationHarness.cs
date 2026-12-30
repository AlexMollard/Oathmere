using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;

// A value type like the engine's: default(Entity) is invalid, and each created entity has its own identity.
record struct Entity {static int next;public int Id=++next;public bool IsValid=true;public Vector3 Position;public Entity(){}public void SetActive(bool b){}public void SetParent(Entity p){}}
enum Key {M,Escape}
enum MouseButton {Left,Right}
static class Input {public static Vector2 ScrollDelta;public static bool IsKeyPressed(Key k)=>false;public static bool IsMousePressed(MouseButton b)=>false;public static bool IsMouseReleased(MouseButton b)=>false;public static bool IsMouseDown(MouseButton b)=>false;}
static class Ui {
 public static Entity? Activated;public static Entity CreateImage(Entity p)=>new();
 public static bool WasActivated(Entity e)=>e==Activated;public static bool IsEditing(Entity e)=>false;
 public static void SetImageColor(Entity e,Vector4 c){}public static void SetImageTexture(Entity e,string s){}public static void SetImageCornerRadius(Entity e,float r){}public static void SetClip(Entity e,bool b){}public static void SetTextWrap(Entity e,bool b){}
 public static void SetImageShape(Entity e,UiImageShape s,Vector4 p=default){}public static void SetImageStroke(Entity e,float w,Vector4 c){}public static void SetImageGradient(Entity e,UiGradient g,Vector4 a,Vector4 b,Vector4 c,float m){}
 public static void SetAnchors(Entity e,Vector2 min,Vector2 max){}public static void SetOffsets(Entity e,Vector2 min,Vector2 max){}
}
enum UiImageShape {Rect,Circle,Polygon,Ring}
enum UiGradient {Linear,Radial}
static class HudTheme {public static readonly Vector4 Accent=Vector4.One,Outer=Vector4.Zero;}
class Widgets {public Entity Own(Entity e)=>e;}
class Notice {public void Show(string s){}}
class Harness {
 class Actor {public string Name="";public Vector3 Target;}
 class Foe {public int Id;public string Kind="";public Actor Actor=new();}readonly List<Foe> foes=new();
 class Resource {public int Id;public string Kind="",Visual="",Name="",Description="",Yield="";public Vector3 Position;}
 class Station {public int Id;public string Name="",Description="";public Vector3 Position;}
 class MapFeature {public Entity Icon=new();public Vector2 Point,Extent;public bool Visible;}
 class MapLocation {public Entity Label=new();public Vector2 Position;public string Name="",Description="";public bool Region,Visible;public Vector4 Bounds;public int Target;}
 readonly List<MapFeature> minimapFeatures=new();readonly List<MapLocation> mapLocations=new();readonly Dictionary<int,int> residentMapFeatures=new();readonly Dictionary<int,Actor> residents=new();readonly List<Resource> resources=new();readonly Dictionary<int,Resource> resourcesById=new();readonly List<Station> stations=new();
 Entity canvas=new(),nameBox=new(),mapPlayerHalo=new(),minimapPlayer=new(),mapDestination=new(),mapLegend=new(),mapCloseButton=new(),marker=new();
 Entity minimapPanel=new(),minimapTitle=new(),mapPathClip=new(){IsValid=false},mapPathImage=new();readonly Entity[] mapControls=new Entity[6];readonly Widgets hudWidgets=new();readonly Notice commandNotice=new();
 Actor guide=new(),slime=new(),warden=new();int guideId=101,slimeId=201,wardenId=202;
 Vector2 minBounds,maxBounds,mapPress,mapPrevious;WorldMapView atlasView=null!,localMapView=null!;
 float minimapLayoutWidth,minimapLayoutHeight,mapLastZoom,HudWidth=1280,HudHeight=720,MapDestinationX,MapDestinationZ,markerLife;
 void SetBackpackClosed(bool closed){} bool MapHasDestination,MapPanning,mapPointerHeld,CameraDragging,SkillsOpen,BackpackOpen,MapExpanded,ContextOpen,CompactOverlay,Connected=true;
 string SelectedItem="",MapSelectionName="",MapInspection="",mapSelectionDescription="",MapHoverName="",EquippedWeapon="copper_sword",CurrentAction="idle";int selectedItemSlot,AdventureStage=2,Logs,Ore,CopperBars,CopperSwords,Bread=0,Coins=1;
 bool WardenCombatNearby=false;readonly Dictionary<string,int> inventory=new();readonly List<(string Type,Vector2 Ground)> commands=new();Vector2 HudPointer=>new(-100,-100);
 static readonly Vector4 Gold=Vector4.One,Cream=Vector4.One,Bright=Vector4.One;
 // Ember minimap ring: art and sockets are not under test here; the disc children and studs are.
 Entity mapVignette=new(),mapObjective=new(),mapFacing=new(),mapNorthButton=new(),mapAtlasButton=new();Vector4 mapPlateRect;float targetYaw;
 void BuildMinimapRing(){}void BuildMinimapSockets(){}
 static float Number(JsonElement e,string k)=>e.GetProperty(k).GetSingle();static int Integer(JsonElement e,string k)=>e.GetProperty(k).GetInt32();static string Text(JsonElement e,string k)=>e.GetProperty(k).GetString()??"";static Vector3 Position(JsonElement e)=>new(Number(e,"x"),0,Number(e,"z"));
 static Entity Panel(Vector2 a,float x,float y,float w,float h)=>new();static Entity FramedPanel(Vector2 a,float x,float y,float w,float h)=>new();static Entity TextElement(Vector2 a,float x,float y,float w,float h,string t,float font,Vector4 c)=>new();static Entity Button(string s,Vector2 a,float x,float y,float w,float h)=>new();
 void UpdateMinimap(){}void CancelInventoryGesture(){}void CloseContext()=>ContextOpen=false;void ResetWardrobe(){}void SetSkillsOpen(bool b)=>SkillsOpen=b;
 Vector2 MapPlayer()=>new(.5f,-9.5f);string RegionAt(Vector2 p)=>"Willowmere";MapLocation? HoverMapLocation(Vector2 p)=>null;
 static bool Contains(Vector4 r,Vector2 p)=>p.X>=r.X&&p.X<=r.X+r.Z&&p.Y>=r.Y&&p.Y<=r.Y+r.W;
 Vector3 GroundMarker(Vector2 p)=>new(p.X,0,p.Y);void SendCommand(string type,Vector2 ground=default)=>commands.Add((type,ground));
 JourneyGoal CurrentJourney()=>MainJourney();bool TryLocalJourneyDestination(out Vector2 p){p=default;return false;}
 /* BUILD_MAP */
 /* MAP_INPUT */
 /* MAP_EXPANDED */
 /* SELECT_DESTINATION */
 /* MAIN_JOURNEY */
 /* JOURNEY_DESTINATION */
 /* SHOW_JOURNEY */
 void Load(JsonElement root){var bounds=root.GetProperty("bounds");minBounds=new(Number(bounds,"minX"),Number(bounds,"minZ"));maxBounds=new(Number(bounds,"maxX"),Number(bounds,"maxZ"));guide.Target=Position(root.GetProperty("guide"));slime.Target=Position(root.GetProperty("slime"));warden.Target=Position(root.GetProperty("warden"));foreach(var r in root.GetProperty("resources").EnumerateArray()){var resource=new Resource{Id=Integer(r,"id"),Kind=Text(r,"kind"),Position=Position(r)};resources.Add(resource);resourcesById.Add(resource.Id,resource);}foreach(var s in root.GetProperty("stations").EnumerateArray())stations.Add(new(){Id=Integer(s,"id"),Name=Text(s,"name"),Position=Position(s)});BuildMinimap(root);}
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 public static void Main(string[] args){
  string world=File.ReadAllText(args[0]);
  foreach(bool authored in new[]{false,true}){
   JsonNode document=JsonNode.Parse(world)!;Vector2 expected;document["landmarks"]!.AsArray().First(x=>x!["name"]!.GetValue<string>()=="Slime meadow")!["description"]="The training clearing.";
   if(authored){JsonNode landmark=document["landmarks"]!.AsArray().First(x=>x!["name"]!.GetValue<string>()=="Slime meadow")!;landmark["target"]=201;landmark["x"]=26.5;landmark["z"]=-18.5;expected=new(26.5f,-18.5f);}else expected=new(document["slime"]!["x"]!.GetValue<float>(),document["slime"]!["z"]!.GetValue<float>());
   using var root=JsonDocument.Parse(document.ToJsonString());var client=new Harness();client.Load(root.RootElement);
   Check(client.CurrentJourney().Destination=="slime","exact stage2/0bread/1coin scenario does not request supply coins");
   Check(client.mapLocations.Count(x=>x.Target==201)==1,"slime objective lacks one unambiguous target pin");
   Check(client.mapLocations.Count(x=>!x.Region&&x.Name=="Slime meadow"&&x.Position==expected)==1&&client.minimapFeatures.Count(x=>x.Point==expected&&x.Extent==Vector2.Zero)==1,"same-name same-point authored/fallback pin creates duplicate labels or icons");
   Check(client.mapLocations.Single(x=>x.Target==201).Description=="The training clearing.","authored description or nonzero target identity was lost during pin merge");
   client.ShowJourneyOnMap();Check(client.MapExpanded&&client.MapHasDestination&&Vector2.Distance(new(client.MapDestinationX,client.MapDestinationZ),expected)<.001f,"supply objective Show on map silently fails or ignores authored target");
   Check(client.commands.Count==0,"objective lookup sends unintended gameplay command");
   Ui.Activated=client.mapControls[5];Check(client.HandleMapInput(),"ordinary Atlas Travel was not consumed");Ui.Activated=null;
   Check(client.commands.Count==1&&client.commands[0].Type=="move"&&Vector2.Distance(client.commands[0].Ground,expected)<.001f&&!client.MapExpanded,"ordinary objective route must walk to destination without an attack bypass");
  }
  JsonNode missing=JsonNode.Parse(world)!;var landmarks=missing["landmarks"]!.AsArray();int[] fallbackTargets={101,601,602,603,604,202};
  foreach(JsonNode? landmark in landmarks.ToArray())if(landmark?["target"] is JsonNode target&&fallbackTargets.Contains(target.GetValue<int>()))landmarks.Remove(landmark);
  using(var root=JsonDocument.Parse(missing.ToJsonString())){
   var client=new Harness();client.Load(root.RootElement);
   foreach(int id in fallbackTargets)Check(client.mapLocations.Count(p=>p.Target==id)==1,"missing authored landmark loses fallback target identity: "+id);
   foreach(int id in fallbackTargets){
    client.AdventureStage=id==101?0:id is 601 or 602?1:id==604?4:2;client.Logs=id==101?5:3;client.Ore=4;client.CopperBars=id==602?2:0;client.CopperSwords=0;client.EquippedWeapon=client.AdventureStage==2?"copper_sword":"";client.Bread=id==202?2:0;client.Coins=4;
    Vector2 expected=id==101?new(client.guide.Target.X,client.guide.Target.Z):id==202?new(client.warden.Target.X,client.warden.Target.Z):client.stations.Where(s=>s.Id==id).Select(s=>new Vector2(s.Position.X,s.Position.Z)).Single();
    client.ShowJourneyOnMap();Check(client.MapExpanded&&Vector2.Distance(new(client.MapDestinationX,client.MapDestinationZ),expected)<.001f,"fallback journey goal cannot select its real actor/station position: "+id);
    client.commands.Clear();Ui.Activated=client.mapControls[5];client.HandleMapInput();Ui.Activated=null;
    Check(client.commands.Count==1&&client.commands[0].Type=="move"&&Vector2.Distance(client.commands[0].Ground,expected)<.001f,"fallback route sends more than ordinary Travel move: "+id);
   }
  }
  JsonNode separate=JsonNode.Parse(world)!;var separateLandmarks=separate["landmarks"]!.AsArray();Vector2 meadow=new(separate["slime"]!["x"]!.GetValue<float>(),separate["slime"]!["z"]!.GetValue<float>());
  separateLandmarks.Add(new JsonObject{{"name","Another clearing marker"},{"x",meadow.X},{"z",meadow.Y},{"target",99999}});
  separateLandmarks.Add(new JsonObject{{"name","Slime meadow"},{"x",meadow.X+1},{"z",meadow.Y}});
  separate["regions"]!.AsArray().Add(new JsonObject{{"name","Slime meadow"},{"description","A semantic region, not a point marker."},{"bounds",new JsonObject{{"minX",meadow.X-1},{"maxX",meadow.X+1},{"minZ",meadow.Y-1},{"maxZ",meadow.Y+1}}}});
  using(var root=JsonDocument.Parse(separate.ToJsonString())){var client=new Harness();client.Load(root.RootElement);Check(client.mapLocations.Count(p=>!p.Region&&p.Position==meadow)==2,"different named pins at one point must remain distinct");Check(client.mapLocations.Count(p=>!p.Region&&p.Name=="Slime meadow")==2,"same name at different positions must remain distinct");Check(client.mapLocations.Any(p=>p.Region&&p.Name=="Slime meadow"&&p.Position==meadow),"semantic region was incorrectly merged into a point pin");}
  JsonNode conflict=JsonNode.Parse(world)!;conflict["landmarks"]!.AsArray().Add(new JsonObject{{"name","Slime meadow"},{"x",meadow.X},{"z",meadow.Y},{"target",99999}});
  using(var root=JsonDocument.Parse(conflict.ToJsonString())){var client=new Harness();client.Load(root.RootElement);var coincident=client.mapLocations.Where(p=>!p.Region&&p.Name=="Slime meadow"&&p.Position==meadow).ToArray();Check(coincident.Length==2&&coincident.Any(p=>p.Target==201)&&coincident.Any(p=>p.Target==99999),"distinct nonzero coincident targets must both remain selectable without load failure");foreach(var pin in coincident){client.SelectMapDestination(pin.Position,pin);Check(client.MapHasDestination&&new Vector2(client.MapDestinationX,client.MapDestinationZ)==pin.Position,"coincident semantic pin cannot be selected");}}
  using(var root=JsonDocument.Parse(world)){var client=new Harness();client.Load(root.RootElement);Check(client.mapLocations.Single(p=>p.Target==201).Description=="Starter combat training","missing authored copy overwrites useful fallback description with generic text");}
  Console.WriteLine("Actual slime objective pin and ordinary map Travel dispatch passed");
 }
}
