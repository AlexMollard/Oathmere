#include "World.hpp"
#include "NavigationChecks.hpp"

#include <cmath>
#include <fstream>
#include <iostream>
#include <stdexcept>

using namespace willowmere;

namespace
{
	void Check(bool condition, const char* message)
	{
		if (!condition) { throw std::runtime_error(message); }
	}
	Json Definition()
	{
		std::ifstream stream(WILLOWMERE_WORLD_FILE);
		return Json::parse(stream);
	}
	World MakeWorld()
	{
		return World(Definition(), [id = 0]() mutable { return "test-credential-" + std::to_string(++id); });
	}
	Json Hello(World& world, PeerId peer = 1, std::string resume = "")
	{
		auto reply = world.Handle(peer, Json{{"v", 1}, {"type", "hello"}, {"name", "Traveller"}, {"resume", resume}}.dump());
		Check(reply.accepted, "hello must succeed");
		return reply.packet;
	}
	bool Command(World& world, Json command, PeerId peer = 1)
	{
		command["v"] = 1;
		return world.Handle(peer, command.dump()).accepted;
	}
	void Advance(World& world, int count)
	{
		for (int i = 0; i < count; ++i) { world.Tick(); }
	}
	template<class Predicate>
	void AdvanceUntil(World& world, Predicate complete, const char* message, int maximumTicks = 1200)
	{
		for (int tick = 0; tick < maximumTicks && !complete(); ++tick) { world.Tick(); }
		Check(complete(), message);
	}
	Json Self(World& world, PeerId peer = 1) { return world.Snapshot(peer)["players"][0]; }
	bool At(World& world, Point destination, PeerId peer = 1)
	{
		const auto player = Self(world, peer);
		return std::hypot(player["x"].get<double>() - destination.x, player["z"].get<double>() - destination.z) < .01;
	}
	int Items(World& world, const std::string& item)
	{
		for (const auto& entry : Self(world)["inventory"]) { if (entry["item"] == item) { return entry["count"].get<int>(); } }
		return 0;
	}
	void AuthorityAndPath()
	{
		auto world = MakeWorld();
		Hello(world);
		const auto building = Definition()["buildings"][0];
		const double blockedX = building["minX"].get<double>() + .12;
		const double blockedZ = building["minZ"].get<double>() + .12;
		Check(!Command(world, {{"type", "inventory"}, {"seq", 1}, {"item", "coin"}, {"count", 9999}}), "items cannot be injected");
		Check(!Command(world, {{"type", "move"}, {"seq", 1}, {"x", blockedX}, {"z", blockedZ}}), "house destination rejected");
		Check(!Command(world, {{"type", "move"}, {"seq", 1}, {"x", 1e100}, {"z", 0}}), "out-of-bounds movement rejected");
		const Point destination{-18.5, -3.5};
		Check(Command(world, {{"type", "move"}, {"seq", 1}, {"x", destination.x}, {"z", destination.z}}), "valid move accepted");
		Point previous{Self(world)["x"], Self(world)["z"]};
		for (int i = 0; i < 1200 && !At(world, destination); ++i)
		{
			world.Tick();
			auto player = Self(world);
			Check(world.IsWalkable({player["x"], player["z"]}), "every movement step must avoid buildings");
			Point current{player["x"], player["z"]};
			Check(std::hypot(current.x - previous.x, current.z - previous.z) <= 2.6 / World::kRate + .000001, "movement speed is server bounded");
			previous = current;
		}
		Check(At(world, destination), "path reaches destination around house within bounded travel time");
		Check(!Command(world, {{"type", "move"}, {"seq", 1}, {"x", 2}, {"z", 2}}), "stale sequence rejected");
		Check(!world.Handle(1, "{bad}").accepted, "malformed JSON rejected");
		Check(!world.Handle(1, std::string(3000, 'x')).accepted, "oversized packet rejected");
		Check(!world.Handle(1, R"({"v":1,"type":"move","seq":2,"x":1e999,"z":0})").accepted, "nonfinite coordinate rejected");
		Check(!Command(world, {{"type", "attack"}, {"seq", 2}, {"target", 201}, {"damage", 10000}}), "forged damage rejected");
	}
	void GatherQuestAndPersistence()
	{
		auto world = MakeWorld();
		auto welcome = Hello(world);
		Check(!world.Handle(2, Json{{"v", 1}, {"type", "hello"}, {"name", "Other"}, {"resume", welcome["resume"]}}.dump()).accepted, "duplicate active credential rejected");
		Check(Command(world, {{"type", "gather"}, {"seq", 1}, {"target", 1}}), "gather intent accepted");
		world.Tick();
		Check(Items(world, "log") == 0, "remote gather cannot grant items");
		AdvanceUntil(world, [&] { return Items(world, "log") == 5; }, "bounded travel and gathering deplete the tree");
		Check(Items(world, "log") == 5, "resource grants only its capacity");
		Check(world.Snapshot(1)["resources"][0]["remaining"] == 0, "shared resource depleted");
		Check(Command(world, {{"type", "talk"}, {"seq", 2}, {"target", 101}}), "talk accepted");
		AdvanceUntil(world, [&] { return Items(world, "coin") == 5; }, "bounded return trip completes guide exchange");
		Check(Items(world, "coin") == 5 && Items(world, "log") == 0, "guide exchanges five logs for five coins");
		Check(Command(world, {{"type", "talk"}, {"seq", 3}, {"target", 101}}), "repeated talk accepted");
		Advance(world, 50);
		Check(Items(world, "coin") == 5, "quest reward is single-use");
		auto path = std::filesystem::temp_directory_path() / "willowmere-world-tests";
		std::filesystem::remove_all(path);
		world.Disconnect(1);
		Check(world.PlayerCount() == 0, "disconnect removes live player");
		const auto tick = world.TickCount();
		Advance(world, 300);
		Check(world.TickCount() == tick + 300, "empty world continues ticking");
		world.Save(path);
		auto restored = MakeWorld();
		restored.Load(path);
		Hello(restored, 1, welcome["resume"]);
		Check(Items(restored, "coin") == 5 && restored.Snapshot(1)["questComplete"] == true, "restart preserves profile and quest");
		Check(restored.TickCount() == world.TickCount(), "restart preserves world clock");
		Check(restored.Snapshot(1)["resources"][0]["available"] == true, "resource respawns without players");
		Hello(restored, 2);
		auto otherView = restored.Snapshot(2);
		for (const auto& player : otherView["players"])
		{
			if (player["id"] != otherView["you"]) { Check(!player.contains("inventory") && !player.contains("xp"), "other players' progress stays private"); }
		}
		std::filesystem::remove_all(path);
	}
	void CombatAndLimits()
	{
		auto world = MakeWorld();
		Hello(world);
		Check(Command(world, {{"type", "equip"}, {"seq", 1}, {"item", "bronze_sword"}}), "starter sword equips");
		Check(Command(world, {{"type", "attack"}, {"seq", 2}, {"target", 201}}), "attack accepted");
		world.Tick();
		Check(world.Snapshot(1)["enemies"][0]["hp"] == 30, "remote attack cannot damage");
		AdvanceUntil(world, [&] { return world.Snapshot(1)["enemies"][0]["hp"].get<int>() < 30; }, "bounded travel reaches enemy and applies first hit");
		auto before = world.Snapshot(1)["enemies"][0]["hp"].get<int>();
		world.Tick();
		Check(world.Snapshot(1)["enemies"][0]["hp"] == before, "combat has cooldown");
		AdvanceUntil(world, [&] { return Items(world, "coin") == 2; }, "bounded fight rewards a slime kill");
		Check(Items(world, "coin") == 2, "slime kill rewards once");
		Check(world.Snapshot(1)["enemies"][0]["alive"] == false, "slime dies");
		Advance(world, 300);
		Check(world.Snapshot(1)["enemies"][0]["alive"] == true, "slime respawns");
		unsigned accepted = 0;
		for (int seq = 3; seq < 200; ++seq) { accepted += Command(world, {{"type", "stop"}, {"seq", seq}}); }
		Check(accepted <= 40, "per-player rate is bounded");
		Advance(world, 20);
		Check(Command(world, {{"type", "stop"}, {"seq", 300}}), "rate limit refills without starvation");
	}
	void ReconnectCannotBypassCooldown()
	{
		auto world = MakeWorld();
		const auto welcome = Hello(world);
		Check(Command(world, {{"type", "gather"}, {"seq", 1}, {"target", 1}}), "initial gather accepted");
		AdvanceUntil(world, [&] { return Items(world, "log") > 0; }, "first gather reaches the canonical tree");
		Check(Items(world, "log") == 1, "first gather completed");
		world.Disconnect(1);
		Hello(world, 1, welcome["resume"]);
		Check(Command(world, {{"type", "gather"}, {"seq", 1}, {"target", 1}}), "reconnect can resume gathering");
		world.Tick();
		Check(Items(world, "log") == 1, "reconnect cannot bypass server action cooldown");
		Advance(world, 49);
		Check(Items(world, "log") == 1, "reconnect also waits the last tick of its fresh windup");
		world.Tick(); Check(Items(world, "log") == 2, "fresh harvest windup naturally completes after reconnect");
	}
	void DeathRespawnsAndPreservesBelongings()
	{
		auto world = MakeWorld();
		Hello(world);
		Check(Command(world, {{"type", "equip"}, {"seq", 1}, {"item", "bronze_sword"}}), "starter sword equips before repeated fights");
		bool died = false;
		int belongings = 0;
		for (int battle = 1; battle <= 10 && !died; ++battle)
		{
			belongings = Items(world, "coin");
			Check(Command(world, {{"type", "attack"}, {"seq", battle + 1}, {"target", 201}}), "repeated fight accepted after enemy respawn");
			for (int step = 0; step < 1200; ++step)
			{
				world.Tick();
				if (world.Snapshot(1)["message"].get<std::string>().find("You wake") != std::string::npos) { died = true; break; }
				if (!world.Snapshot(1)["enemies"][0]["alive"].get<bool>()) { Advance(world, 300); break; }
			}
		}
		Check(died && belongings > 0, "slime retaliation eventually defeats a player");
		const auto player = Self(world);
		const auto spawn = Definition()["spawn"];
		Check(player["hp"] == 100 && player["x"] == spawn["x"] && player["z"] == spawn["z"], "death respawns at canonical village arrival with full health");
		Check(Items(world, "coin") == belongings, "death preserves prototype belongings");
	}
	void PersistenceErrorsAreVisible()
	{
		auto world = MakeWorld();
		Hello(world);
		const auto path = std::filesystem::temp_directory_path() / "willowmere-persistence-errors";
		std::filesystem::remove_all(path);
		std::filesystem::create_directory(path);
		{ std::ofstream file(path / "blocked"); file << "file cannot be directory"; }
		bool failed = false;
		try { world.Save(path / "blocked"); } catch (const std::exception&) { failed = true; }
		Check(failed, "persistence write failures must be visible");
		world.Save(path);
		{ std::ofstream file(path / "world.json"); file << "{corrupt}"; }
		auto restored = MakeWorld();
		failed = false;
		try { restored.Load(path); } catch (const std::exception&) { failed = true; }
		Check(failed && restored.PlayerCount() == 0, "corrupt storage fails closed before accepting players");
		std::filesystem::remove_all(path);
	}
	void ProximityAndRestartedCooldown()
	{
		auto world = MakeWorld();
		const auto welcome = Hello(world);
		Hello(world, 2);
		Check(Command(world, {{"type", "move"}, {"seq", 1}, {"x", 35.5}, {"z", -35.5}}, 2), "distant player movement accepted");
		AdvanceUntil(world, [&] { return At(world, {35.5, -35.5}, 2); }, "distant player finishes bounded travel");
		Check(world.Snapshot(1, 5)["players"].size() == 1, "distant actors are excluded from proximity snapshots");
		Check(world.Snapshot(1, 5)["enemies"].empty(), "distant enemy excluded from proximity snapshot");
		Check(Command(world, {{"type", "gather"}, {"seq", 1}, {"target", 1}}), "gather before restart accepted");
		AdvanceUntil(world, [&] { return Items(world, "log") > 0; }, "gather before restart reaches the canonical tree");
		const auto path = std::filesystem::temp_directory_path() / "willowmere-restart-cooldown";
		std::filesystem::remove_all(path);
		world.Save(path);
		auto restored = MakeWorld();
		restored.Load(path);
		Hello(restored, 1, welcome["resume"]);
		Check(Command(restored, {{"type", "gather"}, {"seq", 1}, {"target", 1}}), "gather after restart accepted");
		restored.Tick();
		Check(Items(restored, "log") == 1, "restart cannot bypass profile cooldown");
		std::filesystem::remove_all(path);
	}
	void InvalidSavedIntegersFailClosed()
	{
		auto world = MakeWorld();
		Hello(world);
		const auto path = std::filesystem::temp_directory_path() / "willowmere-invalid-integers";
		std::filesystem::remove_all(path);
		world.Save(path);
		Json valid;
		{ std::ifstream input(path / "world.json"); input >> valid; }
		std::vector<Json> invalid;
		auto altered = valid; altered["tick"] = -1; invalid.push_back(altered);
		altered = valid; altered.erase("tick"); invalid.push_back(altered);
		altered = valid; altered["nextPlayer"] = 0; invalid.push_back(altered);
		altered = valid; altered["profiles"][0]["nextAction"] = -1; invalid.push_back(altered);
		altered = valid; altered["profiles"][0]["nextAction"] = std::numeric_limits<std::uint64_t>::max(); invalid.push_back(altered);
		altered = valid; altered["profiles"][0]["xp"] = 1.5; invalid.push_back(altered);
		altered = valid; altered["profiles"][0]["inventory"] = {{"coin", -1}}; invalid.push_back(altered);
		altered = valid; altered["resources"][0]["remaining"] = std::numeric_limits<std::uint64_t>::max(); invalid.push_back(altered);
		altered = valid; altered["enemies"][0]["readyAt"] = -1; invalid.push_back(altered);
		for (const auto& saved : invalid)
		{
			{ std::ofstream output(path / "world.json"); output << saved.dump(); }
			auto restored = MakeWorld();
			bool rejected = false;
			try { restored.Load(path); } catch (const std::exception&) { rejected = true; }
			Check(rejected && restored.TickCount() == 0, "invalid saved integer must fail before mutation");
		}
		std::filesystem::remove_all(path);
	}
	void OrdinaryRejectionsAreNotProtocolAbuse()
	{
		auto world = MakeWorld();
		Hello(world);
		const auto building = Definition()["buildings"][0];
		const double blockedX = building["minX"].get<double>() + .12;
		const double blockedZ = building["minZ"].get<double>() + .12;
		for (int sequence = 1; sequence <= 12; ++sequence)
		{
			const auto reply = world.Handle(1, Json{{"v", 1}, {"type", "move"}, {"seq", sequence}, {"x", blockedX}, {"z", blockedZ}}.dump());
			Check(!reply.accepted && !reply.violation, "blocked house is ordinary gameplay feedback");
		}
		const auto malformed = world.Handle(1, "{malformed}");
		Check(malformed.violation, "malformed commands count toward bounded abuse handling");
		Check(Command(world, {{"type", "stop"}, {"seq", 20}}), "ordinary rejected actions do not poison later commands");
	}
	Json PondDefinition()
	{
		auto definition = Definition();
		definition["buildings"] = Json::array();
		definition["scenery"] = Json::array();
		definition["water"] = Json::array({{{"id", 401}, {"name", "Willow Mere"}, {"minX", -7}, {"maxX", 3}, {"minZ", 12}, {"maxZ", 20}}});
		return definition;
	}
	void WaterAuthorityAndPaths()
	{
		World world(PondDefinition());
		Hello(world);
		Check(!world.IsWalkable({-7, 12}) && !world.IsWalkable({2.999, 19.999}), "pond includes its minimum and interior");
		Check(!world.IsWalkable({3, 15}) && !world.IsWalkable({-2, 20}), "actor clearance blocks positions on the maximum shoreline");
		Check(world.IsWalkable({3.25, 15}) && world.IsWalkable({-2, 20.25}), "banks beyond actor clearance remain walkable");
		Check(!Command(world, {{"type", "move"}, {"seq", 1}, {"x", -2.5}, {"z", 15.5}}), "water destination rejected by authority");
		Check(Command(world, {{"type", "move"}, {"seq", 1}, {"x", -2.5}, {"z", 21.5}}), "north-bank destination remains reachable");
		for (int tick = 0; tick < 1200 && !At(world, {-2.5, 21.5}); ++tick)
		{
			world.Tick();
			const auto player = Self(world);
			Check(world.IsWalkable({player["x"], player["z"]}), "route and interpolation never cross water");
		}
		Check(At(world, {-2.5, 21.5}), "path reaches bank around pond within bounded travel time");
	}
	void InvalidWaterFailsClosed()
	{
		std::vector<Json> invalid;
		auto value = PondDefinition(); value["water"] = Json::object(); invalid.push_back(value);
		value = PondDefinition(); value["water"][0]["maxX"] = -7; invalid.push_back(value);
		value = PondDefinition(); value["water"][0]["minX"] = value["bounds"]["minX"].get<double>() - 1; invalid.push_back(value);
		value = PondDefinition(); value["water"][0]["minX"] = -7.25; invalid.push_back(value);
		value = PondDefinition(); value["water"][0]["maxZ"] = "20"; invalid.push_back(value);
		value = PondDefinition(); value["water"][0]["name"] = ""; invalid.push_back(value);
		value = PondDefinition(); value["water"][0]["maxY"] = 25; invalid.push_back(value);
		value = PondDefinition(); value["water"].push_back(value["water"][0]); invalid.push_back(value);
		value = PondDefinition(); value["bounds"]["minX"] = -std::numeric_limits<double>::infinity(); invalid.push_back(value);
		for (const auto& definition : invalid)
		{
			bool failed = false;
			try { World world(definition); } catch (const std::exception&) { failed = true; }
			Check(failed, "invalid water/grid definition must fail closed");
		}
	}
	void SavedPositionRelocatesWithoutLosingProgress()
	{
		auto oldDefinition = PondDefinition(); oldDefinition.erase("water");
		World previous(oldDefinition);
		Check(previous.IsWalkable({-2.5, 15.5}), "migration fixture starts on formerly safe ground");
		const auto welcome = Hello(previous);
		const auto path = std::filesystem::temp_directory_path() / "oathmere-water-migration";
		std::filesystem::remove_all(path);
		previous.Save(path);
		Json saved;
		{ std::ifstream input(path / "world.json"); input >> saved; }
		auto& profile = saved["profiles"][0];
		profile["x"] = -2.5; profile["z"] = 15.5;
		profile["inventory"] = {{"log", 4}, {"ore", 2}, {"coin", 7}};
		profile.erase("bagSlots");
		profile["xp"] = 130; profile["questComplete"] = true; profile["adventureStage"] = 1; profile["nextAction"] = 20;
		{ std::ofstream output(path / "world.json"); output << saved.dump(); }
		World restored(PondDefinition());
		restored.Load(path);
		const auto resumed = Hello(restored, 1, welcome["resume"]);
		Check(resumed["player"] == welcome["player"] && resumed["resume"] == welcome["resume"], "water migration preserves anonymous identity");
		const auto player = Self(restored);
		const auto spawn = PondDefinition()["spawn"];
		Check(player["x"] == spawn["x"] && player["z"] == spawn["z"], "newly blocked saved position relocates to canonical spawn");
		Check(Items(restored, "log") == 4 && Items(restored, "ore") == 2 && Items(restored, "coin") == 7 && player["xp"] == 130 && restored.Snapshot(1)["questComplete"] == true, "relocation preserves belongings and progression");
		restored.Save(path);
		{ std::ifstream input(path / "world.json"); input >> saved; }
		Check(saved["profiles"][0]["nextAction"] == 20, "relocation preserves pending action cooldown");
		std::filesystem::remove_all(path);
	}
}

