#pragma once

#include <cstdint>
#include <array>
#include <filesystem>
#include <functional>
#include <map>
#include <set>
#include <string>
#include <string_view>
#include <unordered_map>
#include <utility>
#include <vector>
#include <nlohmann/json.hpp>
#include "Skills.hpp"
#include "AvatarRules.hpp"

namespace willowmere
{
	using Json = nlohmann::json;
	using PeerId = std::uint64_t;
	struct Point { double x = 0; double z = 0; };
	struct Reply
	{
		bool accepted = false;
		std::string error;
		Json packet;
		bool violation = true;
		bool social = false;
	};

	// Single-threaded deterministic world; no renderer, window, ECS or scripting dependency.
	class World
	{
	public:
		using TokenFactory = std::function<std::string()>;
		explicit World(Json definition, TokenFactory tokenFactory = {});
		Reply Handle(PeerId peer, std::string_view bytes);
		void Disconnect(PeerId peer);
		void Tick();
		// What other players see of each player, written out once and shared by every recipient of the same tick.
		using PublicPlayers = std::unordered_map<std::uint64_t, std::string>;
		std::string SnapshotText(PeerId peer, double radius, PublicPlayers& shared) const;
		Json Snapshot(PeerId peer, double radius = 32) const;
		std::vector<Json> TakeSocialEvents(PeerId peer);
		void Save(const std::filesystem::path& dataDirectory) const;
		void Load(const std::filesystem::path& dataDirectory);
		bool IsWalkable(Point point) const;
		std::size_t PlayerCount() const { return m_sessions.size(); }
		std::uint64_t TickCount() const { return m_tick; }
		static constexpr std::size_t kMaxCommandBytes = 2048;
		// ENet and ServerConnections cap application payloads at 64 KiB. The Web
		// gateway separately allows its eight-byte envelope (MaxPayload + 8).
		static constexpr std::size_t kMaxSnapshotBytes = 64 * 1024;
		static constexpr std::uint64_t kRate = 20;

