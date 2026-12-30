#include "World.hpp"

#include <algorithm>
#include <cmath>

namespace willowmere
{
	namespace
	{
		bool Fields(const Json& packet, std::initializer_list<const char*> fields)
		{
			return packet.size() == fields.size() && std::all_of(fields.begin(), fields.end(), [&](const char* field) { return packet.contains(field); });
		}
		bool Identity(const Json& value)
		{
			return value.is_number_integer() && !value.is_boolean() && (value.is_number_unsigned() ? value.get<std::uint64_t>() > 0 : value.get<std::int64_t>() > 0);
		}
		bool ChatText(const std::string& text)
		{
			if (text.empty() || text.size() > 240 || std::all_of(text.begin(), text.end(), [](unsigned char c) { return c == ' '; })) { return false; }
			for (std::size_t index = 0; index < text.size();)
			{
				const auto first = static_cast<unsigned char>(text[index++]);
				std::uint32_t code = first; int remaining = 0; std::uint32_t minimum = 0;
				if (first >= 0xc2 && first <= 0xdf) { code &= 0x1f; remaining = 1; minimum = 0x80; }
				else if (first >= 0xe0 && first <= 0xef) { code &= 0x0f; remaining = 2; minimum = 0x800; }
				else if (first >= 0xf0 && first <= 0xf4) { code &= 7; remaining = 3; minimum = 0x10000; }
				else if (first >= 0x80) { return false; }
				for (int count = 0; count < remaining; ++count)
				{
					if (index >= text.size() || (static_cast<unsigned char>(text[index]) & 0xc0) != 0x80) { return false; }
					code = (code << 6) | (static_cast<unsigned char>(text[index++]) & 0x3f);
				}
				if (code < minimum || code > 0x10ffff || (code >= 0xd800 && code <= 0xdfff) || code < 32 || (code >= 127 && code <= 159)
				    || (code >= 0x2028 && code <= 0x202e) || (code >= 0x2066 && code <= 0x2069)) { return false; }
			}
			return true;
		}
	}

