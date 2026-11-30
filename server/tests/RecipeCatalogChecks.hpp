#pragma once

namespace
{
	Json CatalogDefinition()
	{
		auto definition = SkillDefinition();
		return definition;
	}
	World CatalogLoad(Json save, const Json& definition)
	{
		for (auto& profile : save["profiles"]) { profile.erase("bagSlots"); }
		{ std::ofstream stream(kSkillPath / "world.json"); stream << save.dump(); }
		World world(definition); world.Load(kSkillPath); Hello(world,1,save["profiles"][0]["token"]); return world;
	}
	void RecipePreflightChecks()
	{
		const auto definition = CatalogDefinition();
		World initial(definition, [] { return "recipe-preflight-initial-token"; }); Hello(initial);
		auto fixture = SkillSave(initial);
		for (const auto* identity : {"copper_bar", "copper_sword", "tempered_sword"})
		{
			const bool smelt = std::string(identity) == "copper_bar";
			const bool specialty = std::string(identity) == "tempered_sword";
			auto& profile = fixture["profiles"][0]; profile["skillXp"]["smithing"] = 50;
			profile["inventory"] = {{"bronze_axe",1}};
			if (smelt) { profile["inventory"]["ore"] = 2; profile["inventory"]["log"] = 1; }
			else { profile["inventory"]["copper_bar"] = 2; if (specialty) { profile["inventory"]["coin"] = 5; } }
			auto world = CatalogLoad(fixture,definition);
			Check(Command(world,{{"type","gather"},{"seq",1},{"target",1}}), "unrelated gathering intent exists before stale recipe");
			Check(Command(world,{{"type","drop"},{"seq",2},{"item",smelt ? "ore" : "copper_bar"},{"count",2}}), "ordinary drop makes selected recipe inventory stale");
			const auto before = world.Snapshot(1);
			Json command{{"v",1},{"type",specialty ? "work" : "interact"},{"seq",3},{"target",smelt ? 601 : 602}};
			if (specialty) { command["recipe"] = identity; }
			const auto reply = world.Handle(1,command.dump());
			Check(!reply.accepted && reply.packet["type"] == "error" && reply.packet["seq"] == 3 && reply.error.find("Missing ingredients") != std::string::npos, "stale selected recipe is rejected immediately with its exact sequence");
			Check(Self(world) == before["players"][0] && world.Snapshot(1)["action"] == before["action"] && world.Snapshot(1)["skills"] == before["skills"], "rejected preflight preserves previous action and all belongings XP");
			Check(Command(world,{{"type","stop"},{"seq",3}}), "rejected recipe does not consume the command sequence");
		}
		for (const auto* identity : {"copper_bar", "copper_sword", "tempered_sword"})
		{
			const bool smelt = std::string(identity) == "copper_bar", specialty = std::string(identity) == "tempered_sword";
			auto& profile = fixture["profiles"][0]; profile["skillXp"]["smithing"] = specialty ? 50 : 0;
			profile["inventory"] = {{"bronze_axe",smelt || specialty ? 25 : 26}};
			if (smelt) { profile["inventory"]["ore"] = 2; profile["inventory"]["log"] = 1; }
			else { profile["inventory"]["copper_bar"] = 2; if (specialty) { profile["inventory"]["coin"] = 5; } }
			auto world = CatalogLoad(fixture,definition);
			Check(Self(world)["slotsUsed"] == 28, "valid preflight fixture starts with a genuinely full backpack");
			Json command{{"type",specialty ? "work" : "interact"},{"seq",1},{"target",smelt ? 601 : 602}};
			if (specialty) { command["recipe"] = identity; }
			Check(Command(world,command), "full backpack craft allowed when consumed inputs free output space");
			Check(Items(world,identity) == 0 && Self(world)["xp"] == 0, "successful preflight consumes or grants nothing");
			Advance(world,41);
			Check(Items(world,identity) == 1 && Self(world)["slotsUsed"] == (smelt || specialty ? 26 : 27) && Self(world)["xp"] == (smelt ? 20 : specialty ? 45 : 30), "full-bag craft commits exact existing reward after duration");
			auto oversized = definition;
			for (auto& recipe : oversized["recipes"]) { if (recipe["id"] == identity) { recipe["output"]["count"] = 4; } }
			world = CatalogLoad(fixture,oversized);
			Check(Command(world,{{"type","move"},{"seq",1},{"x",3.5},{"z",.5}}), "walking precedes capacity rejection");
			const auto before = world.Snapshot(1);
			command["v"] = 1; command["seq"] = 2;
			const auto reply = world.Handle(1,command.dump());
			Check(!reply.accepted && reply.packet["seq"] == 2 && reply.error == "Your backpack is too full.", "actual post-consumption output capacity is preflighted");
			Check(Self(world) == before["players"][0] && world.Snapshot(1)["action"] == before["action"], "capacity failure preserves inputs and walking");
		}
		std::filesystem::remove_all(kSkillPath);
	}
	void RecipeCatalogChecks()
	{
		auto definition = CatalogDefinition();
		World initial(definition, [] { return "recipe-catalog-initial-token"; }); Hello(initial);
		auto save = SkillSave(initial); save["profiles"][0]["inventory"] = {{"ore",6},{"log",3}};
		// Changing authored data must change both the base transaction and its clock;
		// this catches a catalog merely displayed beside hardcoded server constants.
		for (auto& recipe : definition["recipes"])
		{
			if (recipe["id"] == "copper_bar") { recipe["inputs"]["ore"] = 3; recipe["output"]["count"] = 2; recipe["seconds"] = 3; recipe["xp"] = 23; }
		}
		auto world = CatalogLoad(save,definition);
		Check(!Command(world,{{"type","work"},{"seq",1},{"target",601},{"recipe","copper_bar"}}), "base recipe cannot bypass interact identity using work");
		Check(Command(world,{{"type","interact"},{"seq",1},{"target",601}}), "catalog base recipe starts with existing command");
		Advance(world,1); Check(world.Snapshot(1)["action"]["totalTicks"] == 60, "base duration comes from shared catalog");
		Advance(world,59); Check(Items(world,"ore") == 6 && Items(world,"copper_bar") == 0, "authored base duration does not consume early");
		Advance(world,1);
		Check(Items(world,"ore") == 3 && Items(world,"log") == 2 && Items(world,"copper_bar") == 2 && Self(world)["xp"] == 23 && world.Snapshot(1)["skills"]["smithing"] == 23, "base transaction uses exact catalog costs output and paired XP");
		Advance(world,100); Check(Items(world,"copper_bar") == 2, "base recipe remains one shot");
		world = CatalogLoad(save,definition);
		auto result = world.Handle(1,Json{{"v",1},{"type","interact"},{"seq",10},{"target",601}}.dump());
		Check(result.accepted && result.packet == Json{{"v",1},{"type","command_result"},{"seq",10},{"accepted",true}}, "craft start returns exact private accepted intent receipt");
		auto rejected = world.Handle(1,Json{{"v",1},{"type","work"},{"seq",11},{"target",602},{"recipe","tempered_sword"}}.dump());
		Check(!rejected.accepted && rejected.packet["type"] == "error" && rejected.packet["seq"] == 11 && rejected.packet["message"] == rejected.error, "rejected craft correlates its own input sequence");
		Check(Command(world,{{"type","chat"},{"seq",12},{"channel","nearby"},{"text","Ready"}}), "higher social intent is accepted after craft rejection");
		Check(result.packet["seq"] == 10 && rejected.packet["seq"] == 11, "later accepted intent cannot rewrite prior receipt identity");
		Hello(world,2);
		Check(world.TakeSocialEvents(2).empty(), "craft results never enter observer social stream");
		for (const auto& actor : world.Snapshot(2)["players"]) { Check(!actor.contains("acceptedSeq") && !actor.contains("command_result"), "craft receipt does not leak into public actors"); }
		Check(!world.Snapshot(2).contains("acceptedSeq"), "no ambiguous max sequence snapshot acknowledgement");
		auto malformed = world.Handle(1,"{bad}"); Check(malformed.packet.empty(), "malformed command remains uncorrelated");
		auto stale = world.Handle(1,Json{{"v",1},{"type","interact"},{"seq",10},{"target",601}}.dump());
		Check(!stale.accepted && stale.packet["seq"] == 10, "stale replay rejection retains original sequence");
		std::vector<Json> invalid;
		auto bad = definition; bad["recipes"][0]["command"] = "grant"; invalid.push_back(bad);
		bad = definition; bad["recipes"][0].erase("command"); invalid.push_back(bad);
		bad = definition; bad["recipes"].push_back(bad["recipes"].back()); bad["recipes"].back()["id"] = "duplicate_default"; invalid.push_back(bad);
		bad = definition; bad["recipes"].erase(bad["recipes"].end()-1); invalid.push_back(bad);
		bad = definition; bad["recipes"][0]["target"] = 603; invalid.push_back(bad);
		for (const auto& value : {Json(true),Json(1.5),Json(-1),Json(999),Json(603)})
		{
			bad = definition; bad["scenery"] = Json::array({{{"id",7011},{"x",4.5},{"z",4.5},{"blocksMovement",false},{"interactionTarget",value}}}); invalid.push_back(bad);
		}
		for (const auto& rejected : invalid)
		{
			bool failed = false; try { World rejectedWorld(rejected); } catch (...) { failed = true; }
			Check(failed, "invalid recipe identity/default/alias fails closed");
		}
		std::filesystem::remove_all(kSkillPath);
	}
}
