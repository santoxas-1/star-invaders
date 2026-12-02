using System;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;

namespace SpaceInvaders.Services
{
    // Настройка чекпоинтов обучения при переходе из меню разработчика
    internal sealed class TutorialCheckpointSeeder
    {
        public void Apply(
            TutorialDirector director,
            DebugMoment moment,
            Player player,
            TutorialWaveSpawner spawner,
            TutorialBossCoordinator bossCoordinator,
            TimingsBalance timings,
            EnemiesAndBossesBalance enemiesCfg)
        {
            if (director == null || player == null) return;

            director.Reset(player, true);
            double dialogHold = timings.DialogHoldSeconds;

            switch (moment)
            {
                case DebugMoment.TutorialFlightStart:
                    director.SetStage(TutorialStage.FlightCheck);
                    break;

                case DebugMoment.TutorialFlightMoved:
                    director.SetStage(TutorialStage.AsteroidWarningPause);
                    director.TriggerDialog("Tut_Step1_Moved", SlideMood.Launch, dialogHold);
                    break;

                case DebugMoment.TutorialHudHealth:
                    director.SetStage(TutorialStage.HudExplainHealth);
                    director.SetHudHighlights(true, false, false);
                    director.TriggerDialog("Tut_Step1_ExplainHealth", SlideMood.Prototype, 2.5);
                    break;

                case DebugMoment.TutorialHudShield:
                    director.SetStage(TutorialStage.HudExplainShield);
                    director.SetHudHighlights(false, true, false);
                    director.TriggerDialog("Tut_Step1_ExplainShield", SlideMood.Prototype, 2.5);
                    break;

                case DebugMoment.TutorialHudSettings:
                    director.SetStage(TutorialStage.HudExplainSettings);
                    director.SetHudHighlights(false, false, true);
                    director.TriggerDialog("Tut_Step1_ExplainSettings", SlideMood.Prototype, 2.5);
                    break;

                case DebugMoment.TutorialAsteroids:
                    director.SetStage(TutorialStage.AsteroidTest);
                    player.WeaponsEnabled = true;
                    spawner.SpawnInitialAsteroids(director.World, enemiesCfg);
                    break;

                case DebugMoment.TutorialRockBroken:
                    director.SetStage(TutorialStage.RockBrokenPause);
                    player.WeaponsEnabled = true;
                    director.TriggerDialog("Tut_Step1_RockBroken", SlideMood.Prototype, 3.5);
                    break;

                case DebugMoment.TutorialWave1:
                    director.SetStage(TutorialStage.Wave1Scouts);
                    player.WeaponsEnabled = true;
                    spawner.SpawnWave1Scouts(director.World, enemiesCfg);
                    director.TriggerDialog("Tut_Step2_Spawn", SlideMood.Alert, dialogHold);
                    break;

                case DebugMoment.TutorialWave1Cleared:
                    director.SetStage(TutorialStage.Wave1ClearedPause);
                    player.WeaponsEnabled = true;
                    break;

                case DebugMoment.TutorialWave2:
                    director.SetStage(TutorialStage.Wave2Divers);
                    player.WeaponsEnabled = true;
                    spawner.SpawnWave2Divers(director.World, enemiesCfg);
                    director.TriggerDialog("Tut_Step2_Wave2", SlideMood.Irritated, dialogHold);
                    break;

                case DebugMoment.TutorialWave2Cleared:
                    director.SetStage(TutorialStage.Wave2ClearedPause);
                    player.WeaponsEnabled = true;
                    director.TriggerDialog("Tut_Step2_Cleared", SlideMood.Launch, 4.5);
                    break;

                case DebugMoment.TutorialBoss:
                    director.SetStage(TutorialStage.BossFight);
                    player.WeaponsEnabled = true;
                    spawner.SpawnTutorialBoss(director.World, enemiesCfg);
                    bossCoordinator.PlaceBossAtTarget(director.World, EnemyBehaviorState.Patrol);
                    director.TriggerDialog("Tut_Step3_BossSpawn", SlideMood.Alert, dialogHold);
                    break;

                case DebugMoment.TutorialBossPhase2:
                    director.SetStage(TutorialStage.BossFight);
                    player.WeaponsEnabled = true;
                    spawner.SpawnTutorialBoss(director.World, enemiesCfg);
                    bossCoordinator.PlaceBossAtTarget(director.World, EnemyBehaviorState.Patrol);
                    var boss2 = bossCoordinator.GetActiveBoss(director.World);
                    if (boss2 != null)
                    {
                        var bossCfg = enemiesCfg.TutorialBoss;
                        boss2.Hp = Math.Round(bossCfg.Hp * bossCfg.Phase2HpRatio);
                        boss2.Phase = 2;
                        boss2.ShootTimer = bossCfg.Phase2ShootCooldown;
                    }
                    director.TriggerDialog("Tut_Step3_BossPhase2", SlideMood.Alert, dialogHold);
                    break;

                case DebugMoment.TutorialBossCore:
                    director.SetStage(TutorialStage.BossOvercharge);
                    player.WeaponsEnabled = true;
                    spawner.SpawnTutorialBoss(director.World, enemiesCfg);
                    bossCoordinator.PlaceBossAtTarget(director.World, EnemyBehaviorState.Overcharging);
                    bossCoordinator.PrepareBossPhase3(bossCoordinator.GetActiveBoss(director.World));
                    director.SetBossSequenceProgress(false, 0, 0);
                    director.World.ClearEnemyBullets();
                    director.TriggerDialog("Tut_Step3_BossCoreCharge", SlideMood.Alert, 4.0);
                    break;

                case DebugMoment.TutorialEmpHit:
                    director.SetStage(TutorialStage.BossOvercharge);
                    spawner.SpawnTutorialBoss(director.World, enemiesCfg);
                    bossCoordinator.PlaceBossAtTarget(director.World, EnemyBehaviorState.Overcharging);
                    var bossEmp = bossCoordinator.GetActiveBoss(director.World);
                    bossCoordinator.PrepareBossPhase3(bossEmp);
                    director.SetBossSequenceProgress(true, 0, 0);
                    director.World.ClearEnemyBullets();
                    bossCoordinator.ApplyEmpState(director.World, player, bossEmp, true, timings, enemiesCfg);
                    director.TriggerDialog("Tut_Step3_BossEmpHit", SlideMood.Alert, 2.0);
                    break;

                case DebugMoment.TutorialHyperjump:
                    director.SetStage(TutorialStage.Hyperjump);
                    spawner.SpawnTutorialBoss(director.World, enemiesCfg);
                    bossCoordinator.PlaceBossAtTarget(director.World, EnemyBehaviorState.Overcharging);
                    var bossHyper = bossCoordinator.GetActiveBoss(director.World);
                    bossCoordinator.PrepareBossPhase3(bossHyper);
                    director.SetBossSequenceProgress(true, 0, 0);
                    bossCoordinator.ApplyEmpState(director.World, player, bossHyper, false, timings, enemiesCfg);
                    director.TriggerDialog("Tut_Step3_Hyperjump", SlideMood.Alert, 3.0);
                    break;

                case DebugMoment.TutorialCompleted:
                    director.SetStage(TutorialStage.Completed);
                    break;
            }
        }
    }
}
