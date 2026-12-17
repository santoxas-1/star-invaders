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
        public List<PelmeniProjectile> PelmeniProjectiles { get; } = new List<PelmeniProjectile>();
        public List<Explosion> Explosions { get; } = new List<Explosion>();
        public RunWallet Wallet { get; set; }
        public LootDropData[] LootDrops { get; } = new LootDropData[96];
        public int ActiveLootCount { get; private set; }
        public ChainArcEffect[] ChainArcs { get; } = new ChainArcEffect[16];
        public LootDropTable DropTable { get; } = new LootDropTable();

        public int Score { get; private set; }
        public bool IsEndlessAiEnabled { get; set; }
        public bool IsLootEnabled { get; set; }
        public bool WaveDroppedAnyLoot { get; set; }
        public bool WaveHasPendingReinforcements { get; set; }
        public int CurrentWaveNumber { get; set; }
        public double PlayerVx { get; private set; }
        public double PlayerVy { get; private set; }

        // Модификаторы текущего сектора и усилений забега
        public double PlayerDamageMultiplier { get; set; } = 1.0;
        public double PlayerFireRateMultiplier { get; set; } = 1.0;
        public double ScoreMultiplier { get; set; } = 1.0;
        public double EnemyCadenceMultiplier { get; set; } = 1.0;
        public double LootMagnetRadiusPx { get; set; }
        public int PlayerBonusBarrels { get; set; }
        public bool PlayerHasChainArc { get; set; }

        // Ручные настройки корабля из меню разработчика; 0 означает «взять из профиля»
        public int PlayerBarrels { get; set; }
        public double PlayerFireCooldownSeconds { get; set; }
        public double PlayerBaseBulletDamage { get; set; }
        public double PlayerBulletSpeed { get; set; }
        public double PlayerBulletWidth { get; set; }
        public double PlayerBulletHeight { get; set; }
        public double PlayerCheatDamageMultiplier { get; set; } = 1.0;

        // Сбрасываем ручные параметры оружия к профилю корабля
        public void ResetPlayerWeaponOverrides()
        {
            PlayerBarrels = 0;
            PlayerFireCooldownSeconds = 0;
            PlayerBaseBulletDamage = 0;
            PlayerBulletSpeed = 0;
            PlayerBulletWidth = 0;
            PlayerBulletHeight = 0;
            PlayerCheatDamageMultiplier = 1.0;
        }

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
        private int _nextChainArcIndex;

        public event Action OnPlayerDestroyed;
        public event Action OnDiverTelegraphing;
        public event Action OnPlayerHullDamaged;
        public event Action<int> OnLootCollected;
        public event Action<int> OnPlayerFired;
        public event Action OnEnemyHit;
        public event Action<bool> OnEnemyKilled;

        public void Clear()
        {
            Enemies.Clear();
            Bullets.Clear();
            PelmeniProjectiles.Clear();
            Explosions.Clear();
            Array.Clear(LootDrops, 0, LootDrops.Length);
            ActiveLootCount = 0;
            Array.Clear(ChainArcs, 0, ChainArcs.Length);
            _nextChainArcIndex = 0;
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
            WaveDroppedAnyLoot = false;
            WaveHasPendingReinforcements = false;
            PlayerDamageMultiplier = 1.0;
            PlayerFireRateMultiplier = 1.0;
            ScoreMultiplier = 1.0;
            EnemyCadenceMultiplier = 1.0;
            LootMagnetRadiusPx = 0;
            PlayerBonusBarrels = 0;
            PlayerHasChainArc = false;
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

        public void AddPelmeni(PelmeniProjectile projectile)
        {
            if (projectile != null && PelmeniProjectiles.Count < 128)
            {
                PelmeniProjectiles.Add(projectile);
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

            for (int i = 0; i < PelmeniProjectiles.Count; i++)
            {
                PelmeniProjectiles[i].IsActive = false;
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
            int baseBarrels = PlayerBarrels > 0 ? PlayerBarrels : profile.Barrels;
            int barrels = baseBarrels + Math.Max(0, PlayerBonusBarrels);
            if (barrels < 1) barrels = 1;
            if (barrels > 3) barrels = 3;
            double cooldown = PlayerFireCooldownSeconds > 0 ? PlayerFireCooldownSeconds : profile.FireCooldownSeconds;
            double baseDamage = PlayerBaseBulletDamage > 0 ? PlayerBaseBulletDamage : profile.BulletDamage;
            double bulletSpeed = PlayerBulletSpeed < 0 ? PlayerBulletSpeed : -Math.Abs(PlayerBulletSpeed > 0 ? PlayerBulletSpeed : profile.BulletSpeed);
            double bulletWidth = PlayerBulletWidth > 0 ? PlayerBulletWidth : profile.BulletWidth;
            double bulletHeight = PlayerBulletHeight > 0 ? PlayerBulletHeight : profile.BulletHeight;
            double cheatMult = PlayerCheatDamageMultiplier > 0.1 ? PlayerCheatDamageMultiplier : 1.0;
            _playerFireTimer = cooldown / fireMult;
            double bulletDamage = baseDamage * dmgMult * cheatMult;

            if (barrels >= 3)
            {
                // Три ствола дают три строго параллельных вертикальных луча
                double muzzleY = player.Y + player.Height * 0.14;
                double centerX = player.X + player.Width * 0.5 - bulletWidth * 0.5;
                Bullets.Add(new Bullet(player.X + player.Width * 0.18 - bulletWidth * 0.5, muzzleY, bulletWidth, bulletHeight, bulletSpeed, true, 0, bulletDamage, BulletKind.PlayerLaser));
                Bullets.Add(new Bullet(centerX, player.Y + 2, bulletWidth, bulletHeight, bulletSpeed, true, 0, bulletDamage, BulletKind.PlayerLaser));
                Bullets.Add(new Bullet(player.X + player.Width * 0.82 - bulletWidth * 0.5, muzzleY, bulletWidth, bulletHeight, bulletSpeed, true, 0, bulletDamage, BulletKind.PlayerLaser));
            }
            else if (barrels == 2)
            {
                double leftX = player.X + player.Width * 0.21 - bulletWidth * 0.5;
                double rightX = player.X + player.Width * 0.79 - bulletWidth * 0.5;
                double muzzleY = player.Y + player.Height * 0.12;

                Bullets.Add(new Bullet(leftX, muzzleY, bulletWidth, bulletHeight, bulletSpeed, true, 0, bulletDamage, BulletKind.PlayerLaser));
                Bullets.Add(new Bullet(rightX, muzzleY, bulletWidth, bulletHeight, bulletSpeed, true, 0, bulletDamage, BulletKind.PlayerLaser));
            }
            else
            {
                double centerX = player.X + player.Width * 0.5 - bulletWidth * 0.5;
                double muzzleY = player.Y + 2;
                Bullets.Add(new Bullet(centerX, muzzleY, bulletWidth, bulletHeight, bulletSpeed, true, 0, bulletDamage, BulletKind.PlayerLaser));
            }

            MuzzleFlashTimer = 0.05;
            Feel.OnPlayerFire();
            OnPlayerFired?.Invoke(barrels);
        }

        public void UpdateCombat(double dt, Player player)
        {
            TrackPlayerVelocity(player, dt);
            double enemyDt = dt * (EnemyCadenceMultiplier > 0.1 ? EnemyCadenceMultiplier : 1.0);
            EnemyAi.Step(enemyDt, this);
            UpdateEnemies(enemyDt, player);
            UpdateBullets(dt, player);
            UpdatePelmeniProjectiles(dt, player);
            UpdateLootDrops(dt, player);
            UpdateChainArcs(dt);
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
                    bool interceptedByPelmen = false;
                    for (int p = 0; p < PelmeniProjectiles.Count; p++)
                    {
                        var pelmen = PelmeniProjectiles[p];
                        if (!pelmen.IsActive || !pelmen.IsShootable) continue;

                        if (bullet.Intersects(pelmen.X - pelmen.Width * 0.5, pelmen.Y - pelmen.Height * 0.5, pelmen.Width, pelmen.Height))
                        {
                            bullet.IsActive = false;
                            pelmen.Hp -= bullet.Damage;
                            double hitX = pelmen.X;
                            double hitY = pelmen.Y;
                            Explosions.Add(new Explosion(hitX - 6, hitY - 6, 12, 12, 0.14));
                            if (pelmen.Hp <= 0)
                            {
                                pelmen.IsActive = false;
                                Explosions.Add(new Explosion(
                                    pelmen.X - pelmen.Width * 0.5,
                                    pelmen.Y - pelmen.Height * 0.5,
                                    pelmen.Width + 8,
                                    pelmen.Height + 8,
                                    0.24));
                            }
                            Feel.OnEnemyHit(hitX, hitY, Rng);
                            OnEnemyHit?.Invoke();
                            interceptedByPelmen = true;
                            break;
                        }
                    }
                    if (interceptedByPelmen)
                    {
                        continue;
                    }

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
                                HandlePlayerEnemyKilled(enemy);
                            }
                            else
                            {
                                Feel.OnEnemyHit(hitX, hitY, Rng);
                                OnEnemyHit?.Invoke();
                            }

                            if (PlayerHasChainArc && Rng.NextDouble() < 0.25)
                            {
                                TriggerChainArc(enemy, bullet.Damage * 0.5);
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

        private void UpdatePelmeniProjectiles(double dt, Player player)
        {
            if (PelmeniProjectiles.Count == 0)
            {
                return;
            }

            double vw = GameConfig.VirtualWidth;
            double vh = GameConfig.VirtualHeight > 0 ? GameConfig.VirtualHeight : 640.0;

            for (int i = PelmeniProjectiles.Count - 1; i >= 0; i--)
            {
                var pelmen = PelmeniProjectiles[i];
                if (!pelmen.IsActive)
                {
                    PelmeniProjectiles.RemoveAt(i);
                    continue;
                }

                pelmen.Advance(dt);
                bool remove = false;

                if (player != null && player.IsAlive &&
                    pelmen.Intersects(player.X + 7, player.Y + 6, player.Width - 14, player.Height - 12))
                {
                    pelmen.IsActive = false;
                    DamagePlayer(player, pelmen.Damage);
                    Explosions.Add(new Explosion(
                        pelmen.X - pelmen.Width * 0.5,
                        pelmen.Y - pelmen.Height * 0.5,
                        pelmen.Width,
                        pelmen.Height,
                        0.20));
                    remove = true;
                }
                else if (pelmen.Kind == PelmeniProjectileKind.Big &&
                         pelmen.FlightSeconds > 0 &&
                         pelmen.Age >= pelmen.FlightSeconds)
                {
                    pelmen.IsActive = false;
                    SpawnSmallPelmeniFan(pelmen);
                    remove = true;
                }
                else if (pelmen.Kind == PelmeniProjectileKind.Small &&
                         pelmen.LifetimeSeconds > 0 &&
                         pelmen.Age >= pelmen.LifetimeSeconds)
                {
                    pelmen.IsActive = false;
                    remove = true;
                }
                else if (pelmen.Y > vh + 48.0 || pelmen.Y < -80.0 || pelmen.X < -60.0 || pelmen.X > vw + 60.0)
                {
                    pelmen.IsActive = false;
                    remove = true;
                }

                if (remove)
                {
                    PelmeniProjectiles.RemoveAt(i);
                }
            }
        }

        private void SpawnSmallPelmeniFan(PelmeniProjectile source)
        {
            var cfg = BalanceService.Current.Config.Enemies.MatryonaBoss;
            int count = Math.Max(1, cfg.SmallPelmeniCount);

            for (int i = 0; i < count; i++)
            {
                double t = count == 1 ? 0.0 : (2.0 * i / (count - 1) - 1.0);
                double vx = t * cfg.SmallPelmeniFanVelocityX;
                double vy = cfg.SmallPelmeniLaunchVelocityY +
                            (Math.Abs(t) < 0.001 ? cfg.SmallPelmeniCenterExtraVelocityY : 0.0);

                PelmeniProjectiles.Add(new PelmeniProjectile
                {
                    Kind = PelmeniProjectileKind.Small,
                    X = source.X,
                    Y = source.Y,
                    Width = cfg.SmallPelmeniWidth,
                    Height = cfg.SmallPelmeniHeight,
                    VelocityX = vx,
                    VelocityY = vy,
                    Gravity = cfg.SmallPelmeniGravity,
                    Damage = cfg.SmallPelmeniDamage,
                    Hp = 0,
                    MaxHp = 0,
                    FlightSeconds = 0,
                    LifetimeSeconds = cfg.SmallPelmeniLifetimeSeconds,
                    SplitCount = 0,
                    IsActive = true
                });
            }

            Explosions.Add(new Explosion(
                source.X - source.Width * 0.5,
                source.Y - source.Height * 0.5,
                source.Width,
                source.Height,
                0.22));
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

        private void HandlePlayerEnemyKilled(EnemyBase enemy)
        {
            if (enemy == null) return;

            double scoreMult = ScoreMultiplier > 0.1 ? ScoreMultiplier : 1.0;
            Score += Math.Max(1, (int)Math.Round(enemy.Points * scoreMult));
            Explosions.Add(new Explosion(enemy.X - 6, enemy.Y - 6, enemy.Width + 12, enemy.Height + 12, 0.36));
            enemy.OnKilled(this);
            Feel.OnEnemyKilled(enemy, Rng);
            bool isLargeTarget = enemy.Type == EnemyType.TutorialBoss ||
                                 enemy is MatryonaBossEnemy ||
                                 (enemy is AsteroidEnemy asteroid && asteroid.Kind == AsteroidKind.Large);
            OnEnemyKilled?.Invoke(isLargeTarget);
            TrySpawnLootForPlayerKill(enemy);
        }

        private void TriggerChainArc(EnemyBase source, double arcDamage)
        {
            if (source == null || arcDamage <= 0) return;

            double sx = source.X + source.Width * 0.5;
            double sy = source.Y + source.Height * 0.5;
            const double maxRangeSq = 150.0 * 150.0;

            EnemyBase first = null;
            double firstDistSq = maxRangeSq;
            EnemyBase second = null;
            double secondDistSq = maxRangeSq;

            for (int i = 0; i < Enemies.Count; i++)
            {
                var candidate = Enemies[i];
                if (!candidate.IsAlive || ReferenceEquals(candidate, source)) continue;

                double tx = candidate.X + candidate.Width * 0.5;
                double ty = candidate.Y + candidate.Height * 0.5;
                double dx = tx - sx;
                double dy = ty - sy;
                double distSq = dx * dx + dy * dy;
                if (distSq > maxRangeSq) continue;

                if (distSq < firstDistSq)
                {
                    second = first;
                    secondDistSq = firstDistSq;
                    first = candidate;
                    firstDistSq = distSq;
                }
                else if (distSq < secondDistSq)
                {
                    second = candidate;
                    secondDistSq = distSq;
                }
            }

            if (first != null)
            {
                ApplyChainArcHit(sx, sy, first, arcDamage);
            }
            if (second != null)
            {
                ApplyChainArcHit(sx, sy, second, arcDamage);
            }
        }

        private void ApplyChainArcHit(double fromX, double fromY, EnemyBase target, double arcDamage)
        {
            if (target == null || !target.IsAlive) return;

            double tx = target.X + target.Width * 0.5;
            double ty = target.Y + target.Height * 0.5;

            ChainArcs[_nextChainArcIndex] = new ChainArcEffect
            {
                X1 = (float)fromX,
                Y1 = (float)fromY,
                X2 = (float)tx,
                Y2 = (float)ty,
                Life = 0.16f,
                MaxLife = 0.16f
            };
            _nextChainArcIndex = (_nextChainArcIndex + 1) % ChainArcs.Length;

            Feel.SpawnHitSparks(tx, ty, 5, 56, 220, 255, Rng);
            if (target.ApplyDamage(arcDamage))
            {
                HandlePlayerEnemyKilled(target);
            }
        }

        private void TrySpawnLootForPlayerKill(EnemyBase enemy)
        {
            if (!IsLootEnabled || enemy == null ||
                enemy.Type == EnemyType.TutorialBoss ||
                enemy is MatryonaBossEnemy)
            {
                return;
            }

            double cx = enemy.X + enemy.Width * 0.5;
            double cy = enemy.Y + enemy.Height * 0.5;

            if (enemy.Type == EnemyType.ConvoyCargo)
            {
                var largeRule = DropTable.GetLargeRule();
                int total = Rng != null
                    ? Rng.Next(largeRule.MinAmount, largeRule.MaxAmount + 1)
                    : (largeRule.MinAmount + largeRule.MaxAmount) / 2;
                int part1 = Math.Max(10, total / 2);
                int part2 = Math.Max(8, (total - part1) / 2);
                int part3 = Math.Max(8, total - part1 - part2);
                SpawnLootDrop(cx, cy, LootDropKind.Large, part1);
                SpawnLootDrop(cx - 10.0, cy, LootDropKind.Medium, part2);
                SpawnLootDrop(cx + 10.0, cy, LootDropKind.Medium, part3);
                WaveDroppedAnyLoot = true;
                return;
            }

            if (DropTable.TryRollDrop(enemy, Rng, out LootDropKind kind, out int value))
            {
                SpawnLootDrop(cx, cy, kind, value);
                WaveDroppedAnyLoot = true;
                return;
            }

            // Страховка волны: если ни один враг ещё не уронил жетон и это последний основной враг волны
            if (!WaveDroppedAnyLoot && !WaveHasPendingReinforcements && !HasAlivePrimaryEnemies())
            {
                int pityValue = DropTable.RollPitySmallValue(Rng);
                SpawnLootDrop(cx, cy, LootDropKind.Small, pityValue);
                WaveDroppedAnyLoot = true;
            }
        }

        public bool SpawnLootDrop(double x, double y, LootDropKind kind, int value)
        {
            if (value <= 0 || ActiveLootCount >= LootDrops.Length)
            {
                return false;
            }

            double spreadVx = (Rng.NextDouble() * 2.0 - 1.0) * 34.0;
            double popVy = -22.0 - Rng.NextDouble() * 14.0;

            LootDrops[ActiveLootCount++] = new LootDropData
            {
                X = (float)x,
                Y = (float)y,
                VX = (float)spreadVx,
                VY = (float)popVy,
                Age = 0f,
                MaxAge = 10.0f,
                Value = value,
                Kind = kind,
                Active = true
            };
            return true;
        }

        private void UpdateLootDrops(double dt, Player player)
        {
            if (ActiveLootCount <= 0 || dt <= 0)
            {
                return;
            }

            float fdt = (float)dt;
            float vh = (float)(GameConfig.VirtualHeight > 0 ? GameConfig.VirtualHeight : 640.0);
            float vw = (float)GameConfig.VirtualWidth;
            float horizDrag = (float)Math.Exp(-dt * 3.5);
            float magnetR = (float)Math.Max(0.0, LootMagnetRadiusPx);
            float magnetRSq = magnetR * magnetR;

            bool playerAlive = player != null && player.IsAlive;
            float pcx = playerAlive ? (float)(player.X + player.Width * 0.5) : 0f;
            float pcy = playerAlive ? (float)(player.Y + player.Height * 0.5) : 0f;

            for (int i = ActiveLootCount - 1; i >= 0; i--)
            {
                var drop = LootDrops[i];
                if (!drop.Active)
                {
                    RemoveLootAt(i);
                    continue;
                }

                drop.Age += fdt;

                bool magnetized = false;
                if (playerAlive && magnetR > 0.1f)
                {
                    float dx = pcx - drop.X;
                    float dy = pcy - drop.Y;
                    float distSq = dx * dx + dy * dy;
                    if (distSq <= magnetRSq)
                    {
                        magnetized = true;
                        float dist = (float)Math.Sqrt(distSq);
                        if (dist > 0.001f)
                        {
                            float pullSpeed = 240f + (1f - dist / magnetR) * 260f;
                            float desiredVx = (dx / dist) * pullSpeed;
                            float desiredVy = (dy / dist) * pullSpeed;
                            float steer = Math.Min(1f, fdt * 12f);
                            drop.VX += (desiredVx - drop.VX) * steer;
                            drop.VY += (desiredVy - drop.VY) * steer;
                        }
                    }
                }

                if (!magnetized)
                {
                    drop.VX *= horizDrag;
                    drop.VY = Math.Min(92f, drop.VY + 95f * fdt);
                }

                drop.X += drop.VX * fdt;
                drop.Y += drop.VY * fdt;

                if (drop.X < 12f)
                {
                    drop.X = 12f;
                    if (drop.VX < 0f) drop.VX = 0f;
                }
                else if (drop.X > vw - 12f)
                {
                    drop.X = vw - 12f;
                    if (drop.VX > 0f) drop.VX = 0f;
                }

                if (playerAlive &&
                    drop.X >= player.X - 14.0 && drop.X <= player.X + player.Width + 14.0 &&
                    drop.Y >= player.Y - 14.0 && drop.Y <= player.Y + player.Height + 14.0)
                {
                    int collectedValue = drop.Value;
                    RemoveLootAt(i);
                    OnLootCollected?.Invoke(collectedValue);
                    continue;
                }

                if (drop.Y > vh + 24f || drop.Age >= drop.MaxAge)
                {
                    RemoveLootAt(i);
                    continue;
                }

                LootDrops[i] = drop;
            }
        }

        private void RemoveLootAt(int index)
        {
            ActiveLootCount--;
            if (index < ActiveLootCount)
            {
                LootDrops[index] = LootDrops[ActiveLootCount];
            }
            LootDrops[ActiveLootCount] = default;
        }

        private void UpdateChainArcs(double dt)
        {
            if (dt <= 0) return;
            float fdt = (float)dt;
            for (int i = 0; i < ChainArcs.Length; i++)
            {
                if (ChainArcs[i].Life > 0f)
                {
                    ChainArcs[i].Life = Math.Max(0f, ChainArcs[i].Life - fdt);
                }
            }
        }

        public bool HasAlivePrimaryEnemies()
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                var enemy = Enemies[i];
                if (!enemy.IsAlive) continue;
                if (enemy is AsteroidEnemy asteroid && asteroid.IsAmbientHazard) continue;
                return true;
            }
            return false;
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
