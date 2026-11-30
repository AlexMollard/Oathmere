#pragma once

namespace
{
	Json WardenState(World& world) { return world.Snapshot(1)["enemies"][1]; }
	World WardenFixture()
	{
		World initial(AdventureDefinition(), [] { return "warden-combat-first-token"; }); Hello(initial);
		auto saved = AdventureSave(initial);
		auto profile = saved["profiles"][0];
		profile["adventureStage"] = 2; profile["questComplete"] = true;
		profile["equipment"] = {{"weapon", "copper_sword"}};
		profile["inventory"] = Json::object(); profile["nextAction"] = 0;
		saved["profiles"][0] = profile;
		for (int index = 1; index <= 3; ++index)
		{
			auto other = profile; other["token"] = "warden-combat-token-" + std::to_string(index);
			other["id"] = 1000 + index;
			if (index == 2) { other["x"] = 2.3; }
			if (index == 3) { other["x"] = 2.300001; }
			saved["profiles"].push_back(std::move(other));
		}
		saved["nextPlayer"] = 1004;
		auto world = AdventureLoad(saved);
		for (int peer = 2; peer <= 4; ++peer) { Hello(world, peer, "warden-combat-token-" + std::to_string(peer - 1)); }
		return world;
	}
	void WardenCombatChecks()
	{
		auto world = WardenFixture();
		Check(WardenState(world).contains("attack"), "Warden exposes authoritative attack state before combat");
		Check(WardenState(world)["attack"]["phase"] == "idle", "new Warden starts neutral");
		Check(WardenState(world)["attack"]["lastStrikeTick"] == 0, "no strike event before normal hit");
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "Warden attack intent accepted");
		Advance(world, 1); Check(Self(world)["hp"] == 100 && WardenState(world)["melee"]["phase"] == "windup", "first Warden retaliation anticipates without early damage");
		Advance(world, 9); Check(Self(world)["hp"] == 88, "first Warden retaliation resolves after nine-tick windup");
		Check(WardenState(world)["attack"]["lastStrikeTick"] == world.TickCount(), "regular strike exposes server event tick");
		Advance(world, 20); Check(Self(world)["hp"] == 76, "second Warden retaliation remains regular strike");
		Advance(world, 10); Check(WardenState(world)["attack"]["phase"] == "idle", "slam does not start before third attack boundary");
		world.Tick();
		auto attack = WardenState(world)["attack"];
		Check(attack["phase"] == "windup" && attack["kind"] == "slam" && attack["sequence"] == 1, "third retaliation starts distinct slam sequence");
		Check(attack["lastStrikeTick"] == 30, "slam windup does not invent normal strike");
		Check(attack["impactTick"].get<std::uint64_t>() - attack["startTick"].get<std::uint64_t>() == 24 && attack["recoveryEndTick"].get<std::uint64_t>() - attack["impactTick"].get<std::uint64_t>() == 20, "windup and recovery use twenty Hz server clock");
		Check(Self(world)["hp"] == 76 && attack["x"] == .5 && attack["z"] == .5 && attack["radius"] == 1.8, "windup locks ground point without early damage");
		Check(Command(world, {{"type","stop"},{"seq",2}}), "stop attack during windup");
		Advance(world, 23); Check(Self(world)["hp"] == 76 && Self(world,2)["hp"] == 100, "damage never lands before impact tick");
		world.Tick();
		Check(Self(world)["hp"] == 58 && Self(world,2)["hp"] == 82 && Self(world,3)["hp"] == 82 && Self(world,4)["hp"] == 100, "slam hits all inside players including stopped and idle, includes boundary, excludes outside");
		Check(Self(world)["hit"] == Json{{"tick",65},{"damage",18}} && Self(world,2)["hit"] == Json{{"tick",65},{"damage",18}} && Self(world,3)["hit"] == Json{{"tick",65},{"damage",18}} && Self(world,4)["hit"] == Json{{"tick",0},{"damage",0}}, "slam publishes exact victim damage for attackers and idle bystanders only");
		Check(WardenState(world)["attack"]["phase"] == "recovery", "impact transitions to recovery");
		world.Disconnect(2); Hello(world,2,"warden-combat-token-1");
		Advance(world,19); Check(Self(world,2)["hp"] == 82 && WardenState(world)["attack"]["phase"] == "recovery", "reconnect cannot repeat impact and recovery lasts full duration");
		world.Tick(); Check(WardenState(world)["attack"]["phase"] == "idle" && WardenState(world)["attack"]["sequence"] == 1, "completed attack retains sequence in neutral state");

