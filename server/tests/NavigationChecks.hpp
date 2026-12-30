#pragma once

#include "World.hpp"
#include <cmath>
#include <fstream>
#include <stdexcept>

inline void NavigationChecks()
{
	using namespace willowmere;
	std::ifstream stream(WILLOWMERE_WORLD_FILE);
	Json definition = Json::parse(stream);
	definition.erase("stations"); definition.erase("warden"); definition.erase("recipes");
	definition["bounds"] = {{"minX", -10}, {"maxX", 10}, {"minZ", -10}, {"maxZ", 10}, {"cellSize", 1}};
	definition["buildings"] = Json::array();
	definition["residents"] = Json::array();
	definition.erase("localStories");
	definition["water"] = Json::array();
	definition["scenery"] = Json::array();
	definition["resources"] = Json::array();
	definition["spawn"] = {{"x", .5}, {"z", .5}};
	definition["guide"]["x"] = -7.5; definition["guide"]["z"] = -7.5;
	definition["slime"]["x"] = 7.5; definition["slime"]["z"] = 7.5; definition["enemies"] = Json::array();
	auto check = [](bool value, const char* message) { if (!value) { throw std::runtime_error(message); } };
	auto join = [&](World& world) { check(world.Handle(1, R"({"v":1,"type":"hello","name":"Nav","resume":""})").accepted, "navigation join"); };
	auto move = [&](World& world, double x, double z) { return world.Handle(1, Json{{"v", 1}, {"type", "move"}, {"seq", 1}, {"x", x}, {"z", z}}.dump()).accepted; };
	auto position = [](World& world) { const auto player = world.Snapshot(1)["players"][0]; return Point{player["x"], player["z"]}; };
	World diagonal(definition, [] { return "navigation-test-token"; }); join(diagonal);
	check(move(diagonal, 4.5, 4.5), "diagonal intent accepted");
	diagonal.Tick(); const auto first = position(diagonal);
	check(first.x > .5 && first.z > .5 && std::abs(first.x - first.z) < 1e-8, "diagonal movement must advance both axes immediately");
	check(std::abs(std::hypot(first.x - .5, first.z - .5) - 2.6 / 20) < 1e-8, "walking speed matches authored stride");
	for (int tick = 0; tick < 43; ++tick) { diagonal.Tick(); }
	check(std::hypot(position(diagonal).x - 4.5, position(diagonal).z - 4.5) < 1e-8, "diagonal follows direct tile route");
	World direct(definition, [] { return "navigation-test-token"; }); join(direct);
	const Point exact{4.85, 2.15};
	check(move(direct, exact.x, exact.z), "clear off-grid direct destination accepted");
	direct.Tick();
	const auto directFirst = position(direct);
	const double directLength = std::hypot(exact.x - .5, exact.z - .5), stride = 2.6 / World::kRate;
	check(std::abs(directFirst.x - .5 - stride * (exact.x - .5) / directLength) < 1e-8
		&& std::abs(directFirst.z - .5 - stride * (exact.z - .5) / directLength) < 1e-8,
		"clear non-diagonal travel immediately follows the exact destination vector rather than a lattice zigzag");
	for (int tick = 0; tick < 100; ++tick) { direct.Tick(); }
	check(std::hypot(position(direct).x - exact.x, position(direct).z - exact.z) < 1e-8, "direct off-grid route arrives exactly without overshooting");
	definition["scenery"] = Json::array({{{"id", 501}, {"blocksMovement", true}, {"x", 2.5}, {"z", .5}, {"radius", .5}},
		{{"id", 502}, {"blocksMovement", true}, {"minX", 1}, {"maxX", 2}, {"minZ", 1}, {"maxZ", 2}}});
	World obstacles(definition, [] { return "navigation-test-token"; }); join(obstacles);
	check(!obstacles.IsWalkable({2.5, .5}), "solid scenery has server collision");
	check(!obstacles.IsWalkable({.9, 1.5}), "player clearance keeps shoulders outside scenery");
	check(move(obstacles, 4.5, 4.5), "route around solid scenery accepted");
	for (int tick = 0; tick < 100; ++tick) { obstacles.Tick(); check(obstacles.IsWalkable(position(obstacles)), "every diagonal step respects solid props"); }
	check(std::hypot(position(obstacles).x - 4.5, position(obstacles).z - 4.5) < 1e-8, "obstacle route reaches destination");
	auto cornerDefinition = definition;
	cornerDefinition["scenery"] = Json::array({{{"blocksMovement", true}, {"minX", 1}, {"maxX", 2}, {"minZ", 0}, {"maxZ", 1}},
		{{"blocksMovement", true}, {"minX", 0}, {"maxX", 1}, {"minZ", 1}, {"maxZ", 2}}});
	World corner(cornerDefinition, [] { return "navigation-test-token"; }); join(corner);
	check(move(corner, 1.5, 1.5), "alternate route around closed diagonal exists");
	corner.Tick();
	check(position(corner).x <= .5 || position(corner).z <= .5, "diagonal cannot squeeze between touching obstacle corners");
	for (int tick = 0; tick < 160; ++tick) { corner.Tick(); check(corner.IsWalkable(position(corner)), "corner detour keeps continuous clearance"); }
	check(std::hypot(position(corner).x - 1.5, position(corner).z - 1.5) < 1e-8, "corner detour arrives");
	definition["resources"] = Json::array({{{"id", 1}, {"kind", "tree"}, {"x", -3.5}, {"z", .5}, {"capacity", 5}, {"respawnSeconds", 12}}});
	World resource(definition, [] { return "navigation-test-token"; }); join(resource);
	check(!resource.IsWalkable({-3.5, .5}), "resource cores are solid");
	check(resource.Handle(1, R"({"v":1,"type":"gather","seq":1,"target":1})").accepted, "solid resource remains interactable");
	for (int tick = 0; tick < 100; ++tick) { resource.Tick(); }
	bool gathered = false;
	for (const auto& item : resource.Snapshot(1)["players"][0]["inventory"]) { if (item["item"] == "log" && item["count"].get<int>() > 0) { gathered = true; } }
	check(gathered && resource.IsWalkable(position(resource)), "gather approaches solid core without entering it");
	auto endpointDefinition = definition;
	endpointDefinition["resources"] = Json::array();
	endpointDefinition["scenery"] = Json::array({{{"blocksMovement", true}, {"x", 2.2}, {"z", 2.2}, {"radius", .25}}});
	World endpoint(endpointDefinition, [] { return "navigation-test-token"; }); join(endpoint);
	check(endpoint.IsWalkable({2.95, 2.95}) && !endpoint.IsWalkable({2.5, 2.5}), "off-center destination is clear while its cell center is blocked");
	check(move(endpoint, 2.95, 2.95), "clear exact destination must remain reachable in a center-blocked cell");
	for (int tick = 0; tick < 100; ++tick) { endpoint.Tick(); check(endpoint.IsWalkable(position(endpoint)), "off-center approach remains continuously clear"); }
	check(std::hypot(position(endpoint).x - 2.95, position(endpoint).z - 2.95) < 1e-8, "off-center destination arrives exactly");
	// Reuse one world's cached edges across exact endpoints and actual starts in
	// a blocked-centre cell. Different connectors must never inherit one another.
	int sequence = 1;
	for (const Point destination : {Point{.5, .5}, Point{2.95, 2.05}, Point{-5.35, 3.15}, Point{2.95, 2.95}, Point{.5, .5}, Point{2.95, 2.05}})
	{
		check(endpoint.IsWalkable(destination), "cache reuse endpoint is analytically clear");
		check(endpoint.Handle(1, Json{{"v", 1}, {"type", "move"}, {"seq", ++sequence}, {"x", destination.x}, {"z", destination.z}}.dump()).accepted, "reused cache preserves arbitrary endpoint and off-grid start connectors");
		Point previous = position(endpoint);
		for (int tick = 0; tick < 220; ++tick)
		{
			endpoint.Tick(); const Point current = position(endpoint);
			check(endpoint.IsWalkable(current), "reused connector route stays clear");
			check(std::hypot(current.x - previous.x, current.z - previous.z) <= 2.6 / World::kRate + 1e-8, "reused connector route keeps authoritative speed");
			previous = current;
		}
		check(std::hypot(position(endpoint).x - destination.x, position(endpoint).z - destination.z) < 1e-8, "reused connector route reaches exact coordinate");
	}
	// Raw lattice centres stairstep around scenery and hook beside the goal; the
	// walked route should only turn where the wall end forces it.
	auto pulledDefinition = endpointDefinition;
	pulledDefinition["scenery"] = Json::array({{{"blocksMovement", true}, {"minX", 1}, {"maxX", 2}, {"minZ", -10}, {"maxZ", 3}}});
	World pulled(pulledDefinition, [] { return "navigation-test-token"; }); join(pulled);
	check(move(pulled, 4.85, .35), "route around a wall end accepted");
	Point previousStep = position(pulled), previousHeading{0, 0};
	int turns = 0;
	for (int tick = 0; tick < 200; ++tick)
	{
		pulled.Tick(); const Point current = position(pulled);
		const double dx = current.x - previousStep.x, dz = current.z - previousStep.z, length = std::hypot(dx, dz);
		if (length > 1e-9)
		{
			if ((previousHeading.x != 0 || previousHeading.z != 0) && std::abs(dx * previousHeading.z - dz * previousHeading.x) / length > 1e-6) { ++turns; }
			previousHeading = {dx / length, dz / length};
		}
		check(pulled.IsWalkable(current), "pulled route keeps clearance");
		previousStep = current;
	}
	check(std::hypot(position(pulled).x - 4.85, position(pulled).z - .35) < 1e-8, "pulled route arrives exactly");
	check(turns <= 4, "pulled route turns only at the wall end rather than stairstepping");
	// A player already in view stays visible a little past the interest radius, and
	// one outside it only appears once they are properly inside.
	World interest(endpointDefinition, [id = 0]() mutable { return "interest-test-token-" + std::to_string(++id); }); join(interest);
	check(interest.Handle(2, R"({"v":1,"type":"hello","name":"Far","resume":""})").accepted, "second interest player joins");
	auto walkSecond = [&](double x, int seq)
	{
		check(interest.Handle(2, Json{{"v", 1}, {"type", "move"}, {"seq", seq}, {"x", x}, {"z", .5}}.dump()).accepted, "interest walk accepted");
		for (int tick = 0; tick < 80; ++tick) { interest.Tick(); }
		return interest.Snapshot(1, 3.5)["players"].size();
	};
	check(walkSecond(-2.5, 1) == 2, "player inside the interest radius is shown");
	check(walkSecond(-5.5, 2) == 2, "shown player just past the radius stays visible");
	check(walkSecond(-8.5, 3) == 1, "player well past the radius drops out");
	check(walkSecond(-5.5, 4) == 1, "unshown player just past the radius stays hidden");
	check(walkSecond(-2.5, 5) == 2, "player walking back inside the radius reappears");
	// A standing player who comes into view faces the way they last walked (+x here), not north
	double arrivedFacing = -1;
	for (const Json& player : interest.Snapshot(1, 3.5)["players"]) { if (player["name"] == "Far") { arrivedFacing = player["facing"]; } }
	check(std::abs(arrivedFacing - 90) < .5, "arriving player keeps their last walking direction");
	// Search-local costs and parents must also reset after an exhaustive failure.
	auto sealedDefinition = endpointDefinition;
	sealedDefinition["scenery"] = Json::array({{{"blocksMovement", true}, {"minX", 1}, {"maxX", 2}, {"minZ", -10}, {"maxZ", 10}}});
	World sealed(sealedDefinition, [] { return "navigation-test-token"; }); join(sealed);
	check(!move(sealed, 7.5, 4.5), "sealed wall has no route to the opposite side");
	check(sealed.Handle(1, Json{{"v", 1}, {"type", "move"}, {"seq", 2}, {"x", -5.35}, {"z", 3.15}}.dump()).accepted, "failed search cannot contaminate the next reachable route");
	for (int tick = 0; tick < 120; ++tick) { sealed.Tick(); check(sealed.IsWalkable(position(sealed)), "route after failure stays clear"); }
	check(std::hypot(position(sealed).x + 5.35, position(sealed).z - 3.15) < 1e-8, "route after failure arrives exactly");
	// Compare the spatial index against an independent full scan, including exact
	// 8m bin boundaries, clearance contacts and obstacles spanning several bins.
	auto indexedDefinition = definition;
	indexedDefinition["resources"] = Json::array();
	indexedDefinition["scenery"] = Json::array({
		{{"blocksMovement", true}, {"x", -2}, {"z", -1}, {"radius", .6}},
		{{"blocksMovement", true}, {"x", 6}, {"z", -4}, {"radius", .4}},
		{{"blocksMovement", true}, {"minX", -2}, {"maxX", -1}, {"minZ", 2}, {"maxZ", 3}},
		{{"blocksMovement", true}, {"minX", -8}, {"maxX", 8}, {"minZ", 5}, {"maxZ", 5.25}},
		{{"blocksMovement", true}, {"x", -10.5}, {"z", 0}, {"radius", .5}}
	});
	World indexed(indexedDefinition, [] { return "navigation-test-token"; });
	auto naive = [&](Point point)
	{
		if (point.x < -10 || point.x >= 10 || point.z < -10 || point.z >= 10) { return false; }
		for (const auto& obstacle : indexedDefinition.at("scenery"))
		{
			if (obstacle.contains("minX"))
			{
				if (point.x >= obstacle.at("minX").get<double>() - .22 && point.x <= obstacle.at("maxX").get<double>() + .22
					&& point.z >= obstacle.at("minZ").get<double>() - .22 && point.z <= obstacle.at("maxZ").get<double>() + .22) { return false; }
			}
			else if (std::hypot(point.x - obstacle.at("x").get<double>(), point.z - obstacle.at("z").get<double>()) <= obstacle.at("radius").get<double>() + .22) { return false; }
		}
		return true;
	};
	for (int x = -81; x <= 81; ++x)
	{
		for (int z = -81; z <= 81; ++z)
		{
			const Point point{x / 8.0, z / 8.0};
			check(indexed.IsWalkable(point) == naive(point), "binned collision matches independent full-scan oracle");
		}
	}
	for (Point point : {Point{-2 - .82, -1}, Point{6 + .62, -4}, Point{-2.22, 2.5}, Point{8.22, 5.1}, Point{-2, 6}, Point{6, -2}})
	{
		check(indexed.IsWalkable(point) == naive(point), "bin boundaries and exact clearance contacts preserve analytic collision");
	}
}
