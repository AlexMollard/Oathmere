#pragma once

namespace
{
	// Work from the bag, campfires, orders of many, and bows.
	void HandsChecks()
	{
		auto base = ProgressionSave();
		auto& p = base["profiles"][0]; p["nextAction"] = 0; p["x"] = -3.5; p["z"] = .5; p["equipment"] = Json::object();
		auto skill = [](const World& world, const char* id) { return world.Snapshot(1)["skills"][id].get<int>(); };

		p["inventory"] = {{"log",3}};
		auto world = ProgressionLoad(base);
		const Json whittle{{"type","work"},{"seq",1},{"target",0},{"recipe","arrow_shaft"},{"count",1000}};
		Check(!Command(world,whittle), "whittling needs a carried knife");
		p["inventory"] = {{"log",3},{"knife",1}}; world = ProgressionLoad(base);
		Check(Command(world,whittle), "logs whittle anywhere"); Advance(world,41);
		Check(Items(world,"arrow_shaft") == 15 && Items(world,"log") == 2 && Self(world)["action"] == "work", "an order keeps going after the first");
		Advance(world,120);
		Check(Items(world,"arrow_shaft") == 45 && Items(world,"log") == 0 && Items(world,"knife") == 1 && Self(world)["action"] == "idle" && skill(world,"fletching") == 24, "an order ends with the materials and keeps the knife");

		p["inventory"] = {{"ore",6},{"log",3}}; world = ProgressionLoad(base);
		Check(Command(world,{{"type","interact"},{"seq",1},{"target",601},{"count",2}}), "a furnace takes an order"); Advance(world,260);
		Check(Items(world,"copper_bar") == 2 && Items(world,"ore") == 2, "an order stops at its count");
		Check(!Command(world,{{"type","interact"},{"seq",2},{"target",601},{"count",0}}) && !Command(world,{{"type","interact"},{"seq",3},{"target",601},{"count",1001}}), "orders are bounded");

		p["inventory"] = {{"log",2},{"tinderbox",1},{"raw_minnow",2}}; world = ProgressionLoad(base);
		Check(Command(world,{{"type","work"},{"seq",1},{"target",0},{"recipe","light_softwood"},{"count",1000}}), "logs light from the bag"); Advance(world,120);
		const auto fires = world.Snapshot(1)["fires"];
		Check(fires.size() == 2 && std::hypot(fires[0]["x"].get<double>() - fires[1]["x"].get<double>(), fires[0]["z"].get<double>() - fires[1]["z"].get<double>()) > .9 && Items(world,"log") == 0 && Items(world,"tinderbox") == 1 && skill(world,"firemaking") == 30, "each fire gets its own ground");
		const auto traveller = world.Snapshot(1)["players"][0];
		for (const auto& lit : fires) { Check(std::hypot(lit["x"].get<double>() - traveller["x"].get<double>(), lit["z"].get<double>() - traveller["z"].get<double>()) > .9, "the traveller steps off a lit fire"); }
		const double toFire = std::atan2(fires[1]["x"].get<double>() - traveller["x"].get<double>(), fires[1]["z"].get<double>() - traveller["z"].get<double>());
		Check(std::cos(toFire - traveller["facing"].get<double>() * 3.14159265358979 / 180) > .99, "the traveller turns to face the fire");
		const int fire = fires[1]["id"];
		Check(Command(world,{{"type","interact"},{"seq",2},{"target",fire},{"count",2}}) || Command(world,{{"type","work"},{"seq",3},{"target",fire},{"recipe","minnow"},{"count",2}}), "a campfire cooks like a hearth"); Advance(world,80);
		Check(Items(world,"minnow") == 2, "both fish cook over the campfire");
		Check(!Command(world,{{"type","work"},{"seq",4},{"target",fire},{"recipe","iron_bar"}}), "a campfire is no furnace");
		Advance(world,1300);
		Check(world.Snapshot(1)["fires"].empty(), "fires burn out");

		p["inventory"] = {{"steel_arrow",5}}; p["equipment"] = {{"weapon","softwood_bow"}}; p["z"] = 3.5; world = ProgressionLoad(base);
		Check(Command(world,{{"type","attack"},{"seq",1},{"target",203}}), "a bow is raised"); Advance(world,2);
		Check(Self(world)["action"] == "idle" && Items(world,"steel_arrow") == 5, "a softwood bow cannot draw steel");
		p["inventory"] = {{"copper_arrow",5}}; world = ProgressionLoad(base);
		Check(Command(world,{{"type","attack"},{"seq",1},{"target",203}}), "a bow fires from a distance"); Advance(world,1);
		Check(Self(world)["melee"]["style"] == "bow" && Self(world)["x"] == -3.5, "the archer stands where they are");
		Advance(world,20);
		Check(world.Snapshot(1)["enemies"][1]["hp"] == 12 && Items(world,"copper_arrow") == 4, "an arrow is spent on its hit");
		Check(world.Snapshot(1)["enemies"][1]["x"].get<double>() < .4, "the hunted animal closes in");
		AdvanceUntil(world,[&] { return Items(world,"rat_hide") == 1; },"the bow finishes the fight", 200);
		AdvanceUntil(world,[&] { return world.Snapshot(1)["enemies"][1]["alive"] == true; },"it returns", 400);
		Check(world.Snapshot(1)["enemies"][1]["x"] == .5, "it returns to its own ground");
	}
}
