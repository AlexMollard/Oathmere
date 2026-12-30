#include "World.hpp"

#include <cmath>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <limits>
#include <stdexcept>

using namespace willowmere;
namespace
{
	void Check(bool value, const char* message) { if (!value) { throw std::runtime_error(message); } }
	Json Definition()
	{
		std::ifstream file(WILLOWMERE_WORLD_FILE);
		auto definition = Json::parse(file);
		for (auto& rule : definition["gathering"]) { rule["ticks"] = 20; }
		const double spawnX = definition["spawn"]["x"], spawnZ = definition["spawn"]["z"];
		// Inventory unit fixtures keep interactions in reach of the canonical spawn;
		// travel and map collision coverage lives in the world/navigation suite.
		definition["resources"][0]["x"] = spawnX; definition["resources"][0]["z"] = spawnZ + 1; definition["resources"][0]["capacity"] = 100;
		definition["guide"]["x"] = spawnX - 1; definition["guide"]["z"] = spawnZ;
		definition["slime"]["x"] = spawnX + 1; definition["slime"]["z"] = spawnZ;
		return definition;
	}
	World Make() { return World(Definition(), [id = 0]() mutable { return "inventory-test-token-" + std::to_string(++id); }); }
	Reply Send(World& world, Json command, int peer = 1) { command["v"] = 1; return world.Handle(peer, command.dump()); }
	Json Hello(World& world, int peer = 1, std::string token = "")
	{
		auto reply = Send(world, {{"type", "hello"}, {"name", "Inventory"}, {"resume", token}}, peer);
		Check(reply.accepted, "hello succeeds"); return reply.packet;
	}
	Json Self(World& world, int peer = 1) { return world.Snapshot(peer)["players"][0]; }
	int Count(World& world, std::string item, int peer = 1)
	{
		for (const auto& value : Self(world, peer)["inventory"]) { if (value["item"] == item) { return value["count"]; } }
		return 0;
	}
	void Tick(World& world, int ticks = 1) { for (int i = 0; i < ticks; ++i) { world.Tick(); } }
	template<class Predicate>
	void TickUntil(World& world, Predicate complete, const char* message, int maximumTicks = 1200)
	{
		for (int tick = 0; tick < maximumTicks && !complete(); ++tick) { world.Tick(); }
		Check(complete(), message);
	}
	const auto kDirectory = std::filesystem::temp_directory_path() / "oathmere-inventory-tests";
	Json ReadSave() { std::ifstream input(kDirectory / "world.json"); return Json::parse(input); }
	void WriteSave(const Json& saved) { std::ofstream output(kDirectory / "world.json"); output << saved.dump(); }
	Json Fixture(World& world, int logs, int coins = 0)
	{
		world.Save(kDirectory);
		auto saved = ReadSave();
		auto& profile = saved["profiles"][0];
		profile["inventory"] = {{"log", logs}, {"coin", coins}, {"bronze_axe", 1}, {"bronze_pickaxe", 1}, {"bronze_sword", 1}};
		profile.erase("bagSlots");
		profile["starterGranted"] = true; profile["equipment"] = Json::object(); profile["pendingCoins"] = 0;
		WriteSave(saved); return saved;
	}
	void StarterEquipmentAndPrivacy()
	{
		auto world = Make(); const auto welcome = Hello(world);
		Check(Count(world, "bronze_axe") == 1 && Count(world, "bronze_pickaxe") == 1 && Count(world, "bronze_sword") == 1, "new profile receives one starter kit");
		Check(Self(world)["inventorySlots"] == 28 && Self(world)["slotsUsed"] == 3, "starter occupies three backpack slots");
		Check(Send(world, {{"type", "equip"}, {"seq", 1}, {"item", "bronze_sword"}}).accepted, "owned sword equips");
		Check(Count(world, "bronze_sword") == 0 && Self(world)["equipment"][0]["item"] == "bronze_sword" && Self(world)["slotsUsed"] == 2, "equipment is outside backpack");
		Check(Send(world, {{"type", "equip"}, {"seq", 2}, {"item", "bronze_axe"}}).accepted, "equipment swap succeeds");
		Check(Count(world, "bronze_sword") == 1 && Count(world, "bronze_axe") == 0, "swap returns old weapon exactly once");
		auto missing = Send(world, {{"type", "equip"}, {"seq", 3}, {"item", "bronze_axe"}});
		Check(!missing.accepted && !missing.violation, "missing equipment is ordinary feedback");
		auto forged = Send(world, {{"type", "equip"}, {"seq", 4}, {"item", "forged_sword"}});
		Check(!forged.accepted && forged.violation, "unknown catalog item is a protocol violation");
		Check(Send(world, {{"type", "unequip"}, {"seq", 5}, {"slot", "weapon"}}).accepted, "weapon unequips");
		Hello(world, 2);
		for (const auto& player : world.Snapshot(2)["players"])
		{
			if (player["id"] != world.Snapshot(2)["you"]) { Check(!player.contains("inventory") && player.contains("equipment") && !player.contains("pendingCoins") && !player.contains("slotsUsed"), "only visual equipment is public"); }
		}
		world.Disconnect(1); Hello(world, 1, welcome["resume"]);
		Check(Count(world, "bronze_sword") == 1, "reconnect cannot grant another starter kit");
	}
	void CapacityDropsRacesAndRestart()
	{
		auto initial = Make(); const auto welcome = Hello(initial);
		Fixture(initial, 25); auto world = Make(); world.Load(kDirectory); Hello(world, 1, welcome["resume"]);
		Check(Self(world)["slotsUsed"] == 28, "nonstackable logs consume one slot each");
		const auto xp = Self(world)["xp"];
		auto gather = Send(world, {{"type", "gather"}, {"seq", 1}, {"target", 1}}); Tick(world, 25);
		Check(Count(world, "log") == 25 && Self(world)["xp"] == xp && world.Snapshot(1)["resources"][0]["remaining"] == 100, "full inventory gathering gives no XP or depletion");
		Check(Send(world, {{"type", "drop"}, {"seq", 2}, {"item", "log"}, {"count", 2}}).accepted, "drop removes exact quantity atomically");
		const auto ground = world.Snapshot(1)["groundItems"][0];
		Check(Count(world, "log") == 23 && ground["count"] == 2 && ground["id"].get<int>() >= 1000000, "drop creates authoritative ground record");
		Check(!Send(world, {{"type", "drop"}, {"seq", 2}, {"item", "log"}, {"count", 2}}).accepted && Count(world, "log") == 23, "stale sequence cannot duplicate drop");
		Check(Send(world, {{"type", "pickup"}, {"seq", 3}, {"target", ground["id"]}}).accepted, "pickup intent is accepted"); Tick(world);
		Check(Count(world, "log") == 25 && world.Snapshot(1)["groundItems"].empty(), "pickup restores exact quantity");
		Check(Send(world, {{"type", "equip"}, {"seq", 4}, {"item", "bronze_sword"}}).accepted, "equip frees one backpack slot");
		Check(Send(world, {{"type", "gather"}, {"seq", 5}, {"target", 1}}).accepted, "gather fits one freed slot"); Tick(world, 25);
		Check(Count(world, "log") == 26 && Self(world)["slotsUsed"] == 28, "gather stops at backpack capacity");
		auto unequip = Send(world, {{"type", "unequip"}, {"seq", 6}, {"slot", "weapon"}});
		Check(!unequip.accepted && !unequip.violation && Self(world)["equipment"][0]["item"] == "bronze_sword", "failed unequip preserves weapon atomically");
		Check(Send(world, {{"type", "drop"}, {"seq", 7}, {"item", "log"}, {"count", 1}}).accepted, "second drop succeeds");
		const auto secondGround = world.Snapshot(1)["groundItems"][0];
		world.Save(kDirectory); auto restored = Make(); restored.Load(kDirectory); Hello(restored, 1, welcome["resume"]); Hello(restored, 2);
		Check(Self(restored)["equipment"][0]["item"] == "bronze_sword" && restored.Snapshot(1)["groundItems"][0] == secondGround, "restart preserves equipment and ground drops");
		const auto gatherDeadline = ReadSave()["profiles"][0]["nextAction"].get<std::uint64_t>();
		if (gatherDeadline > restored.TickCount()) { Tick(restored, static_cast<int>(gatherDeadline-restored.TickCount())); }
		Check(Send(restored, {{"type", "pickup"}, {"seq", 1}, {"target", secondGround["id"]}}).accepted, "first racing pickup starts");
		Check(Send(restored, {{"type", "pickup"}, {"seq", 1}, {"target", secondGround["id"]}}, 2).accepted, "second racing pickup starts"); Tick(restored);
		Check(Count(restored, "log") == 26 && Count(restored, "log", 2) == 0 && restored.Snapshot(1)["groundItems"].empty(), "only one racing player can acquire a ground record");
	}
	void LegacyMigrationAndInvalidSaves()
	{
		auto initial = Make(); auto welcome = Hello(initial); auto saved = Fixture(initial, 40, 99);
		auto& profile = saved["profiles"][0]; profile["inventory"] = {{"log", 40}, {"ore", 4}, {"coin", 99}};
		profile.erase("starterGranted"); profile.erase("equipment"); profile.erase("pendingCoins"); saved.erase("groundItems"); saved.erase("nextGround");
		WriteSave(saved); auto migrated = Make(); migrated.Load(kDirectory); Hello(migrated, 1, welcome["resume"]);
		Check(Count(migrated, "log") == 40 && Count(migrated, "ore") == 4 && Count(migrated, "coin") == 99 && Count(migrated, "bronze_axe") == 1, "legacy migration preserves overflow and adds starter kit once");
		migrated.Save(kDirectory); auto valid = ReadSave(); auto restarted = Make(); restarted.Load(kDirectory); Hello(restarted, 1, welcome["resume"]);
		Check(Count(restarted, "bronze_axe") == 1 && Count(restarted, "log") == 40, "persisted migration is idempotent");
		std::vector<Json> invalid;
		auto altered = valid; altered["profiles"][0]["starterGranted"] = "yes"; invalid.push_back(altered);
		altered = valid; altered["profiles"][0]["equipment"] = {{"weapon", "log"}}; invalid.push_back(altered);
		altered = valid; altered["profiles"][0].erase("starterGranted"); invalid.push_back(altered);
		altered = valid; altered["profiles"][0]["inventory"]["forged"] = 1; invalid.push_back(altered);
		altered = valid; altered["groundItems"] = Json::array({{{"id", 1000000}, {"item", "log"}, {"count", -1}, {"x", .5}, {"z", .5}}}); invalid.push_back(altered);
		for (const auto& value : invalid)
		{
			WriteSave(value); auto world = Make(); bool failed = false;
			try { world.Load(kDirectory); } catch (const std::exception&) { failed = true; }
			Check(failed && world.TickCount() == 0, "semantically invalid item save fails before mutating world");
		}
	}
	void ToolsCombatAndUse()
	{
		auto world = Make(); Hello(world);
		Check(Send(world, {{"type", "drop"}, {"seq", 1}, {"item", "bronze_axe"}, {"count", 1}}).accepted, "owned axe drops");
		auto rejected = Send(world, {{"type", "gather"}, {"seq", 2}, {"target", 1}});
		Check(!rejected.accepted && !rejected.violation, "gather requires correct owned tool");
		Check(Send(world, {{"type", "attack"}, {"seq", 3}, {"target", 201}}).accepted, "unarmed attack allowed"); Tick(world,10);
		Check(world.Snapshot(1)["enemies"][0]["hp"] == 28, "unarmed damage is two");
		Check(Send(world, {{"type", "equip"}, {"seq", 4}, {"item", "bronze_sword"}}).accepted, "sword equips for combat"); Tick(world, 32);
		Check(world.Snapshot(1)["enemies"][0]["hp"] == 22, "sword damage comes from server item catalog");
		auto unsupported = Send(world, {{"type", "use"}, {"seq", 5}, {"item", "bronze_sword"}, {"target", 101}});
		Check(!unsupported.accepted && !unsupported.violation, "unsupported use is ordinary feedback");
	}
	void FullBagRewardsAndRefusedPickup()
	{
		auto initial = Make(); const auto welcome = Hello(initial); auto saved = Fixture(initial, 26);
		saved["profiles"][0]["inventory"]["bronze_sword"] = 0; saved["profiles"][0]["equipment"] = {{"weapon", "bronze_sword"}};
		saved["enemies"][0]["hp"] = 6; WriteSave(saved);
		auto world = Make(); world.Load(kDirectory); Hello(world, 1, welcome["resume"]); Hello(world, 2);
		Check(Send(world, {{"type", "drop"}, {"seq", 1}, {"item", "bronze_axe"}, {"count", 1}}, 2).accepted, "other player drops an item");
		const auto ground = world.Snapshot(1)["groundItems"][0];
		auto pickup = Send(world, {{"type", "pickup"}, {"seq", 1}, {"target", ground["id"]}});
		Check(!pickup.accepted && !pickup.violation && world.Snapshot(1)["groundItems"][0] == ground && Count(world, "bronze_axe") == 1, "full backpack refuses pickup without loss");
		Check(Send(world, {{"type", "attack"}, {"seq", 2}, {"target", 201}}).accepted, "full bag can still fight"); Tick(world,10);
		Check(Self(world)["pendingCoins"] == 2 && Count(world, "coin") == 0 && Self(world)["slotsUsed"] == 28 && Self(world)["xp"] == 30, "full bag reward becomes persistent pending claim without exceeding capacity");
		world.Save(kDirectory); auto restored = Make(); restored.Load(kDirectory); Hello(restored, 1, welcome["resume"]);
		Check(Self(restored)["pendingCoins"] == 2, "pending reward survives restart");
		Check(Send(restored, {{"type", "drop"}, {"seq", 1}, {"item", "log"}, {"count", 1}}).accepted, "dropping frees reward capacity"); Tick(restored);
		Check(Count(restored, "coin") == 2 && Self(restored)["pendingCoins"] == 0 && Self(restored)["slotsUsed"] == 28, "pending coins claim exactly once when space opens");
		Tick(restored, 40); Check(Count(restored, "coin") == 2, "pending claim cannot repeat");
	}
	void UseLogsAndGroundBounds()
	{
		auto initial = Make(); const auto welcome = Hello(initial); Fixture(initial, 5);
		auto world = Make(); world.Load(kDirectory); Hello(world, 1, welcome["resume"]);
		Check(Send(world, {{"type", "use"}, {"seq", 1}, {"item", "log"}, {"target", 101}}).accepted, "logs can be used on the guide"); Tick(world);
		Check(Count(world, "log") == 0 && Count(world, "coin") == 5 && world.Snapshot(1)["questComplete"] == true, "use logs performs authoritative quest exchange");
		Check(Send(world, {{"type", "equip"}, {"seq", 2}, {"item", "bronze_axe"}}).accepted, "gather tool equips");
		Check(Send(world, {{"type", "gather"}, {"seq", 3}, {"target", 1}}).accepted, "equipped tool permits gathering"); Tick(world, 20);
		Check(Count(world, "log") == 0, "equipped tool still waits its first full work interval"); Tick(world);
		Check(Count(world, "log") == 1, "equipped tool gathers without needing backpack copy");
		auto saved = Fixture(initial, 1000); saved["profiles"][0]["starterGranted"] = true; WriteSave(saved);
		auto bounded = Make(); bounded.Load(kDirectory); Hello(bounded, 1, welcome["resume"]);
		for (int sequence = 1; sequence <= 256; ++sequence)
		{
			Check(Send(bounded, {{"type", "drop"}, {"seq", sequence}, {"item", "log"}, {"count", 1}}).accepted, "bounded ground record can be created");
			if (sequence % 30 == 0) { Tick(bounded, 20); }
		}
		const auto count = Count(bounded, "log");
		const auto oldest = bounded.Snapshot(1)["groundItems"][0]["id"].get<int>();
		auto extra = Send(bounded, {{"type", "drop"}, {"seq", 257}, {"item", "log"}, {"count", 1}});
		const auto full = bounded.Snapshot(1)["groundItems"];
		Check(extra.accepted && Count(bounded, "log") == count - 1 && full.size() == 256 && full[0]["id"] == oldest + 1 && full[255]["id"] == oldest + 256, "a full ground gives up its oldest pile for a new one");
		auto forged = Send(bounded, {{"type", "drop"}, {"seq", 258}, {"item", "log"}, {"count", -1}});
		Check(!forged.accepted && forged.violation, "negative drop count is malformed");
	}
	void PickupRangeAndStableGroundIds()
	{
		auto world = Make(); const auto welcome = Hello(world); Hello(world, 2);
		const auto spawn = Definition()["spawn"];
		// Village props can sit on any fixed bearing, so walk to the first open ground 10 m from spawn
		Point destination{};
		bool open = false;
		for (int bearing = 0; bearing < 16 && !open; ++bearing)
		{
			const double angle = bearing * 3.14159265358979 / 8;
			destination = {spawn["x"].get<double>() + 10 * std::cos(angle), spawn["z"].get<double>() + 10 * std::sin(angle)};
			open = world.IsWalkable(destination);
		}
		Check(open, "open ground lies 10 m from spawn");
		Check(Send(world, {{"type", "move"}, {"seq", 1}, {"x", destination.x}, {"z", destination.z}}).accepted, "drop owner walks away");
		TickUntil(world, [&]
		{
			const auto player = Self(world);
			return std::hypot(player["x"].get<double>() - destination.x, player["z"].get<double>() - destination.z) < .01;
		}, "drop owner reaches distant ground within bounded travel time");
		Check(Send(world, {{"type", "drop"}, {"seq", 2}, {"item", "bronze_axe"}, {"count", 1}}).accepted, "distant owner drops tool");
		const auto ground = world.Snapshot(1)["groundItems"][0];
		Check(world.Snapshot(2, 2)["groundItems"].empty(), "distant drops are proximity filtered");
		Check(Send(world, {{"type", "pickup"}, {"seq", 1}, {"target", ground["id"]}}, 2).accepted, "distant pickup starts a path"); Tick(world);
		Check(Count(world, "bronze_axe", 2) == 1 && world.Snapshot(1)["groundItems"].size() == 1, "distant pickup cannot grant items before reaching range");
		TickUntil(world, [&] { return Count(world, "bronze_axe", 2) == 2; }, "distant pickup finishes bounded authoritative travel");
		Check(Count(world, "bronze_axe", 2) == 2 && world.Snapshot(1)["groundItems"].empty(), "pickup grants only after authoritative movement");
		world.Save(kDirectory); auto restored = Make(); restored.Load(kDirectory); Hello(restored, 1, welcome["resume"]);
		Check(Send(restored, {{"type", "drop"}, {"seq", 1}, {"item", "bronze_pickaxe"}, {"count", 1}}).accepted, "drop after restart succeeds");
		Check(restored.Snapshot(1)["groundItems"][0]["id"].get<int>() > ground["id"].get<int>(), "consumed ground IDs never recycle across restart");
	}
	void BlockedProfilesAndGroundDropsRelocateWithoutLoss()
	{
		auto oldDefinition = Definition();
		oldDefinition["buildings"] = Json::array(); oldDefinition["water"] = Json::array(); oldDefinition["scenery"] = Json::array();
		World previous(oldDefinition, [] { return "relocation-inventory-token"; });
		const auto welcome = Hello(previous);
		auto saved = Fixture(previous, 4, 7);
		const auto currentDefinition = Definition();
		const auto building = currentDefinition["buildings"][0], water = currentDefinition["water"][0];
		const Point house{building["minX"].get<double>() + .12, building["minZ"].get<double>() + .12};
		const Point pond{(water["minX"].get<double>() + water["maxX"].get<double>()) * .5, (water["minZ"].get<double>() + water["maxZ"].get<double>()) * .5};
		Check(previous.IsWalkable(house) && previous.IsWalkable(pond), "relocation fixtures were safe before map obstacles were added");
		auto& profile = saved["profiles"][0];
		profile["x"] = house.x; profile["z"] = house.z; profile["hp"] = 76; profile["xp"] = 130;
		profile["inventory"]["ore"] = 2; profile["inventory"]["bronze_sword"] = 0;
		profile["equipment"] = {{"weapon", "bronze_sword"}}; profile["pendingCoins"] = 3;
		profile["questComplete"] = true; profile["adventureStage"] = 1; profile["nextAction"] = 20;
		saved["groundItems"] = Json::array({
			{{"id", 1000000}, {"item", "log"}, {"count", 3}, {"x", house.x}, {"z", house.z}},
			{{"id", 1000001}, {"item", "ore"}, {"count", 2}, {"x", pond.x}, {"z", pond.z}}
		});
		saved["nextGround"] = 1000002;
		WriteSave(saved);
		auto restored = Make();
		Check(!restored.IsWalkable(house) && !restored.IsWalkable(pond), "new map blocks both former ground positions");
		restored.Load(kDirectory);
		const auto resumed = Hello(restored, 1, welcome["resume"]);
		Check(resumed["player"] == welcome["player"] && resumed["resume"] == welcome["resume"], "relocation keeps profile identity and credential");
		const auto spawn = currentDefinition["spawn"], player = Self(restored);
		Check(player["x"] == spawn["x"] && player["z"] == spawn["z"], "blocked profile relocates to canonical spawn");
		Check(Count(restored, "log") == 4 && Count(restored, "ore") == 2 && Count(restored, "coin") == 7, "relocation preserves exact inventory quantities");
		Check(player["equipment"][0]["item"] == "bronze_sword" && player["pendingCoins"] == 3 && player["hp"] == 76 && player["xp"] == 130 && restored.Snapshot(1)["questComplete"] == true, "relocation preserves equipment, pending rewards, health and progression");
		const auto drops = restored.Snapshot(1)["groundItems"];
		Check(drops.size() == 2, "relocation retains every authoritative ground record");
		for (std::size_t index = 0; index < drops.size(); ++index)
		{
			const auto& drop = drops[index]; const auto& before = saved["groundItems"][index];
			Check(drop["id"] == before["id"] && drop["item"] == before["item"] && drop["count"] == before["count"], "relocation preserves ground IDs and exact item quantities");
			Check(drop["x"] == spawn["x"] && drop["z"] == spawn["z"], "blocked drop relocates to safe canonical spawn");
		}
		restored.Save(kDirectory);
		const auto resaved = ReadSave();
		auto oldProfile = saved["profiles"][0], newProfile = resaved["profiles"][0];
		oldProfile.erase("x"); oldProfile.erase("z"); newProfile.erase("x"); newProfile.erase("z");
		newProfile.erase("bagSlots");
		Check(oldProfile == newProfile, "position repair changes no other persisted profile fields or cooldowns");
		Check(resaved["nextGround"] == saved["nextGround"] && resaved["tick"] == saved["tick"] && resaved["resources"] == saved["resources"] && resaved["enemies"] == saved["enemies"], "relocation preserves world IDs, clock, resources and enemy state");
	}
	void ExperienceSaturatesWithinSavedRange()
	{
		auto appearanceWorld = Make(); Hello(appearanceWorld);
		Check(Self(appearanceWorld).contains("appearance"), "appearance defaults exist for every profile");
		auto initial = Make(); const auto welcome = Hello(initial); auto saved = Fixture(initial, 0);
		saved["profiles"][0]["xp"] = std::numeric_limits<int>::max() - 105; WriteSave(saved);
		auto world = Make(); world.Load(kDirectory); Hello(world, 1, welcome["resume"]);
		Check(Send(world, {{"type", "gather"}, {"seq", 1}, {"target", 1}}).accepted, "near-limit profile can gather"); Tick(world);
		Check(Self(world)["xp"] == std::numeric_limits<int>::max() - 105, "initial windup does not grant saturated XP early"); Tick(world,20);
		Check(Self(world)["xp"] == std::numeric_limits<int>::max() - 100, "XP grant saturates at the persistence limit");
		world.Save(kDirectory); auto restored = Make(); restored.Load(kDirectory); Hello(restored, 1, welcome["resume"]);
		Check(Self(restored)["xp"] == std::numeric_limits<int>::max() - 100 && Count(restored, "log") == 1, "bounded XP and reward survive restart");
	}
	void ModularAppearanceAndTrade()
	{
		auto initial = Make(); const auto welcome = Hello(initial);
		auto saved = Fixture(initial, 0, 38); saved["profiles"][0].erase("appearance"); WriteSave(saved);
		auto world = Make(); world.Load(kDirectory); Hello(world, 1, welcome["resume"]);
		Check(Self(world)["appearance"] == DefaultAppearance(), "old saves get bounded defaults");
		Json appearance{{"bodyType",1},{"hair",5},{"skin",3},{"hairColor",3},{"clothing",1},{"beard",true}};
		Check(Send(world, {{"type","appearance"},{"seq",1},{"appearance",appearance}}).accepted, "bounded appearance applies");
		int sequence = 2;
		for (const auto& invalid : {Json(6), Json(-1), Json(1.5), Json(true), Json("1"), Json(18446744073709551615ull)})
		{
			auto bad = appearance; bad["hair"] = invalid;
			Check(!Send(world, {{"type","appearance"},{"seq",sequence++},{"appearance",bad}}).accepted && Self(world)["appearance"] == appearance, "invalid appearance is atomic");
		}
		auto bad = appearance; bad["beard"] = 1;
		Check(!Send(world, {{"type","appearance"},{"seq",sequence++},{"appearance",bad}}).accepted, "beard is strictly boolean");
		bad = appearance; bad["unknown"] = 0;
		Check(!Send(world, {{"type","appearance"},{"seq",sequence++},{"appearance",bad}}).accepted, "appearance rejects extra fields");
		for (const auto* item : {"ranger_hood","ranger_body","ranger_legs","ranger_boots"})
		{
			const int purchase = sequence++;
			Check(Send(world, {{"type","trade"},{"seq",purchase},{"target",101},{"item",item}}).accepted, "earned coins buy stock");
			Check(!Send(world, {{"type","trade"},{"seq",purchase},{"target",101},{"item",item}}).accepted && Count(world,item) == 1, "purchase cannot replay");
			Check(Send(world, {{"type","equip"},{"seq",sequence++},{"item",item}}).accepted, "armor equips independently");
		}
		Check(Count(world,"coin") == 0 && Self(world)["equipment"].size() == 4 && Self(world)["xp"] == 0, "shop charges exact prices without XP");
		Check(!Send(world, {{"type","trade"},{"seq",sequence++},{"target",101},{"item","ranger_hood"}}).accepted, "no funds cannot buy");
		Hello(world,2); const auto remote = world.Snapshot(2)["players"][1];
		Check(remote["appearance"] == appearance && remote["equipment"].size() == 4 && !remote.contains("inventory") && !remote.contains("xp"), "remote visuals publish without private state");
		world.Save(kDirectory); auto restored = Make(); restored.Load(kDirectory); Hello(restored,1,welcome["resume"]);
		Check(Self(restored)["appearance"] == appearance && Self(restored)["equipment"].size() == 4, "modular state persists");
		Check(Send(restored, {{"type","attack"},{"seq",1},{"target",201}}).accepted, "armored combat starts"); Tick(restored,7);
		Check(Self(restored)["hp"] == 93, "a fourteen percent block turns eight damage into seven");
		Check(Send(restored, {{"type","unequip"},{"seq",2},{"equipment","head"},{"slot",10}}).accepted && Count(restored,"ranger_hood") == 1, "armor unequips into chosen slot");
		const auto bag = restored.Snapshot(1).at("bagSlots");
		Check(bag.at(10) == "ranger_hood", "unequip preserves exact destination hint");
		auto invalidSave = ReadSave(); invalidSave["profiles"][0]["appearance"]["skin"] = -1; WriteSave(invalidSave);
		auto invalidWorld = Make(); bool failed = false; try { invalidWorld.Load(kDirectory); } catch (const std::exception&) { failed = true; }
		Check(failed && invalidWorld.PlayerCount() == 0 && invalidWorld.TickCount() == 0, "invalid saved appearance rejects replacement atomically");
		// A legacy overflow bag must retain all ownership and coins when a purchase fails.
		saved = Fixture(initial,40,100); auto full = Make(); full.Load(kDirectory); Hello(full,1,welcome["resume"]);
		Check(!Send(full, {{"type","trade"},{"seq",1},{"target",101},{"item","ranger_body"}}).accepted && Count(full,"coin") == 100 && Count(full,"log") == 40 && Count(full,"ranger_body") == 0, "full overflow bag rejects without any charge or loss");
		auto distantDefinition = Definition();
		std::ifstream originalWorld(WILLOWMERE_WORLD_FILE); distantDefinition["guide"] = Json::parse(originalWorld)["guide"];
		World distant(distantDefinition); distant.Load(kDirectory); Hello(distant,1,welcome["resume"]);
		Check(!Send(distant, {{"type","trade"},{"seq",1},{"target",101},{"item","ranger_hood"}}).accepted && Count(distant,"coin") == 100, "trade requires actual NPC proximity");
		auto noShopDefinition = Definition(); noShopDefinition.erase("shop"); World noShop(noShopDefinition); noShop.Load(kDirectory); Hello(noShop,1,welcome["resume"]);
		const auto unavailable = Send(noShop, {{"type","trade"},{"seq",1},{"target",101},{"item","ranger_hood"}});
		Check(!unavailable.accepted && !unavailable.violation && Count(noShop,"coin") == 100, "old world without shop rejects normally");
		auto heavyDefinition = Definition();
		for (auto& item : heavyDefinition["items"]) { if (item["id"] == "ranger_hood") { item["block"] = 75; } }
		auto heavySave = saved; heavySave["profiles"][0]["equipment"] = {{"head","ranger_hood"}}; WriteSave(heavySave);
		World heavy(heavyDefinition); heavy.Load(kDirectory); Hello(heavy,1,welcome["resume"]);
		Check(Send(heavy, {{"type","attack"},{"seq",1},{"target",201}}).accepted, "high block fixture starts combat"); Tick(heavy,7);
		Check(Self(heavy)["hp"] == 98, "the largest block still lets a quarter through");
		// Bound a worst-density host snapshot: 128 fully equipped connected players,
		// JSON-escaped maximum names, and every permitted ground record in interest.
		auto crowdSave = saved; crowdSave["profiles"] = Json::array(); crowdSave["nextPlayer"] = 1128;
		auto profile = saved["profiles"][0]; profile["name"] = std::string(32, '"');
		profile["equipment"] = {{"weapon","bronze_sword"},{"head","ranger_hood"},{"body","ranger_body"},{"legs","ranger_legs"},{"feet","ranger_boots"},{"hands","ranger_gloves"},{"offhand","copper_shield"},{"trinket","copper_charm"}};
		for (int index = 0; index < 128; ++index)
		{
			profile["id"] = 1000 + index; profile["token"] = "crowd-profile-token-" + std::to_string(index); crowdSave["profiles"].push_back(profile);
		}
		crowdSave["groundItems"] = Json::array(); crowdSave["nextGround"] = 1000256;
		for (int index = 0; index < 256; ++index) { crowdSave["groundItems"].push_back({{"id",1000000+index},{"item","bronze_pickaxe"},{"count",1000000},{"x",profile["x"]},{"z",profile["z"]}}); }
		WriteSave(crowdSave); auto crowd = Make(); crowd.Load(kDirectory);
		for (int index = 0; index < 128; ++index) { Hello(crowd,index+1,"crowd-profile-token-" + std::to_string(index)); }
		const auto denseSnapshot = crowd.Snapshot(128); const auto snapshotBytes = denseSnapshot.dump().size();
		const int visible = static_cast<int>(denseSnapshot["players"].size());
		std::cout << "128 connected, " << visible << " visible armored snapshot with 256 drops: " << snapshotBytes << " bytes\n";
		Check(snapshotBytes < 65536 && visible >= 50 && denseSnapshot["groundItems"].size() == 256 && crowd.PlayerCount() == 128, "bounded interest fits 64 KiB while preserving sessions and ground records");
		Check(denseSnapshot["players"][0]["id"] == 1127 && denseSnapshot["you"] == 1127, "last high-ID recipient is always included first");
		for (int index = 1; index < visible; ++index) { Check(denseSnapshot["players"][index]["id"] == 999 + index, "equal-distance visibility uses stable player-ID ordering"); }
		Check(crowd.Snapshot(128) == denseSnapshot, "stationary interest ordering is deterministic");
		const double nearbyX = profile["x"].get<double>() + .5;
		Check(crowd.IsWalkable({nearbyX, profile["z"]}), "nearest interest fixture uses valid adjacent ground");
		for (int index = 0; index < 126; ++index) { crowdSave["profiles"][index]["x"] = nearbyX; }
		WriteSave(crowdSave); auto nearest = Make(); nearest.Load(kDirectory);
		for (int index = 127; index >= 0; --index) { Hello(nearest,index+1,"crowd-profile-token-" + std::to_string(index)); }
		const auto nearestSnapshot = nearest.Snapshot(128);
		Check(nearestSnapshot["players"][0]["id"] == 1127 && nearestSnapshot["players"][1]["id"] == 1126 && nearestSnapshot["players"][2]["id"] == 1000, "nearest actors outrank lower IDs, with stable tie breaks independent of join order");
		// Peer 128 already shows the crowd, so ask a peer with no interest history
		Check(nearest.Snapshot(127,.1)["players"].size() == 2, "interest radius filters before the presentation cap");
		// Exercise actual nonzero cycle JSON, large IDs/ticks and every bounded
		// resource/drop slot, rather than estimating from the shorter idle object.
		auto activeDefinition = Definition();
		activeDefinition["buildings"] = Json::array(); activeDefinition["water"] = Json::array(); activeDefinition["scenery"] = Json::array();
		activeDefinition.erase("stations");
		activeDefinition.erase("recipes");
		activeDefinition["resources"] = Json::array();
		const double spawnX = activeDefinition["spawn"]["x"], spawnZ = activeDefinition["spawn"]["z"];
		activeDefinition["warden"]["x"] = spawnX; activeDefinition["warden"]["z"] = spawnZ;
		for (int index = 0; index < 256; ++index)
		{
			activeDefinition["resources"].push_back({{"id",10000+index},{"kind","tree"},{"x",spawnX+(index%16-7.5)*2},{"z",spawnZ+(index/16-7.5)*2},{"capacity",100},{"respawnSeconds",30},{"collisionRadius",.1}});
		}
		activeDefinition["slime"]["hp"] = 1000;
		World templateWorld(activeDefinition,[] {return "active-crowd-initial-token";}); const auto activeWelcome=Hello(templateWorld); templateWorld.Save(kDirectory);
		auto activeSave=ReadSave(); activeSave["tick"]=2000000000;activeSave["profiles"]=Json::array();activeSave["nextPlayer"]=999999256;
		profile["x"]=spawnX;profile["z"]=spawnZ;profile["nextAction"]=0;profile["equipment"]["weapon"]="copper_sword";profile["questComplete"]=true;profile["adventureStage"]=2;
		for(int index=0;index<256;++index){profile["id"]=999999000+index;profile["token"]="active-crowd-profile-"+std::to_string(index);activeSave["profiles"].push_back(profile);}
		activeSave["groundItems"]=Json::array();activeSave["nextGround"]=1000256;
		for(int index=0;index<256;++index){activeSave["groundItems"].push_back({{"id",1000000+index},{"item","bronze_pickaxe"},{"count",1000000},{"x",spawnX},{"z",spawnZ}});}
		WriteSave(activeSave);World activeCrowd(activeDefinition);activeCrowd.Load(kDirectory);
		for(int index=0;index<256;++index){Hello(activeCrowd,index+1,"active-crowd-profile-"+std::to_string(index));}
		Check(Send(activeCrowd,{{"type","attack"},{"seq",1},{"target",202}},1).accepted,"arm real Warden slam for public hit metadata");
		Tick(activeCrowd,41);Check(Send(activeCrowd,{{"type","stop"},{"seq",2}},1).accepted,"stop before next player impact while slam remains committed");
		Tick(activeCrowd,24);Check(Self(activeCrowd,256)["hit"]==Json{{"tick",2000000065},{"damage",14}},"armored crowd receives real same-tick bystander hit");
		for(int index=0;index<256;++index){Check(Send(activeCrowd,{{"type","attack"},{"seq",10},{"target",201}},index+1).accepted,"crowded ordinary attack intent");}
		Check(Send(activeCrowd,{{"type","party_invite"},{"seq",11},{"target",999999254}},256).accepted,"crowded recipient invites highest-ID peer");
		const auto invite = activeCrowd.Snapshot(255)["partyInvites"][0]["id"];
		Check(Send(activeCrowd,{{"type","party_accept"},{"seq",11},{"invite",invite}},255).accepted,"crowded nearby party forms normally");
		Tick(activeCrowd);
		const auto activeSnapshot=activeCrowd.Snapshot(256);const auto activeBytes=activeSnapshot.dump().size();
		std::cout<<"256 connected active melee, large ticks/IDs, 256 resources and drops: "<<activeBytes<<" bytes / "<<activeSnapshot["players"].size()<<" visible\n";
		Check(activeSnapshot["players"][0]["melee"]["phase"]=="windup" && activeSnapshot["players"][0]["melee"]["sequence"]==2000000066,"crowded regression serializes real active cycle");
		Check(activeBytes<65536 && activeSnapshot["players"][0]["id"]==999999255 && activeSnapshot["resources"].size()==256 && activeSnapshot["groundItems"].size()==256 && activeCrowd.PlayerCount()==256,"active combat interest fits wire budget without losing self, simulation, resources or ground state");
		Check(activeSnapshot["players"][1]["id"] == 999999254 && activeSnapshot == activeCrowd.Snapshot(256), "exact-budget trimming preserves party priority and deterministic ordering");
		Tick(activeCrowd,9);
		const auto resolved=activeCrowd.Snapshot(1);
		std::cout<<"256 connected resolved melee + recent victim hits: "<<resolved.dump().size()<<" bytes / "<<resolved["players"].size()<<" visible\n";
		Check(resolved["players"][0]["melee"]["outcome"]=="hit" && resolved.dump().size()<65536 && resolved["enemies"][0]["hit"]==Json{{"tick",2000000075},{"damage",1000}},"resolved large-tick hit metadata and aggregate actual enemy damage remain within wire budget");
	}
}
int main()
{
	try
	{
		std::filesystem::remove_all(kDirectory);
		StarterEquipmentAndPrivacy(); CapacityDropsRacesAndRestart(); LegacyMigrationAndInvalidSaves(); ToolsCombatAndUse();
		FullBagRewardsAndRefusedPickup(); UseLogsAndGroundBounds();
		PickupRangeAndStableGroundIds();
		BlockedProfilesAndGroundDropsRelocateWithoutLoss();
		ExperienceSaturatesWithinSavedRange(); ModularAppearanceAndTrade();
		std::filesystem::remove_all(kDirectory);
		std::cout << "Oathmere item authority, capacity, migration, equipment and pickup races passed\n";
		return 0;
	}
	catch (const std::exception& error) { std::cerr << "FAIL: " << error.what() << '\n'; return 1; }
}
