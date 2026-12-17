using System;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;

namespace SpaceInvaders.Services
{
    // Снимок внутренних полей сценария для маппинга GameDraft <-> TutorialDirector
    internal struct TutorialDraftState
    {
        public double StageTimer;
        public double QuietAfterDialogTimer;
        public double FlightDistance;
        public bool HasTouchedInFlightCheck;
        public bool FlightPromptShown;
        public bool SaidDiverWarning;
        public bool Wave1Reinforced;
        public bool Wave2Reinforced;
        public bool EmpHitApplied;
    }

    // Маппер состояния боя TutorialDirector в GameDraftPayload (v2) и обратно
    internal sealed class TutorialDraftMapper
    {
        public GameDraftPayload Export(TutorialDirector director, Player player, TutorialDraftState state)
        {
            if (director == null || player == null) return null;

            var payload = new GameDraftPayload
            {
                SchemaVersion = GameDraft.CurrentSchemaVersion,
                IsTutorial = director.IsTutorial,
                TutorialStage = (int)director.Stage,
                ArcadeWaveNumber = director.ArcadeDirector.WaveNumber,
                Score = director.World.Score,
                StageTimer = state.StageTimer,
                QuietAfterDialogTimer = state.QuietAfterDialogTimer,
                FlightDistance = state.FlightDistance,
                HasTouchedInFlightCheck = state.HasTouchedInFlightCheck,
                FlightPromptShown = state.FlightPromptShown,
                SaidDiverWarning = state.SaidDiverWarning,
                Wave1Reinforced = state.Wave1Reinforced,
                Wave2Reinforced = state.Wave2Reinforced,
                EmpHitApplied = state.EmpHitApplied,
                BossOverchargeProgress = director.BossOverchargeProgress,
                HyperjumpProgress = director.HyperjumpProgress,
                CurrentDialogKey = director.CurrentDialogKey,
                CurrentDialogMood = (int)director.CurrentDialogMood,
                DialogVisibleTimer = director.DialogVisibleTimer,
                HighlightHealthBar = director.HighlightHealthBar,
                HighlightShieldBar = director.HighlightShieldBar,
                HighlightPauseButton = director.HighlightPauseButton,
                RngSeed = director.World.Rng.Seed,
                RngState = director.World.Rng.State,
                HasRngState = true,
                LastFormation = (int)director.ArcadeDirector.LastFormation,
                WaveBannerTimer = director.ArcadeDirector.WaveBannerTimer,
                HasPendingEchelon = director.ArcadeDirector.HasPendingEchelon,
                InitialEchelonEnemyCount = director.ArcadeDirector.InitialEchelonEnemyCount,
                PendingSecondEchelonScouts = director.ArcadeDirector.PendingSecondEchelonScouts,
                PendingSecondEchelonDivers = director.ArcadeDirector.PendingSecondEchelonDivers,
                RemainingReinforcementWaves = director.ArcadeDirector.RemainingReinforcementWaves,
                NextReinforcementTriggerAliveCount = director.ArcadeDirector.NextReinforcementTriggerAliveCount,
                SquadSwayPhase = director.World.EnemyAi.SquadSwayPhase,
                SquadPatrolElapsed = director.World.EnemyAi.SquadPatrolElapsed,
                InitialWaveScoutCount = director.World.EnemyAi.InitialWaveScoutCount,
                WaveHasLeader = director.World.EnemyAi.WaveHasLeader,
                LeaderDisruptRemaining = director.World.EnemyAi.LeaderDisruptRemaining,
                WaveFireSequencePhase = director.World.EnemyAi.WaveFireSequencePhase,
                CurrentFormation = (int)director.World.EnemyAi.CurrentFormation,
                IsReforming = director.World.EnemyAi.IsReforming,
                ReformTimer = director.World.EnemyAi.ReformTimer,
                ReformTelegraphTimer = director.World.EnemyAi.ReformTelegraphTimer,
                ReformUsedCount = director.World.EnemyAi.ReformUsedCount,
                ReformTargetFormation = (int)director.World.EnemyAi.ReformTargetFormation,
                PendingReinforcementReform = director.World.EnemyAi.PendingReinforcementReform,
                LastReformCompletedElapsed = director.World.EnemyAi.LastReformCompletedElapsed,
                SwoopPauseRemaining = director.World.EnemyAi.SwoopPauseRemaining,
                LastSwoopKind = (int)director.World.EnemyAi.LastSwoopKind,
                NextSwoopPairId = director.World.EnemyAi.NextSwoopPairId,
                Player = new PlayerDraftDto
                {
                    X = player.X,
                    Y = player.Y,
                    Hp = player.Hp,
                    MaxHp = player.MaxHp,
                    Shield = player.Shield,
                    MaxShield = player.MaxShield,
                    TimeSinceLastHit = player.TimeSinceLastHit,
                    WeaponsEnabled = player.WeaponsEnabled,
                    WeaponsFried = player.WeaponsFried,
                    ShieldsFried = player.ShieldsFried
                },
                Expedition = director.Expedition.ExportDraftDto(),
                RunTokens = director.Wallet.Tokens,
                RunTokensEarned = director.Wallet.TotalEarned,
                RunTokensSpent = director.Wallet.TotalSpent,
                WaveDroppedAnyLoot = director.World.WaveDroppedAnyLoot,
                PelmeniProjectiles = new System.Collections.Generic.List<PelmeniProjectileDraftDto>()
            };

            for (int i = 0; i < director.World.Enemies.Count; i++)
            {
                var dto = GameDraftSerializer.ToDto(director.World.Enemies[i]);
                if (dto != null)
                {
                    payload.Enemies.Add(dto);
                }
            }

            for (int i = 0; i < director.World.Bullets.Count; i++)
            {
                var b = director.World.Bullets[i];
                if (!b.IsActive) continue;
                payload.Bullets.Add(new BulletDraftDto
                {
                    X = b.X,
                    Y = b.Y,
                    Width = b.Width,
                    Height = b.Height,
                    VelocityX = b.VelocityX,
                    VelocityY = b.VelocityY,
                    Damage = b.Damage,
                    Kind = (int)b.Kind,
                    IsFromPlayer = b.IsFromPlayer
                });
            }

            for (int i = 0; i < director.World.PelmeniProjectiles.Count; i++)
            {
                var p = director.World.PelmeniProjectiles[i];
                if (p == null || !p.IsActive) continue;
                payload.PelmeniProjectiles.Add(new PelmeniProjectileDraftDto
                {
                    Kind = (int)p.Kind,
                    X = p.X,
                    Y = p.Y,
                    Width = p.Width,
                    Height = p.Height,
                    VelocityX = p.VelocityX,
                    VelocityY = p.VelocityY,
                    Gravity = p.Gravity,
                    Damage = p.Damage,
                    Hp = p.Hp,
                    MaxHp = p.MaxHp,
                    Age = p.Age,
                    FlightSeconds = p.FlightSeconds,
                    LifetimeSeconds = p.LifetimeSeconds,
                    SplitCount = p.SplitCount
                });
            }

            return payload;
        }

