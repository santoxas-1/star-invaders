using System;
using SpaceInvaders.Services;

namespace SpaceInvaders.Models.Enemies
{
    // Вид периодической фланговой вылазки-облёта Разведчика
    public enum ScoutSwoopKind
    {
        None = 0,
        SingleArc = 1,
        PairedPincer = 2,
        FigureEight = 3
    }

    // Дрон-разведчик: плавный влёт по дуге, Командир звена, перестроения строя и 3 вида фланговых вылазок
    public class ScoutEnemy : EnemyBase
    {
        private const double MinHorizontalSpacing = 44.0;
        private const double MinVerticalOverlapZone = 34.0;

        private bool _aimLatched;

        public int Row { get; }
        public int Column { get; }
        public double MoveDir { get; set; } = 1.0;
        public double SwayTimer { get; set; }
        public double ShootTimer { get; set; }
        public double PreFireTimer { get; set; }

        // Исходная позиция в строю, ступень ИИ и роль в отряде
        public double HomeX { get; set; }
        public double HomeY { get; set; }
        public int AiTier { get; set; }
        public int SquadId { get; set; }
        public bool IsSquadLeader { get; set; }
        public double DisruptTimer { get; set; }
        public double DisruptVx { get; set; }

        // Плавный влёт по квадратичной дуге Безье (только в бесконечном режиме)
        public double EntryProgress { get; set; }
        public double EntryDuration { get; set; }
        public double EntryStartX { get; set; }
        public double EntryStartY { get; set; }
        public double EntryControlX { get; set; }
        public double EntryControlY { get; set; }

        // Участие в перестроении формации строя
        public bool IsParticipatingInReform { get; set; }
        public double ReformStartX { get; set; }
        public double ReformStartY { get; set; }
        public double ReformTargetX { get; set; }
        public double ReformTargetY { get; set; }

        // Совместимость со старыми тестами/черновиками v5 (новые волны постоянных LoopFlyer не спавнят)
        public bool IsLoopFlyer { get; set; }
        public double LoopPhase { get; set; }

        // Поворот корпуса (крен при манёврах и разворот носа на цель перед угловым выстрелом)
        public double RotationAngle { get; set; }
        public double AimAngleDegrees { get; set; }

        // Единое состояние фланговой вылазки-облёта (SingleArc / PairedPincer / FigureEight)
        public ScoutSwoopKind SwoopKind { get; set; } = ScoutSwoopKind.None;

        public bool IsSwooping
        {
            get => SwoopKind != ScoutSwoopKind.None;
            set
            {
                if (!value)
                {
                    SwoopKind = ScoutSwoopKind.None;
                }
                else if (SwoopKind == ScoutSwoopKind.None)
                {
                    SwoopKind = ScoutSwoopKind.SingleArc;
                }
            }
        }

        public double SwoopTimer { get; set; }
        public double SwoopDuration { get; set; } = EnemyAiCoordinator.ScoutSingleArcDurationSeconds;
        public double SwoopCooldown { get; set; } = 3.5;
        public double SwoopSide { get; set; } = 1.0;
        public double SwoopStartX { get; set; }
        public double SwoopStartY { get; set; }
        public double ReturnHomeX { get; set; }
        public double ReturnHomeY { get; set; }
        public int SwoopShotCount { get; set; }
        public int SwoopPairId { get; set; }

        public bool SwoopShotFired
        {
            get => SwoopShotCount > 0;
            set => SwoopShotCount = value ? Math.Max(1, SwoopShotCount) : 0;
        }

        public ScoutEnemy(int row, int column, double x, double y, double width, double height, int points, double maxHp)
            : base(EnemyType.Scout, x, y, width, height, points, maxHp)
        {
            Row = row;
            Column = column;
            HomeX = x;
        }

        public void RestoreLatchedAim(double aimDegrees, bool hasPreFire)
        {
            AimAngleDegrees = aimDegrees;
            _aimLatched = hasPreFire;
        }

        public void CancelPreFire()
        {
            PreFireTimer = 0.0;
            _aimLatched = false;
            AimAngleDegrees = 0.0;
        }

        public void ConfigureEntryArc(double startX, double startY, double controlX, double controlY, double duration)
        {
            EntryStartX = startX;
            EntryStartY = startY;
            EntryControlX = controlX;
            EntryControlY = controlY;
            EntryDuration = duration > 0.1 ? duration : EnemyAiCoordinator.ScoutDefaultEntryDurationSeconds;
            EntryProgress = 0.0;
            X = startX;
            Y = startY;
        }

