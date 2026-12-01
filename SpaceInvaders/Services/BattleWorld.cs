using System;
using System.Collections.Generic;
using SpaceInvaders.Models;
using SpaceInvaders.Models.Enemies;

namespace SpaceInvaders.Services
{
    // Общее боевое ядро для обучения, бесконечного режима и будущей кампании:
    // враги, пули, AABB-коллизии, взрывы, очки и эффекты урона/ЭМИ
    public class BattleWorld
    {
        public Random Rng { get; } = new Random();

        public List<EnemyBase> Enemies { get; } = new List<EnemyBase>();
        public List<Bullet> Bullets { get; } = new List<Bullet>();
        public List<Explosion> Explosions { get; } = new List<Explosion>();

        public int Score { get; private set; }

        public void RestoreScore(int score)
        {
            Score = score > 0 ? score : 0;
        }
        public double MuzzleFlashTimer { get; private set; }
        public double ScreenShakeTimer { get; private set; }
        public double EmpBeamTimer { get; private set; }
        public double EmpBeamX { get; private set; }
        public double EmpBeamTopY { get; private set; }

        private double _playerFireTimer;

        public event Action OnPlayerDestroyed;
        public event Action OnDiverTelegraphing;

        public void Clear()
        {
            Enemies.Clear();
            Bullets.Clear();
            Explosions.Clear();
            Score = 0;
            MuzzleFlashTimer = 0;
            ScreenShakeTimer = 0;
            EmpBeamTimer = 0;
            _playerFireTimer = 0;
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
            if (duration > ScreenShakeTimer)
            {
                ScreenShakeTimer = duration;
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

        public void StepTimers(double dt)
        {
            if (MuzzleFlashTimer > 0) MuzzleFlashTimer = Math.Max(0, MuzzleFlashTimer - dt);
            if (ScreenShakeTimer > 0) ScreenShakeTimer = Math.Max(0, ScreenShakeTimer - dt);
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
            _playerFireTimer = profile.FireCooldownSeconds;

            if (profile.Barrels >= 2)
            {
                double leftX = player.X + player.Width * 0.21 - profile.BulletWidth * 0.5;
                double rightX = player.X + player.Width * 0.79 - profile.BulletWidth * 0.5;
                double muzzleY = player.Y + player.Height * 0.12;

                Bullets.Add(new Bullet(leftX, muzzleY, profile.BulletWidth, profile.BulletHeight, profile.BulletSpeed, true, 0, profile.BulletDamage, BulletKind.PlayerLaser));
                Bullets.Add(new Bullet(rightX, muzzleY, profile.BulletWidth, profile.BulletHeight, profile.BulletSpeed, true, 0, profile.BulletDamage, BulletKind.PlayerLaser));
            }
            else
            {
                double centerX = player.X + player.Width * 0.5 - profile.BulletWidth * 0.5;
                double muzzleY = player.Y + 2;
                Bullets.Add(new Bullet(centerX, muzzleY, profile.BulletWidth, profile.BulletHeight, profile.BulletSpeed, true, 0, profile.BulletDamage, BulletKind.PlayerLaser));
            }

            MuzzleFlashTimer = 0.05;
        }

        public void UpdateCombat(double dt, Player player)
        {
            UpdateEnemies(dt, player);
            UpdateBullets(dt, player);
            UpdateExplosions(dt);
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
                            bullet.IsActive = false;
                            bool killed = enemy.ApplyDamage(bullet.Damage);

                            Explosions.Add(new Explosion(bullet.X - 6, bullet.Y - 4, 12, 12, 0.14));

                            if (killed)
                            {
                                Score += enemy.Points;
                                Explosions.Add(new Explosion(enemy.X - 6, enemy.Y - 6, enemy.Width + 12, enemy.Height + 12, 0.36));
                                enemy.OnKilled(this);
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
            if (player != null && player.TakeDamage(damage))
            {
                TriggerShake(0.22);
                if (!player.IsAlive)
                {
                    Explosions.Add(new Explosion(player.X - 10, player.Y - 10, player.Width + 20, player.Height + 20, 0.55));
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
