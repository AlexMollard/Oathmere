#include "World.hpp"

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
		definition["resources"][0]["x"] = .5; definition["resources"][0]["z"] = 1.5; definition["resources"][0]["capacity"] = 100;
		definition["guide"]["x"] = .5; definition["guide"]["z"] = 1.5;
		definition["slime"]["x"] = 1.5; definition["slime"]["z"] = .5;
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
	const auto kDirectory = std::filesystem::temp_directory_path() / "oathmere-inventory-tests";
	Json ReadSave() { std::ifstream input(kDirectory / "world.json"); return Json::parse(input); }
	void WriteSave(const Json& saved) { std::ofstream output(kDirectory / "world.json"); output << saved.dump(); }
	Json Fixture(World& world, int logs, int coins = 0)
	{
		world.Save(kDirectory);
		auto saved = ReadSave();
		auto& profile = saved["profiles"][0];
		profile["inventory"] = {{"log", logs}, {"coin", coins}, {"bronze_axe", 1}, {"bronze_pickaxe", 1}, {"bronze_sword", 1}};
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
			if (player["id"] != world.Snapshot(2)["you"]) { Check(!player.contains("inventory") && !player.contains("equipment") && !player.contains("pendingCoins") && !player.contains("slotsUsed"), "equipment and progression stay recipient-private"); }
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
		Check(Send(world, {{"type", "attack"}, {"seq", 3}, {"target", 201}}).accepted, "unarmed attack allowed"); Tick(world);
		Check(world.Snapshot(1)["enemies"][0]["hp"] == 28, "unarmed damage is two");
		Check(Send(world, {{"type", "equip"}, {"seq", 4}, {"item", "bronze_sword"}}).accepted, "sword equips for combat"); Tick(world, 20);
		Check(world.Snapshot(1)["enemies"][0]["hp"] == 22, "sword damage comes from server item catalog");
		auto unsupported = Send(world, {{"type", "use"}, {"seq", 5}, {"item", "bronze_sword"}, {"target", 101}});
		Check(!unsupported.accepted && !unsupported.violation, "unsupported use is ordinary feedback");
	}
	void FullBagRewardsAndRefusedPickup()
	{
		auto initial = Make(); const auto welcome = Hello(initial); auto saved = Fixture(initial, 26);
		saved["profiles"][0]["inventory"]["bronze_sword"] = 0; saved["profiles"][0]["equipment"] = {{"weapon", "bronze_sword"}};
		saved["enemy"]["hp"] = 6; WriteSave(saved);
		auto world = Make(); world.Load(kDirectory); Hello(world, 1, welcome["resume"]); Hello(world, 2);
		Check(Send(world, {{"type", "drop"}, {"seq", 1}, {"item", "bronze_axe"}, {"count", 1}}, 2).accepted, "other player drops an item");
		const auto ground = world.Snapshot(1)["groundItems"][0];
		auto pickup = Send(world, {{"type", "pickup"}, {"seq", 1}, {"target", ground["id"]}});
		Check(!pickup.accepted && !pickup.violation && world.Snapshot(1)["groundItems"][0] == ground && Count(world, "bronze_axe") == 1, "full backpack refuses pickup without loss");
		Check(Send(world, {{"type", "attack"}, {"seq", 2}, {"target", 201}}).accepted, "full bag can still fight"); Tick(world);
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
		Check(Count(world, "log") == 1, "equipped tool gathers without needing backpack copy");
		auto saved = Fixture(initial, 1000); saved["profiles"][0]["starterGranted"] = true; WriteSave(saved);
		auto bounded = Make(); bounded.Load(kDirectory); Hello(bounded, 1, welcome["resume"]);
		for (int sequence = 1; sequence <= 256; ++sequence)
		{
			Check(Send(bounded, {{"type", "drop"}, {"seq", sequence}, {"item", "log"}, {"count", 1}}).accepted, "bounded ground record can be created");
			if (sequence % 30 == 0) { Tick(bounded, 20); }
		}
		const auto count = Count(bounded, "log");
		auto tooMany = Send(bounded, {{"type", "drop"}, {"seq", 257}, {"item", "log"}, {"count", 1}});
		Check(!tooMany.accepted && !tooMany.violation && Count(bounded, "log") == count && bounded.Snapshot(1)["groundItems"].size() == 256, "ground cap rejects extra drop atomically");
		auto forged = Send(bounded, {{"type", "drop"}, {"seq", 258}, {"item", "log"}, {"count", -1}});
		Check(!forged.accepted && forged.violation, "negative drop count is malformed");
	}
	void PickupRangeAndStableGroundIds()
	{
		auto world = Make(); const auto welcome = Hello(world); Hello(world, 2);
		Check(Send(world, {{"type", "move"}, {"seq", 1}, {"x", 10.5}, {"z", .5}}).accepted, "drop owner walks away"); Tick(world, 70);
		Check(Send(world, {{"type", "drop"}, {"seq", 2}, {"item", "bronze_axe"}, {"count", 1}}).accepted, "distant owner drops tool");
		const auto ground = world.Snapshot(1)["groundItems"][0];
		Check(world.Snapshot(2, 2)["groundItems"].empty(), "distant drops are proximity filtered");
		Check(Send(world, {{"type", "pickup"}, {"seq", 1}, {"target", ground["id"]}}, 2).accepted, "distant pickup starts a path"); Tick(world);
		Check(Count(world, "bronze_axe", 2) == 1 && world.Snapshot(1)["groundItems"].size() == 1, "distant pickup cannot grant items before reaching range");
		Tick(world, 80);
		Check(Count(world, "bronze_axe", 2) == 2 && world.Snapshot(1)["groundItems"].empty(), "pickup grants only after authoritative movement");
		world.Save(kDirectory); auto restored = Make(); restored.Load(kDirectory); Hello(restored, 1, welcome["resume"]);
		Check(Send(restored, {{"type", "drop"}, {"seq", 1}, {"item", "bronze_pickaxe"}, {"count", 1}}).accepted, "drop after restart succeeds");
		Check(restored.Snapshot(1)["groundItems"][0]["id"].get<int>() > ground["id"].get<int>(), "consumed ground IDs never recycle across restart");
	}
	void ExperienceSaturatesWithinSavedRange()
	{
		auto initial = Make(); const auto welcome = Hello(initial); auto saved = Fixture(initial, 0);
		saved["profiles"][0]["xp"] = std::numeric_limits<int>::max() - 105; WriteSave(saved);
		auto world = Make(); world.Load(kDirectory); Hello(world, 1, welcome["resume"]);
		Check(Send(world, {{"type", "gather"}, {"seq", 1}, {"target", 1}}).accepted, "near-limit profile can gather"); Tick(world);
		Check(Self(world)["xp"] == std::numeric_limits<int>::max() - 100, "XP grant saturates at the persistence limit");
		world.Save(kDirectory); auto restored = Make(); restored.Load(kDirectory); Hello(restored, 1, welcome["resume"]);
		Check(Self(restored)["xp"] == std::numeric_limits<int>::max() - 100 && Count(restored, "log") == 1, "bounded XP and reward survive restart");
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
		ExperienceSaturatesWithinSavedRange();
		std::filesystem::remove_all(kDirectory);
		std::cout << "Oathmere item authority, capacity, migration, equipment and pickup races passed\n";
		return 0;
	}
	catch (const std::exception& error) { std::cerr << "FAIL: " << error.what() << '\n'; return 1; }
}