        public void StartSwoop(ScoutSwoopKind kind, double duration, double side, double returnHomeX, double returnHomeY, int pairId)
        {
            SwoopKind = kind;
            SwoopTimer = 0.0;
            SwoopDuration = duration > 0.5 ? duration : EnemyAiCoordinator.ScoutSingleArcDurationSeconds;
            SwoopSide = side >= 0 ? 1.0 : -1.0;
            SwoopStartX = X;
            SwoopStartY = Y;
            ReturnHomeX = returnHomeX;
            ReturnHomeY = returnHomeY;
            SwoopShotCount = 0;
            SwoopPairId = pairId;
            PreFireTimer = 0.0;
            _aimLatched = false;
            AimAngleDegrees = 0.0;
            IsParticipatingInReform = false;
        }

        public override void Update(BattleWorld world, Player player, double dt)
        {
            bool aiActive = world != null && world.IsEndlessAiEnabled;

            if (BehaviorState == EnemyBehaviorState.Entering)
            {
                if (!aiActive)
                {
                    // Обучение остаётся нетронутым: прямой спуск и переход в простой патруль
                    Y += (118 + (Row % 3) * 18) * dt;
                    if (Y >= TargetY)
                    {
                        Y = TargetY;
                        if (HomeY <= 0) HomeY = TargetY;
                        if (HomeX <= 0) HomeX = TargetX;
                        BehaviorState = EnemyBehaviorState.Patrol;
                        SwayTimer = Column * 0.55;
                    }
                    return;
                }

                UpdateArcEntry(dt);
                return;
            }

            int tier = aiActive
                ? (AiTier > 0 ? AiTier : EnemyAiCoordinator.GetAiTier(world.CurrentWaveNumber))
                : 0;

            if (aiActive && world != null)
            {
                if (HomeX <= 0) HomeX = TargetX;
                if (HomeY <= 0) HomeY = TargetY;

                // Вылазка-облёт автономна от Командира и замешательства: никогда не прерывается при его гибели
                if (IsSwooping)
                {
                    UpdateSwoopFlight(world, player, dt, tier);
                    UpdateSwoopPreFire(world, player, dt, tier);
                    return;
                }

                if (DisruptTimer > 0)
                {
                    bool inSilencePhase = UpdateDisruptedFlight(world, dt, tier);
                    if (inSilencePhase)
                    {
                        return;
                    }

                    UpdateFiring(world, player, dt, aiActive: true, tier: tier, disruptedSlowdown: true);
                    return;
                }

                if (world.EnemyAi.IsReforming && IsParticipatingInReform)
                {
                    bool canFireDuringReform = UpdateReformFlight(world, dt);
                    if (canFireDuringReform)
                    {
                        UpdateFiring(world, player, dt, aiActive: true, tier: tier, disruptedSlowdown: false);
                    }
                    else if (PreFireTimer > 0)
                    {
                        // Во время телеграфа и первых 0.5 с перелёта Разведчики не стреляют и не «замораживают» заряд
                        CancelPreFire();
                    }
                    return;
                }

                UpdateFormationPatrol(world, dt, tier);
                UpdateFiring(world, player, dt, aiActive: true, tier: tier, disruptedSlowdown: false);
            }
            else
            {
                // Обучение остаётся полностью прежним
                SwayTimer += dt;
                double swaySpeed = 1.35 + (Column % 3) * 0.28;
                double swayAmp = (18 + (Column % 2) * 10) * MoveDir;
                X = BattleWorld.ClampX(TargetX + Math.Sin(SwayTimer * swaySpeed) * swayAmp, Width, 24);
                RotationAngle = 0;
                UpdateFiring(world, player, dt, aiActive: false, tier: 0, disruptedSlowdown: false);
            }
        }

        public override void OnKilled(BattleWorld world)
        {
            if (!IsSquadLeader || world == null)
            {
                return;
            }

            world.EnemyAi.OnSquadLeaderKilled(this, world);
        }

