#pragma once

namespace
{
	void InteriorChecks()
	{
		int index = 0;
		for (const auto* facing : {"north", "east", "south", "west"})
		{
			auto definition = Definition();
			definition["scenery"] = Json::array({{{"id",7001},{"blocksMovement",true},{"minX",-14.1},{"maxX",-13.1},{"minZ",-1.8},{"maxZ",-1.0}}});
			definition["buildings"] = Json::array({{{"id",301},{"minX",-15},{"maxX",-9},{"minZ",-6},{"maxZ",0},{"facing",facing},{"enterable",true},{"doorWidth",1.4},{"wallThickness",.24}}});
			const std::map<std::string,Point> outside{{"north",{-12,1}},{"east",{-8,-3}},{"south",{-12,-7}},{"west",{-16,-3}}};
			const auto spawn = outside.at(facing); definition["spawn"] = {{"x",spawn.x},{"z",spawn.z}};
			World world(definition, [] { return "interior-fixture-token"; }); const auto welcome = Hello(world);
			Check(world.IsWalkable({-12,-3}) && !world.IsWalkable({-14.88,-5.88}) && !world.IsWalkable({-13.6,-1.4}), "room floor is open but walls and furniture remain solid");
			Check(Command(world, {{"type","move"},{"seq",1},{"x",-12},{"z",-3}}), "all four doorway orientations admit an outside-to-inside path");
			for (int tick = 0; tick < 500 && !At(world,{-12,-3}); ++tick)
			{
				const Point previous{Self(world)["x"],Self(world)["z"]}; world.Tick(); const Point current{Self(world)["x"],Self(world)["z"]};
				Check(world.IsWalkable(current) && std::hypot(current.x-previous.x,current.z-previous.z) <= 2.6/World::kRate+.000001, "entry stays on continuous collision-free bounded-speed coordinates");
			}
			Check(At(world,{-12,-3}), "doorway path reaches the same-world interior");
			Check(Command(world, {{"type","stop"},{"seq",2}}), "interior position can stop normally");
			const auto directory = std::filesystem::temp_directory_path() / ("oathmere-interior-" + std::to_string(index++));
			world.Save(directory); World restored(definition); restored.Load(directory); Hello(restored,1,welcome["resume"]);
			Check(At(restored,{-12,-3}), "saving inside preserves exact position across reload without relocation");
			std::filesystem::remove_all(directory);
			auto legacy = definition; legacy["buildings"][0].erase("enterable"); legacy["residents"] = Json::array(); legacy["stations"] = Json::array(); legacy.erase("stations"); legacy.erase("recipes"); legacy.erase("localStories");
			World closed(legacy); Check(!closed.IsWalkable({-12,-3}), "legacy buildings remain solid without enterable flag");
		}
		auto world = MakeWorld(); Hello(world);
		const auto before = Self(world); const auto progression = world.Snapshot(1);
		Check(Command(world, {{"type","talk"},{"seq",1},{"target",102}}), "resident talk starts authoritative travel into inn");
		Check(world.Snapshot(1)["action"]["name"] == "Mara", "resident action feedback names the actual conversation target");
		world.Tick(); Check(world.Snapshot(1)["message"].get<std::string>().find("Mara:") == std::string::npos, "distant resident cannot speak before player reaches range");
		AdvanceUntil(world,[&] { return world.Snapshot(1)["message"].get<std::string>().find("Mara:") == 0; },"resident dialogue waits for bounded travel and proximity",2400);
		const auto after = Self(world); const Point position{after["x"],after["z"]};
		Check(std::hypot(position.x+12,position.z+1.3) <= 1.6, "resident response requires actual inn proximity");
		Check(after["inventory"] == before["inventory"] && after["xp"] == before["xp"] && world.Snapshot(1)["questComplete"] == progression["questComplete"] && world.Snapshot(1)["adventureStage"] == progression["adventureStage"], "resident dialogue grants no items, XP, coins or quest progression");
		const auto definition = Definition();
		for (const auto& furniture : definition["scenery"])
		{
			if (furniture["id"].get<int>() < 7001 || furniture["id"].get<int>() >= 8000) { continue; }
			Check(!world.IsWalkable({furniture["x"],furniture["z"]}), "every visible interior furniture footprint blocks movement");
		}
		for (const int station : {601,602,603})
		{
			auto visitor = MakeWorld(); const auto welcome = Hello(visitor);
			const auto directory = std::filesystem::temp_directory_path() / ("oathmere-funded-interior-station-" + std::to_string(station));
			visitor.Save(directory);
			Json saved; { std::ifstream input(directory / "world.json"); input >> saved; }
			saved["profiles"][0]["inventory"] = {{"ore",2},{"log",1},{"copper_bar",2},{"coin",2}};
			saved["profiles"][0].erase("bagSlots");
			{ std::ofstream output(directory / "world.json"); output << saved.dump(); }
			visitor = MakeWorld(); visitor.Load(directory); Hello(visitor,1,welcome["resume"]);
			Check(Command(visitor, {{"type","interact"},{"seq",1},{"target",station}}), "interior station has a reachable approach through its door");
			AdvanceUntil(visitor,[&] { return Self(visitor)["action"] == "idle"; },"interior station finishes authoritative travel and interaction",2400);
			const auto player = Self(visitor); const auto& point = *std::find_if(definition["stations"].begin(),definition["stations"].end(),[&](const Json& item) { return item["id"] == station; });
			Check(std::hypot(player["x"].get<double>()-point["x"].get<double>(),player["z"].get<double>()-point["z"].get<double>()) <= 1.6, "station interaction finishes within real interior reach");
			std::filesystem::remove_all(directory);
		}
	}
}
