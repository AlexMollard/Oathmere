using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

public enum VillagePacket { DiscardEarlyState, Welcome, State, JoinRejected, CommandRejected }

public sealed class VillageNotice
{
	private string message="";
	private float remaining;
	public void Show(string value) { message=value; remaining=4; }
	public void Tick(float deltaTime) { remaining=MathF.Max(0,remaining-deltaTime); }
	public void Clear() { message=""; remaining=0; }
	public string TextFor(string fallback) => remaining > 0 ? message : fallback;
}

// Reflection-free validation shared by the native and trimmed browser client.
public static class VillageProtocol
{
	// Drain a complete bounded SDK batch before the next transport poll can refill it.
	// ServerConnections bounds queued messages and transport events per poll at 64.
	public const int ReceiveBudgetPerPoll=64;
	public static float SnapshotAgeAfterPoll(float age,float elapsed,bool receivedSnapshot) =>
		receivedSnapshot ? 0 : age+elapsed;

	private static readonly UTF8Encoding Utf8 = new(false,true);

	public static VillagePacket Classify(JsonElement root,int localPlayer,bool joining)
	{
		try
		{
			// ENet channels are independently ordered: a state can precede reliable welcome.
			// Receive has already bounded bytes/depth/work; discard instead of buffering it.
			if (localPlayer == 0 && joining && Int(root,"v") == 1 && Text(root,"type",32) == "state") return VillagePacket.DiscardEarlyState;
			return Validate(root,localPlayer) switch
			{
				"welcome" => VillagePacket.Welcome,
				"state" => VillagePacket.State,
				"error" => localPlayer > 0 ? VillagePacket.CommandRejected : VillagePacket.JoinRejected,
				_ => throw new JsonException("Unknown server packet type.")
			};
		}
		catch (Exception e) when (e is InvalidOperationException or KeyNotFoundException or FormatException or OverflowException)
		{
			throw new JsonException("Malformed server packet.",e);
		}
	}

	public static bool TryNickname(string input,out string name,out string error)
	{
		name=input.Trim(); error="";
		if (name.Length == 0) error="Please enter a traveller name.";
		try
		{
			if (Utf8.GetByteCount(name) > 32) error="Nickname must fit in 32 UTF-8 bytes. Please use a shorter name.";
			foreach (char character in input) if (char.IsControl(character) || character is >= '\u2028' and <= '\u202e' or >= '\u2066' and <= '\u2069') error="Nickname cannot contain control or text-direction characters.";
		}
		catch (EncoderFallbackException) { error="Nickname contains an incomplete Unicode character. Please re-enter it."; }
		return error.Length == 0;
	}

	public static string Validate(JsonElement root,int localPlayer)
	{
		try { return ValidatePacket(root,localPlayer); }
		catch (Exception e) when (e is InvalidOperationException or KeyNotFoundException or FormatException or OverflowException)
		{
			throw new JsonException("Malformed server packet.",e);
		}
	}

