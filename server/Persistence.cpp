#include "World.hpp"

#include <algorithm>
#include <array>
#include <cerrno>
#include <cmath>
#include <fstream>
#include <limits>
#include <set>
#include <span>
#include <stdexcept>
#include <system_error>

#ifdef _WIN32
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <bcrypt.h>
#else
#include <fcntl.h>
#include <sys/random.h>
#include <unistd.h>
#endif

namespace willowmere
{
	 namespace
	 {
		std::uint64_t Unsigned(const Json& object, const char* field, std::uint64_t maximum = std::numeric_limits<std::uint64_t>::max())
		{
			const auto& value = object.at(field);
			if (!value.is_number_integer() || (!value.is_number_unsigned() && value.get<std::int64_t>() < 0)) { throw std::runtime_error(std::string("Saved integer is invalid: ") + field); }
			const auto number = value.get<std::uint64_t>();
			if (number > maximum) { throw std::runtime_error(std::string("Saved integer exceeds range: ") + field); }
			return number;
		}
		constexpr std::uint64_t kSaveVersion = 4;
		constexpr std::array<const char*, 4> kVersion2Skills{"woodcutting", "mining", "smithing", "combat"};
		constexpr std::array<const char*, 7> kVersion3Skills{"woodcutting", "mining", "fishing", "cooking", "smithing", "leatherworking", "combat"};
	 }
	std::string SecureToken()
	{
		std::array<unsigned char, 32> bytes{};
#ifdef _WIN32
		if (BCryptGenRandom(nullptr, bytes.data(), static_cast<ULONG>(bytes.size()), BCRYPT_USE_SYSTEM_PREFERRED_RNG) < 0) { throw std::runtime_error("OS credential generation failed"); }
#else
		std::size_t offset = 0;
		while (offset < bytes.size())
		{
			const auto count = getrandom(bytes.data() + offset, bytes.size() - offset, 0);
			if (count < 0 && errno == EINTR) { continue; }
			if (count <= 0) { throw std::runtime_error("OS credential generation failed"); }
			offset += static_cast<std::size_t>(count);
		}
#endif
		constexpr char kHex[] = "0123456789abcdef";
		std::string token;
		token.reserve(bytes.size() * 2);
		for (const auto byte : bytes) { token += kHex[byte >> 4]; token += kHex[byte & 15]; }
		return token;
	}

