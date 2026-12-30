#pragma once

namespace
{
	// The shape written before gear tiers: one unnamed slime and four skills.
	Json OlderSave(Json save, int version)
	{
		save["version"] = version;
		if (version < 3) { auto slime = save["enemies"][0]; slime.erase("id"); save["enemy"] = slime; save.erase("enemies"); }
		for (auto& profile : save["profiles"])
		{
			for (const auto* skill : {"fletching", "firemaking"}) { profile["skillXp"].erase(skill); }
			if (version < 3) { for (const auto* skill : {"fishing", "cooking", "leatherworking"}) { profile["skillXp"].erase(skill); } }
			if (version == 1) { profile.erase("localStories"); }
		}
		return save;
	}
	Json ProgressionDefinition()
	{
		auto d = AdventureDefinition();
		d["residents"] = Json::array(); d["localStories"] = Json::array();
		auto node = [](int id, const char* kind, int tier, double x, double z) { return Json{{"id",id},{"kind",kind},{"tier",tier},{"x",x},{"z",z},{"capacity",100},{"respawnSeconds",30}}; };
		d["resources"] = Json::array({node(1,"tree",1,.5,1.9), node(2,"ore",1,1.9,.5), node(3,"fish",1,2,2), node(4,"tree",2,.5,-.9), node(5,"ore",2,-.9,.5), node(6,"fish",2,2,2), node(7,"tree",3,-.5,-.5), node(8,"ore",3,1.5,-.5), node(9,"fish",3,2,2)});
		d["enemies"] = Json::array({{{"id",203},{"name","Bog rat"},{"kind","rat"},{"x",.5},{"z",.5},{"hp",24},{"damage",20},{"windupTicks",7},{"attackTicks",24},{"coins",1},{"xp",24},{"respawnSeconds",12},{"drops",{{{"item","rat_hide"},{"count",1},{"percent",100}}}}}});
		return d;
	}
	const auto kProgressionPath = std::filesystem::temp_directory_path() / "oathmere-progression-tests";
	Json ProgressionSave()
	{
		World world(ProgressionDefinition(), [] { return "progression-test-token-000"; }); Hello(world);
		std::filesystem::remove_all(kProgressionPath); world.Save(kProgressionPath);
		std::ifstream stream(kProgressionPath / "world.json"); return Json::parse(stream);
	}
	World ProgressionLoad(Json save)
	{
		for (auto& profile : save["profiles"]) { profile.erase("bagSlots"); }
		std::filesystem::remove_all(kProgressionPath); std::filesystem::create_directories(kProgressionPath);
		{ std::ofstream stream(kProgressionPath / "world.json"); stream << save.dump(); }
		World world(ProgressionDefinition()); world.Load(kProgressionPath); Hello(world, 1, save["profiles"][0]["token"]); return world;
	}
	void ProgressionChecks()
	{
		auto base = ProgressionSave();
		auto& profile = base["profiles"][0]; profile["inventory"] = Json::object(); profile["nextAction"] = 0;
		auto refused = [](World& world, Json command) { command["v"] = 1; const auto reply = world.Handle(1, command.dump()); return reply.accepted ? std::string() : reply.error; };
		struct Trade { const char* skill; int target; const char* starter; const char* better; const char* item; const char* tierItem; int tierNeedsTool; };
		for (const auto& trade : {Trade{"woodcutting",1,"bronze_axe","copper_axe","log","oak_log",1}, Trade{"mining",2,"bronze_pickaxe","copper_pickaxe","ore","iron_ore",1}, Trade{"fishing",3,"reed_rod","reed_rod","raw_minnow","raw_perch",0}})
		{
			auto save = base; auto& p = save["profiles"][0];
			auto world = ProgressionLoad(save);
			Check(!refused(world,{{"type","gather"},{"seq",1},{"target",trade.target}}).empty(), "every trade needs its tool");
			p["inventory"] = {{trade.starter,1}}; world = ProgressionLoad(save);
			Check(Command(world,{{"type","gather"},{"seq",1},{"target",trade.target}}), "the starter tool works tier one"); Advance(world,50);
			Check(Items(world,trade.item) == 0, "tier one takes two and a half seconds"); Advance(world,1);
			Check(Items(world,trade.item) == 1 && world.Snapshot(1)["skills"][trade.skill] == 10, "tier one pays its own skill");
			Check(!Command(world,{{"type","gather"},{"seq",2},{"target",trade.target + 3}}), "tier two is locked below level ten");
			p["skillXp"][trade.skill] = XpForLevel(10); world = ProgressionLoad(save);
			Check(Command(world,{{"type","gather"},{"seq",1},{"target",trade.target + 3}}) == (trade.tierNeedsTool == 0), "tier two wood and ore also need a copper tool");
			p["inventory"] = {{trade.better,1}}; world = ProgressionLoad(save);
			Check(Command(world,{{"type","gather"},{"seq",1},{"target",trade.target + 3}}), "level and tool open tier two"); Advance(world,70);
			Check(Items(world,trade.tierItem) == 0, "tier two takes three and a half seconds"); Advance(world,1);
			Check(Items(world,trade.tierItem) == 1 && world.Snapshot(1)["skills"][trade.skill] == XpForLevel(10) + 14, "tier two grants its item and XP");
		}
		for (const auto& [skill, target, weak, strong, item] : {std::tuple{"woodcutting",7,"copper_axe","iron_axe","elm_log"}, std::tuple{"mining",8,"copper_pickaxe","iron_pickaxe","coal"}, std::tuple{"fishing",9,"reed_rod","bound_rod","raw_pike"}})
		{
			auto save = base; auto& p = save["profiles"][0]; p["inventory"] = {{strong,1}}; p["skillXp"][skill] = XpForLevel(20) - 1; auto world = ProgressionLoad(save);
			Check(!Command(world,{{"type","gather"},{"seq",1},{"target",target}}), "tier three is locked below level twenty");
			p["skillXp"][skill] = XpForLevel(20); p["inventory"] = {{weak,1}}; world = ProgressionLoad(save);
			Check(!Command(world,{{"type","gather"},{"seq",1},{"target",target}}), "tier three needs the tool made in tier two");
			p["inventory"] = {{strong,1}}; world = ProgressionLoad(save);
			Check(Command(world,{{"type","gather"},{"seq",1},{"target",target}}), "level twenty and the right tool open tier three"); Advance(world,91);
			Check(Items(world,item) == 1 && world.Snapshot(1)["skills"][skill] == XpForLevel(20) + 18, "tier three grants its item and XP");
		}
		{
			auto save = base; auto& p = save["profiles"][0]; p["inventory"] = {{"iron_ore",2},{"coal",2},{"raw_pike",1},{"bread",1},{"steel_sword",1}};
			for (const auto* skill : {"smithing", "cooking", "combat"}) { p["skillXp"][skill] = XpForLevel(25); }
			auto world = ProgressionLoad(save);
			Check(Command(world,{{"type","work"},{"seq",1},{"target",601},{"recipe","steel_bar"}}), "coal turns iron into steel"); AdvanceUntil(world,[&] { return Items(world,"steel_bar") == 1; }, "steel smelts", 200);
			Check(Items(world,"iron_ore") == 0 && Items(world,"coal") == 0, "steel uses its ore and coal");
			Check(Command(world,{{"type","work"},{"seq",2},{"target",605},{"recipe","pike_pie"}}), "a pie takes two ingredients"); AdvanceUntil(world,[&] { return Items(world,"pike_pie") == 1; }, "pie bakes", 200);
			Check(Command(world,{{"type","equip"},{"seq",3},{"item","steel_sword"}}), "combat twenty opens steel");
			p["skillXp"]["combat"] = XpForLevel(20) - 1; world = ProgressionLoad(save);
			Check(!Command(world,{{"type","equip"},{"seq",1},{"item","steel_sword"}}), "steel waits for combat twenty");
		}
		Check(GatherTicks(50,0,1) == 45 && GatherTicks(50,5,0) == 45 && GatherTicks(50,60,9) == 25, "levels and better tools speed work up to half");

		// The whole hunting and fishing loop: drop, cure, stitch, wear; catch, cook, eat.
		auto save = base; auto& p = save["profiles"][0];
		p["inventory"] = {{"rat_hide",1},{"raw_minnow",1},{"needle",1}}; p["hp"] = 60;
		auto world = ProgressionLoad(save);
		Check(!Command(world,{{"type","eat"},{"seq",1},{"item","raw_minnow"}}), "raw fish is not food");
		Check(Command(world,{{"type","interact"},{"seq",2},{"target",605}}), "hearth cooks minnow by default"); Advance(world,21);
		Check(Items(world,"minnow") == 1 && world.Snapshot(1)["skills"]["cooking"] == 12, "cooking pays cooking");
		Check(Command(world,{{"type","interact"},{"seq",3},{"target",606}}), "tannery cures hide by default"); Advance(world,80);
		Check(Items(world,"leather") == 1 && world.Snapshot(1)["skills"]["leatherworking"] == 12, "curing pays leatherworking");
		Check(Command(world,{{"type","eat"},{"seq",4},{"item","minnow"}}) && Self(world)["hp"] == 80, "cooked minnow heals twenty"); Advance(world,21);
		Check(Command(world,{{"type","work"},{"seq",5},{"target",0},{"recipe","ranger_gloves"}}), "gloves stitch from the bag"); Advance(world,80);
		Check(Command(world,{{"type","equip"},{"seq",6},{"item","ranger_gloves"}}), "gloves fit the hands");
		Check(Self(world)["equipment"][0]["slot"] == "hands" && Self(world)["equipment"][0]["item"] == "ranger_gloves", "hands slot is public");

		// Block is a share of the blow, added over every worn piece.
		p["hp"] = 100; p["inventory"] = {{"copper_sword",1}}; p["equipment"] = {{"head","copper_helm"},{"body","copper_body"},{"legs","copper_legs"},{"hands","copper_gauntlets"},{"feet","copper_boots"},{"offhand","copper_shield"}};
		world = ProgressionLoad(save);
		Check(Self(world)["equipment"].size() == 6, "six armour slots load together");
		Check(Command(world,{{"type","equip"},{"seq",1},{"item","copper_sword"}}) && Command(world,{{"type","attack"},{"seq",2},{"target",203}}), "armoured fight starts"); Advance(world,8);
		Check(Self(world)["hp"] == 86, "a thirty percent block turns twenty damage into fourteen");
		AdvanceUntil(world,[&] { return Items(world,"rat_hide") == 1; },"a certain drop lands in the bag", 200);
		Check(Items(world,"coin") == 1 && world.Snapshot(1)["skills"]["combat"] == 24, "ordinary enemies pay coins and combat XP");
		p["equipment"] = Json::object(); p["inventory"] = {{"iron_sword",1},{"iron_helm",1}}; world = ProgressionLoad(save);
		Check(!Command(world,{{"type","equip"},{"seq",1},{"item","iron_sword"}}) && !Command(world,{{"type","equip"},{"seq",2},{"item","iron_helm"}}), "iron waits for combat ten");
		p["skillXp"]["combat"] = XpForLevel(10); world = ProgressionLoad(save);
		Check(Command(world,{{"type","equip"},{"seq",1},{"item","iron_sword"}}) && Command(world,{{"type","equip"},{"seq",2},{"item","iron_helm"}}), "combat ten opens iron");
		for (const auto& [weapon, cycle, impact] : {std::tuple{"copper_mace",44,12}, std::tuple{"copper_dagger",22,6}})
		{
			p["inventory"] = Json::object(); p["equipment"] = {{"weapon",weapon}}; p["skillXp"]["combat"] = 0; world = ProgressionLoad(save);
			Check(Command(world,{{"type","attack"},{"seq",1},{"target",203}}), "each weapon family attacks"); Advance(world,1);
			const auto melee = Self(world)["melee"]; const int start = melee["startTick"];
			Check(melee["recoveryEndTick"] == start + cycle && melee["impactTick"] == start + impact, "weapon family sets its own swing");
		}

		// Older saves keep everything, gain the new skills, and leave a copy of the original behind.
		save = base; auto& old = save["profiles"][0];
		old.erase("bagSlots"); old["xp"] = 700; old["skillXp"]["combat"] = 9500; old["inventory"] = {{"log",7},{"bronze_axe",1},{"ranger_boots",1}}; old["equipment"] = {{"weapon","copper_sword"}};
		save["enemies"][0]["hp"] = 11;
		for (int version : {1, 2, 3})
		{
			const auto older = OlderSave(save, version);
			world = ProgressionLoad(older);
			Check(world.Snapshot(1)["skills"]["combat"] == 9500 && world.Snapshot(1)["skills"]["fishing"] == 0 && Self(world)["xp"] == 700, "old levels carry over and new skills start empty");
			Check(Items(world,"log") == 7 && Items(world,"bronze_axe") == 1 && Items(world,"ranger_boots") == 1 && Self(world)["equipment"][0]["item"] == "copper_sword", "old belongings and gear carry over");
			Check(world.Snapshot(1)["enemies"][0]["hp"] == 11 && world.Snapshot(1)["enemies"][1]["hp"] == 24, "the old slime keeps its wounds and new enemies start fresh");
			std::ifstream backup(kProgressionPath / ("world.v" + std::to_string(version) + ".json"));
			Check(backup.is_open() && Json::parse(backup) == older, "the original save is kept beside the upgraded one");
			world.Save(kProgressionPath); std::ifstream stream(kProgressionPath / "world.json"); const auto upgraded = Json::parse(stream);
			Check(upgraded["version"] == 4 && upgraded["enemies"].size() == 2 && !upgraded.contains("enemy") && upgraded["profiles"][0]["skillXp"].size() == 9, "the next save uses the new format");
		}
		std::filesystem::remove_all(kProgressionPath);
	}
}