		world = WardenFixture();
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "start dodge encounter");
		Advance(world,41);
		const auto fixedAttack = WardenState(world)["attack"];
		Check(Command(world, {{"type","move"},{"seq",2},{"x",3.5},{"z",.5}}), "move away during windup");
		world.Disconnect(2);
		Advance(world,24);
		Check(Self(world)["hp"] == 76 && Self(world,3)["hp"] == 82, "moving out dodges while idle bystander takes impact");
		Check(WardenState(world)["attack"]["x"] == fixedAttack["x"] && WardenState(world)["attack"]["z"] == fixedAttack["z"], "moving target never drags marked ground");
		Hello(world,2,"warden-combat-token-1");
		Advance(world,21); Check(Self(world,2)["hp"] == 100, "disconnected player inside warning receives no deferred impact after reconnect");

		world = WardenFixture();
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "start reconnect before impact");
		Advance(world,41); world.Disconnect(2); Hello(world,2,"warden-combat-token-1");
		Advance(world,24); Check(Self(world,2)["hp"] == 82, "reconnected player still in marked area takes one impact");
		Advance(world,21); Check(Self(world,2)["hp"] == 82, "post-impact ticks never repeat area damage");
		auto persisted = AdventureSave(world);
		world = AdventureLoad(persisted);
		Check(WardenState(world)["attack"]["phase"] == "idle" && WardenState(world)["attack"]["sequence"] == 0 && world.Snapshot(1)["adventureStage"] == 2, "restart clears transient attack while preserving story");

		world = WardenFixture();
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "start uninterrupted encounter");
		Advance(world,64); Check(Self(world)["hp"] == 76, "active attacker receives no normal hit during windup");
		world.Tick(); Check(Self(world)["hp"] == 58, "active attacker takes exactly one slam hit");
		Advance(world,19); Check(Self(world)["hp"] == 58, "active attacker receives no normal hit during recovery");
		world.Tick(); Check(Self(world)["hp"] == 58 && WardenState(world)["melee"]["phase"] == "windup", "regular anticipation resumes exactly at recovery boundary");
		Advance(world,9); Check(Self(world)["hp"] == 46 && WardenState(world)["attack"]["lastStrikeTick"] == world.TickCount(), "regular retaliation resolves nine ticks after recovery boundary");

		world = WardenFixture();
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "start saved windup encounter");
		Advance(world,41); persisted = AdventureSave(world);
		world = AdventureLoad(persisted);
		const int savedHealth = Self(world)["hp"];
		Advance(world,25);
		Check(Self(world)["hp"] == savedHealth && WardenState(world)["attack"]["phase"] == "idle", "restart during windup never restores stale damage intent");

		world = WardenFixture();
		Advance(world,41);
		Check(WardenState(world)["attack"]["phase"] == "idle", "elapsed time without attacker never arms slam");
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "start delayed walking-clear encounter");
		Advance(world,41);
		Check(Command(world, {{"type","move"},{"seq",2},{"x",4.5},{"z",.5}}), "move out of fixed warning");
		Advance(world,24); Check(Self(world)["hp"] == 76 && WardenState(world)["attack"]["x"] == .5, "walking clear dodges without moving warning");

		world = WardenFixture();
		auto lethal = AdventureSave(world); lethal["warden"]["hp"] = 30;
		world = AdventureLoad(lethal); Hello(world,2,"warden-combat-token-1"); Hello(world,3,"warden-combat-token-2");
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "start lethal interruption encounter");
		Advance(world,41);
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}},2), "second player joins during windup");
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}},3), "third player joins during windup");
		AdvanceUntil(world,[&]{return WardenState(world)["hp"] == 0;},"Warden can be defeated during windup",24);
		Check(WardenState(world)["attack"]["phase"] == "idle", "death cancels pending slam immediately");
		const int health = Self(world)["hp"];
		Advance(world,25); Check(Self(world)["hp"] == health, "dead Warden never resolves stale impact");
		Advance(world,600); Check(WardenState(world)["hp"] == 80 && WardenState(world)["attack"]["phase"] == "idle", "respawn clears combat phase");
		Check(Command(world, {{"type","attack"},{"seq",2},{"target",202}}), "restart fight after respawn");
		Advance(world,1); Check(WardenState(world)["attack"]["phase"] == "idle", "respawn resets normal strike cadence");
		Advance(world,40); Check(WardenState(world)["attack"]["sequence"] == 2 && WardenState(world)["attack"]["phase"] == "windup", "next encounter slam advances sequence without reuse");
		std::filesystem::remove_all(kAdventurePath);
	}
}
