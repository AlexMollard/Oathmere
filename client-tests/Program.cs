using System.Numerics;
using System.Text.Json;

static void Check(bool ok, string what) { if (!ok) throw new Exception(what); }
Check(VillageProtocol.SnapshotAgeAfterPoll(11,20,true)==0,"fresh snapshot received after a long frame stall remains live");
Check(VillageProtocol.SnapshotAgeAfterPoll(11,2,false)>12,"real snapshot silence still times out");
Check(VillageProtocol.SnapshotAgeAfterPoll(3,.5f,false)==3.5f,"ordinary silent frames accumulate elapsed time");
Check(VillageProtocol.SnapshotAgeAfterPoll(11,.1f,true)==0,"accepted snapshot clears prior silence");
Console.WriteLine("4 Oathmere snapshot liveness assertions passed.");
var motion=new CharacterAnimationState();
motion.ObserveSnapshot(1,100,"gather");
Check(motion.Step(.1f,new(0,0,3),"tree")==CharacterPose.Walk,"walking toward an action takes locomotion priority");
Check(motion.Step(.1f,Vector3.Zero,"tree")==CharacterPose.Chop,"stationary gathering near canonical tree chops");
Check(motion.Step(.1f,Vector3.Zero,"ore")==CharacterPose.Mine,"canonical ore proximity selects mining");
Check(motion.Step(.1f,Vector3.Zero,"")==CharacterPose.Idle,"gather far from known resources stays idle");
motion.ObserveSnapshot(2,100,"attack");
Check(motion.Step(.1f,Vector3.Zero,"")==CharacterPose.Attack,"stationary accepted attack plays attack");
Check(motion.Step(.1f,new(3,0,0),"")==CharacterPose.Walk,"approaching attack walks");
motion.ObserveSnapshot(3,90,"attack");
Check(motion.Step(.1f,Vector3.Zero,"")==CharacterPose.Hit && motion.HitCount==1,"HP decrease triggers one hit");
motion.ObserveSnapshot(3,80,"idle");
Check(motion.Step(.35f,Vector3.Zero,"")==CharacterPose.Attack && motion.HitCount==1,"duplicate snapshots neither restart hit nor replace accepted action");
motion.ObserveSnapshot(4,85,"attack");
Check(motion.Step(.1f,Vector3.Zero,"")==CharacterPose.Attack && motion.HitCount==1,"damage inside cooldown does not restart reaction");
motion.Step(.7f,Vector3.Zero,"");motion.ObserveSnapshot(5,75,"idle");
Check(motion.Step(.01f,Vector3.Zero,"")==CharacterPose.Hit && motion.HitCount==2,"new damage after cooldown reacts once");
motion.Step(.6f,Vector3.Zero,"");motion.ObserveSnapshot(6,100,"idle");
Check(motion.Step(.1f,Vector3.Zero,"")==CharacterPose.Idle,"healing or instant respawn never invents death");
Check(CharacterAnimationState.Facing(179,-179,.1f)>179,"facing follows shortest arc across wrap");
Check(MathF.Abs(CharacterAnimationState.Facing(0,90,.1f)-90)>1,"facing eases instead of snapping");
Check(CharacterAnimationState.WalkSpeed(0)==.45f && CharacterAnimationState.WalkSpeed(100)==1.8f,"walk cadence is bounded");
var clips=new CharacterClipSelection();
Check(clips.Transition(CharacterPose.Chop,_=>-1)==-1,"delayed model has no invalid clip transition");
int FindIdle(string name)=>name=="Idle" ? 3 : -1;
Check(clips.Transition(CharacterPose.Chop,FindIdle)==3,"missing action falls back to idle when model becomes ready");
Check(clips.Transition(CharacterPose.Chop,FindIdle)==-1,"missing action fallback does not restart idle every frame");
int FindReady(string name)=>name=="Chop" ? 4 : name=="Idle" ? 3 : -1;
Check(clips.Transition(CharacterPose.Chop,FindReady)==4,"late arriving action replaces fallback");
Check(clips.Transition(CharacterPose.Chop,FindReady)==-1,"repeated visual state preserves playback time");
Check(clips.Transition(CharacterPose.Hit,name=>name=="Hit" ? 5 : FindReady(name))==5,"hit enters a distinct clip once");
var replacement=new CharacterAnimationState();replacement.ObserveSnapshot(1,75,"idle");
Check(replacement.Step(.1f,Vector3.Zero,"")==CharacterPose.Idle && replacement.HitCount==0,"removed actor leaves no hit or snapshot history in replacement");
Check(CharacterAnimationState.Tool(CharacterPose.Mine,"bronze_sword",true)=="ToolSword","local visual follows actual private equipment even while gathering");
Check(CharacterAnimationState.Tool(CharacterPose.Chop,"",false)=="ToolAxe" && CharacterAnimationState.Tool(CharacterPose.Mine,"",false)=="ToolPickaxe","remote public gathering activity selects tool");
Check(CharacterAnimationState.Tool(CharacterPose.Attack,"bronze_sword",false)=="","remote attack does not reveal or invent private equipment");
Check(CharacterAnimationState.Tool(CharacterPose.Idle,"",true)=="","unarmed local player has no held weapon");
Console.WriteLine("25 Oathmere character state/clip assertions passed.");
var edgeMenu=new Vector4(880,290,250,145);
Check(InventoryUiLogic.ContextTextRect(edgeMenu,-1)==new Vector4(888,295,234,19),"menu heading uses absolute canvas coordinates");
Check(InventoryUiLogic.ContextTextRect(edgeMenu,0)==new Vector4(890,317,230,22),"first action uses absolute panel-relative offset");
Check(InventoryUiLogic.ContextTextRect(edgeMenu,4)==new Vector4(890,413,230,22),"last action stays inside clamped menu");
Console.WriteLine("3 Oathmere context text geometry assertions passed.");
var widgets=new UiWidgetOwnership<int>();var destroyedWidgets=new List<int>();
widgets.Own(1);widgets.Own(2);widgets.Own(3);widgets.DestroyAll(destroyedWidgets.Add);
Check(destroyedWidgets.SequenceEqual(new[]{3,2,1}),"menu children explicitly destroy before panel");
widgets.DestroyAll(destroyedWidgets.Add);
Check(destroyedWidgets.Count==3,"closed menu has no retained widgets or double destruction");
for(int cycle=0;cycle<25;cycle++){widgets.Own(1);widgets.Own(2);widgets.Own(3);widgets.DestroyAll(destroyedWidgets.Add);}
Check(destroyedWidgets.Count==78,"repeated menu cycles destroy every heading/action/panel including reused IDs");
Console.WriteLine("3 Oathmere UI widget ownership assertions passed.");
var textureCache=new UiTextureAssignmentCache<int>();
var assignedTextures=new List<string>();
void RecordTexture(int entity,string path)=>assignedTextures.Add(path);
for(int frame=0;frame<120;frame++) textureCache.Assign(1,"logs.png",RecordTexture);
Check(assignedTextures.Count==1,"idle icon assigns its texture once across120frames");
textureCache.Assign(1,"sword.png",RecordTexture);
Check(assignedTextures.SequenceEqual(new[]{"logs.png","sword.png"}),"changed slot item reassigns once");
textureCache.Assign(2,"sword.png",RecordTexture);
Check(assignedTextures.Count==3,"separate image entity receives its own texture assignment");
textureCache.Forget(1);textureCache.Assign(1,"sword.png",RecordTexture);
Check(assignedTextures.Count==4,"destroyed entity ID reused by new icon assigns again");
textureCache.Clear();textureCache.Assign(2,"sword.png",RecordTexture);
Check(assignedTextures.Count==5,"rebuilt HUD clears texture assignment lifetime");
try{textureCache.Assign(3,"ore.png",(_,_)=>throw new InvalidOperationException("failed texture setter"));}catch(InvalidOperationException){}
textureCache.Assign(3,"ore.png",RecordTexture);
Check(assignedTextures.Count==6,"failed setter is retried rather than cached as successful");
Console.WriteLine("6 Oathmere icon texture lifetime/call-count assertions passed.");
var bag=InventoryUiLogic.Slots(new Dictionary<string,int>{{"log",3},{"coin",500},{"bronze_axe",1}});
Check(bag.Count==5 && bag.Count(s=>s.Item=="log")==3,"nonstackable logs occupy physical slots");
Check(bag.Single(s=>s.Item=="coin").Count==500,"coins remain one stack");
Check(InventoryUiLogic.Slots(new Dictionary<string,int>{{"log",40}}).Count==40,"legacy overflow remains visible in paged backpack");
var huge=new Dictionary<string,int>{{"log",int.MaxValue-100},{"ore",int.MaxValue-100},{"coin",int.MaxValue-100}};
Check(InventoryUiLogic.SlotCount(huge)==int.MaxValue,"legacy physical slot count saturates safely");
Check(InventoryUiLogic.Slots(huge,2147483500,28).Count==28,"legacy overflow page is bounded without expanding billions of rows");
Check(InventoryUiLogic.IsKnown("bronze_sword") && !InventoryUiLogic.IsKnown("magic"),"catalog allowlist");
foreach(var size in new[]{new Vector2(500,280),new Vector2(640,360),new Vector2(1136,639),new Vector2(1920,1080)})
{
 var l=InventoryUiLogic.Layout(size.X,size.Y);
 Check(l.Panel.X>=0 && l.Panel.Y>=0 && l.Panel.X+l.Panel.Z<=size.X && l.Panel.Y+l.Panel.W<=size.Y,"backpack panel fits");
 for(int slot=0;slot<28;slot++){var r=l.Slot(slot);Check(r.X>=l.Panel.X && r.Y>=l.Panel.Y && r.X+r.Z<=l.Panel.X+l.Panel.Z && r.Y+r.W<=l.Panel.Y+l.Panel.W,"28 backpack slots stay inside panel");}
 var menu=InventoryUiLogic.ClampPopup(new(size.X-1,size.Y-1),new(240,210),size);
 Check(menu.X>=0 && menu.Y>=0 && menu.X+menu.Z<=size.X && menu.Y+menu.W<=size.Y,"context menu clamps all edges");
}
Check(!InventoryUiLogic.WorldInputAllowed(true,false) && !InventoryUiLogic.WorldInputAllowed(false,true) && InventoryUiLogic.WorldInputAllowed(false,false),"open menu and closing click consume world input");
Check(InventoryUiLogic.CloseContextOnResize(true,new(1920,1080),new(500,280)),"open edge menu closes on shrink");
Check(InventoryUiLogic.CloseContextOnResize(true,new(500,280),new(1920,1080)),"open menu closes on grow rather than retaining stale coordinates");
Check(!InventoryUiLogic.CloseContextOnResize(true,new(640,360),new(640,360)),"unchanged canvas retains open context");
Check(!InventoryUiLogic.CloseContextOnResize(false,new(1920,1080),new(500,280)),"resize without context does not consume gameplay input");
Check(!InventoryUiLogic.WorldInputAllowed(false,InventoryUiLogic.CloseContextOnResize(true,new(1920,1080),new(500,280))),"resize-closing frame cannot leak a world click");
Console.WriteLine("132 Oathmere backpack/context assertions passed.");
// Independent view/projection matrices exercise orbit rays at several poses and viewport sizes.
int cameraAssertions=0;
foreach (var pose in new[] { (35f,55f,30f), (120f,30f,12f), (-170f,70f,40f) })
foreach (var size in new[] { new Vector2(1280,720), new Vector2(640,360), new Vector2(900,800) })
{
 var focus=new Vector3(2,.8f,5);
 var position=PerspectiveCameraMath.Position(focus,pose.Item1,pose.Item2,pose.Item3);
 var view=Matrix4x4.CreateLookAt(position,focus,Vector3.UnitY);
 var projection=Matrix4x4.CreatePerspectiveFieldOfView(50*MathF.PI/180,size.X/size.Y,.1f,1000);
 foreach(var point in new[] {new Vector3(2,0,5),new Vector3(4,0,7),new Vector3(-1,0,3)})
 {
  var clip=Vector4.Transform(Vector4.Transform(new Vector4(point,1),view),projection);
  var pixel=new Vector2((clip.X/clip.W+1)*size.X/2,(1-clip.Y/clip.W)*size.Y/2);
  Check(PerspectiveCameraMath.TryGround(pixel,size,position,pose.Item1,pose.Item2,50,out var ground),"perspective ray intersects ground");cameraAssertions++;
  Check(Vector2.Distance(ground,new(point.X,point.Z))<.001f,"independent perspective round trip");cameraAssertions++;
 }
}
Check(PerspectiveCameraMath.TryGround(new(400,300),new(800,600),new(0,10,10),0,45,50,out var center) && center.Length()<.001f,"known centre ray");cameraAssertions++;
Check(PerspectiveCameraMath.TryGround(new(500,300),new(800,600),new(0,10,10),0,45,50,out var offset) && offset.X>0 && MathF.Abs(offset.Y)<.001f,"right screen offset follows camera right");cameraAssertions++;
Check(!PerspectiveCameraMath.TryGround(new(float.NaN,0),new(800,600),new(0,10,10),0,45,50,out _),"nonfinite rejected");cameraAssertions++;
Check(!PerspectiveCameraMath.TryGround(new(400,300),new(800,600),new(0,10,10),0,0,50,out _),"parallel rejected");cameraAssertions++;
Check(!PerspectiveCameraMath.TryGround(new(400,300),new(800,600),new(0,-10,10),0,45,50,out _),"behind ray rejected");cameraAssertions++;
Check(!PerspectiveCameraMath.TryGround(new(400,300),Vector2.Zero,new(0,10,10),0,45,50,out _),"empty canvas rejected");cameraAssertions++;
Check(PerspectiveCameraMath.ClampPitch(-500)==30 && PerspectiveCameraMath.ClampPitch(500)==70,"pitch limits");cameraAssertions++;
Check(PerspectiveCameraMath.ClampDistance(-500)==12 && PerspectiveCameraMath.ClampDistance(500)==40,"zoom limits");cameraAssertions++;
Check(PerspectiveCameraMath.WrapYaw(725)==5 && PerspectiveCameraMath.WrapYaw(-725)==-5,"yaw remains bounded");cameraAssertions++;
Check(!PerspectiveCameraMath.AllowWorldClick(true,false,true) && !PerspectiveCameraMath.AllowWorldClick(false,true,true) && PerspectiveCameraMath.AllowWorldClick(false,false,true),"HUD and camera drag capture world click");cameraAssertions++;
Check(!PerspectiveCameraMath.AllowKeyboardOrbit(true) && PerspectiveCameraMath.AllowKeyboardOrbit(false),"UI focus captures camera keys");cameraAssertions++;
Console.WriteLine($"{cameraAssertions} Oathmere perspective/camera-input assertions passed.");
// An oblique orthographic ground projection, including a translated viewport.
var origin = new Vector2(414, 280);
var x = origin + new Vector2(11, 7);
var z = origin + new Vector2(-11, 7);
Check(VillageMath.TryGround(origin + new Vector2(-44, 42), origin, x, z, out var hit), "ground hit");
Check(Vector2.Distance(hit, new Vector2(1, 5)) < 0.0001f, "inverse camera projection");
Check(!VillageMath.TryGround(origin, origin, origin, z, out _), "singular view rejected");
Check(!VillageMath.TryGround(new(float.NaN, 0), origin, x, z, out _), "nonfinite pointer rejected");
Check(VillageMath.HitCircle(new(10,10), new(13,14), 5), "inclusive target edge");
Check(!VillageMath.HitCircle(new(10,10), new(13,14), 4.9f), "outside target");
Console.WriteLine("6 Willowmere client picking assertions passed.");