#include "AdventureChecks.hpp"
#include "ProgressionChecks.hpp"
#include "HandsChecks.hpp"
#include "WardenCombatChecks.hpp"
#include "MeleeChecks.hpp"
#include "SocialChecks.hpp"
#include "SkillChecks.hpp"
#include "RecipeCatalogChecks.hpp"
#include "HarvestWindupChecks.hpp"
#include "BackpackChecks.hpp"
#include "FeedbackChecks.hpp"
#include "InteriorChecks.hpp"
#include "ResourcePersistenceChecks.hpp"
#include "InhabitedChecks.hpp"
#include "HarvestTreeChecks.hpp"

int main()
{
	try
	{
		ProgressionChecks();
		HandsChecks();
		HarvestWindupChecks();
		RecipeConversationChecks();
		RecipePreflightChecks();
		MeleeChecks();
		RecipeCatalogChecks();
		FeedbackChecks();
		BackpackChecks();
		SkillChecks();
		AdventureChecks();
		WardenCombatChecks();
		SocialChecks();
		CooperativeWardenChecks();
		NavigationChecks();
		InteriorChecks();
		AdditiveResourcePersistenceChecks();
		InhabitedChecks();
		HarvestTreeChecks();
		AuthorityAndPath();
		WaterAuthorityAndPaths();
		InvalidWaterFailsClosed();
		SavedPositionRelocatesWithoutLosingProgress();
		GatherQuestAndPersistence();
		CombatAndLimits();
		ReconnectCannotBypassCooldown();
		DeathRespawnsAndPreservesBelongings();
		PersistenceErrorsAreVisible();
		ProximityAndRestartedCooldown();
		InvalidSavedIntegersFailClosed();
		OrdinaryRejectionsAreNotProtocolAbuse();
		std::cout << "Oathmere: authority, water paths, actions, privacy, bounds and restart tests passed\n";
		return 0;
	}
	catch (const std::exception& error)
	{
		std::cerr << "FAIL: " << error.what() << '\n';
		return 1;
	}
}
