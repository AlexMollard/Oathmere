#pragma once

#include <set>

namespace
{
	Json InhabitedDefinition()
	{
		auto definition = Definition();
		definition["buildings"] = Json::array(); definition["water"] = Json::array(); definition["scenery"] = Json::array();
		definition["resources"] = Json::array(); definition["spawn"] = {{"x", .5}, {"z", .5}};
		definition["guide"]["x"] = -10; definition["guide"]["z"] = -10;
		definition["slime"]["x"] = 20; definition["slime"]["z"] = 20;
		const auto appearance = DefaultAppearance();
		definition["residents"] = Json::array({
			{{"id", 102}, {"name", "Mara"}, {"x", 2.5}, {"z", .5}, {"dialogue", "The hearth is warm."}, {"appearance", appearance}},
			{{"id", 103}, {"name", "Iven"}, {"x", 6.5}, {"z", .5}, {"dialogue", "The road needs care."}, {"appearance", appearance},
			 {"routine", Json::array({{{"x", 6.5}, {"z", .5}, {"seconds", 1}, {"activity", "work"}, {"kind", "smith"}},
			                         {{"x", 10.5}, {"z", .5}, {"seconds", 2}, {"activity", "gather"}, {"kind", "ore"}}})}}
		});
		definition["localStories"] = Json::array({{{"id", "hearth"}, {"title", "A warm hearth"}, {"giver", 102}, {"intro", "Please ask Iven about the road."},
			{"rewardCoins", 7}, {"rewardXp", 25}, {"rewardSkill", "woodcutting"}, {"steps", Json::array({
				{{"id", "hear_iven"}, {"resident", 103}, {"text", "Ask Iven about his work."}, {"items", Json::object()}},
				{{"id", "bring_logs"}, {"resident", 102}, {"text", "Bring two logs to Mara."}, {"items", {{"log", 2}}}}
			})}}});
		return definition;
	}

	void RecipeConversationChecks()
	{
		const auto definition = InhabitedDefinition();
		const auto directory = std::filesystem::temp_directory_path() / "oathmere-recipe-conversation-tests";
		World initial(definition, [] { return "recipe-conversation-test-token"; }); const auto welcome = Hello(initial); initial.Save(directory);
		Json saved; { std::ifstream input(directory / "world.json"); input >> saved; }
		for (const bool funded : {false,true})
		{
			auto fixture = saved;
			fixture["profiles"][0]["skillXp"]["smithing"] = 50; fixture["profiles"][0]["xp"] = 50;
			fixture["profiles"][0]["inventory"] = funded ? Json{{"ore",2},{"log",1},{"copper_bar",2},{"coin",5}} : Json::object();
			fixture["profiles"][0].erase("bagSlots");
			{ std::ofstream output(directory / "world.json"); output << fixture.dump(); }
			for (const auto* identity : {"copper_bar","copper_sword","tempered_sword"})
			{
				World world(definition); world.Load(directory); Hello(world,1,welcome["resume"]);
				Check(Command(world,{{"type","talk"},{"seq",1},{"target",102}}), "resident conversation precedes racing craft intent");
				AdvanceUntil(world,[&] { return !world.Snapshot(1)["conversation"].is_null(); },"resident opens private dialogue before craft rejection test");
				const auto before = world.Snapshot(1); const bool specialty = std::string(identity) == "tempered_sword";
				Json command{{"v",1},{"type",specialty ? "work" : "interact"},{"seq",2},{"target",std::string(identity) == "copper_bar" ? 601 : 602}};
				if (specialty) { command["recipe"] = identity; }
				const auto reply = world.Handle(1,command.dump());
				if (funded)
				{
					Check(reply.accepted && world.Snapshot(1)["conversation"].is_null(), "accepted craft clears prior conversation after admission");
				}
				else
				{
					Check(!reply.accepted && reply.packet["seq"] == 2, "racing unfunded craft rejects with exact private sequence");
					Check(world.Snapshot(1)["conversation"] == before["conversation"], "rejected craft preserves every field of undelivered private dialogue");
					Check(Self(world) == before["players"][0] && world.Snapshot(1)["action"] == before["action"], "rejected dialogue race preserves actor and activity");
				}
			}
		}
		std::filesystem::remove_all(directory);
	}

