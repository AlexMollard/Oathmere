using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient : EntityScript
{
	public string Host = "127.0.0.1";
	public int Port = 27056;
	public int Ticks, PlayerId, PlayerCount, ServerTick, Health, MaxHealth, Experience, Logs, Ore, Coins;
	public bool Connected, QuestComplete;
	public float HudWidth=1280,HudHeight=720;
	public bool CompactHud;
	public float CameraYaw=PerspectiveCameraMath.DefaultYaw, CameraPitch=PerspectiveCameraMath.DefaultPitch, CameraDistance=PerspectiveCameraMath.DefaultDistance, CameraFov=PerspectiveCameraMath.DefaultFov;
	public float CameraTargetX, CameraTargetZ, CameraX, CameraY, CameraZ;
	public float PlayerX, PlayerZ;
	public float ReconnectX, ReconnectY, DisconnectX, DisconnectY, NameX, NameY;
	public int CommandSequence;
	public bool CameraDragging, KeyboardCaptured;
	public Vector2 ReconnectPoint, DisconnectPoint;
	public string Status = "Preparing the village...", CurrentAction = "", LastMessage = "", Feedback = "";
	public string AnimationPose="Idle", RemoteAnimationPose="Idle", GuideAnimationPose="Idle";
	public int AnimationState, AnimationClip=-1, AnimationClipCount, AnimationTransitions, AnimationHitCount, AnimationModelId;
	public float AnimationTime=-1, AnimationSpeed, AnimationFacing;
	public int AnimatedActorCount, ReadyAnimatedActorCount, RemoteAnimationClip=-1, RemoteAnimationPlayerId, GuideAnimationClip=-1;
	public float RemoteAnimationTime=-1, GuideAnimationTime=-1;
	public int GroundedActorCount,FootIkOverrideCount;
	public int FootIkReadyActors,FootIkSolvedActors;
	public string LocalFootIkSummary="",CreatureFootIkSummary="";

	private sealed class Actor
	{
		public Entity Entity;
		public WorldLabel Label = null!;
		public Vector3 Target;
		public string Name = "";
		public int Hp, MaxHp;
		public string Action="idle";
		public Entity Arrow;
		public bool Player,CombatObserved,EnemyPresent;
		public int CombatTick=-1,MissingSince=-1;
		public ulong RecoveryEpoch;
		public readonly ActorCombatTimeline Combat=new();
		public CombatPoseSample CombatFrame;
		public string NpcWorkKind="";
		public float Facing,ServerFacing;
		public float? TurnTo;
		public readonly ConversationFacing Conversation=new();
		public readonly CharacterAnimationState Motion=new();
		public readonly AuthoritativeMotion Positions=new();
		public readonly Queue<(int Tick,string Action)> PendingActions=new();
		public CharacterAnimationVisual? Animation;
		public CharacterGroundingVisual? Grounding;
		public AvatarVisual? Avatar;
		public AvatarStyle Appearance;
		public readonly Dictionary<string,string> Equipment=new();
	}
	private sealed class Resource
	{
		public int Id;
		public string Kind = "",Name="",Description="",Visual="",VisualName="";
		public Vector3 Position;
		public Entity Entity;
		public string Yield="";
		public bool Available=true,Depleted,OwnsVisual;
		public bool HasState;
		public int Remaining;
		public readonly Queue<(int Tick,bool Available,int Remaining)> PendingStates=new();
		public readonly List<HarvestPart> Leaves=new(),Trunks=new();
		public HarvestPart? StumpVisual;
		public float PickHalfX,PickHalfZ,PickRadius,PickHeight,TrunkHeight,TrunkHalfX,TrunkHalfZ,GatherReach;
		public bool CanopyHidden;
	}

	private ServerConnection? connection;
	private readonly Dictionary<int, Actor> actors = new();
	private readonly List<Resource> resources = new();
	private readonly Dictionary<int,Resource> resourcesById=new();
	private WorldLabel? resourceHoverLabel;
	private Entity canvas, camera, marker, statusText, healthText, inventoryText, questText, messageText, hoverText;
	private Entity reconnectButton, disconnectButton, stopButton, nameBox;
	private Entity topPanel, statsPanel, bottomPanel;
	private Entity titleText, subtitleText, journalText;
	private Entity minimapPanel,minimapTitle,minimapPlayer;
	private float minimapLayoutWidth,minimapLayoutHeight;
	private readonly List<MapFeature> minimapFeatures=new();
	private Entity previousCamera;
	private bool previousCursorLock, previousCursorVisible;
	private Actor guide = null!, slime = null!;
	private int guideId, slimeId, sequence;
	private bool helloSent, joining, slimeAlive, worldReady;
	private bool keyboardUiMode;
	private string credential = "", saveWarning = "";
	private string pendingName = "Traveller";
	private readonly VillageNotice commandNotice = new();
	private float connectAge, snapshotAge, markerLife;
	private readonly SnapshotTimeline presentationTime=new();
	private readonly PresentationFrameClock presentationFrames=new();
	private long presentationStartTimestamp;
	private float targetYaw=PerspectiveCameraMath.DefaultYaw,targetPitch=PerspectiveCameraMath.DefaultPitch,targetDistance=PerspectiveCameraMath.DefaultDistance;
	private bool receivedSnapshotThisPoll;
	private Vector2 minBounds, maxBounds;
	private TerrainSurface terrainSurface=TerrainSurface.Empty;
	private Func<Vector3,GroundContact?>? groundingContact;
	private Vector3 cameraFocus=new(.5f,.8f,.5f);
	private float cameraFloor=float.NaN;
	// Pick box half extents around each actor's chest pick point, matching the player body box
	private static readonly Vector3 HumanBody=new(.35f,1,.35f),SlimeBody=new(.5f,.5f,.5f),WardenBody=new(.8f,1.2f,.8f);
	private Vector2 cameraDragPointer;
	private string hoverCommand = "", hoverName = "";
	private int hoverTarget;
	private static readonly Vector4 Ink = HudTheme.Outer;
	private static readonly Vector4 Cream = HudTheme.Text;
	private static readonly Vector4 Gold = HudTheme.Accent;

	public override void OnAttach()
	{
		previousCamera=Camera.Main;
		previousCursorLock=Input.CursorLockRequested;
		previousCursorVisible=Input.OsCursorVisible;
		Input.CursorLockRequested = false;
		Input.OsCursorVisible = true;
		targetYaw=CameraYaw;targetPitch=CameraPitch;targetDistance=CameraDistance;
		BuildHud();
		BuildItemHud();
		BuildActivityHud();
		BuildSocialHud();
		camera = Camera.CreateFree(PerspectiveCameraMath.Position(cameraFocus,CameraYaw,CameraPitch,CameraDistance), CameraFov);
		Camera.SetMain(camera);
		Camera.SetPerspective(camera,CameraFov);
		try
		{
			ReadWorld();
			BuildWardrobeHud();
			BuildStoriesHud();
			BuildHudShell();
			worldReady = true;
			UpdateCamera(0);
		}
		catch (Exception e)
		{
			Status = "Village setup failed: " + e.Message;
			Log.Error(Status);
			return;
		}
		try
		{
			if (SaveData.TryRead("willowmere_resume", out string saved) && saved.Length <= 256) credential = saved;
		}
		catch (Exception)
		{
			saveWarning = "This device could not read its saved profile. Reconnect credentials remain server-owned.";
		}
		marker = Scene.Instantiate("ClickMarker");
		marker.SetActive(false);
		Join();
		presentationStartTimestamp=Stopwatch.GetTimestamp();
		presentationFrames.Reset(0);
	}

	private void ReadWorld()
	{
		string text = Assets.ReadText("project://assets/world/world.json") ?? throw new InvalidOperationException("Missing shared world data.");
		using JsonDocument document = JsonDocument.Parse(text);
		JsonElement root = document.RootElement;
		terrainSurface=TerrainSurface.Read(root);
		ReadItemsAndScenery(root);
		ReadSkillsWorld(root);
		ReadWardrobeWorld(root);
		ReadAvatarManifest();
		JsonElement bounds = root.GetProperty("bounds");
		minBounds = new(Number(bounds,"minX"),Number(bounds,"minZ"));
		maxBounds = new(Number(bounds,"maxX"),Number(bounds,"maxZ"));
		cameraFocus=Position(root.GetProperty("spawn"))+Vector3.UnitY*.8f;
		foreach (JsonElement r in root.GetProperty("resources").EnumerateArray())
		{
			Resource resource = new() { Id = Integer(r,"id"), Kind = Text(r,"kind"), Position = Position(r) };
			resource.Name=r.TryGetProperty("name",out var resourceName) ? resourceName.GetString() ?? "Tree" : resource.Kind=="tree" ? "Willow tree" : "Copper rock";
			resource.Description=r.TryGetProperty("examine",out var resourceExamine) ? resourceExamine.GetString() ?? "Useful timber." : resource.Kind=="tree" ? "Long leaves shelter a supply of flexible willow wood." : "Copper glints between the rock's rough edges.";
			int tier=r.TryGetProperty("tier",out var resourceTier) ? resourceTier.GetInt32() : 1;
			foreach(JsonElement yield in root.GetProperty("gathering").EnumerateArray())if(Text(yield,"kind")==resource.Kind && Integer(yield,"tier")==tier)resource.Yield=Text(yield,"item");
			BindResourceVisual(resource,r);
			resources.Add(resource);
			resourcesById.Add(resource.Id,resource);
		}
		resourceHoverLabel=Label(14);
		JsonElement g = root.GetProperty("guide");
		guideId = Integer(g,"id");
		guide = Spawn("GuideAnimated",Position(g),Text(g,"name"));
		ReadActorAppearance(guide,g,false);
		if(!g.TryGetProperty("appearance",out _)) guide.Appearance=new(1,3,1,0,1,false);
		JsonElement s = root.GetProperty("slime");
		slimeId = Integer(s,"id");
		slime = Spawn("MeadowSlime",Position(s),Text(s,"name"));
		slime.Entity.SetActive(false);
		ReadFoes(root);
		ReadAdventure(root);
		ReadHouses(root);
		ReadLocalStories(root);
		BuildMinimap(root);
	}

	public override void OnUpdate(float deltaTime)
	{
		portraitVisibility.Restore();
		float simulationDeltaTime=deltaTime;
		deltaTime=presentationFrames.Advance((float)Stopwatch.GetElapsedTime(presentationStartTimestamp).TotalSeconds,simulationDeltaTime);
		Ticks++;
		commandNotice.Tick(deltaTime);
		inventoryUiClock+=deltaTime;
		TickActivityHud(deltaTime);
		RefreshHudViewport();
		PollNetwork(deltaTime);
		DismissStationRecipeForState();
		presentationTime.Advance(deltaTime);
		UpdateWardenCombat(deltaTime);
		PrioritizeCompactDanger();
		// While the UI is hidden no HUD handler runs, so its hit rectangles cannot swallow world clicks.
		bool socialInputConsumed=hudViewportChanged || HandleHudShellInput() || !UiHidden && (HandleLevelUpInput() || HandleSocialInput());
		bool itemInputConsumed=socialInputConsumed || !UiHidden && (SocialKeyboardCaptured || HandleStationRecipeInput() || HandleDialogueInput() || HandleSessionInput() || HandleWardrobeInput() || HandleMapInput() || HandleActivityInput() || HandleItemInput());
		AnimatedActorCount=ReadyAnimatedActorCount=GroundedActorCount=FootIkOverrideCount=0;
		FootIkReadyActors=FootIkSolvedActors=0;LocalFootIkSummary=CreatureFootIkSummary="";
		RemoteAnimationPlayerId=0;RemoteAnimationClip=-1;RemoteAnimationTime=-1;RemoteAnimationPose="Idle";
		foreach (var actorPair in actors)
		{
			Actor a=actorPair.Value;
			SampleCombat(a);
			AuthoritativeMotion.SampledMotion displayed=a.Positions.Sample(CombatPresentationTick(a));
			Vector3 grounded=displayed.Position;grounded.Y=terrainSurface.Height(grounded.X,grounded.Z)+HouseFloorHeight(grounded);a.Entity.Position=grounded;
			UpdateAnimation(a,deltaTime,displayed.Velocity,actorPair.Key==PlayerId,simulationDeltaTime);
		}
		if(guide!=null)
		{
			UpdateAnimation(guide,deltaTime,Vector3.Zero,false,simulationDeltaTime);
			GuideAnimationPose=guide.Motion.Pose.ToString();GuideAnimationClip=guide.Animation?.Clip ?? -1;GuideAnimationTime=guide.Animation?.Time ?? -1;
		}
		if(warden!=null)
		{
			SampleCombat(warden);
			warden.Entity.SetActive(EnemyCombatVisible(warden,WardenAlive));
			if(warden.Entity.ActiveInHierarchy)UpdateAnimation(warden,deltaTime,Vector3.Zero,false,simulationDeltaTime);
		}
		if(slime!=null){SampleCombat(slime);slime.Entity.SetActive(EnemyCombatVisible(slime,slimeAlive));}
		UpdateSlimeGrounding(deltaTime);
		UpdateFoes(deltaTime,simulationDeltaTime);
		UpdateHouses(deltaTime,simulationDeltaTime);
		UpdateCamera(deltaTime);
		UpdateHouseCutaways();
		UpdateCanopies();
		UpdateMinimap();
		UpdateSocialLabels(deltaTime);
		UpdateCombatPresentation(deltaTime);
		Pick();
		UpdateResidentLabels();
		if (guide != null) guide.Label.Track(guide.Target+new Vector3(0,2.4f,0),WorldLabelsVisible && hoverTarget==guideId ? "Guide Elowen / Talk" : "");
		if (slime != null) slime.Label.Track(slime.Target+new Vector3(0,1.7f,0),WorldLabelsVisible && !CombatPlateVisible(slimeId) && HudLayout.ShowWorldLabel(slimeId,hoverTarget,CurrentAction=="attack" && ShowTarget(slimeId,slime.Target)) ? EnemyHealthLabel(slime,slimeAlive,"Meadow Slime") : "");
		UpdateAdventure();
		if(Connected && WorldLabelsVisible && resourcesById.TryGetValue(hoverTarget,out Resource? hoveredResource))
			resourceHoverLabel?.Track(hoveredResource.Position+new Vector3(0,hoveredResource.Kind=="tree" ? 2.2f : 1.3f,0),!hoveredResource.Depleted ? hoveredResource.Name+" / "+GatherVerb(hoveredResource.Kind).ToUpperInvariant()+$"  {hoveredResource.Remaining}" : SpentText(hoveredResource.Kind));
		else resourceHoverLabel?.Track(Vector3.Zero,"");
		if (Input.IsMousePressed(MouseButton.Left) && InventoryUiLogic.WorldInputAllowed(ContextOpen,itemInputConsumed) && PerspectiveCameraMath.AllowWorldClick(PointerOnHud(),CameraDragging || Input.IsMouseDown(MouseButton.Middle) || Input.IsMouseReleased(MouseButton.Middle),Connected))
		{
			Ui.ClearFocus();
			if (SelectedItem.Length>0) UseSelected(hoverTarget);
			else if(hoverCommand=="interact" && TryOpenStationRecipes(hoverTarget)) { }
			else if (hoverCommand.Length > 0) SendCommand(hoverCommand,hoverTarget);
			else if (TryWalkPoint(out Vector2 ground) && ground.X >= minBounds.X && ground.Y >= minBounds.Y && ground.X < maxBounds.X && ground.Y < maxBounds.Y)
			{
				SendCommand("move",0,ground);
				marker.Position = GroundMarker(ground);
				marker.SetActive(true);
				markerLife = 1.8f;
			}
		}
		if(markerLife>0)
		{
			markerLife-=deltaTime;
			if(markerLife<=0) marker.SetActive(false);
			else marker.Scale=Vector3.One*(.85f+.15f*MathF.Sin(markerLife*10));
		}
		UpdateHud();
		UpdateItemHud();
		UpdateActivityHud();
		UpdateWardrobeHud();
		UpdateDialogue(deltaTime);
		UpdateHudSkins();
		UpdateSocial(deltaTime);
		UpdateStationRecipeHud();
		UpdateLevelUp(deltaTime);
		UpdateDockVisibility();
		UpdateHudShell(deltaTime);
	}

	private void UpdateAnimation(Actor actor,float deltaTime,Vector3 velocity,bool local,float simulationDeltaTime)
	{
		ApplyActorAppearance(actor,local);
		if(actor.Animation==null) return;
		double animationTick=CombatPresentationTick(actor);
		AnimatedActorCount++;
		Vector3 actorPosition=actor.Entity.Position;
		string displayedAction=actor.CombatObserved ? actor.CombatFrame.Action : actor.Action;
		Resource? nearest=null;
		float best=float.PositiveInfinity;
		if(actor.Action=="gather" && local && resourcesById.TryGetValue(ActionTarget,out Resource? ownResource))nearest=ownResource;
		else if(actor.Action=="gather")foreach(Resource resource in resources)
		{
			float distance=Vector3.DistanceSquared(actorPosition,resource.Position);
			float reach=resource.GatherReach+.1f;
			if(distance<best && distance<reach*reach) {best=distance;nearest=resource;}
		}
		Station? workStation=null;
		if(actor.Action is "interact" or "work")
		{
			if(local) {foreach(Station station in stations) if(station.Id==ActionTarget) {workStation=station;break;}}
			else
			{
				Span<Vector3> stationPositions=stackalloc Vector3[stations.Count];
				for(int i=0;i<stations.Count;i++) stationPositions[i]=stations[i].Position;
				int index=CharacterAnimationState.NearestWorkStation(actor.Action,actor.Entity.Position,stationPositions);
				if(index>=0) workStation=stations[index];
			}
		}
		CharacterPose pose=actor.Motion.Step(deltaTime,velocity,actor.NpcWorkKind.Length>0 ? actor.NpcWorkKind : nearest?.Kind ?? "",local ? LocalWorkTarget() : actor.NpcWorkKind=="smith" ? 602 : workStation?.Id ?? 0);
		MeleeCycle melee=actor.CombatObserved ? actor.CombatFrame.Melee : MeleeCycle.Idle;
		bool swinging=(!actor.CombatObserved || actor.CombatFrame.Alive && actor.CombatFrame.LastDeathTick<melee.StartTick) && melee.IsActiveAt(animationTick);
		if(swinging && new Vector2(velocity.X,velocity.Z).LengthSquared()<=.0144f)pose=CharacterPose.Attack;
		else if(actor.CombatObserved && displayedAction=="attack" && pose==CharacterPose.Attack)pose=CharacterPose.Idle;
		if(actor.Player && pose==CharacterPose.Attack && (melee.Style=="unarmed" || melee.Style.Length==0&&local&&(!actor.Equipment.TryGetValue("weapon",out string? weapon)||weapon.Length==0)))pose=CharacterPose.UnarmedAttack;
		if(actor.Player && pose==CharacterPose.Attack && melee.Style=="bow")pose=CharacterPose.Shoot;
		double slamTick=wardenCombat?.Clock ?? animationTick;
		bool slam=actor==warden && wardenCombat?.AnimationActiveAt(slamTick)==true;
		if(slam)pose=CharacterPose.Attack;
		Vector3 direction=velocity;
		if(pose is not (CharacterPose.Walk or CharacterPose.Run))
		{
			if(actor.Action=="gather" && nearest!=null) direction=nearest.Position-actor.Entity.Position;
			else if(actor.Action is ("interact" or "work") && workStation!=null) direction=workStation.Position-actor.Entity.Position;
			else if(displayedAction=="attack" || swinging)
			{
				Actor? enemy=CombatActor(melee.Target);
				if(enemy==null && local)enemy=CombatActor((ulong)Math.Max(0,ActionTarget));
				if(enemy!=null) direction=enemy.Target-actor.Entity.Position;
			}
			else
			{
				direction=actor.Conversation.Direction(actor.Entity.Position,actor.Action);
				if(direction==default && actor.TurnTo is float turn)direction=new(MathF.Sin(turn*MathF.PI/180),0,MathF.Cos(turn*MathF.PI/180));
			}
		}
		if(actor==warden && wardenCombat?.AimAtTarget==true)direction=wardenCombat.Target-actorPosition;
		if(new Vector2(direction.X,direction.Z).LengthSquared()>.0001f)
		{
			float desired=MathF.Atan2(direction.X,direction.Z)*180/MathF.PI;
			actor.Facing=CharacterAnimationState.Facing(actor.Facing,desired,deltaTime);
			actor.Entity.EulerDegrees=new(0,actor.Facing,0);
		}
		float speed=new Vector2(velocity.X,velocity.Z).Length();
		bool creature=actor.Avatar==null && !actor.Player && actor!=guide && actor.NpcWorkKind.Length==0;
		bool attackPose=pose is CharacterPose.Attack or CharacterPose.UnarmedAttack or CharacterPose.Shoot;
		float authoredTime=attackPose&&slam ? wardenCombat!.AnimationTimeAt(slamTick) : attackPose&&swinging ? pose==CharacterPose.Shoot ? melee.AuthoredTime(animationTick,1,2) : melee.AuthoredTime(animationTick,pose==CharacterPose.UnarmedAttack ? .2600f : creature ? .625f : .432655f,pose==CharacterPose.UnarmedAttack ? 1 : creature ? 1.25f : 1.5333333f) : float.NaN;
		string heldTool=CharacterAnimationState.Tool(pose,actor.Equipment.TryGetValue("weapon",out string? heldWeapon) ? heldWeapon : "",local);
		if(actor.Player&&attackPose&&melee.Style.Length>0)heldTool=CharacterAnimationState.Swung(melee.Style,heldWeapon);
		if(pose==CharacterPose.Shoot && CharacterAnimationState.StringDrawn(authoredTime))heldTool="ToolBowDrawn";
		if(actor.Player)UpdateArrow(actor,melee,animationTick,pose==CharacterPose.Shoot && swinging);
		actor.Avatar?.Hold(heldTool,HeldItem(actor,heldTool,local),pose is CharacterPose.Chop or CharacterPose.Mine or CharacterPose.Fish or CharacterPose.Hammer or CharacterPose.Work or CharacterPose.Kindle);
		actor.Animation.Step(deltaTime,pose,speed,heldTool,simulationDeltaTime,authoredTime);
		actor.Grounding?.Step(deltaTime,simulationDeltaTime,pose,groundingContact ??= SampleGroundContact,local || creature);
		if(actor.Grounding?.Ready==true)
		{
			GroundedActorCount++;FootIkReadyActors++;FootIkOverrideCount+=actor.Grounding.OverrideCount;
			if(actor.Grounding.OverrideCount>0)FootIkSolvedActors++;
		}
		if(local)LocalFootIkSummary=actor.Grounding?.ContactSummary ?? "";
		if(actor==warden)CreatureFootIkSummary=actor.Grounding?.ContactSummary ?? "";
		if(actor.Animation.ClipCount>0) ReadyAnimatedActorCount++;
		if(local)
		{
			CombatTarget=melee.Target;CombatSequence=melee.Sequence;CombatPhase=swinging ? animationTick<melee.ImpactTick ? "windup" : "recovery" : "idle";CombatAuthoredTime=float.IsFinite(authoredTime) ? authoredTime : -1;
			AnimationPose=pose.ToString();AnimationState=(int)pose;AnimationClip=actor.Animation.Clip;
			AnimationClipCount=actor.Animation.ClipCount;AnimationTransitions=actor.Animation.Transitions;
			AnimationHitCount=actor.Motion.HitCount;AnimationTime=actor.Animation.Time;
			AnimationSpeed=actor.Animation.Speed;AnimationFacing=actor.Facing;AnimationModelId=unchecked((int)actor.Animation.ModelId);
		}
		else if(actor!=guide && RemoteAnimationPlayerId==0)
		{
			foreach(var pair in actors) if(pair.Value==actor) {RemoteAnimationPlayerId=pair.Key;break;}
			RemoteAnimationPose=pose.ToString();RemoteAnimationClip=actor.Animation.Clip;RemoteAnimationTime=actor.Animation.Time;
		}
	}

	private void UpdateCamera(float deltaTime)
	{
		if (hudViewportChanged || RecipeOpen || DialogueOpen || SessionOpen || MapExpanded || ContextOpen || AppearanceOpen || SuppliesOpen) CameraDragging=false;
		// Arrow keys otherwise seed the first HUD selectable in UiNavigationSystem.
		// This game enters keyboard UI navigation deliberately with Tab or a HUD click.
		if (Input.IsKeyPressed(Key.Tab)) keyboardUiMode=true;
		if (Input.IsMousePressed(MouseButton.Left)) keyboardUiMode=PointerOnHud() && (Ui.HasFocus || Ui.IsEditing(nameBox));
		if ((Input.IsMousePressed(MouseButton.Left) && !ContextOpen && !PointerOnHud()) || Ui.WasSubmitted(nameBox) || Ui.WasCancelled(nameBox)) keyboardUiMode=false;
		if (!keyboardUiMode && !Ui.IsEditing(nameBox) && !SocialKeyboardCaptured) Ui.ClearFocus();
		KeyboardCaptured=hudViewportChanged || RecipeOpen || SocialKeyboardCaptured || DialogueOpen || SkillsOpen || JournalOpen || SessionOpen || MapExpanded || AppearanceOpen || SuppliesOpen || Ui.HasFocus || Ui.IsEditing(nameBox);
		if (!ContextOpen && !AppearanceOpen && !SuppliesOpen && PerspectiveCameraMath.AllowKeyboardOrbit(KeyboardCaptured))
		{
			if (Input.IsKeyPressed(Key.Home)) { targetYaw=PerspectiveCameraMath.DefaultYaw; targetPitch=PerspectiveCameraMath.DefaultPitch; targetDistance=PerspectiveCameraMath.DefaultDistance; }
			targetYaw+=Input.GetAxisRaw(Key.Left,Key.Right)*90*deltaTime;
			targetPitch+=Input.GetAxisRaw(Key.Down,Key.Up)*60*deltaTime;
		}
		if (!hudViewportChanged && Input.IsMousePressed(MouseButton.Middle) && !ContextOpen && !PointerOnHud())
		{
			CameraDragging=true;
			cameraDragPointer=Input.MousePosition;
		}
		if (CameraDragging && Input.IsMouseDown(MouseButton.Middle))
		{
			Vector2 movement=Input.MousePosition-cameraDragPointer;
			cameraDragPointer=Input.MousePosition;
			// Absolute unlocked pointer coordinates share render-target pixels on both backends.
			if (float.IsFinite(movement.X) && float.IsFinite(movement.Y) && MathF.Abs(movement.X)<ScreenWidth && MathF.Abs(movement.Y)<ScreenHeight)
			{
				Vector2 orbit=PerspectiveCameraMath.OrbitDrag(movement,Ui.GetDisplayScale());
				targetYaw+=orbit.X;
				targetPitch+=orbit.Y;
			}
		}
		if (!Input.IsMouseDown(MouseButton.Middle)) CameraDragging=false;
		if (!hudViewportChanged && !ContextOpen && !PointerOnHud()) targetDistance-=Input.ScrollDelta.Y*2;
		targetYaw=PerspectiveCameraMath.WrapYaw(targetYaw);
		targetPitch=PerspectiveCameraMath.ClampPitch(targetPitch);
		targetDistance=PerspectiveCameraMath.ClampDistance(targetDistance);
		CameraYaw=PerspectiveCameraMath.WrapYaw(PerspectiveCameraMath.SmoothYaw(CameraYaw,targetYaw,deltaTime));
		CameraPitch=PerspectiveCameraMath.Smooth(CameraPitch,targetPitch,deltaTime);
		CameraDistance=PerspectiveCameraMath.Smooth(CameraDistance,targetDistance,deltaTime);
		if (actors.TryGetValue(PlayerId,out Actor? player))
		{
			Vector3 desired=player.Entity.Position+Vector3.UnitY*.8f;
			// Follow the already-interpolated actor exactly across the ground, but ease height so terrain facets and floor steps don't judder the view
			float focusHeight=MathF.Abs(desired.Y-cameraFocus.Y)>1 ? desired.Y : PerspectiveCameraMath.Smooth(cameraFocus.Y,desired.Y,deltaTime);
			cameraFocus=new(desired.X,focusHeight,desired.Z);
		}
		Vector3 renderFocus=cameraFocus;float renderYaw=CameraYaw,renderPitch=CameraPitch,renderDistance=CameraDistance;
		if(AppearanceOpen)
		{
			renderPitch=24;renderDistance=Math.Clamp(HudHeight*.0064f,3.6f,4.8f);
			if(actors.TryGetValue(PlayerId,out Actor? previewActor)){renderYaw=previewActor.Facing;renderFocus=previewActor.Entity.Position+Vector3.UnitY*.95f;}
			float yaw=renderYaw*MathF.PI/180;Vector3 right=new(MathF.Cos(yaw),0,-MathF.Sin(yaw));
			float offset=(2*(WardrobeLiveActorX/HudScale)/HudWidth-1)*HudWidth/HudHeight*MathF.Tan(CameraFov*MathF.PI/360)*renderDistance;
			renderFocus-=right*offset;
		}
		Vector3 position=PerspectiveCameraMath.Position(renderFocus,renderYaw,renderPitch,renderDistance);
		if(!AppearanceOpen)position.Y=MathF.Max(position.Y,PerspectiveCameraMath.GroundClearance(ref cameraFloor,terrainSurface.Height(position.X,position.Z),deltaTime));
		Camera.SetPosition(camera,position);
		Camera.SetYawPitch(camera,renderYaw,-renderPitch);
		CameraTargetX=cameraFocus.X; CameraTargetZ=cameraFocus.Z;
		CameraX=position.X; CameraY=position.Y; CameraZ=position.Z;
	}

	private bool ShowTarget(int id,Vector3 position) => hoverTarget == id || (actors.TryGetValue(PlayerId,out Actor? player) && Vector3.DistanceSquared(player.Entity.Position,position)<25);

	private void Receive(string packet)
	{
		if (packet.Length > 65536) throw new JsonException("Message too large.");
		using JsonDocument document = JsonDocument.Parse(packet, new JsonDocumentOptions { MaxDepth = 12 });
		JsonElement root = document.RootElement;
		if(ReadStationRecipeResult(root))return;
		if(ReadSocialPacket(root)) return;
		VillagePacket disposition = VillageProtocol.Classify(root,Connected ? PlayerId : 0,joining);
		if (disposition == VillagePacket.DiscardEarlyState) return;
		if (disposition == VillagePacket.Welcome)
		{
			PlayerId = Integer(root,"player");
			credential = Text(root,"resume");
			if (credential.Length is 0 or > 256) throw new JsonException("Invalid resume credential.");
			try { SaveData.Write("willowmere_resume",credential); }
			catch (Exception) { saveWarning = "Reconnect credential could not be saved on this device."; }
			Connected = true;
			joining = false;
			receivedSnapshotThisPoll = true;
			Status = "Connected to Willowmere";
			return;
		}
		if (disposition == VillagePacket.JoinRejected) { RejectConnection(Text(root,"message")); return; }
		if (disposition == VillagePacket.CommandRejected)
		{
			commandNotice.Show(Text(root,"message"));
			RejectWardrobeCommand();
			storyPending=0;if(DialogueOpen)conversationText=Text(root,"message");
			return;
		}
		int tick = Integer(root,"tick");
		if (tick < ServerTick) return;
		ServerTick = tick;
		bool firstSnapshot=!presentationTime.Started;
		presentationTime.Observe(tick);
		if (Integer(root,"you") != PlayerId) throw new JsonException("Snapshot identity mismatch.");
		receivedSnapshotThisPoll = true;
		HashSet<int> live = new();
		JsonElement players = root.GetProperty("players");
		if (players.GetArrayLength() > 256) throw new JsonException("Too many visible players.");
		foreach (JsonElement p in players.EnumerateArray())
		{
			int id = Integer(p,"id");
			Vector3 position = Position(p);
			if (!actors.TryGetValue(id,out Actor? actor))
			{
				actor = Spawn("TravellerAnimated",position,Text(p,"name"));
				if (id == PlayerId) actor.Label.SetColor(Gold);
				// A player arriving in view while standing still keeps the way they last walked instead of facing north
				if (p.TryGetProperty("facing",out JsonElement facing) && facing.TryGetSingle(out float yaw) && float.IsFinite(yaw)) { actor.Facing=yaw; actor.Entity.EulerDegrees=new(0,yaw,0); }
				actors.Add(id,actor);
			}
			live.Add(id);
			actor.Name=Text(p,"name");
			actor.Target = position;
			actor.Positions.Observe(tick,position);
			actor.Hp = Integer(p,"hp"); actor.MaxHp = Integer(p,"maxHp");
			actor.Action=Text(p,"action");
			// The server turns a standing player too, such as back to a fire they just lit
			if(p.TryGetProperty("facing",out JsonElement turned) && turned.TryGetSingle(out float turn) && float.IsFinite(turn) && turn!=actor.ServerFacing){actor.ServerFacing=turn;actor.TurnTo=turn;}
			if(actor.Action is not ("idle" or "walking"))actor.TurnTo=null;
			actor.Player=true;
			if(actor.Hp<=0) actor.Conversation.Clear();
			else if(id!=PlayerId) actor.Conversation.ObserveAction(actor.Action,actor.Action=="talk" ? NearestTalkDestination(position) : null);
			ObserveCombat(actor,tick,actor.Hp>0,p);
			ReadActorAppearance(actor,p,id==PlayerId);
			if (id == PlayerId)
			{
				Health=actor.Hp; MaxHealth=actor.MaxHp; CurrentAction=Text(p,"action"); Experience=Integer(p,"xp");
				PlayerX=position.X; PlayerZ=position.Z;
				Logs=Ore=Coins=0;
				inventory.Clear();
				foreach (JsonElement item in p.GetProperty("inventory").EnumerateArray())
				{
					string kind=Text(item,"item"); int count=Integer(item,"count");
					inventory[kind]=count;
					if (kind == "log") Logs=count; else if (kind == "ore") Ore=count; else if (kind == "coin") Coins=count;
				}
				InventorySlotsUsed=p.TryGetProperty("slotsUsed",out JsonElement used) ? used.GetInt32() : InventoryUiLogic.SlotCount(inventory);
				PendingCoins=p.TryGetProperty("pendingCoins",out JsonElement pending) ? pending.GetInt32() : 0;
			}
		}
		List<int> removed=new();
		foreach (var (id,actor) in actors)
		{
			if (live.Contains(id)) { actor.MissingSince=-1; continue; }
			// Playback runs a few ticks behind, so keep a departing actor until its displayed motion reaches the snapshot that dropped it
			if (actor.MissingSince<0) actor.MissingSince=tick;
			if (presentationTime.Tick>=actor.MissingSince) removed.Add(id);
		}
		foreach (int id in removed) { actors[id].Label.Destroy(); actors[id].Entity.Destroy(); if(actors[id].Arrow.IsValid)actors[id].Arrow.Destroy(); actors.Remove(id); socialNameColors.Remove(id); }
		PlayerCount=actors.Count;
		foreach (JsonElement r in root.GetProperty("resources").EnumerateArray())
		{
			int id=Integer(r,"id");
			if(resourcesById.TryGetValue(id,out Resource? resource))
			{
				bool available=r.GetProperty("available").GetBoolean();
				// The first snapshot after connecting shows the world as it is now, only later changes wait for avatar playback
				if(firstSnapshot){resource.PendingStates.Clear();ApplyResourceState(resource,available,Integer(r,"remaining"));}
				else{if(resource.PendingStates.Count>=32)resource.PendingStates.Dequeue();resource.PendingStates.Enqueue((tick,available,Integer(r,"remaining")));}
			}
		}
		slimeAlive=false;
		bool slimePresent=false;
		foreach (JsonElement enemy in root.GetProperty("enemies").EnumerateArray()) if (Integer(enemy,"id") == slimeId)
		{
			slimePresent=true;slime.EnemyPresent=true;
			slimeAlive=enemy.GetProperty("alive").GetBoolean();
			slime.Hp=Integer(enemy,"hp"); slime.MaxHp=Integer(enemy,"maxHp"); slime.Target=Position(enemy);
			slime.Entity.Position=slime.Target;
			ObserveCombat(slime,tick,slimeAlive,enemy);
		}
		if(!slimePresent)ResetEnemyCombatInterest(slime);
		if (!slimeAlive) slime.Label.Track(new Vector3(0,-1000,0),"");
		ReadFoeSnapshot(root.GetProperty("enemies"),tick);
		LastMessage=Text(root,"message");
		QuestComplete=root.GetProperty("questComplete").GetBoolean();
		ReadAdventureSnapshot(root);
		ReadSkillsSnapshot(root);
		ReadBagSnapshot(root);
		ReadActivitySnapshot(root);
		ReadGroundItems(root);
		ReadFires(root);
		ReadResidentSnapshot(root,tick);
		ReadStorySnapshot(root);
		ReadSocialSnapshot(root);
	}

	// Lighting a fire is work at no station; it kneels where bag crafting stands.
	private int LocalWorkTarget()
	{
		if(ActionTarget==0 && CurrentAction=="work")foreach(StationRecipe recipe in stationRecipeCatalog)if(recipe.FireSeconds>0 && recipe.Name==ActionName)return CharacterAnimationState.KindleTarget;
		return ActionTarget;
	}
	private void SendCommand(string type,int target=0,Vector2 ground=default,int count=1)
	{
		if (!Connected || connection == null) return;
		CommandSequence=sequence+1;
		string extra=type == "move" ? ",\"x\":"+ground.X.ToString("R",CultureInfo.InvariantCulture)+",\"z\":"+ground.Y.ToString("R",CultureInfo.InvariantCulture) : target != 0 ? ",\"target\":"+target+(count>1 ? ",\"count\":"+count : "") : "";
		if (!connection.Send("{\"v\":1,\"type\":"+Quote(type)+",\"seq\":"+(++sequence)+extra+"}")) {LoseConnection("Send failed: "+connection.LastError);return;}
		CancelConversationFacing();
		if(type!="talk")CloseDialogue();
		if(type=="talk" && actors.TryGetValue(PlayerId,out Actor? speaker))
		{
			// Talk can complete with only an idle snapshot, before the visual turn finishes.
			speaker.Conversation.Begin(target==guideId ? guide?.Target : ResidentDestination(target));
		}
		if(type is "gather" or "attack" or "talk" or "interact")
		{
			Vector3? destination=null;
			foreach(Resource r in resources) if(r.Id==target) destination=r.Position;
			if(target==guideId && guide!=null) destination=guide.Target;
			if(target==slimeId && slime!=null) destination=slime.Target;
			if(target==wardenId && warden!=null) destination=warden.Target;
			if(TryFoe((ulong)target,out Foe? foe)) destination=foe.Actor.Target;
			foreach(Station station in stations) if(station.Id==target) destination=station.Position;
			if(fires.TryGetValue(target,out Campfire? fire)) destination=fire.Position;
			destination=ResidentDestination(target) ?? destination;
			if(destination.HasValue)
			{
				marker.Position=destination.Value+Vector3.UnitY*.08f;marker.SetActive(true);markerLife=1.8f;
			}
		}
	}

	private void CancelConversationFacing()
	{
		if(actors.TryGetValue(PlayerId,out Actor? actor)) actor.Conversation.Clear();
	}

	private Vector3? NearestTalkDestination(Vector3 position)
	{
		Vector3? destination=guide?.Target;
		foreach(Actor resident in residents.Values)
		{
			if(!destination.HasValue || Vector3.DistanceSquared(position,resident.Target)<Vector3.DistanceSquared(position,destination.Value)) destination=resident.Target;
		}
		return destination;
	}

	private bool TryGround(Vector2 pointer,out Vector2 ground)
	{
		ground=default;
		return PerspectiveCameraMath.TryRay(pointer,new(ScreenWidth,ScreenHeight),new(CameraX,CameraY,CameraZ),CameraYaw,CameraPitch,CameraFov,out Vector3 ray) && terrainSurface.TryRay(new(CameraX,CameraY,CameraZ),ray,out ground);
	}
	private Vector3 GroundMarker(Vector2 ground)=>new(ground.X,terrainSurface.Height(ground.X,ground.Y)+.08f,ground.Y);
	private float InteractionGroundHeight(float x,float z)=>terrainSurface.Height(x,z);
	private float TerrainDistance(Vector3 origin,Vector3 direction)
	{
		Vector2 flat=new(direction.X,direction.Z);
		return flat.LengthSquared()>.000001f && terrainSurface.TryRay(origin,direction,out Vector2 ground) ? Vector2.Dot(ground-new Vector2(origin.X,origin.Z),flat)/flat.LengthSquared() : float.PositiveInfinity;
	}
	private bool TryInteractionRay(out Vector3 origin,out Vector3 direction)
	{
		origin=new(CameraX,CameraY,CameraZ);
		return PerspectiveCameraMath.TryRay(Input.MousePosition,new(ScreenWidth,ScreenHeight),origin,CameraYaw,CameraPitch,CameraFov,out direction);
	}

	private void Pick()
	{
		hoverCommand=hoverName=""; hoverTarget=0;hoverScenery=null;
		if (!Connected || PointerOnHud() || CameraDragging || Input.IsMouseDown(MouseButton.Middle)) return;
		if(TrySocialLabel(out int labelledPlayer)){hoverTarget=labelledPlayer;hoverName=actors[labelledPlayer].Name;return;}
		if(TryCombatPlateTarget(out int combatTarget))
		{
			hoverTarget=combatTarget;Actor? enemy=CombatActor((ulong)combatTarget);
			bool alive=EnemyAlive(combatTarget);
			hoverCommand=alive ? "attack" : "";hoverName=alive ? "Attack "+enemy?.Name : enemy?.Name+" remains";
			return;
		}
		float best=42*42;
		bool hasRay=TryInteractionRay(out Vector3 origin,out Vector3 ray);float opaqueDistance=float.PositiveInfinity;
		if(hasRay && TryPickWorldVolume(origin,ray,out WorldPick picked))
		{
			hoverTarget=picked.Target;hoverCommand=picked.Command;hoverName=picked.Name;hoverScenery=picked.Scenery;
			if(picked.Scenery?.Kind!="water")opaqueDistance=picked.OcclusionDistance;
		}
		// A hill hides what stands behind it; the allowance keeps a click at someone's feet on them
		if(hasRay)opaqueDistance=MathF.Min(opaqueDistance,TerrainDistance(origin,ray)+1.5f/ray.Length());
		if(hasRay && TrySocialPlayer(out int bodyPlayer,out float bodyDistance) && bodyDistance<opaqueDistance)
		{
			hoverTarget=bodyPlayer;hoverCommand="";hoverName=actors[bodyPlayer].Name;hoverScenery=null;
			opaqueDistance=bodyDistance;
		}
		float bestBody=float.PositiveInfinity;
		void Candidate(Vector3 at,int id,string command,string name,float radius,Vector3 body)
		{
			if(hasRay && Vector3.Dot(at-origin,ray)/ray.LengthSquared()>opaqueDistance)return;
			// Zoomed in, a fixed pixel circle at the chest misses heads and legs, so a ray through the body wins outright
			if(body!=Vector3.Zero && hasRay && WorldInteractionMath.TryBounds(origin,ray,at-body,at+body,out float hit) && hit<=opaqueDistance && hit<bestBody)
			{
				bestBody=hit;best=-1;hoverTarget=id;hoverCommand=command;hoverName=name;hoverScenery=null;return;
			}
			if(!PerspectiveCameraMath.TryProject(at,new(ScreenWidth,ScreenHeight),new(CameraX,CameraY,CameraZ),CameraYaw,CameraPitch,CameraFov,out Vector2 screen) || screen.X<0 || screen.Y<0)return;
			float distance=Vector2.DistanceSquared(Input.MousePosition,screen);
			if (distance <= radius*radius && distance < best) { best=distance;hoverTarget=id;hoverCommand=command;hoverName=name;hoverScenery=null; }
		}
		foreach(GroundDrop drop in groundItems.Values) Candidate(drop.Position+Vector3.UnitY*.35f,drop.Id,"pickup","Take "+ItemIcon(drop.Item),24,Vector3.Zero);
		Candidate(guide.Target+Vector3.UnitY,guideId,"talk","Talk to Guide Elowen",35,HumanBody);
		PickResidents(Candidate);
		if (slimeAlive) Candidate(slime.Target+Vector3.UnitY*.5f,slimeId,"attack","Attack Meadow Slime",35,SlimeBody);
		else if(slime!=null && slime.Entity.ActiveInHierarchy)Candidate(slime.Target+Vector3.UnitY*.35f,slimeId,"","Meadow Slime remains",35,Vector3.Zero);
		if(WardenAlive && warden!=null) Candidate(warden.Target+Vector3.UnitY,wardenId,"attack","Attack Mire Warden",42,WardenBody);
		else if(warden!=null && warden.Entity.ActiveInHierarchy)Candidate(warden.Target+Vector3.UnitY*.5f,wardenId,"","Mire Warden remains",42,Vector3.Zero);
		foreach(Foe foe in foes)
		{
			bool tall=foe.Actor.Animation!=null;
			if(foe.Alive)Candidate(foe.Actor.Target+Vector3.UnitY*(tall ? 1 : .5f),foe.Id,"attack","Attack "+foe.Actor.Name,35,tall ? HumanBody : BeastBody);
			else if(foe.Actor.Entity.ActiveInHierarchy)Candidate(foe.Actor.Target+Vector3.UnitY*.35f,foe.Id,"",foe.Actor.Name+" remains",35,Vector3.Zero);
		}
	}

	private static string GatherVerb(string kind)=>kind switch {"tree"=>"Chop","fish"=>"Fish",_=>"Mine"};
	private static string SpentText(string kind)=>kind switch {"tree"=>"Regrowing...","fish"=>"The water is still...",_=>"Nothing left yet..."};

	private Actor Spawn(string prefab,Vector3 position,string name)
	{
		Entity entity=Scene.Instantiate(prefab,position);
		if (!entity.IsValid) throw new InvalidOperationException("Missing prefab: "+prefab);
		entity.Name=name;
		Actor actor=new() {Entity=entity,Target=position,Name=name,Label=Label(16)};
		if(prefab.EndsWith("Animated",StringComparison.Ordinal))
		{
			if(avatarManifest!=null){actor.Avatar=new AvatarVisual(entity,avatarManifest);actor.Avatar.Apply(actor.Appearance,actor.Equipment);actor.Animation=new CharacterAnimationVisual(entity,avatarManifest.BodyNames,actor.Avatar.IsVisible);}
			else actor.Animation=new CharacterAnimationVisual(entity);
		}
		else if(prefab is "MireWarden" or "QuarryGhoul" or "SlateWight")
		{
			HashSet<string> parts=new(StringComparer.Ordinal);
			for(int i=0;i<entity.ChildCount;i++)parts.Add(entity.GetChild(i).Name);
			actor.Animation=new CharacterAnimationVisual(entity,parts);
		}
		if(actor.Animation!=null)actor.Grounding=new CharacterGroundingVisual(entity,actor.Animation,!prefab.EndsWith("Animated",StringComparison.Ordinal));
		return actor;
	}
	private WorldLabel Label(float size)
	{
		WorldLabel label=new(210,25,canvas,outlineWidth:.75f); label.SetFontSize(size); label.SetColor(Cream); return label;
	}
	private void ClearPlayers()
	{
		RestoreAppearancePortrait();
		ResetCombatPresentation();
		foreach (Actor a in actors.Values) { a.Label.Destroy(); a.Entity.Destroy(); if(a.Arrow.IsValid)a.Arrow.Destroy(); }
		actors.Clear(); PlayerCount=0; ServerTick=0;
		foreach (Resource resource in resources) resource.PendingStates.Clear();
		Health=MaxHealth=Experience=Logs=Ore=Coins=0;
		QuestComplete=false; CurrentAction="";
		ResetAdventure();
		ResetSkills();
		ResetActivityHud();
		ResetInventoryPlacement();
		ResetWardrobe();localEquipment.Clear();localAppearance=default;
		ResetHouses();
		AnimationPose="Idle";AnimationState=AnimationTransitions=AnimationHitCount=AnimationClipCount=AnimationModelId=0;
		AnimationClip=-1;AnimationTime=-1;AnimationSpeed=AnimationFacing=0;
		inventory.Clear(); EquippedWeapon=""; InventorySlotsUsed=PendingCoins=0;
		ClearFires();ClearGroundItems(); CloseContext(); SelectedItem="";
	}

	private void BuildHud()
	{
		canvas=Ui.CreateCanvas();ConfigureHudCanvas(canvas);if(!Ui.SetCanvasSortBias(canvas,0))throw new InvalidOperationException("HUD canvas layer is unavailable");
		// RsQuest has no box behind the region name: the panel stays only as its hit area.
		topPanel=Panel(new(0,0),16,16,350,130);Ui.SetImageColor(topPanel,Vector4.Zero);
		titleText=TextElement(new(0,0),32,27,320,32,"WILLOWMERE",16,Gold);
		Ui.SetFont(titleText,HudTheme.HeadingFont);Ui.SetTextShadow(titleText,new(0,0,0,1),new(0,1));
		subtitleText=TextElement(new(0,0),32,62,310,24,"Willowmere / The village by the mere",16,Cream);
		statusText=TextElement(new(0,0),32,94,310,42,Status,15,Cream);
		statsPanel=FramedPanel(new(1,0),-276,16,260,292);
		journalText=TextElement(new(1,0),-258,30,224,25,"TRAVELLER'S JOURNAL",18,Gold);
		healthText=TextElement(new(1,0),-258,66,224,62,"Waiting for server...",16,Cream);
		inventoryText=TextElement(new(1,0),-258,137,224,64,"SATCHEL\nLogs  --    Ore  --",17,Cream);
		questText=TextElement(new(1,0),-258,213,224,82,"FIRST STEPS\nMeet Guide Elowen.",15,Gold);
		bottomPanel=FramedPanel(new(0,1),16,-146,710,130);
		messageText=TextElement(new(0,1),32,-133,675,45,"",16,Cream);
		hoverText=TextElement(new(0,1),32,-85,675,22,"Click the ground to walk. Trees: logs. Rocks: ore. Slime: combat.",15,Gold);
		BuildSessionHud();
		nameBox=hudWidgets.Own(Ui.CreateTextBox(canvas)); Place(nameBox,new(0,1),32,-52,180,29);Ui.SetTextBoxText(nameBox,"Traveller");Ui.SetMaxLength(nameBox,32);Ui.SetFont(nameBox,HudTheme.BodyFont);Ui.SetFontSize(nameBox,15);
		reconnectButton=Button("Reconnect",new(0,1),224,-52,138,29);
		disconnectButton=Button("Disconnect",new(0,1),374,-52,138,29);
		stopButton=Button("Stop",new(0,1),524,-52,184,29);
		BuildRibbonFrame();
		LayoutHud(HudWidth,HudHeight);
	}
	private void LayoutHud(float width,float height)
	{
		if(width!=HudWidth || height!=HudHeight) CancelInventoryGesture();
		if(InventoryUiLogic.CloseContextOnResize(ContextOpen,new(HudWidth,HudHeight),new(width,height)))
		{
			CloseContext();contextClosedForResize=true;
			if(itemHudReady) {SetHudActive(tooltipPanel,false);tooltipTitle.SetActive(false);tooltipText.SetActive(false);}
		}
		HudWidth=width; HudHeight=height;
		VillageHudLayout layout=VillagePresentation.Layout(width,height);
		CompactHud=layout.Compact;
		void Rect(Entity entity,Vector4 rect) => Place(entity,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);
		void Inside(Entity entity,Vector4 panel,float x,float y,float h,float size)
		{
			Rect(entity,new(panel.X+x,panel.Y+y,panel.Z-2*x,h)); Ui.SetFontSize(entity,size);
		}
		Rect(topPanel,layout.Top); Rect(statsPanel,layout.Stats); Rect(bottomPanel,layout.Bottom);
		Inside(titleText,layout.Top,12,4,20,16);Ui.SetTextWrap(titleText,false);Ui.SetClip(titleText,true);
		subtitleText.SetActive(false);questText.SetActive(false);messageText.SetActive(false);
		HudLayout docks=HudLayout.Calculate(width,height);
		Rect(statusText,docks.Status);Ui.SetFontSize(statusText,12);Ui.SetClip(statusText,true);
		hoverText.SetActive(false);
		Rect(nameBox,layout.Name); Rect(reconnectButton,layout.Reconnect); Rect(disconnectButton,layout.Disconnect);
		Rect(stopButton,new(layout.Bottom.X+layout.Bottom.Z-170,layout.Bottom.Y+5,76,22));
		Ui.SetFontSize(nameBox,CompactHud ? 12 : 14);
		ReconnectPoint=HudScreen(new Vector2(layout.Reconnect.X+layout.Reconnect.Z/2,layout.Reconnect.Y+layout.Reconnect.W/2));
		DisconnectPoint=HudScreen(new Vector2(layout.Disconnect.X+layout.Disconnect.Z/2,layout.Disconnect.Y+layout.Disconnect.W/2));
		ReconnectX=ReconnectPoint.X; ReconnectY=ReconnectPoint.Y;
		DisconnectX=DisconnectPoint.X; DisconnectY=DisconnectPoint.Y;
		NameX=(layout.Name.X+layout.Name.Z/2)*HudScale; NameY=(layout.Name.Y+layout.Name.W/2)*HudScale;
		LayoutItemHud();
		LayoutAdventure();
		LayoutActivityHud();
		LayoutWardrobeHud();
		LayoutSessionHud();
		LayoutStoriesHud();
		LayoutSocialHud();
		LayoutHudShell();
	}
	private Entity Button(string label,Vector2 anchor,float x,float y,float w,float h)
	{
		Entity e=hudWidgets.Own(Ui.CreateButton(canvas));Skin(e,true,label);Place(e,anchor,x,y,w,h);return e;
	}
	private Entity Panel(Vector2 anchor,float x,float y,float w,float h)
	{
		Entity e=hudWidgets.Own(Ui.CreateImage(canvas));Place(e,anchor,x,y,w,h);Ui.SetImageColor(e,Ink);Ui.SetImageCornerRadius(e,0);return e;
	}
	private Entity TextElement(Vector2 anchor,float x,float y,float w,float h,string text,float size,Vector4 color)
	{
		Entity e=ItemTextLabel(hudWidgets.Own(Ui.CreateText(canvas,text)));Place(e,anchor,x,y,w,h);Ui.SetFont(e,HudTheme.BodyFont);Ui.SetFontSize(e,size);Ui.SetTextColor(e,color);Ui.SetTextAlign(e,UiHAlign.Left,UiVAlign.Top);Ui.SetTextWrap(e,true);return e;
	}
	// Size and CSS-style tracking together: the engine's spacing is in canvas units, so it follows the size it is set with.
	private static void Track(Entity e,float size,float em){Ui.SetFontSize(e,size);Ui.SetTextLetterSpacing(e,size*em);}
	private void Place(Entity e,Vector2 anchor,float x,float y,float w,float h)
	{
		Ui.SetAnchors(e,anchor,anchor);Ui.SetPivot(e,Vector2.Zero);Ui.SetRect(e,x,y,w,h);
		PlaceSkin(e,anchor,x,y,w,h);
	}
	private bool PointerOnHud() => HudShortcuts.PointerOnHud(UiHidden,PointerOnRestore(),VisibleHudPointer());
	private bool VisibleHudPointer() => PointerOnHudShell() || PointerOnLevelUp() || RecipeOpen || SkillsOpen || JournalOpen || DialogueOpen || SessionOpen || PointerOnWardrobe() || MapExpanded || SocialContainsPointer() || ActivityContainsPointer() || ContextOpen || sessionToggle.IsValid && sessionToggle.ActiveInHierarchy && Ui.Contains(sessionToggle,Input.MousePosition) || stopButton.IsValid && stopButton.ActiveInHierarchy && Ui.Contains(stopButton,Input.MousePosition) || Ui.Contains(topPanel,Input.MousePosition) || BackpackVisible && Ui.Contains(statsPanel,Input.MousePosition) || UsePillContainsPointer() || vitalsPanel.ActiveInHierarchy && Ui.Contains(vitalsPanel,Input.MousePosition) || Ui.Contains(bottomPanel,Input.MousePosition) || (adventurePanel.IsValid && Ui.Contains(adventurePanel,Input.MousePosition)) || MinimapContainsPointer();
	private static (int Hp,int MaxHp) PresentedHealth(Actor actor)
	{
		return actor.CombatObserved ? (actor.CombatFrame.Hp,actor.CombatFrame.MaxHp) : (actor.Hp,actor.MaxHp);
	}
	private (int Hp,int MaxHp) LocalPresentedHealth()
	{
		return actors.TryGetValue(PlayerId,out Actor? player) ? PresentedHealth(player) : (Health,MaxHealth);
	}
	private static string EnemyHealthLabel(Actor actor,bool alive,string name)
	{
		if(!(actor.CombatObserved ? actor.CombatFrame.Alive : alive))return "";
		var hp=PresentedHealth(actor);return $"{name}  {hp.Hp}/{hp.MaxHp}";
	}
	private void UpdateHud()
	{
		if(actors.TryGetValue(PlayerId,out Actor? player))
		{
			int limit=Math.Max(8,(int)((HudLayout.Calculate(HudWidth,HudHeight).Sidebar.Z-100)/(HudHeight<400 ? 6 : 9)));
			Ui.SetText(playerNameText,ChatUiLogic.Clip(player.Name,20));
		}
		Ui.SetText(statusText,Connected ? SocialOnlineCount+" online / "+SocialNearbyCount+" nearby" : AutoReconnectPending ? "Reconnecting..." : "Offline / progress saved");Ui.SetTextWrap(statusText,false);
		bool danger=Connected && Health>0 && HudLayout.HealthFill(Health,MaxHealth)<=.25f;
		var hp=LocalPresentedHealth();
		Ui.SetText(healthText,Connected ? hp.MaxHp>0 ? $"{hp.Hp} / {hp.MaxHp} HP" : "Loading health..." : "Disconnected");
		Ui.SetTextColor(healthText,danger ? HudTheme.Error : HudTheme.Text);
		Ui.SetText(questText,Connected ? $"Total level {TotalLevel}  /  Combat {CombatLevel}" : "Your progress is saved by the world");
		Feedback=InventoryUiLogic.EquipmentFeedback(commandNotice.TextFor(saveWarning.Length > 0 ? saveWarning : LastMessage),ItemName);
		Ui.SetText(hoverText,hoverName.Length > 0 ? hoverName+"  /  LEFT CLICK" : "Click to walk / interact  |  Wheel to zoom");
		UpdateSessionHud();
	}
	private static int Integer(JsonElement e,string name) => e.GetProperty(name).GetInt32();
	// Wire text never carries item icon tokens; only client copy places them.
	private static string Text(JsonElement e,string name) => ItemIconText.Strip(e.GetProperty(name).GetString() ?? "");
	private static float Number(JsonElement e,string name)
	{
		float value=e.GetProperty(name).GetSingle();
		if (!float.IsFinite(value)) throw new JsonException("Nonfinite coordinate.");
		return value;
	}
	private Vector3 Position(JsonElement e)
	{
		float x=Number(e,"x"),z=Number(e,"z");return new(x,terrainSurface.Height(x,z),z);
	}
	private static string Quote(string value) => "\""+JsonEncodedText.Encode(value).ToString()+"\"";

	public override void OnDetach()
	{
		RestoreAppearancePortrait();
		CancelConnectionRecovery();
		connection?.Dispose(); connection=null;
		DestroySocial();
		ClearPlayers();
		DestroyAdventure();
		DestroyHouses();
		ResetHarvestVisuals();
		resources.Clear();resourcesById.Clear();resourceHoverLabel?.Destroy();resourceHoverLabel=null;
		if (guide != null) { guide.Label.Destroy(); DestroyOwned(guide.Entity); guide=null!; }
		if (slime != null) { slime.Label.Destroy(); DestroyOwned(slime.Entity); slime=null!; }
		slimeCombatVisual=null;DestroyFoes();
		DestroyOwned(marker); marker=default;
		// UI parenting controls layout; every widget must be destroyed explicitly.
		hudWidgets.DestroyAll(DestroyOwned);itemTextLabels.Clear();
		combatPlates.Clear();combatBadges.Clear();
		hudSkins.Clear();
		minimapFeatures.Clear();minimapPanel=minimapTitle=minimapPlayer=default;
		DestroyOwned(canvas); canvas=default;
		iconTextures.Clear();
		CloseContext(); ClearGroundItems();
		if (World.IsValid(previousCamera)) Camera.SetMain(previousCamera);
		DestroyOwned(camera); camera=default;
		Input.CursorLockRequested=previousCursorLock;
		Input.OsCursorVisible=previousCursorVisible;
		Connected=joining=worldReady=false;
	}
	private static void DestroyOwned(Entity entity)
	{
		if (World.IsValid(entity)) entity.Destroy();
	}
}
