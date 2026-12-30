#pragma once

namespace
{
	Json AdventureDefinition()
	{
		auto d = Definition();
		d["buildings"] = Json::array(); d["water"] = Json::array(); d["scenery"] = Json::array(); d["resources"] = Json::array();
		d["spawn"] = {{"x", .5}, {"z", .5}};
		d["guide"]["x"] = .5; d["guide"]["z"] = .5;
		d["slime"]["x"] = 8.5; d["slime"]["z"] = .5;
		d["warden"].update({{"id",202},{"x",.5},{"z",.5},{"hp",80},{"respawnSeconds",30}});
		d["enemies"] = Json::array();
		d["stations"] = Json::array();
		int id = 601;
		for (const auto* kind : {"furnace","anvil","baker","contract","hearth","tannery"}) { d["stations"].push_back({{"id",id++},{"kind",kind},{"x",.5},{"z",.5}}); }
		return d;
	}
	const auto kAdventurePath = std::filesystem::temp_directory_path() / "oathmere-adventure-tests";
	Json AdventureSave(World& world)
	{
		world.Save(kAdventurePath); std::ifstream stream(kAdventurePath / "world.json"); return Json::parse(stream);
	}
	World AdventureLoad(Json save)
	{
		// Economic fixtures deliberately edit aggregate inventory; let the optional
		// legacy placement migration derive their corresponding slots.
		for (auto& profile : save["profiles"]) { profile.erase("bagSlots"); }
		{ std::ofstream stream(kAdventurePath / "world.json"); stream << save.dump(); }
		World world(AdventureDefinition(), [] { return "adventure-new-token-000"; }); world.Load(kAdventurePath);
		Hello(world, 1, save["profiles"][0]["token"]); return world;
	}
	void AdventureChecks()
	{
		World initial(AdventureDefinition(), [] { return "adventure-test-token-000"; }); Hello(initial);
		Check(initial.Snapshot(1).value("adventureStage", -1) == 0, "new profile stage zero");
		auto save = AdventureSave(initial);
		save["profiles"][0]["inventory"] = {{"log",7},{"ore",4}};
		auto world = AdventureLoad(save);
		int seq = 0;
		auto send = [&](Json packet) { packet["seq"] = ++seq; return Command(world, packet); };
		auto station = [&](int target) { Check(send({{"type","interact"},{"target",target}}), "station accepted"); Advance(world, 65); };
		Check(!send({{"type","attack"},{"target",202}}), "Warden requires stage and weapon");
		Check(send({{"type","talk"},{"target",101}}), "repair quest accepted"); Advance(world, 25);
		Check(world.Snapshot(1)["adventureStage"] == 1 && Items(world,"coin") == 5 && Items(world,"log") == 2 && Self(world)["xp"] == 50, "legacy repair reward retained");
		Check(send({{"type","interact"},{"target",601}}), "smelt intent"); Advance(world, 30);
		Check(Items(world,"ore") == 4 && Items(world,"copper_bar") == 0, "smelt delay does not consume early");
		Check(send({{"type","stop"}}), "stop cancels"); Advance(world, 50);
		Check(Items(world,"ore") == 4, "stop cancels ingredients");
		station(601); station(601); station(602);
		Check(Items(world,"copper_sword") == 1 && Items(world,"ore") == 0 && Items(world,"log") == 0 && Self(world)["xp"] == 120, "recipes consume exact resources and grant XP");
		Check(send({{"type","talk"},{"target",101}}), "blade turn in"); Advance(world, 25);
		Check(world.Snapshot(1)["adventureStage"] == 2 && Items(world,"copper_sword") == 1, "Elowen verifies ownership without taking blade");
		Check(!send({{"type","attack"},{"target",202}}), "unequipped sword fails gate");
		Check(send({{"type","equip"},{"item","copper_sword"}}), "copper sword equips");
		station(603);
		Check(Items(world,"bread") == 1 && Items(world,"coin") == 3, "bread costs two coins");
		Check(!send({{"type","eat"},{"item","bread"}}) && Items(world,"bread") == 1, "full HP preserves food");
		station(603);
		Check(send({{"type","attack"},{"target",202}}), "warden attack accepted"); Advance(world, 10);
		Check(send({{"type","eat"},{"item","bread"}}), "single food intent queues during attack cooldown");
		Check(!send({{"type","eat"},{"item","bread"}}) && Items(world,"bread") == 2, "duplicate food clicks cannot queue extra");
		AdvanceUntil(world, [&] { return Items(world,"bread") == 1; }, "one queued food intent executes at boundary", 33);
		Check(Self(world)["action"] == "attack" && Items(world,"bread") == 1, "eating preserves combat action");
		Advance(world, 40);
		Check(send({{"type","eat"},{"item","bread"}}), "second prepared bread sustains longer authored combat cycle");
		AdvanceUntil(world, [&] { return world.Snapshot(1)["adventureStage"] == 3; }, "prepared copper-sword fighter defeats Warden", 320);
		Check(Items(world,"coin") == 16 && Items(world,"bread") == 0, "Warden retains fifteen-coin reward after two bread purchases");
		Check(send({{"type","talk"},{"target",101}}), "protector turn in"); Advance(world, 25);
		Check(world.Snapshot(1)["adventureStage"] == 4 && Items(world,"coin") == 36 && Self(world)["xp"] == 320, "story turn in reward exact");
		Check(send({{"type","talk"},{"target",101}}), "repeated turn in"); Advance(world, 25);
		Check(Items(world,"coin") == 36, "story rewards once");
		auto completed = AdventureSave(world);
		completed["profiles"][0]["inventory"]["log"] = 6; completed["profiles"][0]["inventory"]["ore"] = 4;
		world = AdventureLoad(completed); seq = 0; station(604);
		Check(world.Snapshot(1)["contractsCompleted"] == 1 && Items(world,"coin") == 46 && Self(world)["xp"] == 360, "contract exact rewards");
		Advance(world, 200); Check(world.Snapshot(1)["contractsCompleted"] == 1, "contract never repeats automatically");
		Check(!Command(world, {{"type","interact"},{"seq",seq},{"target",604}}), "replay rejected");
		auto persisted = AdventureSave(world); world = AdventureLoad(persisted);
		Check(world.Snapshot(1)["adventureStage"] == 4 && world.Snapshot(1)["contractsCompleted"] == 1, "new persistence continuity");
		Hello(world,2);
		for (const auto& actor : world.Snapshot(2)["players"]) { Check(!actor.contains("adventureStage") && !actor.contains("contractsCompleted"), "progression absent from public actors"); }
		persisted["profiles"][0].erase("adventureStage"); persisted["profiles"][0].erase("contractsCompleted"); persisted.erase("warden");
		auto legacy = AdventureLoad(persisted);
		Check(legacy.Snapshot(1)["adventureStage"] == 1 && legacy.Snapshot(1)["contractsCompleted"] == 0, "legacy completed profiles default to stage one");
		for (const auto& invalid : {Json(-1), Json(5), Json(1.5), Json(true)})
		{
			auto corrupt = persisted; corrupt["profiles"][0]["adventureStage"] = invalid;
			bool failed = false; try { AdventureLoad(corrupt); } catch (...) { failed = true; } Check(failed, "invalid saved stage rejected");
		}
		// All station exchanges validate a replacement before committing, including
		// legacy overfull bags and saturated coin + pending-reward storage.
		auto fixture = completed;
		fixture["profiles"][0]["inventory"] = {{"log",27},{"coin",4}};
		world = AdventureLoad(fixture); seq = 0; station(603);
		Check(Items(world,"coin") == 4 && Items(world,"bread") == 0, "full bag never spends purchase coins");
		fixture["profiles"][0]["inventory"] = {{"ore",2}};
		world = AdventureLoad(fixture); seq = 0;
		Check(!send({{"type","interact"},{"target",601}}), "missing secondary ingredient rejects before replacing intent");
		Check(Items(world,"ore") == 2 && Items(world,"copper_bar") == 0, "missing secondary ingredient rolls back first");
		const int maximum = std::numeric_limits<int>::max() - 100;
		fixture["profiles"][0]["inventory"] = {{"log",3},{"ore",2},{"coin",maximum}};
		fixture["profiles"][0]["pendingCoins"] = maximum;
		world = AdventureLoad(fixture); seq = 0; station(604);
		Check(Items(world,"log") == 3 && Items(world,"ore") == 2 && world.Snapshot(1)["contractsCompleted"] == 0, "coin and pending overflow preserves inputs and count");
		fixture["profiles"][0]["pendingCoins"] = 0;
		world = AdventureLoad(fixture); seq = 0; station(604);
		Check(Items(world,"log") == 0 && Self(world)["pendingCoins"] == 10 && world.Snapshot(1)["contractsCompleted"] == 1, "coin overflow uses pending reward");
		fixture["profiles"][0]["inventory"] = {{"ore",2},{"log",1}};
		world = AdventureLoad(fixture); seq = 0;
		Check(send({{"type","interact"},{"target",601}}), "begin cancellable smelt"); Advance(world, 22);
		Check(send({{"type","move"},{"x",2.5},{"z",.5}}), "movement replaces station intent"); Advance(world, 80);
		Check(Items(world,"ore") == 2 && Items(world,"log") == 1, "movement cancels delayed exchange");
		world = AdventureLoad(fixture); seq = 0;
		Check(send({{"type","interact"},{"target",601}}), "begin ingredients recheck"); Advance(world, 22);
		Check(send({{"type","drop"},{"item","log"},{"count",1}}), "drop ingredient during work"); Advance(world, 50);
		Check(Items(world,"ore") == 2 && Items(world,"copper_bar") == 0, "completion rechecks inputs");
		world = AdventureLoad(fixture); seq = 0;
		Check(send({{"type","interact"},{"target",601}}), "begin disconnect cancellation"); Advance(world, 22);
		world.Disconnect(1); Hello(world,1,fixture["profiles"][0]["token"]); Advance(world, 80);
		Check(Items(world,"ore") == 2, "disconnect cannot complete stale station work");
		fixture["profiles"][0]["adventureStage"] = 2;
		fixture["warden"] = {{"hp",80},{"readyAt",0},{"nextAttack",0}};
		fixture["profiles"][0]["inventory"] = Json::object();
		fixture["profiles"][0]["equipment"] = {{"weapon","copper_sword"}};
		fixture["profiles"][0]["nextAction"] = 0;
		world = AdventureLoad(fixture); seq = 0;
		Check(send({{"type","attack"},{"target",202}}), "begin gated attack");
		Check(send({{"type","unequip"},{"slot","weapon"}}), "unequip during attack"); Advance(world, 50);
		Check(world.Snapshot(1)["enemies"][1]["hp"] == 80 && Self(world)["action"] == "idle", "every attack tick rechecks weapon");
		fixture["profiles"][0]["hp"] = 1;
		world = AdventureLoad(fixture); seq = 0;
		Check(send({{"type","attack"},{"target",202}}), "begin low HP fight"); Advance(world, 10);
		Check(Self(world)["hp"] == 100 && Self(world)["action"] == "idle" && world.Snapshot(1)["adventureStage"] == 2 && Self(world)["equipment"][0]["item"] == "copper_sword", "death restores health keeps progression and equipment cancels attack");
		fixture["profiles"][0]["hp"] = 50;
		fixture["profiles"][0]["inventory"] = {{"bread",1}};
		for (const auto* cancel : {"stop","move","disconnect","drop"})
		{
			world = AdventureLoad(fixture); seq = 0;
			Check(send({{"type","attack"},{"target",202}}), "food cancellation fight"); Advance(world, 2);
			Check(send({{"type","eat"},{"item","bread"}}), "queue single food command");
			Check(!Command(world,{{"type","eat"},{"seq",seq},{"item","bread"}}), "accepted food sequence cannot replay");
			const int health = Self(world)["hp"];
			if (std::string(cancel) == "disconnect") { world.Disconnect(1); Hello(world,1,fixture["profiles"][0]["token"]); }
			else if (std::string(cancel) == "move") { Check(send({{"type","move"},{"x",2.5},{"z",.5}}), "move cancels queued food"); }
			else if (std::string(cancel) == "drop") { Check(send({{"type","drop"},{"item","bread"},{"count",1}}), "drop queued food"); }
			else { Check(send({{"type","stop"}}), "stop cancels queued food"); }
			Advance(world, 33);
			Check(Self(world)["hp"].get<int>() <= health, "cancelled or removed bread never heals");
			Check(Items(world,"bread") == (std::string(cancel) == "drop" ? 0 : 1), "cancelled bread never consumed");
		}
		fixture["profiles"][0]["hp"] = 100;
		fixture["profiles"][0]["inventory"] = Json::object();
		fixture["warden"] = {{"hp",10},{"readyAt",0},{"nextAttack",0}};
		auto second = fixture["profiles"][0]; second["token"] = "adventure-second-token"; second["id"] = 1001;
		fixture["profiles"].push_back(second); fixture["nextPlayer"] = 1002;
		world = AdventureLoad(fixture); seq = 0; Hello(world,2,"adventure-second-token");
		Check(send({{"type","attack"},{"target",202}}), "first final-hit contender");
		Check(Command(world,{{"type","attack"},{"seq",1},{"target",202}},2), "second final-hit contender");
		Advance(world, 10);
		Check(world.Snapshot(1)["adventureStage"] == 3 && world.Snapshot(2)["adventureStage"] == 2, "contender who lands no damage receives no Warden credit");
		Advance(world, 600); Check(world.Snapshot(1)["enemies"][1]["hp"] == 80, "Warden respawns after thirty seconds");
		std::filesystem::remove_all(kAdventurePath);
	}
}
