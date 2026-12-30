#pragma once

namespace willowmere
{
	struct SocialTestAccess { static std::size_t Profiles(const World& world) { return world.m_social_profiles.size(); } };
}

namespace
{
	void SocialChecks()
	{
		{
			auto names = MakeWorld(); Hello(names);
			for (const std::string name : {std::string("   "), std::string("bad\xc2\x85"), std::string("bad\xe2\x80\xae")})
			{
				Check(!names.Handle(2, Json{{"v",1},{"type","hello"},{"name",name},{"resume",""}}.dump()).accepted, "Hello rejects blank, C1 and bidi names");
				const auto reply = names.Handle(1, Json{{"v",1},{"type","rename"},{"seq",1},{"name",name}}.dump());
				Check(!reply.accepted && reply.social, "rename rejects the same unsafe name scalars through social error");
			}
			Check(!names.Handle(2, std::string("{\"v\":1,\"type\":\"hello\",\"name\":\"") + "\xc0\xaf" + "\",\"resume\":\"\"}").accepted, "malformed UTF8 cannot enter Hello name");
			Check(!names.Handle(1, std::string("{\"v\":1,\"type\":\"rename\",\"seq\":1,\"name\":\"") + "\xed\xa0\x80" + "\"}").accepted, "malformed Unicode cannot enter renamed prefix");
			Check(Command(names, {{"type","rename"},{"seq",1},{"name","\xc3\x89lin"}}), "valid Unicode names remain accepted");
			Check(names.Handle(2, Json{{"v",1},{"type","hello"},{"name","\xc3\x89lin"},{"resume",""}}.dump()).accepted, "Hello uses the same valid Unicode name contract");
		}
		{
			auto names = WardenFixture();
			Check(Command(names, {{"type","move"},{"seq",1},{"x",3.5},{"z",.5}}), "rename fixture starts an ordinary route");
			Check(Command(names, {{"type","rename"},{"seq",2},{"name","Mara of the Mere"}}), "authenticated player can apply a display name");
			Check(Self(names)["id"] == 1000 && Self(names)["name"] == "Mara of the Mere" && Self(names)["action"] == "walking", "rename preserves identity and current gameplay intent");
			Check(Self(names,2)["name"] == "Traveller", "rename affects only the authenticated profile");
			Check(!Command(names, {{"type","rename"},{"seq",3},{"name","Forged"},{"target",1001}}), "rename rejects forged target field");
			const auto rejectedName = names.Handle(1, Json{{"v",1},{"type","rename"},{"seq",3},{"name",""}}.dump());
			Check(!rejectedName.accepted && rejectedName.social && Self(names)["action"] == "walking", "rejected name uses scoped social error without cancelling gameplay");
			Check(!Command(names, {{"type","rename"},{"seq",3},{"name",std::string(33,'a')}}) && !Command(names, {{"type","rename"},{"seq",3},{"name","bad\nname"}}), "rename reuses existing nickname length and control bounds");
			Check(Command(names, {{"type","chat"},{"seq",3},{"channel","nearby"},{"text","Hello"}}), "renamed player sends ordinary chat");
			Check(names.TakeSocialEvents(2)[0]["event"]["name"] == "Mara of the Mere", "chat uses accepted authoritative display name");
			names.Disconnect(1); Hello(names,1,"warden-combat-first-token");
			Check(Self(names)["name"] == "Mara of the Mere", "default reconnect greeting does not rename profile");
			auto savedName = AdventureSave(names); names = AdventureLoad(savedName);
			Check(Self(names)["name"] == "Mara of the Mere" && Self(names)["id"] == 1000, "accepted display name survives full world restart");
			names = WardenFixture();
			for (int index = 1; index <= 3; ++index) { Check(Command(names, {{"type","rename"},{"seq",index},{"name","Name " + std::to_string(index)}}), "rename consumes bounded profile social burst"); }
			Check(!Command(names, {{"type","rename"},{"seq",4},{"name","Too soon"}}) && Self(names)["name"] == "Name 3", "rename rate limit leaves accepted identity unchanged");
			Advance(names,40); Check(Command(names, {{"type","rename"},{"seq",4},{"name",std::string(32,'x')}}), "nickname exact byte boundary accepted after refill");
		}
		auto world = WardenFixture();
		Check(Command(world, {{"type","chat"},{"seq",1},{"channel","nearby"},{"text","Hello Willowmere"}}), "nearby chat accepted without gameplay intent");
		Check(world.Snapshot(1)["onlineCount"] == 4, "online count is independent of visible interest");
		for (int peer = 1; peer <= 4; ++peer)
		{
			auto events = world.TakeSocialEvents(peer);
			Check(events.size() == 1 && events[0]["type"] == "social" && events[0]["event"]["player"] == 1000 && events[0]["event"]["name"] == "Traveller", "reliable nearby event carries authoritative identity");
			Check(events[0]["event"]["id"] == 1 && events[0]["event"]["tick"] == 0 && world.TakeSocialEvents(peer).empty(), "event drains once with shared stable identity");
		}
		Check(!Command(world, {{"type","chat"},{"seq",2},{"channel","world"},{"text","spoof"},{"player",1001}}), "chat cannot forge identity fields");
		Check(Command(world, {{"type","move"},{"seq",1},{"x",30.5},{"z",.5}},4), "distant social participant moves normally"); Advance(world,250);
		Check(world.Snapshot(1,2)["onlineCount"] == 4 && world.Snapshot(1,2)["players"].size() < 4, "online count includes distant connections");
		Check(Command(world, {{"type","chat"},{"seq",2},{"channel","nearby"},{"text","near"}}), "nearby send after movement");
		Check(world.TakeSocialEvents(4).empty(), "distant players do not receive nearby chat");
		Check(Command(world, {{"type","chat"},{"seq",3},{"channel","world"},{"text","world"}}), "world send");
		Check(world.TakeSocialEvents(4).size() == 1, "distant player receives world chat");
		Check(!Command(world, {{"type","greet"},{"seq",4},{"target",1003}}), "greet rejects out-of-range target");
		Check(Command(world, {{"type","greet"},{"seq",4},{"target",1001}}), "nearby greeting accepted");
		auto greetings = world.TakeSocialEvents(2);
		Check(greetings.back()["event"]["kind"] == "greet" && greetings.back()["event"]["target"] == 1001, "greeting is an explicit social text event");

		world = WardenFixture();
		for (int sequence = 1; sequence <= 3; ++sequence) { Check(Command(world, {{"type","chat"},{"seq",sequence},{"channel","world"},{"text",std::string(240,'a')}}), "chat allows exact byte limit and burst three"); }
		auto rejected = world.Handle(1, Json{{"v",1},{"type","chat"},{"seq",4},{"channel","world"},{"text","four"}}.dump());
		Check(!rejected.accepted && rejected.social && !rejected.violation, "rate rejection uses non-abuse social error");
		Advance(world,39); Check(!Command(world, {{"type","chat"},{"seq",4},{"channel","world"},{"text","early"}}), "chat token not refilled early");
		world.Tick(); Check(Command(world, {{"type","chat"},{"seq",4},{"channel","world"},{"text","refilled"}}), "chat replenishes one token at two seconds");
		world.Disconnect(1); Hello(world,1,"warden-combat-first-token");
		Check(world.TakeSocialEvents(1).empty() && !Command(world, {{"type","chat"},{"seq",1},{"channel","world"},{"text","reconnect"}}), "reconnect neither replays chat nor refills profile rate bucket");
		for (const auto& text : {std::string(241,'a'),std::string("\n"),std::string("   "),std::string("\xc2\x85"),std::string("\xe2\x80\xa8")})
		{
			Check(!Command(world, {{"type","chat"},{"seq",1},{"channel","world"},{"text",text}}), "chat rejects oversized blank or Unicode-control text");
		}
		Check(Command(world, {{"type","chat"},{"seq",1},{"channel","world"},{"text","caf\xc3\xa9"}},2), "valid UTF-8 remains supported");

		world = WardenFixture();
		Check(Command(world, {{"type","party_invite"},{"seq",1},{"target",1001}}), "leader invites online player");
		auto invite = world.Snapshot(2)["partyInvites"][0]["id"];
		Check(world.Snapshot(3)["partyInvites"].empty(), "invitations private to recipient");
		Check(!Command(world, {{"type","party_accept"},{"seq",1},{"invite",invite}},3), "third party cannot accept another player's invitation");
		Check(Command(world, {{"type","party_accept"},{"seq",1},{"invite",invite}},2), "intended recipient accepts");
		Check(world.Snapshot(1)["party"]["members"].size() == 2 && world.Snapshot(3)["party"].is_null(), "party roster private to members");
		Check(Command(world, {{"type","chat"},{"seq",2},{"channel","party"},{"text","private"}}), "party chat accepted");
		Check(world.TakeSocialEvents(1).size() == 1 && world.TakeSocialEvents(2).size() == 1 && world.TakeSocialEvents(3).empty(), "party chat delivered only to online members");
		Check(!Command(world, {{"type","party_invite"},{"seq",2},{"target",1002}},2), "only party leader invites");
		Advance(world,80);
		for (int target = 1002; target <= 1003; ++target)
		{
			Check(Command(world, {{"type","party_invite"},{"seq",target-999},{"target",target}}), "leader fills party");
			const int peer = target - 999; auto id = world.Snapshot(peer)["partyInvites"][0]["id"];
			Check(Command(world, {{"type","party_accept"},{"seq",1},{"invite",id}},peer), "new member joins");
		}
		Hello(world,5);
		Check(!Command(world, {{"type","party_invite"},{"seq",5},{"target",1004}}), "party cap four enforced");
		Check(Command(world, {{"type","party_leave"},{"seq",5}}), "leader leaves without chat token requirement");
		Check(world.Snapshot(2)["party"]["leader"] == 1001, "leadership transfers to oldest remaining member");
		world.Disconnect(3); Advance(world,599);
		Check(world.Snapshot(2)["party"]["members"].size() == 3 && world.Snapshot(2)["party"]["members"][1]["online"] == false, "disconnected party member retained during thirty-second grace");
		Hello(world,3,"warden-combat-token-2");
		Check(world.Snapshot(3)["party"]["members"].size() == 3 && world.TakeSocialEvents(3).empty(), "reconnect restores ephemeral membership without message replay");
		world.Disconnect(3); Advance(world,600);
		Check(world.Snapshot(2)["party"]["members"].size() == 2, "expired disconnected party member removed");
		Check(Command(world, {{"type","party_invite"},{"seq",2},{"target",1000}},2), "new leader invitation");
		invite = world.Snapshot(1)["partyInvites"][0]["id"]; Advance(world,400);
		Check(world.Snapshot(1)["partyInvites"].empty() && !Command(world, {{"type","party_accept"},{"seq",6},{"invite",invite}}), "twenty-second invite expiry rejects late acceptance");

		world = WardenFixture();
		for (int round = 0; round < 3; ++round)
		{
			for (int peer = 1; peer <= 4; ++peer) { for (int count = 0; count < 3; ++count) { Command(world, {{"type","chat"},{"seq",round*3+count+1},{"channel","nearby"},{"text","bounded"}},peer); } }
			Advance(world,120);
		}
		for (int peer = 1; peer <= 4; ++peer) { Check(world.TakeSocialEvents(peer).size() == 32, "per-connection event queue remains bounded without a transport drain"); }

		world = WardenFixture(); auto saved = AdventureSave(world);
		saved["profiles"][0]["inventory"] = {{"ore",2},{"log",1}}; world = AdventureLoad(saved);
		Check(Command(world, {{"type","interact"},{"seq",1},{"target",601}}), "begin station work before chat"); Advance(world,22);
		Check(Command(world, {{"type","chat"},{"seq",2},{"channel","nearby"},{"text","working"}}), "chat during active station work");
		Check(!Command(world, {{"type","party_accept"},{"seq",3},{"invite",9999}}), "invalid party command during station work"); Advance(world,60);
		Check(Items(world,"copper_bar") == 1, "social success and failure never interrupt station completion");
		world = WardenFixture(); saved = AdventureSave(world);
		saved["profiles"][0]["hp"] = 50; saved["profiles"][0]["inventory"] = {{"bread",1}}; world = AdventureLoad(saved);
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "begin fight before food and social commands"); Advance(world,2);
		Check(Command(world, {{"type","eat"},{"seq",2},{"item","bread"}}), "queue food before social command");
		Check(Command(world, {{"type","chat"},{"seq",3},{"channel","nearby"},{"text","Eating"}}), "social message during queued food"); Advance(world,32);
		Check(Items(world,"bread") == 0 && Self(world)["action"] == "attack", "chat preserves queued food and combat intent");
		World crowded(AdventureDefinition(), [id=0]() mutable { return "social-many-player-token-" + std::to_string(++id); });
		for (int peer = 1; peer <= 513; ++peer) { Hello(crowded,peer); }
		Check(Command(crowded, {{"type","chat"},{"seq",1},{"channel","world"},{"text","Everyone is welcome"}}), "world chat has no fixed recipient population cliff");
		Check(crowded.TakeSocialEvents(513).size() == 1, "world message reaches recipient beyond 512 without a per-recipient admission budget");
		for (int peer = 1; peer <= 513; ++peer) { crowded.Disconnect(peer); }
		Advance(crowded,599); Check(SocialTestAccess::Profiles(crowded) == 513, "social reconnect state retained only for grace interval");
		crowded.Tick(); Check(SocialTestAccess::Profiles(crowded) == 0, "expired offline social identities and credentials are evicted rather than scanned forever");