	private static string ValidatePacket(JsonElement root,int localPlayer)
	{
		if (Int(root,"v") != 1) throw new JsonException("Unsupported protocol.");
		string type=Text(root,"type",32);
		if (type == "welcome")
		{
			if (localPlayer > 0) throw new JsonException("Unexpected duplicate welcome.");
			Positive(root,"player"); Text(root,"resume",256,true); Nonnegative(root,"tick"); Positive(root,"rate");
			return type;
		}
		if (type == "error") { Text(root,"message",2048); return type; }
		if (type != "state") throw new JsonException("Unknown server packet type.");
		if (localPlayer <= 0 || Int(root,"you") != localPlayer) throw new JsonException("Snapshot identity mismatch.");
		Nonnegative(root,"tick");
		LocalStoryRules.ValidateSnapshot(root);
		HashSet<int> players=new();
		JsonElement array=Array(root,"players",256);
		foreach (JsonElement player in array.EnumerateArray())
		{
			if(player.TryGetProperty("localStories",out _) || player.TryGetProperty("conversation",out _) || player.TryGetProperty("movement",out _) || player.TryGetProperty("bagSlots",out _) || player.TryGetProperty("skills",out _) || player.TryGetProperty("legacyXp",out _) || player.TryGetProperty("adventureStage",out _) || player.TryGetProperty("contractsCompleted",out _)) throw new JsonException("Progression must be private top-level fields.");
			int id=Positive(player,"id");
			if (!players.Add(id)) throw new JsonException("Duplicate player ID.");
			Text(player,"name",128,true); Coordinates(player); Health(player); Text(player,"action",64);
			if(player.TryGetProperty("appearance",out JsonElement appearance))AvatarRules.ReadStyle(appearance);
			if(player.TryGetProperty("equipment",out JsonElement visibleEquipment))AvatarRules.ReadEquipment(visibleEquipment);
			if (id == localPlayer)
			{
				Nonnegative(player,"xp"); HashSet<string> items=new();
				foreach (JsonElement item in Array(player,"inventory",InventoryUiLogic.ItemOrder.Length).EnumerateArray())
				{
					string name=Text(item,"item",32,true); Nonnegative(item,"count");
					if (!items.Add(name) || !InventoryUiLogic.IsKnown(name)) throw new JsonException("Invalid inventory item.");
				}
				if (player.TryGetProperty("inventorySlots",out _) && Int(player,"inventorySlots")!=28) throw new JsonException("Invalid backpack capacity.");
				if (player.TryGetProperty("slotsUsed",out _)) Nonnegative(player,"slotsUsed");
				if (player.TryGetProperty("pendingCoins",out _)) Nonnegative(player,"pendingCoins");
			}
			else if (player.TryGetProperty("inventory",out _) || player.TryGetProperty("xp",out _) || player.TryGetProperty("inventorySlots",out _) || player.TryGetProperty("slotsUsed",out _) || player.TryGetProperty("pendingCoins",out _)) throw new JsonException("Unexpected private player progression.");
		}
		if (!players.Contains(localPlayer)) throw new JsonException("Snapshot is missing the local player.");
		if(root.TryGetProperty("movement",out JsonElement movement))
		{
			ExactFields(movement,"runEnabled","energy","running");
			bool enabled=movement.GetProperty("runEnabled").GetBoolean(),running=movement.GetProperty("running").GetBoolean();
			int energy=Nonnegative(movement,"energy");
			if(energy>100 || running && (!enabled || energy==0)) throw new JsonException("Invalid movement energy/state.");
		}
		if(root.TryGetProperty("action",out JsonElement action))
		{
			ExactFields(action,"target","name","phase","progressTicks","totalTicks","remaining");if(Nonnegative(action,"remaining")>1000)throw new JsonException("Invalid work order.");
			Nonnegative(action,"target");Text(action,"name",128);
			string phase=Text(action,"phase",16);int progress=Nonnegative(action,"progressTicks"),total=Nonnegative(action,"totalTicks");
			if(phase is not ("idle" or "approaching" or "active") || total>100000 || progress>total || phase=="active" && total==0 || phase=="idle" && total!=0 || phase=="approaching" && progress!=0) throw new JsonException("Invalid authoritative action progress.");
		}
		if(root.TryGetProperty("bagSlots",out JsonElement bagSlots))
		{
			if(bagSlots.ValueKind!=JsonValueKind.Array || bagSlots.GetArrayLength()!=28) throw new JsonException("Invalid backpack placement.");
			foreach(JsonElement slot in bagSlots.EnumerateArray())
				if(slot.ValueKind!=JsonValueKind.String || (slot.GetString() is string item && item.Length>0 && !InventoryUiLogic.IsKnown(item))) throw new JsonException("Invalid backpack slot.");
		}
		bool hasSkills=root.TryGetProperty("skills",out JsonElement skills),hasLegacy=root.TryGetProperty("legacyXp",out _);
		if(hasSkills!=hasLegacy) throw new JsonException("Skill progression fields must be paired.");
		if(hasSkills)
		{
			int legacy=Nonnegative(root,"legacyXp");
			if(legacy>int.MaxValue-100) throw new JsonException("Invalid legacy XP.");
			foreach(JsonElement player in array.EnumerateArray()) if(Int(player,"id")==localPlayer && legacy>Int(player,"xp")) throw new JsonException("Legacy XP exceeds total XP.");
			if(skills.ValueKind!=JsonValueKind.Object) throw new JsonException("Invalid skills object.");
			HashSet<string> seen=new();
			foreach(JsonProperty skill in skills.EnumerateObject())
				if(System.Array.IndexOf(SkillUiLogic.Ids,skill.Name)<0 || !seen.Add(skill.Name) || !skill.Value.TryGetInt32(out int xp) || xp<0 || xp>SkillUiLogic.MaxXp) throw new JsonException("Invalid private skill XP.");
			if(seen.Count!=SkillUiLogic.Count) throw new JsonException("Missing private skill XP.");
		}
		if(root.TryGetProperty("fires",out _))
		{
			HashSet<int> burning=new();
			foreach(JsonElement fire in Array(root,"fires",256).EnumerateArray())
			{
				ExactFields(fire,"id","tier","x","z","seconds");int id=Positive(fire,"id");
				if(id is <900000 or >999999 || !burning.Add(id) || Int(fire,"tier") is <1 or >3 || Nonnegative(fire,"seconds")>3600)throw new JsonException("Invalid fire.");
				Coordinates(fire);
			}
		}
		HashSet<int> resources=new();
		foreach (JsonElement resource in Array(root,"resources",256).EnumerateArray())
		{
			if (!resources.Add(Positive(resource,"id"))) throw new JsonException("Duplicate resource ID.");
			resource.GetProperty("available").GetBoolean(); Nonnegative(resource,"remaining");
		}
		HashSet<int> enemies=new();
		foreach (JsonElement enemy in Array(root,"enemies",256).EnumerateArray())
		{
			if (!enemies.Add(Positive(enemy,"id"))) throw new JsonException("Duplicate enemy ID.");
			Coordinates(enemy); Health(enemy); enemy.GetProperty("alive").GetBoolean();
		}
		Text(root,"message",2048); root.GetProperty("questComplete").GetBoolean();
		if(root.TryGetProperty("adventureStage",out _) && Nonnegative(root,"adventureStage")>4) throw new JsonException("Invalid adventure stage.");
		if(root.TryGetProperty("contractsCompleted",out _) && Nonnegative(root,"contractsCompleted")>1000000) throw new JsonException("Invalid contract count.");
		if (root.TryGetProperty("groundItems",out _))
		{
			HashSet<int> ground=new();
			foreach(JsonElement item in Array(root,"groundItems",256).EnumerateArray())
			{
				int id=Positive(item,"id");
				if (id<1000000 || id>2147483646 || !ground.Add(id) || !InventoryUiLogic.IsKnown(Text(item,"item",32,true)) || Positive(item,"count")>1000000) throw new JsonException("Invalid ground item.");
				Coordinates(item);
			}
		}
		return type;
	}
	private static void ExactFields(JsonElement value,params string[] names)
	{
		if(value.ValueKind!=JsonValueKind.Object) throw new JsonException("Expected snapshot object.");
		HashSet<string> seen=new();foreach(JsonProperty property in value.EnumerateObject())
			if(System.Array.IndexOf(names,property.Name)<0 || !seen.Add(property.Name)) throw new JsonException("Unexpected or duplicate snapshot field.");
		if(seen.Count!=names.Length) throw new JsonException("Incomplete snapshot object.");
	}
	private static JsonElement Array(JsonElement e,string key,int maximum)
	{
		JsonElement value=e.GetProperty(key);
		if (value.GetArrayLength() > maximum) throw new JsonException("Snapshot array exceeds limit.");
		return value;
	}
	private static int Int(JsonElement e,string key) => e.GetProperty(key).GetInt32();
	private static int Positive(JsonElement e,string key)
	{
		int value=Int(e,key); if (value <= 0) throw new JsonException("Expected positive "+key+"."); return value;
	}
	private static int Nonnegative(JsonElement e,string key)
	{
		int value=Int(e,key); if (value < 0) throw new JsonException("Expected nonnegative "+key+"."); return value;
	}
	private static string Text(JsonElement e,string key,int maximum,bool required=false)
	{
		string? value=e.GetProperty(key).GetString();
		if (value == null || value.Length > maximum || (required && value.Length == 0)) throw new JsonException("Invalid "+key+".");
		return ItemIconText.Strip(value);
	}
	private static void Coordinates(JsonElement e)
	{
		if (!float.IsFinite(e.GetProperty("x").GetSingle()) || !float.IsFinite(e.GetProperty("z").GetSingle())) throw new JsonException("Nonfinite coordinate.");
	}
	private static void Health(JsonElement e)
	{
		int hp=Nonnegative(e,"hp"), max=Positive(e,"maxHp");
		if (hp > max) throw new JsonException("Health exceeds maximum.");
	}
}