	void InhabitedChecks()
	{
		const auto definition = InhabitedDefinition();
		const auto directory = std::filesystem::temp_directory_path() / "oathmere-inhabited-tests";
		std::filesystem::remove_all(directory);
		auto read = [](const std::filesystem::path& path) { std::ifstream stream(path / "world.json"); return Json::parse(stream); };
		auto write = [](const std::filesystem::path& path, const Json& saved)
		{
			std::filesystem::create_directories(path); std::ofstream stream(path / "world.json"); stream << saved.dump();
		};
		auto make = [&] { return World(definition, [number = 0]() mutable { return "inhabited-test-token-" + std::to_string(++number); }); };
		auto story = [](World& world, std::uint64_t sequence, const std::string& step, PeerId peer = 1)
		{
			return Command(world, {{"type", "story"}, {"seq", sequence}, {"story", "hearth"}, {"step", step}}, peer);
		};
		World world = make(); const auto welcome = Hello(world); Hello(world, 2);
		World approaching = make(); Hello(approaching);
		Check(story(approaching, 1, ""), "a valid remote offer queues an authoritative approach");
		Check(approaching.Snapshot(1)["localStories"].empty() && approaching.Snapshot(1)["conversation"].is_null(), "queued offer does not grant progress or a remote conversation");
		AdvanceUntil(approaching, [&] { return !approaching.Snapshot(1)["localStories"].empty(); }, "queued offer completes after actual travel");
		Check(std::hypot(Self(approaching)["x"].get<double>() - 2.5, Self(approaching)["z"].get<double>() - .5) <= 1.6, "offer acceptance occurs at actual giver proximity");
		Check(!Command(world, {{"type", "story"}, {"seq", 1}, {"story", "hearth"}, {"step", ""}, {"rewardCoins", 999}}), "story rewards cannot be injected");
		Check(Command(world, {{"type", "talk"}, {"seq", 1}, {"target", 102}}), "resident talk starts approach without accepting the offer");
		AdvanceUntil(world, [&] { return !world.Snapshot(1)["conversation"].is_null(); }, "conversation opens only after approach");
		const auto opened = world.Snapshot(1);
		Check(opened["conversation"]["revision"] == 1 && opened["conversation"]["target"] == 102 && Self(world)["action"] == "idle", "Stop preserves the freshly opened bounded conversation");
		Check(opened["localStories"].empty() && world.Snapshot(2)["conversation"].is_null(), "talk does not accept and conversation is private");
		Check(story(world, 2, ""), "explicit nearby offer acceptance succeeds");
		Check(world.Snapshot(1)["localStories"].empty() && world.Snapshot(1)["conversation"].is_null(), "even a nearby accepted command awaits authoritative interaction and clears the old modal snapshot");
		AdvanceUntil(world, [&] { return !world.Snapshot(1)["localStories"].empty(); }, "nearby acceptance waits for the existing action cooldown");
		Check(world.Snapshot(1)["localStories"][0]["step"] == "hear_iven" && world.Snapshot(2)["localStories"].empty(), "story progress is per profile");
		Check(!story(world, 2, "") && !story(world, 3, ""), "same-sequence replay and new-sequence duplicate offer cannot advance");
		Check(Command(world, {{"type", "talk"}, {"seq", 3}, {"target", 103}}), "moving resident can be pursued");
		Check(world.Snapshot(1)["conversation"].is_null(), "a replacement ordinary intent closes the old conversation");
		bool walked = false, worked = false, gathered = false;
		Point previous{world.Snapshot(1)["residents"][1]["x"], world.Snapshot(1)["residents"][1]["z"]};
		for (int tick = 0; tick < 400; ++tick)
		{
			world.Tick(); const auto first = world.Snapshot(1), second = world.Snapshot(2);
			Check(first["residents"] == second["residents"], "all recipients see one authoritative routine phase");
			const auto resident = first["residents"][1]; const Point current{resident["x"], resident["z"]};
			Check(world.IsWalkable(current) && std::hypot(current.x - previous.x, current.z - previous.z) <= 1.3 / World::kRate + .000001, "NPC patrol stays clear and respects speed across cycle boundaries");
			walked |= resident["action"] == "walking"; worked |= resident["action"] == "work"; gathered |= resident["action"] == "gather";
			previous = current;
		}
		Check(walked && worked && gathered, "authored routine includes travel and distinct work/leisure dwell states");
		Check(!world.Snapshot(1)["conversation"].is_null() && world.Snapshot(1)["conversation"]["target"] == 103, "bounded pursuit reaches a moving conversation target");
		// Reading dialogue takes time; a resident may leave before the player presses Continue.
		AdvanceUntil(world, [&]
		{
			const auto actor = Self(world), resident = world.Snapshot(1)["residents"][1];
			return std::hypot(actor["x"].get<double>() - resident["x"].get<double>(), actor["z"].get<double>() - resident["z"].get<double>()) > 1.8;
		}, "resident walks away while the player reads");
		Check(story(world, 4, "hear_iven"), "Continue pursues a resident who has walked away");
		Check(world.Snapshot(1)["localStories"][0]["step"] == "hear_iven" && world.Snapshot(1)["conversation"].is_null(), "queued Continue consumes nothing and suppresses the old conversation");
		AdvanceUntil(world, [&] { return world.Snapshot(1)["localStories"][0]["step"] == "bring_logs"; }, "queued Continue revalidates and advances at moving-target proximity");
		const auto playerAtReceipt = Self(world), residentAtReceipt = world.Snapshot(1)["residents"][1];
		Check(std::hypot(playerAtReceipt["x"].get<double>() - residentAtReceipt["x"].get<double>(), playerAtReceipt["z"].get<double>() - residentAtReceipt["z"].get<double>()) <= 1.6 && world.Snapshot(1)["conversation"]["revision"] == 4, "receipt identifies the queued command and actual nearby resident");
		Check(!story(world, 5, "hear_iven"), "a new-sequence duplicate cannot advance the following step");
		Check(Command(world, {{"type", "talk"}, {"seq", 6}, {"target", 102}}), "return to the giver");
		AdvanceUntil(world, [&] { return !world.Snapshot(1)["conversation"].is_null(); }, "return conversation finishes");
		const auto withoutItems = Self(world);
		Check(!story(world, 7, "bring_logs") && Self(world)["inventory"] == withoutItems["inventory"] && Self(world)["xp"] == withoutItems["xp"], "missing materials cannot pay or advance");
		world.Save(directory / "progress"); auto progress = read(directory / "progress");
		World resumed(definition); resumed.Load(directory / "progress"); Hello(resumed, 1, welcome["resume"]);
		Check(resumed.Snapshot(1)["residents"] == world.Snapshot(1)["residents"] && resumed.Snapshot(1)["localStories"] == world.Snapshot(1)["localStories"], "saved tick restores identical patrol phase and stable intermediate story progress");
		Check(progress["version"] == 2, "new saves declare story-state version");
		World restored(definition); restored.Load(directory / "progress"); Hello(restored, 1, welcome["resume"]);
		Check(restored.Snapshot(1)["localStories"] == world.Snapshot(1)["localStories"] && restored.Snapshot(1)["residents"] == world.Snapshot(1)["residents"], "restart restores progress and the same tick-derived NPC phase");
		// Preserve every other old field while adding only an empty story map on v1 migration.
		auto legacy = progress; legacy["version"] = 1; for (auto& profile : legacy["profiles"]) { profile.erase("localStories"); }
		write(directory / "legacy", legacy); World migrated(definition); migrated.Load(directory / "legacy"); migrated.Save(directory / "migrated");
		auto migratedSave = read(directory / "migrated"); migratedSave["version"] = 1;
		for (auto& profile : migratedSave["profiles"]) { Check(profile["localStories"].empty(), "old profiles start with no invented errand progress"); profile.erase("localStories"); }
		Check(migratedSave == legacy, "version-one migration preserves all profile/resource/ground/timer/identity fields");
		// A full valid bag retains one log stack after payment, so coins must queue.
		auto funded = progress;
		for (auto& profile : funded["profiles"])
		{
			if (profile["token"] != welcome["resume"]) { continue; }
			profile["x"] = 2.5; profile["z"] = .5; profile["inventory"] = {{"bronze_sword", 27}, {"log", 3}}; profile["equipment"] = Json::object(); profile.erase("bagSlots");
			profile["pendingCoins"] = std::numeric_limits<int>::max() - 100;
		}
		write(directory / "funded", funded); World bounded(definition); bounded.Load(directory / "funded"); Hello(bounded, 1, welcome["resume"]);
		const auto before = bounded.Snapshot(1);
		Check(story(bounded, 1, "bring_logs"), "valid supplies may queue before final reward admission");
		AdvanceUntil(bounded, [&] { return !bounded.Snapshot(1)["conversation"].is_null(); }, "arrival reports a bounded reward-admission failure");
		Check(Self(bounded) == before["players"][0] && bounded.Snapshot(1)["localStories"] == before["localStories"] && bounded.Snapshot(1)["skills"] == before["skills"], "failed arrival rolls back all materials, XP, pending rewards and story progress");
		Check(bounded.Snapshot(1)["conversation"]["text"].get<std::string>().find("pending") != std::string::npos, "arrival failure acknowledges the pending UI request without granting its rewards");
		for (auto& profile : funded["profiles"]) { if (profile["token"] == welcome["resume"]) { profile["pendingCoins"] = 0; } }
		write(directory / "funded", funded); World paid(definition); paid.Load(directory / "funded"); Hello(paid, 1, welcome["resume"]);
		const int xpBefore = Self(paid)["xp"];
		Check(story(paid, 1, "bring_logs"), "valid exact exchange completes the errand");
		Check(Items(paid, "log") == 3 && Self(paid)["pendingCoins"] == 0, "accepting a turn-in never predicts payment");
		AdvanceUntil(paid, [&] { return paid.Snapshot(1)["localStories"][0]["step"] == "complete"; }, "queued turn-in commits once at arrival");
		Check(Items(paid, "log") == 1 && Self(paid)["pendingCoins"] == 7 && Self(paid)["xp"] == xpBefore + 25 && paid.Snapshot(1)["skills"]["woodcutting"] == 25 && paid.Snapshot(1)["localStories"][0]["step"] == "complete", "payment, queued coins, skill XP and terminal state commit together");
		Check(!story(paid, 2, "bring_logs") && !story(paid, 2, ""), "completed stories cannot pay again or restart");
		paid.Save(directory / "completed"); World completed(definition); completed.Load(directory / "completed"); Hello(completed, 1, welcome["resume"]);
		Check(completed.Snapshot(1)["localStories"] == paid.Snapshot(1)["localStories"] && Self(completed)["inventory"] == Self(paid)["inventory"] && Self(completed)["pendingCoins"] == 7, "completion and rewards survive restart without replay");
		completed.Disconnect(1); completed.Save(directory / "before-corrupt"); const auto intact = read(directory / "before-corrupt");
		for (int fault = 0; fault < 7; ++fault)
		{
			auto corrupt = intact; auto& profile = corrupt["profiles"][0];
			if (fault == 0) { profile["localStories"] = Json::array({{{"id", "unknown"}, {"step", "complete"}}}); }
			if (fault == 1) { profile["localStories"] = Json::array({{{"id", "hearth"}, {"step", "unknown"}}}); }
			if (fault == 2) { profile["localStories"] = Json::array({{{"id", "hearth"}, {"step", "complete"}}, {{"id", "hearth"}, {"step", "complete"}}}); }
			if (fault == 3) { profile.erase("localStories"); }
			if (fault == 4) { corrupt["version"] = 1; }
			if (fault == 5) { profile["localStories"] = Json::object(); }
			if (fault == 6) { corrupt["version"] = 3; }
			write(directory / "corrupt", corrupt); bool rejected = false;
			try { completed.Load(directory / "corrupt"); } catch (const std::exception&) { rejected = true; }
			Check(rejected, "malformed saved story state is rejected"); completed.Save(directory / "after-corrupt");
			Check(read(directory / "after-corrupt") == intact, "a failed load leaves every live field unchanged");
		}
		for (int fault = 0; fault < 6; ++fault)
		{
			auto invalid = definition;
			if (fault == 0) { invalid["residents"][1]["routine"][0]["seconds"] = 0u; }
			if (fault == 1) { invalid["residents"][1]["routine"][0]["x"] = 1000000; }
			if (fault == 2) { invalid["localStories"][0]["steps"][0]["id"] = "complete"; }
			if (fault == 3) { invalid["localStories"][0]["steps"][1]["id"] = "hear_iven"; }
			if (fault == 4) { invalid["localStories"][0]["steps"][0]["items"] = {{"invented", 1}}; }
			if (fault == 5) { invalid["localStories"][0]["giver"] = 999999; }
			bool rejected = false; try { World bad(invalid); } catch (const std::exception&) { rejected = true; }
			Check(rejected, "malformed authored routines/stories fail before accepting players");
		}
		// Exercise the real authored catalog at the supported crowded snapshot boundary.
		World interrupted = make(); Hello(interrupted);
		Check(story(interrupted, 1, ""), "queued offer begins before stop test");
		Check(Command(interrupted, {{"type", "stop"}, {"seq", 2}}), "stop interrupts pursuit"); const auto stopped = Self(interrupted);
		Advance(interrupted, 100); Check(Self(interrupted)["x"] == stopped["x"] && Self(interrupted)["z"] == stopped["z"] && Self(interrupted)["action"] == "idle" && interrupted.Snapshot(1)["localStories"].empty(), "Stop cancels both pursuit and the unapplied exchange");
		Check(story(interrupted, 3, "") && Command(interrupted, {{"type", "move"}, {"seq", 4}, {"x", -.5}, {"z", .5}}), "new movement replaces a queued offer");
		Advance(interrupted, 150); Check(At(interrupted, {-.5, .5}), "replacement movement completes without chasing the old resident");
		Check(interrupted.Snapshot(1)["localStories"].empty(), "replacement movement never performs the canceled exchange");
		World preference = make(); Hello(preference);
		Check(story(preference, 1, "") && Command(preference, {{"type", "run"}, {"seq", 2}, {"enabled", true}}), "an accepted ordinary preference replaces the queued story intent");
		Advance(preference, 100); Check(preference.Snapshot(1)["localStories"].empty(), "an ordinary intent which preserves movement still clears the pending economic exchange");
		World invalidIntent = make(); Hello(invalidIntent);
		Check(story(invalidIntent, 1, "") && !Command(invalidIntent, {{"type", "move"}, {"seq", 2}, {"x", 1000000}, {"z", 0}}), "an invalid replacement is rejected");
		AdvanceUntil(invalidIntent, [&] { return !invalidIntent.Snapshot(1)["localStories"].empty(); }, "a rejected packet does not cancel an accepted queued offer");
		World unfundedCraft = make(); Hello(unfundedCraft);
		Check(story(unfundedCraft, 1, "") && !Command(unfundedCraft, {{"type","interact"},{"seq",2},{"target",601}}), "unfunded crafting cannot replace an accepted queued story offer");
		AdvanceUntil(unfundedCraft, [&] { return !unfundedCraft.Snapshot(1)["localStories"].empty(); }, "craft preflight rejection preserves queued story completion");
		World disconnected = make(); const auto disconnectedWelcome = Hello(disconnected);
		Check(story(disconnected, 1, ""), "offer queues before disconnect"); disconnected.Disconnect(1); Advance(disconnected, 100); Hello(disconnected, 2, disconnectedWelcome["resume"]);
		Check(disconnected.Snapshot(2)["localStories"].empty(), "disconnected sessions cannot retain or replay an unapplied offer");
		auto divided = definition; divided["water"] = Json::array({{{"id", 401}, {"name", "Barrier"}, {"minX", 40}, {"maxX", 42}, {"minZ", -120}, {"maxZ", 120}}});
		World island(divided); const auto islandWelcome = Hello(island); island.Save(directory / "island"); auto islandSave = read(directory / "island"); islandSave["profiles"][0]["x"] = 60; islandSave["profiles"][0]["z"] = .5; write(directory / "island", islandSave);
		World stranded(divided); stranded.Load(directory / "island"); Hello(stranded, 1, islandWelcome["resume"]);
		Check(!story(stranded, 1, "") && Command(stranded, {{"type", "stop"}, {"seq", 1}}), "an unreachable story rejects without consuming the command sequence");
		auto canonical = Definition(); World crowded(canonical, [number = 0]() mutable { return "inhabited-crowd-token-" + std::to_string(++number); });
		for (PeerId peer = 1; peer <= 64; ++peer) { Hello(crowded, peer); }
		crowded.Save(directory / "crowd"); auto crowdSave = read(directory / "crowd");
		for (auto& profile : crowdSave["profiles"]) { profile["name"] = std::string(32, 'N'); }
		const auto spawn = canonical["spawn"];
		for (int i = 0; i < 256; ++i) { crowdSave["groundItems"].push_back({{"id", 1000000 + i}, {"item", "log"}, {"count", 1000000}, {"x", spawn["x"]}, {"z", spawn["z"]}}); }
		crowdSave["nextGround"] = 1000256; write(directory / "crowd", crowdSave);
		World maximum(canonical); maximum.Load(directory / "crowd");
		PeerId peer = 0; for (const auto& profile : crowdSave["profiles"]) { Hello(maximum, ++peer, profile["token"]); }
		const auto snapshot = maximum.Snapshot(1, 1000);
		Check(snapshot["players"].size() == 64 && snapshot["groundItems"].size() == 256 && snapshot["resources"].size() == std::min<std::size_t>(256, canonical["resources"].size()) && snapshot["residents"].size() == canonical.value("residents", Json::array()).size(), "crowd fixture includes the bounded visible actors/resources/drops");
		Check(snapshot.dump().size() <= 64 * 1024, "crowded canonical snapshot remains inside native/Web transport limit");
		std::set<int> originalResourceIds, visibleResourceIds;
		for (const auto& resource : canonical["resources"]) { if (!resource.value("harvestTree", false)) { originalResourceIds.insert(resource.at("id").get<int>()); } }
		for (const auto& resource : snapshot["resources"]) { visibleResourceIds.insert(resource.at("id").get<int>()); }
		Check(std::includes(visibleResourceIds.begin(), visibleResourceIds.end(), originalResourceIds.begin(), originalResourceIds.end()), "bounded full-world resource snapshot preserves every original gather node");
		for (std::size_t index = 0; index < originalResourceIds.size(); ++index) { Check(originalResourceIds.contains(snapshot["resources"][index]["id"].get<int>()), "historical gather nodes take priority over promoted woodland trees"); }
		std::filesystem::remove_all(directory);
	}
}
