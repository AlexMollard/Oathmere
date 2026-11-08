using System;
using System.Collections.Generic;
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
	public int HudWidth=1280,HudHeight=720;
	public bool CompactHud;
	public float CameraYaw=35, CameraPitch=55, CameraDistance=30, CameraFov=50;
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

	private sealed class Actor
	{
		public Entity Entity;
		public WorldLabel Label = null!;
		public Vector3 Target;
		public string Name = "";
		public int Hp, MaxHp;
		public string Action="idle";
		public float Facing;
		public readonly CharacterAnimationState Motion=new();
		public CharacterAnimationVisual? Animation;
	}
	private sealed class Resource
	{
		public int Id;
		public string Kind = "";
		public Vector3 Position;
		public Entity Entity;
		public WorldLabel Label = null!;
		public bool Available;
		public int Remaining;
	}

	private ServerConnection? connection;
	private readonly Dictionary<int, Actor> actors = new();
	private readonly List<Resource> resources = new();
	private Entity canvas, camera, marker, statusText, healthText, inventoryText, questText, messageText, hoverText;
	private Entity reconnectButton, disconnectButton, stopButton, nameBox;
	private Entity topPanel, statsPanel, bottomPanel;
	private Entity titleText, subtitleText, journalText;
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
	private bool receivedSnapshotThisPoll;
	private Vector2 minBounds, maxBounds;
	private Vector3 cameraFocus=new(.5f,.8f,.5f);
	private Vector2 cameraDragPointer;
	private string hoverCommand = "", hoverName = "";
	private int hoverTarget;
	private static readonly Vector4 Ink = new(.17f,.12f,.075f,.96f);
	private static readonly Vector4 Cream = new(.97f,.90f,.73f,1);
	private static readonly Vector4 Gold = new(.78f,.59f,.31f,1);

	public override void OnAttach()
	{
		previousCamera=Camera.Main;
		previousCursorLock=Input.CursorLockRequested;
		previousCursorVisible=Input.OsCursorVisible;
		Input.CursorLockRequested = false;
		Input.OsCursorVisible = true;
		BuildHud();
		BuildItemHud();
		camera = Camera.CreateFree(PerspectiveCameraMath.Position(cameraFocus,CameraYaw,CameraPitch,CameraDistance), CameraFov);
		Camera.SetMain(camera);
		Camera.SetPerspective(camera,CameraFov);
		try
		{
			ReadWorld();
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
	}

	private void ReadWorld()
	{
		string text = Assets.ReadText("project://assets/world/world.json") ?? throw new InvalidOperationException("Missing shared world data.");
		using JsonDocument document = JsonDocument.Parse(text);
		JsonElement root = document.RootElement;
		ReadItemsAndScenery(root);
		JsonElement bounds = root.GetProperty("bounds");
		minBounds = new(Number(bounds,"minX"),Number(bounds,"minZ"));
		maxBounds = new(Number(bounds,"maxX"),Number(bounds,"maxZ"));
		cameraFocus=Position(root.GetProperty("spawn"))+Vector3.UnitY*.8f;
		foreach (JsonElement r in root.GetProperty("resources").EnumerateArray())
		{
			Resource resource = new() { Id = Integer(r,"id"), Kind = Text(r,"kind"), Position = Position(r) };
			resource.Entity = Scene.Instantiate(resource.Kind == "tree" ? "WillowTree" : "CopperRock", resource.Position);
			resource.Label = Label(16);
			resources.Add(resource);
		}
		JsonElement g = root.GetProperty("guide");
		guideId = Integer(g,"id");
		guide = Spawn("GuideAnimated",Position(g),Text(g,"name"));
		JsonElement s = root.GetProperty("slime");
		slimeId = Integer(s,"id");
		slime = Spawn("MeadowSlime",Position(s),Text(s,"name"));
		slime.Entity.SetActive(false);
		LastMessage = "Welcome to Willowmere. Meet Guide Elowen beside the fountain.";
	}

	private void Join()
	{
		if (!worldReady) return;
		if (!VillageProtocol.TryNickname(Ui.GetTextBoxText(nameBox),out pendingName,out string error))
		{
			Status=error;
			return;
		}
		connection?.Dispose();
		connection = new ServerConnection();
		ClearPlayers();
		Connected = false;
		helloSent = false;
		sequence = 0;
		commandNotice.Clear();
		connectAge = snapshotAge = 0;
		joining = connection.Connect(Host, Port, targetAlias: "oathmere");
		Status = joining ? "Joining Willowmere..." : "Join failed: " + connection.LastError;
		Ui.ClearFocus();
		keyboardUiMode=false;
	}

	private void Leave(string reason)
	{
		connection?.Disconnect();
		joining = Connected = helloSent = false;
		Status = reason;
		commandNotice.Clear();
		ClearPlayers();
		slimeAlive = false;
		if (slime != null) slime.Entity.SetActive(false);
		foreach (Resource r in resources) r.Available = false;
		marker.SetActive(false);
		Ui.ClearFocus();
		keyboardUiMode=false;
	}

	public override void OnUpdate(float deltaTime)
	{
		Ticks++;
		commandNotice.Tick(deltaTime);
		Vector4 canvasRect=Ui.GetRect(canvas);
		if (canvasRect.Z > 0 && canvasRect.W > 0 && ((int)canvasRect.Z != HudWidth || (int)canvasRect.W != HudHeight)) LayoutHud((int)canvasRect.Z,(int)canvasRect.W);
		if (!ContextOpen && !contextClosedForResize)
		{
			if (Ui.WasActivated(reconnectButton)) Join();
			if (Ui.WasActivated(disconnectButton)) Leave("Disconnected. Your server profile is saved; Reconnect to return.");
			if (Ui.WasActivated(stopButton) && Connected) SendCommand("stop");
		}
		PollNetwork(deltaTime);
		bool itemInputConsumed=HandleItemInput();
		AnimatedActorCount=ReadyAnimatedActorCount=0;
		RemoteAnimationPlayerId=0;RemoteAnimationClip=-1;RemoteAnimationTime=-1;RemoteAnimationPose="Idle";
		foreach (var actorPair in actors)
		{
			Actor a=actorPair.Value;
			Vector3 old = a.Entity.Position;
			Vector3 next = Vector3.Lerp(old, a.Target, Math.Clamp(deltaTime * 16,0,1));
			a.Entity.Position = next;
			UpdateAnimation(a,deltaTime,deltaTime>0 ? (next-old)/deltaTime : Vector3.Zero,actorPair.Key==PlayerId);
		}
		if(guide!=null)
		{
			UpdateAnimation(guide,deltaTime,Vector3.Zero,false);
			GuideAnimationPose=guide.Motion.Pose.ToString();GuideAnimationClip=guide.Animation?.Clip ?? -1;GuideAnimationTime=guide.Animation?.Time ?? -1;
		}
		UpdateCamera(deltaTime);
		Pick();
		foreach (var pair in actors)
		{
			Actor a=pair.Value;
			bool show=pair.Key != PlayerId || a.Hp < a.MaxHp;
			a.Label.Track(a.Entity.Position+new Vector3(0,2.6f,0),show ? a.Name+(a.Hp<a.MaxHp ? $"  {a.Hp}/{a.MaxHp}" : "") : "");
		}
		if (guide != null) guide.Label.Track(guide.Target+new Vector3(0,2.8f,0),"Guide Elowen  /  TALK");
		if (slime != null && slimeAlive) slime.Label.Track(slime.Target+new Vector3(0,1.7f,0),ShowTarget(slimeId,slime.Target) ? $"Meadow Slime  {slime.Hp}/{slime.MaxHp}" : "");
		foreach (Resource r in resources)
		{
			r.Label.Track(r.Position+new Vector3(0,r.Kind == "tree" ? 4.6f : 1.6f,0),
				Connected && ShowTarget(r.Id,r.Position) ? (r.Available ? (r.Kind == "tree" ? "Willow / CHOP" : "Copper / MINE") + $"  {r.Remaining}" : "Regrowing...") : "");
		}
		if (Input.IsMousePressed(MouseButton.Left) && InventoryUiLogic.WorldInputAllowed(ContextOpen,itemInputConsumed) && PerspectiveCameraMath.AllowWorldClick(PointerOnHud(),CameraDragging || Input.IsMouseDown(MouseButton.Middle) || Input.IsMouseReleased(MouseButton.Middle),Connected))
		{
			Ui.ClearFocus();
			if (SelectedItem.Length>0) UseSelected(hoverTarget);
			else if (hoverCommand.Length > 0) SendCommand(hoverCommand,hoverTarget);
			else if (TryGround(Input.MousePosition,out Vector2 ground) && ground.X >= minBounds.X && ground.Y >= minBounds.Y && ground.X < maxBounds.X && ground.Y < maxBounds.Y)
			{
				SendCommand("move",0,ground);
				marker.Position = new(ground.X,.08f,ground.Y);
				marker.SetActive(true);
				markerLife = 1.2f;
			}
		}
		if (markerLife > 0 && (markerLife -= deltaTime) <= 0) marker.SetActive(false);
		UpdateHud();
		UpdateItemHud();
	}

	private void UpdateAnimation(Actor actor,float deltaTime,Vector3 velocity,bool local)
	{
		if(actor.Animation==null) return;
		AnimatedActorCount++;
		Resource? nearest=null;
		float best=1.8f*1.8f;
		foreach(Resource resource in resources)
		{
			float distance=Vector3.DistanceSquared(actor.Entity.Position,resource.Position);
			if(distance<best) {best=distance;nearest=resource;}
		}
		CharacterPose pose=actor.Motion.Step(deltaTime,velocity,nearest?.Kind ?? "");
		Vector3 direction=velocity;
		if(pose!=CharacterPose.Walk)
		{
			if(actor.Action=="gather" && nearest!=null) direction=nearest.Position-actor.Entity.Position;
			else if(actor.Action=="attack" && slimeAlive) direction=slime.Target-actor.Entity.Position;
			else if(actor.Action=="talk" && guide!=null && actor!=guide) direction=guide.Target-actor.Entity.Position;
		}
		if(new Vector2(direction.X,direction.Z).LengthSquared()>.0001f)
		{
			float desired=MathF.Atan2(direction.X,direction.Z)*180/MathF.PI;
			actor.Facing=CharacterAnimationState.Facing(actor.Facing,desired,deltaTime);
			actor.Entity.EulerDegrees=new(0,actor.Facing,0);
		}
		float speed=new Vector2(velocity.X,velocity.Z).Length();
		actor.Animation.Step(deltaTime,pose,speed,CharacterAnimationState.Tool(pose,local ? EquippedWeapon : "",local));
		if(actor.Animation.ClipCount>0) ReadyAnimatedActorCount++;
		if(local)
		{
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
		if (ContextOpen) { CameraDragging=false; return; }
		// Arrow keys otherwise seed the first HUD selectable in UiNavigationSystem.
		// This game enters keyboard UI navigation deliberately with Tab or a HUD click.
		if (Input.IsKeyPressed(Key.Tab)) keyboardUiMode=true;
		if (Input.IsMousePressed(MouseButton.Left)) keyboardUiMode=PointerOnHud() && (Ui.HasFocus || Ui.IsEditing(nameBox));
		if ((Input.IsMousePressed(MouseButton.Left) && !PointerOnHud()) || Ui.WasSubmitted(nameBox) || Ui.WasCancelled(nameBox)) keyboardUiMode=false;
		if (!keyboardUiMode && !Ui.IsEditing(nameBox)) Ui.ClearFocus();
		KeyboardCaptured=Ui.HasFocus || Ui.IsEditing(nameBox);
		if (PerspectiveCameraMath.AllowKeyboardOrbit(KeyboardCaptured))
		{
			if (Input.IsKeyPressed(Key.Home)) { CameraYaw=35; CameraPitch=55; CameraDistance=30; }
			CameraYaw+=Input.GetAxisRaw(Key.Left,Key.Right)*90*deltaTime;
			CameraPitch+=Input.GetAxisRaw(Key.Down,Key.Up)*60*deltaTime;
		}
		if (Input.IsMousePressed(MouseButton.Middle) && !PointerOnHud())
		{
			CameraDragging=true;
			cameraDragPointer=Input.MousePosition;
		}
		if (CameraDragging && Input.IsMouseDown(MouseButton.Middle))
		{
			Vector2 movement=Input.MousePosition-cameraDragPointer;
			cameraDragPointer=Input.MousePosition;
			// Absolute unlocked pointer coordinates share render-target pixels on both backends.
			if (float.IsFinite(movement.X) && float.IsFinite(movement.Y) && MathF.Abs(movement.X)<HudWidth && MathF.Abs(movement.Y)<HudHeight)
			{
				CameraYaw+=movement.X*.25f;
				CameraPitch+=movement.Y*.25f;
			}
		}
		if (!Input.IsMouseDown(MouseButton.Middle)) CameraDragging=false;
		if (!PointerOnHud()) CameraDistance-=Input.ScrollDelta.Y*2;
		CameraYaw=PerspectiveCameraMath.WrapYaw(CameraYaw);
		CameraPitch=PerspectiveCameraMath.ClampPitch(CameraPitch);
		CameraDistance=PerspectiveCameraMath.ClampDistance(CameraDistance);
		if (actors.TryGetValue(PlayerId,out Actor? player))
		{
			Vector3 desired=player.Entity.Position+Vector3.UnitY*.8f;
			cameraFocus=Vector3.Lerp(cameraFocus,desired,1-MathF.Exp(-8*MathF.Max(0,deltaTime)));
		}
		Vector3 position=PerspectiveCameraMath.Position(cameraFocus,CameraYaw,CameraPitch,CameraDistance);
		Camera.SetPosition(camera,position);
		Camera.SetYawPitch(camera,CameraYaw,-CameraPitch);
		CameraTargetX=cameraFocus.X; CameraTargetZ=cameraFocus.Z;
		CameraX=position.X; CameraY=position.Y; CameraZ=position.Z;
	}
	private bool ShowTarget(int id,Vector3 position) => hoverTarget == id || (actors.TryGetValue(PlayerId,out Actor? player) && Vector3.DistanceSquared(player.Entity.Position,position)<25);

	private void PollNetwork(float deltaTime)
	{
		if (connection == null || (!joining && !Connected)) return;
		receivedSnapshotThisPoll = false;
		connection.Poll();
		connectAge += deltaTime;
		if (connection.IsConnected && !helloSent)
		{
			helloSent = connection.Send("{\"v\":1,\"type\":\"hello\",\"name\":"+Quote(pendingName)+",\"resume\":"+Quote(credential)+"}");
			if (!helloSent) { Leave("Could not send greeting: " + connection.LastError); return; }
		}
		for (int i=0; i<16 && connection.TryReceive(out string packet); i++)
		{
			try { Receive(packet); }
			catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException or KeyNotFoundException or OverflowException)
			{
				Leave("Server sent an invalid message: " + e.Message);
				return;
			}
		}
		if (Connected)
		{
			snapshotAge = VillageProtocol.SnapshotAgeAfterPoll(snapshotAge,deltaTime,receivedSnapshotThisPoll);
			if (!connection.IsConnected || snapshotAge > 12) Leave("Connection lost. Reconnect to resume your server profile.");
		}
		else if (joining && connectAge > 15) Leave("Join timed out. Check that the Willowmere server and browser gateway are running.");
	}

	private void Receive(string packet)
	{
		if (packet.Length > 65536) throw new JsonException("Message too large.");
		using JsonDocument document = JsonDocument.Parse(packet, new JsonDocumentOptions { MaxDepth = 12 });
		JsonElement root = document.RootElement;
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
		if (disposition == VillagePacket.JoinRejected) { Leave(Text(root,"message")); return; }
		if (disposition == VillagePacket.CommandRejected)
		{
			commandNotice.Show(Text(root,"message"));
			return;
		}
		int tick = Integer(root,"tick");
		if (tick < ServerTick) return;
		ServerTick = tick;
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
				actors.Add(id,actor);
			}
			live.Add(id);
			actor.Target = position;
			actor.Hp = Integer(p,"hp"); actor.MaxHp = Integer(p,"maxHp");
			actor.Action=Text(p,"action");
			actor.Motion.ObserveSnapshot(tick,actor.Hp,actor.Action);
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
				EquippedWeapon="";
				if (p.TryGetProperty("equipment",out JsonElement equipment)) foreach(JsonElement equipped in equipment.EnumerateArray()) EquippedWeapon=Text(equipped,"item");
				InventorySlotsUsed=p.TryGetProperty("slotsUsed",out JsonElement used) ? used.GetInt32() : InventoryUiLogic.SlotCount(inventory);
				PendingCoins=p.TryGetProperty("pendingCoins",out JsonElement pending) ? pending.GetInt32() : 0;
			}
		}
		List<int> removed=new();
		foreach (int id in actors.Keys) if (!live.Contains(id)) removed.Add(id);
		foreach (int id in removed) { actors[id].Label.Destroy(); actors[id].Entity.Destroy(); actors.Remove(id); }
		PlayerCount=actors.Count;
		foreach (JsonElement r in root.GetProperty("resources").EnumerateArray())
		{
			int id=Integer(r,"id");
			foreach (Resource resource in resources) if (resource.Id == id)
			{
				resource.Available=r.GetProperty("available").GetBoolean(); resource.Remaining=Integer(r,"remaining");
				resource.Entity.Scale = resource.Available ? Vector3.One : new Vector3(.45f,.18f,.45f);
			}
		}
		slimeAlive=false;
		foreach (JsonElement enemy in root.GetProperty("enemies").EnumerateArray()) if (Integer(enemy,"id") == slimeId)
		{
			slimeAlive=enemy.GetProperty("alive").GetBoolean();
			slime.Hp=Integer(enemy,"hp"); slime.MaxHp=Integer(enemy,"maxHp"); slime.Target=Position(enemy);
			slime.Entity.Position=slime.Target;
		}
		slime.Entity.SetActive(slimeAlive);
		if (!slimeAlive) slime.Label.Track(new Vector3(0,-1000,0),"");
		LastMessage=Text(root,"message");
		QuestComplete=root.GetProperty("questComplete").GetBoolean();
		ReadGroundItems(root);
	}

	private void SendCommand(string type,int target=0,Vector2 ground=default)
	{
		if (!Connected || connection == null) return;
		CommandSequence=sequence+1;
		string extra=type == "move" ? ",\"x\":"+ground.X.ToString("R",CultureInfo.InvariantCulture)+",\"z\":"+ground.Y.ToString("R",CultureInfo.InvariantCulture) : target != 0 ? ",\"target\":"+target : "";
		if (!connection.Send("{\"v\":1,\"type\":"+Quote(type)+",\"seq\":"+(++sequence)+extra+"}")) Leave("Send failed: "+connection.LastError);
	}

	private bool TryGround(Vector2 pointer,out Vector2 ground)
		=> PerspectiveCameraMath.TryGround(pointer,new(HudWidth,HudHeight),new(CameraX,CameraY,CameraZ),CameraYaw,CameraPitch,CameraFov,out ground);

	private void Pick()
	{
		hoverCommand=hoverName=""; hoverTarget=0;
		if (!Connected || PointerOnHud() || CameraDragging || Input.IsMouseDown(MouseButton.Middle)) return;
		float best=42*42;
		void Candidate(Vector3 at,int id,string command,string name,float radius)
		{
			Vector2 screen=Camera.WorldToScreen(at);
			if (screen.X < 0 || screen.Y < 0) return;
			float distance=Vector2.DistanceSquared(Input.MousePosition,screen);
			if (distance <= radius*radius && distance < best) { best=distance;hoverTarget=id;hoverCommand=command;hoverName=name; }
		}
		foreach (Resource r in resources) Candidate(r.Position+new Vector3(0,r.Kind == "tree" ? 1.5f : .5f,0),r.Id,r.Available ? "gather" : "",r.Available ? (r.Kind == "tree" ? "Chop willow  /  logs" : "Mine copper  /  ore") : "Regrowing...",42);
		foreach(GroundDrop drop in groundItems.Values) Candidate(drop.Position+Vector3.UnitY*.35f,drop.Id,"pickup","Take "+ItemName(drop.Item),24);
		Candidate(guide.Target+Vector3.UnitY,guideId,"talk","Talk to Guide Elowen",35);
		if (slimeAlive) Candidate(slime.Target+Vector3.UnitY*.5f,slimeId,"attack","Attack Meadow Slime",35);
	}

	private Actor Spawn(string prefab,Vector3 position,string name)
	{
		Entity entity=Scene.Instantiate(prefab,position);
		if (!entity.IsValid) throw new InvalidOperationException("Missing prefab: "+prefab);
		entity.Name=name;
		return new Actor { Entity=entity,Target=position,Name=name,Label=Label(16),Animation=prefab.EndsWith("Animated",StringComparison.Ordinal) ? new CharacterAnimationVisual(entity) : null };
	}
	private WorldLabel Label(float size)
	{
		WorldLabel label=new(210,25,canvas); label.SetFontSize(size); label.SetColor(Cream); return label;
	}
	private void ClearPlayers()
	{
		foreach (Actor a in actors.Values) { a.Label.Destroy(); a.Entity.Destroy(); }
		actors.Clear(); PlayerCount=0; ServerTick=0;
		Health=MaxHealth=Experience=Logs=Ore=Coins=0;
		QuestComplete=false; CurrentAction="";
		AnimationPose="Idle";AnimationState=AnimationTransitions=AnimationHitCount=AnimationClipCount=AnimationModelId=0;
		AnimationClip=-1;AnimationTime=-1;AnimationSpeed=AnimationFacing=0;
		inventory.Clear(); EquippedWeapon=""; InventorySlotsUsed=PendingCoins=0;
		ClearGroundItems(); CloseContext(); SelectedItem="";
	}

	private void BuildHud()
	{
		canvas=Ui.CreateCanvas();
		topPanel=Panel(new(0,0),16,16,350,130);
		titleText=TextElement(new(0,0),32,27,320,32,"OATHMERE",27,Gold);
		subtitleText=TextElement(new(0,0),32,62,310,24,"Willowmere / The village by the mere",16,Cream);
		statusText=TextElement(new(0,0),32,94,310,42,Status,15,Cream);
		statsPanel=Panel(new(1,0),-276,16,260,292);
		journalText=TextElement(new(1,0),-258,30,224,25,"TRAVELLER'S JOURNAL",18,Gold);
		healthText=TextElement(new(1,0),-258,66,224,62,"Waiting for server...",16,Cream);
		inventoryText=TextElement(new(1,0),-258,137,224,64,"SATCHEL\nLogs  --    Ore  --",17,Cream);
		questText=TextElement(new(1,0),-258,213,224,82,"FIRST STEPS\nMeet Guide Elowen.",15,Gold);
		bottomPanel=Panel(new(0,1),16,-146,710,130);
		messageText=TextElement(new(0,1),32,-133,675,45,"",16,Cream);
		hoverText=TextElement(new(0,1),32,-85,675,22,"Click the ground to walk. Trees: logs. Rocks: ore. Slime: combat.",15,Gold);
		nameBox=hudWidgets.Own(Ui.CreateTextBox(canvas)); Place(nameBox,new(0,1),32,-52,180,29);Ui.SetTextBoxText(nameBox,"Traveller");Ui.SetMaxLength(nameBox,32);Ui.SetFontSize(nameBox,15);
		reconnectButton=Button("Reconnect",new(0,1),224,-52,138,29);
		disconnectButton=Button("Disconnect",new(0,1),374,-52,138,29);
		stopButton=Button("Stop action",new(0,1),524,-52,184,29);
		LayoutHud(HudWidth,HudHeight);
	}
	private void LayoutHud(int width,int height)
	{
		if(InventoryUiLogic.CloseContextOnResize(ContextOpen,new(HudWidth,HudHeight),new(width,height)))
		{
			CloseContext();contextClosedForResize=true;
			if(itemHudReady) {tooltipPanel.SetActive(false);tooltipText.SetActive(false);}
		}
		HudWidth=width; HudHeight=height;
		VillageHudLayout layout=VillageHudLayout.Calculate(width,height);
		CompactHud=layout.Compact;
		void Rect(Entity entity,Vector4 rect) => Place(entity,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);
		void Inside(Entity entity,Vector4 panel,float x,float y,float h,float size)
		{
			Rect(entity,new(panel.X+x,panel.Y+y,panel.Z-2*x,h)); Ui.SetFontSize(entity,size);
		}
		Rect(topPanel,layout.Top); Rect(statsPanel,layout.Stats); Rect(bottomPanel,layout.Bottom);
		Inside(titleText,layout.Top,12,CompactHud ? 8 : 10,32,CompactHud ? 20 : 27);
		subtitleText.SetActive(!CompactHud);
		Inside(subtitleText,layout.Top,12,46,24,15);
		Inside(statusText,layout.Top,12,CompactHud ? 37 : 78,42,CompactHud ? 12 : 15);
		Inside(journalText,layout.Stats,12,10,22,CompactHud ? 13 : 16);
		Inside(healthText,layout.Stats,12,CompactHud ? 36 : 44,42,CompactHud ? 12 : 15);
		Inside(inventoryText,layout.Stats,12,CompactHud ? 81 : 99,CompactHud ? 38 : 62,CompactHud ? 12 : 15);
		Inside(questText,layout.Stats,12,CompactHud ? 127 : 168,CompactHud ? 58 : 76,CompactHud ? 11 : 14);
		Inside(messageText,layout.Bottom,12,10,CompactHud ? 36 : 46,CompactHud ? 12 : 14);
		hoverText.SetActive(!CompactHud);
		Inside(hoverText,layout.Bottom,12,58,32,13);
		Rect(nameBox,layout.Name); Rect(reconnectButton,layout.Reconnect); Rect(disconnectButton,layout.Disconnect); Rect(stopButton,layout.Stop);
		foreach (Entity button in new[] { nameBox,reconnectButton,disconnectButton,stopButton }) Ui.SetFontSize(button,CompactHud ? 12 : 14);
		ReconnectPoint=new(layout.Reconnect.X+layout.Reconnect.Z/2,layout.Reconnect.Y+layout.Reconnect.W/2);
		DisconnectPoint=new(layout.Disconnect.X+layout.Disconnect.Z/2,layout.Disconnect.Y+layout.Disconnect.W/2);
		ReconnectX=ReconnectPoint.X; ReconnectY=ReconnectPoint.Y;
		DisconnectX=DisconnectPoint.X; DisconnectY=DisconnectPoint.Y;
		NameX=layout.Name.X+layout.Name.Z/2; NameY=layout.Name.Y+layout.Name.W/2;
		LayoutItemHud();
	}
	private Entity Button(string label,Vector2 anchor,float x,float y,float w,float h)
	{
		Entity e=hudWidgets.Own(Ui.CreateButton(canvas));Place(e,anchor,x,y,w,h);Ui.SetButtonLabel(e,label);Ui.SetFontSize(e,15);return e;
	}
	private Entity Panel(Vector2 anchor,float x,float y,float w,float h)
	{
		Entity e=hudWidgets.Own(Ui.CreateImage(canvas));Place(e,anchor,x,y,w,h);Ui.SetImageColor(e,Ink);Ui.SetImageCornerRadius(e,0);return e;
	}
	private Entity TextElement(Vector2 anchor,float x,float y,float w,float h,string text,float size,Vector4 color)
	{
		Entity e=hudWidgets.Own(Ui.CreateText(canvas,text));Place(e,anchor,x,y,w,h);Ui.SetFontSize(e,size);Ui.SetTextColor(e,color);Ui.SetTextAlign(e,UiHAlign.Left,UiVAlign.Top);return e;
	}
	private static void Place(Entity e,Vector2 anchor,float x,float y,float w,float h)
	{
		Ui.SetAnchors(e,anchor,anchor);Ui.SetPivot(e,Vector2.Zero);Ui.SetRect(e,x,y,w,h);
	}
	private bool PointerOnHud() => ContextOpen || Ui.Contains(topPanel,Input.MousePosition) || Ui.Contains(statsPanel,Input.MousePosition) || Ui.Contains(bottomPanel,Input.MousePosition);
	private void UpdateHud()
	{
		Ui.SetText(statusText,Status+(Connected ? $"\n{PlayerCount} traveller(s) nearby" : ""));
		Ui.SetText(healthText,Connected ? $"{(CompactHud ? "HP" : "HEALTH")}  {Health} / {MaxHealth}\n{CurrentAction.ToUpperInvariant()}  /  XP {Experience}" : "Server world\nReconnect to begin.");
		Ui.SetText(inventoryText,$"BACKPACK  {InventorySlotsUsed}/28  Coins {Coins}");
		Ui.SetText(questText,QuestComplete ? "Elowen's errand: complete" : "Elowen: bring 5 willow logs");
		Feedback=commandNotice.TextFor(saveWarning.Length > 0 ? saveWarning : LastMessage);
		Ui.SetText(messageText,Feedback);
		Ui.SetText(hoverText,hoverName.Length > 0 ? hoverName+"  /  LEFT CLICK" : "Click: walk / interact   MMB / arrows: orbit\nWheel: zoom   Home: reset camera");
	}
	private static int Integer(JsonElement e,string name) => e.GetProperty(name).GetInt32();
	private static string Text(JsonElement e,string name) => e.GetProperty(name).GetString() ?? "";
	private static float Number(JsonElement e,string name)
	{
		float value=e.GetProperty(name).GetSingle();
		if (!float.IsFinite(value)) throw new JsonException("Nonfinite coordinate.");
		return value;
	}
	private static Vector3 Position(JsonElement e) => new(Number(e,"x"),0,Number(e,"z"));
	private static string Quote(string value) => "\""+JsonEncodedText.Encode(value).ToString()+"\"";

	public override void OnDetach()
	{
		connection?.Dispose(); connection=null;
		ClearPlayers();
		foreach (Resource r in resources) { r.Label.Destroy(); DestroyOwned(r.Entity); }
		resources.Clear();
		if (guide != null) { guide.Label.Destroy(); DestroyOwned(guide.Entity); guide=null!; }
		if (slime != null) { slime.Label.Destroy(); DestroyOwned(slime.Entity); slime=null!; }
		DestroyOwned(marker); marker=default;
		// UI parenting controls layout; every widget must be destroyed explicitly.
		hudWidgets.DestroyAll(DestroyOwned);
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
