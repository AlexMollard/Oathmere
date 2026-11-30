#pragma once

namespace
{
	Json SkillDefinition()
	{
		auto definition = AdventureDefinition();
		definition["resources"] = Json::array({{{"id",1},{"kind","tree"},{"x",.5},{"z",1.5},{"capacity",100},{"respawnSeconds",30}},
			{{"id",2},{"kind","ore"},{"x",1.5},{"z",.5},{"capacity",100},{"respawnSeconds",30}}});
		for (const auto* id : {"tempered_sword", "warden_blade"})
		{
			bool present = false; for (const auto& item : definition["items"]) { if (item["id"] == id) { present = true; } }
			if (!present)
			{
				auto item = definition["items"][0]; item["id"] = id; item["name"] = id; item["equipmentSlot"] = "weapon"; item["stackable"] = false; item["tool"] = "";
				item["attackDamage"] = std::string(id) == "tempered_sword" ? 14 : 18; item["requiredCombatLevel"] = std::string(id) == "tempered_sword" ? 2 : 5;
				definition["items"].push_back(item);
			}
		}
		const auto catalog = definition["recipes"];
		definition["recipes"] = Json::array({
			{{"id","tempered_sword"},{"target",602},{"name","Tempered sword"},{"requiredSkill","smithing"},{"requiredLevel",2},{"requiredAdventureStage",0},{"inputs",{{"copper_bar",2},{"coin",5}}},{"output",{{"item","tempered_sword"},{"count",1}}},{"xp",45},{"seconds",2}},
			{{"id","warden_blade"},{"target",602},{"name","Warden blade"},{"requiredSkill","smithing"},{"requiredLevel",5},{"requiredAdventureStage",0},{"inputs",{{"copper_bar",3},{"coin",20}}},{"output",{{"item","warden_blade"},{"count",1}}},{"xp",75},{"seconds",2}},
			{{"id","artisan_contract"},{"target",604},{"name","Artisan order"},{"requiredSkill","smithing"},{"requiredLevel",3},{"requiredAdventureStage",4},{"inputs",{{"copper_bar",2},{"log",2}}},{"output",{{"item","coin"},{"count",20}}},{"xp",80},{"seconds",1}}});
		for (auto& recipe : definition["recipes"]) { recipe["command"] = "work"; }
		for (const auto& recipe : catalog) { if (recipe["command"] == "interact") { definition["recipes"].push_back(recipe); } }
		return definition;
	}
	const auto kSkillPath = std::filesystem::temp_directory_path() / "oathmere-skill-tests";
	Json SkillSave(World& world)
	{
		world.Save(kSkillPath); std::ifstream stream(kSkillPath / "world.json"); return Json::parse(stream);
	}
	World SkillLoad(Json save)
	{
		for (auto& profile : save["profiles"]) { profile.erase("bagSlots"); }
		{ std::ofstream stream(kSkillPath / "world.json"); stream << save.dump(); }
		World world(SkillDefinition(), [id = 0]() mutable { return "skill-additional-token-" + std::to_string(++id); });
		world.Load(kSkillPath); Hello(world, 1, save["profiles"][0]["token"]); return world;
	}
	void SkillChecks()
	{
		Check(SkillLevel(0) == 1 && SkillLevel(49) == 1 && SkillLevel(50) == 2 && SkillLevel(149) == 2 && SkillLevel(150) == 3, "exact threshold boundaries");
		Check(SkillLevel(9499) == 19 && SkillLevel(9500) == 20 && SkillLevel(100000) == 20, "maximum level stays bounded");
		for (int level = 1; level <= 20; ++level)
		{
			Check(SkillLevel(25 * (level - 1) * level) == level, "every threshold derives its level");
		}
		World fresh(SkillDefinition(), [] { return "skills-initial-token-000"; }); Hello(fresh);
		Check(fresh.Snapshot(1)["skills"] == EmptySkills() && fresh.Snapshot(1)["legacyXp"] == 0, "new profile has four empty skills");
		auto save = SkillSave(fresh);
		auto& profile = save["profiles"][0];
		profile["xp"] = 245; profile["inventory"] = {{"bronze_axe",1},{"bronze_pickaxe",1},{"copper_bar",6},{"coin",30},{"log",4}};
		profile.erase("skillXp"); profile.erase("legacyXp");
		auto world = SkillLoad(save);
		Check(world.Snapshot(1)["legacyXp"] == 245 && world.Snapshot(1)["skills"] == EmptySkills() && Self(world)["xp"] == 245 && Items(world,"coin") == 30, "legacy migration preserves all aggregate XP and belongings");
		auto migrated = SkillSave(world); world = SkillLoad(migrated);
		Check(world.Snapshot(1)["legacyXp"] == 245, "one-time migration persists");
		std::vector<Json> invalid;
		for (const auto* key : {"skillXp","legacyXp"}) { auto corrupt = migrated; corrupt["profiles"][0].erase(key); invalid.push_back(corrupt); }
		for (const auto& value : {Json(-1),Json(9501),Json(1.5),Json(true),Json("2")})
		{
			auto corrupt = migrated; corrupt["profiles"][0]["skillXp"]["combat"] = value; invalid.push_back(corrupt);
		}
		for (const auto& value : {Json(-1),Json(246),Json(1.5),Json(true),Json("2")})
		{
			auto corrupt = migrated; corrupt["profiles"][0]["legacyXp"] = value; invalid.push_back(corrupt);
		}
		auto corrupt = migrated; corrupt["profiles"][0]["skillXp"]["fishing"] = 0; invalid.push_back(corrupt);
		corrupt = migrated; corrupt["profiles"][0]["skillXp"].erase("combat"); corrupt["profiles"][0]["skillXp"]["fishing"] = 0; invalid.push_back(corrupt);
		corrupt = migrated; corrupt["profiles"][0]["skillXp"] = Json::array(); invalid.push_back(corrupt);
		for (const auto& rejected : invalid)
		{
			{ std::ofstream stream(kSkillPath / "world.json"); stream << rejected.dump(); }
			world.Disconnect(1); const auto before = SkillSave(world);
			{ std::ofstream stream(kSkillPath / "world.json"); stream << rejected.dump(); }
			bool failed = false; try { world.Load(kSkillPath); } catch (...) { failed = true; }
			Check(failed && SkillSave(world) == before, "malformed skills reject entire load without mutation");
		}
		world = SkillLoad(migrated);
		Check(!Command(world,{{"type","skillXp"},{"seq",1},{"combat",9500}}), "client cannot award skill XP");
		Check(!Command(world,{{"type","work"},{"seq",1},{"target",602},{"recipe","tempered_sword"}}) && Items(world,"copper_bar") == 6, "locked work consumes nothing");
		Check(!Command(world,{{"type","work"},{"seq",2},{"target",604},{"recipe","tempered_sword"}}), "recipe target pair enforced");
		Check(!Command(world,{{"type","work"},{"seq",3},{"target",602},{"recipe",std::string(65,'a')}}), "recipe identifier bounded");
		auto earned = migrated;
		earned["profiles"][0]["inventory"] = {{"ore",4},{"log",2}};
		world = SkillLoad(earned);
		for (int sequence = 1; sequence <= 3; ++sequence)
		{
			Check(Command(world,{{"type","interact"},{"seq",sequence},{"target",sequence < 3 ? 601 : 602}}), "starter smithing recipe begins"); Advance(world,65);
		}
		Check(world.Snapshot(1)["skills"]["smithing"] == 70 && Items(world,"copper_sword") == 1, "two bars and starter sword earn Smithing two without changing recipes");
		Check(world.Snapshot(1)["skills"]["woodcutting"] == 0 && world.Snapshot(1)["skills"]["mining"] == 0 && world.Snapshot(1)["skills"]["combat"] == 0, "station rewards route only to smithing");
		auto fixture = migrated;
		fixture["profiles"][0]["skillXp"]["smithing"] = 50;
		fixture["profiles"][0]["nextAction"] = 0;
		world = SkillLoad(fixture);
		Check(Command(world,{{"type","work"},{"seq",1},{"target",602},{"recipe","tempered_sword"}}), "unlocked specialty work starts"); Advance(world,40);
		Check(Items(world,"tempered_sword") == 0 && Items(world,"copper_bar") == 6, "work waits full two seconds"); Advance(world,1);
		Check(Items(world,"tempered_sword") == 1 && Items(world,"copper_bar") == 4 && Items(world,"coin") == 25 && world.Snapshot(1)["skills"]["smithing"] == 95 && Self(world)["xp"] == 290, "specialty transaction grants exact output and paired XP");
		Advance(world,100); Check(Items(world,"tempered_sword") == 1, "specialty work is one shot");
		Check(!Command(world,{{"type","work"},{"seq",1},{"target",602},{"recipe","tempered_sword"}}), "work replay rejected");
		Check(!Command(world,{{"type","equip"},{"seq",2},{"item","tempered_sword"}}) && Items(world,"tempered_sword") == 1, "early wield rejected atomically");
		auto wield = SkillSave(world); wield["profiles"][0]["skillXp"]["combat"] = 50;
		auto unlocked = SkillLoad(wield);
		Check(Command(unlocked,{{"type","equip"},{"seq",1},{"item","tempered_sword"}}) && Items(unlocked,"tempered_sword") == 0, "combat two unlocks tempered wielding");
		Check(unlocked.Snapshot(1)["skills"]["combat"] == 50, "equipping never grants skill XP");
		Hello(world,2);
		for (const auto& actor : world.Snapshot(2)["players"]) { Check(!actor.contains("skills") && !actor.contains("skillXp") && !actor.contains("legacyXp"), "skill data absent from every player object"); }
		for (const auto* cancellation : {"stop","move","disconnect","replace","drop"})
		{
			world = SkillLoad(fixture);
			Check(Command(world,{{"type","work"},{"seq",1},{"target",602},{"recipe","tempered_sword"}}), "begin cancellable specialty work"); Advance(world,10);
			const std::string cancel = cancellation;
			if (cancel == "disconnect") { world.Disconnect(1); Hello(world,1,fixture["profiles"][0]["token"]); }
			else if (cancel == "move") { Check(Command(world,{{"type","move"},{"seq",2},{"x",3.5},{"z",.5}}), "move replaces work"); }
			else if (cancel == "replace") { Check(Command(world,{{"type","interact"},{"seq",2},{"target",603}}), "another station replaces work"); }
			else if (cancel == "drop") { Check(Command(world,{{"type","drop"},{"seq",2},{"item","copper_bar"},{"count",6}}), "remove ingredient before completion"); }
			else { Check(Command(world,{{"type","stop"},{"seq",2}}), "stop cancels work"); }
			Advance(world,100);
			Check(Items(world,"tempered_sword") == 0 && world.Snapshot(1)["skills"]["smithing"] == 50, "cancelled or missing ingredient work grants no skill XP/output");
		}
		fixture["profiles"][0]["inventory"] = {{"copper_bar",30},{"coin",30}};
		world = SkillLoad(fixture); Check(!Command(world,{{"type","work"},{"seq",1},{"target",602},{"recipe","tempered_sword"}}), "overfull work rejects during preflight"); Advance(world,70);
		Check(Items(world,"copper_bar") == 30 && Items(world,"coin") == 30 && world.Snapshot(1)["skills"]["smithing"] == 50, "full output rolls back all inputs and XP");
		fixture["profiles"][0]["inventory"] = {{"copper_bar",3},{"coin",20}};
		fixture["profiles"][0]["skillXp"]["smithing"] = 499;
		world = SkillLoad(fixture); Check(!Command(world,{{"type","work"},{"seq",1},{"target",602},{"recipe","warden_blade"}}), "warden blade requires smithing five");
		fixture["profiles"][0]["skillXp"]["smithing"] = 500;
		world = SkillLoad(fixture); Check(Command(world,{{"type","work"},{"seq",1},{"target",602},{"recipe","warden_blade"}}), "warden blade recipe unlocked"); Advance(world,41);
		Check(Items(world,"warden_blade") == 1 && Items(world,"copper_bar") == 0 && Items(world,"coin") == 0 && world.Snapshot(1)["skills"]["smithing"] == 575, "warden blade exact recipe rewards");
		Check(!Command(world,{{"type","equip"},{"seq",2},{"item","warden_blade"}}), "warden blade wield has separate combat gate");
		auto blade = SkillSave(world); blade["profiles"][0]["skillXp"]["combat"] = 500;
		world = SkillLoad(blade); Check(Command(world,{{"type","equip"},{"seq",1},{"item","warden_blade"}}), "combat five unlocks warden wield");
		fixture["profiles"][0]["skillXp"]["smithing"] = 9490;
		world = SkillLoad(fixture); Check(Command(world,{{"type","work"},{"seq",1},{"target",602},{"recipe","warden_blade"}}), "max-level smithing work begins"); Advance(world,41);
		Check(world.Snapshot(1)["skills"]["smithing"] == 9500 && Self(world)["xp"] == 320, "smithing cap does not truncate aggregate reward");
		fixture["profiles"][0]["inventory"] = {{"copper_bar",2},{"log",2}};
		fixture["profiles"][0]["skillXp"]["smithing"] = 150;
		world = SkillLoad(fixture); Check(!Command(world,{{"type","work"},{"seq",1},{"target",604},{"recipe","artisan_contract"}}), "artisan order requires protector stage");
		fixture["profiles"][0]["adventureStage"] = 4; fixture["profiles"][0]["questComplete"] = true;
		world = SkillLoad(fixture); Check(Command(world,{{"type","work"},{"seq",1},{"target",604},{"recipe","artisan_contract"}}), "artisan order unlocked"); Advance(world,21);
		Check(Items(world,"coin") == 20 && Items(world,"copper_bar") == 0 && Items(world,"log") == 0 && world.Snapshot(1)["skills"]["smithing"] == 230, "artisan exact transaction and XP");
		constexpr int maximum = std::numeric_limits<int>::max() - 100;
		fixture["profiles"][0]["inventory"]["coin"] = maximum; fixture["profiles"][0]["pendingCoins"] = maximum;
		world = SkillLoad(fixture); Check(!Command(world,{{"type","work"},{"seq",1},{"target",604},{"recipe","artisan_contract"}}), "coin overflow order rejects during preflight"); Advance(world,30);
		Check(Items(world,"copper_bar") == 2 && world.Snapshot(1)["skills"]["smithing"] == 150, "pending coin overflow rolls back order");
		fixture["profiles"][0]["pendingCoins"] = 0;
		world = SkillLoad(fixture); Check(Command(world,{{"type","work"},{"seq",1},{"target",604},{"recipe","artisan_contract"}}), "pending coin order begins"); Advance(world,30);
		Check(Self(world)["pendingCoins"] == 20 && world.Snapshot(1)["skills"]["smithing"] == 230, "coin output supports pending reward semantics");
		// Gathering checks cover both skills and every timing/yield tier, including
		// the exact cooldown boundary and insufficient space for a double yield.
		for (const auto* skill : {"woodcutting","mining"})
		{
			for (int xp : {0,50,500,2250,9490})
			{
				auto gathering = migrated; auto& p = gathering["profiles"][0];
				p["inventory"] = {{"bronze_axe",1},{"bronze_pickaxe",1}}; p["nextAction"] = 0; p["xp"] = maximum;
				p["skillXp"][skill] = xp;
				world = SkillLoad(gathering); const bool tree = std::string(skill) == "woodcutting"; const auto perk = GatheringPerk(SkillLevel(xp)); const int reward = tree ? 10 : 15;
				Check(Command(world,{{"type","gather"},{"seq",1},{"target",tree ? 1 : 2}}), "gather tier begins"); Advance(world,1);
				Check(Items(world,tree ? "log" : "ore") == 0, "every gather tier waits through its initial windup"); Advance(world,perk.intervalTicks);
				Check(Items(world,tree ? "log" : "ore") == perk.yield && world.Snapshot(1)["skills"][skill] == std::min(9500,xp + reward * perk.yield) && Self(world)["xp"] == maximum, "gather skill XP uses actual yield independently of aggregate saturation");
				Advance(world,perk.intervalTicks - 1); Check(Items(world,tree ? "log" : "ore") == perk.yield, "tier cooldown does not finish early"); Advance(world,1);
				Check(Items(world,tree ? "log" : "ore") == 2 * perk.yield, "tier cooldown fires at boundary");
				if (perk.yield == 2)
				{
					p["inventory"]["log"] = 25; world = SkillLoad(gathering);
					Check(!Command(world,{{"type","gather"},{"seq",1},{"target",tree ? 1 : 2}}), "double yield needs two free slots"); Advance(world,50);
					Check(world.Snapshot(1)["resources"][tree ? 0 : 1]["remaining"] == 100 && world.Snapshot(1)["skills"][skill] == xp, "failed double yield consumes no charge or XP");
				}
			}
		}
		auto combat = migrated; auto& fighter = combat["profiles"][0];
		fighter["equipment"] = {{"weapon","tempered_sword"}}; fighter["inventory"] = Json::object(); fighter["adventureStage"] = 2; fighter["questComplete"] = true; fighter["nextAction"] = 0;
		world = SkillLoad(combat);
		Check(!Command(world,{{"type","attack"},{"seq",1},{"target",202}}), "loaded locked weapon cannot attack Warden");
		combat["enemy"]["hp"] = 30; combat["enemy"]["nextAttack"] = 0;
		fighter["x"] = 8.5;
		world = SkillLoad(combat); Check(Command(world,{{"type","attack"},{"seq",1},{"target",201}}), "slime attack intent"); Advance(world,1);
		Check(world.Snapshot(1)["enemies"][0]["hp"] == 30 && world.Snapshot(1)["skills"]["combat"] == 0, "loaded locked weapon cannot damage slime");
		fighter["skillXp"]["combat"] = 50; fighter["x"] = .5;
		world = SkillLoad(combat); Check(Command(world,{{"type","attack"},{"seq",1},{"target",202}}), "tempered sword admitted to Warden"); Advance(world,10);
		Check(world.Snapshot(1)["enemies"][1]["hp"] == 65, "tempered damage includes combat level bonus");
		fighter["skillXp"]["combat"] = 9500; fighter["equipment"]["weapon"] = "warden_blade";
		world = SkillLoad(combat); Check(Command(world,{{"type","attack"},{"seq",1},{"target",202}}), "warden blade admitted"); Advance(world,10);
		Check(world.Snapshot(1)["enemies"][1]["hp"] == 53, "combat bonus caps at nine");
		fighter["skillXp"]["combat"] = 50; fighter["equipment"]["weapon"] = "tempered_sword";
		combat["warden"]["hp"] = 15;
		auto second = fighter; second["id"] = 1001; second["token"] = "skills-second-fighter"; combat["profiles"].push_back(second); combat["nextPlayer"] = 1002;
		world = SkillLoad(combat); Hello(world,2,"skills-second-fighter");
		Check(Command(world,{{"type","attack"},{"seq",1},{"target",202}}), "first contender"); Check(Command(world,{{"type","attack"},{"seq",1},{"target",202}},2), "second contender"); Advance(world,10);
		Check(world.Snapshot(1)["skills"]["combat"] == 150 && world.Snapshot(2)["skills"]["combat"] == 50, "only final hitter gets combat skill XP");
		auto persisted = SkillSave(world); world.Disconnect(1); world.Disconnect(2); world = SkillLoad(persisted);
		Check(world.Snapshot(1)["skills"]["combat"] == 150 && world.Snapshot(1)["legacyXp"] == 245, "new skills and legacy XP survive restart");
		std::filesystem::remove_all(kSkillPath);
	}
}
