// Plays a fresh character through the real world rules and prints how long each milestone takes.
// Usage: OathmerePacing [maximum hours] [stop level] [skill to take on to the cap]
#include <cmath>
#include <cstdlib>
#include <fstream>
#include <iostream>
#include "World.hpp"

using namespace willowmere;

namespace
{
	const std::vector<std::string> kMetals{"copper", "iron", "steel"};
	const std::vector<std::string> kPieces{"pickaxe", "axe", "sword", "shield", "body", "legs", "helm", "gauntlets", "boots", "charm"};
	const std::map<std::string, std::string> kSlots{{"sword","weapon"},{"shield","offhand"},{"body","body"},{"legs","legs"},{"helm","head"},{"gauntlets","hands"},{"boots","feet"},{"charm","trinket"}};

	struct Bot
	{
		Json d;
		World world;
		Json self, snap;
		std::uint64_t seq = 0, deaths = 0, lastDeath = 0, kills = 0, limit = 0;
		std::map<std::string, int> bag, skills;
		std::map<std::string, std::string> worn;
		std::map<std::string, Json> items, recipes;
		std::map<std::string, std::uint64_t> spent;
		std::map<int, std::uint64_t> emptyUntil;
		std::string training;
		std::set<std::string> handTools;

		Bot(Json definition) : d(definition), world(std::move(definition))
		{
			for (const auto& value : d["items"]) { items[value["id"]] = value; }
			for (const auto& value : d["recipes"]) { if (value.contains("tool")) { handTools.insert(value["tool"]); } if (value.contains("output")) { recipes[value["id"]] = value; } }
			const auto reply = world.Handle(1, Json{{"v",1},{"type","hello"},{"name","Playtest"},{"resume",""}}.dump());
			if (!reply.accepted) { throw std::runtime_error("hello: " + reply.error); }
			Sync(); Send({{"type","run"},{"enabled",true}});
		}
		std::string Clock() const { const auto s = world.TickCount() / World::kRate; char text[16]; std::snprintf(text, sizeof(text), "%2dh%02dm", int(s / 3600), int(s / 60 % 60)); return text; }
		void Sync()
		{
			snap = world.Snapshot(1, 1); self = snap["players"][0]; bag.clear(); worn.clear();
			for (const auto& value : self["inventory"]) { bag[value["item"]] = value["count"]; }
			for (const auto& value : self["equipment"]) { worn[value["slot"]] = value["item"]; }
			for (const auto& [name, xp] : snap["skills"].items())
			{
				const int before = SkillLevel(skills[name]); skills[name] = xp; const int now = SkillLevel(xp);
				if (now / 10 > before / 10 || (now >= 25 && before < 25)) { std::cout << Clock() << "  " << name << " " << now << "\n"; }
			}
			if (self["lastDeathTick"].get<std::uint64_t>() != lastDeath) { lastDeath = self["lastDeathTick"]; ++deaths; }
		}
		void Wait(int ticks)
		{
			for (int i = 0; i < ticks; ++i) { world.Tick(); }
			spent[training] += ticks; Sync(); if (std::getenv("PACE_TRACE") && world.TickCount() / 6000 != (world.TickCount() - ticks) / 6000) { std::cout << Clock() << "    " << training << " at " << self["x"] << "," << self["z"] << " hp " << self["hp"] << " " << self["action"] << " " << Json(bag).dump() << " " << Json(skills).dump() << std::endl; }
			if (world.TickCount() > limit) { throw std::runtime_error("time limit"); }
		}
		bool Send(Json command, std::string* error = nullptr)
		{
			command["v"] = 1; command["seq"] = ++seq; auto reply = world.Handle(1, command.dump());
			if (!reply.accepted && reply.error.find("rate") != std::string::npos) { Wait(20); command["seq"] = ++seq; reply = world.Handle(1, command.dump()); }
			if (error) { *error = reply.error; }
			if (!reply.accepted && std::getenv("PACE_TRACE")) { std::cout << Clock() << "    refused " << command.dump() << " " << reply.error << "\n"; }
			return reply.accepted;
		}
		int Level(const std::string& skill) { return SkillLevel(skills[skill]); }
		int Have(const std::string& item) const { const auto found = bag.find(item); return found == bag.end() ? 0 : found->second; }
		int Free() const { return 28 - self["slotsUsed"].get<int>(); }
		int Tier(const std::string& item) const { return items.at(item).value("tier", 0); }
		int ToolTier(const std::string& tool) const
		{
			int best = -1;
			for (const auto& [id, count] : bag) { if (count > 0 && items.at(id)["tool"] == tool) { best = std::max(best, Tier(id)); } }
			for (const auto& [slot, id] : worn) { if (items.at(id)["tool"] == tool) { best = std::max(best, Tier(id)); } }
			return best;
		}
		double Away(const Json& at) const { return std::hypot(self["x"].get<double>() - at["x"].get<double>(), self["z"].get<double>() - at["z"].get<double>()); }
		void Drop(const std::string& item, int count) { if (count > 0) { Send({{"type","drop"},{"item",item},{"count",count}}); Sync(); } }
		// Keeps tools, a few meals and what the current job needs; everything else would be sold or banked by a person.
		void Tidy(const std::set<std::string>& keep)
		{
			const auto carried = bag; int meals = 0;
			for (const auto& [id, count] : carried)
			{
				if (id == "coin" || count < 1 || keep.contains(id) || handTools.contains(id)) { continue; }
				const auto& item = items.at(id); const std::string tool = item["tool"];
				if (!tool.empty() && Tier(id) == ToolTier(tool)) { Drop(id, count - 1); continue; }
				if (item.contains("heal")) { const int room = std::max(0, 3 - meals); meals += std::min(room, count); Drop(id, count - room); continue; }
				Drop(id, count);
			}
		}
		bool Gather(const Json& rule, int count)
		{
			const std::string item = rule["item"]; const int goal = Have(item) + count; int failures = 0;
			while (Have(item) < goal && failures < 240)
			{
				if (Free() < 1) { return Have(item) > 0; }
				const Json* best = nullptr; double distance = 1e9;
				for (const auto& node : d["resources"])
				{
					if (node["kind"] != rule["kind"] || node.value("tier", 1) != rule["tier"]) { continue; }
					const auto empty = emptyUntil.find(node["id"]); if (empty != emptyUntil.end() && empty->second > world.TickCount()) { continue; }
					if (Away(node) < distance) { distance = Away(node); best = &node; }
				}
				if (!best) { Wait(20); ++failures; continue; }
				if (!Send({{"type","gather"},{"target",(*best)["id"]}})) { emptyUntil[(*best)["id"]] = world.TickCount() + 400; ++failures; continue; }
				int before = Have(item), idle = 0;
				while (Have(item) < goal && Free() > 0 && self["action"] == "gather" && idle < 900) { Wait(10); idle += 10; if (Have(item) != before) { before = Have(item); idle = 0; } }
				if (Have(item) < goal) { emptyUntil[(*best)["id"]] = world.TickCount() + 20 * (*best).value("respawnSeconds", 30) / 2; }
			}
			return Have(item) >= goal;
		}
		void Eat()
		{
			std::string best; int heal = 0; const int missing = 100 - self["hp"].get<int>();
			for (const auto& [id, count] : bag) { const int value = items.at(id).value("heal", 0); if (count > 0 && value > heal && (value <= missing + 15 || best.empty())) { best = id; heal = value; } }
			if (!best.empty()) { Send({{"type","eat"},{"item",best}}); }
		}
		bool Fight(const std::string& kind)
		{
			if (worn["weapon"].empty() || !items.at(worn["weapon"])["tool"].get<std::string>().empty())
			{
				std::string best; for (const auto& [id, count] : bag) { if (count > 0 && items.at(id)["equipmentSlot"] == "weapon" && items.at(id).value("requiredCombatLevel", 0) <= Level("combat") && (best.empty() || items.at(id)["attackDamage"] > items.at(best)["attackDamage"])) { best = id; } }
				if (!best.empty()) { Send({{"type","equip"},{"item",best}}); Sync(); }
			}
			for (int attempt = 0; attempt < 200; ++attempt)
			{
				const Json* best = nullptr; double distance = 1e9;
				for (const auto& foe : d["enemies"])
				{
					if (foe["kind"] != kind) { continue; }
					const auto empty = emptyUntil.find(foe["id"]); if (empty != emptyUntil.end() && empty->second > world.TickCount()) { continue; }
					if (Away(foe) < distance) { distance = Away(foe); best = &foe; }
				}
				if (!best || !Send({{"type","attack"},{"target",(*best)["id"]}})) { if (best) { emptyUntil[(*best)["id"]] = world.TickCount() + 60; } Wait(20); continue; }
				const auto xp = skills["combat"]; const auto died = deaths;
				for (int ticks = 0; ticks < 3000 && self["action"] == "attack" && skills["combat"] == xp; ticks += 5) { Wait(5); if (self["hp"].get<int>() < 50) { Eat(); } }
				if (deaths != died) { Wait(100); return false; }
				if (skills["combat"] != xp || Level("combat") >= kMaximumLevel) { ++kills; emptyUntil[(*best)["id"]] = world.TickCount() + 20 * (*best)["respawnSeconds"].get<int>(); return true; }
			}
			return false;
		}
		bool Craft(const Json& recipe, int times)
		{
			const std::string out = recipe["output"]["item"];
			for (int i = 0; i < times; ++i)
			{
				const int before = Have(out); std::string error;
				const bool sent = recipe["command"] == "work" ? Send({{"type","work"},{"target",recipe["target"]},{"recipe",recipe["id"]}}, &error) : Send({{"type","interact"},{"target",recipe["target"]}}, &error);
				if (!sent) { if (i == 0) { std::cout << Clock() << "  refused " << recipe["id"] << ": " << error << "\n"; } return i > 0; }
				for (int ticks = 0; ticks < 2400 && Have(out) == before; ticks += 5) { Wait(5); }
				if (Have(out) == before) { std::cout << Clock() << "  stuck on " << recipe["id"] << ": " << snap["message"] << "\n"; return false; }
			}
			return true;
		}
		const Json* RecipeFor(const std::string& item) const
		{
			for (const auto& [id, recipe] : recipes) { if (recipe["output"]["item"] == item && item != "coin") { return &recipe; } }
			return nullptr;
		}
		bool CanMake(const std::string& item, int depth = 0)
		{
			if (Have(item) > 0) { return true; }
			for (const auto& rule : d["gathering"]) { if (rule["item"] == item) { const std::string kind = rule["kind"]; return Level(kind == "tree" ? "woodcutting" : kind == "ore" ? "mining" : "fishing") >= rule["level"] && ToolTier(kind == "tree" ? "axe" : kind == "ore" ? "pickaxe" : "rod") >= rule["toolTier"]; } }
			if (const auto* recipe = RecipeFor(item); recipe && depth < 5)
			{
				if (Level((*recipe)["requiredSkill"]) < (*recipe)["requiredLevel"]) { return false; }
				for (const auto& [input, count] : (*recipe)["inputs"].items()) { if (!CanMake(input, depth + 1)) { return false; } }
				return true;
			}
			for (const auto& foe : d["enemies"]) { for (const auto& drop : foe.value("drops", Json::array())) { if (drop["item"] == item && Safe(foe)) { return true; } } }
			return false;
		}
		// A person fights what they can beat on about three meals.
		bool Safe(const Json& foe)
		{
			int block = 0, damage = 2 + Level("combat") / 3; for (const auto& [slot, id] : worn) { block += items.at(id).value("block", 0); if (slot != "weapon") { damage += items.at(id)["attackDamage"].get<int>(); } }
			int weapon = 0; const auto test = [&](const std::string& id) { if (items.at(id)["equipmentSlot"] == "weapon" && items.at(id).value("requiredCombatLevel", 0) <= Level("combat")) { weapon = std::max(weapon, items.at(id)["attackDamage"].get<int>()); } };
			for (const auto& [id, count] : bag) { if (count > 0) { test(id); } } for (const auto& [slot, id] : worn) { test(id); }
			const double swings = std::ceil(foe["hp"].get<double>() / std::max(1, weapon + damage)); const double taken = swings * 32 / foe["attackTicks"].get<double>() * foe["damage"].get<double>() * (1 - std::min(block, 70) / 100.0);
			return taken < 90;
		}
		bool Get(const std::string& item, int count, int depth = 0)
		{
			for (int round = 0; round < 60 && Have(item) < count; ++round)
			{
				const int need = count - Have(item); bool moved = false;
				for (const auto& rule : d["gathering"]) { if (rule["item"] == item) { if (rule["kind"] == "fish" && ToolTier("rod") < 0 && !Buy("reed_rod")) { return false; } if (!Gather(rule, need)) { return false; } moved = true; break; } }
				if (moved) { continue; }
				if (item == "bread") { if (Have("coin") < 2 && !Coins(need * 2)) { return false; } const int before = Have(item); if (!Send({{"type","interact"},{"target",603}})) { return false; } for (int t = 0; t < 1200 && Have(item) == before; t += 5) { Wait(5); } if (Have(item) == before) { return false; } continue; }
				if (item == "coin") { if (!Coins(count)) { return false; } continue; }
				if (const auto* recipe = RecipeFor(item))
				{
					if (depth > 5) { return false; }
					if (!Make(*recipe, Batches(*recipe, need), depth)) { return false; }
					continue;
				}
				for (const auto& foe : d["enemies"]) { for (const auto& drop : foe.value("drops", Json::array())) { if (!moved && drop["item"] == item) { if (!Meals()) { return false; } if (Free() < 3) { for (const auto& other : foe["drops"]) { if (other["item"] != item) { Drop(other["item"], Have(other["item"])); } } if (Free() < 2) { return Have(item) > 0; } } Fight(foe["kind"]); moved = true; } } }
				if (!moved) { return false; }
			}
			return Have(item) >= count;
		}
		bool Make(const Json& recipe, int batch, int depth = 0)
		{
			if (recipe.contains("tool") && Have(recipe["tool"]) < 1 && !Buy(recipe["tool"])) { return false; }
			for (const auto& [input, each] : recipe["inputs"].items()) { if (!Get(input, each.get<int>() * batch, depth + 1)) { return false; } }
			return Craft(recipe, batch);
		}
		static int Batches(const Json& recipe, int count) { const int each = recipe["output"]["count"]; return (count + each - 1) / each; }
		// Raw materials behind one of an item that can itself be made.
		static double Raw(const Json& made) { double each = 0; for (const auto& [part, n] : made["inputs"].items()) { each += n.get<double>(); } return each / made["output"]["count"].get<double>(); }
		bool Coins(int count) { for (int i = 0; i < 40 && Have("coin") < count; ++i) { Fight(Safe(Foe("rat")) ? "rat" : "slime"); } return Have("coin") >= count; }
		const Json& Foe(const std::string& kind) const { for (const auto& foe : d["enemies"]) { if (foe["kind"] == kind) { return foe; } } throw std::runtime_error("no " + kind); }
		bool Buy(const std::string& item)
		{
			int price = 0; for (const auto& row : d["shop"]["stock"]) { if (row["item"] == item) { price = row["price"]; } }
			if (!Coins(price)) { return false; }
			const auto& guide = d["guide"]; Send({{"type","talk"},{"target",guide["id"]}});
			for (int t = 0; t < 1200 && Away(guide) > 1.9; t += 5) { Wait(5); }
			Wait(5); const bool bought = Send({{"type","trade"},{"target",guide["id"]},{"item",item}}); Sync(); return bought;
		}
		bool Meals()
		{
			int meals = 0; for (const auto& [id, count] : bag) { if (items.at(id).contains("heal")) { meals += count; } }
			if (meals >= 1 || self["hp"].get<int>() > 60) { return true; }
			for (const auto* fish : {"pike", "perch", "minnow"}) { if (CanMake(fish)) { return Get(fish, 5); } }
			return true;
		}
		void Wear(const std::string& item)
		{
			const std::string slot = items.at(item)["equipmentSlot"]; std::string error;
			if (!Send({{"type","equip"},{"item",item}}, &error)) { std::cout << Clock() << "  cannot equip " << item << ": " << error << "\n"; } Sync();
		}
		bool Upgrade()
		{
			for (std::size_t tier = 0; tier < kMetals.size(); ++tier)
			{
				bool complete = true;
				for (const auto& piece : kPieces)
				{
					const std::string item = kMetals[tier] + "_" + piece; const auto& info = items.at(item); const int want = int(tier) + 1;
					const auto slot = kSlots.find(piece); const auto current = slot == kSlots.end() ? worn.end() : worn.find(slot->second);
					if (slot == kSlots.end() ? ToolTier(piece) >= want : (current != worn.end() && items.at(current->second)["tool"] == "" && Tier(current->second) >= want) || (piece == "sword" && Have(item) > 0)) { continue; }
					complete = false;
					if (info.value("requiredCombatLevel", 0) > Level("combat") || !CanMake(item)) { continue; }
					// Smithing decides when; do not make copper pieces once iron ones are open.
					bool better = false; for (std::size_t next = tier + 1; next < kMetals.size(); ++next) { const std::string finer = kMetals[next] + "_" + piece; better |= items.at(finer).value("requiredCombatLevel", 0) <= Level("combat") && CanMake(finer); }
					if (better) { continue; }
					training = "gear"; Tidy({"copper_bar", "iron_bar", "steel_bar", "leather", "ghoul_tooth", "wight_bone"});
					if (!Get(item, 1)) { continue; }
					std::cout << Clock() << "  made " << item << "\n"; if (slot != kSlots.end()) { Wear(item); }
					return true;
				}
				if (complete && !done.contains(kMetals[tier])) { done.insert(kMetals[tier]); std::cout << Clock() << "  FULL " << kMetals[tier] << " kit\n"; }
			}
			for (const auto* rod : {"elm_rod", "bound_rod"}) { if (ToolTier("rod") >= 0 && ToolTier("rod") < Tier(rod) && CanMake(rod)) { training = "gear"; Tidy({"leather", "hound_leather"}); if (Get(rod, 1)) { std::cout << Clock() << "  made " << rod << "\n"; return true; } } }
			return false;
		}
		std::set<std::string> done;
		void Train(const std::string& skill)
		{
			training = skill;
			const std::map<std::string, std::string> gathering{{"woodcutting","tree"},{"mining","ore"},{"fishing","fish"}};
			if (const auto kind = gathering.find(skill); kind != gathering.end())
			{
				Json best; for (const auto& rule : d["gathering"]) { if (rule["kind"] == kind->second && (rule["kind"] == "fish" && ToolTier("rod") < 0 ? rule["tier"] == 1 : CanMake(rule["item"]))) { best = rule; } }
				Tidy({}); Get(best["item"], 14); return;
			}
			if (skill == "combat")
			{
				std::string best = "slime"; double value = 0;
				for (const auto& foe : d["enemies"]) { if (Safe(foe) && foe["xp"].get<double>() > value) { value = foe["xp"]; best = foe["kind"]; } }
				Tidy({}); Meals(); for (int i = 0; i < 4; ++i) { if (!Fight(best)) { break; } } return;
			}
			if (skill == "firemaking")
			{
				const Json* light = nullptr; for (const auto& recipe : d["recipes"]) { if (recipe.contains("fireSeconds") && Level(skill) >= recipe["requiredLevel"] && CanMake(recipe["inputs"].begin().key())) { light = &recipe; } }
				const std::string log = (*light)["inputs"].begin().key(); Tidy({log});
				if (Have((*light)["tool"]) < 1 && !Buy((*light)["tool"])) { return; }
				Get(log, 14); std::string error;
				if (!Send({{"type","work"},{"target",0},{"recipe",(*light)["id"]},{"count",Have(log)}}, &error)) { std::cout << Clock() << "  no fire: " << error << "\n"; Wait(200); return; }
				Wait(5); for (int ticks = 0; ticks < 6000 && Have(log) > 0 && self["action"] != "idle"; ticks += 5) { Wait(5); } return;
			}
			// Best XP for the raw material that can be carried in one trip.
			const Json* best = nullptr; double value = 0;
			for (const auto& [id, recipe] : recipes)
			{
				if (recipe["requiredSkill"] != skill || recipe["requiredAdventureStage"] > 0 || recipe["inputs"].contains("coin") || recipe["inputs"].contains("bread") || Level(skill) < recipe["requiredLevel"]) { continue; }
				bool possible = true; double raw = 0, xp = recipe["xp"];
				for (const auto& [input, count] : recipe["inputs"].items())
				{
					possible &= CanMake(input); const auto* made = RecipeFor(input); double each = 1;
					if (made) { each = Raw(*made); if ((*made)["requiredSkill"] == skill) { xp += (*made)["xp"].get<double>() * count.get<double>() / (*made)["output"]["count"].get<double>(); } }
					for (const auto& foe : d["enemies"]) { for (const auto& drop : foe.value("drops", Json::array())) { if (!made && drop["item"] == input) { each = 100 / drop["percent"].get<double>(); } } }
					raw += each * count.get<double>();
				}
				if (possible && xp / raw > value) { value = xp / raw; best = &recipe; }
			}
			if (!best) { std::cout << Clock() << "  nothing trains " << skill << "\n"; Wait(200); return; }
			std::set<std::string> keep; double raw = 0;
			for (const auto& [input, count] : (*best)["inputs"].items()) { keep.insert(input); const auto* made = RecipeFor(input); double each = 1; if (made) { each = Raw(*made); } raw += each * count.get<double>(); }
			Tidy(keep); Make(*best, std::max(1, int((Free() - 1) / raw)));
		}
	};
}