const string player = "{\"id\":1000,\"name\":\"Oak\",\"x\":1,\"z\":2,\"hp\":100,\"maxHp\":100,\"action\":\"idle\",\"xp\":0,\"inventory\":[{\"item\":\"log\",\"count\":2}]}";
string State(string players) => "{\"v\":1,\"type\":\"state\",\"tick\":7,\"you\":1000,\"players\":["+players+"],\"resources\":[{\"id\":1,\"available\":true,\"remaining\":5}],\"enemies\":[{\"id\":201,\"x\":14.5,\"z\":12.5,\"hp\":30,\"maxHp\":30,\"alive\":true}],\"message\":\"Welcome\",\"questComplete\":false}";
void Valid(string packet) { using var doc = JsonDocument.Parse(packet); VillageProtocol.Validate(doc.RootElement,1000); }
void Reject(string packet,string reason)
{
 try { Valid(packet); throw new Exception("Accepted "+reason); } catch (JsonException) { }
}
Valid(State(player));
string equippedPlayer=player.Replace("\"xp\":0","\"xp\":0,\"equipment\":[{\"slot\":\"weapon\",\"item\":\"bronze_sword\"}],\"inventorySlots\":28,\"slotsUsed\":2147483647,\"pendingCoins\":5");
Valid(State(equippedPlayer));
Valid(State(player.Replace("\"log\"","\"bronze_pickaxe\"")));
Reject(State(equippedPlayer.Replace("\"inventorySlots\":28","\"inventorySlots\":27")),"wrong physical capacity");
Reject(State(equippedPlayer.Replace("\"slot\":\"weapon\"","\"slot\":\"hat\"")),"unknown equipment slot");
Reject(State(equippedPlayer.Replace("\"item\":\"bronze_sword\"","\"item\":\"log\"")),"nonweapon equipment");
Reject(State(equippedPlayer.Replace("\"pendingCoins\":5","\"pendingCoins\":-1")),"negative pending reward");
foreach(string privateField in new[]{"\"equipment\":[]","\"inventorySlots\":28","\"slotsUsed\":0","\"pendingCoins\":0"})
 Reject(State(player+",{\"id\":1001,\"name\":\"Pine\",\"x\":2,\"z\":3,\"hp\":90,\"maxHp\":100,\"action\":\"idle\","+privateField+"}"),"private remote item progression");