	const World::Profile* World::SocialPlayer(std::uint64_t player) const
	{
		const auto state = m_social_profiles.find(player);
		if (state == m_social_profiles.end()) { return nullptr; }
		const auto found = m_profiles.find(state->second.token);
		return found == m_profiles.end() ? nullptr : &found->second;
	}
	PeerId World::SocialPeer(std::uint64_t player) const
	{
		const auto state = m_social_profiles.find(player);
		if (state == m_social_profiles.end()) { return 0; }
		for (const auto& [peer, session] : m_sessions) { if (session.token == state->second.token) { return peer; } }
		return 0;
	}
	std::vector<Json> World::TakeSocialEvents(PeerId peer)
	{
		const auto found = m_sessions.find(peer);
		if (found == m_sessions.end()) { return {}; }
		return std::exchange(found->second.socialEvents, {});
	}
	void World::LeaveParty(std::uint64_t player)
	{
		auto& state = m_social_profiles.at(player);
		const auto party = m_parties.find(state.party);
		if (party != m_parties.end())
		{
			std::erase(party->second.members, player);
			if (party->second.members.empty()) { m_parties.erase(party); }
		}
		state.party = 0;
		std::erase_if(m_party_invites, [&](const auto& entry) { return entry.second.from == player || entry.second.target == player || !m_parties.contains(entry.second.party); });
	}
	void World::TickSocial()
	{
		std::erase_if(m_party_invites, [&](const auto& entry) { return m_tick >= entry.second.expires; });
		for (auto entry = m_social_profiles.begin(); entry != m_social_profiles.end();)
		{
			auto& [player, state] = *entry;
			if (state.offlineUntil != 0 && m_tick >= state.offlineUntil)
			{
				LeaveParty(player); entry = m_social_profiles.erase(entry);
			}
			else { ++entry; }
		}
	}
	Json World::PartySnapshot(const Profile& profile) const
	{
		const auto state = m_social_profiles.find(profile.id);
		if (state == m_social_profiles.end() || !m_parties.contains(state->second.party)) { return nullptr; }
		const auto& party = m_parties.at(state->second.party);
		Json members = Json::array();
		for (auto player : party.members)
		{
			const auto* member = SocialPlayer(player);
			if (member) { members.push_back({{"id", member->id}, {"name", member->name}, {"x", member->position.x}, {"z", member->position.z}, {"hp", member->hp}, {"maxHp", 100}, {"online", SocialPeer(player) != 0}}); }
		}
		return {{"id", state->second.party}, {"leader", party.members.front()}, {"members", members}};
	}
	Json World::InviteSnapshot(const Profile& profile) const
	{
		Json invites = Json::array();
		for (const auto& [id, invite] : m_party_invites)
		{
			if (invite.target != profile.id || m_tick >= invite.expires) { continue; }
			const auto* from = SocialPlayer(invite.from);
			if (from) { invites.push_back({{"id", id}, {"from", from->id}, {"name", from->name}, {"expiresTick", invite.expires}}); }
		}
		return invites;
	}
	bool World::ValidPlayerName(const std::string& name)
	{
		return name.size() <= 32 && ChatText(name);
	}
	Reply World::HandleSocial(Session& session, const Json& packet, const std::string& type, std::uint64_t sequence)
	{
		auto& profile = m_profiles.at(session.token);
		auto& state = m_social_profiles.at(profile.id);
		auto fail = [](const char* message) -> Reply { return {false, message, {}, false}; };
		auto done = [&]() -> Reply { session.sequence = sequence; return {true, {}, {}}; };
		auto refill = [&]()
		{
			const auto tokens = (m_tick - state.refillAt) / (2 * kRate);
			state.tokens = std::min(3, state.tokens + static_cast<int>(std::min<std::uint64_t>(tokens, 3)));
			state.refillAt = state.tokens == 3 ? m_tick : state.refillAt + tokens * 2 * kRate;
		};
		if (type == "rename")
		{
			if (!Fields(packet, {"v", "type", "seq", "name"}) || !packet.at("name").is_string() || !ValidPlayerName(packet.at("name").get<std::string>())) { return fail("Invalid traveller name"); }
			const auto name = packet.at("name").get<std::string>();
			if (name == profile.name) { return done(); }
			refill();
			if (!state.tokens) { return fail("Please wait a moment before changing your name again"); }
			--state.tokens; profile.name = name; session.message = "Name updated.";
			return done();
		}
		if (type == "party_leave")
		{
			if (!Fields(packet, {"v", "type", "seq"})) { return fail("Invalid party leave fields"); }
			LeaveParty(profile.id); return done();
		}
		if (type == "party_accept" || type == "party_decline")
		{
			if (!Fields(packet, {"v", "type", "seq", "invite"}) || !Identity(packet.at("invite"))) { return fail("Invalid party invitation"); }
			const auto found = m_party_invites.find(packet.at("invite").get<std::uint64_t>());
			if (found == m_party_invites.end() || found->second.target != profile.id || m_tick >= found->second.expires) { return fail("That invitation has expired or belongs to someone else"); }
			if (type == "party_decline") { m_party_invites.erase(found); return done(); }
			const auto party = m_parties.find(found->second.party);
			if (state.party || party == m_parties.end() || party->second.members.size() >= 4) { return fail("Leave your current party first, or the invited party is full"); }
			state.party = party->first; party->second.members.push_back(profile.id);
			std::erase_if(m_party_invites, [&](const auto& entry) { return entry.second.target == profile.id; });
			return done();
		}
		if (type == "party_invite")
		{
			if (!Fields(packet, {"v", "type", "seq", "target"}) || !Identity(packet.at("target"))) { return fail("Invalid party invite fields"); }
			const auto target = packet.at("target").get<std::uint64_t>();
			const auto* other = SocialPlayer(target);
			if (!other || target == profile.id || !SocialPeer(target) || m_social_profiles.at(target).party) { return fail("Choose another online player who is not in a party"); }
			if (state.party && (m_parties.at(state.party).members.front() != profile.id || m_parties.at(state.party).members.size() >= 4)) { return fail("Only the leader of a party with room can invite"); }
			int incoming = 0, outgoing = 0;
			for (const auto& [id, invite] : m_party_invites)
			{
				if (invite.target == target) { ++incoming; }
				if (invite.from == profile.id) { ++outgoing; }
				if (invite.from == profile.id && invite.target == target) { return fail("Invitation already pending"); }
			}
			refill();
			if (!state.tokens || incoming >= 8 || outgoing >= 8 || m_party_invites.size() >= 512) { return fail("Please wait before inviting again"); }
			if (!state.party) { state.party = m_next_party++; m_parties[state.party].members.push_back(profile.id); }
			m_party_invites.emplace(m_next_invite++, PartyInvite{profile.id, target, state.party, m_tick + 20 * kRate});
			--state.tokens; return done();
		}

		std::string channel = "nearby", text;
		std::uint64_t target = 0;
		if (type == "chat")
		{
			if (!Fields(packet, {"v", "type", "seq", "channel", "text"}) || !packet.at("channel").is_string() || !packet.at("text").is_string()) { return fail("Invalid chat fields"); }
			channel = packet.at("channel"); text = packet.at("text");
			if ((channel != "nearby" && channel != "world" && channel != "party") || !ChatText(text)) { return fail("Use Nearby, World or Party and 1-240 UTF-8 bytes without control characters"); }
			if (channel == "party" && !state.party) { return fail("Join a party before using Party chat"); }
		}
		else
		{
			if (!Fields(packet, {"v", "type", "seq", "target"}) || !Identity(packet.at("target"))) { return fail("Invalid greeting fields"); }
			target = packet.at("target").get<std::uint64_t>(); const auto* other = SocialPlayer(target);
			if (!other || target == profile.id || !SocialPeer(target) || std::hypot(other->position.x - profile.position.x, other->position.z - profile.position.z) > 24) { return fail("Choose another nearby online player to greet"); }
			text = "greets " + other->name + ".";
		}
		refill();
		if (!state.tokens) { return fail("Please wait before speaking again"); }
		std::vector<Session*> recipients;
		for (auto& [peer, receiver] : m_sessions)
		{
			const auto& other = m_profiles.at(receiver.token);
			const bool receives = channel == "world" || (channel == "party" ? m_social_profiles.at(other.id).party == state.party : std::hypot(other.position.x - profile.position.x, other.position.z - profile.position.z) <= 24);
			if (receives)
			{
				if (receiver.socialEvents.size() >= 32) { return fail("Chat delivery is busy; please retry shortly"); }
				recipients.push_back(&receiver);
			}
		}
		if (channel == "world")
		{
			const auto messages = (m_tick - m_world_chat_tick) / 5;
			m_world_chat_tokens = std::min(4, m_world_chat_tokens + static_cast<int>(std::min<std::uint64_t>(messages, 4)));
			m_world_chat_tick = m_world_chat_tokens == 4 ? m_tick : m_world_chat_tick + messages * 5;
			if (!m_world_chat_tokens) { return fail("World chat is busy; please retry shortly"); }
		}
		Json event{{"id", m_next_social_event++}, {"tick", m_tick}, {"kind", type == "greet" ? "greet" : "chat"}, {"channel", channel}, {"player", profile.id}, {"name", profile.name}, {"text", text}};
		if (target) { event["target"] = target; }
		for (auto* recipient : recipients) { recipient->socialEvents.push_back({{"v", 1}, {"type", "social"}, {"event", event}}); }
		if (channel == "world") { --m_world_chat_tokens; }
		--state.tokens;
		return done();
	}

