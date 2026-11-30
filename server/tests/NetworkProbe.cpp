#include "World.hpp"

#include <algorithm>
#include <chrono>
#include <fstream>
#include <iostream>
#include <memory>
#include <limits>
#include <thread>
#include <set>
#include <enet/enet.h>

using willowmere::Json;
namespace
{
	struct Client
	{
		ENetPeer* peer = nullptr;
		bool welcomed = false;
		std::string resume;
		std::uint64_t id = 0, sequence = 0, firstTick = 0, lastTick = 0, snapshots = 0;
		Json state;
		willowmere::Point movementOrigin;
		bool hasMovementOrigin = false;
		std::set<std::uint64_t> socialIds;
		std::vector<std::string> socialTexts;
		int socialErrors = 0;
		int craftAccepted = 0, craftRejected = 0;
		std::set<std::uint64_t> craftRejectionSequences;
	};
	void Send(Client& client, Json packet)
	{
		packet["v"] = 1;
		if (packet["type"] != "hello") { packet["seq"] = ++client.sequence; }
		const auto bytes = packet.dump();
		auto* wire = enet_packet_create(bytes.data(), bytes.size(), ENET_PACKET_FLAG_RELIABLE);
		if (!wire || enet_peer_send(client.peer, 0, wire) != 0) { if (wire) { enet_packet_destroy(wire); } throw std::runtime_error("Probe send failed"); }
	}
	int Count(const Json& state, const std::string& item)
	{
		if (!state.contains("players")) { return 0; }
		for (const auto& player : state["players"])
		{
			if (player["id"] == state["you"])
			{
				for (const auto& entry : player["inventory"]) { if (entry["item"] == item) { return entry["count"]; } }
			}
		}
		return 0;
	}
}