        public TutorialDraftState Restore(TutorialDirector director, GameDraftPayload payload, Player player)
        {
            var world = director.World;
            world.Clear();
            world.RestoreScore(payload.Score);
            world.IsEndlessAiEnabled = !payload.IsTutorial;
            world.IsLootEnabled = !payload.IsTutorial;
            world.WaveDroppedAnyLoot = payload.WaveDroppedAnyLoot;
            director.Wallet.RestoreState(payload.RunTokens, payload.RunTokensEarned, payload.RunTokensSpent);

            if (payload.HasRngState)
            {
                world.RestoreRngState(payload.RngSeed, payload.RngState);
            }

            director.ArcadeDirector.RestoreState(
                payload.ArcadeWaveNumber,
                (WaveFormationType)payload.LastFormation,
                payload.WaveBannerTimer,
                payload.HasPendingEchelon,
                payload.InitialEchelonEnemyCount,
                payload.PendingSecondEchelonScouts,
                payload.PendingSecondEchelonDivers,
                payload.RemainingReinforcementWaves,
                payload.NextReinforcementTriggerAliveCount);
            world.EnemyAi.RestoreState(
                payload.SquadSwayPhase,
                payload.SquadPatrolElapsed,
                payload.InitialWaveScoutCount,
                payload.WaveHasLeader,
                payload.LeaderDisruptRemaining,
                payload.WaveFireSequencePhase,
                (WaveFormationType)payload.CurrentFormation,
                payload.IsReforming,
                payload.ReformTimer,
                payload.ReformTelegraphTimer,
                payload.ReformUsedCount,
                (WaveFormationType)payload.ReformTargetFormation,
                payload.PendingReinforcementReform,
                payload.SwoopPauseRemaining,
                (ScoutSwoopKind)payload.LastSwoopKind,
                payload.NextSwoopPairId,
                payload.LastReformCompletedElapsed);
            world.CurrentWaveNumber = director.ArcadeDirector.WaveNumber;

            var p = payload.Player;
            player.MaxHp = p.MaxHp > 0 ? p.MaxHp : player.MaxHp;
            player.Hp = Math.Max(1, Math.Min(player.MaxHp, p.Hp));
            player.MaxShield = p.MaxShield >= 0 ? p.MaxShield : player.MaxShield;
            player.Shield = Math.Max(0, Math.Min(player.MaxShield, p.Shield));
            player.IsAlive = true;
            player.TimeSinceLastHit = p.TimeSinceLastHit;
            player.InvulnTimer = 0;
            player.ShieldHitTimer = 0;
            player.HullHitTimer = 0;
            player.WeaponsEnabled = p.WeaponsEnabled;
            player.WeaponsFried = p.WeaponsFried;
            player.ShieldsFried = p.ShieldsFried;
            player.SetPosition(p.X, p.Y, 0, GameConfig.VirtualWidth, GameConfig.PlayerMinY, GameConfig.VirtualHeight > 0 ? GameConfig.VirtualHeight : 640);

            if (payload.Enemies != null)
            {
                for (int i = 0; i < payload.Enemies.Count; i++)
                {
                    var enemy = GameDraftSerializer.FromDto(payload.Enemies[i]);
                    if (enemy != null)
                    {
                        world.AddEnemy(enemy);
                    }
                }
            }

            if (payload.Bullets != null)
            {
                for (int i = 0; i < payload.Bullets.Count; i++)
                {
                    var b = payload.Bullets[i];
                    world.AddBullet(new Bullet(b.X, b.Y, b.Width, b.Height, b.VelocityY, b.IsFromPlayer, b.VelocityX, b.Damage, (BulletKind)b.Kind));
                }
            }

            if (payload.PelmeniProjectiles != null)
            {
                for (int i = 0; i < payload.PelmeniProjectiles.Count; i++)
                {
                    var pelmenDto = payload.PelmeniProjectiles[i];
                    if (pelmenDto == null) continue;
                    world.AddPelmeni(new PelmeniProjectile
                    {
                        Kind = (PelmeniProjectileKind)pelmenDto.Kind,
                        X = pelmenDto.X,
                        Y = pelmenDto.Y,
                        Width = pelmenDto.Width,
                        Height = pelmenDto.Height,
                        VelocityX = pelmenDto.VelocityX,
                        VelocityY = pelmenDto.VelocityY,
                        Gravity = pelmenDto.Gravity,
                        Damage = pelmenDto.Damage,
                        Hp = pelmenDto.Hp,
                        MaxHp = pelmenDto.MaxHp,
                        Age = pelmenDto.Age,
                        FlightSeconds = pelmenDto.FlightSeconds,
                        LifetimeSeconds = pelmenDto.LifetimeSeconds,
                        SplitCount = pelmenDto.SplitCount,
                        IsActive = true
                    });
                }
            }

            if (payload.Expedition != null && payload.Expedition.IsExpedition && !payload.IsTutorial)
            {
                director.Expedition.RestoreFromDraftDto(payload.Expedition, player, world);
            }
            else
            {
                director.Expedition.Disable();
            }

            return new TutorialDraftState
            {
                StageTimer = payload.StageTimer,
                QuietAfterDialogTimer = payload.QuietAfterDialogTimer,
                FlightDistance = payload.FlightDistance,
                HasTouchedInFlightCheck = payload.HasTouchedInFlightCheck,
                FlightPromptShown = payload.FlightPromptShown,
                SaidDiverWarning = payload.SaidDiverWarning,
                Wave1Reinforced = payload.Wave1Reinforced,
                Wave2Reinforced = payload.Wave2Reinforced,
                EmpHitApplied = payload.EmpHitApplied
            };
        }
    }
}