        // Двухфазное замешательство (3.0 с): ~1.0 с пауза огня + разлёт в стороны, затем ~2.0 с плавный возврат и редкий разрозненный огонь
        public void TriggerLeaderDisruption(double fallenLeaderCenterX, double extraCooldownRand = 0.25)
        {
            // Дроны в активной вылазке или на влёте замешательством не затрагиваются
            if (IsSwooping || BehaviorState != EnemyBehaviorState.Patrol)
            {
                return;
            }

            DisruptTimer = EnemyAiCoordinator.ScoutDisruptSeconds;
            PreFireTimer = 0.0;
            _aimLatched = false;
            AimAngleDegrees = 0.0;
            IsParticipatingInReform = false;
            ShootTimer = Math.Max(ShootTimer, EnemyAiCoordinator.ScoutDisruptSilenceSeconds + extraCooldownRand * 0.55);

            double myCenterX = X + Width * 0.5;
            double dir = Math.Abs(myCenterX - fallenLeaderCenterX) > 2.0
                ? Math.Sign(myCenterX - fallenLeaderCenterX)
                : (Column % 2 == 0 ? -1.0 : 1.0);
            DisruptVx = dir * 48.0;
        }

        private void UpdateArcEntry(double dt)
        {
            if (HomeX <= 0) HomeX = TargetX;
            if (HomeY <= 0) HomeY = TargetY;

            if (EntryDuration <= 0.01)
            {
                EntryStartX = X;
                EntryStartY = Y;
                double midX = (X + HomeX) * 0.5;
                double midY = (Y + HomeY) * 0.5;
                double sideBow = (HomeX + Width * 0.5 < GameConfig.VirtualWidth * 0.5) ? -24.0 : 24.0;
                EntryControlX = midX + sideBow;
                EntryControlY = midY + 18.0;
                double dist = Math.Sqrt((HomeX - X) * (HomeX - X) + (HomeY - Y) * (HomeY - Y));
                EntryDuration = Math.Max(0.50, Math.Min(1.35, dist / 155.0));
                EntryProgress = 0.0;
            }

            double prevX = X;
            EntryProgress = Math.Min(1.0, EntryProgress + dt / EntryDuration);

            // Cubic ease-out для мягкого замедления на подлёте к слоту
            double inv = 1.0 - EntryProgress;
            double s = 1.0 - inv * inv * inv;
            double omt = 1.0 - s;

            X = omt * omt * EntryStartX + 2.0 * omt * s * EntryControlX + s * s * HomeX;
            Y = omt * omt * EntryStartY + 2.0 * omt * s * EntryControlY + s * s * HomeY;

            double vx = (X - prevX) / Math.Max(0.001, dt);
            double bankFade = Math.Min(1.0, (1.0 - EntryProgress) * 3.5);
            double desiredRot = Clamp(-vx * 0.14 * bankFade, -EnemyAiCoordinator.ScoutMaxBankDegrees, EnemyAiCoordinator.ScoutMaxBankDegrees);
            RotationAngle += (desiredRot - RotationAngle) * Math.Min(1.0, dt * 10.0);

            if (EntryProgress >= 1.0)
            {
                X = HomeX;
                Y = HomeY;
                TargetX = HomeX;
                TargetY = HomeY;
                RotationAngle = 0.0;
                BehaviorState = EnemyBehaviorState.Patrol;
                SwayTimer = Column * 0.55;
            }
        }

        private bool UpdateDisruptedFlight(BattleWorld world, double dt, int tier)
        {
            DisruptTimer = Math.Max(0.0, DisruptTimer - dt);
            double silenceThreshold = EnemyAiCoordinator.ScoutDisruptSeconds - EnemyAiCoordinator.ScoutDisruptSilenceSeconds;

            if (DisruptTimer > silenceThreshold)
            {
                // Фаза 1 (~1.0 с): короткий разлёт в стороны и пауза огня
                double prevX = X;
                double nextX = BattleWorld.ClampX(X + DisruptVx * dt, Width, 20);
                X = nextX;
                HomeX = BattleWorld.ClampX(HomeX + DisruptVx * dt * 0.45, Width, 26);
                TargetX = HomeX;
                DisruptVx *= Math.Exp(-dt * 2.5);
                ResolveOverlap(world, dt);

                double vx = (X - prevX) / Math.Max(0.001, dt);
                double desiredRot = Clamp(-vx * 0.22, -18.0, 18.0);
                RotationAngle += (desiredRot - RotationAngle) * Math.Min(1.0, dt * 10.0);
                return true;
            }

            // Фаза 2 (~2.0 с): плавный возврат в строй без «зависания», но с редким разрозненным огнём
            DisruptVx *= Math.Exp(-dt * 4.0);
            UpdateFormationPatrol(world, dt, tier);
            return false;
        }

