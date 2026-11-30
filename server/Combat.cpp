#include "World.hpp"

#include <algorithm>
#include <cmath>
#include <limits>
#include <stdexcept>

namespace willowmere
{
	namespace
	{
		constexpr double kMeleeReach = 1.6;
		constexpr double kSlamRadius = 1.8;
		constexpr std::uint64_t kPlayerCycle = 32, kPlayerWindup = 9;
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

	void World::TickPlayerMelee(Profile& profile, Session& session)
	{
		auto& enemy = m_has_warden && session.target == m_warden.id ? m_warden : m_enemy;
		const bool warden = enemy.id == 202;
		auto& cycle = session.melee;
		if (enemy.id != session.target || enemy.hp <= 0) { Stop(session); return; }
		if (warden && !CanFightWarden(profile)) { session.message = "Equip a copper sword or an unlocked stronger sword to fight the Warden."; Stop(session); return; }
		const auto equipped = profile.equipment.find("weapon");
		const std::string weapon = equipped == profile.equipment.end() ? "" : equipped->second;
		if (!weapon.empty() && SkillLevel(profile.skillXp.at("combat")) < m_items.at(weapon).requiredCombatLevel)
		{
			session.message = "Your Combat level is too low to wield that weapon."; Stop(session); return;
		}
		if (cycle.phase == MeleeCycle::Phase::Windup)
		{
			if (cycle.target != static_cast<std::uint64_t>(session.target) || cycle.weapon != weapon) { Stop(session); return; }
			if (m_tick < cycle.impactTick) { return; }
			cycle.phase = MeleeCycle::Phase::Recovery;
			if (Distance(profile.position, enemy.position) > kMeleeReach) { cycle.outcome = "miss"; return; }
			const int damage = (weapon.empty() ? 2 : m_items.at(weapon).attackDamage) + std::min(9, SkillLevel(profile.skillXp.at("combat")) / 2);
			const int actualDamage = std::min(enemy.hp, damage);
			if (enemy.hp <= damage && !(warden ? RewardWarden(enemy, profile, actualDamage) : RewardCoins(profile, 2)))
			{
				cycle.outcome = "miss"; session.message = "Claim pending rewards before finishing this encounter."; Stop(session); return;
			}
			if (warden && enemy.hp > damage)
			{
				auto& contribution = enemy.contributions[profile.id]; contribution.damage += actualDamage; contribution.tick = m_tick;
			}
			enemy.hp -= actualDamage;
			RecordHit(enemy.hit, actualDamage);
			cycle.outcome = "hit"; cycle.damage = actualDamage;
			if (enemy.hp == 0)
			{
				CancelMelee(enemy.melee);
				enemy.slamPhase = Enemy::SlamPhase::Idle; enemy.regularStrikes = 0;
				if (!warden) { GrantExperience(profile, 30); GrantSkillExperience(profile, "combat", 30); }
				enemy.contributions.clear(); enemy.readyAt = m_tick + enemy.respawnTicks;
				if (!warden) { session.message = "The meadow slime dissolves. You earned two coins and 30 XP."; }
				Stop(session);
			}
			return;
		}
		if (cycle.phase == MeleeCycle::Phase::Recovery)
		{
			if (m_tick < cycle.recoveryEndTick) { return; }
			cycle.phase = MeleeCycle::Phase::Idle;
		}
		if (m_tick < profile.nextAction || Distance(profile.position, enemy.position) > kMeleeReach) { return; }
		StartMelee(cycle, session.target, kPlayerWindup, kPlayerCycle);
		cycle.weapon = weapon;
		cycle.style = weapon.empty() ? "unarmed" : m_items.at(weapon).tool == "axe" ? "axe" : m_items.at(weapon).tool == "pickaxe" ? "pickaxe" : "sword";
		// Reserve the whole cycle immediately. Cancel/reconnect/save cannot skip recovery.
		profile.nextAction = cycle.recoveryEndTick;
	}

	int World::DamagePlayer(Profile& profile, Session& session, int baseDamage)
	{
		int defense = 0;
		for (const auto& [slot, item] : profile.equipment) { defense += m_items.at(item).defense; }
		const int damage = std::min(profile.hp, std::max(1, baseDamage - defense));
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
			cycle.damage = DamagePlayer(profile, session, enemy.id == 202 ? 12 : 8);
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
			StartMelee(cycle, profile.id, enemy.id == 202 ? 9 : 6, kRate);
			cycle.peer = peer; cycle.sessionIdentity = session.identity;
			enemy.nextAttack = cycle.recoveryEndTick;
			return;
		}
	}
}