	void World::Save(const std::filesystem::path& dataDirectory) const
	{
		if (dataDirectory.empty()) { throw std::runtime_error("An explicit server data directory is required"); }
		const bool created = std::filesystem::create_directories(dataDirectory);
#ifndef _WIN32
		if (created) { std::filesystem::permissions(dataDirectory, std::filesystem::perms::owner_all); }
#else
		(void)created;
#endif
		Json profiles = Json::array(), resources = Json::array(), groundItems = Json::array();
		for (const auto& [token, profile] : m_profiles)
		{
			Json stories = Json::array();
			for (const auto& [id, step] : profile.localStories) { stories.push_back({{"id", id}, {"step", step}}); }
			profiles.push_back({{"token", token}, {"id", profile.id}, {"name", profile.name}, {"x", profile.position.x}, {"z", profile.position.z}, {"hp", profile.hp}, {"xp", profile.xp}, {"inventory", profile.inventory}, {"appearance", profile.appearance},
			    {"equipment", profile.equipment}, {"starterGranted", profile.starterGranted}, {"pendingCoins", profile.pendingCoins}, {"questComplete", profile.questComplete}, {"adventureStage", profile.adventureStage}, {"contractsCompleted", profile.contractsCompleted}, {"nextAction", profile.nextAction}, {"skillXp", profile.skillXp}, {"legacyXp", profile.legacyXp}, {"bagSlots", ReconciledBag(profile)}, {"runEnabled", profile.runEnabled}, {"runEnergy", profile.runEnergyUnits / 20}, {"localStories", stories}});
		}
		for (const auto& resource : m_resources) { resources.push_back({{"id", resource.id}, {"remaining", resource.remaining}, {"readyAt", resource.readyAt}}); }
		for (const auto& [id, ground] : m_ground_items) { groundItems.push_back({{"id", id}, {"item", ground.item}, {"count", ground.count}, {"x", ground.position.x}, {"z", ground.position.z}}); }
		Json enemies = Json::array();
		for (const auto& enemy : m_enemies) { enemies.push_back({{"id", enemy.id}, {"hp", enemy.hp}, {"readyAt", enemy.readyAt}, {"nextAttack", enemy.nextAttack}}); }
		Json saved{{"version", kSaveVersion}, {"tick", m_tick}, {"nextPlayer", m_next_id}, {"nextGround", m_next_ground}, {"groundItems", groundItems}, {"profiles", profiles}, {"resources", resources}, {"enemies", enemies}};
		saved["resourceRevision"] = m_resource_revision;
		if (m_has_warden) { saved["warden"] = {{"hp",m_warden.hp},{"readyAt",m_warden.readyAt},{"nextAttack",m_warden.nextAttack}}; }
		const auto temporary = dataDirectory / "world.json.tmp";
		const auto destination = dataDirectory / "world.json";
		{
			std::ofstream stream(temporary, std::ios::binary | std::ios::trunc);
			stream.exceptions(std::ios::badbit | std::ios::failbit);
			stream << saved.dump(2) << '\n';
			stream.flush();
			stream.close();
		}
#ifdef _WIN32
		if (!MoveFileExW(temporary.c_str(), destination.c_str(), MOVEFILE_REPLACE_EXISTING | MOVEFILE_WRITE_THROUGH)) { throw std::system_error(static_cast<int>(GetLastError()), std::system_category(), "Atomic world replacement failed"); }
#else
		const int file = open(temporary.c_str(), O_RDONLY);
		if (file < 0) { throw std::system_error(errno, std::generic_category(), "Open world temporary"); }
		const int result = fsync(file);
		const int savedError = errno;
		close(file);
		if (result != 0) { throw std::system_error(savedError, std::generic_category(), "Flush world temporary"); }
		std::filesystem::rename(temporary, destination);
		const int directory = open(dataDirectory.c_str(), O_RDONLY | O_DIRECTORY);
		if (directory < 0) { throw std::system_error(errno, std::generic_category(), "Open data directory"); }
		const int directoryResult = fsync(directory);
		const int directoryError = errno;
		close(directory);
		if (directoryResult != 0) { throw std::system_error(directoryError, std::generic_category(), "Flush data directory"); }
#endif
	}

