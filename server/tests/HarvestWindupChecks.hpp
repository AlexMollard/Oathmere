#pragma once

namespace
{
	void HarvestWindupChecks()
	{
		auto definition = SkillDefinition(); definition["resources"][0]["capacity"] = 1;
		World initial(definition, [] { return "harvest-windup-initial-token"; }); const auto welcome = Hello(initial);
		auto fixture = SkillSave(initial);
		auto world = CatalogLoad(fixture,definition);
		auto treeRemaining = [&] { for (const auto& resource : world.Snapshot(1)["resources"]) { if (resource["id"] == 1) { return resource["remaining"].get<int>(); } } return -1; };
		Check(Command(world,{{"type","gather"},{"seq",1},{"target",1}}), "one-charge harvest intent accepted");
		Check(world.Snapshot(1)["action"]["phase"] == "approaching" && world.Snapshot(1)["action"]["progressTicks"] == 0, "command snapshot does not claim an uninitialized active harvest cycle");
		Advance(world,1);
		Check(Items(world,"log") == 0 && Self(world)["xp"] == 0 && world.Snapshot(1)["resources"][0]["remaining"] == 1, "initial harvest tick starts work without loot XP or depletion");
		Check(world.Snapshot(1)["action"]["phase"] == "active" && world.Snapshot(1)["action"]["progressTicks"] == 0 && world.Snapshot(1)["action"]["totalTicks"] == 20, "one-charge node exposes a real initial work cycle");
		for (int seq = 2; seq <= 10; ++seq)
		{
			Check(Command(world,{{"type","gather"},{"seq",seq},{"target",1}}), "same-target repeated harvest remains accepted"); Advance(world,1);
			Check(world.Snapshot(1)["action"]["progressTicks"] == seq-1 && Items(world,"log") == 0, "same-target reclick cannot reset or bypass the windup");
			Check(world.TickCount()-world.Snapshot(1)["action"]["progressTicks"].get<std::uint64_t>() == 1, "every active snapshot retains the first cycle start identity");
		}
		Advance(world,10); Check(Items(world,"log") == 0 && world.Snapshot(1)["resources"][0]["remaining"] == 1, "last predeadline tick preserves charge and belongings");
		Advance(world,1); Check(Items(world,"log") == 1 && Self(world)["xp"] == 10 && world.Snapshot(1)["resources"][0]["remaining"] == 0 && Self(world)["action"] == "idle", "deadline grants once then depletes the one-charge node");
		for (const auto* cancel : {"stop","move","target","disconnect"})
		{
			world = CatalogLoad(fixture,definition);
			Check(Command(world,{{"type","gather"},{"seq",1},{"target",1}}), "cancellable first harvest starts"); Advance(world,9);
			if (std::string(cancel) == "disconnect") { world.Disconnect(1); Hello(world,1,welcome["resume"]); }
			else if (std::string(cancel) == "move") { Check(Command(world,{{"type","move"},{"seq",2},{"x",3.5},{"z",.5}}), "move cancels initial harvest"); }
			else if (std::string(cancel) == "target") { Check(Command(world,{{"type","gather"},{"seq",2},{"target",2}}), "another resource replaces initial harvest"); }
			else { Check(Command(world,{{"type","stop"},{"seq",2}}), "stop cancels initial harvest"); }
			Advance(world,40);
			Check(Items(world,"log") == 0 && world.Snapshot(1)["skills"]["woodcutting"] == 0 && treeRemaining() == 1, (std::string("cancelled initial cycle cannot grant or deplete later: ")+cancel).c_str());
		}
		world = CatalogLoad(fixture,definition); Check(Command(world,{{"type","gather"},{"seq",1},{"target",1}}), "reconnect timer test starts"); Advance(world,9);
		world.Disconnect(1); Hello(world,1,welcome["resume"]);
		Check(Command(world,{{"type","gather"},{"seq",1},{"target",1}}), "reconnected harvest creates a fresh cycle"); Advance(world,20);
		Check(Items(world,"log") == 0, "reconnect cannot replay the original pending deadline"); Advance(world,1); Check(Items(world,"log") == 1, "reconnected fresh windup completes normally");

		auto approach = definition; approach["resources"][0]["x"] = 6.5; approach["resources"][0]["z"] = .5;
		world = CatalogLoad(fixture,approach); Check(Command(world,{{"type","gather"},{"seq",1},{"target",1}}), "distant harvest starts an approach");
		AdvanceUntil(world,[&] { return world.Snapshot(1)["action"]["phase"] == "active"; },"approach reaches actual harvest radius");
		Check(Items(world,"log") == 0 && world.Snapshot(1)["action"]["progressTicks"] == 0, "approach time is not counted as completed work");
		Advance(world,19); Check(Items(world,"log") == 0, "approach arrival still requires initial work interval"); Advance(world,1); Check(Items(world,"log") == 1, "arrival windup completes at its own deadline");

		auto combat = definition; combat["slime"]["x"] = .5; combat["slime"]["z"] = .5;
		world = CatalogLoad(fixture,combat); Check(Command(world,{{"type","attack"},{"seq",1},{"target",201}}), "combat reserves shared recovery clock"); Advance(world,1);
		Check(Command(world,{{"type","gather"},{"seq",2},{"target",1}}), "gather replaces pending player strike"); Advance(world,1);
		Check(world.Snapshot(1)["action"]["totalTicks"] == 31, "longer existing combat recovery overlaps the initial gather interval");
		Advance(world,30); Check(Items(world,"log") == 0, "shared cooldown cannot be bypassed by gathering"); Advance(world,1);
		Check(Items(world,"log") == 1 && world.Snapshot(1)["enemies"][0]["hp"] == 30, "shared deadline grants without doubled delay or cancelled delayed hit");
		auto food = fixture; food["profiles"][0]["hp"] = 50; food["profiles"][0]["inventory"]["bread"] = 1;
		world = CatalogLoad(food,definition); Check(Command(world,{{"type","eat"},{"seq",1},{"item","bread"}}), "food reserves shared action cooldown");
		Check(Command(world,{{"type","gather"},{"seq",2},{"target",1}}), "harvest follows food through ordinary intent"); Advance(world,20);
		Check(Items(world,"log") == 0, "food cannot make initial harvest instant"); Advance(world,1); Check(Items(world,"log") == 1 && Items(world,"bread") == 0 && Self(world)["hp"] == 75, "food cooldown and windup overlap without a second cooldown or heal");

		auto skilled = fixture; skilled["profiles"][0]["xp"] = 500; skilled["profiles"][0]["skillXp"]["woodcutting"] = 500;
		skilled["profiles"][0]["inventory"] = {{"bronze_axe",26}};
		world = CatalogLoad(skilled,definition); Check(Command(world,{{"type","gather"},{"seq",1},{"target",1}}), "26-slot bag admits the full double yield"); Advance(world,16);
		Check(Items(world,"log") == 0 && world.Snapshot(1)["resources"][0]["remaining"] == 1, "faster perk still waits for its initial deadline"); Advance(world,1);
		Check(Items(world,"log") == 2 && Self(world)["slotsUsed"] == 28 && Self(world)["xp"] == 520 && world.Snapshot(1)["skills"]["woodcutting"] == 520 && world.Snapshot(1)["resources"][0]["remaining"] == 0, "double yield remains atomic and consumes one charge at the deadline");
		skilled["profiles"][0]["inventory"]["bronze_axe"] = 28;
		world = CatalogLoad(skilled,definition); Check(!Command(world,{{"type","gather"},{"seq",1},{"target",1}}), "full bag rejects before reserving work"); Advance(world,40);
		Check(Self(world)["xp"] == 500 && world.Snapshot(1)["resources"][0]["remaining"] == 1, "full bag never grants XP or depletes a charge");
		std::filesystem::remove_all(kSkillPath);
	}
}
