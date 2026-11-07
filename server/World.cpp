#include "World.hpp"

#include <algorithm>
#include <cmath>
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
		constexpr double kStep = 4.0 / World::kRate;
		double Distance(Point a, Point b) { return std::hypot(a.x - b.x, a.z - b.z); }
		Point Position(const Json& value) { return {value.at("x").get<double>(), value.at("z").get<double>()}; }
		bool Keys(const Json& packet, std::initializer_list<std::string_view> allowed)
		{
			if (packet.size() != allowed.size()) { return false; }
			for (const auto& key : allowed) { if (!packet.contains(std::string(key))) { return false; } }
			return true;
		}
		bool Integer(const Json& value) { return value.is_number_integer() && !value.is_boolean(); }
	}

	World::World(Json definition, TokenFactory factory) : m_definition(std::move(definition)), m_token_factory(factory ? std::move(factory) : SecureToken)
	{
		if (m_definition.at("version") != 1) { throw std::runtime_error("Unsupported world version"); }
		if (!m_definition.at("items").is_array() || m_definition.at("items").size() > 128) { throw std::runtime_error("Invalid item catalog"); }
		for (const auto& value : m_definition.at("items"))
		{
			const auto id = value.at("id").get<std::string>();
			Item item;
			if (!value.at("stackable").is_boolean() || !Integer(value.at("attackDamage")) || !Integer(value.at("value"))) { throw std::runtime_error("Invalid item metadata"); }
			item.stackable = value.at("stackable"); item.equipmentSlot = value.at("equipmentSlot"); item.attackDamage = value.at("attackDamage"); item.tool = value.at("tool");
			const double weight = value.at("weight").get<double>();
			if (id.empty() || id.size() > 64 || (item.equipmentSlot != "" && item.equipmentSlot != "weapon") || item.attackDamage < 0 || item.attackDamage > 100
			    || (item.tool != "" && item.tool != "axe" && item.tool != "pickaxe") || !std::isfinite(weight) || weight < 0 || weight > 1000
			    || value.at("value").get<std::int64_t>() < 0 || value.at("value").get<std::uint64_t>() > 1000000
			    || value.at("name").get<std::string>().empty() || value.at("description").get<std::string>().empty() || value.at("icon").get<std::string>().empty()
			    || !m_items.emplace(id, std::move(item)).second) { throw std::runtime_error("Invalid item definition"); }
		}
		for (const auto* id : {"log", "ore", "coin", "bronze_axe", "bronze_pickaxe", "bronze_sword"})
		{
			if (!m_items.contains(id)) { throw std::runtime_error("Required item missing from catalog"); }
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
		m_spawn = Position(m_definition.at("spawn"));
		m_guide = Position(m_definition.at("guide"));
		m_guide_id = m_definition.at("guide").at("id");
		std::set<int> ids{m_guide_id};
		for (const auto& value : m_definition.at("resources"))
		{
			Resource resource;
			resource.id = value.at("id");
			resource.kind = value.at("kind");
			resource.position = Position(value);
			resource.capacity = resource.remaining = value.at("capacity");
			const auto seconds = value.at("respawnSeconds").get<int>();
			if (!ids.insert(resource.id).second || !IsWalkable(resource.position) || resource.capacity < 1 || resource.capacity > 100 || seconds < 1 || seconds > 3600 || (resource.kind != "tree" && resource.kind != "ore"))
			{
				throw std::runtime_error("Invalid resource definition");
			}
			resource.respawnTicks = static_cast<std::uint64_t>(seconds) * kRate;
			m_resources.push_back(std::move(resource));
		}
		const auto& slime = m_definition.at("slime");
		m_enemy.id = slime.at("id");
		m_enemy.position = Position(slime);
		m_enemy.hp = m_enemy.maxHp = slime.at("hp");
		m_enemy.respawnTicks = slime.at("respawnSeconds").get<std::uint64_t>() * kRate;
		if (!ids.insert(m_enemy.id).second || !IsWalkable(m_spawn) || !IsWalkable(m_guide) || !IsWalkable(m_enemy.position) || m_enemy.hp < 1 || m_enemy.hp > 1000 || m_enemy.respawnTicks < kRate || m_enemy.respawnTicks > 3600 * kRate)
		{
			throw std::runtime_error("Invalid actor definition");
		}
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
	bool World::HasTool(const Profile& profile, const std::string& tool) const
	{
		for (const auto& [item, count] : profile.inventory) { if (count > 0 && m_items.at(item).tool == tool) { return true; } }
		for (const auto& [slot, item] : profile.equipment) { if (m_items.at(item).tool == tool) { return true; } }
		return false;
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
	}
	bool World::RewardCoins(Profile& profile, int count) const
	{
		if (CanAdd(profile, "coin", count)) { profile.inventory["coin"] += count; return true; }
		if (profile.pendingCoins > std::numeric_limits<int>::max() - 100 - count) { return false; }
		profile.pendingCoins += count;
		return true;
	}
	void World::ClaimCoins(Profile& profile) const
	{
		if (profile.pendingCoins > 0 && CanAdd(profile, "coin", profile.pendingCoins))
		{
			profile.inventory["coin"] += profile.pendingCoins; profile.pendingCoins = 0;
		}
	}
	void World::GrantExperience(Profile& profile, int amount) const
	{
		constexpr int kMaximumExperience = std::numeric_limits<int>::max() - 100;
		profile.xp += std::min(amount, kMaximumExperience - profile.xp);
	}

	bool World::IsWalkable(Point point) const
	{
		const auto& bounds = m_definition.at("bounds");
		if (!std::isfinite(point.x) || !std::isfinite(point.z) || point.x < bounds.at("minX").get<double>() || point.x >= bounds.at("maxX").get<double>() || point.z < bounds.at("minZ").get<double>() || point.z >= bounds.at("maxZ").get<double>()) { return false; }
		for (const auto& building : m_definition.at("buildings"))
		{
			if (point.x >= building.at("minX").get<double>() && point.x < building.at("maxX").get<double>() && point.z >= building.at("minZ").get<double>() && point.z < building.at("maxZ").get<double>()) { return false; }
		}
		for (const auto& water : m_definition.at("water"))
		{
			if (point.x >= water.at("minX").get<double>() && point.x < water.at("maxX").get<double>() && point.z >= water.at("minZ").get<double>() && point.z < water.at("maxZ").get<double>()) { return false; }
		}
		return true;
	}

	std::vector<Point> World::FindPath(Point from, Point to, double reach) const
	{
		if (!IsWalkable(from) || !IsWalkable(to)) { return {}; }
		if (Distance(from, to) <= reach) { return {from}; }
		const auto& bounds = m_definition.at("bounds");
		const double minX = bounds.at("minX"), minZ = bounds.at("minZ"), cell = bounds.at("cellSize");
		const int width = static_cast<int>(std::ceil((bounds.at("maxX").get<double>() - minX) / cell));
		const int height = static_cast<int>(std::ceil((bounds.at("maxZ").get<double>() - minZ) / cell));
		auto index = [&](Point point) { return static_cast<int>((point.z - minZ) / cell) * width + static_cast<int>((point.x - minX) / cell); };
		auto center = [&](int id) { return Point{minX + (id % width + .5) * cell, minZ + (id / width + .5) * cell}; };
		const int start = index(from), destination = index(to);
		auto heuristic = [&](int id) { return std::abs(id % width - destination % width) + std::abs(id / width - destination / width); };
		using Node = std::pair<int, int>;
		std::priority_queue<Node, std::vector<Node>, std::greater<>> open;
		std::vector<int> costs(width * height, std::numeric_limits<int>::max()), parent(width * height, -1);
		costs[start] = 0;
		open.emplace(heuristic(start), start);
		int found = -1;
		while (!open.empty())
		{
			const auto [score, current] = open.top();
			open.pop();
			if (score != costs[current] + heuristic(current)) { continue; }
			if ((reach == 0 && current == destination) || (reach > 0 && Distance(center(current), to) <= reach)) { found = current; break; }
			const int x = current % width, z = current / width;
			for (auto [dx, dz] : {std::pair{1, 0}, {0, 1}, {-1, 0}, {0, -1}})
			{
				const int nx = x + dx, nz = z + dz;
				if (nx < 0 || nz < 0 || nx >= width || nz >= height) { continue; }
				const int next = nz * width + nx;
				if (!IsWalkable(center(next)) || costs[current] + 1 >= costs[next]) { continue; }
				parent[next] = current;
				costs[next] = costs[current] + 1;
				open.emplace(costs[next] + heuristic(next), next);
			}
		}
		if (found < 0) { return {}; }
		std::vector<Point> path;
		for (int current = found; current != start; current = parent[current]) { path.push_back(center(current)); }
		path.push_back(center(start));
		std::reverse(path.begin(), path.end());
		if (reach == 0) { path.push_back(to); }
		return path;
	}

	Reply World::Hello(PeerId peer, const Json& packet)
	{
		if (m_sessions.contains(peer)) { return {false, "Already joined", {}}; }
		if (!Keys(packet, {"v", "type", "name", "resume"}) || !packet["name"].is_string() || !packet["resume"].is_string()) { return {false, "Invalid hello", {}}; }
		const auto name = packet["name"].get<std::string>();
		auto token = packet["resume"].get<std::string>();
		if (name.empty() || name.size() > 32 || token.size() > 128 || std::any_of(name.begin(), name.end(), [](unsigned char c) { return c < 32 || c == 127; })) { return {false, "Invalid name or credential", {}}; }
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
		session.window = m_tick / kRate;
		m_sessions.emplace(peer, std::move(session));
		return {true, {}, {{"v", 1}, {"type", "welcome"}, {"player", m_profiles.at(token).id}, {"resume", token}, {"tick", m_tick}, {"rate", kRate}}};
	}

	Reply World::Handle(PeerId peer, std::string_view bytes)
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
			if (!packet.contains("seq") || !Integer(packet["seq"]) || (packet["seq"].is_number_integer() && !packet["seq"].is_number_unsigned() && packet["seq"].get<std::int64_t>() <= 0)) { return {false, "Invalid command sequence", {}}; }
			const auto sequence = packet["seq"].get<std::uint64_t>();
			if (sequence <= session.sequence) { return {false, "Stale command sequence", {}}; }
			auto& profile = m_profiles.at(session.token);
			Point destination;
			int target = 0;
			if (type == "equip" || type == "drop" || type == "use")
			{
				const bool fields = type == "equip" ? Keys(packet, {"v", "type", "seq", "item"})
				    : type == "drop" ? Keys(packet, {"v", "type", "seq", "item", "count"}) : Keys(packet, {"v", "type", "seq", "item", "target"});
				if (!fields || !packet.at("item").is_string()) { return {false, "Invalid item command fields", {}}; }
				const auto item = packet.at("item").get<std::string>();
				if (!m_items.contains(item)) { return {false, "Unknown item", {}}; }
				if (type == "drop" && (!Integer(packet.at("count")) || packet.at("count").get<std::int64_t>() < 1 || packet.at("count").get<std::uint64_t>() > 1000000)) { return {false, "Invalid drop count", {}}; }
				if (type == "use" && (!Integer(packet.at("target")) || packet.at("target").get<std::int64_t>() < 1 || packet.at("target").get<std::uint64_t>() > 2147483646)) { return {false, "Invalid use target", {}}; }
				const auto owned = profile.inventory.find(item);
				if (owned == profile.inventory.end() || owned->second < 1) { return {false, "You do not have that item in your backpack", {}, false}; }
				if (type == "equip")
				{
					const auto& slot = m_items.at(item).equipmentSlot;
					if (slot.empty()) { return {false, "That item cannot be equipped", {}, false}; }
					auto replacement = profile;
					--replacement.inventory[item];
					const auto previous = replacement.equipment.find(slot);
					if (previous != replacement.equipment.end())
					{
						if (!CanAdd(replacement, previous->second, 1)) { return {false, "Your backpack is too full to swap equipment", {}, false}; }
						++replacement.inventory[previous->second];
					}
					replacement.equipment[slot] = item; profile = std::move(replacement);
					session.sequence = sequence; session.message = "Equipped " + item + "."; return {true, {}, {}};
				}
				if (type == "drop")
				{
					const int count = packet.at("count");
					if (owned->second < count) { return {false, "You do not have that many items", {}, false}; }
					if (m_ground_items.size() >= 256 || m_next_ground > 2147483646) { return {false, "The ground cannot hold more items", {}, false}; }
					const int id = static_cast<int>(m_next_ground++);
					m_ground_items.emplace(id, GroundItem{id, item, count, profile.position});
					profile.inventory[item] -= count; session.sequence = sequence; session.message = "Dropped " + item + "."; return {true, {}, {}};
				}
				if (item != "log" || packet.at("target") != m_guide_id) { return {false, "That item has no use on this target", {}, false}; }
				type = "use_logs"; target = m_guide_id; destination = m_guide;
			}
			if (type == "unequip")
			{
				if (!Keys(packet, {"v", "type", "seq", "slot"}) || !packet.at("slot").is_string() || packet.at("slot") != "weapon") { return {false, "Invalid equipment slot", {}}; }
				const auto equipped = profile.equipment.find("weapon");
				if (equipped == profile.equipment.end()) { return {false, "Nothing is equipped in that slot", {}, false}; }
				if (!CanAdd(profile, equipped->second, 1)) { return {false, "Your backpack is too full to unequip", {}, false}; }
				++profile.inventory[equipped->second]; profile.equipment.erase(equipped);
				session.sequence = sequence; session.message = "Unequipped weapon."; return {true, {}, {}};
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
			else if (type == "move")
			{
				if (!Keys(packet, {"v", "type", "seq", "x", "z"}) || !packet["x"].is_number() || !packet["z"].is_number()) { return {false, "Invalid move fields", {}}; }
				destination = Position(packet);
			}
			else if (type == "gather" || type == "talk" || type == "attack")
			{
				if (!Keys(packet, {"v", "type", "seq", "target"}) || !Integer(packet["target"]) || packet["target"].get<std::int64_t>() < 1 || packet["target"].get<std::uint64_t>() > 1000000) { return {false, "Invalid interaction fields", {}}; }
				target = packet["target"].get<int>();
				if (type == "talk" && target == m_guide_id) { destination = m_guide; }
				else if (type == "attack" && target == m_enemy.id && m_enemy.hp > 0) { destination = m_enemy.position; }
				else if (type == "gather")
				{
					auto resource = std::find_if(m_resources.begin(), m_resources.end(), [target](const Resource& value) { return value.id == target; });
					if (resource == m_resources.end() || resource->remaining <= 0) { return {false, "Resource unavailable", {}, false}; }
					if (!HasTool(profile, resource->kind == "tree" ? "axe" : "pickaxe")) { return {false, "You need the correct tool to gather that resource", {}, false}; }
					if (!CanAdd(profile, resource->kind == "tree" ? "log" : "ore", 1)) { return {false, "Your backpack is full", {}, false}; }
					destination = resource->position;
				}
				else { return {false, "Unknown or unavailable target", {}, false}; }
			}
			else { return {false, "Unknown command", {}}; }
			auto path = FindPath(profile.position, destination, type == "move" ? 0 : kReach);
			if (path.empty()) { return {false, "Destination blocked or unreachable", {}, false}; }
			session.action = type == "move" ? "walking" : type;
			session.target = target;
			session.path = std::move(path);
			session.waypoint = 0;
			session.sequence = sequence;
			return {true, {}, {}};
		}
		catch (const Json::exception&) { return {false, "Malformed JSON command", {}}; }
		catch (const std::runtime_error& error) { return {false, error.what(), {}}; }
	}

	void World::Stop(Session& session)
	{
		session.action = "idle";
		session.path.clear();
		session.waypoint = 0;
		session.target = 0;
	}

	void World::Interact(Profile& profile, Session& session)
	{
		if (m_tick < profile.nextAction) { return; }
		if (session.action == "pickup")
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
			if (Distance(profile.position, resource->position) > kReach) { return; }
			const std::string item = resource->kind == "tree" ? "log" : "ore";
			if (!HasTool(profile, resource->kind == "tree" ? "axe" : "pickaxe")) { session.message = "You need the correct tool."; Stop(session); return; }
			if (!CanAdd(profile, item, 1)) { session.message = "Your backpack is full."; Stop(session); return; }
			--resource->remaining;
			++profile.inventory[item];
			GrantExperience(profile, resource->kind == "tree" ? 10 : 15);
			session.message = "Gathered one " + item + ".";
			profile.nextAction = m_tick + kRate;
			if (resource->remaining == 0) { resource->readyAt = m_tick + resource->respawnTicks; Stop(session); }
		}
		else if (session.action == "talk" && Distance(profile.position, m_guide) <= kReach)
		{
			if (profile.questComplete) { session.message = "Elowen: Thank you again! The village remembers your help."; }
			else if (profile.inventory["log"] >= 5)
			{
				auto replacement = profile;
				replacement.inventory["log"] -= 5;
				if (!RewardCoins(replacement, 5)) { session.message = "Claim your pending reward before helping again."; Stop(session); return; }
				profile = std::move(replacement);
				GrantExperience(profile, 50);
				profile.questComplete = true;
				session.message = "Elowen: Five logs! Here are five coins. Quest complete.";
			}
			else { session.message = "Elowen: Bring me five logs to help repair the village. I will give you five coins."; }
			profile.nextAction = m_tick + kRate;
			Stop(session);
		}
		else if (session.action == "attack")
		{
			if (m_enemy.hp <= 0) { Stop(session); return; }
			if (Distance(profile.position, m_enemy.position) > kReach) { return; }
			const auto weapon = profile.equipment.find("weapon");
			const int damage = weapon == profile.equipment.end() ? 2 : m_items.at(weapon->second).attackDamage;
			if (m_enemy.hp <= damage && !RewardCoins(profile, 2)) { session.message = "Claim your pending rewards before fighting again."; Stop(session); return; }
			m_enemy.hp = std::max(0, m_enemy.hp - damage);
			profile.nextAction = m_tick + kRate;
			if (m_enemy.hp == 0)
			{
				GrantExperience(profile, 30);
				m_enemy.readyAt = m_tick + m_enemy.respawnTicks;
				session.message = "The meadow slime dissolves. You earned two coins and 30 XP.";
				Stop(session);
			}
		}
	}

	void World::Tick()
	{
		++m_tick;
		for (auto& resource : m_resources)
		{
			if (resource.remaining == 0 && m_tick >= resource.readyAt) { resource.remaining = resource.capacity; resource.readyAt = 0; }
		}
		if (m_enemy.hp == 0 && m_tick >= m_enemy.readyAt) { m_enemy.hp = m_enemy.maxHp; m_enemy.readyAt = 0; m_enemy.nextAttack = m_tick; }
		for (auto& [peer, session] : m_sessions)
		{
			auto& profile = m_profiles.at(session.token);
			ClaimCoins(profile);
			double budget = kStep;
			while (session.waypoint < session.path.size() && budget > 0)
			{
				const auto point = session.path[session.waypoint];
				const auto distance = Distance(profile.position, point);
				if (distance <= budget) { profile.position = point; budget -= distance; ++session.waypoint; }
				else { profile.position.x += (point.x - profile.position.x) / distance * budget; profile.position.z += (point.z - profile.position.z) / distance * budget; budget = 0; }
			}
			if (session.waypoint >= session.path.size())
			{
				if (session.action == "walking") { Stop(session); }
				else { Interact(profile, session); }
			}
		}
		if (m_enemy.hp > 0 && m_tick >= m_enemy.nextAttack)
		{
			for (auto& [peer, session] : m_sessions)
			{
				auto& profile = m_profiles.at(session.token);
				if (session.action == "attack" && Distance(profile.position, m_enemy.position) <= kReach)
				{
					profile.hp -= 8;
					m_enemy.nextAttack = m_tick + kRate;
					if (profile.hp <= 0) { profile.hp = 100; profile.position = m_spawn; session.message = "You wake in the village. Your belongings are safe."; Stop(session); }
					break;
				}
			}
		}
	}

	void World::Disconnect(PeerId peer) { m_sessions.erase(peer); }

	Json World::Snapshot(PeerId peer, double radius) const
	{
		const auto active = m_sessions.find(peer);
		if (active == m_sessions.end()) { return {}; }
		const auto& self = m_profiles.at(active->second.token);
		Json players = Json::array(), resources = Json::array(), enemies = Json::array(), groundItems = Json::array();
		// Put self first; other actors never receive private progression fields.
		auto appendPlayer = [&](const Session& session, bool own)
		{
			const auto& profile = m_profiles.at(session.token);
			if (!own && Distance(self.position, profile.position) > radius) { return; }
			Json value{{"id", profile.id}, {"name", profile.name}, {"x", profile.position.x}, {"z", profile.position.z}, {"hp", profile.hp}, {"maxHp", 100}, {"action", session.action}};
			if (own)
			{
				value["xp"] = profile.xp;
				value["inventory"] = Json::array();
				for (const auto& [item, count] : profile.inventory) { if (count > 0) { value["inventory"].push_back({{"item", item}, {"count", count}}); } }
				value["equipment"] = Json::array();
				for (const auto& [slot, item] : profile.equipment) { value["equipment"].push_back({{"slot", slot}, {"item", item}}); }
				value["inventorySlots"] = 28; value["slotsUsed"] = SlotsUsed(profile); value["pendingCoins"] = profile.pendingCoins;
			}
			players.push_back(std::move(value));
		};
		appendPlayer(active->second, true);
		for (const auto& [id, session] : m_sessions) { if (id != peer) { appendPlayer(session, false); } }
		for (const auto& resource : m_resources)
		{
			if (Distance(self.position, resource.position) <= radius) { resources.push_back({{"id", resource.id}, {"available", resource.remaining > 0}, {"remaining", resource.remaining}}); }
		}
		if (Distance(self.position, m_enemy.position) <= radius) { enemies.push_back({{"id", m_enemy.id}, {"x", m_enemy.position.x}, {"z", m_enemy.position.z}, {"hp", m_enemy.hp}, {"maxHp", m_enemy.maxHp}, {"alive", m_enemy.hp > 0}}); }
		for (const auto& [id, ground] : m_ground_items)
		{
			if (Distance(self.position, ground.position) <= radius) { groundItems.push_back({{"id", id}, {"item", ground.item}, {"count", ground.count}, {"x", ground.position.x}, {"z", ground.position.z}}); }
		}
		return {{"v", 1}, {"type", "state"}, {"tick", m_tick}, {"you", self.id}, {"players", players}, {"resources", resources}, {"enemies", enemies}, {"groundItems", groundItems}, {"message", active->second.message}, {"questComplete", self.questComplete}};
	}
}
