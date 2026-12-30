#pragma once

namespace
{
	void AdditiveResourcePersistenceChecks()
	{
		auto expanded = Definition();
		expanded["resourceRevision"] = 2;
		for (auto& resource : expanded["resources"]) { resource["introducedResourceRevision"] = resource["id"].get<int>() <= 5 ? 1 : 2; }
		auto legacy = expanded;
		legacy["resourceRevision"] = 1;
		legacy["resources"] = Json::array();
		for (const auto& resource : expanded["resources"]) { if (resource["id"].get<int>() <= 5) { legacy["resources"].push_back(resource); } }
		Check(legacy["resources"].size() == 5 && expanded["resources"].size() > 5, "resource migration fixture has historical nodes plus explicit additions");
		const auto directory = std::filesystem::temp_directory_path() / "oathmere-additive-resource-migration";
		std::filesystem::remove_all(directory);
		const auto input = directory / "input", expectedDir = directory / "expected", migratedDir = directory / "migrated", beforeDir = directory / "before", afterDir = directory / "after";
		auto read = [](const std::filesystem::path& path) { std::ifstream stream(path / "world.json"); return Json::parse(stream); };
		auto write = [&](const Json& saved) { std::ofstream output(input / "world.json"); output << saved.dump(); };
		World previous(legacy, [id = 0]() mutable { return "resource-migration-token-" + std::to_string(++id); });
		for (PeerId peer = 1; peer <= 3; ++peer) { Hello(previous, peer); }
		previous.Save(input);
		auto oldSave = read(input);
		oldSave.erase("resourceRevision"); // Actual pre-expansion saves have no revision field.
		oldSave["tick"] = 137;
		for (auto& profile : oldSave["profiles"])
		{
			profile["inventory"]["log"] = 3; profile["inventory"]["ore"] = 2; profile["inventory"]["coin"] = 7;
			profile.erase("bagSlots");
			profile["xp"] = 130; profile["legacyXp"] = 50; profile["pendingCoins"] = 11;
			profile["questComplete"] = true; profile["adventureStage"] = 1; profile["nextAction"] = 142;
			profile["runEnabled"] = true; profile["runEnergy"] = 57;
		}
		oldSave["groundItems"] = Json::array({{{"id", 1000000}, {"item", "log"}, {"count", 2}, {"x", legacy["spawn"]["x"]}, {"z", legacy["spawn"]["z"]}}});
		oldSave["nextGround"] = 1000001;
		oldSave["resources"][0]["remaining"] = 0; oldSave["resources"][0]["readyAt"] = 157;
		oldSave["resources"][1]["remaining"] = 1;
		write(oldSave);
		World baseline(legacy); baseline.Load(input); baseline.Save(expectedDir);
		const auto expected = read(expectedDir);
		World migrated(expanded); migrated.Load(input); migrated.Save(migratedDir);
		const auto actual = read(migratedDir);
		Check(actual["resourceRevision"] == 2 && actual["profiles"].size() == 3, "migrated save declares current resource revision and preserves every profile");
		auto expectedState = expected, actualState = actual;
		for (const auto* field : {"resourceRevision", "resources"}) { expectedState.erase(field); actualState.erase(field); }
		Check(actualState == expectedState, "additive resource migration preserves all profile fields, ground ownership, IDs, timers and enemy state");
		for (const auto& resource : actual["resources"])
		{
			const int id = resource["id"];
			if (id <= 5)
			{
				const auto original = std::find_if(expected["resources"].begin(), expected["resources"].end(), [&](const Json& entry) { return entry["id"] == id; });
				Check(original != expected["resources"].end() && resource == *original, "historical depletion and respawn state survives exactly");
			}
			else
			{
				const auto definition = std::find_if(expanded["resources"].begin(), expanded["resources"].end(), [&](const Json& entry) { return entry["id"] == id; });
				Check(definition != expanded["resources"].end() && resource["remaining"] == (*definition)["capacity"] && resource["readyAt"] == 0, "new resource starts fully available with its authored capacity");
			}
		}
		World roundTrip(expanded); roundTrip.Load(migratedDir); roundTrip.Save(afterDir);
		Check(read(afterDir) == actual, "expanded resource state round-trips without another migration");
		auto shrunk = expanded; shrunk["retiredResources"] = Json::array({shrunk["resources"].back()["id"]}); shrunk["resources"].erase(shrunk["resources"].end() - 1);
		write(actual); World retired(shrunk); retired.Load(input); retired.Save(afterDir);
		Check(read(afterDir)["resources"].size() == actual["resources"].size() - 1 && read(afterDir)["profiles"] == actual["profiles"], "a save that remembers a retired resource keeps everything else");
		auto unlisted = shrunk; unlisted.erase("retiredResources"); World strict(unlisted); bool refused = false;
		try { strict.Load(input); } catch (const std::runtime_error&) { refused = true; }
		Check(refused, "a missing resource that was not retired is still corruption");
		std::vector<Json> invalid;
		auto bad = oldSave; bad["resources"].erase(bad["resources"].begin()); invalid.push_back(bad);
		bad = oldSave; bad["resources"][0]["id"] = 999999; invalid.push_back(bad);
		bad = oldSave; bad["resources"][1] = bad["resources"][0]; invalid.push_back(bad);
		bad = oldSave; bad["resources"] = Json::object(); invalid.push_back(bad);
		bad = oldSave; bad["resources"][0]["remaining"] = 1000000; invalid.push_back(bad);
		for (const Json revision : {Json(0), Json(-1), Json(3), Json("2")}) { bad = oldSave; bad["resourceRevision"] = revision; invalid.push_back(bad); }
		bad = oldSave; bad["resourceRevision"] = 2; invalid.push_back(bad);
		bad = actual; bad["resources"].erase(bad["resources"].end() - 1); invalid.push_back(bad);
		migrated.Save(beforeDir); const auto before = read(beforeDir);
		for (const auto& corrupted : invalid)
		{
			write(corrupted); bool rejected = false;
			try { migrated.Load(input); } catch (const std::exception&) { rejected = true; }
			migrated.Save(afterDir);
			Check(rejected && read(afterDir) == before, "unknown, duplicate, missing required or malformed resource data fails transactionally without live-state mutation");
		}
		for (const Json revision : {Json(0), Json(-1), Json(3), Json("2")})
		{
			auto badDefinition = expanded; badDefinition["resources"][0]["introducedResourceRevision"] = revision;
			bool rejected = false; try { World invalidWorld(badDefinition); } catch (const std::exception&) { rejected = true; }
			Check(rejected, "resource introduction revisions are validated against the authored resource revision");
		}
		std::filesystem::remove_all(directory);
	}
}
