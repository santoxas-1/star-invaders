using System;
using System.Collections.Generic;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;

namespace SpaceInvaders.Services
{
    // Общее боевое ядро для обучения, бесконечного режима и будущей кампании:
    // враги, пули, AABB-коллизии, взрывы, очки, тактический ИИ и game-feel
    public class BattleWorld
    {
        public DeterministicRng Rng { get; } = new DeterministicRng(DeterministicRng.CreateDefaultSeed());
        public GameFeelController Feel { get; } = new GameFeelController();
        public EnemyAiCoordinator EnemyAi { get; } = new EnemyAiCoordinator();

        public List<EnemyBase> Enemies { get; } = new List<EnemyBase>();
        public List<Bullet> Bullets { get; } = new List<Bullet>();
        public List<Explosion> Explosions { get; } = new List<Explosion>();

        public int Score { get; private set; }
        public bool IsEndlessAiEnabled { get; set; }
        public int CurrentWaveNumber { get; set; }
        public double PlayerVx { get; private set; }
        public double PlayerVy { get; private set; }

        // Модификаторы текущего сектора и усилений забега
        public double PlayerDamageMultiplier { get; set; } = 1.0;
        public double PlayerFireRateMultiplier { get; set; } = 1.0;
        public double ScoreMultiplier { get; set; } = 1.0;
        public double EnemyCadenceMultiplier { get; set; } = 1.0;

        public void RestoreScore(int score)
        {
            Score = score > 0 ? score : 0;
        }

        public void AddBonusScore(int bonus)
        {
            if (bonus > 0)
            {
                Score += bonus;
            }
        }

        public void SetSeed(ulong seed)
        {
            Rng.Reset(seed);
        }

        public void RestoreRngState(ulong seed, ulong state)
        {
            Rng.RestoreState(seed, state);
        }

        public double MuzzleFlashTimer { get; private set; }
        public double ScreenShakeTimer => Feel.Trauma / GameFeelController.TraumaDecayPerSecond;
        public double EmpBeamTimer { get; private set; }
        public double EmpBeamX { get; private set; }
        public double EmpBeamTopY { get; private set; }

        private double _playerFireTimer;
        private double _prevPlayerX;
        private double _prevPlayerY;
        private bool _hasPrevPlayerPos;

        public event Action OnPlayerDestroyed;
        public event Action OnDiverTelegraphing;
        public event Action OnPlayerHullDamaged;

        public void Clear()
        {
            Enemies.Clear();
            Bullets.Clear();
            Explosions.Clear();
            Feel.Reset();
            EnemyAi.Reset();
            Score = 0;
            MuzzleFlashTimer = 0;
            EmpBeamTimer = 0;
            _playerFireTimer = 0;
            _prevPlayerX = 0;
            _prevPlayerY = 0;
            _hasPrevPlayerPos = false;
            PlayerVx = 0;
            PlayerVy = 0;
            PlayerDamageMultiplier = 1.0;
            PlayerFireRateMultiplier = 1.0;
            ScoreMultiplier = 1.0;
            EnemyCadenceMultiplier = 1.0;
        }

        public void AddEnemy(EnemyBase enemy)
        {
            if (enemy != null)
            {
                Enemies.Add(enemy);
            }
        }

        public void AddBullet(Bullet bullet)
        {
            if (bullet != null)
            {
                Bullets.Add(bullet);
            }
        }

        public void AddExplosion(Explosion explosion)
        {
            if (explosion != null)
            {
                Explosions.Add(explosion);
            }
        }

        public void TriggerShake(double duration)
        {
            if (duration > 0)
            {
                Feel.AddTrauma(Math.Min(0.85, duration * GameFeelController.TraumaDecayPerSecond));
            }
        }

        public void TriggerEmpBeam(double x, double topY, double duration = 0.75)
        {
            EmpBeamX = x;
            EmpBeamTopY = topY;
            EmpBeamTimer = duration;
        }

        public void ClearEnemyBullets()
        {
            for (int i = 0; i < Bullets.Count; i++)
            {
                if (!Bullets[i].IsFromPlayer)
                {
                    Bullets[i].IsActive = false;
                }
            }
        }

        public void NotifyDiverTelegraphing()
        {
            OnDiverTelegraphing?.Invoke();
        }

