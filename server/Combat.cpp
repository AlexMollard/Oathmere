#include "World.hpp"

#include <algorithm>
#include <cmath>
#include <limits>
#include <stdexcept>
#include <utility>

namespace willowmere
{
	namespace
	{
		constexpr double kMeleeReach = 1.6, kBowReach = 7, kLeash = 12, kEnemyStep = 2.2 / World::kRate;
		constexpr double kSlamRadius = 1.8;
		constexpr int kMaximumBlock = 75;
		constexpr int kPlayerCycle = 32, kPlayerWindup = 9;
		constexpr std::uint64_t kSlamWindup = World::kRate * 6 / 5;
		double Distance(Point a, Point b) { return std::hypot(a.x - b.x, a.z - b.z); }
	}

	void World::StartMelee(MeleeCycle& cycle, std::uint64_t target, std::uint64_t windup, std::uint64_t duration)
	{
		cycle = {};
		cycle.phase = MeleeCycle::Phase::Windup;
		cycle.target = target;
		cycle.startTick = m_tick;
		cycle.impactTick = m_tick + windup;
		cycle.recoveryEndTick = m_tick + duration;
	}

	void World::CancelMelee(MeleeCycle& cycle)
	{
		if (cycle.phase == MeleeCycle::Phase::Windup) { cycle.outcome = "cancelled"; cycle.damage = 0; }
		cycle.phase = MeleeCycle::Phase::Idle;
	}

	Json World::MeleeSnapshot(const MeleeCycle& cycle)
	{
		const char* phase = cycle.phase == MeleeCycle::Phase::Windup ? "windup" : cycle.phase == MeleeCycle::Phase::Recovery ? "recovery" : "idle";
		return {{"phase", phase}, {"target", cycle.target}, {"sequence", cycle.startTick}, {"startTick", cycle.startTick},
			{"impactTick", cycle.impactTick}, {"recoveryEndTick", cycle.recoveryEndTick}, {"outcome", cycle.outcome}, {"damage", cycle.damage}, {"style", cycle.style}};
	}

	bool World::WieldsBow(const Profile& profile) const
	{
		const auto weapon = profile.equipment.find("weapon");
		return weapon != profile.equipment.end() && m_items.at(weapon->second).style == "bow";
	}

	// The strongest carried arrow the bow can draw.
	std::string World::BestArrow(const Profile& profile) const
	{
		const int tier = m_items.at(profile.equipment.at("weapon")).tier;
		std::string best;
		for (const auto& [id, count] : profile.inventory)
		{
			const auto& item = m_items.at(id);
			if (count > 0 && item.ammo && item.tier <= tier && (best.empty() || item.tier > m_items.at(best).tier)) { best = id; }
		}
		return best;
	}

	bool World::InAttackReach(const Profile& profile, const Enemy& enemy) const
	{
		const double distance = Distance(profile.position, enemy.position);
		return distance <= kMeleeReach || (distance <= kBowReach && WieldsBow(profile) && IsSegmentClear(profile.position, enemy.position));
	}