        private bool UpdateReformFlight(BattleWorld world, double dt)
        {
            if (world.EnemyAi.ReformTelegraphTimer > 0)
            {
                // Фаза телеграфа перестроения (~0.35 с): держим строй чисто и не начинаем новые выстрелы
                double sway = Math.Sin(world.EnemyAi.SquadSwayPhase) * EnemyAiCoordinator.ScoutSwayAmplitudePx;
                double descent = world.EnemyAi.GetScoutDescentOffset(true);
                double maxAllowedY = EnemyAiCoordinator.ScoutMaxSafeBottomY - Height;
                double desiredX = BattleWorld.ClampX(HomeX + sway, Width, 20);
                double desiredY = Math.Min(maxAllowedY, HomeY + descent);
                X += (desiredX - X) * Math.Min(1.0, dt * 10.0);
                Y += (desiredY - Y) * Math.Min(1.0, dt * 3.5);
                RotationAngle += (0.0 - RotationAngle) * Math.Min(1.0, dt * 10.0);
                return false;
            }

            double flightDuration = EnemyAiCoordinator.ScoutReformFlightSeconds;
            double u = Clamp(world.EnemyAi.ReformTimer / flightDuration, 0.0, 1.0);
            double smooth = u * u * (3.0 - 2.0 * u);

            HomeX = ReformStartX + (ReformTargetX - ReformStartX) * smooth;
            HomeY = ReformStartY + (ReformTargetY - ReformStartY) * smooth;
            TargetX = HomeX;
            TargetY = HomeY;

            double prevX = X;
            double activeSway = Math.Sin(world.EnemyAi.SquadSwayPhase) * EnemyAiCoordinator.ScoutSwayAmplitudePx;
            double activeDescent = world.EnemyAi.GetScoutDescentOffset(true);
            double maxY = EnemyAiCoordinator.ScoutMaxSafeBottomY - Height;
            double nextDesiredX = BattleWorld.ClampX(HomeX + activeSway, Width, 20);
            double nextDesiredY = Math.Min(maxY, HomeY + activeDescent);

            X += (nextDesiredX - X) * Math.Min(1.0, dt * 12.0);
            Y += (nextDesiredY - Y) * Math.Min(1.0, dt * 12.0);

            if (PreFireTimer > 0)
            {
                UpdateNoseAimRotation(dt);
            }
            else
            {
                double vx = (X - prevX) / Math.Max(0.001, dt);
                double desiredRot = Clamp(-vx * 0.14, -EnemyAiCoordinator.ScoutMaxBankDegrees, EnemyAiCoordinator.ScoutMaxBankDegrees);
                RotationAngle += (desiredRot - RotationAngle) * Math.Min(1.0, dt * 10.0);
            }

            return world.EnemyAi.ReformTimer >= EnemyAiCoordinator.ScoutReformNoFireSeconds;
        }

