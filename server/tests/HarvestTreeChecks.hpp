#pragma once

namespace
{
	void HarvestTreeChecks()
	{
		auto definition = InhabitedDefinition();
		definition["residents"] = Json::array({definition["residents"][0]}); definition["localStories"] = Json::array();
		definition["resourceRevision"] = 3;
		definition["resources"] = Json::array({{{"id", 30000}, {"name", "Village oak"}, {"kind", "tree"}, {"x", 6.5}, {"z", .5}, {"capacity", 2}, {"respawnSeconds", 10}, {"collisionRadius", 1.69}, {"harvestTree", true}, {"introducedResourceRevision", 3}}});
		definition["scenery"] = Json::array({{{"id", 30000}, {"x", 6.5}, {"z", .5}, {"radius", 1.69}, {"blocksMovement", true}}});
		World world(definition, [id = 0]() mutable { return "harvest-authority-token-" + std::to_string(++id); });
		const auto welcome = Hello(world); Hello(world, 2);
		Check(Command(world, {{"type", "gather"}, {"seq", 1}, {"target", 30000}}), "promoted large-root tree can be approached with an axe");
		AdvanceUntil(world, [&] { return !world.Snapshot(1)["resources"][0]["available"].get<bool>(); }, "large-root tree depletes through ordinary gathering");
		Check(Items(world, "log") == 2 && !world.Snapshot(2)["resources"][0]["available"].get<bool>(), "logs and depletion are authoritative and shared across recipients");
		Check(!Command(world, {{"type", "gather"}, {"seq", 2}, {"target", 30000}}, 2), "another player cannot gather the depleted tree");
		const auto directory = std::filesystem::temp_directory_path() / "oathmere-harvest-tree-tests";
		auto detourDefinition = definition;
		detourDefinition["spawn"] = {{"x", 0}, {"z", 0}};
		detourDefinition["residents"] = Json::array();
		detourDefinition["buildings"] = Json::array({{{"id", 301}, {"minX", -15}, {"maxX", -9}, {"minZ", -6}, {"maxZ", 0}, {"facing", "north"}, {"enterable", true}, {"doorWidth", 1.4}, {"wallThickness", .24}}});
		detourDefinition["resources"][0]["x"] = 6; detourDefinition["resources"][0]["z"] = 0; detourDefinition["resources"][0]["collisionRadius"] = 1.3;
		detourDefinition["scenery"] = Json::array({{{"minX", 2}, {"maxX", 3}, {"minZ", -3}, {"maxZ", 3}, {"blocksMovement", true}}});
		bool hasAnnulusCentre = false;
		for (int x = -5; x <= 5; ++x) { for (int z = -5; z <= 5; ++z) { const double distance = std::hypot(x * .5 + .25, z * .5 + .25); hasAnnulusCentre |= distance >= 1.52 && distance <= 1.67; } }
		Check(!hasAnnulusCentre, "detour fixture has no half-metre cell centre between oak clearance and actual interaction reach");
		World detour(detourDefinition, [] { return std::string("harvest-detour-token-0001"); }); Hello(detour);
		Check(Command(detour, {{"type", "gather"}, {"seq", 1}, {"target", 30000}}), "large oak remains reachable around an intervening wall without widening interaction reach");
		AdvanceUntil(detour, [&] { return !detour.Snapshot(1)["resources"][0]["available"].get<bool>(); }, "continuous final approach reaches and depletes detour oak");
		Check(Items(detour, "log") == 2, "detour gathering uses ordinary authoritative resource rewards");
		std::filesystem::remove_all(directory); world.Save(directory / "depleted");
		World resumed(definition); resumed.Load(directory / "depleted"); Hello(resumed, 1, welcome["resume"]);
		Check(!resumed.Snapshot(1)["resources"][0]["available"].get<bool>() && Items(resumed, "log") == 2, "depleted tree and earned logs survive a restart");
		Advance(resumed, 200); Check(resumed.Snapshot(1)["resources"][0]["available"].get<bool>(), "tree regrows on its saved authoritative timer");
		auto legacy = definition; legacy["resourceRevision"] = 2; legacy["resources"] = Json::array(); legacy["scenery"] = Json::array();
		World before(legacy, [] { return std::string("harvest-migration-token-0001"); }); Hello(before); before.Save(directory / "legacy");
		World migrated(definition); migrated.Load(directory / "legacy"); migrated.Save(directory / "migrated");
		auto read = [](const std::filesystem::path& path) { std::ifstream stream(path / "world.json"); return Json::parse(stream); };
		auto old = read(directory / "legacy"), current = read(directory / "migrated");
		Check(current["resources"].size() == 1 && current["resources"][0]["remaining"] == 2, "revision-three trees are additive to old saves");
		for (const auto* key : {"resourceRevision", "resources"}) { old.erase(key); current.erase(key); }
		Check(old == current, "tree migration preserves every old profile/ground/enemy/timer field");
		std::filesystem::remove_all(directory);
	}
}