	void World::Load(const std::filesystem::path& dataDirectory)
	{
		if (!m_sessions.empty()) { throw std::runtime_error("Load must precede accepting players"); }
		const auto path = dataDirectory / "world.json";
		if (!std::filesystem::exists(path)) { return; }
		if (std::filesystem::file_size(path) > 32 * 1024 * 1024) { throw std::runtime_error("Saved world exceeds bounded size"); }
		std::ifstream stream(path, std::ios::binary);
		if (!stream) { throw std::runtime_error("Cannot read saved world"); }
		const auto saved = Json::parse(stream);
		const auto version = Unsigned(saved, "version", kSaveVersion);
		if (version < 1 || !saved.at("profiles").is_array() || saved.at("profiles").size() > 10000) { throw std::runtime_error("Invalid saved world format"); }
		// Build and validate a replacement first so a partial/corrupt save cannot mutate the live world.
		World restored(m_definition, m_token_factory);
		restored.m_tick = Unsigned(saved, "tick", std::numeric_limits<std::uint64_t>::max() - 3600 * kRate);
		restored.m_next_id = Unsigned(saved, "nextPlayer", 1000000000);
		if (restored.m_next_id < 1000) { throw std::runtime_error("Invalid saved next player ID"); }
		std::set<std::uint64_t> ids;
		for (const auto& value : saved.at("profiles"))
		{
			const auto token = value.at("token").get<std::string>();
			Profile profile;
			if ((version >= 2) != value.contains("localStories")) { throw std::runtime_error("Incomplete saved local story state"); }
			if (version >= 2)
			{
				const auto& stories = value.at("localStories");
				if (!stories.is_array() || stories.size() > restored.m_local_stories.size()) { throw std::runtime_error("Invalid saved local stories"); }
				for (const auto& entry : stories)
				{
					if (!entry.is_object() || entry.size() != 2 || !entry.contains("id") || !entry.contains("step") || !entry.at("id").is_string() || !entry.at("step").is_string()) { throw std::runtime_error("Invalid saved local story fields"); }
					const auto id = entry.at("id").get<std::string>(), step = entry.at("step").get<std::string>();
					const auto story = restored.m_local_stories.find(id);
					if (story == restored.m_local_stories.end() || (step != "complete" && std::none_of(story->second.steps.begin(), story->second.steps.end(), [&](const StoryStep& candidate) { return candidate.id == step; }))
						|| !profile.localStories.emplace(id, step).second) { throw std::runtime_error("Unknown or repeated saved local story step"); }
				}
			}
			if (value.contains("appearance"))
			{
				if (!ValidAppearance(value.at("appearance"))) { throw std::runtime_error("Invalid saved appearance"); }
				profile.appearance = value.at("appearance");
			}
			profile.id = Unsigned(value, "id", restored.m_next_id - 1);
			profile.name = value.at("name");
			profile.position = {value.at("x"), value.at("z")};
			profile.hp = static_cast<int>(Unsigned(value, "hp", 100));
			if (value.contains("runEnabled") != value.contains("runEnergy")) { throw std::runtime_error("Incomplete saved movement state"); }
			if (value.contains("runEnabled"))
			{
				if (!value.at("runEnabled").is_boolean()) { throw std::runtime_error("Invalid saved run preference"); }
				profile.runEnabled = value.at("runEnabled");
				profile.runEnergyUnits = static_cast<int>(Unsigned(value, "runEnergy", 100)) * 20;
			}
			profile.xp = static_cast<int>(Unsigned(value, "xp", std::numeric_limits<int>::max() - 100));
			if (value.contains("skillXp") != value.contains("legacyXp")) { throw std::runtime_error("Incomplete saved skill progression"); }
			if (value.contains("skillXp"))
			{
				const auto& skills = value.at("skillXp");
				// Later versions brought more skills; older characters start those at zero.
				const auto saved = version >= 4 ? std::span<const char* const>(kSkillIds) : version == 3 ? std::span<const char* const>(kVersion3Skills) : std::span<const char* const>(kVersion2Skills);
				if (!skills.is_object() || skills.size() != saved.size()) { throw std::runtime_error("Invalid saved skills"); }
				for (const auto* id : saved) { profile.skillXp.at(id) = static_cast<int>(Unsigned(skills, id, kMaximumSkillXp)); }
				profile.legacyXp = static_cast<int>(Unsigned(value, "legacyXp", profile.xp));
			}
			else { profile.legacyXp = profile.xp; }
			if (!value.at("inventory").is_object()) { throw std::runtime_error("Invalid saved inventory object"); }
			for (auto item = value.at("inventory").begin(); item != value.at("inventory").end(); ++item)
			{
				profile.inventory.emplace(item.key(), static_cast<int>(Unsigned(value.at("inventory"), item.key().c_str(), std::numeric_limits<int>::max() - 100)));
			}
			profile.questComplete = value.at("questComplete");
			profile.adventureStage = value.contains("adventureStage") ? static_cast<int>(Unsigned(value, "adventureStage", 4)) : (profile.questComplete ? 1 : 0);
			profile.contractsCompleted = value.contains("contractsCompleted") ? static_cast<int>(Unsigned(value, "contractsCompleted", 1000000)) : 0;
			if (profile.questComplete != (profile.adventureStage > 0) || (profile.contractsCompleted > 0 && profile.adventureStage != 4)) { throw std::runtime_error("Inconsistent adventure progression"); }
			profile.nextAction = Unsigned(value, "nextAction", restored.m_tick + 1200);
			if (token.size() < 16 || token.size() > 128 || profile.id < 1000 || profile.id >= restored.m_next_id || !ids.insert(profile.id).second
			    || !std::isfinite(profile.position.x) || !std::isfinite(profile.position.z) || profile.hp < 1 || profile.hp > 100 || profile.xp < 0 || profile.name.empty() || profile.name.size() > 32)
			{
				throw std::runtime_error("Invalid saved profile");
			}
			// Content updates may block formerly safe ground. Keep identity/progression and only relocate.
			if (!restored.IsWalkable(profile.position)) { profile.position = restored.m_spawn; }
			for (const auto& [item, count] : profile.inventory)
			{
				if (!restored.m_items.contains(item) || count < 0) { throw std::runtime_error("Invalid saved inventory"); }
			}
			const int itemFields = static_cast<int>(value.contains("starterGranted")) + static_cast<int>(value.contains("equipment")) + static_cast<int>(value.contains("pendingCoins"));
			if (itemFields != 0 && itemFields != 3) { throw std::runtime_error("Incomplete saved item profile state"); }
			if (value.contains("starterGranted"))
			{
				if (!value.at("starterGranted").is_boolean()) { throw std::runtime_error("Invalid starter migration flag"); }
				profile.starterGranted = value.at("starterGranted");
			}
			if (value.contains("pendingCoins")) { profile.pendingCoins = static_cast<int>(Unsigned(value, "pendingCoins", std::numeric_limits<int>::max() - 100)); }
			if (value.contains("equipment"))
			{
				if (!value.at("equipment").is_object()) { throw std::runtime_error("Invalid saved equipment"); }
				for (auto entry = value.at("equipment").begin(); entry != value.at("equipment").end(); ++entry)
				{
					const auto item = entry.value().get<std::string>();
					if (!EquipmentSlot(entry.key()) || !restored.m_items.contains(item) || restored.m_items.at(item).equipmentSlot != entry.key()) { throw std::runtime_error("Invalid saved equipment item"); }
					profile.equipment.emplace(entry.key(), item);
				}
			}
			if (value.contains("bagSlots"))
			{
				const auto& slots = value.at("bagSlots");
				if (!slots.is_array() || slots.size() != profile.bagSlots.size()) { throw std::runtime_error("Invalid saved backpack slots"); }
				std::map<std::string, int> represented; int occupied = 0;
				for (std::size_t index = 0; index < slots.size(); ++index)
				{
					if (!slots[index].is_string()) { throw std::runtime_error("Invalid saved backpack item"); }
					const auto item = slots[index].get<std::string>();
					if (!item.empty())
					{
						const auto inventory = profile.inventory.find(item);
						if (!restored.m_items.contains(item) || inventory == profile.inventory.end() || inventory->second < 1
							|| ++represented[item] > (restored.m_items.at(item).stackable ? 1 : inventory->second)) { throw std::runtime_error("Saved backpack exceeds inventory ownership"); }
						++occupied;
					}
					profile.bagSlots[index] = item;
				}
				if (occupied != std::min(28, restored.SlotsUsed(profile))) { throw std::runtime_error("Saved backpack omits inventory items"); }
			}
			restored.GrantStarter(profile); restored.ReconcileBag(profile);
			if (!restored.m_profiles.emplace(token, std::move(profile)).second) { throw std::runtime_error("Duplicate saved credential"); }
		}
		if (saved.contains("groundItems") != saved.contains("nextGround")) { throw std::runtime_error("Incomplete saved ground item state"); }
		if (saved.contains("groundItems"))
		{
			if (!saved.at("groundItems").is_array() || saved.at("groundItems").size() > kMaxGroundItems) { throw std::runtime_error("Invalid saved ground items"); }
			restored.m_next_ground = Unsigned(saved, "nextGround", 2147483647);
			if (restored.m_next_ground < 1000000) { throw std::runtime_error("Invalid next ground item ID"); }
			for (const auto& value : saved.at("groundItems"))
			{
				GroundItem ground;
				ground.id = static_cast<int>(Unsigned(value, "id", restored.m_next_ground - 1));
				ground.item = value.at("item"); ground.count = static_cast<int>(Unsigned(value, "count", 1000000)); ground.position = {value.at("x"), value.at("z")};
				if (ground.id < 1000000 || ground.count < 1 || !restored.m_items.contains(ground.item) || !std::isfinite(ground.position.x) || !std::isfinite(ground.position.z)
				    || !restored.m_ground_items.emplace(ground.id, ground).second) { throw std::runtime_error("Invalid saved ground item"); }
				if (!restored.IsWalkable(ground.position)) { restored.m_ground_items.at(ground.id).position = restored.m_spawn; }
			}
		}
		const auto resourceRevision = saved.contains("resourceRevision") ? Unsigned(saved, "resourceRevision", restored.m_resource_revision) : 1;
		if (resourceRevision == 0 || !saved.at("resources").is_array() || saved.at("resources").size() > restored.m_resources.size() + restored.m_retired_resources.size()) { throw std::runtime_error("Saved resources do not match world"); }
		std::set<int> resourceIds;
		for (const auto& value : saved.at("resources"))
		{
			const auto id = static_cast<int>(Unsigned(value, "id", 1000000));
			if (restored.m_retired_resources.contains(id) && resourceIds.insert(id).second) { continue; }
			auto resource = std::find_if(restored.m_resources.begin(), restored.m_resources.end(), [id](const Resource& entry) { return entry.id == id; });
			if (resource == restored.m_resources.end() || !resourceIds.insert(id).second) { throw std::runtime_error("Unknown saved resource"); }
			resource->remaining = static_cast<int>(Unsigned(value, "remaining", resource->capacity));
			resource->readyAt = Unsigned(value, "readyAt", restored.m_tick + resource->respawnTicks);
			if (resource->remaining < 0 || resource->remaining > resource->capacity) { throw std::runtime_error("Invalid saved resource capacity"); }
		}
		// Missing records are only valid for additions explicitly authored after the
		// save's resource revision. Older nodes must never silently reset on corruption.
		for (const auto& resource : restored.m_resources)
		{
			if (resource.introducedRevision <= resourceRevision && !resourceIds.contains(resource.id)) { throw std::runtime_error("Saved world omits a required resource"); }
		}
		auto readEnemy = [&](const Json& value, Enemy& enemy)
		{
			enemy.hp = static_cast<int>(Unsigned(value, "hp", enemy.maxHp));
			enemy.readyAt = Unsigned(value, "readyAt", restored.m_tick + enemy.respawnTicks);
			enemy.nextAttack = Unsigned(value, "nextAttack", restored.m_tick + 200);
		};
		if (version < 3) { readEnemy(saved.at("enemy"), restored.m_enemies.front()); }
		else
		{
			if (!saved.at("enemies").is_array() || saved.at("enemies").size() > 64) { throw std::runtime_error("Invalid saved enemies"); }
			std::set<std::uint64_t> enemyIds;
			for (const auto& value : saved.at("enemies"))
			{
				const auto id = Unsigned(value, "id", 1000000);
				if (!enemyIds.insert(id).second) { throw std::runtime_error("Duplicate saved enemy"); }
				// An enemy that later content removed has nothing left to restore.
				if (auto* enemy = restored.FindEnemy(static_cast<int>(id)); enemy && enemy != &restored.m_warden) { readEnemy(value, *enemy); }
			}
		}
		if (saved.contains("warden") && restored.m_has_warden) { readEnemy(saved.at("warden"), restored.m_warden); }
		restored.UpdateResidents();
		if (version < kSaveVersion)
		{
			// Saving replaces world.json, so keep what the previous server could still read.
			const auto backup = dataDirectory / ("world.v" + std::to_string(version) + ".json");
			if (!std::filesystem::exists(backup)) { std::filesystem::copy_file(path, backup); }
		}
		*this = std::move(restored);
	}
}