const string drop="{\"id\":1000000,\"item\":\"bronze_axe\",\"count\":1,\"x\":2,\"z\":3}";
string GroundState(string records)=>State(player).Replace("\"message\":","\"groundItems\":["+records+"],\"message\":");
Valid(GroundState(drop));
Reject(GroundState(drop+","+drop),"duplicate ground item IDs");
Reject(GroundState(drop.Replace("1000000","999999")),"ground item ID namespace");
Reject(GroundState(drop.Replace("1000000","2147483647")),"ground item ID upper boundary");
Reject(GroundState(drop.Replace("\"count\":1","\"count\":1000001")),"oversized ground count");
Reject(GroundState(drop.Replace("\"count\":1","\"count\":0")),"empty ground stack");
Reject(GroundState(drop.Replace("bronze_axe","magic")),"unknown ground item");
Console.WriteLine("17 Oathmere equipment/ground-item protocol assertions passed.");
Valid(State(player+","+"{\"id\":1001,\"name\":\"Pine\",\"x\":2,\"z\":3,\"hp\":90,\"maxHp\":100,\"action\":\"move\"}"));
Reject(State(""),"missing local player");
Reject(State(player+","+player),"duplicate player IDs");
Reject(State(player).Replace("\"you\":1000","\"you\":999"),"wrong identity");
Reject(State(player).Replace("\"count\":2","\"count\":-2"),"invalid private inventory");
Reject(State(player).Replace("\"remaining\":5","\"remaining\":\"oops\""),"malformed later resource");
Reject(State(player).Replace("\"maxHp\":30","\"maxHp\":-1"),"malformed later enemy");
Reject(State(player).Replace("\"type\":\"state\"","\"type\":\"surprise\""),"unknown packet type");
Check(VillageProtocol.TryNickname(new string('\u00e9',16),out _,out _),"32 UTF8 byte nickname allowed");
Check(VillageProtocol.TryNickname(new string('a',32),out _,out _),"32 ASCII byte nickname allowed");
Check(!VillageProtocol.TryNickname(new string('\u00e9',17),out _,out _),"34 UTF8 byte nickname rejected");
Check(VillageProtocol.TryNickname("\ud83c\udf33Oak",out var unicode,out _) && unicode == "\ud83c\udf33Oak","Unicode name preserved whole");
Check(!VillageProtocol.TryNickname("Oak\ud83c",out _,out _),"unpaired surrogate rejected");
Check(!VillageProtocol.TryNickname("Oak\nPine",out _,out _),"control character rejected");
Console.WriteLine("15 Willowmere protocol/nickname assertions passed.");