	private:
		Reply HandleCommand(PeerId peer, std::string_view bytes, std::uint64_t& correlation, bool& crafting);
		friend struct SocialTestAccess;
		struct NavigationObstacle
		{
			int id = 0;
			Point minimum;
			Point maximum;
			double radius = 0;
			Point expandedMinimum{};
			Point expandedMaximum{};
		};
		void BuildObstacleBins();
		bool IsClear(Point point, int ignoredResource = 0) const;
		bool IsSegmentClear(Point from, Point to) const;
		std::vector<NavigationObstacle> m_obstacles;
		Point m_world_minimum;
		Point m_world_maximum;
		int m_obstacle_columns = 0;
		int m_obstacle_rows = 0;
		std::vector<std::vector<std::size_t>> m_obstacle_bins;
		bool m_has_interiors = false;
		struct NavigationCell
		{
			std::uint32_t generation = 0;
			int cost = 0;
			int parent = -1;
			std::uint8_t walkability = 0;
			std::uint8_t knownEdges = 0;
			std::uint8_t clearEdges = 0;
		};
		struct NavigationWorkspace
		{
			std::vector<NavigationCell> cells;
			std::vector<std::pair<int, int>> open;
			std::uint32_t generation = 0;
		};
		// Searches run serially. Collision is immutable after construction, so static
		// lattice results survive searches; generation tags isolate search-local state.
		mutable NavigationWorkspace m_navigation;
		struct MeleeCycle
		{
			enum class Phase { Idle, Windup, Recovery };
			Phase phase = Phase::Idle;
			std::uint64_t target = 0;
			std::uint64_t startTick = 0, impactTick = 0, recoveryEndTick = 0;
			std::string outcome = "none";
			std::string style = "body";
			int damage = 0;
			std::string weapon;
			PeerId peer = 0;
			std::uint64_t sessionIdentity = 0;
		};
		struct HitEvent
		{
			std::uint64_t tick = 0;
			int damage = 0;
		};
		struct Profile
		{
			std::uint64_t id = 0;
			std::string name;
			Point position;
			int hp = 100;
			bool runEnabled = false;
			// Fixed-point twentieths keep drain/regeneration deterministic at 20 Hz.
			int runEnergyUnits = 2000;
			int xp = 0;
			std::map<std::string, int> skillXp = EmptySkills();
			int legacyXp = 0;
			std::map<std::string, int> inventory;
			std::array<std::string, 28> bagSlots;
			std::map<std::string, std::string> equipment;
			Json appearance = DefaultAppearance();
			bool starterGranted = false;
			int pendingCoins = 0;
			bool questComplete = false;
			int adventureStage = 0;
			int contractsCompleted = 0;
			std::map<std::string, std::string> localStories;
			std::uint64_t nextAction = 0;
			std::uint64_t lastDeathTick = 0;
			HitEvent hit;
		};
		struct Session
		{
			std::string token;
			std::uint64_t identity = 0;
			MeleeCycle melee;
			std::uint64_t sequence = 0;
			std::uint64_t window = 0;
			unsigned commands = 0;
			std::string action = "idle";
			std::string message = "Welcome to Willowmere. Ask Guide Elowen about helping the village.";
			int target = 0;
			std::uint64_t stationReadyAt = 0;
			std::string recipe;
			int remaining = 1;
			bool eatPending = false;
			int foodSlot = -1;
			std::string food;
			int useSlot = -1;
			std::vector<Point> path;
			std::size_t waypoint = 0;
			bool running = false;
			bool runExhausted = false;
			bool lookBack = false;
			double facing = 0;
			std::uint64_t gatherStartedAt = 0;
			int gatherInterval = 0;
			std::uint64_t residentRepathAt = 0;
			std::string pendingStory;
			std::string pendingStoryStep;
			Json conversation = nullptr;
			std::vector<Json> socialEvents;
			// Sorted ids this peer saw in its last snapshot, so interest keeps them a little past the radius
			mutable std::vector<std::uint64_t> visiblePlayers;
		};
		struct Resource
		{
			int id = 0;
			std::uint32_t introducedRevision = 1;
			std::string kind;
			std::string name;
			std::size_t rule = 0;
			bool harvestTree = false;
			double reach = 1.6;
			Point position;
			int capacity = 0;
			int remaining = 0;
			std::uint64_t respawnTicks = 0;
			std::uint64_t readyAt = 0;
		};
		struct Enemy
		{
			enum class SlamPhase { Idle, Windup, Recovery };
			int id = 201;
			std::string name;
			Point position;
			Point home;
			int damage = 0, coins = 0, xp = 0;
			std::uint64_t windupTicks = 0, attackTicks = 0;
			struct Drop { std::string item; int count = 1; int percent = 100; };
			std::vector<Drop> drops;
			int hp = 30;
			int maxHp = 30;
			std::uint64_t respawnTicks = 300;
			std::uint64_t readyAt = 0;
			std::uint64_t nextAttack = 0;
			std::uint64_t lastStrikeTick = 0;
			MeleeCycle melee;
			SlamPhase slamPhase = SlamPhase::Idle;
			HitEvent hit;
			int regularStrikes = 0;
			std::uint64_t slamSequence = 0;
			std::uint64_t slamStart = 0, slamImpact = 0, slamRecoveryEnd = 0;
			Point slamPosition{};
			struct Contribution { int damage = 0; std::uint64_t tick = 0; };
			std::map<std::uint64_t, Contribution> contributions;
		};
		struct GatherRule
		{
			std::string kind;
			int tier = 1;
			std::string item;
			int level = 1, toolTier = 0, xp = 0, ticks = 0;
		};
		struct Item
		{
			std::string name;
			bool stackable = false;
			std::string equipmentSlot;
			int attackDamage = 0;
			int block = 0;
			int heal = 0;
			int tier = 0;
			int attackTicks = 32;
			std::string style;
			int requiredCombatLevel = 1;
			bool ammo = false;
			std::string tool;
		};
		static constexpr std::size_t kMaxGroundItems = 256;
		struct GroundItem
		{
			int id = 1000000;
			std::string item;
			int count = 0;
			Point position;
		};
		bool PlaceOnGround(const std::string& item, int count, Point position);
		int SlotsUsed(const Profile& profile) const;
		std::array<std::string, 28> ReconciledBag(const Profile& profile) const;
		void ReconcileBag(Profile& profile) const;
		void RemoveBagItems(Profile& profile, const std::string& item, int count, int preferred = -1) const;
		bool CanAdd(const Profile& profile, const std::string& item, int count) const;
		int BestTool(const Profile& profile, const std::string& tool) const;
		bool CanGather(const Profile& profile, const Resource& resource, std::string& message) const;
		int GatherInterval(const Profile& profile, const Resource& resource) const;
		void Eat(Profile& profile, Session& session, const std::string& item, int slot) const;
		void GrantStarter(Profile& profile) const;
		bool RewardCoins(Profile& profile, int count) const;
		void ClaimCoins(Profile& profile) const;
		void GrantExperience(Profile& profile, int amount) const;
		void GrantSkillExperience(Profile& profile, const std::string& skill, int amount) const;
		struct Recipe
		{
			std::string command;
			int target = 0;
			std::string name;
			std::string skill;
			int level = 1;
			int adventureStage = 0;
			std::map<std::string, int> inputs;
			std::string output;
			int count = 1;
			int xp = 0;
			int seconds = 1;
			// Carried but never used up, and how long a lit fire burns; both only for work done from the bag.
			std::string tool;
			int fireSeconds = 0;
		};
		struct Fire { Point position; int tier = 1; std::uint64_t expires = 0; };
		static constexpr std::size_t kMaxFires = 64;
		std::map<int, Fire> m_fires;
		int m_next_fire = 900000;
		bool FireBlocked(Point position) const;
		bool StepAside(const Profile& profile, Session& session) const;
		void LightFire(const Profile& profile, const Recipe& recipe);
		bool PerformWork(Profile& profile, const Session& session, std::string& message) const;
		std::map<std::string, Recipe> m_recipes;
		std::map<int, std::string> m_default_recipes;
		bool RecipeUnlocked(const Profile& profile, const Recipe& recipe, std::string& message) const;
		bool RecipeExchange(Profile& profile, const Recipe& recipe, std::string& message) const;
		Reply Hello(PeerId peer, const Json& packet);
		std::vector<Point> FindPath(Point from, Point to, double reach) const;
		void Interact(Profile& profile, Session& session);
		void Stop(Session& session);
		bool WieldsBow(const Profile& profile) const;
		std::string BestArrow(const Profile& profile) const;
		bool InAttackReach(const Profile& profile, const Enemy& enemy) const;
		void TickPlayerMelee(Profile& profile, Session& session);
		void TickEnemyCombat(Enemy& enemy);
		Enemy ReadEnemy(const Json& value) const;
		Enemy* FindEnemy(int id);
		const Enemy* FindEnemy(int id) const;
		std::string GrantDrops(const Enemy& enemy, Profile& profile);
		int DamagePlayer(Profile& profile, Session& session, int baseDamage);
		void RecordHit(HitEvent& hit, int damage);
		static void CancelMelee(MeleeCycle& cycle);
		static Json MeleeSnapshot(const MeleeCycle& cycle);
		void StartMelee(MeleeCycle& cycle, std::uint64_t target, std::uint64_t windup, std::uint64_t duration);
		Json ActionFeedback(const Profile& profile, const Session& session) const;
		Json m_definition;
		TokenFactory m_token_factory;
		std::map<std::string, Profile> m_profiles;
		std::map<PeerId, Session> m_sessions;
		std::vector<Resource> m_resources;
		std::vector<GatherRule> m_gathering;
		std::uint32_t m_resource_revision = 1;
		// Nodes the world no longer grows; saves that remember them still load.
		std::set<int> m_retired_resources;
		std::map<std::string, Item> m_items;
		std::map<std::string, int> m_shop_stock;
		struct ResidentStop
		{
			Point position;
			std::uint64_t dwellTicks = 0;
			std::uint64_t travelTicks = 0;
			std::string activity;
			std::string kind;
			std::vector<Point> path;
			std::vector<double> distances;
		};
		struct Resident
		{
			Point position;
			std::string name;
			std::string dialogue;
			std::vector<ResidentStop> routine;
			std::uint64_t cycleTicks = 0;
			std::string action = "idle";
			std::string kind;
		};
		struct StoryStep
		{
			std::string id;
			int resident = 0;
			std::string text;
			std::map<std::string, int> items;
		};
		struct LocalStory
		{
			std::string title;
			int giver = 0;
			std::string intro;
			int rewardCoins = 0;
			int rewardXp = 0;
			std::string rewardSkill;
			std::vector<StoryStep> steps;
		};
		void ConfigureResident(Resident& resident, const Json& value);
		void ReadLocalStories();
		void UpdateResidents();
		std::string ResidentDialogue(const Profile& profile, int target) const;
		void OpenConversation(Session& session, int target, const std::string& text) const;
		bool StoryExchange(Profile& profile, Session& session, const std::string& id, const std::string& step, std::string& error);
		bool CheckStory(const Profile& profile, const std::string& id, const std::string& step, int& target, std::string& error) const;
		std::map<std::string, LocalStory> m_local_stories;
		std::map<int, Resident> m_residents;
		std::map<int, GroundItem> m_ground_items;
		std::uint64_t m_next_ground = 1000000;
		std::vector<Enemy> m_enemies;
		Enemy m_warden;
		bool m_has_warden = false;
		std::map<int, Point> m_stations;
		bool StationExchange(Profile& profile, int target, std::string& message) const;
		bool CanFightWarden(const Profile& profile) const;
		static bool ValidPlayerName(const std::string& name);
		Reply HandleSocial(Session& session, const Json& packet, const std::string& type, std::uint64_t sequence);
		void TickSocial();
		void LeaveParty(std::uint64_t player);
		Json PartySnapshot(const Profile& profile) const;
		Json InviteSnapshot(const Profile& profile) const;
		bool RewardWarden(Enemy& enemy, Profile& hitter, int damage);
		struct SocialProfile
		{
			std::string token;
			std::uint64_t party = 0, offlineUntil = 0, refillAt = 0;
			int tokens = 3;
		};
		struct Party { std::vector<std::uint64_t> members; };
		struct PartyInvite { std::uint64_t from = 0, target = 0, party = 0, expires = 0; };
		std::map<std::uint64_t, SocialProfile> m_social_profiles;
		std::map<std::uint64_t, Party> m_parties;
		std::map<std::uint64_t, PartyInvite> m_party_invites;
		std::uint64_t m_next_party = 1, m_next_invite = 1, m_next_social_event = 1, m_world_chat_tick = 0;
		int m_world_chat_tokens = 4;
		const Profile* SocialPlayer(std::uint64_t player) const;
		PeerId SocialPeer(std::uint64_t player) const;
		Point m_spawn;
		Point m_guide;
		int m_guide_id = 101;
		std::uint64_t m_tick = 0;
		std::uint64_t m_next_id = 1000;
		std::uint64_t m_next_session_identity = 1;
	};
}