        private void UpdateSwoopFlight(BattleWorld world, Player player, double dt, int tier)
        {
            SwoopTimer += dt;
            double windup = EnemyAiCoordinator.ScoutSwoopWindupSeconds;
            double duration = SwoopDuration > windup + 0.4
                ? SwoopDuration
                : EnemyAiCoordinator.ScoutSingleArcDurationSeconds;

            if (SwoopTimer < windup)
            {
                // Короткий наклон на крыло перед отрывом от строя (без лишних рамок/обводок)
                double windupRot = -SwoopSide * 15.0;
                RotationAngle += (windupRot - RotationAngle) * Math.Min(1.0, dt * 14.0);
                return;
            }

            double flightElapsed = SwoopTimer - windup;
            double flightDuration = Math.Max(0.5, duration - windup);
            double u = Clamp(flightElapsed / flightDuration, 0.0, 1.0);
            double prevX = X;
            double maxAllowedY = EnemyAiCoordinator.ScoutMaxSwoopBottomY - Height;

            double targetReturnX = ReturnHomeX > 0 ? ReturnHomeX : HomeX;
            double targetReturnY = ReturnHomeY > 0 ? ReturnHomeY : HomeY;

            switch (SwoopKind)
            {
                case ScoutSwoopKind.PairedPincer:
                {
                    double smooth = u * u * (3.0 - 2.0 * u);
                    double arc = Math.Sin(u * Math.PI);
                    double baseX = SwoopStartX + (targetReturnX - SwoopStartX) * smooth;
                    double baseY = SwoopStartY + (targetReturnY - SwoopStartY) * smooth;
                    double dip = Math.Pow(arc, 1.15) * 90.0;
                    double crossSepY = (SwoopSide > 0 ? -6.0 : 6.0) * arc;

                    X = BattleWorld.ClampX(baseX, Width, 20);
                    Y = Math.Min(maxAllowedY, Math.Max(92.0, baseY + dip + crossSepY));

                    if (u >= 0.20 && SwoopShotCount == 0 && PreFireTimer <= 0.0 && player != null && player.IsAlive)
                    {
                        SwoopShotCount = 1;
                        StartPreFire(player, aiActive: true, tier: tier);
                    }
                    break;
                }

                case ScoutSwoopKind.FigureEight:
                {
                    double phase = u * Math.PI * 2.0;
                    double centerX = GameConfig.VirtualWidth * 0.5 - Width * 0.5;
                    double figX = BattleWorld.ClampX(centerX + Math.Sin(phase) * SwoopSide * 128.0, Width, 20);
                    double figY = Math.Min(maxAllowedY, Math.Max(135.0, 196.0 + Math.Sin(phase * 2.0) * 44.0));

                    double nextX;
                    double nextY;
                    if (u < 0.18)
                    {
                        double k = SmoothStep(u / 0.18);
                        nextX = SwoopStartX + (figX - SwoopStartX) * k;
                        nextY = SwoopStartY + (figY - SwoopStartY) * k;
                    }
                    else if (u > 0.82)
                    {
                        double k = SmoothStep((u - 0.82) / 0.18);
                        nextX = figX + (targetReturnX - figX) * k;
                        nextY = figY + (targetReturnY - figY) * k;
                    }
                    else
                    {
                        nextX = figX;
                        nextY = figY;
                    }

                    X = BattleWorld.ClampX(nextX, Width, 20);
                    Y = Math.Min(maxAllowedY, Math.Max(92.0, nextY));

                    if (u >= 0.28 && SwoopShotCount == 0 && PreFireTimer <= 0.0 && player != null && player.IsAlive)
                    {
                        SwoopShotCount = 1;
                        StartPreFire(player, aiActive: true, tier: tier);
                    }
                    else if (u >= 0.68 && SwoopShotCount == 1 && PreFireTimer <= 0.0 && player != null && player.IsAlive)
                    {
                        SwoopShotCount = 2;
                        StartPreFire(player, aiActive: true, tier: tier);
                    }
                    break;
                }

                default: // ScoutSwoopKind.SingleArc
                {
                    double arc = Math.Sin(u * Math.PI);
                    double baseX = SwoopStartX + (targetReturnX - SwoopStartX) * u;
                    double baseY = SwoopStartY + (targetReturnY - SwoopStartY) * u;

                    X = BattleWorld.ClampX(baseX + arc * SwoopSide * 86.0, Width, 20);
                    Y = Math.Min(maxAllowedY, Math.Max(92.0, baseY + Math.Pow(arc, 1.2) * 84.0));

                    if (u >= 0.42 && SwoopShotCount == 0 && PreFireTimer <= 0.0 && player != null && player.IsAlive)
                    {
                        SwoopShotCount = 1;
                        StartPreFire(player, aiActive: true, tier: tier);
                    }
                    break;
                }
            }

            if (PreFireTimer > 0)
            {
                UpdateNoseAimRotation(dt);
            }
            else
            {
                double vx = (X - prevX) / Math.Max(0.001, dt);
                double desiredRot = Clamp(-vx * 0.14, -EnemyAiCoordinator.ScoutMaxBankDegrees, EnemyAiCoordinator.ScoutMaxBankDegrees);
                RotationAngle += (desiredRot - RotationAngle) * Math.Min(1.0, dt * 10.0);
            }

            if (u >= 1.0)
            {
                world.EnemyAi.ResolveReturnSlot(this, world, out double finalHomeX, out double finalHomeY);
                HomeX = finalHomeX;
                HomeY = finalHomeY;
                TargetX = finalHomeX;
                TargetY = finalHomeY;
                SwoopKind = ScoutSwoopKind.None;
                SwoopTimer = 0.0;
                SwoopShotCount = 0;
                SwoopPairId = 0;
                ReturnHomeX = finalHomeX;
                ReturnHomeY = finalHomeY;
                RotationAngle = 0.0;
            }
        }