VillagePacket Classify(string packet,int identity,bool joining)
{
 using var doc=JsonDocument.Parse(packet);
 return VillageProtocol.Classify(doc.RootElement,identity,joining);
}
Check(Classify(State(player),0,true) == VillagePacket.DiscardEarlyState,"unreliable snapshot before reliable welcome is discarded");
Check(Classify(State(player),1000,false) == VillagePacket.State,"same snapshot applies after welcome");
const string rejected="{\"v\":1,\"type\":\"error\",\"message\":\"Destination blocked.\"}";
Check(Classify(rejected,0,true) == VillagePacket.JoinRejected,"join error is fatal before welcome");
Check(Classify(rejected,1000,false) == VillagePacket.CommandRejected,"blocked destination preserves established connection");
try { Classify(State(""),1000,false); throw new Exception("Accepted missing player after handshake"); } catch (JsonException) { }
try { Classify("{\"v\":2,\"type\":\"state\"}",0,true); throw new Exception("Ignored incompatible early state"); } catch (JsonException) { }
var notice=new VillageNotice();
notice.Show("Destination blocked.");
Check(notice.TextFor("Idle snapshot message") == "Destination blocked.","snapshot does not immediately hide rejection");
notice.Tick(3.9f);
Check(notice.TextFor("Later snapshot") == "Destination blocked.","rejection remains readable for four seconds");
notice.Tick(.2f);
Check(notice.TextFor("Later snapshot") == "Later snapshot","normal server dialogue returns after notice expires");
Console.WriteLine("9 Willowmere handshake/command-feedback assertions passed.");