        public double StepRealTime(double realDt)
        {
            return Feel.StepRealTime(realDt);
        }

        public void StepTimers(double dt)
        {
            if (MuzzleFlashTimer > 0) MuzzleFlashTimer = Math.Max(0, MuzzleFlashTimer - dt);
            if (EmpBeamTimer > 0) EmpBeamTimer = Math.Max(0, EmpBeamTimer - dt);
        }

        // Автострельба при удержании пальца: 2 минигана у «Авангарда» или 1 бластер у «Стрижа-1»
        public void UpdatePlayerShooting(double dt, Player player, bool isTouching, bool isPrototypeShip)
        {
            if (_playerFireTimer > 0)
            {
                _playerFireTimer = Math.Max(0, _playerFireTimer - dt);
            }

            if (player == null || !player.IsAlive || !player.WeaponsEnabled || player.WeaponsFried || !isTouching)
            {
                return;
            }

            if (_playerFireTimer > 0)
            {
                return;
            }

            var ships = BalanceService.Current.Config.ShipsAndWeapons;
            var profile = isPrototypeShip ? ships.Vanguard : ships.Swift1;
            double fireMult = PlayerFireRateMultiplier > 0.1 ? PlayerFireRateMultiplier : 1.0;
            double dmgMult = PlayerDamageMultiplier > 0.1 ? PlayerDamageMultiplier : 1.0;
            _playerFireTimer = profile.FireCooldownSeconds / fireMult;
            double bulletDamage = profile.BulletDamage * dmgMult;

            if (profile.Barrels >= 2)
            {
                double leftX = player.X + player.Width * 0.21 - profile.BulletWidth * 0.5;
                double rightX = player.X + player.Width * 0.79 - profile.BulletWidth * 0.5;
                double muzzleY = player.Y + player.Height * 0.12;

                Bullets.Add(new Bullet(leftX, muzzleY, profile.BulletWidth, profile.BulletHeight, profile.BulletSpeed, true, 0, bulletDamage, BulletKind.PlayerLaser));
                Bullets.Add(new Bullet(rightX, muzzleY, profile.BulletWidth, profile.BulletHeight, profile.BulletSpeed, true, 0, bulletDamage, BulletKind.PlayerLaser));
            }
            else
            {
                double centerX = player.X + player.Width * 0.5 - profile.BulletWidth * 0.5;
                double muzzleY = player.Y + 2;
                Bullets.Add(new Bullet(centerX, muzzleY, profile.BulletWidth, profile.BulletHeight, profile.BulletSpeed, true, 0, bulletDamage, BulletKind.PlayerLaser));
            }

            MuzzleFlashTimer = 0.05;
            Feel.OnPlayerFire();
        }

        public void UpdateCombat(double dt, Player player)
        {
            TrackPlayerVelocity(player, dt);
            double enemyDt = dt * (EnemyCadenceMultiplier > 0.1 ? EnemyCadenceMultiplier : 1.0);
            EnemyAi.Step(enemyDt, this);
            UpdateEnemies(enemyDt, player);
            UpdateBullets(dt, player);
            UpdateExplosions(dt);
        }

        private void TrackPlayerVelocity(Player player, double dt)
        {
            if (player == null || dt <= 0.0001)
            {
                return;
            }

            if (!_hasPrevPlayerPos)
            {
                _prevPlayerX = player.X;
                _prevPlayerY = player.Y;
                _hasPrevPlayerPos = true;
                PlayerVx = 0;
                PlayerVy = 0;
                return;
            }

            double dx = player.X - _prevPlayerX;
            double dy = player.Y - _prevPlayerY;
            _prevPlayerX = player.X;
            _prevPlayerY = player.Y;

            if (Math.Abs(dx) > 120.0 || Math.Abs(dy) > 120.0)
            {
                PlayerVx = 0;
                PlayerVy = 0;
                return;
            }

            double rawVx = ClampVelocity(dx / dt, 360.0);
            double rawVy = ClampVelocity(dy / dt, 360.0);
            double blend = Math.Min(1.0, dt * 12.0);
            PlayerVx += (rawVx - PlayerVx) * blend;
            PlayerVy += (rawVy - PlayerVy) * blend;
        }

        private static double ClampVelocity(double v, double maxAbs)
        {
            if (v > maxAbs) return maxAbs;
            if (v < -maxAbs) return -maxAbs;
            return v;
        }