	void World::TickPlayerMelee(Profile& profile, Session& session)
	{
		auto* found = FindEnemy(session.target);
		if (!found || found->hp <= 0) { Stop(session); return; }
		auto& enemy = *found;
		const bool warden = &enemy == &m_warden;
		auto& cycle = session.melee;
		if (warden && !CanFightWarden(profile)) { session.message = "Arrows sink into the mire. Equip a copper blade or a stronger one to fight the Warden."; Stop(session); return; }
		const auto equipped = profile.equipment.find("weapon");
		const std::string weapon = equipped == profile.equipment.end() ? "" : equipped->second;
		if (!weapon.empty() && SkillLevel(profile.skillXp.at("combat")) < m_items.at(weapon).requiredCombatLevel)
		{
			session.message = "Your Combat level is too low to wield that weapon."; Stop(session); return;
		}
		const bool bow = WieldsBow(profile);
		const std::string arrow = bow ? BestArrow(profile) : "";
		if (bow && arrow.empty()) { session.message = "You have no arrows this bow can draw."; Stop(session); return; }
		const int swing = weapon.empty() ? kPlayerCycle : m_items.at(weapon).attackTicks;
		if (cycle.phase == MeleeCycle::Phase::Windup)
		{
			if (cycle.target != static_cast<std::uint64_t>(session.target) || cycle.weapon != weapon) { Stop(session); return; }
			if (m_tick < cycle.impactTick) { return; }
			cycle.phase = MeleeCycle::Phase::Recovery;
			if (Distance(profile.position, enemy.position) > (bow ? kBowReach + kMeleeReach : kMeleeReach)) { cycle.outcome = "miss"; return; }
			// Level and worn gear add per second of swinging, so slow and quick weapons gain the same.
			int bonus = SkillLevel(profile.skillXp.at("combat")) / 2;
			for (const auto& [slot, item] : profile.equipment) { if (slot != "weapon") { bonus += m_items.at(item).attackDamage; } }
			const int damage = (weapon.empty() ? 2 : m_items.at(weapon).attackDamage) + (bow ? m_items.at(arrow).attackDamage : 0) + (bonus * swing + kPlayerCycle / 2) / kPlayerCycle;
			const int actualDamage = std::min(enemy.hp, damage);
			if (enemy.hp <= damage && !(warden ? RewardWarden(enemy, profile, actualDamage) : RewardCoins(profile, enemy.coins)))
			{
				cycle.outcome = "miss"; session.message = "Claim pending rewards before finishing this encounter."; Stop(session); return;
			}
			if (warden && enemy.hp > damage)
			{
				auto& contribution = enemy.contributions[profile.id]; contribution.damage += actualDamage; contribution.tick = m_tick;
			}
			enemy.hp -= actualDamage;
			if (bow) { --profile.inventory[arrow]; RemoveBagItems(profile, arrow, 1); }
			RecordHit(enemy.hit, actualDamage);
			cycle.outcome = "hit"; cycle.damage = actualDamage;
			if (enemy.hp == 0)
			{
				CancelMelee(enemy.melee);
				enemy.slamPhase = Enemy::SlamPhase::Idle; enemy.regularStrikes = 0;
				if (!warden) { GrantExperience(profile, enemy.xp); GrantSkillExperience(profile, "combat", enemy.xp); }
				enemy.contributions.clear(); enemy.readyAt = m_tick + enemy.respawnTicks;
				if (!warden) { session.message = enemy.name + " defeated: " + (enemy.coins ? std::to_string(enemy.coins) + " coins, " : "") + std::to_string(enemy.xp) + " XP" + GrantDrops(enemy, profile) + "."; }
				Stop(session);
			}
			return;
		}
		if (cycle.phase == MeleeCycle::Phase::Recovery)
		{
			if (m_tick < cycle.recoveryEndTick) { return; }
			cycle.phase = MeleeCycle::Phase::Idle;
		}
		if (!InAttackReach(profile, enemy))
		{
			// The enemy has moved since the path was planned.
			if (m_tick < session.residentRepathAt) { return; }
			session.residentRepathAt = m_tick + kRate / 2;
			auto path = FindPath(profile.position, enemy.position, kMeleeReach);
			if (path.empty()) { Stop(session); } else { session.path = std::move(path); session.waypoint = 0; }
			return;
		}
		if (m_tick < profile.nextAction) { return; }
		StartMelee(cycle, session.target, bow ? swing / 2 : swing * kPlayerWindup / kPlayerCycle, swing);
		cycle.weapon = weapon;
		cycle.style = weapon.empty() ? "unarmed" : m_items.at(weapon).style;
		// Reserve the whole cycle immediately. Cancel/reconnect/save cannot skip recovery.
		profile.nextAction = cycle.recoveryEndTick;
	}

	World::Enemy* World::FindEnemy(int id) { return const_cast<Enemy*>(std::as_const(*this).FindEnemy(id)); }
	const World::Enemy* World::FindEnemy(int id) const
	{
		if (m_has_warden && id == m_warden.id) { return &m_warden; }
		const auto found = std::find_if(m_enemies.begin(), m_enemies.end(), [id](const Enemy& enemy) { return enemy.id == id; });
		return found == m_enemies.end() ? nullptr : &*found;
	}

