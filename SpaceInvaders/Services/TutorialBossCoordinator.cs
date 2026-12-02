using System;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;

namespace SpaceInvaders.Services
{
    // Координатор фаз, перегрузки ядра и ЭМИ-удара тренировочного босса
    internal sealed class TutorialBossCoordinator
    {
        public TutorialBossEnemy GetActiveBoss(BattleWorld world)
        {
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (world.Enemies[i].IsAlive && world.Enemies[i] is TutorialBossEnemy boss)
                {
                    return boss;
                }
            }
            return null;
        }

        public void PlaceBossAtTarget(BattleWorld world, EnemyBehaviorState state)
        {
            var boss = GetActiveBoss(world);
            if (boss == null) return;

            boss.X = (GameConfig.VirtualWidth - boss.Width) * 0.5;
            boss.Y = boss.TargetY;
            boss.BehaviorState = state;
        }

        public void PrepareBossPhase3(TutorialBossEnemy boss)
        {
            if (boss == null) return;

            boss.Hp = BalanceService.Current.Config.Enemies.TutorialBoss.Phase3HpThreshold;
            boss.Phase = 3;
            boss.IsInvulnerable = true;
            boss.ChargeProgress = 0;
        }

        public void ApplyEmpState(
            BattleWorld world,
            Player player,
            TutorialBossEnemy boss,
            bool withBeam,
            TimingsBalance timings,
            EnemiesAndBossesBalance enemiesCfg)
        {
            player.Shield = 0;
            player.ShieldsFried = true;
            player.WeaponsFried = true;
            player.WeaponsEnabled = false;
            player.Hp = Math.Min(player.Hp, enemiesCfg.TutorialBoss.EmpRemainHpCap);

            if (withBeam && boss != null)
            {
                world.TriggerEmpBeam(boss.X + boss.Width * 0.5, boss.Y + boss.Height * 0.85, timings.BossEmpBeamSeconds);
                world.Feel.OnBossEmp();
                player.HullHitTimer = timings.BossEmpBeamSeconds;
            }
        }

        public bool CheckBossStageTransition(
            BattleWorld world,
            EnemiesAndBossesBalance enemiesCfg,
            Action onEnteredPhase2,
            out bool enteredPhase3)
        {
            enteredPhase3 = false;
            var boss = GetActiveBoss(world);
            if (boss == null) return false;

            var bossCfg = enemiesCfg.TutorialBoss;
            double hpRatio = boss.Hp / boss.MaxHp;

            if (boss.Phase == 1 && hpRatio <= bossCfg.Phase2HpRatio)
            {
                boss.Phase = 2;
                boss.HitFlashTimer = 0.25;
                boss.ShootTimer = bossCfg.Phase2ShootCooldown;
                boss.AttackPatternIndex = 0;
                world.Feel.OnBossPhaseTransition();
                world.AddExplosion(new Explosion(boss.X, boss.Y, boss.Width, boss.Height, 0.35));
                onEnteredPhase2?.Invoke();
            }

            if (boss.Hp <= bossCfg.Phase3HpThreshold)
            {
                boss.Hp = bossCfg.Phase3HpThreshold;
                boss.Phase = 3;
                boss.IsInvulnerable = true;
                boss.BehaviorState = EnemyBehaviorState.Overcharging;
                boss.ChargeProgress = 0;
                world.ClearEnemyBullets();
                enteredPhase3 = true;
                return true;
            }

            return false;
        }
    }
}
