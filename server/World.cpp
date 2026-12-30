#include "World.hpp"

#include <algorithm>
#include <cmath>
#include <numbers>
#include <limits>
#include <queue>
#include <set>
#include <stdexcept>

namespace willowmere
{
	std::string SecureToken();
	namespace
	{
		constexpr double kReach = 1.6;
		constexpr int kHearth = 605;
		constexpr double kStep = 2.6 / World::kRate;
		constexpr double kPlayerClearance = .22;
		constexpr double kInterestHysteresis = 4;
		constexpr double kSlamRadius = 1.8;
		constexpr std::uint64_t kSlamWindupTicks = World::kRate * 6 / 5;
		double Distance(Point a, Point b) { return std::hypot(a.x - b.x, a.z - b.z); }
		Point Position(const Json& value) { return {value.at("x").get<double>(), value.at("z").get<double>()}; }
		bool Keys(const Json& packet, std::initializer_list<std::string_view> allowed)
		{
			if (packet.size() != allowed.size()) { return false; }
			for (const auto& key : allowed) { if (!packet.contains(std::string(key))) { return false; } }
			return true;
		}
		bool Integer(const Json& value) { return value.is_number_integer() && !value.is_boolean(); }
		bool StableStoryId(const std::string& value)
		{
			return !value.empty() && value.size() <= 32 && value != "complete"
				&& std::all_of(value.begin(), value.end(), [](unsigned char c) { return (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-'; });
		}
		bool AuthoredText(const std::string& value, std::size_t maximum)
		{
			return !value.empty() && value.size() <= maximum && std::none_of(value.begin(), value.end(), [](unsigned char c) { return c < 32 || c == 127; });
		}
		int AuthoredCount(const Json& value, int minimum, int maximum)
		{
			if (!Integer(value) || (!value.is_number_unsigned() && value.get<std::int64_t>() < 0) || value.get<std::uint64_t>() < static_cast<std::uint64_t>(minimum) || value.get<std::uint64_t>() > static_cast<std::uint64_t>(maximum)) { throw std::runtime_error("Invalid authored count"); }
			return value.get<int>();
		}
		std::uint32_t ReadResourceRevision(const Json& object, const char* field)
		{
			if (!object.contains(field)) { return 1; }
			const auto& value = object.at(field);
			if (!Integer(value) || (!value.is_number_unsigned() && value.get<std::int64_t>() < 1) || value.get<std::uint64_t>() > 1000000 || value == 0)
			{
				throw std::runtime_error(std::string("Invalid authored resource revision: ") + field);
			}
			return value.get<std::uint32_t>();
		}
		// Resource kind -> the tool that works it and the skill it trains.
		struct Craft { const char* tool; const char* skill; };
		const std::map<std::string, Craft>& Crafts()
		{
			static const std::map<std::string, Craft> crafts{{"tree", {"axe", "woodcutting"}}, {"ore", {"pickaxe", "mining"}}, {"fish", {"rod", "fishing"}}};
			return crafts;
		}
		std::string SkillName(std::string id)
		{
			if (!id.empty()) { id[0] = static_cast<char>(id[0] - 'a' + 'A'); }
			return id;
		}
		bool SlotIndex(const Json& value) { return Integer(value) && (value.is_number_unsigned() || value.get<std::int64_t>() >= 0) && value.get<std::uint64_t>() < 28; }
		bool ItemKeys(const Json& packet, std::initializer_list<std::string_view> required)
		{
			if (!packet.contains("slot")) { return Keys(packet, required); }
			if (packet.size() != required.size() + 1 || !SlotIndex(packet.at("slot"))) { return false; }
			for (const auto key : required) { if (!packet.contains(std::string(key))) { return false; } }
			return true;
		}
	}

	World::World(Json definition, TokenFactory factory) : m_definition(std::move(definition)), m_token_factory(factory ? std::move(factory) : SecureToken)
	{
		if (m_definition.at("version") != 1) { throw std::runtime_error("Unsupported world version"); }
		if (!m_definition.at("items").is_array() || m_definition.at("items").size() > 256) { throw std::runtime_error("Invalid item catalog"); }
		for (const auto& value : m_definition.at("items"))
		{
			const auto id = value.at("id").get<std::string>();
			Item item;
			if (!value.at("stackable").is_boolean() || !Integer(value.at("attackDamage")) || !Integer(value.at("value"))) { throw std::runtime_error("Invalid item metadata"); }
			item.name = value.at("name"); item.stackable = value.at("stackable"); item.equipmentSlot = value.at("equipmentSlot"); item.attackDamage = value.at("attackDamage"); item.tool = value.at("tool");
			if (value.contains("requiredCombatLevel"))
			{
				if (!Integer(value.at("requiredCombatLevel")) || value.at("requiredCombatLevel").get<std::int64_t>() < 1 || value.at("requiredCombatLevel").get<std::uint64_t>() > kMaximumLevel) { throw std::runtime_error("Invalid item combat requirement"); }
				item.requiredCombatLevel = value.at("requiredCombatLevel");
			}
			const double weight = value.at("weight").get<double>();
			if (value.contains("block")) { item.block = AuthoredCount(value.at("block"), 0, 75); }
			if (value.contains("heal")) { item.heal = AuthoredCount(value.at("heal"), 1, 100); }
			if (value.contains("ammo")) { item.ammo = value.at("ammo").get<bool>(); }
			if (value.contains("tier")) { item.tier = AuthoredCount(value.at("tier"), 0, 5); }
			if (value.contains("attackTicks")) { item.attackTicks = AuthoredCount(value.at("attackTicks"), 16, 64); }
			item.style = value.value("attackStyle", item.tool == "axe" || item.tool == "pickaxe" ? item.tool : std::string("sword"));
			if (item.style != "sword" && item.style != "axe" && item.style != "pickaxe" && item.style != "bow") { throw std::runtime_error("Invalid item attack style"); }
			if (id.empty() || id.size() > 64 || (item.equipmentSlot != "" && !EquipmentSlot(item.equipmentSlot)) || item.attackDamage < 0 || item.attackDamage > 100
			    || (item.tool != "" && item.tool != "axe" && item.tool != "pickaxe" && item.tool != "rod" && item.tool != "knife" && item.tool != "needle" && item.tool != "tinderbox") || !std::isfinite(weight) || weight < 0 || weight > 1000
			    || value.at("value").get<std::int64_t>() < 0 || value.at("value").get<std::uint64_t>() > 1000000
			    || value.at("name").get<std::string>().empty() || value.at("description").get<std::string>().empty() || value.at("icon").get<std::string>().empty()
			    || !m_items.emplace(id, std::move(item)).second) { throw std::runtime_error("Invalid item definition"); }
		}
		for (const auto* id : {"log", "ore", "coin", "bronze_axe", "bronze_pickaxe", "bronze_sword"})
		{
			if (!m_items.contains(id)) { throw std::runtime_error("Required item missing from catalog"); }
		}
		if (m_definition.contains("progression"))
		{
			const auto& progression = m_definition.at("progression");
			if (progression.at("maxLevel") != kMaximumLevel || progression.at("combatBonusEveryLevels") != 2 || !progression.at("xpThresholds").is_array() || progression.at("xpThresholds").size() != kMaximumLevel
				|| !progression.at("skills").is_array() || progression.at("skills").size() != kSkillIds.size()) { throw std::runtime_error("Invalid skill progression"); }
			for (int i = 0; i < kMaximumLevel; ++i)
			{
				if (!Integer(progression.at("xpThresholds")[i]) || progression.at("xpThresholds")[i] != XpForLevel(i + 1)) { throw std::runtime_error("Invalid skill threshold"); }
			}
			std::set<std::string> skillIds;
			for (const auto& skill : progression.at("skills"))
			{
				const auto id = skill.at("id").get<std::string>();
				if (!EmptySkills().contains(id) || !skillIds.insert(id).second || !skill.at("name").is_string() || skill.at("name").get<std::string>().empty()
					|| !skill.at("unlocks").is_array()) { throw std::runtime_error("Invalid skill metadata"); }
				for (const auto& unlock : skill.at("unlocks"))
				{
					if (!Integer(unlock.at("level")) || unlock.at("level").get<std::int64_t>() < 1 || unlock.at("level").get<std::uint64_t>() > kMaximumLevel || !unlock.at("label").is_string() || unlock.at("label").get<std::string>().empty()) { throw std::runtime_error("Invalid skill unlock"); }
				}
			}
		}
		const auto& gathering = m_definition.at("gathering");
		if (!gathering.is_array() || gathering.empty() || gathering.size() > 32) { throw std::runtime_error("Invalid gathering catalog"); }
		for (const auto& value : gathering)
		{
			if (!Keys(value, {"kind", "tier", "item", "level", "toolTier", "xp", "ticks"})) { throw std::runtime_error("Invalid gathering fields"); }
			GatherRule rule{value.at("kind").get<std::string>(), AuthoredCount(value.at("tier"), 1, 5), value.at("item").get<std::string>(),
				AuthoredCount(value.at("level"), 1, kMaximumLevel), AuthoredCount(value.at("toolTier"), 0, 5), AuthoredCount(value.at("xp"), 1, 1000), AuthoredCount(value.at("ticks"), 1, 1200)};
			if (!Crafts().contains(rule.kind) || !m_items.contains(rule.item)
				|| std::any_of(m_gathering.begin(), m_gathering.end(), [&](const GatherRule& other) { return other.kind == rule.kind && other.tier == rule.tier; })) { throw std::runtime_error("Invalid gathering rule"); }
			m_gathering.push_back(std::move(rule));
		}
		const auto& bounds = m_definition.at("bounds");
		const double cell = bounds.at("cellSize");
		const double width = bounds.at("maxX").get<double>() - bounds.at("minX").get<double>();
		const double depth = bounds.at("maxZ").get<double>() - bounds.at("minZ").get<double>();
		if (!std::isfinite(bounds.at("minX").get<double>()) || !std::isfinite(bounds.at("minZ").get<double>()) || !std::isfinite(cell) || cell <= 0
		    || !std::isfinite(width) || !std::isfinite(depth) || width <= 0 || depth <= 0 || width / cell > 256 || depth / cell > 256
		    || std::abs(width / cell - std::round(width / cell)) > 1e-9 || std::abs(depth / cell - std::round(depth / cell)) > 1e-9)
		{
			throw std::runtime_error("World grid must fit within 256 by 256 cells");
		}
		m_resource_revision = ReadResourceRevision(m_definition, "resourceRevision");
		if (m_definition.contains("retiredResources"))
		{
			for (const auto& id : m_definition.at("retiredResources")) { m_retired_resources.insert(AuthoredCount(id, 1, 1000000)); }
			for (const auto& value : m_definition.at("resources")) { if (m_retired_resources.contains(value.at("id").get<int>())) { throw std::runtime_error("Retired resource is still in the world"); } }
		}
		if (!m_definition.contains("water")) { m_definition["water"] = Json::array(); }
		const auto& water = m_definition.at("water");
		if (!water.is_array() || water.size() > 256) { throw std::runtime_error("Invalid water collection"); }
		std::set<int> waterIds;
		for (const auto& rectangle : water)
		{
			if (!rectangle.is_object() || !Keys(rectangle, {"id", "name", "minX", "maxX", "minZ", "maxZ"}) || !Integer(rectangle.at("id"))
			    || rectangle.at("id").get<std::int64_t>() < 1 || rectangle.at("id").get<std::uint64_t>() > 1000000 || !rectangle.at("name").is_string()
			    || rectangle.at("name").get<std::string>().empty() || rectangle.at("name").get<std::string>().size() > 128 || !waterIds.insert(rectangle.at("id").get<int>()).second)
			{
				throw std::runtime_error("Invalid water identity");
			}
			for (const auto* field : {"minX", "maxX", "minZ", "maxZ"})
			{
				if (!rectangle.at(field).is_number() || !std::isfinite(rectangle.at(field).get<double>())) { throw std::runtime_error("Invalid water coordinate"); }
				const double coordinate = rectangle.at(field), origin = bounds.at(field[3] == 'X' ? "minX" : "minZ");
				if (std::abs((coordinate - origin) / cell - std::round((coordinate - origin) / cell)) > 1e-9) { throw std::runtime_error("Water boundaries must align to the navigation grid"); }
			}
			if (rectangle.at("minX").get<double>() >= rectangle.at("maxX").get<double>() || rectangle.at("minZ").get<double>() >= rectangle.at("maxZ").get<double>()
			    || rectangle.at("minX").get<double>() < bounds.at("minX").get<double>() || rectangle.at("maxX").get<double>() > bounds.at("maxX").get<double>()
			    || rectangle.at("minZ").get<double>() < bounds.at("minZ").get<double>() || rectangle.at("maxZ").get<double>() > bounds.at("maxZ").get<double>())
			{
				throw std::runtime_error("Water rectangle must be ordered and within world bounds");
			}
		}
		// Parse collision once; path searches must not repeatedly traverse JSON metadata.
		auto rectangle = [&](const Json& value)
		{
			NavigationObstacle obstacle;
			obstacle.minimum = {value.at("minX"), value.at("minZ")};
			obstacle.maximum = {value.at("maxX"), value.at("maxZ")};
			if (!std::isfinite(obstacle.minimum.x) || !std::isfinite(obstacle.minimum.z) || !std::isfinite(obstacle.maximum.x) || !std::isfinite(obstacle.maximum.z)
				|| obstacle.minimum.x >= obstacle.maximum.x || obstacle.minimum.z >= obstacle.maximum.z) { throw std::runtime_error("Invalid collision rectangle"); }
			m_obstacles.push_back(obstacle);
		};
		for (const auto* collection : {"buildings", "water"})
		{
			if (!m_definition.at(collection).is_array() || m_definition.at(collection).size() > 256) { throw std::runtime_error("Invalid collision collection"); }
			for (const auto& value : m_definition.at(collection))
			{
				if (std::string_view(collection) != "buildings" || !value.value("enterable", false)) { rectangle(value); continue; }
				m_has_interiors = true;
				const double minX = value.at("minX"), maxX = value.at("maxX"), minZ = value.at("minZ"), maxZ = value.at("maxZ");
				const double thickness = value.at("wallThickness"), door = value.at("doorWidth");
				const auto facing = value.at("facing").get<std::string>();
				if (!std::isfinite(minX) || !std::isfinite(maxX) || !std::isfinite(minZ) || !std::isfinite(maxZ) || !std::isfinite(thickness) || !std::isfinite(door)
					|| thickness <= 0 || thickness > 1 || maxX - minX <= 2 * thickness || maxZ - minZ <= 2 * thickness || door <= 2 * kPlayerClearance
					|| door >= std::min(maxX - minX, maxZ - minZ) - 2 * thickness || (facing != "north" && facing != "east" && facing != "south" && facing != "west")) { throw std::runtime_error("Invalid enterable building walls"); }
				auto wall = [&](double x0, double x1, double z0, double z1) { rectangle(Json{{"minX",x0},{"maxX",x1},{"minZ",z0},{"maxZ",z1}}); };
				const double middleX = (minX + maxX) * .5, middleZ = (minZ + maxZ) * .5;
				for (const auto* side : {"north", "south"})
				{
					const double z0 = std::string_view(side) == "north" ? maxZ - thickness : minZ;
					if (facing == side) { wall(minX,middleX-door*.5,z0,z0+thickness); wall(middleX+door*.5,maxX,z0,z0+thickness); }
					else { wall(minX,maxX,z0,z0+thickness); }
				}
				for (const auto* side : {"east", "west"})
				{
					const double x0 = std::string_view(side) == "east" ? maxX - thickness : minX;
					if (facing == side) { wall(x0,x0+thickness,minZ,middleZ-door*.5); wall(x0,x0+thickness,middleZ+door*.5,maxZ); }
					else { wall(x0,x0+thickness,minZ,maxZ); }
				}
			}
		}
		auto circle = [&](const Json& value, int id, double radius)
		{
			const auto position = Position(value);
			if (!std::isfinite(position.x) || !std::isfinite(position.z) || !std::isfinite(radius) || radius <= 0 || radius > 20) { throw std::runtime_error("Invalid collision circle"); }
			m_obstacles.push_back({id, position, position, radius});
		};
		if (!m_definition.at("resources").is_array() || m_definition.at("resources").size() > 1024) { throw std::runtime_error("Invalid resource collection"); }
		std::set<int> resourceColliderIds;
		for (const auto& resource : m_definition.at("resources")) { resourceColliderIds.insert(resource.at("id").get<int>()); }
		if (m_definition.contains("scenery"))
		{
			if (!m_definition.at("scenery").is_array() || m_definition.at("scenery").size() > 4096) { throw std::runtime_error("Invalid scenery collection"); }
			for (const auto& value : m_definition.at("scenery"))
			{
				if (!value.value("blocksMovement", false)) { continue; }
				// A promoted tree keeps its scene identity; its resource collider is
				// authoritative and must not be duplicated as an anonymous obstacle.
				if (const auto id = value.find("id"); id != value.end() && id->is_number_integer() && resourceColliderIds.contains(id->get<int>())) { continue; }
				if (value.contains("minX")) { rectangle(value); }
				else { circle(value, 0, value.value("radius", .5)); }
			}
		}
		for (const auto& value : m_definition.at("resources")) { if (value.at("kind") == "fish") { continue; } circle(value, value.at("id"), value.value("collisionRadius", .45)); }
		BuildObstacleBins();
		m_spawn = Position(m_definition.at("spawn"));
		m_guide = Position(m_definition.at("guide"));
		m_guide_id = m_definition.at("guide").at("id");
		if (m_definition.contains("shop"))
		{
			const auto& shop = m_definition.at("shop");
			if (!Keys(shop, {"npc", "stock"}) || !Integer(shop.at("npc")) || shop.at("npc") != m_guide_id || !shop.at("stock").is_array() || shop.at("stock").size() > 128) { throw std::runtime_error("Invalid supply shop"); }
			for (const auto& stock : shop.at("stock"))
			{
				if (!Keys(stock, {"item", "price"}) || !stock.at("item").is_string() || !Integer(stock.at("price"))) { throw std::runtime_error("Invalid shop stock"); }
				const auto item = stock.at("item").get<std::string>(); const auto& price = stock.at("price");
				if (!m_items.contains(item) || (!price.is_number_unsigned() && price.get<std::int64_t>() < 1) || price.get<std::uint64_t>() > 1000000 || !m_shop_stock.emplace(item, price.get<int>()).second) { throw std::runtime_error("Invalid shop price or item"); }
			}
		}
		std::set<int> ids{m_guide_id};
		if (m_definition.contains("residents"))
		{
			const auto& residents = m_definition.at("residents");
			if (!residents.is_array() || residents.size() > 64) { throw std::runtime_error("Invalid residents"); }
			for (const auto& value : residents)
			{
				if (!Integer(value.at("id")) || value.at("id").get<std::int64_t>() < 1 || value.at("id").get<std::uint64_t>() > 1000000) { throw std::runtime_error("Invalid resident ID"); }
				const int id = value.at("id"); Resident resident;
				resident.position=Position(value);resident.name=value.at("name").get<std::string>();resident.dialogue=value.at("dialogue").get<std::string>();
				if (!ids.insert(id).second || !std::isfinite(resident.position.x) || !std::isfinite(resident.position.z) || !IsWalkable(resident.position) || FindPath(m_spawn,resident.position,kReach).empty()
					|| resident.name.empty() || resident.name.size() > 64 || resident.dialogue.empty() || resident.dialogue.size() > 256 || !ValidAppearance(value.at("appearance"))) { throw std::runtime_error("Invalid resident definition"); }
				ConfigureResident(resident, value);
				m_residents.emplace(id,std::move(resident));
			}
		}
		for (const auto& value : m_definition.at("resources"))
		{
			Resource resource;
			resource.id = value.at("id");
			resource.introducedRevision = ReadResourceRevision(value, "introducedResourceRevision");
			if (resource.introducedRevision > m_resource_revision) { throw std::runtime_error("Resource introduction exceeds authored resource revision"); }
			resource.kind = value.at("kind");
			const int tier = value.contains("tier") ? AuthoredCount(value.at("tier"), 1, 5) : 1;
			const auto rule = std::find_if(m_gathering.begin(), m_gathering.end(), [&](const GatherRule& entry) { return entry.kind == resource.kind && entry.tier == tier; });
			if (rule == m_gathering.end()) { throw std::runtime_error("Resource has no gathering rule: " + std::to_string(resource.id)); }
			resource.rule = static_cast<std::size_t>(rule - m_gathering.begin());
			const bool fish = resource.kind == "fish";
			resource.name = value.value("name", resource.kind == "tree" ? std::string("Willow tree") : m_items.at(rule->item).name);
			resource.harvestTree = value.value("harvestTree", false);
			resource.reach = resource.harvestTree ? std::max(kReach, value.value("collisionRadius", .45) + kPlayerClearance + .15) : fish ? 2.4 : kReach;
			resource.position = Position(value);
			resource.capacity = resource.remaining = value.at("capacity");
			const auto seconds = value.at("respawnSeconds").get<int>();
			if (resource.id <= 0 || !ids.insert(resource.id).second || (!fish && !IsClear(resource.position, resource.id)) || !std::isfinite(resource.position.x) || !std::isfinite(resource.position.z) || resource.capacity < 1 || resource.capacity > 100 || seconds < 1 || seconds > 3600)
			{
				throw std::runtime_error("Invalid resource definition: " + std::to_string(resource.id));
			}
			resource.respawnTicks = static_cast<std::uint64_t>(seconds) * kRate;
			m_resources.push_back(std::move(resource));
		}
		if (!IsWalkable(m_spawn) || !IsWalkable(m_guide)) { throw std::runtime_error("Invalid actor definition"); }
		m_enemies.push_back(ReadEnemy(m_definition.at("slime")));
		if (m_definition.contains("enemies"))
		{
			if (!m_definition.at("enemies").is_array() || m_definition.at("enemies").size() > 64) { throw std::runtime_error("Invalid enemies"); }
			for (const auto& value : m_definition.at("enemies")) { m_enemies.push_back(ReadEnemy(value)); }
		}
		for (const auto& enemy : m_enemies) { if (!ids.insert(enemy.id).second) { throw std::runtime_error("Duplicate enemy ID"); } }
		if (m_definition.contains("stations"))
		{
			const auto& stations = m_definition.at("stations");
			if (!stations.is_array() || stations.size() < 4 || stations.size() > 16) { throw std::runtime_error("Invalid stations"); }
			for (const auto& station : stations)
			{
				const int id = station.at("id"); const auto point = Position(station);
				const std::map<int, std::string> kinds{{601,"furnace"},{602,"anvil"},{603,"baker"},{604,"contract"},{605,"hearth"},{606,"tannery"}};
				if (!kinds.contains(id) || station.at("kind") != kinds.at(id) || !ids.insert(id).second || !std::isfinite(point.x) || !std::isfinite(point.z) || FindPath(m_spawn, point, kReach).empty()) { throw std::runtime_error("Invalid station definition"); }
				m_stations.emplace(id, point);
			}
			for (const auto* item : {"copper_bar", "copper_sword", "bread"}) { if (!m_items.contains(item)) { throw std::runtime_error("Missing adventure item"); } }
		}
		if (m_definition.contains("warden"))
		{
			const auto& value = m_definition.at("warden");
			m_warden = ReadEnemy(value);
			if (m_warden.id != 202 || !ids.insert(m_warden.id).second || !m_warden.drops.empty()) { throw std::runtime_error("Invalid Warden definition"); }
			m_has_warden = true;
		}

		if (m_definition.contains("recipes"))
		{
			const auto& recipes = m_definition.at("recipes");
			if (!recipes.is_array() || recipes.size() > 256) { throw std::runtime_error("Invalid work recipes"); }
			for (const auto& value : recipes)
			{
				// Target zero is work done from the bag with a carried tool; lighting a fire leaves no item behind.
				const bool hands = value.at("target") == 0, fire = hands && value.contains("fireSeconds");
				if (!(fire ? Keys(value, {"id", "command", "target", "tool", "name", "requiredSkill", "requiredLevel", "requiredAdventureStage", "inputs", "fireSeconds", "xp", "seconds"})
					: hands ? Keys(value, {"id", "command", "target", "tool", "name", "requiredSkill", "requiredLevel", "requiredAdventureStage", "inputs", "output", "xp", "seconds"})
					: Keys(value, {"id", "command", "target", "name", "requiredSkill", "requiredLevel", "requiredAdventureStage", "inputs", "output", "xp", "seconds"}))) { throw std::runtime_error("Invalid recipe fields"); }
				const auto id = value.at("id").get<std::string>();
				Recipe recipe;
				recipe.command = value.at("command").get<std::string>();
				for (const auto* field : {"target", "requiredLevel", "requiredAdventureStage", "xp", "seconds"})
				{
					if (!Integer(value.at(field)) || value.at(field).get<std::int64_t>() < 0 || value.at(field).get<std::uint64_t>() > 1000000) { throw std::runtime_error("Invalid recipe integer"); }
				}
				recipe.target = value.at("target"); recipe.name = value.at("name"); recipe.skill = value.at("requiredSkill"); recipe.level = value.at("requiredLevel");
				recipe.adventureStage = value.at("requiredAdventureStage"); recipe.xp = value.at("xp"); recipe.seconds = value.at("seconds");
				if (id.empty() || id.size() > 64 || std::any_of(id.begin(), id.end(), [](unsigned char c) { return !(c >= 'a' && c <= 'z') && c != '_' && !(c >= '0' && c <= '9'); })
					|| (hands ? recipe.command != "work" : !m_stations.contains(recipe.target)) || recipe.target == 603
					|| (recipe.command != "interact" && recipe.command != "work") || (recipe.command == "interact" && recipe.target == 604)
					|| !AuthoredText(recipe.name, 128) || std::find(kSkillIds.begin(), kSkillIds.end(), recipe.skill) == kSkillIds.end() || recipe.level < 1 || recipe.level > kMaximumLevel || recipe.adventureStage > 4 || recipe.seconds < 1 || recipe.seconds > 60
					|| !value.at("inputs").is_object() || value.at("inputs").empty() || value.at("inputs").size() > 16 || (!fire && !Keys(value.at("output"), {"item", "count"}))) { throw std::runtime_error("Invalid work recipe"); }
				for (auto input = value.at("inputs").begin(); input != value.at("inputs").end(); ++input)
				{
					if (!m_items.contains(input.key()) || !Integer(input.value()) || input.value().get<std::int64_t>() < 1 || input.value().get<std::uint64_t>() > 1000000) { throw std::runtime_error("Invalid recipe input"); }
					recipe.inputs.emplace(input.key(), input.value().get<int>());
				}
				if (hands)
				{
					recipe.tool = value.at("tool").get<std::string>();
					if (std::none_of(m_items.begin(), m_items.end(), [&](const auto& item) { return !recipe.tool.empty() && item.second.tool == recipe.tool; })) { throw std::runtime_error("Invalid recipe tool"); }
				}
				if (fire) { recipe.fireSeconds = AuthoredCount(value.at("fireSeconds"), 1, 600); }
				else
				{
					recipe.output = value.at("output").at("item"); const auto& count = value.at("output").at("count");
					if (!m_items.contains(recipe.output) || !Integer(count) || count.get<std::int64_t>() < 1 || count.get<std::uint64_t>() > 1000000) { throw std::runtime_error("Invalid recipe output"); }
					recipe.count = count;
				}
				if (recipe.command == "interact" && !m_default_recipes.emplace(recipe.target, id).second) { throw std::runtime_error("Duplicate default station recipe"); }
				if (!m_recipes.emplace(id, std::move(recipe)).second) { throw std::runtime_error("Duplicate work recipe"); }
			}
		}
		for (const int target : {601, 602, 605, 606})
		{
			if (m_stations.contains(target) && !m_default_recipes.contains(target)) { throw std::runtime_error("Missing default station recipe"); }
		}
		std::set<int> proxyIds;
		for (const auto& scenery : m_definition.value("scenery", Json::array()))
		{
			if (!scenery.contains("interactionTarget")) { continue; }
			const int id = AuthoredCount(scenery.at("id"), 1, 1000000);
			const int target = AuthoredCount(scenery.at("interactionTarget"), 1, 1000000);
			if (!proxyIds.insert(id).second || !m_default_recipes.contains(target) || (m_stations.contains(id) && id != target)) { throw std::runtime_error("Invalid station interaction alias"); }
		}
		ReadLocalStories();
		UpdateResidents();
	}

	void World::ConfigureResident(Resident& resident, const Json& value)
	{
		if (!value.contains("routine")) { return; }
		const auto& routine = value.at("routine");
		if (!routine.is_array() || routine.empty() || routine.size() > 6) { throw std::runtime_error("Invalid resident routine"); }
		for (const auto& entry : routine)
		{
			if (!(entry.contains("kind") ? Keys(entry, {"x", "z", "seconds", "activity", "kind"}) : Keys(entry, {"x", "z", "seconds", "activity"}))) { throw std::runtime_error("Invalid routine fields"); }
			ResidentStop stop;
			stop.position = Position(entry);
			stop.dwellTicks = static_cast<std::uint64_t>(AuthoredCount(entry.at("seconds"), 1, 3600)) * kRate;
			stop.activity = entry.at("activity").get<std::string>();
			stop.kind = entry.value("kind", std::string{});
			if (!std::isfinite(stop.position.x) || !std::isfinite(stop.position.z) || !IsWalkable(stop.position)
				|| (stop.activity != "idle" && stop.activity != "work" && stop.activity != "gather")
				|| (!stop.kind.empty() && stop.kind != "tree" && stop.kind != "ore" && stop.kind != "smith")) { throw std::runtime_error("Invalid routine stop"); }
			if (stop.activity == "gather" && stop.kind.empty()) { stop.kind = "tree"; }
			if (!IsWalkable(stop.position) || FindPath(m_spawn, stop.position, kReach).empty()) { throw std::runtime_error("Unreachable routine stop"); }
			resident.routine.push_back(std::move(stop));
		}
		std::size_t points = 0;
		for (std::size_t i = 0; i < resident.routine.size(); ++i)
		{
			auto& stop = resident.routine[i];
			const auto destination = resident.routine[(i + 1) % resident.routine.size()].position;
			stop.path = FindPath(stop.position, destination, 0);
			points += stop.path.size();
			if (stop.path.empty() || points > 8192) { throw std::runtime_error("Unreachable or oversized resident routine"); }
			stop.distances.push_back(0);
			for (std::size_t p = 1; p < stop.path.size(); ++p) { stop.distances.push_back(stop.distances.back() + Distance(stop.path[p - 1], stop.path[p])); }
			stop.travelTicks = static_cast<std::uint64_t>(std::ceil(stop.distances.back() / (1.3 / kRate)));
			resident.cycleTicks += stop.dwellTicks + stop.travelTicks;
		}
	}

	void World::ReadLocalStories()
	{
		if (!m_definition.contains("localStories")) { return; }
		const auto& stories = m_definition.at("localStories");
		if (!stories.is_array() || stories.size() > 8) { throw std::runtime_error("Invalid local stories"); }
		for (const auto& entry : stories)
		{
			if (!Keys(entry, {"id", "title", "giver", "intro", "rewardCoins", "rewardXp", "rewardSkill", "steps"})) { throw std::runtime_error("Invalid local story fields"); }
			const auto id = entry.at("id").get<std::string>();
			LocalStory story;
			story.title = entry.at("title").get<std::string>(); story.intro = entry.at("intro").get<std::string>();
			story.giver = AuthoredCount(entry.at("giver"), 1, 1000000);
			story.rewardCoins = AuthoredCount(entry.at("rewardCoins"), 0, 1000000);
			story.rewardXp = AuthoredCount(entry.at("rewardXp"), 0, 1000000);
			story.rewardSkill = entry.at("rewardSkill").get<std::string>();
			if (!StableStoryId(id) || !AuthoredText(story.title, 64) || !AuthoredText(story.intro, 512) || !m_residents.contains(story.giver)
				|| (!story.rewardSkill.empty() && std::find(kSkillIds.begin(), kSkillIds.end(), story.rewardSkill) == kSkillIds.end())
				|| !entry.at("steps").is_array() || entry.at("steps").empty() || entry.at("steps").size() > 8) { throw std::runtime_error("Invalid local story"); }
			std::set<std::string> ids;
			for (const auto& value : entry.at("steps"))
			{
				if (!Keys(value, {"id", "resident", "text", "items"})) { throw std::runtime_error("Invalid story step fields"); }
				StoryStep step;
				step.id = value.at("id").get<std::string>(); step.text = value.at("text").get<std::string>();
				step.resident = AuthoredCount(value.at("resident"), 1, 1000000);
				if (!StableStoryId(step.id) || !ids.insert(step.id).second || !m_residents.contains(step.resident) || !AuthoredText(step.text, 512)
					|| !value.at("items").is_object() || value.at("items").size() > 16) { throw std::runtime_error("Invalid story step"); }
				for (auto item = value.at("items").begin(); item != value.at("items").end(); ++item)
				{
					if (!m_items.contains(item.key())) { throw std::runtime_error("Unknown story item"); }
					step.items.emplace(item.key(), AuthoredCount(item.value(), 1, 1000000));
				}
				story.steps.push_back(std::move(step));
			}
			if (!m_local_stories.emplace(id, std::move(story)).second) { throw std::runtime_error("Duplicate local story ID"); }
		}
	}

	void World::UpdateResidents()
	{
		for (auto& [id, resident] : m_residents)
		{
			if (resident.routine.empty()) { continue; }
			auto phase = (m_tick % resident.cycleTicks + (static_cast<std::uint64_t>(id) * 17) % resident.cycleTicks) % resident.cycleTicks;
			for (const auto& stop : resident.routine)
			{
				if (phase < stop.dwellTicks)
				{
					resident.position = stop.position; resident.action = stop.activity; resident.kind = stop.kind; break;
				}
				phase -= stop.dwellTicks;
				if (phase < stop.travelTicks)
				{
					const double distance = stop.distances.back() * static_cast<double>(phase) / static_cast<double>(stop.travelTicks);
					const auto end = std::upper_bound(stop.distances.begin(), stop.distances.end(), distance);
					const auto index = static_cast<std::size_t>(std::distance(stop.distances.begin(), end));
					const auto& from = stop.path[index - 1]; const auto& to = stop.path[index];
					const double ratio = (distance - stop.distances[index - 1]) / (stop.distances[index] - stop.distances[index - 1]);
					resident.position = {from.x + (to.x - from.x) * ratio, from.z + (to.z - from.z) * ratio};
					resident.action = "walking"; resident.kind.clear(); break;
				}
				phase -= stop.travelTicks;
			}
		}
	}

	std::string World::ResidentDialogue(const Profile& profile, int target) const
	{
		for (const auto& [id, story] : m_local_stories)
		{
			const auto progress = profile.localStories.find(id);
			if (progress != profile.localStories.end() && progress->second == "complete" && story.giver == target) { return "Your help with " + story.title + " is remembered here. " + m_residents.at(target).dialogue; }
		}
		return m_residents.at(target).dialogue;
	}

	void World::OpenConversation(Session& session, int target, const std::string& text) const
	{
		session.conversation = {{"target", target}, {"revision", session.sequence}, {"text", text}};
		session.message = m_residents.at(target).name + ": " + text;
	}

	bool World::CheckStory(const Profile& profile, const std::string& id, const std::string& expected, int& target, std::string& error) const
	{
		const auto found = m_local_stories.find(id);
		if (found == m_local_stories.end()) { error = "Unknown local story"; return false; }
		const auto& story = found->second;
		const auto progress = profile.localStories.find(id);
		const std::string current = progress == profile.localStories.end() ? "" : progress->second;
		if (current != expected || current == "complete") { error = "That story step has already changed"; return false; }
		std::size_t index = 0;
		if (!current.empty())
		{
			while (index < story.steps.size() && story.steps[index].id != current) { ++index; }
			if (index == story.steps.size()) { error = "Unknown story step"; return false; }
		}
		target = current.empty() ? story.giver : story.steps[index].resident;
		if (!current.empty())
		{
			for (const auto& [item, count] : story.steps[index].items)
			{
				const auto owned = profile.inventory.find(item);
				if (owned == profile.inventory.end() || owned->second < count) { error = "Bring the required items before continuing"; return false; }
			}
		}
		return true;
	}

	bool World::StoryExchange(Profile& profile, Session& session, const std::string& id, const std::string& expected, std::string& error)
	{
		int target = 0;
		if (!CheckStory(profile, id, expected, target, error)) { return false; }
		const auto& story = m_local_stories.at(id);
		const auto& current = expected;
		std::size_t index = 0;
		if (!current.empty()) { while (story.steps[index].id != current) { ++index; } }
		if (Distance(profile.position, m_residents.at(target).position) > kReach) { error = "Stand near the resident to continue"; return false; }
		auto replacement = profile;
		std::string receipt;
		if (current.empty())
		{
			replacement.localStories[id] = story.steps.front().id;
			receipt = "I'll count on you. " + story.steps.front().text;
		}
		else
		{
			const auto& step = story.steps[index];
			for (const auto& [item, count] : step.items)
			{
				const auto owned = replacement.inventory.find(item);
				if (owned == replacement.inventory.end() || owned->second < count) { error = "Bring the required items before continuing"; return false; }
			}
			for (const auto& [item, count] : step.items) { replacement.inventory[item] -= count; RemoveBagItems(replacement, item, count); }
			if (index + 1 < story.steps.size())
			{
				replacement.localStories[id] = story.steps[index + 1].id;
				receipt = "Thank you. " + story.steps[index + 1].text;
			}
			else
			{
				if (!RewardCoins(replacement, story.rewardCoins)) { error = "Claim your pending rewards first"; return false; }
				GrantExperience(replacement, story.rewardXp);
				if (!story.rewardSkill.empty()) { GrantSkillExperience(replacement, story.rewardSkill, story.rewardXp); }
				replacement.localStories[id] = "complete";
				receipt = "Completed: " + story.title + ". Reward: " + std::to_string(story.rewardCoins) + " coins / " + std::to_string(story.rewardXp) + " XP.";
			}
		}
		ReconcileBag(replacement); profile = std::move(replacement);
		profile.nextAction = m_tick + kRate; Stop(session); OpenConversation(session, target, receipt); return true;
	}

	std::array<std::string, 28> World::ReconciledBag(const Profile& profile) const
	{
		auto slots = profile.bagSlots;
		std::map<std::string, int> remaining;
		for (const auto& [item, count] : profile.inventory) { remaining[item] = m_items.at(item).stackable ? (count > 0 ? 1 : 0) : count; }
		for (auto& item : slots)
		{
			if (item.empty()) { continue; }
			auto found = remaining.find(item);
			if (found == remaining.end() || found->second <= 0) { item.clear(); }
			else { --found->second; }
		}
		auto next = remaining.begin();
		for (auto& item : slots)
		{
			if (!item.empty()) { continue; }
			while (next != remaining.end() && next->second <= 0) { ++next; }
			if (next == remaining.end()) { break; }
			item = next->first; --next->second;
		}
		return slots;
	}
	void World::ReconcileBag(Profile& profile) const { profile.bagSlots = ReconciledBag(profile); }
	void World::RemoveBagItems(Profile& profile, const std::string& item, int count, int preferred) const
	{
		// Called after aggregate removal. Clear the addressed physical copy first;
		// reconciliation then fills receipts/legacy overflow without moving survivors.
		if (m_items.at(item).stackable && profile.inventory.at(item) > 0) { return; }
		if (m_items.at(item).stackable) { count = 1; }
		if (preferred >= 0 && preferred < 28 && profile.bagSlots[preferred] == item && count > 0) { profile.bagSlots[preferred].clear(); --count; }
		for (auto& slot : profile.bagSlots) { if (count > 0 && slot == item) { slot.clear(); --count; } }
		ReconcileBag(profile);
	}
	int World::SlotsUsed(const Profile& profile) const
	{
		std::int64_t slots = 0;
		for (const auto& [item, count] : profile.inventory) { if (count > 0) { slots += m_items.at(item).stackable ? 1 : count; } }
		return static_cast<int>(std::min<std::int64_t>(slots, std::numeric_limits<int>::max()));
	}
	bool World::CanAdd(const Profile& profile, const std::string& item, int count) const
	{
		const auto found = profile.inventory.find(item);
		const int existing = found == profile.inventory.end() ? 0 : found->second;
		if (count < 1 || count > std::numeric_limits<int>::max() - 100 - existing) { return false; }
		const int addedSlots = m_items.at(item).stackable ? (existing > 0 ? 0 : 1) : count;
		return SlotsUsed(profile) <= 28 - addedSlots;
	}
	int World::BestTool(const Profile& profile, const std::string& tool) const
	{
		int best = -1;
		auto consider = [&](const std::string& id) { const auto& item = m_items.at(id); if (item.tool == tool) { best = std::max(best, item.tier); } };
		for (const auto& [item, count] : profile.inventory) { if (count > 0) { consider(item); } }
		for (const auto& [slot, item] : profile.equipment) { consider(item); }
		return best;
	}
	bool World::CanGather(const Profile& profile, const Resource& resource, std::string& message) const
	{
		const auto& rule = m_gathering[resource.rule]; const auto& craft = Crafts().at(rule.kind);
		const int tool = BestTool(profile, craft.tool);
		const std::string toolName = rule.kind == "fish" ? "fishing rod" : craft.tool;
		if (tool < 0) { message = "You need the correct tool: carry " + std::string(toolName.front() == 'a' ? "an " : "a ") + toolName + "."; return false; }
		if (SkillLevel(profile.skillXp.at(craft.skill)) < rule.level) { message = m_items.at(rule.item).name + " needs " + SkillName(craft.skill) + " level " + std::to_string(rule.level) + "."; return false; }
		if (tool < rule.toolTier) { message = "Your " + toolName + " is too weak for this. Forge a better one."; return false; }
		if (!CanAdd(profile, rule.item, 1)) { message = "Your backpack is full."; return false; }
		return true;
	}
	int World::GatherInterval(const Profile& profile, const Resource& resource) const
	{
		const auto& rule = m_gathering[resource.rule]; const auto& craft = Crafts().at(rule.kind);
		return GatherTicks(rule.ticks, SkillLevel(profile.skillXp.at(craft.skill)) - rule.level, BestTool(profile, craft.tool) - rule.toolTier);
	}
	void World::Eat(Profile& profile, Session& session, const std::string& item, int slot) const
	{
		const int healed = std::min(100 - profile.hp, m_items.at(item).heal);
		--profile.inventory[item]; profile.hp += healed; profile.nextAction = m_tick + kRate;
		RemoveBagItems(profile, item, 1, slot);
		session.message = "Ate " + m_items.at(item).name + ": restored " + std::to_string(healed) + " health.";
	}
	void World::GrantStarter(Profile& profile) const
	{
		if (profile.starterGranted) { return; }
		for (const auto* item : {"bronze_axe", "bronze_pickaxe", "bronze_sword"})
		{
			if (profile.inventory[item] >= std::numeric_limits<int>::max() - 100) { throw std::runtime_error("Starter migration exceeds item limit"); }
			++profile.inventory[item];
		}
		profile.starterGranted = true;
		ReconcileBag(profile);
	}
	bool World::RewardCoins(Profile& profile, int count) const
	{
		if (CanAdd(profile, "coin", count)) { profile.inventory["coin"] += count; ReconcileBag(profile); return true; }
		if (profile.pendingCoins > std::numeric_limits<int>::max() - 100 - count) { return false; }
		profile.pendingCoins += count;
		return true;
	}
	void World::ClaimCoins(Profile& profile) const
	{
		if (profile.pendingCoins > 0 && CanAdd(profile, "coin", profile.pendingCoins))
		{
			profile.inventory["coin"] += profile.pendingCoins; profile.pendingCoins = 0;
			ReconcileBag(profile);
		}
	}
	void World::GrantExperience(Profile& profile, int amount) const
	{
		constexpr int kMaximumExperience = std::numeric_limits<int>::max() - 100;
		profile.xp += std::min(amount, kMaximumExperience - profile.xp);
	}
	void World::GrantSkillExperience(Profile& profile, const std::string& skill, int amount) const
	{
		auto& xp = profile.skillXp.at(skill);
		xp += std::min(amount, kMaximumSkillXp - xp);
	}
	bool World::RecipeUnlocked(const Profile& profile, const Recipe& recipe, std::string& message) const
	{
		if (SkillLevel(profile.skillXp.at(recipe.skill)) < recipe.level) { message = "Requires " + SkillName(recipe.skill) + " level " + std::to_string(recipe.level) + "."; return false; }
		if (profile.adventureStage < recipe.adventureStage) { message = "Requires village protector: finish Elowen's story."; return false; }
		return true;
	}
	bool World::RecipeExchange(Profile& profile, const Recipe& recipe, std::string& message) const
	{
		if (!RecipeUnlocked(profile, recipe, message)) { return false; }
		if (!recipe.tool.empty() && BestTool(profile, recipe.tool) < 0) { message = "You need a " + recipe.tool + " for that. Elowen sells them."; return false; }
		auto replacement = profile;
		for (const auto& [item, count] : recipe.inputs)
		{
			if (replacement.inventory[item] < count) { message = "Missing ingredients for " + recipe.name + "."; return false; }
			replacement.inventory[item] -= count;
		}
		if (recipe.output == "coin")
		{
			if (!RewardCoins(replacement, recipe.count)) { message = "Claim pending coins first."; return false; }
		}
		else if (!recipe.output.empty())
		{
			if (!CanAdd(replacement, recipe.output, recipe.count)) { message = "Your backpack is too full."; return false; }
			replacement.inventory[recipe.output] += recipe.count;
		}
		GrantExperience(replacement, recipe.xp); GrantSkillExperience(replacement, recipe.skill, recipe.xp);
		ReconcileBag(replacement); profile = std::move(replacement);
		message = recipe.fireSeconds > 0 ? "The fire catches and the logs begin to burn." : recipe.command == "interact" ? "Received " + m_items.at(recipe.output).name + "." : "Completed " + recipe.name + "."; return true;
	}

	bool World::FireBlocked(Point position) const
	{
		for (const auto& [id, fire] : m_fires) { if (Distance(fire.position, position) < .9) { return true; } }
		for (const auto& [id, station] : m_stations) { if (Distance(station, position) < 1) { return true; } }
		for (const auto& building : m_definition.at("buildings"))
		{
			if (position.x > building.at("minX").get<double>() && position.x < building.at("maxX").get<double>() && position.z > building.at("minZ").get<double>() && position.z < building.at("maxZ").get<double>()) { return true; }
		}
		return false;
	}
	// Walks to the nearest open ground for the next fire, west first.
	bool World::StepAside(const Profile& profile, Session& session) const
	{
		constexpr std::array<Point, 8> kDirections{{{-1, 0}, {0, 1}, {0, -1}, {1, 0}, {-.7, .7}, {-.7, -.7}, {.7, .7}, {.7, -.7}}};
		for (const double distance : {1.2, 2.4})
		{
			for (const auto& direction : kDirections)
			{
				const Point next{profile.position.x + direction.x * distance, profile.position.z + direction.z * distance};
				if (FireBlocked(next) || !IsSegmentClear(profile.position, next)) { continue; }
				session.path = {profile.position, next}; session.waypoint = 0; return true;
			}
		}
		return false;
	}
	void World::LightFire(const Profile& profile, const Recipe& recipe)
	{
		if (m_fires.size() >= kMaxFires) { m_fires.erase(std::min_element(m_fires.begin(), m_fires.end(), [](const auto& a, const auto& b) { return a.second.expires < b.second.expires; })); }
		// Two percent longer for each level past the requirement.
		const int above = SkillLevel(profile.skillXp.at(recipe.skill)) - recipe.level;
		const std::uint64_t ticks = static_cast<std::uint64_t>(recipe.fireSeconds) * kRate * (100 + 2 * above) / 100;
		m_fires[m_next_fire] = {profile.position, recipe.level >= 20 ? 3 : recipe.level >= 10 ? 2 : 1, m_tick + ticks};
		m_next_fire = m_next_fire >= 999999 ? 900000 : m_next_fire + 1;
	}
	bool World::PerformWork(Profile& profile, const Session& session, std::string& message) const
	{
		const auto recipe = m_recipes.find(session.recipe);
		return recipe != m_recipes.end() ? RecipeExchange(profile, recipe->second, message) : StationExchange(profile, session.target, message);
	}

	bool World::CanFightWarden(const Profile& profile) const
	{
		const auto weapon = profile.equipment.find("weapon");
		return profile.adventureStage >= 2 && weapon != profile.equipment.end()
			&& m_items.at(weapon->second).tier > 0 && m_items.at(weapon->second).tool.empty() && !WieldsBow(profile)
			&& SkillLevel(profile.skillXp.at("combat")) >= m_items.at(weapon->second).requiredCombatLevel;
	}

	bool World::StationExchange(Profile& profile, int target, std::string& message) const
	{
		if (const auto recipe = m_default_recipes.find(target); recipe != m_default_recipes.end()) { return RecipeExchange(profile, m_recipes.at(recipe->second), message); }
		auto replacement = profile;
		auto spend = [&](const char* item, int count)
		{
			if (replacement.inventory[item] < count) { return false; }
			replacement.inventory[item] -= count; return true;
		};
		std::string output; int xp = 0;
		if (target == 603) { if (!spend("coin", 2)) { message = "Bread costs two coins."; return false; } output = "bread"; }
		else if (target == 604)
		{
			if (replacement.adventureStage < 4 || replacement.contractsCompleted >= 1000000) { message = "Finish Elowen's story first, or contract limit reached."; return false; }
			if (!spend("log", 3) || !spend("ore", 2)) { message = "Supply contracts need three logs and two ore."; return false; }
			if (!RewardCoins(replacement, 10)) { message = "Claim pending coins first."; return false; }
			++replacement.contractsCompleted; xp = 40;
		}
		else { return false; }
		if (!output.empty())
		{
			if (!CanAdd(replacement, output, 1)) { message = "Your backpack is too full."; return false; }
			++replacement.inventory[output];
		}
		GrantExperience(replacement, xp);
		ReconcileBag(replacement); profile = std::move(replacement);
		message = output.empty() ? "Supply contract delivered: ten coins and 40 XP." : "Received " + m_items.at(output).name + ".";
		return true;
	}

	bool World::IsWalkable(Point point) const
	{
		return IsClear(point);
	}

	void World::BuildObstacleBins()
	{
		const auto& bounds = m_definition.at("bounds");
		m_world_minimum = {bounds.at("minX"), bounds.at("minZ")};
		m_world_maximum = {bounds.at("maxX"), bounds.at("maxZ")};
		constexpr double binSize = 8;
		const double columns = std::ceil((m_world_maximum.x - m_world_minimum.x) / binSize);
		const double rows = std::ceil((m_world_maximum.z - m_world_minimum.z) / binSize);
		// Extremely large authored cell sizes retain the analytic fallback rather than
		// turning an optimization into an unbounded allocation or integer overflow.
		if (columns >= 1 && rows >= 1 && columns <= 65536 && rows <= 65536 && columns * rows <= 65536)
		{
			m_obstacle_columns = static_cast<int>(columns);
			m_obstacle_rows = static_cast<int>(rows);
			m_obstacle_bins.resize(static_cast<std::size_t>(m_obstacle_columns) * m_obstacle_rows);
		}
		std::size_t references = 0;
		for (std::size_t index = 0; index < m_obstacles.size(); ++index)
		{
			auto& obstacle = m_obstacles[index];
			const double expansion = obstacle.radius + kPlayerClearance;
			obstacle.expandedMinimum = {obstacle.minimum.x - expansion, obstacle.minimum.z - expansion};
			obstacle.expandedMaximum = {obstacle.maximum.x + expansion, obstacle.maximum.z + expansion};
			if (m_obstacle_bins.empty() || obstacle.expandedMaximum.x < m_world_minimum.x || obstacle.expandedMinimum.x >= m_world_maximum.x
				|| obstacle.expandedMaximum.z < m_world_minimum.z || obstacle.expandedMinimum.z >= m_world_maximum.z) { continue; }
			auto column = [&](double x) { return static_cast<int>(std::clamp(std::floor((x - m_world_minimum.x) / binSize), 0.0, static_cast<double>(m_obstacle_columns - 1))); };
			auto row = [&](double z) { return static_cast<int>(std::clamp(std::floor((z - m_world_minimum.z) / binSize), 0.0, static_cast<double>(m_obstacle_rows - 1))); };
			const int firstX = column(obstacle.expandedMinimum.x), lastX = column(obstacle.expandedMaximum.x);
			const int firstZ = row(obstacle.expandedMinimum.z), lastZ = row(obstacle.expandedMaximum.z);
			references += static_cast<std::size_t>(lastX - firstX + 1) * (lastZ - firstZ + 1);
			if (references > 1048576)
			{
				m_obstacle_bins.clear(); m_obstacle_columns = m_obstacle_rows = 0;
				continue;
			}
			for (int z = firstZ; z <= lastZ; ++z)
			{
				for (int x = firstX; x <= lastX; ++x)
				{
					m_obstacle_bins[static_cast<std::size_t>(z) * m_obstacle_columns + x].push_back(index);
				}
			}
		}
	}

	bool World::IsClear(Point point, int ignoredResource) const
	{
		if (!std::isfinite(point.x) || !std::isfinite(point.z) || point.x < m_world_minimum.x || point.x >= m_world_maximum.x || point.z < m_world_minimum.z || point.z >= m_world_maximum.z) { return false; }
		auto clear = [&](const NavigationObstacle& obstacle)
		{
			if (ignoredResource != 0 && obstacle.id == ignoredResource) { return true; }
			if (obstacle.radius > 0)
			{
				return Distance(point, obstacle.minimum) > obstacle.radius + kPlayerClearance;
			}
			return !(point.x >= obstacle.expandedMinimum.x && point.x <= obstacle.expandedMaximum.x
				&& point.z >= obstacle.expandedMinimum.z && point.z <= obstacle.expandedMaximum.z);
		};
		if (!m_obstacle_bins.empty())
		{
			const int x = std::min(static_cast<int>((point.x - m_world_minimum.x) / 8), m_obstacle_columns - 1);
			const int z = std::min(static_cast<int>((point.z - m_world_minimum.z) / 8), m_obstacle_rows - 1);
			for (const auto index : m_obstacle_bins[static_cast<std::size_t>(z) * m_obstacle_columns + x])
			{
				if (!clear(m_obstacles[index])) { return false; }
			}
			return true;
		}
		for (const auto& obstacle : m_obstacles)
		{
			if (!clear(obstacle)) { return false; }
		}
		return true;
	}

	bool World::IsSegmentClear(Point from, Point to) const
	{
		if (!IsWalkable(from) || !IsWalkable(to)) { return false; }
		const Point delta{to.x - from.x, to.z - from.z};
		const double lengthSquared = delta.x * delta.x + delta.z * delta.z;
		const Point minimum{std::min(from.x, to.x), std::min(from.z, to.z)};
		const Point maximum{std::max(from.x, to.x), std::max(from.z, to.z)};
		auto clear = [&](const NavigationObstacle& obstacle)
		{
			if (maximum.x < obstacle.expandedMinimum.x || minimum.x > obstacle.expandedMaximum.x
				|| maximum.z < obstacle.expandedMinimum.z || minimum.z > obstacle.expandedMaximum.z) { return true; }
			if (obstacle.radius > 0)
			{
				const auto offset = Point{obstacle.minimum.x - from.x, obstacle.minimum.z - from.z};
				const double t = lengthSquared > 0 ? std::clamp((offset.x * delta.x + offset.z * delta.z) / lengthSquared, 0.0, 1.0) : 0;
				return Distance({from.x + delta.x * t, from.z + delta.z * t}, obstacle.minimum) > obstacle.radius + kPlayerClearance;
			}
			double enter = 0, exit = 1;
			auto slab = [&](double origin, double direction, double low, double high)
			{
				if (std::abs(direction) < 1e-12) { return origin >= low && origin <= high; }
				double a = (low - origin) / direction, b = (high - origin) / direction;
				if (a > b) { std::swap(a, b); }
				enter = std::max(enter, a); exit = std::min(exit, b);
				return enter <= exit;
			};
			return !(slab(from.x, delta.x, obstacle.expandedMinimum.x, obstacle.expandedMaximum.x)
				&& slab(from.z, delta.z, obstacle.expandedMinimum.z, obstacle.expandedMaximum.z));
		};
		if (!m_obstacle_bins.empty() && maximum.x - minimum.x <= 8 && maximum.z - minimum.z <= 8)
		{
			const int firstX = std::min(static_cast<int>((minimum.x - m_world_minimum.x) / 8), m_obstacle_columns - 1);
			const int lastX = std::min(static_cast<int>((maximum.x - m_world_minimum.x) / 8), m_obstacle_columns - 1);
			const int firstZ = std::min(static_cast<int>((minimum.z - m_world_minimum.z) / 8), m_obstacle_rows - 1);
			const int lastZ = std::min(static_cast<int>((maximum.z - m_world_minimum.z) / 8), m_obstacle_rows - 1);
			for (int z = firstZ; z <= lastZ; ++z)
			{
				for (int x = firstX; x <= lastX; ++x)
				{
					for (const auto index : m_obstacle_bins[static_cast<std::size_t>(z) * m_obstacle_columns + x])
					{
						if (!clear(m_obstacles[index])) { return false; }
					}
				}
			}
			return true;
		}
		for (const auto& obstacle : m_obstacles)
		{
			if (!clear(obstacle)) { return false; }
		}
		return true;
	}

	std::vector<Point> World::FindPath(Point from, Point to, double reach) const
	{
		if (!IsWalkable(from) || (reach == 0 && !IsWalkable(to))) { return {}; }
		if (Distance(from, to) <= reach) { return {from}; }
		if (reach == 0 && IsSegmentClear(from, to)) { return {from, to}; }
		if (reach > 0)
		{
			const double ratio = std::max(0.0, reach - 1e-6) / Distance(from, to);
			const Point approach{to.x + (from.x - to.x) * ratio, to.z + (from.z - to.z) * ratio};
			if (IsSegmentClear(from, approach)) { return {from, approach}; }
		}
		const auto& bounds = m_definition.at("bounds");
		// Half-metre cells admit the actor through a 1.4m doorway while retaining
		// its .22m clearance; the original one-metre cell centres miss by .02m.
		const double minX = bounds.at("minX"), minZ = bounds.at("minZ"), cell = bounds.at("cellSize").get<double>() * (m_has_interiors ? .5 : 1);
		const int width = static_cast<int>(std::ceil((bounds.at("maxX").get<double>() - minX) / cell));
		const int height = static_cast<int>(std::ceil((bounds.at("maxZ").get<double>() - minZ) / cell));
		auto index = [&](Point point) { return static_cast<int>((point.z - minZ) / cell) * width + static_cast<int>((point.x - minX) / cell); };
		auto center = [&](int id) { return Point{minX + (id % width + .5) * cell, minZ + (id / width + .5) * cell}; };
		const int start = index(from), destination = index(to);
		auto heuristic = [&](int id)
		{
			const int dx = std::abs(id % width - destination % width), dz = std::abs(id / width - destination / width);
			// Subtract a conservative interaction-cell allowance to keep the estimate admissible.
			return std::max(0, 10 * std::max(dx, dz) + 4 * std::min(dx, dz) - static_cast<int>(std::ceil(reach / cell)) * 20);
		};
		using Node = std::pair<int, int>;
		auto& cells = m_navigation.cells;
		if (cells.empty()) { cells.resize(static_cast<std::size_t>(width) * height); }
		if (++m_navigation.generation == 0)
		{
			for (auto& entry : cells) { entry.generation = 0; }
			m_navigation.generation = 1;
		}
		const auto generation = m_navigation.generation;
		auto cost = [&](int id) { return cells[id].generation == generation ? cells[id].cost : std::numeric_limits<int>::max(); };
		auto walkable = [&](int id)
		{
			auto& entry = cells[id];
			if (entry.walkability == 0) { entry.walkability = IsWalkable(center(id)) ? 2 : 1; }
			return entry.walkability == 2;
		};
		constexpr std::array<std::pair<int, int>, 8> directions{{{1, 0}, {0, 1}, {-1, 0}, {0, -1}, {1, 1}, {1, -1}, {-1, 1}, {-1, -1}}};
		constexpr std::array<int, 8> opposite{{2, 3, 0, 1, 7, 6, 5, 4}};
		auto diagonalClear = [&](int current, int next)
		{
			return walkable(current / width * width + next % width) && walkable(next / width * width + current % width);
		};
		auto edgeClear = [&](int current, int next, int direction)
		{
			auto& entry = cells[current];
			const auto bit = static_cast<std::uint8_t>(1u << direction);
			if ((entry.knownEdges & bit) == 0)
			{
				const bool clear = walkable(current) && walkable(next)
					&& (direction < 4 || diagonalClear(current, next)) && IsSegmentClear(center(current), center(next));
				entry.knownEdges |= bit;
				const auto reverseBit = static_cast<std::uint8_t>(1u << opposite[direction]);
				cells[next].knownEdges |= reverseBit;
				if (clear) { entry.clearEdges |= bit; cells[next].clearEdges |= reverseBit; }
			}
			return (entry.clearEdges & bit) != 0;
		};
		auto& open = m_navigation.open;
		open.clear();
		auto push = [&](int score, int id)
		{
			open.emplace_back(score, id);
			std::push_heap(open.begin(), open.end(), std::greater<Node>{});
		};
		cells[start].generation = generation;
		cells[start].cost = 0;
		cells[start].parent = -1;
		push(heuristic(start), start);
		int found = -1;
		Point finalApproach{};
		bool hasFinalApproach = false;
		while (!open.empty())
		{
			std::pop_heap(open.begin(), open.end(), std::greater<Node>{});
			const auto [score, current] = open.back();
			open.pop_back();
			if (score != cost(current) + heuristic(current)) { continue; }
			const auto currentPoint = current == start ? from : center(current);
			const bool destinationNeighbor = std::abs(current % width - destination % width) <= 1 && std::abs(current / width - destination / width) <= 1;
			if ((reach == 0 && destinationNeighbor && IsSegmentClear(currentPoint, to)) || (reach > 0 && Distance(currentPoint, to) <= reach)) { found = current; break; }
			// A narrow interaction annulus may contain no lattice centre. Join a
			// nearby reachable cell to an exact clear endpoint inside actual reach.
			if (reach > 0 && Distance(currentPoint, to) <= reach + cell * std::sqrt(2.0))
			{
				const double ratio = std::max(0.0, reach - 1e-6) / Distance(currentPoint, to);
				const Point approach{to.x + (currentPoint.x - to.x) * ratio, to.z + (currentPoint.z - to.z) * ratio};
				if (IsSegmentClear(currentPoint, approach)) { found = current; finalApproach = approach; hasFinalApproach = true; break; }
			}
			const int x = current % width, z = current / width;
			for (int direction = 0; direction < static_cast<int>(directions.size()); ++direction)
			{
				const auto [dx, dz] = directions[direction];
				const int nx = x + dx, nz = z + dz;
				if (nx < 0 || nz < 0 || nx >= width || nz >= height) { continue; }
				const int next = nz * width + nx;
				const int stepCost = dx != 0 && dz != 0 ? 14 : 10;
				const int nextCost = cost(current) + stepCost;
				if (nextCost >= cost(next)) { continue; }
				// The start represents the actual coordinate, which can differ from its
				// cell centre or even occupy a cell whose centre is blocked. Never cache
				// that connector as a static lattice edge, in either direction.
				const bool clear = current == start
					? IsSegmentClear(from, center(next)) && (direction < 4 || diagonalClear(current, next))
					: edgeClear(current, next, direction);
				if (!clear) { continue; }
				cells[next].generation = generation;
				cells[next].parent = current;
				cells[next].cost = nextCost;
				push(nextCost + heuristic(next), next);
			}
		}
		if (found < 0) { return {}; }
		std::vector<Point> path;
		for (int current = found; current != start; current = cells[current].parent) { path.push_back(center(current)); }
		path.push_back(from);
		std::reverse(path.begin(), path.end());
		if (reach == 0) { path.push_back(to); }
		if (hasFinalApproach) { path.push_back(finalApproach); }
		// Lattice centres stairstep and hook beside the goal, so keep only the
		// waypoints a straight clear walk from the last kept point cannot skip.
		std::vector<Point> pulled{path.front()};
		for (std::size_t next = 1; next < path.size(); ++next)
		{
			if (next + 1 < path.size() && IsSegmentClear(pulled.back(), path[next + 1])) { continue; }
			pulled.push_back(path[next]);
		}
		return pulled;
	}

	Reply World::Hello(PeerId peer, const Json& packet)
	{
		if (m_sessions.contains(peer)) { return {false, "Already joined", {}}; }
		if (!Keys(packet, {"v", "type", "name", "resume"}) || !packet["name"].is_string() || !packet["resume"].is_string()) { return {false, "Invalid hello", {}}; }
		const auto name = packet["name"].get<std::string>();
		auto token = packet["resume"].get<std::string>();
		if (!ValidPlayerName(name) || token.size() > 128) { return {false, "Invalid name or credential", {}}; }
		if (!token.empty())
		{
			if (!m_profiles.contains(token)) { return {false, "Unknown reconnect credential", {}}; }
			for (const auto& [id, session] : m_sessions) { if (session.token == token) { return {false, "Profile already connected", {}}; } }
		}
		else
		{
			if (m_profiles.size() >= 10000) { return {false, "Profile storage capacity reached", {}}; }
			for (int attempt = 0; attempt < 8; ++attempt)
			{
				token = m_token_factory();
				if (token.size() >= 16 && token.size() <= 128 && !m_profiles.contains(token)) { break; }
				token.clear();
			}
			if (token.empty()) { throw std::runtime_error("Unable to allocate unique reconnect credential"); }
			Profile profile;
			profile.id = m_next_id++;
			profile.name = name;
			profile.position = m_spawn;
			GrantStarter(profile);
			m_profiles.emplace(token, std::move(profile));
		}
		Session session;
		session.token = token;
		session.identity = m_next_session_identity++;
		session.runExhausted = m_profiles.at(token).runEnergyUnits < 100;
		session.window = m_tick / kRate;
		m_sessions.emplace(peer, std::move(session));
		auto& social = m_social_profiles[m_profiles.at(token).id];
		social.token = token; social.offlineUntil = 0;
		return {true, {}, {{"v", 1}, {"type", "welcome"}, {"player", m_profiles.at(token).id}, {"resume", token}, {"tick", m_tick}, {"rate", kRate}}};
	}

	Reply World::Handle(PeerId peer, std::string_view bytes)
	{
		std::uint64_t correlation = 0; bool crafting = false;
		auto reply = HandleCommand(peer, bytes, correlation, crafting);
		if (correlation != 0)
		{
			if (!reply.accepted) { reply.packet = {{"v",1},{"type",reply.social ? "social_error" : "error"},{"seq",correlation},{"message",reply.error}}; }
			else if (crafting) { reply.packet = {{"v",1},{"type","command_result"},{"seq",correlation},{"accepted",true}}; }
		}
		return reply;
	}

	Reply World::HandleCommand(PeerId peer, std::string_view bytes, std::uint64_t& correlation, bool& crafting)
	{
		auto active = m_sessions.find(peer);
		if (active != m_sessions.end())
		{
			auto& session = active->second;
			if (session.window != m_tick / kRate) { session.window = m_tick / kRate; session.commands = 0; }
			if (++session.commands > 40) { return {false, "Command rate exceeded", {}}; }
		}
		if (bytes.empty() || bytes.size() > kMaxCommandBytes || bytes.find('\0') != std::string_view::npos) { return {false, "Command size or encoding rejected", {}}; }
		try
		{
			const auto packet = Json::parse(bytes.begin(), bytes.end(), [](int depth, Json::parse_event_t, Json&) { if (depth > 8) { throw std::runtime_error("JSON nesting limit"); } return true; });
			if (!packet.is_object() || !packet.contains("v") || !Integer(packet["v"]) || packet["v"] != 1 || !packet.contains("type") || !packet["type"].is_string()) { return {false, "Protocol version/type rejected", {}}; }
			auto type = packet["type"].get<std::string>();
			if (type == "hello") { return Hello(peer, packet); }
			if (active == m_sessions.end()) { return {false, "Send hello before commands", {}}; }
			auto& session = active->second;
			const bool socialCommand = type == "rename" || type == "chat" || type == "greet" || type == "party_invite" || type == "party_accept" || type == "party_decline" || type == "party_leave";
			if (!packet.contains("seq") || !Integer(packet["seq"]) || (packet["seq"].is_number_integer() && !packet["seq"].is_number_unsigned() && packet["seq"].get<std::int64_t>() <= 0)) { return {false, "Invalid command sequence", {}, true, socialCommand}; }
			const auto sequence = packet["seq"].get<std::uint64_t>();
			correlation = sequence; crafting = type == "interact" || type == "work";
			if (sequence <= session.sequence) { return {false, "Stale command sequence", {}, true, socialCommand}; }
			if (socialCommand)
			{
				auto reply = HandleSocial(session, packet, type, sequence); reply.social = true; return reply;
			}
			// Only a committed ordinary intent cancels a queued exchange. Rejected
			// packets leave its pursuit intact; a replacement story sets its own queue.
			struct AcceptedIntent
			{
				Session& session;
				std::uint64_t sequence;
				bool story;
				~AcceptedIntent()
				{
					if (!story && session.sequence == sequence) { session.pendingStory.clear(); session.pendingStoryStep.clear(); }
				}
			} acceptedIntent{session, sequence, type == "story"};
			auto& profile = m_profiles.at(session.token);
			ReconcileBag(profile);
			if (type == "story")
			{
				if (!Keys(packet, {"v", "type", "seq", "story", "step"}) || !packet.at("story").is_string() || !packet.at("step").is_string()) { return {false, "Invalid story fields", {}}; }
				const auto story = packet.at("story").get<std::string>(); const auto step = packet.at("step").get<std::string>();
				if (!StableStoryId(story) || (!step.empty() && !StableStoryId(step))) { return {false, "Invalid story identity", {}}; }
				std::string error; int target = 0;
				if (!CheckStory(profile, story, step, target, error)) { return {false, error, {}, false}; }
				auto path = FindPath(profile.position, m_residents.at(target).position, kReach);
				if (path.empty()) { return {false, "The resident cannot be reached from here", {}, false}; }
				Stop(session);
				session.pendingStory = story; session.pendingStoryStep = step;
				session.target = target; session.action = "talk"; session.path = std::move(path);
				session.sequence = sequence; session.conversation = nullptr;
				return {true, {}, {}};
			}
			if (type != "interact" && type != "work") { session.conversation = nullptr; }
			Point destination;
			double interactionReach = kReach;
			int target = 0;
			std::string selectedRecipe;
			int repeats = 1;
			int itemSlot = -1;
			if (type == "appearance")
			{
				if (!Keys(packet, {"v", "type", "seq", "appearance"}) || !ValidAppearance(packet.at("appearance"))) { return {false, "Invalid appearance fields", {}}; }
				profile.appearance = packet.at("appearance"); session.sequence = sequence;
				session.message = "Appearance saved."; return {true, {}, {}};
			}
			if (type == "trade")
			{
				if (!Keys(packet, {"v", "type", "seq", "target", "item"}) || !Integer(packet.at("target")) || !packet.at("item").is_string()) { return {false, "Invalid trade fields", {}}; }
				const auto item = packet.at("item").get<std::string>();
				if (packet.at("target") != m_guide_id || !m_shop_stock.contains(item)) { return {false, "That supply is not for sale", {}, false}; }
				if (Distance(profile.position, m_guide) > 2) { return {false, "Stand near Elowen to buy supplies", {}, false}; }
				const int price = m_shop_stock.at(item);
				const auto coins = profile.inventory.find("coin");
				if (coins == profile.inventory.end() || coins->second < price) { return {false, "You need more coins", {}, false}; }
				auto replacement = profile;
				replacement.inventory["coin"] -= price; RemoveBagItems(replacement, "coin", price);
				if (!CanAdd(replacement, item, 1)) { return {false, "Your backpack needs room for that supply", {}, false}; }
				++replacement.inventory[item]; ReconcileBag(replacement); profile = std::move(replacement);
				session.sequence = sequence; session.message = "Bought " + m_items.at(item).name + "."; return {true, {}, {}};
			}
			if (type == "run")
			{
				if (!Keys(packet, {"v", "type", "seq", "enabled"}) || !packet.at("enabled").is_boolean()) { return {false, "Invalid run setting", {}}; }
				profile.runEnabled = packet.at("enabled");
				if (!profile.runEnabled) { session.running = false; }
				session.sequence = sequence; return {true, {}, {}};
			}
			if (type == "reorder")
			{
				if (!Keys(packet, {"v", "type", "seq", "from", "to"}) || !SlotIndex(packet.at("from")) || !SlotIndex(packet.at("to"))) { return {false, "Invalid backpack reorder fields", {}}; }
				const int from = packet.at("from"), to = packet.at("to");
				if (from == to || profile.bagSlots[from].empty()) { return {false, "Move an occupied slot to a different backpack slot", {}, false}; }
				std::swap(profile.bagSlots[from], profile.bagSlots[to]);
				auto moveHint = [&](int& hint) { if (hint == from) { hint = to; } else if (hint == to) { hint = from; } };
				moveHint(session.foodSlot); moveHint(session.useSlot);
				session.sequence = sequence; return {true, {}, {}};
			}
			if (type == "eat")
			{
				if (!ItemKeys(packet, {"v", "type", "seq", "item"}) || !packet.at("item").is_string() || !m_items.contains(packet.at("item").get<std::string>()) || m_items.at(packet.at("item").get<std::string>()).heal == 0) { return {false, "Invalid food command", {}}; }
				const auto food = packet.at("item").get<std::string>();
				itemSlot = packet.contains("slot") ? packet.at("slot").get<int>() : -1;
				if (itemSlot >= 0 && profile.bagSlots[itemSlot] != food) { return {false, "That backpack slot no longer contains that food", {}, false}; }
				if (profile.hp >= 100 || profile.inventory[food] < 1 || session.eatPending || (m_tick < profile.nextAction && session.action != "attack")) { return {false, "You cannot eat that yet", {}, false}; }
				if (m_tick < profile.nextAction) { session.eatPending = true; session.food = food; session.foodSlot = itemSlot; session.message = "Preparing to eat."; }
				else { Eat(profile, session, food, itemSlot); }
				session.sequence = sequence; return {true, {}, {}};
			}
			if (type == "equip" || type == "drop" || type == "use")
			{
				const bool fields = type == "equip" ? ItemKeys(packet, {"v", "type", "seq", "item"})
				    : type == "drop" ? ItemKeys(packet, {"v", "type", "seq", "item", "count"}) : ItemKeys(packet, {"v", "type", "seq", "item", "target"});
				if (!fields || !packet.at("item").is_string()) { return {false, "Invalid item command fields", {}}; }
				const auto item = packet.at("item").get<std::string>();
				if (!m_items.contains(item)) { return {false, "Unknown item", {}}; }
				itemSlot = packet.contains("slot") ? packet.at("slot").get<int>() : -1;
				if (itemSlot >= 0 && profile.bagSlots[itemSlot] != item) { return {false, "That backpack slot no longer contains the requested item", {}, false}; }
				if (type == "drop" && (!Integer(packet.at("count")) || packet.at("count").get<std::int64_t>() < 1 || packet.at("count").get<std::uint64_t>() > 1000000)) { return {false, "Invalid drop count", {}}; }
				if (type == "use" && (!Integer(packet.at("target")) || packet.at("target").get<std::int64_t>() < 1 || packet.at("target").get<std::uint64_t>() > 2147483646)) { return {false, "Invalid use target", {}}; }
				const auto owned = profile.inventory.find(item);
				if (owned == profile.inventory.end() || owned->second < 1) { return {false, "You do not have that item in your backpack", {}, false}; }
				if (type == "equip")
				{
					const auto& slot = m_items.at(item).equipmentSlot;
					if (slot.empty()) { return {false, "That item cannot be equipped", {}, false}; }
					if (SkillLevel(profile.skillXp.at("combat")) < m_items.at(item).requiredCombatLevel) { return {false, "Requires Combat level " + std::to_string(m_items.at(item).requiredCombatLevel) + " to wield.", {}, false}; }
					auto replacement = profile;
					--replacement.inventory[item];
					RemoveBagItems(replacement, item, 1, itemSlot);
					const auto previous = replacement.equipment.find(slot);
					if (previous != replacement.equipment.end())
					{
						if (!CanAdd(replacement, previous->second, 1)) { return {false, "Your backpack is too full to swap equipment", {}, false}; }
						++replacement.inventory[previous->second];
						if (itemSlot >= 0 && replacement.bagSlots[itemSlot].empty()) { replacement.bagSlots[itemSlot] = previous->second; }
					}
					replacement.equipment[slot] = item; ReconcileBag(replacement); profile = std::move(replacement);
					session.sequence = sequence; session.message = "Equipped " + m_items.at(item).name + "."; return {true, {}, {}};
				}
				if (type == "drop")
				{
					const int count = packet.at("count");
					if (owned->second < count) { return {false, "You do not have that many items", {}, false}; }
					if (!PlaceOnGround(item, count, profile.position)) { return {false, "The ground cannot hold more items", {}, false}; }
					profile.inventory[item] -= count; RemoveBagItems(profile, item, count, itemSlot); session.sequence = sequence; session.message = "Dropped " + m_items.at(item).name + "."; return {true, {}, {}};
				}
				if (item != "log" || packet.at("target") != m_guide_id) { return {false, "That item has no use on this target", {}, false}; }
				type = "use_logs"; target = m_guide_id; destination = m_guide;
			}
			if (type == "unequip")
			{
				std::string equipment = "weapon";
				if (packet.contains("equipment"))
				{
					if (!(packet.contains("slot") ? Keys(packet, {"v", "type", "seq", "equipment", "slot"}) : Keys(packet, {"v", "type", "seq", "equipment"}))
						|| !packet.at("equipment").is_string() || !EquipmentSlot(packet.at("equipment").get<std::string>()) || (packet.contains("slot") && !SlotIndex(packet.at("slot")))) { return {false, "Invalid equipment slot", {}}; }
					equipment = packet.at("equipment").get<std::string>();
				}
				else if (!Keys(packet, {"v", "type", "seq", "slot"}) || (!SlotIndex(packet.at("slot")) && packet.at("slot") != "weapon")) { return {false, "Invalid equipment slot", {}}; }
				const int destinationSlot = packet.contains("slot") && SlotIndex(packet.at("slot")) ? packet.at("slot").get<int>() : -1;
				if (destinationSlot >= 0 && !profile.bagSlots[destinationSlot].empty()) { return {false, "Choose an empty backpack slot to unequip", {}, false}; }
				const auto equipped = profile.equipment.find(equipment);
				if (equipped == profile.equipment.end()) { return {false, "Nothing is equipped in that slot", {}, false}; }
				if (!CanAdd(profile, equipped->second, 1)) { return {false, "Your backpack is too full to unequip", {}, false}; }
				++profile.inventory[equipped->second];
				if (destinationSlot >= 0) { profile.bagSlots[destinationSlot] = equipped->second; }
				profile.equipment.erase(equipped); ReconcileBag(profile);
				session.sequence = sequence; session.message = "Unequipped " + equipment + "."; return {true, {}, {}};
			}
			if (type == "stop")
			{
				if (!Keys(packet, {"v", "type", "seq"})) { return {false, "Unexpected stop fields", {}}; }
				Stop(session);
				session.sequence = sequence;
				return {true, {}, {}};
			}
			if (type == "use_logs") { type = "talk"; }
			else if (type == "pickup")
			{
				if (!Keys(packet, {"v", "type", "seq", "target"}) || !Integer(packet.at("target")) || packet.at("target").get<std::int64_t>() < 1000000 || packet.at("target").get<std::uint64_t>() > 2147483646) { return {false, "Invalid ground item target", {}}; }
				target = packet.at("target"); const auto ground = m_ground_items.find(target);
				if (ground == m_ground_items.end()) { return {false, "That ground item is no longer available", {}, false}; }
				if (!CanAdd(profile, ground->second.item, ground->second.count)) { return {false, "Your backpack is too full to pick that up", {}, false}; }
				destination = ground->second.position;
			}
			else if (type == "work")
			{
				if (!(packet.contains("count") ? Keys(packet, {"v", "type", "seq", "target", "recipe", "count"}) : Keys(packet, {"v", "type", "seq", "target", "recipe"})) || !Integer(packet.at("target")) || !packet.at("recipe").is_string()) { return {false, "Invalid work fields", {}}; }
				selectedRecipe = packet.at("recipe").get<std::string>();
				const auto fire = packet.at("target").get<std::int64_t>() > 0 && packet.at("target").get<std::uint64_t>() < 1000000 ? m_fires.find(packet.at("target").get<int>()) : m_fires.end();
				if (selectedRecipe.empty() || selectedRecipe.size() > 64 || !m_recipes.contains(selectedRecipe) || (m_recipes.at(selectedRecipe).command != "work" && fire == m_fires.end())
					|| (packet.at("target") != m_recipes.at(selectedRecipe).target && (fire == m_fires.end() || m_recipes.at(selectedRecipe).target != kHearth))) { return {false, "Unknown work recipe or target", {}}; }
				const auto& recipe = m_recipes.at(selectedRecipe); std::string message;
				auto preview = profile;
				if (!RecipeExchange(preview, recipe, message)) { return {false, message, {}, false}; }
				if (packet.contains("count")) { repeats = AuthoredCount(packet.at("count"), 1, 1000); }
				target = packet.at("target"); destination = target == 0 ? profile.position : fire != m_fires.end() ? fire->second.position : m_stations.at(target);
			}
			else if (type == "move")
			{
				if (!Keys(packet, {"v", "type", "seq", "x", "z"}) || !packet["x"].is_number() || !packet["z"].is_number()) { return {false, "Invalid move fields", {}}; }
				destination = Position(packet);
			}
			else if (type == "gather" || type == "talk" || type == "attack" || type == "interact")
			{
				if (!(type == "interact" && packet.contains("count") ? Keys(packet, {"v", "type", "seq", "target", "count"}) : Keys(packet, {"v", "type", "seq", "target"})) || !Integer(packet["target"]) || packet["target"].get<std::int64_t>() < 1 || packet["target"].get<std::uint64_t>() > 1000000) { return {false, "Invalid interaction fields", {}}; }
				if (packet.contains("count")) { repeats = AuthoredCount(packet.at("count"), 1, 1000); }
				target = packet["target"].get<int>();
				if (type == "talk" && target == m_guide_id) { destination = m_guide; }
				else if (type == "talk" && m_residents.contains(target)) { destination = m_residents.at(target).position; }
				else if (const auto* enemy = type == "attack" ? FindEnemy(target) : nullptr; enemy && enemy->hp > 0)
				{
					if (enemy == &m_warden && !CanFightWarden(profile)) { return {false, "Elowen must send you to the mire. Equip a copper weapon or a stronger one", {}, false}; }
					destination = enemy->position;
				}
				else if (type == "interact" && m_stations.contains(target))
				{
					if (const auto recipe = m_default_recipes.find(target); recipe != m_default_recipes.end())
					{
						selectedRecipe = recipe->second; std::string message;
						auto preview = profile;
						if (!RecipeExchange(preview, m_recipes.at(selectedRecipe), message)) { return {false, message, {}, false}; }
					}
					destination = m_stations.at(target);
				}
				else if (type == "gather")
				{
					auto resource = std::find_if(m_resources.begin(), m_resources.end(), [target](const Resource& value) { return value.id == target; });
					if (resource == m_resources.end() || resource->remaining <= 0) { return {false, "Resource unavailable", {}, false}; }
					if (std::string reason; !CanGather(profile, *resource, reason)) { return {false, reason, {}, false}; }
					destination = resource->position;
					interactionReach = resource->reach;
				}
				else { return {false, "Unknown or unavailable target", {}, false}; }
			}
			else { return {false, "Unknown command", {}}; }
			if ((type == "attack" || type == "gather") && session.action == type && session.target == target)
			{
				session.sequence = sequence;
				return {true, {}, {}};
			}
			auto path = FindPath(profile.position, destination, type == "move" ? 0 : interactionReach);
			if (path.empty()) { return {false, "Destination blocked or unreachable", {}, false}; }
			if (type == "work" && target == 0 && m_recipes.at(selectedRecipe).fireSeconds > 0 && FireBlocked(profile.position))
			{
				Session aside;
				if (!StepAside(profile, aside)) { return {false, "There is no room for a fire here", {}, false}; }
				path = std::move(aside.path);
			}
			if (type == "interact" || type == "work") { session.conversation = nullptr; }
			CancelMelee(session.melee);
			session.stationReadyAt = 0;
			session.gatherStartedAt = 0; session.gatherInterval = 0;
			session.recipe = std::move(selectedRecipe); session.remaining = repeats;
			session.useSlot = itemSlot;
			session.eatPending = false;
			session.foodSlot = -1;
			session.lookBack = false;
			session.action = type == "move" ? "walking" : type;
			session.target = target;
			session.path = std::move(path);
			session.waypoint = 0;
			session.residentRepathAt = 0;
			session.sequence = sequence;
			return {true, {}, {}};
		}
		catch (const Json::exception&) { return {false, "Malformed JSON command", {}}; }
		catch (const std::runtime_error& error) { return {false, error.what(), {}}; }
	}

	void World::Stop(Session& session)
	{
		CancelMelee(session.melee);
		session.running = false; session.lookBack = false;
		session.gatherStartedAt = 0; session.gatherInterval = 0;
		session.stationReadyAt = 0;
		session.recipe.clear();
		session.eatPending = false;
		session.foodSlot = -1; session.useSlot = -1;
		session.action = "idle";
		session.path.clear();
		session.waypoint = 0;
		session.target = 0;
		session.residentRepathAt = 0;
		session.pendingStory.clear(); session.pendingStoryStep.clear();
	}

	void World::Interact(Profile& profile, Session& session)
	{
		if (session.action == "attack") { TickPlayerMelee(profile, session); return; }
		if (m_tick < profile.nextAction && session.action != "gather") { return; }
		if (!session.pendingStory.empty())
		{
			const int target = session.target;
			if (Distance(profile.position, m_residents.at(target).position) > kReach) { return; }
			const auto id = session.pendingStory, step = session.pendingStoryStep;
			std::string error;
			if (!StoryExchange(profile, session, id, step, error))
			{
				Stop(session); OpenConversation(session, target, error);
			}
			return;
		}
		if (session.action == "interact" || session.action == "work")
		{
			const auto station = m_stations.find(session.target); const auto fire = m_fires.find(session.target);
			if (session.target >= 900000 && fire == m_fires.end()) { session.message = "The fire has burned out."; Stop(session); return; }
			if (session.target != 0 && (station == m_stations.end() && fire == m_fires.end() || Distance(profile.position, fire != m_fires.end() ? fire->second.position : station->second) > kReach)) { Stop(session); return; }
			const auto recipe = m_recipes.find(session.recipe);
			if (session.action == "work" && recipe == m_recipes.end()) { Stop(session); return; }
			if (session.stationReadyAt == 0) { session.stationReadyAt = m_tick + (recipe != m_recipes.end() ? recipe->second.seconds : 1) * kRate; return; }
			if (m_tick < session.stationReadyAt) { return; }
			const bool lighting = recipe != m_recipes.end() && recipe->second.fireSeconds > 0;
			const bool done = PerformWork(profile, session, session.message);
			if (done && lighting) { LightFire(profile, recipe->second); }
			// Keep going while the order and the materials last.
			auto preview = profile; std::string ignored;
			if (done && --session.remaining > 0 && PerformWork(preview, session, ignored) && (!lighting || StepAside(profile, session)))
			{
				session.stationReadyAt = lighting ? 0 : m_tick + (recipe != m_recipes.end() ? recipe->second.seconds : 1) * kRate; return;
			}
			profile.nextAction = m_tick + kRate; Stop(session);
			// Nobody stays standing in the flames.
			if (done && lighting && StepAside(profile, session)) { session.action = "walking"; session.lookBack = true; }
		}
		else if (session.action == "pickup")
		{
			const auto ground = m_ground_items.find(session.target);
			if (ground == m_ground_items.end()) { session.message = "That ground item was already taken."; Stop(session); return; }
			if (Distance(profile.position, ground->second.position) > kReach) { return; }
			if (!CanAdd(profile, ground->second.item, ground->second.count)) { session.message = "Your backpack is too full."; Stop(session); return; }
			profile.inventory[ground->second.item] += ground->second.count;
			m_ground_items.erase(ground); session.message = "Picked up the item."; Stop(session);
		}
		else if (session.action == "gather")
		{
			auto resource = std::find_if(m_resources.begin(), m_resources.end(), [&](const Resource& value) { return value.id == session.target; });
			if (resource == m_resources.end() || resource->remaining <= 0) { session.message = "That resource is resting. Try another node."; Stop(session); return; }
			if (Distance(profile.position, resource->position) > resource->reach) { return; }
			const auto& rule = m_gathering[resource->rule];
			if (!CanGather(profile, *resource, session.message)) { Stop(session); return; }
			if (session.gatherInterval == 0)
			{
				profile.nextAction = std::max(profile.nextAction, m_tick + GatherInterval(profile, *resource));
				session.gatherStartedAt = m_tick; session.gatherInterval = profile.nextAction - m_tick;
				return;
			}
			if (m_tick < profile.nextAction) { return; }
			--resource->remaining;
			++profile.inventory[rule.item];
			GrantExperience(profile, rule.xp); GrantSkillExperience(profile, Crafts().at(rule.kind).skill, rule.xp);
			session.message = "Gathered " + m_items.at(rule.item).name + ".";
			const int interval = GatherInterval(profile, *resource);
			profile.nextAction = m_tick + interval;
			session.gatherStartedAt = m_tick; session.gatherInterval = interval;
			if (resource->remaining == 0) { resource->readyAt = m_tick + resource->respawnTicks; Stop(session); }
		}
		else if (session.action == "talk" && m_residents.contains(session.target))
		{
			const auto& resident = m_residents.at(session.target);
			if (Distance(profile.position,resident.position) > kReach) { return; }
			OpenConversation(session, session.target, ResidentDialogue(profile, session.target));
			profile.nextAction = m_tick + kRate; Stop(session);
		}
		else if (session.action == "talk" && session.target == m_guide_id && Distance(profile.position, m_guide) <= kReach)
		{
			if (profile.adventureStage == 3)
			{
				auto replacement = profile;
				if (!RewardCoins(replacement, 20)) { session.message = "Claim pending rewards first."; Stop(session); return; }
				GrantExperience(replacement, 100); replacement.adventureStage = 4; profile = std::move(replacement);
				session.message = "Elowen: Story complete! Village protector, take 20 coins and 100 XP. Supply contracts now await at the board.";
			}
			else if (profile.adventureStage == 1)
			{
				const auto weapon = profile.equipment.find("weapon");
				if (profile.inventory["copper_sword"] > 0 || (weapon != profile.equipment.end() && weapon->second == "copper_sword")) { profile.adventureStage = 2; session.message = "Elowen: Equip your copper sword and defeat the Mire Warden."; }
				else { session.message = "Elowen: Smelt four ore and two logs into two bars, then forge a copper sword."; }
			}
			else if (profile.questComplete) { session.message = profile.adventureStage == 4 ? "Elowen: Story complete. Deliver three logs and two ore for ten coins and 40 XP." : "Elowen: Defeat the Mire Warden with your copper sword equipped."; }
			else if (profile.inventory["log"] >= 5)
			{
				auto replacement = profile;
				replacement.inventory["log"] -= 5;
				RemoveBagItems(replacement, "log", 5, session.useSlot);
				if (!RewardCoins(replacement, 5)) { session.message = "Claim your pending reward before helping again."; Stop(session); return; }
				profile = std::move(replacement);
				GrantExperience(profile, 50);
				profile.questComplete = true; profile.adventureStage = 1;
				session.message = "Elowen: Five logs! Here are five coins. Quest complete.";
			}
			else { session.message = "Elowen: Bring me five logs to help repair the village. I will give you five coins."; }
			profile.nextAction = m_tick + kRate;
			Stop(session);
		}
	}

	bool World::PlaceOnGround(const std::string& item, int count, Point position)
	{
		if (m_next_ground > 2147483646) { return false; }
		// IDs only grow, so the first pile is the oldest; it makes room once the world is full.
		if (m_ground_items.size() >= kMaxGroundItems) { m_ground_items.erase(m_ground_items.begin()); }
		const int id = static_cast<int>(m_next_ground++);
		m_ground_items.emplace(id, GroundItem{id, item, count, position});
		return true;
	}

	void World::Tick()
	{
		++m_tick;
		TickSocial();
		UpdateResidents();
		for (auto& resource : m_resources)
		{
			if (resource.remaining == 0 && m_tick >= resource.readyAt) { resource.remaining = resource.capacity; resource.readyAt = 0; }
		}
		std::erase_if(m_fires, [&](const auto& fire) { return fire.second.expires <= m_tick; });
		auto respawn = [&](Enemy& enemy)
		{
			if (enemy.hp == 0 && m_tick >= enemy.readyAt)
			{
				enemy.hp = enemy.maxHp; enemy.readyAt = 0; if (&enemy != &m_warden) { enemy.position = enemy.home; } enemy.nextAttack = m_tick;
				enemy.slamPhase = Enemy::SlamPhase::Idle; enemy.regularStrikes = 0;
				enemy.melee = {};
				enemy.hit = {};
				enemy.contributions.clear();
			}
		};
		for (auto& enemy : m_enemies) { respawn(enemy); }
		if (m_has_warden) { respawn(m_warden); }
		for (auto& [peer, session] : m_sessions)
		{
			auto& profile = m_profiles.at(session.token);
			ClaimCoins(profile);
			if (session.eatPending && m_tick >= profile.nextAction)
			{
				session.eatPending = false;
				if (profile.hp < 100 && profile.inventory[session.food] > 0) { Eat(profile, session, session.food, session.foodSlot); session.foodSlot = -1; }
				else { session.message = "That food is gone or you are already healthy."; }
			}
			if (session.runExhausted && profile.runEnergyUnits >= 100) { session.runExhausted = false; }
			if (profile.runEnergyUnits < 20) { session.runExhausted = true; }
			const bool mayRun = profile.runEnabled && !session.runExhausted && profile.runEnergyUnits > 0;
			const auto previousPosition = profile.position;
			if (session.action == "talk" && m_residents.contains(session.target))
			{
				const auto& resident = m_residents.at(session.target);
				if (Distance(profile.position, resident.position) <= kReach) { session.path.clear(); session.waypoint = 0; }
				// Repath early once the old path runs out, or the player idles at the resident's stale spot until the next second
				else if (!resident.routine.empty() && (m_tick >= session.residentRepathAt || session.waypoint >= session.path.size()))
				{
					auto path = FindPath(profile.position, resident.position, kReach);
					session.residentRepathAt = m_tick + kRate;
					if (path.empty()) { session.message = "The resident cannot be reached from here."; Stop(session); }
					else { session.path = std::move(path); session.waypoint = 0; }
				}
			}
			if (session.action == "attack" && session.waypoint < session.path.size())
			{
				if (const auto* enemy = FindEnemy(session.target); enemy && WieldsBow(profile) && InAttackReach(profile, *enemy)) { session.path.clear(); session.waypoint = 0; }
			}
			double budget = kStep * (mayRun ? 1.6 : 1.0);
			while (session.waypoint < session.path.size() && budget > 0)
			{
				const auto point = session.path[session.waypoint];
				const auto distance = Distance(profile.position, point);
				if (distance <= budget) { profile.position = point; budget -= distance; ++session.waypoint; }
				else { profile.position.x += (point.x - profile.position.x) / distance * budget; profile.position.z += (point.z - profile.position.z) / distance * budget; budget = 0; }
			}
			session.running = mayRun && Distance(previousPosition, profile.position) > 1e-9;
			// Snapshots carry no velocity for a standing player, so remember which way they last walked for clients that see them arrive
			if (Distance(previousPosition, profile.position) > 1e-9) { session.facing = std::atan2(profile.position.x - previousPosition.x, profile.position.z - previousPosition.z) * 180 / std::numbers::pi; }
			if (session.running)
			{
				profile.runEnergyUnits = std::max(0, profile.runEnergyUnits - 5);
				if (profile.runEnergyUnits < 20) { session.runExhausted = true; session.running = false; }
			}
			else { profile.runEnergyUnits = std::min(2000, profile.runEnergyUnits + 3); }
			if (session.waypoint >= session.path.size())
			{
				if (session.action == "walking")
				{
					// Turn round to face the fire just lit.
					if (session.lookBack && !session.path.empty()) { session.facing = std::atan2(session.path.front().x - profile.position.x, session.path.front().z - profile.position.z) * 180 / std::numbers::pi; }
					Stop(session);
				}
				else { Interact(profile, session); }
			}
			ReconcileBag(profile);
		}
		for (auto& enemy : m_enemies) { TickEnemyCombat(enemy); }
		if (m_has_warden) { TickEnemyCombat(m_warden); }
	}

	void World::Disconnect(PeerId peer)
	{
		const auto found = m_sessions.find(peer);
		if (found != m_sessions.end())
		{
			m_social_profiles[m_profiles.at(found->second.token).id].offlineUntil = m_tick + 30 * kRate;
			m_sessions.erase(found);
		}
	}

	Json World::ActionFeedback(const Profile& profile, const Session& session) const
	{
		std::string phase = session.action == "idle" ? "idle" : session.waypoint < session.path.size() ? "approaching" : "active";
		std::string name;
		int total = 0, progress = 0;
		if (session.action == "gather")
		{
			if (session.gatherInterval == 0 && phase == "active") { phase = "approaching"; }
			const auto resource = std::find_if(m_resources.begin(), m_resources.end(), [&](const Resource& value) { return value.id == session.target; });
			if (resource != m_resources.end())
			{
				name = resource->name;
				total = session.gatherInterval > 0 ? session.gatherInterval : GatherInterval(profile, *resource);
				if (phase == "active" && session.gatherInterval > 0) { progress = static_cast<int>(std::min<std::uint64_t>(total, m_tick - session.gatherStartedAt)); }
			}
		}
		else if (session.action == "interact" || session.action == "work")
		{
			const auto recipe = m_recipes.find(session.recipe);
			const int seconds = recipe != m_recipes.end() ? recipe->second.seconds : 1;
			total = seconds * static_cast<int>(kRate);
			name = recipe != m_recipes.end() ? recipe->second.name : session.target == 603 ? "Buy bread" : "Supply contract";
			if (phase == "active" && session.stationReadyAt > 0) { progress = total - static_cast<int>(std::min<std::uint64_t>(total, session.stationReadyAt > m_tick ? session.stationReadyAt - m_tick : 0)); }
		}
		else if (session.action == "attack") { const auto* enemy = FindEnemy(session.target); name = enemy ? enemy->name : ""; }
		else if (session.action == "talk") { name = m_residents.contains(session.target) ? m_residents.at(session.target).name : "Guide Elowen"; }
		else if (session.action == "pickup") { name = "Pick up item"; }
		else if (session.action == "walking") { name = "Destination"; }
		if (phase == "active" && total == 0) { total = 1; }
		return {{"target", session.target}, {"name", name}, {"phase", phase}, {"progressTicks", progress}, {"totalTicks", total}, {"remaining", session.action == "interact" || session.action == "work" ? session.remaining : 0}};
	}

	Json World::Snapshot(PeerId peer, double radius) const
	{
		PublicPlayers shared;
		const auto text = SnapshotText(peer, radius, shared);
		return text.empty() ? Json{} : Json::parse(text);
	}
	std::string World::SnapshotText(PeerId peer, double radius, PublicPlayers& shared) const
	{
		const auto active = m_sessions.find(peer);
		if (active == m_sessions.end()) { return {}; }
		const auto& self = m_profiles.at(active->second.token);
		Json resources = Json::array(), enemies = Json::array(), groundItems = Json::array(), residents = Json::array(), stories = Json::array();
		for (const auto& [id, resident] : m_residents)
		{
			Json value{{"id", id}, {"x", resident.position.x}, {"z", resident.position.z}, {"action", resident.action}};
			if (!resident.kind.empty()) { value["kind"] = resident.kind; }
			residents.push_back(std::move(value));
		}
		for (const auto& [id, step] : self.localStories) { stories.push_back({{"id", id}, {"step", step}}); }
		// Put self first; other actors never receive private progression fields.
		auto playerText = [&](const Session& session, bool own)
		{
			const auto& profile = m_profiles.at(session.token);
			Json value{{"id", profile.id}, {"name", profile.name}, {"x", profile.position.x}, {"z", profile.position.z}, {"hp", profile.hp}, {"maxHp", 100}, {"action", session.action},
				{"melee", MeleeSnapshot(session.melee)}, {"facing", std::lround(session.facing)}, {"lastDeathTick", profile.lastDeathTick}, {"hit", {{"tick", profile.hit.tick}, {"damage", profile.hit.damage}}}};
			value["appearance"] = profile.appearance;
			value["equipment"] = Json::array();
			for (const auto& [slot, item] : profile.equipment) { value["equipment"].push_back({{"slot", slot}, {"item", item}}); }
			if (own)
			{
				value["xp"] = profile.xp;
				value["inventory"] = Json::array();
				for (const auto& [item, count] : profile.inventory) { if (count > 0) { value["inventory"].push_back({{"item", item}, {"count", count}}); } }
				value["inventorySlots"] = 28; value["slotsUsed"] = SlotsUsed(profile); value["pendingCoins"] = profile.pendingCoins;
			}
			return value.dump();
		};
		// A bounded visual interest set preserves the transport's 64 KiB contract.
		// All sessions remain simulated; density only limits each recipient's view.
		struct VisiblePlayer { bool party; double distance; std::uint64_t id; const Session* session; };
		std::vector<VisiblePlayer> visible;
		const auto ownSocial = m_social_profiles.find(self.id);
		const auto ownParty = ownSocial == m_social_profiles.end() ? 0 : ownSocial->second.party;
		for (const auto& [id, session] : m_sessions)
		{
			if (id == peer) { continue; }
			const auto& profile = m_profiles.at(session.token);
			const auto distance = Distance(self.position, profile.position);
			const auto otherSocial = m_social_profiles.find(profile.id);
			const bool party = ownParty != 0 && otherSocial != m_social_profiles.end() && otherSocial->second.party == ownParty;
			// Players already shown stay until they are clearly past the edge, so walking along it doesn't pop them in and out
			const bool shown = std::binary_search(active->second.visiblePlayers.begin(), active->second.visiblePlayers.end(), profile.id);
			if (distance <= radius || (shown && distance <= radius + kInterestHysteresis)) { visible.push_back({party, distance, profile.id, &session}); }
		}
		std::sort(visible.begin(), visible.end(), [](const VisiblePlayer& a, const VisiblePlayer& b)
		{
			return a.party != b.party ? a.party > b.party : a.distance < b.distance || (a.distance == b.distance && a.id < b.id);
		});
		const std::size_t shownCount = std::min<std::size_t>(63, visible.size());
		std::vector<const std::string*> others;
		active->second.visiblePlayers.clear();
		for (std::size_t index = 0; index < shownCount; ++index)
		{
			auto& text = shared[visible[index].id];
			if (text.empty()) { text = playerText(*visible[index].session, false); }
			others.push_back(&text);
			active->second.visiblePlayers.push_back(visible[index].id);
		}
		std::sort(active->second.visiblePlayers.begin(), active->second.visiblePlayers.end());
		// Distances are worked out once per resource, not inside the comparator, since this runs per recipient every tick
		struct VisibleResource { double distance; const Resource* resource; };
		std::vector<VisibleResource> visibleResources;
		for (const auto& resource : m_resources)
		{
			const double distance = Distance(self.position, resource.position);
			if (distance <= radius) { visibleResources.push_back({distance, &resource}); }
		}
		std::sort(visibleResources.begin(), visibleResources.end(), [](const VisibleResource& a, const VisibleResource& b)
		{
			// Preserve all historical gather nodes in interest before limiting the
			// visual woodland set, just as crowded player interest is bounded above.
			if (a.resource->harvestTree != b.resource->harvestTree) { return !a.resource->harvestTree; }
			return a.distance < b.distance || (a.distance == b.distance && a.resource->id < b.resource->id);
		});
		for (std::size_t index = 0; index < std::min<std::size_t>(256, visibleResources.size()); ++index)
		{
			const auto& resource = *visibleResources[index].resource;
			resources.push_back({{"id", resource.id}, {"available", resource.remaining > 0}, {"remaining", resource.remaining}});
		}
		std::vector<const Enemy*> foes;
		for (const auto& enemy : m_enemies) { foes.push_back(&enemy); }
		if (m_has_warden) { foes.push_back(&m_warden); }
		for (const auto* enemy : foes)
		{
			if (Distance(self.position, enemy->position) <= radius)
			{
				const char* phase = enemy->slamPhase == Enemy::SlamPhase::Windup ? "windup" : enemy->slamPhase == Enemy::SlamPhase::Recovery ? "recovery" : "idle";
				enemies.push_back({{"id", enemy->id}, {"x", enemy->position.x}, {"z", enemy->position.z}, {"hp", enemy->hp}, {"maxHp", enemy->maxHp}, {"alive", enemy->hp > 0}, {"melee", MeleeSnapshot(enemy->melee)}, {"hit", {{"tick", enemy->hit.tick}, {"damage", enemy->hit.damage}}},
				    {"attack", {{"kind", "slam"}, {"phase", phase}, {"sequence", enemy->slamSequence}, {"startTick", enemy->slamStart}, {"impactTick", enemy->slamImpact},
				        {"recoveryEndTick", enemy->slamRecoveryEnd}, {"x", enemy->slamPosition.x}, {"z", enemy->slamPosition.z}, {"radius", kSlamRadius}, {"lastStrikeTick", enemy->lastStrikeTick}}}});
			}
		}
		for (const auto& [id, ground] : m_ground_items)
		{
			if (Distance(self.position, ground.position) <= radius) { groundItems.push_back({{"id", id}, {"item", ground.item}, {"count", ground.count}, {"x", ground.position.x}, {"z", ground.position.z}}); }
		}
		Json fires = Json::array();
		for (const auto& [id, fire] : m_fires) { if (Distance(self.position, fire.position) <= radius) { fires.push_back({{"id", id}, {"tier", fire.tier}, {"x", fire.position.x}, {"z", fire.position.z}, {"seconds", (fire.expires - m_tick + kRate - 1) / kRate}}); } }
		Json snapshot{{"v", 1}, {"type", "state"}, {"tick", m_tick}, {"you", self.id}, {"resources", resources}, {"enemies", enemies}, {"groundItems", groundItems}, {"fires", fires}, {"message", active->second.message}, {"questComplete", self.questComplete}, {"adventureStage", self.adventureStage}, {"contractsCompleted", self.contractsCompleted}, {"skills", self.skillXp}, {"legacyXp", self.legacyXp}, {"bagSlots", ReconciledBag(self)},
			{"movement", {{"runEnabled", self.runEnabled}, {"energy", self.runEnergyUnits / 20}, {"running", active->second.running}}}, {"action", ActionFeedback(self, active->second)},
			{"onlineCount", m_sessions.size()}, {"party", PartySnapshot(self)}, {"partyInvites", InviteSnapshot(self)},
			{"residents", residents}, {"localStories", stories}, {"conversation", active->second.conversation}};
		// Exact UTF-8 JSON bytes include escaped names, nonzero combat clocks and
		// all world records. Leave out the lowest-priority remote actors, never self
		// or a partial record.
		const auto rest = snapshot.dump();
		std::string text = R"({"players":[)" + playerText(active->second, true);
		for (const auto* other : others)
		{
			if (text.size() + 1 + other->size() + 1 + rest.size() > kMaxSnapshotBytes) { break; }
			text += ',';
			text += *other;
		}
		text += "],";
		text.append(rest, 1);
		return text;
	}
}
