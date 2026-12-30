using System.Numerics;
using System.Text.Json;

static void Check(bool ok, string what) { if (!ok) throw new Exception(what); }
CameraDensityChecks.Run();
Check(OathmereIcons.All.Length==99 && OathmereIcons.All.Distinct().Count()==OathmereIcons.All.Length,"every icon constant is listed once with its own codepoint");
Check(OathmereIcons.All.All(icon=>icon.Length==1 && icon[0]>=0xE000 && icon[0]<=0xF8FF),"icon constants are single private-use codepoints");
ItemIconChecks.Run();
CombatTimelineChecks.Run();
CombatFlowChecks.Run();
Vector2 downwardOrbit=PerspectiveCameraMath.OrbitDrag(new(40,40));
Check(downwardOrbit==new Vector2(10,-10),"downward mouse drag lowers orbit elevation while horizontal direction stays unchanged");
Vector2 upwardOrbit=PerspectiveCameraMath.OrbitDrag(new(0,-40));
Check(upwardOrbit==new Vector2(0,10),"upward mouse drag raises orbit elevation");
Check(PerspectiveCameraMath.OrbitDrag(Vector2.Zero)==Vector2.Zero,"stationary camera gesture does not drift");
Check(PerspectiveCameraMath.ClampPitch(15+downwardOrbit.Y)==15 && PerspectiveCameraMath.ClampPitch(70+upwardOrbit.Y)==70,"reversed vertical drag retains pitch limits");
AdventureChecks.Run();
AvatarChecks.Run();
SkillChecks.Run();
BackpackChecks.Run();
ConversationChecks.Run();
HudChecks.Run();
TinyHudChecks.Run();
ApprovedHudChecks.Run();
EmberHudChecks.Run();
MinimapChecks.Run();
ApprovedStoryUiChecks.Run();
ApprovedPartyUiChecks.Run();
MapLabelChecks.Run();
HudViewportChecks.Run();
TerrainChecks.Run();
HouseFloorChecks.Run();
WardenCombatChecks.Run();
SocialChecks.Run();
SocialLabelChecks.Run();
LocalStoryChecks.Run();
var realFrameClock=new PresentationFrameClock();realFrameClock.Reset(10);
Check(MathF.Abs(realFrameClock.Advance(10.2f,1f/30)-.2f)<.00001f,"real SDK clock preserves 200ms frames despite simulation dt capped to 1/30");
Check(MathF.Abs(PresentationFrameClock.AnimationMultiplier(.2f,1f/30)-6)<.00001f,"skeletal playback compensates capped simulation time at 5FPS");
Check(PerspectiveCameraMath.Smooth(0,1,.2f)>.93f,"camera smoothing consumes a real 200ms frame rather than silently capping it to 100ms");
Check(PresentationFrameClock.AnimationMultiplier(.2f,0)==1,"zero simulation dt never divides by zero");
Check(realFrameClock.Advance(9,1f/30)==0,"SDK clock reset never rewinds presentation");
Check(MathF.Abs(realFrameClock.Advance(29,1f/30)-20)<.00001f,"real frame clock does not truncate a long stall");
bool SurvivesReceiveBursts(int drainBudget,out List<int> received)
{
 const int capacity=64;
 var queue=new Queue<int>();received=new();
 for(int poll=0;poll<3;poll++)
 {
  // A paused frame's full SDK batch, then two subsequent full polls. Payloads
  // remain below the separate byte ceiling, isolating message-count pressure.
  for(int packet=0;packet<capacity;packet++)
  {
   if(queue.Count==capacity) return false;
   queue.Enqueue(poll*capacity+packet);
  }
  for(int i=0;i<drainBudget && queue.Count>0;i++) received.Add(queue.Dequeue());
 }
 return queue.Count==0;
}
Check(!SurvivesReceiveBursts(16,out _),"old sixteen-message drain reproduces bounded SDK queue overflow on the next poll");
Check(SurvivesReceiveBursts(VillageProtocol.ReceiveBudgetPerPoll,out var deliveredPackets),"client drains a full 64-message snapshot burst before the next bounded poll");
Check(deliveredPackets.SequenceEqual(Enumerable.Range(0,192)),"bounded draining preserves every queued packet and FIFO order across successive polls");
Check(VillageProtocol.ReceiveBudgetPerPoll==64,"client receive work stays bounded to the SDK maximum");
var track=new AuthoritativeMotion();
for(int t=0;t<=24;t++) track.Observe(t,new Vector3(t*.13f,0,0));
for(float t=3;t<22;t+=.2f)
{
 var sample=track.Sample(t);
 Check(MathF.Abs(sample.Position.X-t*.13f)<.0001f,"snapshot interpolation follows authoritative segments");
 Check(MathF.Abs(sample.Velocity.X-2.6f)<.0001f,"locomotion velocity stays continuous between packets");
}
Check(track.Sample(100).Position.X==24*.13f && track.Sample(100).Velocity==Vector3.Zero,"snapshot exhaustion holds authoritative endpoint without prediction");
track.Observe(20,new(999,0,0));Check(track.Sample(24).Position.X==24*.13f,"stale snapshots cannot move presentation");
track.Observe(25,new(20,0,20));Check(track.Sample(24).Position==new Vector3(20,0,20),"authoritative teleports do not sweep through scenery");
var timeline=new SnapshotTimeline();
timeline.Observe(100);timeline.Advance(20);
Check(timeline.Tick<=100 && timeline.Tick>=97,"long frame cannot extrapolate beyond latest server snapshot");
for(int t=101;t<300;t++) {timeline.Observe(t);timeline.Advance(.05f);}
Check(timeline.Tick<=299 && timeline.Tick>=295,"playback maintains bounded delay without falling farther behind");
var slowTime=new SnapshotTimeline();var slowTrack=new AuthoritativeMotion();var slowMotion=new CharacterAnimationState();float previousSlowX=0;
for(int frame=0;frame<50;frame++)
{
 int tick=100+frame*4;
 for(int sample=tick-3;sample<=tick;sample++) slowTrack.Observe(sample,new(sample*.13f,0,0));
 slowTime.Observe(tick);slowTime.Advance(.2f);
 var sampled=slowTrack.Sample(slowTime.Tick);
 slowMotion.ObserveSnapshot(tick,100,"move");
 Check(MathF.Abs(sampled.Velocity.X-2.6f)<.001f,"live 5FPS snapshot playback supplies continuous locomotion velocity");
 Check(slowMotion.Step(.2f,sampled.Velocity,"")==CharacterPose.Walk,"live 5FPS movement plays Walk rather than holding Idle at each newest endpoint");
 if(frame>2) Check(MathF.Abs((sampled.Position.X-previousSlowX)/.2f-2.6f)<.001f,"sustained 5FPS advances authoritative movement at steady 2.6m/s without catch-up pulses");
 Check(slowTime.Tick<=tick,"low FPS playback never predicts beyond newest snapshot");
 previousSlowX=sampled.Position.X;
}
for(int tick=597;tick<=600;tick++) slowTrack.Observe(tick,new(tick*.13f,0,0));
slowTime.Observe(600);slowTime.Advance(20);
Check(slowTime.Tick==597,"fresh long-stall recovery establishes a delayed current-frame phase without consuming old elapsed time twice");
Check(MathF.Abs(slowTrack.Sample(slowTime.Tick).Velocity.X-2.6f)<.001f,"recovery retains received interpolation history for locomotion");
double previousRecovered=slowTime.Tick;
for(int frame=1;frame<=12;frame++)
{
 int tick=600+frame*4;
 for(int sample=tick-3;sample<=tick;sample++) slowTrack.Observe(sample,new(sample*.13f,0,0));
 slowTime.Observe(tick);slowTime.Advance(.2f);
 Check(Math.Abs(slowTime.Tick-previousRecovered-4)<.001,"low FPS resumes at real-time cadence immediately after a long stall");
 Check(slowTime.Tick<=tick,"recovery stays within received authority");previousRecovered=slowTime.Tick;
 var sampled=slowTrack.Sample(slowTime.Tick);
 slowMotion.ObserveSnapshot(tick,100,"move");
 Check(MathF.Abs(sampled.Velocity.X-2.6f)<.001f && slowMotion.Step(.2f,sampled.Velocity,"")==CharacterPose.Walk,"recovered live stream retains Walk and authoritative cadence");
}
slowTime.Advance(-1);Check(slowTime.Tick==previousRecovered,"negative frame time never rewinds playback");
slowTime.Advance(10);
var exhausted=slowTrack.Sample(slowTime.Tick);
Check(slowTime.Tick==648 && exhausted.Position==new Vector3(648*.13f,0,0) && exhausted.Velocity==Vector3.Zero,"no-new-data stall holds the last authoritative position with zero velocity");
Check(slowMotion.Step(.2f,exhausted.Velocity,"")==CharacterPose.Idle,"exhausted history never keeps a stale Walk alive forever");
for(int tick=649;tick<=660;tick++)
{
 slowTrack.Observe(tick,exhausted.Position);slowTime.Observe(tick);slowTime.Advance(.05f);
 slowMotion.ObserveSnapshot(tick,100,"idle");
 var sampled=slowTrack.Sample(slowTime.Tick);
 Check(sampled.Velocity==Vector3.Zero && slowMotion.Step(.05f,sampled.Velocity,"")==CharacterPose.Idle,"authoritative stationary snapshots stay Idle after movement ends");
}
Check(PerspectiveCameraMath.SmoothYaw(179,-179,.05f)>179,"camera eases across shortest yaw arc");
Check(PerspectiveCameraMath.Smooth(18,10,.016f)>10 && PerspectiveCameraMath.Smooth(18,10,.016f)<18,"zoom target is eased without snapping");
{
 float floor=float.NaN;
 Check(PerspectiveCameraMath.GroundClearance(ref floor,5,.016f)==6,"camera ground clearance starts at its full metre");
 float eased=PerspectiveCameraMath.GroundClearance(ref floor,5.4f,.016f);
 Check(eased>6 && eased<6.4f,"a terrain facet eases the camera floor instead of tracing it");
 Check(PerspectiveCameraMath.GroundClearance(ref floor,7,.016f)>=7.35f,"a sudden rise never lets the camera enter the hill");
 Check(PerspectiveCameraMath.GroundClearance(ref floor,20,.016f)==21,"a teleport-sized change snaps the camera floor");
}
Check(VillagePresentation.HideCanopy(new(8,12,8),Vector3.Zero,new(1,0,1)),"near canopy reveals gatherer");
Check(!VillagePresentation.HideCanopy(new(8,12,8),Vector3.Zero,new(-12,0,-12)),"distant tree remains visible");
Check(VillagePresentation.IsLeaf("WillowTree leaflight") && !VillagePresentation.IsLeaf("WillowTree wood"),"canopy occlusion never hides trunk");
var networkTrack=new AuthoritativeMotion();var networkTime=new SnapshotTimeline();int delivered=0;
for(int frame=0;frame<240;frame++)
{
 while(delivered*3+(delivered%5==0 ? 2 : 0)<=frame)
 {
  networkTrack.Observe(delivered,new(delivered*.13f,0,0));networkTime.Observe(delivered);delivered++;
 }
 networkTime.Advance(1f/60);
 if(frame>20) Check(MathF.Abs(networkTrack.Sample(networkTime.Tick).Velocity.X-2.6f)<.001f,"20Hz packets with arrival jitter produce uninterrupted 60Hz locomotion");
}
foreach(var size in new[]{new Vector2(640,360),new Vector2(1280,720),new Vector2(1920,1080)})
{
 var layout=VillagePresentation.Layout(size.X,size.Y);
 Check(layout.Top.Z<=280 && layout.Top.W==28,"compact branding leaves the world readable");
 // RsChat's 236 unit board plus the inward 4 unit outline (was 214).
 Check(layout.Bottom.W<=244 &&layout.Stop.Y+layout.Stop.W<=size.Y,"seven-row chat preserves controls within viewport");
 var map=VillagePresentation.MapRect(size.X,size.Y);
 Check(map.X>=0 && map.Y>=0 && map.X+map.Z<size.X && map.Y+map.W<layout.Bottom.Y,"minimap stays above action controls");
 Vector2 north=VillagePresentation.MapPoint(new(0,40),new(-40,-40),new(40,40),map);
 Vector2 south=VillagePresentation.MapPoint(new(0,-40),new(-40,-40),new(40,40),map);
 Check(north.Y<south.Y && north.X==south.X,"north-up map preserves canonical positive-Z direction");
}
Console.WriteLine("Authoritative playback, jitter, camera smoothing, canopy and compact presentation assertions passed.");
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
Check(motion.Step(.1f,Vector3.Zero,"")==CharacterPose.Attack && motion.HitCount==1,"HP decrease records one hit without interrupting accepted attack");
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
int[] ClipTable(int idle,int chop=-1,int hit=-1)
{
	int[] table=new int[Enum.GetValues<CharacterPose>().Length];Array.Fill(table,-1);
	table[(int)CharacterPose.Idle]=idle;table[(int)CharacterPose.Chop]=chop;table[(int)CharacterPose.Hit]=hit;
	return table;
}
Check(clips.Transition(CharacterPose.Chop,ClipTable(-1))==-1,"delayed model has no invalid clip transition");
Check(clips.Transition(CharacterPose.Chop,ClipTable(3))==3,"missing action falls back to idle when model becomes ready");
Check(clips.Transition(CharacterPose.Chop,ClipTable(3))==-1,"missing action fallback does not restart idle every frame");
Check(clips.Transition(CharacterPose.Chop,ClipTable(3,4))==4,"late arriving action replaces fallback");
Check(clips.Transition(CharacterPose.Chop,ClipTable(3,4))==-1,"repeated visual state preserves playback time");
Check(clips.Transition(CharacterPose.Hit,ClipTable(3,4,5))==5,"hit enters a distinct clip once");
var replacement=new CharacterAnimationState();replacement.ObserveSnapshot(1,75,"idle");
Check(replacement.Step(.1f,Vector3.Zero,"")==CharacterPose.Idle && replacement.HitCount==0,"removed actor leaves no hit or snapshot history in replacement");
Check(CharacterAnimationState.Tool(CharacterPose.Mine,"bronze_sword",true)=="ToolPickaxe","mining activity visibly uses pickaxe instead of unrelated equipped sword");
Check(CharacterAnimationState.Tool(CharacterPose.Chop,"",false)=="ToolAxe" && CharacterAnimationState.Tool(CharacterPose.Mine,"",false)=="ToolPickaxe","remote public gathering activity selects tool");
Check(CharacterAnimationState.Tool(CharacterPose.Attack,"bronze_sword",false)=="ToolSword","remote public combat uses generic sword without exposing a private weapon tier");
Check(CharacterAnimationState.Tool(CharacterPose.Idle,"",true)=="","unarmed local player has no held weapon");
Check(CharacterAnimationState.Swung("axe","steel_mace")=="ToolMace" && CharacterAnimationState.Swung("sword","")=="ToolSword" && CharacterAnimationState.Swung("","steel_mace")=="","the worn weapon is drawn whatever swing it borrows");
Console.WriteLine("25 Oathmere character state/clip assertions passed.");
var edgeMenu=new Vector4(880,290,250,188);
Check(InventoryUiLogic.ContextTextRect(edgeMenu,-1)==new Vector4(892,296,226,24),"menu heading uses absolute canvas coordinates");
Check(InventoryUiLogic.ContextTextRect(edgeMenu,0)==new Vector4(896,328,218,24),"first action uses absolute panel-relative offset");
Check(InventoryUiLogic.ContextTextRect(edgeMenu,4)==new Vector4(896,448,218,24),"last action stays inside clamped menu");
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
Vector3 villageForward=PerspectiveCameraMath.Forward(PerspectiveCameraMath.DefaultYaw,PerspectiveCameraMath.DefaultPitch);
Check(PerspectiveCameraMath.DefaultYaw==225 && villageForward.X>0 && villageForward.Z>0,"spawn camera faces into Willowmere rather than the arrival walls");cameraAssertions++;
Check(PerspectiveCameraMath.WrapYaw(float.NaN)==225,"invalid yaw recovers to the village-facing default");cameraAssertions++;
Check(PerspectiveCameraMath.TryGround(new(400,300),new(800,600),new(0,10,10),0,45,50,out var center) && center.Length()<.001f,"known centre ray");cameraAssertions++;
Check(PerspectiveCameraMath.TryGround(new(500,300),new(800,600),new(0,10,10),0,45,50,out var offset) && offset.X>0 && MathF.Abs(offset.Y)<.001f,"right screen offset follows camera right");cameraAssertions++;
Check(!PerspectiveCameraMath.TryGround(new(float.NaN,0),new(800,600),new(0,10,10),0,45,50,out _),"nonfinite rejected");cameraAssertions++;
Check(!PerspectiveCameraMath.TryGround(new(400,300),new(800,600),new(0,10,10),0,0,50,out _),"parallel rejected");cameraAssertions++;
Check(!PerspectiveCameraMath.TryGround(new(400,300),new(800,600),new(0,-10,10),0,45,50,out _),"behind ray rejected");cameraAssertions++;
Check(!PerspectiveCameraMath.TryGround(new(400,300),Vector2.Zero,new(0,10,10),0,45,50,out _),"empty canvas rejected");cameraAssertions++;
Check(PerspectiveCameraMath.ClampPitch(-500)==15 && PerspectiveCameraMath.ClampPitch(500)==70,"pitch limits");cameraAssertions++;
Vector3 lowForward=PerspectiveCameraMath.Forward(45,PerspectiveCameraMath.ClampPitch(-500));
Vector3 lowRight=new(MathF.Cos(MathF.PI/4),0,-MathF.Sin(MathF.PI/4));
Vector3 topRay=lowForward+Vector3.Cross(lowRight,lowForward)*MathF.Tan(PerspectiveCameraMath.DefaultFov*MathF.PI/360);
Check(topRay.Y>0,"low orbit exposes sky above the horizon with the default field of view");cameraAssertions++;
Check(PerspectiveCameraMath.ClampDistance(-500)==10 && PerspectiveCameraMath.ClampDistance(500)==40,"zoom limits");cameraAssertions++;
Check(PerspectiveCameraMath.WrapYaw(725)==5 && PerspectiveCameraMath.WrapYaw(-725)==-5,"yaw remains bounded");cameraAssertions++;
Check(!PerspectiveCameraMath.AllowWorldClick(true,false,true) && !PerspectiveCameraMath.AllowWorldClick(false,true,true) && PerspectiveCameraMath.AllowWorldClick(false,false,true),"HUD and camera drag capture world click");cameraAssertions++;
Check(!PerspectiveCameraMath.AllowKeyboardOrbit(true) && PerspectiveCameraMath.AllowKeyboardOrbit(false),"UI focus captures camera keys");cameraAssertions++;
Console.WriteLine($"{cameraAssertions} Oathmere perspective/camera-input assertions passed.");
foreach(Vector2 canvasSize in new[]{new Vector2(640,360),new Vector2(1280,720),new Vector2(834,1112)})
foreach(float yaw in new[]{0f,90f,225f,359f})foreach(float pitch in new[]{15f,42f,70f})
foreach(Vector2 fraction in new[]{new Vector2(.5f,.5f),new Vector2(.1f,.2f),new Vector2(.9f,.8f)})
{
	Vector3 position=new(12,17,-31);Vector2 pointer=canvasSize*fraction;
	Check(PerspectiveCameraMath.TryRay(pointer,canvasSize,position,yaw,pitch,45,out Vector3 ray),"projection fixture ray is valid");
	Check(PerspectiveCameraMath.TryProject(position+ray*20,canvasSize,position,yaw,pitch,45,out Vector2 projected) && Vector2.Distance(pointer,projected)<.002f,"managed picking projection inverts actual camera rays across orbit and responsive sizes");
}
Check(!PerspectiveCameraMath.TryProject(new(0,0,1),new(1280,720),Vector3.Zero,0,0,45,out _),"picking projection rejects points behind the camera");
Check(!PerspectiveCameraMath.TryProject(new(float.NaN,0,0),new(1280,720),Vector3.Zero,0,42,45,out _),"picking projection rejects invalid positions");
Console.WriteLine("Managed world picking projection round-trip and rejection checks passed.");
Check(WorldInteractionMath.TryBounds(new(0,2,10),-Vector3.UnitZ,new(-1,0,-1),new(1,4,1),out float hitDistance) && MathF.Abs(hitDistance-9)<.0001f,"asset picking hits a tall visible tree instead of projecting its crown onto distant ground");
Check(WorldInteractionMath.TryBounds(new(0,2,-10),Vector3.UnitZ,new(-1,0,-1),new(1,4,1),out hitDistance) && MathF.Abs(hitDistance-9)<.0001f,"asset picking supports both ray directions");
Check(!WorldInteractionMath.TryBounds(new(2,2,10),-Vector3.UnitZ,new(-1,0,-1),new(1,4,1),out _),"parallel ray outside the footprint misses");
Check(!WorldInteractionMath.TryBounds(new(0,2,10),Vector3.UnitZ,new(-1,0,-1),new(1,4,1),out _),"assets behind the camera cannot be selected");
Check(WorldInteractionMath.TryBounds(new(0,2,0),Vector3.UnitX,new(-1,0,-1),new(1,4,1),out hitDistance) && hitDistance==0,"inside an asset volume begins at the camera");
Check(!WorldInteractionMath.TryBounds(Vector3.Zero,Vector3.Zero,-Vector3.One,Vector3.One,out _),"a zero picking ray is rejected");
Check(!WorldInteractionMath.TryBounds(new(float.NaN,0,0),Vector3.UnitZ,-Vector3.One,Vector3.One,out _),"invalid picking rays are rejected");
Console.WriteLine("Visible asset volume picking checks passed.");
// Canonical lily95000 and actual waterlily_A pad centre/outer edge, transformed
// by the authored3.6 scale and scene origin. Visible pads sit at-.068 above
// the actual water plane-.075; a bank-composite box ending at0 hides them.
Vector3 waterMin=new(-25,-.075f,10),waterPlaneMax=new(-13,-.075f,22);
Vector3 lilyMin=new(-22.8612601f,-.068f,12.7396710f),lilyMax=new(-22.3387399f,-.006264963f,13.2603290f);
foreach(Vector3 pad in new[]{new Vector3(-22.6f,-.068f,13.0009311f),new Vector3(-22.3482369f,-.068f,13.0052964f)})
{
	foreach(Vector3 waterRayOffset in new[]{new Vector3(0,8,0),new Vector3(2,8,4)})
	{
		Vector3 rayOrigin=pad+waterRayOffset,rayDirection=Vector3.Normalize(-waterRayOffset);
		Check(WorldInteractionMath.TryBounds(rayOrigin,rayDirection,lilyMin,lilyMax,out float lilyDistance),"actual lily centre/edge ray intersects its visual volume");
		Check(WorldInteractionMath.TryBounds(rayOrigin,rayDirection,waterMin,waterPlaneMax,out float waterDistance) && lilyDistance<waterDistance,"floating lily centre and edge are selected before the lower water plane");
		Check(WorldInteractionMath.TryBounds(rayOrigin,rayDirection,waterMin,new(-13,0,22),out float oldWaterDistance) && oldWaterDistance<lilyDistance,"regression fixture reproduces the invisible water-box lid");
	}
}
Check(!WorldInteractionMath.TryBounds(new(-22,1,13),Vector3.UnitX,waterMin,waterPlaneMax,out _),"horizontal ray above water does not hit its zero-height plane");
Check(!WorldInteractionMath.TryBounds(new(-30,1,13),-Vector3.UnitY,waterMin,waterPlaneMax,out _),"water-plane picking respects the authored XZ footprint");
Console.WriteLine("Water surface/lily nearest-hit regression checks passed.");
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
foreach(string privateField in new[]{"\"inventorySlots\":28","\"slotsUsed\":0","\"pendingCoins\":0"})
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
 var combatPoint=new Vector2(size.X*.5f,size.Y*.5f);
 foreach (var rect in new[] { layout.Top,layout.Stats,layout.Bottom,layout.Name,layout.Reconnect,layout.Disconnect,layout.Stop })
 {
  Check(rect.X >= 0 && rect.Y >= 0 && rect.X+rect.Z <= size.X && rect.Y+rect.W <= size.Y,"HUD fits "+size); layoutAssertions++;
 }
 Check(!Contains(layout.Bottom,combatPoint) && (layout.Compact || !Contains(layout.Stats,combatPoint)) && !Contains(layout.Top,combatPoint),"central character space stays clickable with compact backpack collapsed "+size);layoutAssertions++;
 Check(layout.Bottom.X+layout.Bottom.Z < layout.Stats.X-8,"HUD leaves lower-right world clear "+size);layoutAssertions++;
 Vector4 session=HudLayout.Calculate(size.X,size.Y).Session;
 Check(Contains(session,new(layout.Disconnect.X,layout.Disconnect.Y)) && Contains(session,new(layout.Reconnect.X+layout.Reconnect.Z,layout.Reconnect.Y+layout.Reconnect.W)),"connection controls stay within their drawer "+size);layoutAssertions++;
}
Console.WriteLine($"{layoutAssertions} Willowmere responsive layout assertions passed.");
MapChecks.Run();
JourneyChecks.Run();
MovementProtocolChecks.Run();
ActivityChecks.Run();

WardrobeChecks.Run();