        private void UpdateEnemies(double dt, Player player)
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                var enemy = Enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                if (enemy.HitFlashTimer > 0)
                {
                    enemy.HitFlashTimer = Math.Max(0, enemy.HitFlashTimer - dt);
                }

                if (enemy.HitKickTimer > 0)
                {
                    enemy.HitKickTimer = Math.Max(0, enemy.HitKickTimer - dt);
                }

                enemy.Update(this, player, dt);
            }
        }

        private void UpdateBullets(double dt, Player player)
        {
            double vh = GameConfig.VirtualHeight > 0 ? GameConfig.VirtualHeight : 640;

            for (int i = Bullets.Count - 1; i >= 0; i--)
            {
                var bullet = Bullets[i];
                if (!bullet.IsActive)
                {
                    Bullets.RemoveAt(i);
                    continue;
                }

                bullet.Update(dt);

                if (bullet.Y < -30 || bullet.Y > vh + 30 || bullet.X < -30 || bullet.X > GameConfig.VirtualWidth + 30)
                {
                    Bullets.RemoveAt(i);
                    continue;
                }

                if (bullet.IsFromPlayer)
                {
                    for (int j = 0; j < Enemies.Count; j++)
                    {
                        var enemy = Enemies[j];
                        if (!enemy.IsAlive) continue;

                        if (bullet.Intersects(enemy.X, enemy.Y, enemy.Width, enemy.Height))
                        {
                            double hitX = bullet.X + bullet.Width * 0.5;
                            double hitY = bullet.Y;
                            bullet.IsActive = false;
                            bool killed = enemy.ApplyDamage(bullet.Damage);

                            Explosions.Add(new Explosion(bullet.X - 6, bullet.Y - 4, 12, 12, 0.14));

                            if (killed)
                            {
                                double scoreMult = ScoreMultiplier > 0.1 ? ScoreMultiplier : 1.0;
                                Score += Math.Max(1, (int)Math.Round(enemy.Points * scoreMult));
                                Explosions.Add(new Explosion(enemy.X - 6, enemy.Y - 6, enemy.Width + 12, enemy.Height + 12, 0.36));
                                enemy.OnKilled(this);
                                Feel.OnEnemyKilled(enemy, Rng);
                            }
                            else
                            {
                                Feel.OnEnemyHit(hitX, hitY, Rng);
                            }
                            break;
                        }
                    }
                }
                else if (player != null && player.IsAlive)
                {
                    if (bullet.Intersects(player.X + 7, player.Y + 6, player.Width - 14, player.Height - 12))
                    {
                        bullet.IsActive = false;
                        DamagePlayer(player, bullet.Damage);
                        Explosions.Add(new Explosion(bullet.X - 6, bullet.Y - 6, 16, 16, 0.22));
                    }
                }
            }
        }

        public void DamagePlayer(Player player, double damage)
        {
            bool hadShield = player != null && !player.ShieldsFried && player.Shield > 0;
            double prevHp = player != null ? player.Hp : 0;
            if (player != null && player.TakeDamage(damage))
            {
                bool shieldBroken = hadShield && player.Shield <= 0;
                Feel.OnPlayerDamaged(shieldBroken);
                if (player.Hp < prevHp)
                {
                    OnPlayerHullDamaged?.Invoke();
                }
                if (!player.IsAlive)
                {
                    Explosions.Add(new Explosion(player.X - 10, player.Y - 10, player.Width + 20, player.Height + 20, 0.55));
                    Feel.AddTrauma(0.35);
                    OnPlayerDestroyed?.Invoke();
                }
            }
        }

        private void UpdateExplosions(double dt)
        {
            for (int i = Explosions.Count - 1; i >= 0; i--)
            {
                Explosions[i].Update(dt);
                if (Explosions[i].IsFinished)
                {
                    Explosions.RemoveAt(i);
                }
            }
        }

        public bool HasAliveEnemies() => CountAliveEnemies() > 0;

        public int CountAliveEnemies()
        {
            int count = 0;
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i].IsAlive)
                {
                    count++;
                }
            }
            return count;
        }

        public static double ClampX(double x, double width, double margin)
        {
            if (x < margin) return margin;
            double maxX = GameConfig.VirtualWidth - margin - width;
            return x > maxX ? maxX : x;
        }
    }
}
