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
	definition["water"] = Json::array();
	definition["scenery"] = Json::array();
	definition["resources"] = Json::array();
	definition["spawn"] = {{"x", .5}, {"z", .5}};
	definition["guide"]["x"] = -7.5; definition["guide"]["z"] = -7.5;
	definition["slime"]["x"] = 7.5; definition["slime"]["z"] = 7.5;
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
}
