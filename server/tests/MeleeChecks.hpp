#pragma once

namespace
{
	void MeleeChecks()
	{
		auto world = WardenFixture();
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "melee intent accepted");
		world.Tick();
		Check(WardenState(world)["hp"] == 80 && Self(world)["hp"] == 100, "windups never apply immediate damage");
		const auto cycle = Self(world).at("melee");
		Check(cycle["phase"] == "windup" && cycle["target"] == 202 && cycle["sequence"] == world.TickCount(), "public melee identifies server cycle and exact target");
		Check(cycle["style"] == "sword" && WardenState(world)["melee"]["style"] == "body", "public melee exposes only latched animation family");
		Check(cycle["impactTick"].get<int>() - cycle["startTick"].get<int>() == 9 && cycle["recoveryEndTick"].get<int>() - cycle["startTick"].get<int>() == 32, "player cycle uses nine-tick windup and thirty-two-tick cadence");
		Check(WardenState(world)["melee"]["impactTick"] == cycle["impactTick"], "ordinary Warden uses nine-tick windup");
		Advance(world, 4);
		Check(Command(world, {{"type","attack"},{"seq",2},{"target",202}}), "same intent accepted during windup");
		Check(Self(world)["melee"] == cycle, "same intent never restarts cycle");
		Advance(world, 4);
		Check(WardenState(world)["hp"] == 80 && Self(world)["hp"] == 100, "no damage before impact deadline");
		world.Tick();
		Check(WardenState(world)["hp"] == 70 && Self(world)["hp"] == 88, "both impacts resolve at deadline");
		Check(Self(world)["melee"]["outcome"] == "hit" && Self(world)["melee"]["damage"] == 10 && Self(world)["melee"]["phase"] == "recovery", "resolved impact carries actual damage");
		Check(WardenState(world)["melee"]["target"] == Self(world)["id"] && WardenState(world)["melee"]["damage"] == 12, "enemy event identifies victim and actual damage");
		Check(Self(world)["hit"] == Json{{"tick",10},{"damage",12}} && WardenState(world)["hit"] == Json{{"tick",10},{"damage",10}}, "public victim hit records exact normal player and enemy impacts");
		const auto seen = world.Snapshot(2)["players"][1];
		Check(seen["melee"] == Self(world)["melee"] && !seen.contains("inventory") && !seen.contains("xp"), "remote combat is public without private progression");
		Advance(world, 22); Check(WardenState(world)["hp"] == 70 && Self(world)["melee"]["sequence"] == cycle["sequence"], "no attack repeats during recovery");
		world.Tick(); Check(Self(world)["melee"]["sequence"] == 33 && Self(world)["melee"]["phase"] == "windup", "held intent starts next distinct cycle at recovery end");
		Advance(world, 9); Check(WardenState(world)["hp"] == 60, "continued attack resolves exactly one next hit");
		for (const auto* interruption : {"stop","move","replacement","weapon","disconnect"})
		{
			world = WardenFixture();
			if (std::string(interruption) == "move")
			{
				auto edge = AdventureSave(world); edge["profiles"][0]["x"] = 2.0; world = AdventureLoad(edge);
			}
			Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "start cancellable melee"); Advance(world, 4);
			const auto original = Self(world)["melee"];
			if (std::string(interruption) == "move") { Check(Command(world,{{"type","move"},{"seq",2},{"x",4.5},{"z",.5}}), "move cancels melee"); }
			else if (std::string(interruption) == "replacement") { Check(Command(world,{{"type","talk"},{"seq",2},{"target",101}}), "replacement cancels melee"); }
			else if (std::string(interruption) == "weapon") { Check(Command(world,{{"type","unequip"},{"seq",2},{"slot","weapon"}}), "weapon can change during windup"); }
			else if (std::string(interruption) == "disconnect") { world.Disconnect(1); Hello(world,1,"warden-combat-first-token"); }
			else { Check(Command(world,{{"type","stop"},{"seq",2}}), "stop cancels melee"); }
			Advance(world, 8);
			const bool escaped = std::string(interruption) == "move" || std::string(interruption) == "disconnect";
			Check(WardenState(world)["hp"] == 80, "interruption cancels unresolved player impact");
			Check(Self(world)["hp"] == (escaped ? 100 : 88), "standing stop or retarget cannot evade committed enemy hit; moving clear or disconnect cancels contact");
			if (std::string(interruption) != "disconnect")
			{
				Check(Self(world)["melee"]["sequence"] == original["sequence"] && Self(world)["melee"]["outcome"] == "cancelled", "cancelled cycle remains visible without replay");
			}
		}
		world = WardenFixture(); Check(Command(world,{{"type","attack"},{"seq",1},{"target",202}}), "start reconnect cooldown test"); Advance(world,4);
		world.Disconnect(1); Hello(world,1,"warden-combat-first-token");
		Check(Command(world,{{"type","attack"},{"seq",1},{"target",202}}), "resume attack intent");
		Advance(world,28); Check(WardenState(world)["hp"] == 80 && Self(world)["melee"]["sequence"] == 0, "reconnect retains reserved recovery without stale windup");
		world.Tick(); Check(Self(world)["melee"]["sequence"] == 33, "fresh cycle after reconnect uses monotonic start tick");
		Advance(world,9); Check(WardenState(world)["hp"] == 70, "new cycle cannot replay disconnected hit");
		world = WardenFixture();
		Check(Command(world,{{"type","attack"},{"seq",1},{"target",202}}), "start stop/reclick cooldown test"); Advance(world,4);
		Check(Command(world,{{"type","stop"},{"seq",2}}), "cancel reserved cycle");
		Check(Command(world,{{"type","attack"},{"seq",3},{"target",202}}), "reclick preserves reserved cooldown");
		Advance(world,28); Check(WardenState(world)["hp"] == 80 && Self(world)["melee"]["outcome"] == "cancelled", "cancel and reclick never accelerates reserved cycle");
		world.Tick(); Check(Self(world)["melee"]["startTick"] == 33, "reclick waits full original recovery");
		Advance(world,9); Check(WardenState(world)["hp"] == 70, "reclick must complete a full fresh windup");
		world = WardenFixture(); Check(Command(world,{{"type","attack"},{"seq",1},{"target",202}}), "start restart cancellation test"); Advance(world,4);
		auto saved = AdventureSave(world); world = AdventureLoad(saved);
		Check(Self(world)["melee"]["phase"] == "idle", "pending attacks are never restored from save");
		Check(Command(world,{{"type","attack"},{"seq",1},{"target",202}}), "restart accepts new intent");
		Advance(world,28); Check(WardenState(world)["hp"] == 80, "saved full recovery reservation prevents restart cooldown skip");
		world = WardenFixture(); saved = AdventureSave(world);
		saved["profiles"][0]["hp"] = 50; saved["profiles"][0]["inventory"] = {{"bread",2}};
		world = AdventureLoad(saved);
		Check(Command(world,{{"type","attack"},{"seq",1},{"target",202}}), "start food timeline test"); Advance(world,2);
		const auto foodCycle = Self(world)["melee"];
		Check(Command(world,{{"type","eat"},{"seq",2},{"item","bread"}}), "one food intent queues during melee");
		Check(!Command(world,{{"type","eat"},{"seq",3},{"item","bread"}}), "food spam cannot accumulate intent");
		Advance(world,30);
		Check(Items(world,"bread") == 2 && WardenState(world)["hp"] == 70 && Self(world)["melee"]["recoveryEndTick"] == foodCycle["recoveryEndTick"], "queued food never resets impact or recovery deadline");
		world.Tick();
		Check(Items(world,"bread") == 1 && Self(world)["melee"]["sequence"] == foodCycle["sequence"] && Self(world)["melee"]["phase"] == "idle", "food resolves once at recovery boundary without restarting swing");
		Check(Self(world)["hit"] == Json{{"tick",30},{"damage",12}}, "queued healing never erases or invents committed enemy damage");
		Advance(world,19); Check(WardenState(world)["hp"] == 70, "food cooldown never creates an extra impact");
		world.Tick(); Check(Self(world)["melee"]["startTick"] == 53, "food cooldown delays next windup naturally");
		Advance(world,9); Check(WardenState(world)["hp"] == 60, "food resumes a full new windup before damage");

		auto definition = AdventureDefinition();
		definition["slime"]["x"] = .5; definition["warden"]["x"] = 8.5;
		World slime(definition, [] { return "melee-slime-fixture-token"; }); Hello(slime);
		Check(Command(slime,{{"type","attack"},{"seq",1},{"target",201}}), "unarmed slime cycle starts"); slime.Tick();
		Check(Self(slime)["melee"]["recoveryEndTick"] == 33 && slime.Snapshot(1)["enemies"][0]["melee"]["impactTick"] == 7, "unarmed uses player cycle and slime six-tick anticipation");
		Check(Self(slime)["melee"]["style"] == "unarmed", "unarmed cycle is explicit for remote presentation");
		Advance(slime,5); Check(Self(slime)["hp"] == 100 && slime.Snapshot(1)["enemies"][0]["hp"] == 30, "slime never hits before its deadline");
		slime.Tick(); Check(Self(slime)["hp"] == 92 && slime.Snapshot(1)["enemies"][0]["melee"]["damage"] == 8, "slime resolves exact eight damage at tick seven");
		Advance(slime,3); Check(slime.Snapshot(1)["enemies"][0]["hp"] == 28 && Self(slime)["melee"]["damage"] == 2, "unarmed damage remains two at player contact");
		World dying(definition, [] { return "melee-death-fixture-token"; }); Hello(dying);
		auto deathSave = AdventureSave(dying); deathSave["profiles"][0]["hp"] = 1;
		{ std::ofstream stream(kAdventurePath / "world.json"); stream << deathSave.dump(); }
		World mortal(definition); mortal.Load(kAdventurePath); Hello(mortal,1,"melee-death-fixture-token");
		Check(Command(mortal,{{"type","attack"},{"seq",1},{"target",201}}), "lethal retaliation test starts"); Advance(mortal,7);
		Check(Self(mortal)["hp"] == 100 && Self(mortal)["lastDeathTick"] == 7 && Self(mortal)["melee"]["outcome"] == "cancelled", "death cancels unresolved player impact and publishes exact recovery event");
		Advance(mortal,20); Check(mortal.Snapshot(1)["enemies"][0]["hp"] == 30 && Self(mortal)["lastDeathTick"] == 7, "instant respawn never replays pending damage or death event");
		Check(Items(mortal,"bronze_sword") == 1 && Items(mortal,"bronze_axe") == 1, "combat presentation events never change belongings");

		definition["warden"]["x"] = .5;
		World simultaneousInitial(definition, [] {return "simultaneous-impact-token";}); Hello(simultaneousInitial);
		auto simultaneousSave = AdventureSave(simultaneousInitial);
		simultaneousSave["profiles"][0]["equipment"] = {{"weapon","copper_sword"}};
		simultaneousSave["profiles"][0]["adventureStage"] = 2; simultaneousSave["profiles"][0]["questComplete"] = true;
		{std::ofstream stream(kAdventurePath / "world.json");stream << simultaneousSave.dump();}
		World simultaneous(definition); simultaneous.Load(kAdventurePath); Hello(simultaneous,1,"simultaneous-impact-token");
		Check(Command(simultaneous,{{"type","attack"},{"seq",1},{"target",202}}), "arm Warden impact"); Advance(simultaneous,3);
		Check(Command(simultaneous,{{"type","attack"},{"seq",2},{"target",201}}), "retarget arms slime without cancelling committed Warden strike"); Advance(simultaneous,7);
		Check(Self(simultaneous)["hp"] == 80 && Self(simultaneous)["hit"] == Json{{"tick",10},{"damage",20}}, "same-tick normal impacts aggregate actual victim damage exactly");
	}
}
