#pragma once

#include <algorithm>
#include <array>
#include <map>
#include <string>

namespace willowmere
{
	inline constexpr std::array<const char*, 4> kSkillIds{"woodcutting", "mining", "smithing", "combat"};
	inline constexpr int kMaximumSkillXp = 9500;
	inline constexpr int SkillLevel(int xp)
	{
		int level = 1;
		while (level < 20 && xp >= 25 * level * (level + 1)) { ++level; }
		return level;
	}
	struct GatherPerk { int intervalTicks; int yield; };
	inline constexpr GatherPerk GatheringPerk(int level)
	{
		return {level >= 10 ? 12 : level >= 2 ? 16 : 20, level >= 5 ? 2 : 1};
	}
	inline std::map<std::string, int> EmptySkills()
	{
		std::map<std::string, int> result;
		for (const auto* id : kSkillIds) { result.emplace(id, 0); }
		return result;
	}
}
