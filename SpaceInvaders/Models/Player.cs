namespace SpaceInvaders.Models
{
    // Корабль игрока с прочностью корпуса и перезаряжаемым щитом
    public class Player
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public double Speed { get; set; }
        public bool IsAlive { get; set; }

        // Чит бессмертия из меню разработчика: отключает любой урон
        public bool IsGodMode { get; set; }

        // Здоровье корпуса и силовой щит
        public double Hp { get; set; }
        public double MaxHp { get; set; }
        public double Shield { get; set; }
        public double MaxShield { get; set; }

        // Параметры регенерации щита и защиты от мгновенного повторного урона
        public double ShieldRegenDelay { get; set; } = 2.5;
        public double ShieldRegenRate { get; set; } = 30.0;
        public double TimeSinceLastHit { get; set; } = 10.0;
        public double InvulnTimer { get; set; }
        public double ShieldHitTimer { get; set; }
        public double HullHitTimer { get; set; }
        public double ShieldReadyPulseTimer { get; set; }

        // Состояние вооружения и систем (для этапов обучения и перелома)
        public bool WeaponsEnabled { get; set; }
        public bool WeaponsFried { get; set; }
        public bool ShieldsFried { get; set; }

        public bool IsShieldRecharging =>
            IsAlive && !ShieldsFried && MaxShield > 0 && Shield < MaxShield && TimeSinceLastHit >= ShieldRegenDelay;

        public Player(double x, double y, double width, double height, double speed, double maxHp = 100, double maxShield = 100)
        {
            var t = Services.BalanceService.Current.Config.Timings;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Speed = speed;
            IsAlive = true;
            MaxHp = maxHp;
            Hp = maxHp;
            MaxShield = maxShield;
            Shield = maxShield;
            ShieldRegenDelay = t.ShieldRegenDelaySeconds;
            ShieldRegenRate = t.ShieldRegenRatePerSecond;
        }

        // Обновление таймеров неуязвимости, эффектов попадания и перезарядки щита
        public void UpdateVitals(double dt)
        {
            if (InvulnTimer > 0) InvulnTimer = System.Math.Max(0, InvulnTimer - dt);
            if (ShieldHitTimer > 0) ShieldHitTimer = System.Math.Max(0, ShieldHitTimer - dt);
            if (HullHitTimer > 0) HullHitTimer = System.Math.Max(0, HullHitTimer - dt);
            if (ShieldReadyPulseTimer > 0) ShieldReadyPulseTimer = System.Math.Max(0, ShieldReadyPulseTimer - dt);

            if (!IsAlive || ShieldsFried || MaxShield <= 0)
            {
                return;
            }

            TimeSinceLastHit += dt;
            if (TimeSinceLastHit >= ShieldRegenDelay && Shield < MaxShield)
            {
                Shield += ShieldRegenRate * dt;
                if (Shield >= MaxShield)
                {
                    Shield = MaxShield;
                    ShieldReadyPulseTimer = 0.45;
                }
            }
        }

        // Получение урона: пока щит > 0, он гасит попадание целиком; затем урон идёт в корпус
        public bool TakeDamage(double damage)
        {
            if (!IsAlive || IsGodMode || InvulnTimer > 0 || damage <= 0)
            {
                return false;
            }

            TimeSinceLastHit = 0;
            InvulnTimer = Services.BalanceService.Current.Config.Timings.PlayerInvulnSeconds;

            if (!ShieldsFried && Shield > 0)
            {
                Shield -= damage;
                if (Shield < 0) Shield = 0;
                ShieldHitTimer = 0.35;
            }
            else
            {
                Hp -= damage;
                HullHitTimer = 0.35;
                if (Hp <= 0)
                {
                    Hp = 0;
                    IsAlive = false;
                }
            }

            return true;
        }

        // Восстановление прочности корпуса без превышения максимума
        public void HealHull(double amount)
        {
            if (!IsAlive || amount <= 0)
            {
                return;
            }

            Hp = System.Math.Min(MaxHp, Hp + amount);
        }

        // Полная зарядка силового щита
        public void RestoreFullShield()
        {
            if (!IsAlive || ShieldsFried || MaxShield <= 0)
            {
                return;
            }

            Shield = MaxShield;
            TimeSinceLastHit = ShieldRegenDelay;
            ShieldReadyPulseTimer = 0.45;
        }

        // Перемещение по горизонтали с ограничением по границам поля
        public void Move(double direction, double dt, double minX, double maxX)
        {
            X += direction * Speed * dt;
            ClampX(minX, maxX);
        }

        // Установка позиции пальцем или мышью при перетаскивании (X и Y)
        public void SetX(double x, double minX, double maxX)
        {
            X = x;
            ClampX(minX, maxX);
        }

        // Установка координат с ограничением по границам экрана (2D перемещение)
        public void SetPosition(double x, double y, double minX, double maxX, double minY, double maxY)
        {
            X = System.Math.Max(minX, System.Math.Min(maxX - Width, x));
            Y = System.Math.Max(minY, System.Math.Min(maxY - Height, y));
        }

        // Относительное смещение корабля пальцем (влево, вправо, вверх, вниз)
        public void MoveDelta(double dx, double dy, double minX, double maxX, double minY, double maxY)
        {
            SetPosition(X + dx, Y + dy, minX, maxX, minY, maxY);
        }

        // Удержание корабля в пределах экрана
        private void ClampX(double minX, double maxX)
        {
            if (X < minX)
            {
                X = minX;
            }
            if (X + Width > maxX)
            {
                X = maxX - Width;
            }
        }

        // Проверка пересечения с прямоугольником (AABB)
        public bool Intersects(double targetX, double targetY, double targetWidth, double targetHeight)
        {
            if (!IsAlive)
            {
                return false;
            }

            return X < targetX + targetWidth &&
                   X + Width > targetX &&
                   Y < targetY + targetHeight &&
                   Y + Height > targetY;
        }
    }
}