int layoutAssertions=0;
foreach (var size in new[] { new Vector2(1136,639), new Vector2(900,506), new Vector2(640,360), new Vector2(1920,1080) })
{
 var layout=VillageHudLayout.Calculate(size.X,size.Y);
 bool Contains(Vector4 r,Vector2 p) => p.X >= r.X && p.X <= r.X+r.Z && p.Y >= r.Y && p.Y <= r.Y+r.W;
 var combatPoint=new Vector2(size.X*.58f,size.Y*.83f);
 foreach (var rect in new[] { layout.Top,layout.Stats,layout.Bottom,layout.Name,layout.Reconnect,layout.Disconnect,layout.Stop })
 {
  Check(rect.X >= 0 && rect.Y >= 0 && rect.X+rect.Z <= size.X && rect.Y+rect.W <= size.Y,"HUD fits "+size); layoutAssertions++;
 }
 Check(!Contains(layout.Bottom,combatPoint) && !Contains(layout.Stats,combatPoint) && !Contains(layout.Top,combatPoint),"combat target stays clickable "+size);layoutAssertions++;
 Check(layout.Bottom.X+layout.Bottom.Z < size.X*.5f,"HUD leaves lower-right world clear "+size);layoutAssertions++;
 Check(Contains(layout.Bottom,new(layout.Disconnect.X,layout.Disconnect.Y)) && Contains(layout.Bottom,new(layout.Stop.X+layout.Stop.Z,layout.Stop.Y+layout.Stop.W)),"buttons stay within panel "+size);layoutAssertions++;
}
Console.WriteLine($"{layoutAssertions} Willowmere responsive layout assertions passed.");