		world = WardenFixture();
		const auto story = Definition()["localStories"][0];
		Check(Command(world, {{"type","story"},{"seq",1},{"story",story["id"]},{"step",""}}), "begin resident story approach");
		Check(Command(world, {{"type","chat"},{"seq",2},{"channel","nearby"},{"text","On my way"}}), "chat during queued story approach");
		Check(!Command(world, {{"type","party_accept"},{"seq",3},{"invite",9999}}), "social rejection during queued story approach");
		AdvanceUntil(world,[&]
		{
			for (const auto& state : world.Snapshot(1)["localStories"]) { if (state["id"] == story["id"] && state["step"] == story["steps"][0]["id"]) { return true; } }
			return false;
		},"chat and rejected party action preserve story arrival exchange");

		world = WardenFixture(); saved = AdventureSave(world);
		saved["profiles"][0]["hp"] = 50; saved["profiles"][0]["inventory"] = {{"bread",1}}; world = AdventureLoad(saved);
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "begin combat before queued food"); Advance(world,2);
		Check(Command(world, {{"type","eat"},{"seq",2},{"item","bread"}}), "queue food during cooldown");
		Check(Command(world, {{"type","chat"},{"seq",3},{"channel","nearby"},{"text","Eating"}}), "chat leaves queued food intact");
		Advance(world,32); Check(Items(world,"bread") == 0 && Self(world)["action"] == "attack", "queued bread executes and combat continues after chat");
		std::filesystem::remove_all(kAdventurePath);
	}
	int SocialCoins(World& world, int peer)
	{
		for (const auto& item : Self(world,peer)["inventory"]) { if (item["item"] == "coin") { return item["count"]; } }
		return 0;
	}
	World CooperativeFixture()
	{
		auto world = WardenFixture(); auto saved = AdventureSave(world);
		// Reward tests use real equipped defense so a prepared solo participant can
		// finish the longer authored melee cadence without changing encounter damage.
		for (auto& profile : saved["profiles"])
		{
			profile["equipment"]["head"] = "ranger_hood"; profile["equipment"]["body"] = "ranger_body";
			profile["equipment"]["legs"] = "ranger_legs"; profile["equipment"]["feet"] = "ranger_boots";
		}
		world = AdventureLoad(saved);
		for (int peer = 2; peer <= 4; ++peer) { Hello(world, peer, "warden-combat-token-" + std::to_string(peer - 1)); }
		return world;
	}
	void CooperativeWardenChecks()
	{
		auto world = CooperativeFixture();
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "first contributor attacks Warden");
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}},2), "second contributor attacks Warden");
		AdvanceUntil(world,[&]{return WardenState(world)["hp"] == 0;},"two players finish shared encounter",200);
		Check(world.Snapshot(1)["adventureStage"] == 3 && world.Snapshot(2)["adventureStage"] == 3 && world.Snapshot(3)["adventureStage"] == 2, "both damage contributors gain quest credit, spectators do not");
		Check(SocialCoins(world,1) + SocialCoins(world,2) == 15 && Self(world)["xp"].get<int>() + Self(world,2)["xp"].get<int>() == 100, "cooperation divides existing currency and experience without minting extras");
		Check(world.Snapshot(1)["skills"]["combat"].get<int>() + world.Snapshot(2)["skills"]["combat"].get<int>() == 100, "same pooled combat skill XP");
		Check(world.Snapshot(1)["message"].get<std::string>().find("together! Your share:") != std::string::npos && world.Snapshot(2)["message"].get<std::string>().find("together! Your share:") != std::string::npos, "all contributors including finisher retain their accurate share receipt");
		const int coins = SocialCoins(world,1); Advance(world,25);
		Check(SocialCoins(world,1) == coins, "dead boss never rewards twice");
		world = CooperativeFixture(); auto unequal = AdventureSave(world); unequal["warden"]["hp"] = 30;
		unequal["profiles"][1]["equipment"] = {{"weapon","warden_blade"}}; unequal["profiles"][1]["skillXp"]["combat"] = 500;
		world = AdventureLoad(unequal); Hello(world,2,"warden-combat-token-1");
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "one-third contributor attacks"); Advance(world,10);
		Check(Command(world, {{"type","stop"},{"seq",2}}), "one-third contributor waits");
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}},2), "two-thirds contributor finishes"); Advance(world,10);
		// Ranger gear adds one damage, so the split is 11 to 19 of 30: XP goes by remainder, the tied coin by lower ID.
		Check(WardenState(world)["hp"] == 0 && Self(world)["xp"] == 37 && Self(world,2)["xp"] == 63 && SocialCoins(world,1) == 6 && SocialCoins(world,2) == 9, "largest fractional remainder fairly awards unequal contributions before stable ID tie-break");

		world = CooperativeFixture();
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "first player contributes before ally reconnect");
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}},2), "ally contributes before reconnect"); Advance(world,10);
		world.Disconnect(2); Hello(world,2,"warden-combat-token-1");
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}},2), "same profile resumes fight after reconnect");
		AdvanceUntil(world,[&]{return WardenState(world)["hp"] == 0;},"resumed contributors finish",200);
		Check(SocialCoins(world,1)+SocialCoins(world,2) == 15 && Self(world)["xp"].get<int>()+Self(world,2)["xp"].get<int>() == 100, "reconnect does not duplicate contributor identities or pooled rewards");

		world = CooperativeFixture();
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "eventual offline contributor tags boss"); Advance(world,10); world.Disconnect(1);
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}},2), "remaining player finishes boss");
		AdvanceUntil(world,[&]{return world.Snapshot(2)["enemies"][1]["hp"] == 0;},"online participant finishes",320);
		Hello(world,1,"warden-combat-first-token");
		Check(world.Snapshot(1)["adventureStage"] == 2 && world.Snapshot(2)["adventureStage"] == 3 && SocialCoins(world,2) == 15, "offline contributor receives no deferred reward or quest credit");
		Check(world.Snapshot(2)["message"].get<std::string>().find("together") == std::string::npos && world.Snapshot(2)["message"].get<std::string>().find("Return to Elowen") != std::string::npos, "sole eligible recipient gets solo wording and valid quest direction");

		world = CooperativeFixture(); auto completed = AdventureSave(world); completed["profiles"][0]["adventureStage"] = 4; completed["warden"]["hp"] = 10;
		world = AdventureLoad(completed);
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "protector repeats Warden encounter"); Advance(world,10);
		Check(SocialCoins(world,1) == 15 && Self(world)["xp"] == 100 && world.Snapshot(1)["message"].get<std::string>().find("Return to Elowen") == std::string::npos, "completed protector receives unchanged solo pool without false quest instruction");

		world = CooperativeFixture();
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "stale contributor tags boss"); Advance(world,10);
		Check(Command(world, {{"type","stop"},{"seq",2}}), "old contributor stops"); Advance(world,201);
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}},2), "recent player finishes stale encounter");
		AdvanceUntil(world,[&]{return WardenState(world)["hp"] == 0;},"stale contribution encounter ends",320);
		Check(world.Snapshot(1)["adventureStage"] == 2 && SocialCoins(world,2) == 15, "contribution older than ten seconds excluded");

		world = CooperativeFixture(); auto distant = AdventureSave(world);
		distant["warden"]["hp"] = 30;
		distant["profiles"][1]["equipment"] = {{"weapon","warden_blade"}}; distant["profiles"][1]["skillXp"]["combat"] = 9500;
		world = AdventureLoad(distant); Hello(world,2,"warden-combat-token-1");
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "soon distant player contributes"); Advance(world,10);
		Check(Command(world, {{"type","move"},{"seq",2},{"x",24.6},{"z",.5}}), "contributor walks outside reward radius"); Advance(world,187);
		Check(Self(world)["x"].get<double>() > 24.5 && world.TickCount() - 10 < 200, "contributor is distant but still recent");
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}},2), "nearby strong ally finishes"); Advance(world,10);
		Check(WardenState(world)["hp"] == 0 && world.Snapshot(1)["adventureStage"] == 2 && SocialCoins(world,2) == 15, "recent contributor outside twenty-four metres excluded from shared reward");

		world = CooperativeFixture(); auto saved = AdventureSave(world);
		saved["profiles"][0]["inventory"] = {{"coin",std::numeric_limits<int>::max()-100}};
		saved["profiles"][0]["pendingCoins"] = std::numeric_limits<int>::max()-100;
		world = AdventureLoad(saved); Hello(world,2,"warden-combat-token-1");
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}}), "saturated reward store contributor tags boss"); Advance(world,10);
		Check(Command(world, {{"type","stop"},{"seq",2}}), "saturated contributor stays near");
		Check(Command(world, {{"type","attack"},{"seq",1},{"target",202}},2), "other participant attempts final hit"); Advance(world,160);
		Check(WardenState(world)["hp"] > 0 && Self(world)["xp"] == 0 && Self(world,2)["xp"] == 0 && SocialCoins(world,2) == 0 && world.Snapshot(2)["adventureStage"] == 2, "reward capacity failure commits no damage, XP, coins or quest credit for any participant");
		std::filesystem::remove_all(kAdventurePath);
	}
}
