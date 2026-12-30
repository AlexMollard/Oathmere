#pragma once

#include <algorithm>
#include <array>
#include <map>
#include <string>

namespace willowmere
{
	inline constexpr std::array<const char*, 9> kSkillIds{"woodcutting", "mining", "fishing", "cooking", "smithing", "leatherworking", "fletching", "firemaking", "combat"};
	inline constexpr int kMaximumLevel = 50;
	inline constexpr int XpForLevel(int level) { return 25 * level * (level - 1); }
	inline constexpr int kMaximumSkillXp = XpForLevel(kMaximumLevel);
	inline constexpr int SkillLevel(int xp)
	{
		int level = 1;
		while (level < kMaximumLevel && xp >= XpForLevel(level + 1)) { ++level; }
		return level;
	}
	// Two percent faster per level past the requirement (at most 20) and ten per tool tier to spare (at most 30).
	inline constexpr int GatherTicks(int base, int levelsAbove, int toolsAbove)
	{
		return std::max(1, base * (100 - 2 * std::clamp(levelsAbove, 0, 10) - 10 * std::clamp(toolsAbove, 0, 3)) / 100);
	}
	inline std::map<std::string, int> EmptySkills()
	{
		std::map<std::string, int> result;
		for (const auto* id : kSkillIds) { result.emplace(id, 0); }
		return result;
	}
}