int main(int argc, char** argv)
{
	try
	{
		std::ifstream file(WILLOWMERE_WORLD_FILE); Bot bot(Json::parse(file));
		const int hours = argc > 1 ? std::atoi(argv[1]) : 24, stop = argc > 2 ? std::atoi(argv[2]) : 25; bot.limit = std::uint64_t(hours) * 3600 * World::kRate;
		std::string error; std::uint64_t focused = 0; int from = 0;
		try
		{
			while (true)
			{
				std::string lowest; for (const auto* skill : kSkillIds) { if (lowest.empty() || bot.skills[skill] < bot.skills[lowest]) { lowest = skill; } }
				if (bot.Level(lowest) >= stop && bot.done.contains("steel"))
				{
					if (argc < 4 || bot.Level(argv[3]) >= kMaximumLevel) { break; }
					if (!focused) { focused = bot.world.TickCount(); from = bot.Level(argv[3]); }
					bot.Train(argv[3]); continue;
				}
				if (!bot.Upgrade())
				{
					// Smithing alone gates the last steel pieces, so it leads once everything else has caught up.
					bot.Train(bot.Level(lowest) >= stop ? "smithing" : lowest);
				}
			}
		}
		catch (const std::runtime_error& stopped) { error = stopped.what(); }
		std::cout << "\n" << bot.Clock() << "  finished" << (error.empty() ? "" : " (" + error + ")") << ", " << bot.kills << " kills, " << bot.deaths << " deaths\n";
		if (focused) { std::cout << "  " << argv[3] << " " << from << " to " << bot.Level(argv[3]) << " took " << (bot.world.TickCount() - focused) / World::kRate / 60 << " min\n"; }
		for (const auto* skill : kSkillIds) { std::cout << "  " << skill << " " << bot.Level(skill) << "  " << bot.spent[skill] / World::kRate / 60 << " min\n"; }
		std::cout << "  gear  " << bot.spent["gear"] / World::kRate / 60 << " min\n";
		return error.empty() ? 0 : 1;
	}
	catch (const std::exception& error) { std::cerr << error.what() << "\n"; return 2; }
}
