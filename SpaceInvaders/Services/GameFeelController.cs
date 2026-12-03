using System;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;

namespace SpaceInvaders.Services
{
    // Визуальный game-feel слой боя: trauma-тряска, hit-stop с антиспамом, отдача и пулы искр/очков
    public sealed class GameFeelController
    {
        public const double MaxTrauma = 0.90;
        public const double TraumaDecayPerSecond = 2.5;
        public const float MaxShakeOffsetPx = 7.0f;
        public const double HitStopCooldownSeconds = 0.14;
        public const double ActiveHitStopTimeScale = 0.06;
        public const float RecoilDecayPerSecond = 28.0f;

        private float _shakeTime;
        private int _nextSparkIndex;
        private int _nextPopupIndex;

        public double Trauma { get; private set; }
        public float ShakeOffsetX { get; private set; }
        public float ShakeOffsetY { get; private set; }

        public double HitStopTimer { get; private set; }
        public double HitStopCooldown { get; private set; }
        public double TimeScale => HitStopTimer > 0 ? ActiveHitStopTimeScale : 1.0;

        public float PlayerRecoilY { get; private set; }

        public HitSpark[] HitSparks { get; } = new HitSpark[48];
        public FloatingScorePopup[] ScorePopups { get; } = new FloatingScorePopup[16];

        public void Reset()
        {
            Trauma = 0;
            ShakeOffsetX = 0f;
            ShakeOffsetY = 0f;
            HitStopTimer = 0;
            HitStopCooldown = 0;
            PlayerRecoilY = 0f;
            _shakeTime = 0f;
            _nextSparkIndex = 0;
            _nextPopupIndex = 0;
            Array.Clear(HitSparks, 0, HitSparks.Length);
            Array.Clear(ScorePopups, 0, ScorePopups.Length);
        }

        public void AddTrauma(double amount)
        {
            if (amount <= 0)
            {
                return;
            }

            Trauma = Math.Min(MaxTrauma, Trauma + amount);
        }

        public void TriggerHitStop(double duration)
        {
            if (duration <= 0)
            {
                return;
            }

            if (HitStopCooldown <= 0)
            {
                HitStopTimer = duration;
                HitStopCooldown = HitStopCooldownSeconds;
            }
            else if (HitStopTimer > 0 && duration > HitStopTimer)
            {
                HitStopTimer = duration;
            }
        }

        public void OnPlayerFire()
        {
            // Отдача корабля отключена: при высокой скорострельности корпус остаётся стабильным
            PlayerRecoilY = 0f;
        }

        public void OnEnemyHit(double x, double y, DeterministicRng rng)
        {
            AddTrauma(0.06);
            SpawnHitSparks(x, y, 4, 80, 230, 255, rng);
        }

        public void OnEnemyKilled(EnemyBase enemy, DeterministicRng rng)
        {
            if (enemy == null)
            {
                return;
            }

            double cx = enemy.X + enemy.Width * 0.5;
            double cy = enemy.Y + enemy.Height * 0.5;

            switch (enemy.Type)
            {
                case EnemyType.Scout:
                    AddTrauma(0.20);
                    TriggerHitStop(0.025);
                    SpawnHitSparks(cx, cy, 10, 255, 195, 75, rng);
                    break;

                case EnemyType.Diver:
                    AddTrauma(0.35);
                    TriggerHitStop(0.035);
                    SpawnHitSparks(cx, cy, 14, 255, 110, 85, rng);
                    break;

                default:
                    AddTrauma(0.25);
                    TriggerHitStop(0.025);
                    SpawnHitSparks(cx, cy, 10, 255, 175, 95, rng);
                    break;
            }

            if (enemy.Points > 0)
            {
                SpawnScorePopup(cx, cy, enemy.Points);
            }
        }

        public void OnPlayerDamaged(bool shieldBroken)
        {
            AddTrauma(shieldBroken ? 0.60 : 0.50);
            TriggerHitStop(0.045);
        }

