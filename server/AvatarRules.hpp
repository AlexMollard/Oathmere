#pragma once

#include <nlohmann/json.hpp>
#include <string_view>

namespace willowmere
{
	inline bool EquipmentSlot(std::string_view slot)
	{
		return slot == "weapon" || slot == "offhand" || slot == "head" || slot == "body" || slot == "hands" || slot == "legs" || slot == "feet" || slot == "trinket";
	}
	inline nlohmann::json DefaultAppearance()
	{
		return {{"bodyType", 0}, {"hair", 0}, {"skin", 0}, {"hairColor", 0}, {"clothing", 0}, {"beard", false}};
	}
	inline bool ValidAppearance(const nlohmann::json& value)
	{
		if (!value.is_object() || value.size() != 6 || !value.contains("beard") || !value.at("beard").is_boolean()) { return false; }
		for (const auto& [field, maximum] : {std::pair{"bodyType", 1}, {"hair", 5}, {"skin", 3}, {"hairColor", 3}, {"clothing", 1}})
		{
			if (!value.contains(field)) { return false; }
			const auto& number = value.at(field);
			if (!number.is_number_integer() || (!number.is_number_unsigned() && number.get<std::int64_t>() < 0) || number.get<std::uint64_t>() > maximum) { return false; }
		}
		return true;
	}
}