	bool World::RewardWarden(Enemy& enemy, Profile& hitter, int damage)
	{
		auto contributions = enemy.contributions;
		auto& final = contributions[hitter.id]; final.damage += damage; final.tick = m_tick;
		struct Share { Profile value; int damage, coins = 0, xp = 0; };
		std::map<std::uint64_t, Share> shares;
		int total = 0;
		for (const auto& [id, contribution] : contributions)
		{
			const auto* profile = SocialPlayer(id);
			if (contribution.damage <= 0 || m_tick - contribution.tick > 10 * kRate || !profile || !SocialPeer(id) || std::hypot(profile->position.x - enemy.position.x, profile->position.z - enemy.position.z) > 24) { continue; }
			shares.emplace(id, Share{*profile, contribution.damage}); total += contribution.damage;
		}
		if (!total) { return false; }
		int coinsLeft = enemy.coins, xpLeft = enemy.xp;
		for (auto& [id, share] : shares) { share.coins = enemy.coins * share.damage / total; share.xp = enemy.xp * share.damage / total; coinsLeft -= share.coins; xpLeft -= share.xp; }
		auto remainder = [&](int pool, int remaining, bool coins)
		{
			std::vector<std::uint64_t> order;
			for (const auto& [id, share] : shares) { order.push_back(id); }
			std::sort(order.begin(), order.end(), [&](auto a, auto b)
			{
				const int left = pool * shares.at(a).damage % total, right = pool * shares.at(b).damage % total;
				return left != right ? left > right : a < b;
			});
			for (int index = 0; index < remaining; ++index) { auto& share = shares.at(order[index]); if (coins) { ++share.coins; } else { ++share.xp; } }
		};
		remainder(enemy.coins, coinsLeft, true); remainder(enemy.xp, xpLeft, false);
		for (auto& [id, share] : shares)
		{
			if (share.coins && !RewardCoins(share.value, share.coins)) { return false; }
			GrantExperience(share.value, share.xp); GrantSkillExperience(share.value, "combat", share.xp);
			if (share.value.adventureStage == 2) { share.value.adventureStage = 3; }
		}
		// Commit every participant only after all bounded reward stores accept.
		for (auto& [id, share] : shares)
		{
			m_profiles.at(m_social_profiles.at(id).token) = std::move(share.value);
			auto& session = m_sessions.at(SocialPeer(id));
			session.message = std::string(shares.size() > 1 ? "Mire Warden defeated together! Your share: " : "Mire Warden defeated! Reward: ") + std::to_string(share.coins) + " coins / " + std::to_string(share.xp) + " XP.";
			if (m_profiles.at(session.token).adventureStage == 3) { session.message += " Return to Elowen."; }
		}
		return true;
	}
}