        public void OnBossPhaseTransition()
        {
            AddTrauma(0.60);
            TriggerHitStop(0.045);
        }

        public void OnBossEmp()
        {
            AddTrauma(0.80);
            TriggerHitStop(0.045);
        }

        public void SpawnHitSparks(double x, double y, int count, byte r, byte g, byte b, DeterministicRng rng)
        {
            if (count <= 0)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                double angle = rng != null ? rng.NextDouble() * Math.PI * 2.0 : (i * Math.PI * 2.0 / count);
                double speed = rng != null ? 45.0 + rng.NextDouble() * 115.0 : 85.0;
                float life = rng != null ? 0.16f + (float)rng.NextDouble() * 0.14f : 0.22f;
                float size = rng != null ? 1.4f + (float)rng.NextDouble() * 1.4f : 2.0f;

                HitSparks[_nextSparkIndex] = new HitSpark
                {
                    X = (float)x,
                    Y = (float)y,
                    Vx = (float)(Math.Cos(angle) * speed),
                    Vy = (float)(Math.Sin(angle) * speed),
                    Life = life,
                    MaxLife = life,
                    Size = size,
                    R = r,
                    G = g,
                    B = b
                };
                _nextSparkIndex = (_nextSparkIndex + 1) % HitSparks.Length;
            }
        }

        public void SpawnScorePopup(double x, double y, int points)
        {
            if (points <= 0)
            {
                return;
            }

            ScorePopups[_nextPopupIndex] = new FloatingScorePopup
            {
                X = (float)x,
                Y = (float)y,
                Vy = -32f,
                Life = 0.62f,
                MaxLife = 0.62f,
                Points = points
            };
            _nextPopupIndex = (_nextPopupIndex + 1) % ScorePopups.Length;
        }

        // Обновление визуального feedback в реальном времени (не зависит от замедления hit-stop)
        public double StepRealTime(double realDt)
        {
            if (realDt <= 0)
            {
                return 0;
            }

            double simDt = realDt * TimeScale;
            float fdt = (float)realDt;

            if (HitStopTimer > 0)
            {
                HitStopTimer = Math.Max(0, HitStopTimer - realDt);
            }

            if (HitStopCooldown > 0)
            {
                HitStopCooldown = Math.Max(0, HitStopCooldown - realDt);
            }

            if (Trauma > 0)
            {
                Trauma = Math.Max(0, Trauma - TraumaDecayPerSecond * realDt);
            }

            if (Trauma <= 0)
            {
                ShakeOffsetX = 0f;
                ShakeOffsetY = 0f;
            }
            else
            {
                _shakeTime += fdt * 30f;
                float shake = (float)(Trauma * Trauma) * MaxShakeOffsetPx;
                ShakeOffsetX = shake * (float)Math.Sin(_shakeTime * 1.7f);
                ShakeOffsetY = shake * (float)Math.Sin(_shakeTime * 2.3f);
            }

            if (PlayerRecoilY > 0f)
            {
                PlayerRecoilY = Math.Max(0f, PlayerRecoilY - RecoilDecayPerSecond * fdt);
            }

            float sparkDrag = (float)Math.Exp(-realDt * 4.5);
            for (int i = 0; i < HitSparks.Length; i++)
            {
                if (HitSparks[i].Life > 0f)
                {
                    HitSparks[i].X += HitSparks[i].Vx * fdt;
                    HitSparks[i].Y += HitSparks[i].Vy * fdt;
                    HitSparks[i].Vx *= sparkDrag;
                    HitSparks[i].Vy *= sparkDrag;
                    HitSparks[i].Life = Math.Max(0f, HitSparks[i].Life - fdt);
                }
            }

            for (int i = 0; i < ScorePopups.Length; i++)
            {
                if (ScorePopups[i].Life > 0f)
                {
                    ScorePopups[i].Y += ScorePopups[i].Vy * fdt;
                    ScorePopups[i].Life = Math.Max(0f, ScorePopups[i].Life - fdt);
                }
            }

            return simDt;
        }
    }
}