        private void UpdateSwoopPreFire(BattleWorld world, Player player, double dt, int tier)
        {
            if (PreFireTimer <= 0)
            {
                return;
            }

            if (!_aimLatched)
            {
                LatchAimAngle(player, aiActive: true, tier: tier);
            }

            UpdateNoseAimRotation(dt);
            PreFireTimer = Math.Max(0.0, PreFireTimer - dt);
            if (PreFireTimer <= 0.0)
            {
                FirePlasma(world, player, aiActive: true, tier: tier, disruptedSlowdown: false);
            }
        }

        private void UpdateFormationPatrol(BattleWorld world, double dt, int tier)
        {
            ResolveOverlap(world, dt);

            TargetX += (HomeX - TargetX) * Math.Min(1.0, dt * 3.0);

            // Вертикальное «дыхание» (waveBreath) полностью убрано — остаётся ровный синхронный строй
            double descent = world.EnemyAi.GetScoutDescentOffset(true);
            double maxAllowedY = EnemyAiCoordinator.ScoutMaxSafeBottomY - Height;
            double desiredY = Math.Min(maxAllowedY, HomeY + descent);
            Y += (desiredY - Y) * Math.Min(1.0, dt * 3.2);

            double sway = Math.Sin(world.EnemyAi.SquadSwayPhase) * EnemyAiCoordinator.ScoutSwayAmplitudePx;
            double desiredX = BattleWorld.ClampX(TargetX + sway, Width, 20);
            X += (desiredX - X) * Math.Min(1.0, dt * 10.0);

            if (PreFireTimer > 0)
            {
                UpdateNoseAimRotation(dt);
            }
            else
            {
                RotationAngle += (0.0 - RotationAngle) * Math.Min(1.0, dt * 8.0);
            }
        }

        private void UpdateFiring(BattleWorld world, Player player, double dt, bool aiActive, int tier, bool disruptedSlowdown)
        {
            if (PreFireTimer > 0)
            {
                if (aiActive && !_aimLatched)
                {
                    LatchAimAngle(player, aiActive: true, tier: tier);
                }

                if (aiActive)
                {
                    UpdateNoseAimRotation(dt);
                }

                PreFireTimer = Math.Max(0.0, PreFireTimer - dt);
                if (PreFireTimer <= 0.0)
                {
                    FirePlasma(world, player, aiActive, tier, disruptedSlowdown);
                }
                return;
            }

            ShootTimer -= dt;
            if (ShootTimer <= 0 && player != null && player.IsAlive)
            {
                if (!aiActive || world == null || world.EnemyAi.TryReserveScoutShotWindow(tier))
                {
                    StartPreFire(player, aiActive, tier);
                }
                else
                {
                    ShootTimer = 0.14 + world.Rng.NextDouble() * 0.12;
                }
            }
        }

        private void StartPreFire(Player player, bool aiActive, int tier)
        {
            PreFireTimer = EnemyAiCoordinator.ScoutPreFireSeconds;
            LatchAimAngle(player, aiActive, tier);
        }

        private void LatchAimAngle(Player player, bool aiActive, int tier)
        {
            _aimLatched = true;
            if (!aiActive || player == null || !player.IsAlive)
            {
                AimAngleDegrees = 0.0;
                return;
            }

            if (SwoopKind == ScoutSwoopKind.PairedPincer)
            {
                AimAngleDegrees = EnemyAiCoordinator.ComputePairedPincerAimDegrees(this, player, tier);
            }
            else
            {
                AimAngleDegrees = EnemyAiCoordinator.ComputeScoutAimDegrees(this, player, tier);
            }
        }

        private void UpdateNoseAimRotation(double dt)
        {
            // В экранных координатах (нос смотрит вниз по +Y) поворот к цели справа (+AimAngleDegrees) имеет знак «минус»
            double targetRot = -AimAngleDegrees;
            RotationAngle += (targetRot - RotationAngle) * Math.Min(1.0, dt * 18.0);
        }