int main(int argc, char** argv)
{
	try
	{
		std::string hostName = "127.0.0.1", resumePath;
		int port = 27056, count = 2, seconds = 5;
		bool exercise = false, flood = false, social = false, recipes = false;
		for (int i = 1; i < argc; ++i)
		{
			const std::string argument = argv[i];
			if (argument == "--exercise") { exercise = true; continue; }
			if (argument == "--flood") { flood = true; continue; }
			if (argument == "--social") { social = true; continue; }
			if (argument == "--recipes") { recipes = true; continue; }
			if (++i >= argc) { throw std::runtime_error("Missing probe option value"); }
			if (argument == "--host") { hostName = argv[i]; }
			else if (argument == "--port") { port = std::stoi(argv[i]); }
			else if (argument == "--clients") { count = std::stoi(argv[i]); }
			else if (argument == "--seconds") { seconds = std::stoi(argv[i]); }
			else if (argument == "--resume-file") { resumePath = argv[i]; }
			else { throw std::runtime_error("Unknown probe option"); }
		}
		if (count < 1 || count > 128 || port < 1 || port > 65535 || seconds < 1 || seconds > 3600) { throw std::runtime_error("Probe option out of range"); }
		if (social && (count != 2 || exercise || flood)) { throw std::runtime_error("Social probe requires exactly two clients without exercise/flood"); }
		if (recipes && (count != 2 || exercise || flood || social)) { throw std::runtime_error("Recipe probe requires exactly two clients without other exercises"); }
		Json credentials = Json::array();
		if (!resumePath.empty() && std::filesystem::exists(resumePath)) { std::ifstream file(resumePath); file >> credentials; }
		if (enet_initialize() != 0) { throw std::runtime_error("ENet initialize failed"); }
		struct EnetLifetime { ~EnetLifetime() { enet_deinitialize(); } } lifetime;
		std::unique_ptr<ENetHost, decltype(&enet_host_destroy)> host(enet_host_create(nullptr, count, 3, 0, 0), enet_host_destroy);
		if (!host) { throw std::runtime_error("Client host create failed"); }
		host->maximumWaitingData = 4 * 1024 * 1024;
		host->maximumPacketSize = 64 * 1024;
		// A load probe multiplexes many clients through one socket; size its receive
		// buffer for a complete snapshot burst rather than a single client's traffic.
		enet_socket_set_option(host->socket, ENET_SOCKOPT_RCVBUF, 4 * 1024 * 1024);
		ENetAddress address{};
		if (enet_address_set_host(&address, hostName.c_str()) != 0) { throw std::runtime_error("Cannot resolve server"); }
		address.port = static_cast<enet_uint16>(port);
		std::vector<Client> clients(count);
		std::map<ENetPeer*, int> indexes;
		for (int i = 0; i < count; ++i)
		{
			clients[i].peer = enet_host_connect(host.get(), &address, 3, 0);
			if (!clients[i].peer) { throw std::runtime_error("Client connect allocation failed"); }
			if (i < credentials.size()) { clients[i].resume = credentials[i]; }
			indexes.emplace(clients[i].peer, i);
		}
		using Clock = std::chrono::steady_clock;
		const auto start = Clock::now();
		auto nextMove = start;
		int stage = 0;
		bool sharedResource = false, sharedEnemy = false, floodSent = false, floodDisconnected = false;
		std::uint64_t bytesReceived = 0;
		std::uint64_t recipeCompletionTick = 0;
		std::uint64_t harvestStartTick = 0, harvestRewardTick = 0;
		int harvestTotalTicks = 0;
		bool settledHarvestObserved = false;
		std::size_t peakVisible = 0;
		while (Clock::now() - start < std::chrono::seconds(seconds))
		{
			ENetEvent event{};
			for (int work = 0; work < 1024 && enet_host_service(host.get(), &event, 0) > 0; ++work)
			{
				auto& client = clients.at(indexes.at(event.peer));
				if (event.type == ENET_EVENT_TYPE_CONNECT) { Send(client, {{"type", "hello"}, {"name", "Probe " + std::to_string(indexes.at(event.peer))}, {"resume", client.resume}}); }
				else if (event.type == ENET_EVENT_TYPE_DISCONNECT)
				{
					if (flood && indexes.at(event.peer) == count - 1) { floodDisconnected = true; }
					else { throw std::runtime_error("Healthy probe client disconnected"); }
				}
				else if (event.type == ENET_EVENT_TYPE_RECEIVE)
				{
					std::unique_ptr<ENetPacket, decltype(&enet_packet_destroy)> packet(event.packet, enet_packet_destroy);
					bytesReceived += packet->dataLength;
					const auto value = Json::parse(packet->data, packet->data + packet->dataLength);
					if (value.at("type") == "welcome")
					{
						if (client.welcomed) { throw std::runtime_error("Connection received duplicate/cross-generation welcome"); }
						client.welcomed = true; client.id = value.at("player"); client.resume = value.at("resume");
					}
					else if (value.at("type") == "state")
					{
						if (client.welcomed && value.at("you") != client.id) { throw std::runtime_error("Snapshot identity differs from this connection's welcome"); }
						if (client.snapshots == 0) { client.firstTick = value.at("tick"); }
						client.lastTick = value.at("tick");
						++client.snapshots;
						client.state = value;
						if (recipes && indexes.at(event.peer) == 0)
						{
							const auto& action = value.at("action"); const auto tick = value.at("tick").get<std::uint64_t>();
							if (action.at("target") == 1 && action.at("phase") == "active")
							{
								const int progress = action.at("progressTicks"), total = action.at("totalTicks");
								const auto startTick = tick - progress;
								if (!harvestStartTick) { harvestStartTick = startTick; harvestTotalTicks = total; }
								if (startTick != harvestStartTick || total != 20 || Count(value,"log") != 0 || value["skills"]["woodcutting"] != 0 || value["resources"][0]["remaining"] != 1) { throw std::runtime_error("Initial harvest active cycle shifted or granted/depleted before its deadline"); }
								settledHarvestObserved |= progress >= 8;
							}
							if (Count(value,"log") == 1 && !harvestRewardTick)
							{
								if (!harvestStartTick || !settledHarvestObserved || tick < harvestStartTick + harvestTotalTicks || value["resources"][0]["remaining"] != 0) { throw std::runtime_error("One-charge harvest did not expose settled work before its timed receipt"); }
								harvestRewardTick = tick;
							}
						}
						peakVisible = std::max(peakVisible, value.at("players").size());
						for (const auto& player : value.at("players"))
						{
							if (client.welcomed && player.at("id") == client.id && !client.hasMovementOrigin)
							{
								client.movementOrigin = {player.at("x"), player.at("z")};
								client.hasMovementOrigin = true;
							}
							if (player.at("id") != value.at("you") && (player.contains("inventory") || player.contains("xp") || player.contains("pendingCoins") || player.contains("slotsUsed") || player.contains("bagSlots") || player.contains("skills") || player.contains("skillXp") || player.contains("adventureStage") || player.contains("localStories"))) { throw std::runtime_error("Server leaked private progression"); }
						}
						if (indexes.at(event.peer) != 0)
						{
							for (const auto& resource : value.at("resources")) { if (resource.at("id") == 1 && resource.at("remaining") == 0) { sharedResource = true; } }
							for (const auto& enemy : value.at("enemies")) { if (enemy.at("alive") == false) { sharedEnemy = true; } }
						}
					}
					else if (value.at("type") == "command_result" && recipes)
					{
						if (indexes.at(event.peer) != 0 || event.channelID != 0 || !(packet->flags & ENET_PACKET_FLAG_RELIABLE) || value != Json{{"v",1},{"type","command_result"},{"seq",7},{"accepted",true}} || ++client.craftAccepted != 1) { throw std::runtime_error("Craft result identity/privacy/reliable delivery failed"); }
					}
					else if (value.at("type") == "error" && recipes)
					{
						const auto sequence = value.at("seq").get<std::uint64_t>();
						const auto message = value.at("message").get<std::string>();
						if (indexes.at(event.peer) != 0 || event.channelID != 0 || !(packet->flags & ENET_PACKET_FLAG_RELIABLE) || !client.craftRejectionSequences.insert(sequence).second
							|| (sequence == 1 ? message != "Missing ingredients for Smelt copper bar." : sequence != 2 || message != "Requires Smithing level 2.")) { throw std::runtime_error("Craft rejection identity/privacy/reliable delivery failed"); }
						++client.craftRejected;
					}
					else if (value.at("type") == "social" && (social || recipes))
					{
						if (event.channelID != 0 || !(packet->flags & ENET_PACKET_FLAG_RELIABLE)) { throw std::runtime_error("Social event did not use reliable transport channel"); }
						const auto& message = value.at("event");
						if (!client.socialIds.insert(message.at("id").get<std::uint64_t>()).second) { throw std::runtime_error("Duplicate social event"); }
						client.socialTexts.push_back(message.at("text"));
					}
					else if (value.at("type") == "social_error" && social) { ++client.socialErrors; }
					else if (value.at("type") == "error" && !flood) { throw std::runtime_error("Server rejected healthy probe: " + value.at("message").get<std::string>()); }
				}
			}
			if (recipes && clients[0].welcomed && clients[1].welcomed && !clients[0].state.empty() && !clients[1].state.empty())
			{
				auto& first = clients[0];
				if (stage == 0)
				{
					Send(first, {{"type","interact"},{"target",601}});
					Send(first, {{"type","work"},{"target",602},{"recipe","tempered_sword"}});
					Send(first, {{"type","chat"},{"channel","nearby"},{"text","recipe-interleaving"}});
					stage = 1;
				}
				else if (stage == 1 && first.craftRejected == 2 && first.socialTexts.size() == 1 && clients[1].socialTexts.size() == 1)
				{
					for (const auto& player : first.state.at("players")) { if (player.at("id") == first.id && player.at("action") != "idle") { throw std::runtime_error("Unfunded craft incorrectly replaced the current action"); } }
					Send(first, {{"type","gather"},{"target",1}}); stage = 2;
				}
				else if (stage == 2 && Count(first.state,"log") == 1) { Send(first, {{"type","gather"},{"target",2}}); stage = 3; }
				else if (stage == 3 && Count(first.state,"ore") == 2)
				{
					Send(first, {{"type","stop"}}); Send(first, {{"type","interact"},{"target",601}}); stage = 4;
				}
				else if (stage == 4 && first.craftAccepted == 1) { stage = 5; }
				else if (stage == 5 && Count(first.state,"copper_bar") == 1)
				{
					if (Count(first.state,"ore") != 0 || Count(first.state,"log") != 0 || first.state["skills"] != Json{{"woodcutting",10},{"mining",30},{"smithing",20},{"combat",0}}) { throw std::runtime_error("Ordinarily funded craft did not commit its exact transaction"); }
					for (const auto& player : first.state.at("players")) { if (player.at("id") == first.id && player.at("xp") != 60) { throw std::runtime_error("Gathering and crafting aggregate XP differs from exact rewards"); } }
					recipeCompletionTick = first.lastTick; stage = 6;
				}
				else if (stage == 6 && first.lastTick >= recipeCompletionTick + 10) { stage = 7; }
			}
			if (social && clients[0].welcomed && clients[1].welcomed && !clients[0].state.empty() && !clients[1].state.empty())
			{
				auto& first = clients[0]; auto& second = clients[1];
				if (stage == 0) { Send(first, {{"type","chat"},{"channel","nearby"},{"text","local"}}); Send(first, {{"type","chat"},{"channel","world"},{"text","global"}}); stage = 1; }
				else if (stage == 1 && first.socialTexts.size() == 2 && second.socialTexts.size() == 2) { Send(first, {{"type","party_invite"},{"target",second.id}}); stage = 2; }
				else if (stage == 2 && !second.state.at("partyInvites").empty()) { Send(second, {{"type","party_accept"},{"invite",second.state["partyInvites"][0]["id"]}}); stage = 3; }
				else if (stage == 3 && !first.state.at("party").is_null() && !second.state.at("party").is_null() && second.state["party"]["members"].size() == 2) { Send(second, {{"type","chat"},{"channel","party"},{"text","private"}}); stage = 4; }
				else if (stage == 4 && first.socialTexts.size() == 3 && second.socialTexts.size() == 3) { Send(first, {{"type","party_leave"}}); Send(first, {{"type","chat"},{"channel","world"},{"text","rate-blocked"}}); stage = 5; }
				else if (stage == 5 && first.state.at("party").is_null() && first.socialErrors > 0) { Send(second, {{"type","chat"},{"channel","party"},{"text","alone"}}); stage = 6; }
			}
			if (exercise && clients[0].welcomed)
			{
				auto& actor = clients[0];
				if (stage == 0) { Send(actor, {{"type", "equip"}, {"item", "bronze_sword"}}); Send(actor, {{"type", "gather"}, {"target", 1}}); stage = 1; }
				else if (stage == 1 && Count(actor.state, "log") >= 5) { Send(actor, {{"type", "talk"}, {"target", 101}}); stage = 2; }
				else if (stage == 2 && actor.state.value("questComplete", false)) { Send(actor, {{"type", "attack"}, {"target", 201}}); stage = 3; }
				else if (stage == 3 && Count(actor.state, "coin") >= 7) { stage = 4; }
			}
			if (!exercise && !social && !recipes && Clock::now() >= nextMove)
			{
				for (int i = 0; i < count; ++i)
				{
					const auto& client = clients[i];
					if (client.welcomed && client.hasMovementOrigin && !(flood && i == count - 1))
					{
						Send(clients[i], {{"type", "move"}, {"x", client.movementOrigin.x + i % 4}, {"z", client.movementOrigin.z + i / 4 % 4}});
					}
				}
				nextMove = Clock::now() + std::chrono::milliseconds(500);
			}
			if (flood && !floodSent && clients.back().welcomed)
			{
				for (int i = 0; i < 200; ++i) { Send(clients.back(), {{"type", "stop"}}); }
				floodSent = true;
			}
			enet_host_flush(host.get());
			std::this_thread::sleep_for(std::chrono::milliseconds(1));
		}
		std::uint64_t totalSnapshots = 0, minTickSpan = std::numeric_limits<std::uint64_t>::max();
		credentials = Json::array();
		for (int i = 0; i < count; ++i)
		{
			auto& client = clients[i];
			if (!client.welcomed) { throw std::runtime_error("Not all clients received welcome"); }
			if (!(flood && i == count - 1))
			{
				if (client.snapshots < 2 || client.lastTick <= client.firstTick || client.lastTick - client.firstTick < static_cast<std::uint64_t>(std::max(1, seconds - 2) * 20)) { throw std::runtime_error("Healthy client's simulation did not progress for requested duration: player=" + std::to_string(client.id) + " firstTick=" + std::to_string(client.firstTick) + " lastTick=" + std::to_string(client.lastTick) + " snapshots=" + std::to_string(client.snapshots)); }
				minTickSpan = std::min(minTickSpan, client.lastTick - client.firstTick);
			}
			totalSnapshots += client.snapshots;
			credentials.push_back(client.resume);
			enet_peer_disconnect(client.peer, 0);
		}
		enet_host_flush(host.get());
		if (!resumePath.empty()) { std::ofstream file(resumePath); file.exceptions(std::ios::badbit | std::ios::failbit); file << credentials.dump(2); }
		if (exercise && (stage != 4 || (count > 1 && (!sharedResource || !sharedEnemy)))) { throw std::runtime_error("Gameplay/shared-state exercise incomplete; use a fresh server data directory and --seconds 25"); }
		if (flood && !floodDisconnected) { throw std::runtime_error("Flooding client was not disconnected"); }
		if (social && (stage != 6 || clients[0].socialTexts.size() != 3 || clients[1].socialTexts.size() != 4 || clients[1].socialTexts.back() != "alone" || clients[0].socialErrors == 0)) { throw std::runtime_error("Reliable social delivery, party privacy or isolated rejection exercise incomplete"); }
		if (recipes && (stage != 7 || !harvestRewardTick || !settledHarvestObserved || clients[0].craftAccepted != 1 || clients[0].craftRejectionSequences != std::set<std::uint64_t>{1,2} || clients[1].craftAccepted || clients[1].craftRejected || Count(clients[0].state,"copper_bar") != 1 || Count(clients[0].state,"tempered_sword") != 0)) { throw std::runtime_error("Timed harvest, recipe preflight, ordinary funding, reliable private result or one-shot transaction exercise incomplete"); }
		auto report = Json{{"type", "probeReport"}, {"clients", count}, {"seconds", seconds}, {"snapshots", totalSnapshots}, {"bytesReceived", bytesReceived}, {"minimumTickSpan", minTickSpan}, {"peakVisible", peakVisible}, {"gameplayStage", stage}, {"sharedResource", sharedResource}, {"sharedEnemy", sharedEnemy}, {"floodDisconnected", floodDisconnected}, {"firstPlayer", clients[0].id}, {"firstPlayerCoins", Count(clients[0].state, "coin")}, {"firstPlayerQuest", clients[0].state.value("questComplete", false)}, {"passed", true}};
		if (recipes) { report["initialHarvest"] = {{"startTick",harvestStartTick},{"intervalTicks",harvestTotalTicks},{"firstRewardTick",harvestRewardTick},{"settledActiveWorkObserved",settledHarvestObserved},{"chargeBefore",1},{"chargeAfter",0}}; }
		std::cout << report.dump() << '\n';
		return 0;
	}
	catch (const std::exception& error) { std::cerr << "Probe failed: " << error.what() << '\n'; return 1; }
}