	World::Enemy World::ReadEnemy(const Json& value) const
	{
		auto number = [&](const char* field, std::int64_t minimum, std::int64_t maximum)
		{
			const auto& entry = value.at(field);
			if (!entry.is_number_integer() || entry.get<std::int64_t>() < minimum || entry.get<std::int64_t>() > maximum) { throw std::runtime_error(std::string("Invalid enemy ") + field); }
			return entry.get<int>();
		};
		Enemy enemy;
		enemy.id = number("id", 1, 1000000); enemy.name = value.at("name").get<std::string>();
		enemy.position = {value.at("x").get<double>(), value.at("z").get<double>()};
		enemy.home = enemy.position;
		enemy.hp = enemy.maxHp = number("hp", 1, 1000);
		enemy.respawnTicks = static_cast<std::uint64_t>(number("respawnSeconds", 1, 3600)) * kRate;
		enemy.damage = number("damage", 1, 100); enemy.coins = number("coins", 0, 10000); enemy.xp = number("xp", 0, 10000);
		enemy.windupTicks = number("windupTicks", 1, 100); enemy.attackTicks = number("attackTicks", 2, 200);
		if (enemy.name.empty() || enemy.name.size() > 64 || enemy.windupTicks >= enemy.attackTicks || !IsWalkable(enemy.position)) { throw std::runtime_error("Invalid enemy definition: " + enemy.name + " " + std::to_string(enemy.id)); }
		for (const auto& entry : value.value("drops", Json::array()))
		{
			Enemy::Drop drop{entry.at("item").get<std::string>(), entry.at("count").get<int>(), entry.at("percent").get<int>()};
			if (!m_items.contains(drop.item) || drop.count < 1 || drop.count > 100 || drop.percent < 1 || drop.percent > 100) { throw std::runtime_error("Invalid enemy drop"); }
			enemy.drops.push_back(std::move(drop));
		}
		return enemy;
	}

	std::string World::GrantDrops(const Enemy& enemy, Profile& profile)
	{
		std::string text;
		for (std::size_t index = 0; index < enemy.drops.size(); ++index)
		{
			// Mixing the tick keeps rolls varied while a replayed world stays reproducible.
			std::uint64_t roll = (m_tick * 64 + index) * 0x9e3779b97f4a7c15ull + static_cast<std::uint64_t>(enemy.id);
			roll = (roll ^ (roll >> 30)) * 0xbf58476d1ce4e5b9ull; roll = (roll ^ (roll >> 27)) * 0x94d049bb133111ebull; roll ^= roll >> 31;
			const auto& drop = enemy.drops[index];
			if (static_cast<int>(roll % 100) >= drop.percent) { continue; }
			const auto label = (drop.count > 1 ? std::to_string(drop.count) + " " : "") + m_items.at(drop.item).name;
			if (CanAdd(profile, drop.item, drop.count)) { profile.inventory[drop.item] += drop.count; ReconcileBag(profile); text += ", " + label; }
			else if (PlaceOnGround(drop.item, drop.count, enemy.position))
			{
				text += ", " + label + " left on the ground";
			}
			else { text += ". Backpack full: " + label + " lost"; }
		}
		return text;
	}

	int World::DamagePlayer(Profile& profile, Session& session, int baseDamage)
	{
		int block = 0;
		for (const auto& [slot, item] : profile.equipment) { block += m_items.at(item).block; }
		const int damage = std::min(profile.hp, std::max(1, (baseDamage * (100 - std::min(kMaximumBlock, block)) + 50) / 100));
		profile.hp -= damage;
		RecordHit(profile.hit, damage);
		if (profile.hp <= 0)
		{
			profile.lastDeathTick = m_tick;
			profile.hp = 100; profile.position = m_spawn;
			session.message = "You wake in the village. Your belongings and progress are safe. Eat bread and retry the fight.";
			Stop(session);
		}
		return damage;
	}

	void World::RecordHit(HitEvent& hit, int damage)
	{
		if (damage <= 0) { return; }
		if (hit.tick != m_tick) { hit = {m_tick, 0}; }
		if (damage > std::numeric_limits<int>::max() - hit.damage) { throw std::runtime_error("Combat hit event exceeds bounded damage"); }
		hit.damage += damage;
	}