        private void ResolveOverlap(BattleWorld world, double dt)
        {
            double minHomeX = 30.0;
            double maxHomeX = GameConfig.VirtualWidth - 30.0 - Width;

            for (int i = 0; i < world.Enemies.Count; i++)
            {
                if (!(world.Enemies[i] is ScoutEnemy other) || !other.IsAlive || other == this)
                {
                    continue;
                }

                if (other.BehaviorState != EnemyBehaviorState.Patrol || other.IsLoopFlyer || other.IsSwooping)
                {
                    continue;
                }

                double dy = Math.Abs(other.Y - Y);
                if (dy >= MinVerticalOverlapZone)
                {
                    continue;
                }

                double otherHomeX = other.HomeX > 0 ? other.HomeX : other.TargetX;
                double dx = HomeX - otherHomeX;
                double absDx = Math.Abs(dx);
                if (absDx >= MinHorizontalSpacing)
                {
                    continue;
                }

                double dir = absDx > 0.5
                    ? Math.Sign(dx)
                    : (Column >= other.Column ? 1.0 : -1.0);

                double push = (MinHorizontalSpacing - absDx) * Math.Min(1.0, dt * 3.5);
                HomeX = Math.Max(minHomeX, Math.Min(maxHomeX, HomeX + dir * push));
            }
        }

        private void FirePlasma(BattleWorld world, Player player, bool aiActive, int tier, bool disruptedSlowdown)
        {
            var cfg = BalanceService.Current.Config.Enemies.Scout;
            double nextCooldown = ComputeNextShootCooldown(world, cfg, aiActive, tier);
            if (disruptedSlowdown)
            {
                nextCooldown *= EnemyAiCoordinator.ScoutDisruptCooldownMultiplier;
            }
            else if (aiActive && world != null && world.EnemyAi.WaveHasLeader)
            {
                // При живом Командире фоновый огонь чуть спокойнее, чтобы чётко читались командные волны выстрелов
                nextCooldown *= EnemyAiCoordinator.ScoutLeaderBackgroundCooldownMultiplier;
            }

            ShootTimer = nextCooldown;

            if (player == null || !player.IsAlive)
            {
                _aimLatched = false;
                AimAngleDegrees = 0.0;
                return;
            }

            double bx = X + Width * 0.5 - 3;
            double by = Y + Height;
            double vx = 0;
            double vy = cfg.BulletSpeed;

            if (aiActive)
            {
                // Для парных «клещей» пересчитываем угол в момент вылета пули, чтобы смещение за 0.20 с PreFire не сужало коридор < 76 px
                double deg = SwoopKind == ScoutSwoopKind.PairedPincer
                    ? EnemyAiCoordinator.ComputePairedPincerAimDegrees(this, player, tier)
                    : (_aimLatched
                        ? AimAngleDegrees
                        : EnemyAiCoordinator.ComputeScoutAimDegrees(this, player, tier));

                if (Math.Abs(deg) > 0.01)
                {
                    double rad = deg * (Math.PI / 180.0);
                    vx = Math.Sin(rad) * cfg.BulletSpeed;
                    vy = Math.Cos(rad) * cfg.BulletSpeed;
                }
            }

            _aimLatched = false;
            AimAngleDegrees = 0.0;
            world?.AddBullet(new Bullet(bx, by, 6, 11, vy, false, vx, cfg.BulletDamage, BulletKind.EnemyPlasma));
        }

        private static double ComputeNextShootCooldown(BattleWorld world, ScoutBalance cfg, bool aiActive, int tier)
        {
            double rand = world != null ? world.Rng.NextDouble() : 0.5;
            if (!aiActive)
            {
                return cfg.ShootMinSeconds + rand * cfg.ShootRandomExtraSeconds;
            }

            switch (tier)
            {
                case 4:
                    return (cfg.ShootMinSeconds * 0.80) + rand * (cfg.ShootRandomExtraSeconds * 0.65);
                case 3:
                    return (cfg.ShootMinSeconds * 0.88) + rand * (cfg.ShootRandomExtraSeconds * 0.75);
                case 2:
                    return (cfg.ShootMinSeconds * 0.94) + rand * (cfg.ShootRandomExtraSeconds * 0.88);
                default:
                    return cfg.ShootMinSeconds + rand * cfg.ShootRandomExtraSeconds;
            }
        }

        private static double SmoothStep(double t)
        {
            double c = Clamp(t, 0.0, 1.0);
            return c * c * (3.0 - 2.0 * c);
        }

        private static double Clamp(double value, double min, double max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