	void World::TickEnemyCombat(Enemy& enemy)
	{
		if (enemy.hp <= 0) { CancelMelee(enemy.melee); return; }
		if (enemy.slamPhase == Enemy::SlamPhase::Windup)
		{
			if (m_tick < enemy.slamImpact) { return; }
			enemy.slamPhase = Enemy::SlamPhase::Recovery; enemy.nextAttack = enemy.slamRecoveryEnd;
			for (auto& [peer, session] : m_sessions)
			{
				auto& profile = m_profiles.at(session.token);
				const double dx = profile.position.x - enemy.slamPosition.x, dz = profile.position.z - enemy.slamPosition.z;
				if (dx * dx + dz * dz <= kSlamRadius * kSlamRadius)
				{
					session.message = "The Mire Warden's slam hits you. Move out of the marked ground before impact.";
					DamagePlayer(profile, session, 18);
				}
			}
			return;
		}
		if (enemy.slamPhase == Enemy::SlamPhase::Recovery)
		{
			if (m_tick < enemy.slamRecoveryEnd) { return; }
			enemy.slamPhase = Enemy::SlamPhase::Idle;
		}
		auto& cycle = enemy.melee;
		if (cycle.phase == MeleeCycle::Phase::Windup)
		{
			const auto victim = m_sessions.find(cycle.peer);
			if (victim == m_sessions.end() || victim->second.identity != cycle.sessionIdentity)
			{
				CancelMelee(cycle); return;
			}
			auto& session = victim->second;
			auto& profile = m_profiles.at(session.token);
			if (profile.id != cycle.target || profile.lastDeathTick >= cycle.startTick)
			{
				CancelMelee(cycle); return;
			}
			if (m_tick < cycle.impactTick) { return; }
			cycle.phase = MeleeCycle::Phase::Recovery;
			if (Distance(profile.position, enemy.position) > kMeleeReach) { cycle.outcome = "miss"; return; }
			cycle.damage = DamagePlayer(profile, session, enemy.damage);
			cycle.outcome = "hit"; enemy.lastStrikeTick = m_tick;
			if (enemy.id == 202) { ++enemy.regularStrikes; }
			return;
		}
		if (cycle.phase == MeleeCycle::Phase::Recovery)
		{
			if (m_tick < cycle.recoveryEndTick) { return; }
			cycle.phase = MeleeCycle::Phase::Idle;
		}
		if (m_tick < enemy.nextAttack) { return; }
		for (auto& [peer, session] : m_sessions)
		{
			auto& profile = m_profiles.at(session.token);
			if (session.action != "attack" || session.target != enemy.id || Distance(profile.position, enemy.position) > kMeleeReach) { continue; }
			if (enemy.id == 202 && enemy.regularStrikes >= 2)
			{
				enemy.regularStrikes = 0; ++enemy.slamSequence;
				enemy.slamPhase = Enemy::SlamPhase::Windup; enemy.slamPosition = profile.position;
				enemy.slamStart = m_tick; enemy.slamImpact = m_tick + kSlamWindup;
				enemy.slamRecoveryEnd = enemy.slamImpact + kRate; enemy.nextAttack = enemy.slamRecoveryEnd;
				session.message = "The Mire Warden raises its arms. Move out of the marked ground!";
				return;
			}
			StartMelee(cycle, profile.id, enemy.windupTicks, enemy.attackTicks);
			cycle.peer = peer; cycle.sessionIdentity = session.identity;
			enemy.nextAttack = cycle.recoveryEndTick;
			return;
		}
		if (&enemy == &m_warden) { return; }
		// Out of reach of everyone hunting it: close in on the nearest, or walk back once they leave.
		Point goal = enemy.home; double nearest = kLeash, stop = 0;
		for (const auto& [peer, session] : m_sessions)
		{
			const auto& profile = m_profiles.at(session.token);
			const double distance = Distance(profile.position, enemy.position);
			if (session.action == "attack" && session.target == enemy.id && session.melee.phase != MeleeCycle::Phase::Idle
				&& distance < nearest && Distance(profile.position, enemy.home) <= kLeash) { nearest = distance; goal = profile.position; stop = kMeleeReach * .8; }
		}
		const double distance = Distance(goal, enemy.position), step = std::min(kEnemyStep, distance - stop);
		if (step <= 1e-6) { return; }
		const Point next{enemy.position.x + (goal.x - enemy.position.x) / distance * step, enemy.position.z + (goal.z - enemy.position.z) / distance * step};
		if (IsSegmentClear(enemy.position, next)) { enemy.position = next; }
		else if (stop == 0) { enemy.position = enemy.home; }
	}
}
