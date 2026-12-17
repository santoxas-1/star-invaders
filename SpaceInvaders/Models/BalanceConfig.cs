using System.Collections.Generic;
using System.Runtime.Serialization;

namespace SpaceInvaders.Models
{
    // Корневая модель всего игрового баланса, загружаемая из Resources/Balance/*.json
    public class GameBalanceConfig
    {
        public TimingsBalance Timings { get; set; } = new TimingsBalance();
        public ShipsAndWeaponsBalance ShipsAndWeapons { get; set; } = new ShipsAndWeaponsBalance();
        public EnemiesAndBossesBalance Enemies { get; set; } = new EnemiesAndBossesBalance();
        public WavesAndDropsBalance Waves { get; set; } = new WavesAndDropsBalance();
        public EconomyBalance Economy { get; set; } = new EconomyBalance();
    }

    [DataContract]
    public class TimingsBalance
    {
        [DataMember(Name = "dialogCharsPerSecond")] public double DialogCharsPerSecond { get; set; } = 38.0;
        [DataMember(Name = "introDialogCharsPerSecond")] public double IntroDialogCharsPerSecond { get; set; } = 46.0;
        [DataMember(Name = "introNextButtonDelaySeconds")] public double IntroNextButtonDelaySeconds { get; set; } = 0.60;
        [DataMember(Name = "dialogHoldSeconds")] public double DialogHoldSeconds { get; set; } = 5.5;
        [DataMember(Name = "quietGapSeconds")] public double QuietGapSeconds { get; set; } = 3.0;
        [DataMember(Name = "flightPromptHoldSeconds")] public double FlightPromptHoldSeconds { get; set; } = 3.6;
        [DataMember(Name = "hudExplainHoldSeconds")] public double HudExplainHoldSeconds { get; set; } = 2.5;
        [DataMember(Name = "asteroidWarningGapSeconds")] public double AsteroidWarningGapSeconds { get; set; } = 2.0;
        [DataMember(Name = "rockBrokenHoldSeconds")] public double RockBrokenHoldSeconds { get; set; } = 3.5;
        [DataMember(Name = "wave1ClearedDelaySeconds")] public double Wave1ClearedDelaySeconds { get; set; } = 3.5;
        [DataMember(Name = "wave2ClearedHoldSeconds")] public double Wave2ClearedHoldSeconds { get; set; } = 4.5;
        [DataMember(Name = "wave2ClearedGapSeconds")] public double Wave2ClearedGapSeconds { get; set; } = 1.5;
        [DataMember(Name = "arrivalDurationSeconds")] public double ArrivalDurationSeconds { get; set; } = 1.30;
        [DataMember(Name = "arrivalOvershootOffsetY")] public double ArrivalOvershootOffsetY { get; set; } = 58.0;
        [DataMember(Name = "countdownStepDurationSeconds")] public double CountdownStepDurationSeconds { get; set; } = 0.75;
        [DataMember(Name = "shieldRegenDelaySeconds")] public double ShieldRegenDelaySeconds { get; set; } = 2.5;
        [DataMember(Name = "shieldRegenRatePerSecond")] public double ShieldRegenRatePerSecond { get; set; } = 30.0;
        [DataMember(Name = "playerInvulnSeconds")] public double PlayerInvulnSeconds { get; set; } = 0.40;
        [DataMember(Name = "flightCheckMinDistance")] public double FlightCheckMinDistance { get; set; } = 65.0;
        [DataMember(Name = "flightCheckMinSeconds")] public double FlightCheckMinSeconds { get; set; } = 2.2;
        [DataMember(Name = "bossCoreChargeSeconds")] public double BossCoreChargeSeconds { get; set; } = 4.0;
        [DataMember(Name = "bossEmpBeamSeconds")] public double BossEmpBeamSeconds { get; set; } = 0.75;
        [DataMember(Name = "bossEmpScreenShakeSeconds")] public double BossEmpScreenShakeSeconds { get; set; } = 0.60;
        [DataMember(Name = "bossEmpPostHitHoldSeconds")] public double BossEmpPostHitHoldSeconds { get; set; } = 2.0;
        [DataMember(Name = "bossEmpPostHitGapSeconds")] public double BossEmpPostHitGapSeconds { get; set; } = 1.2;
        [DataMember(Name = "hyperjumpDurationSeconds")] public double HyperjumpDurationSeconds { get; set; } = 3.0;
        [DataMember(Name = "arcadeWaveDelaySeconds")] public double ArcadeWaveDelaySeconds { get; set; } = 1.2;
    }

    [DataContract]
    public class ShipProfileBalance
    {
        [DataMember(Name = "name")] public string Name { get; set; }
        [DataMember(Name = "sprite")] public string Sprite { get; set; }
        [DataMember(Name = "maxHp")] public double MaxHp { get; set; } = 100.0;
        [DataMember(Name = "maxShield")] public double MaxShield { get; set; } = 100.0;
        [DataMember(Name = "engineUpgradeLevel")] public int EngineUpgradeLevel { get; set; } = 1;
        [DataMember(Name = "baseSpeed")] public double BaseSpeed { get; set; } = 195.0;
        [DataMember(Name = "baseAcceleration")] public double BaseAcceleration { get; set; } = 1350.0;
        [DataMember(Name = "fireCooldownSeconds")] public double FireCooldownSeconds { get; set; } = 0.3125;
        [DataMember(Name = "bulletDamage")] public double BulletDamage { get; set; } = 9.45;
        [DataMember(Name = "bulletSpeed")] public double BulletSpeed { get; set; } = -420.0;
        [DataMember(Name = "bulletWidth")] public double BulletWidth { get; set; } = 4.0;
        [DataMember(Name = "bulletHeight")] public double BulletHeight { get; set; } = 14.0;
        [DataMember(Name = "barrels")] public int Barrels { get; set; } = 1;
    }

    [DataContract]
    public class ShipsAndWeaponsBalance
    {
        [DataMember(Name = "vanguard")] public ShipProfileBalance Vanguard { get; set; } = new ShipProfileBalance
        {
            Name = "Прототип «Авангард»",
            Sprite = "SpaceInvaders.Resources.Images.player_ship_2.png",
            MaxHp = 100.0,
            MaxShield = 100.0,
            EngineUpgradeLevel = 3,
            BaseSpeed = 195.0,
            BaseAcceleration = 1350.0,
            FireCooldownSeconds = 0.1719,
            BulletDamage = 9.45,
            BulletSpeed = -460.0,
            BulletWidth = 3.2,
            BulletHeight = 14.0,
            Barrels = 2
        };

        [DataMember(Name = "swift1")] public ShipProfileBalance Swift1 { get; set; } = new ShipProfileBalance
        {
            Name = "«Стриж-1»",
            Sprite = "SpaceInvaders.Resources.Images.player_ship_1.png",
            MaxHp = 100.0,
            MaxShield = 50.0,
            EngineUpgradeLevel = 1,
            BaseSpeed = 195.0,
            BaseAcceleration = 1350.0,
            FireCooldownSeconds = 0.3125,
            BulletDamage = 9.45,
            BulletSpeed = -420.0,
            BulletWidth = 4.0,
            BulletHeight = 14.0,
            Barrels = 1
        };

        [DataMember(Name = "engineMultipliers")] public List<double> EngineMultipliers { get; set; } = new List<double> { 1.00, 1.10, 1.20, 1.30, 1.45 };
    }

    [DataContract]
    public class AsteroidLargeBalance
    {
        [DataMember(Name = "hp")] public double Hp { get; set; } = 125.0;
        [DataMember(Name = "points")] public int Points { get; set; } = 50;
        [DataMember(Name = "ramDamage")] public double RamDamage { get; set; } = 20.0;
        [DataMember(Name = "selfRamDamage")] public double SelfRamDamage { get; set; } = 25.0;
        [DataMember(Name = "minShards")] public int MinShards { get; set; } = 2;
        [DataMember(Name = "maxShards")] public int MaxShards { get; set; } = 4;
    }

    [DataContract]
    public class AsteroidSmallBalance
    {
        [DataMember(Name = "hp")] public double Hp { get; set; } = 45.0;
        [DataMember(Name = "points")] public int Points { get; set; } = 20;
        [DataMember(Name = "ramDamage")] public double RamDamage { get; set; } = 15.0;
    }

    [DataContract]
    public class ScoutBalance
    {
        [DataMember(Name = "hp")] public double Hp { get; set; } = 60.0;
        [DataMember(Name = "points")] public int Points { get; set; } = 20;
        [DataMember(Name = "width")] public double Width { get; set; } = 36.0;
        [DataMember(Name = "height")] public double Height { get; set; } = 34.0;
        [DataMember(Name = "bulletSpeed")] public double BulletSpeed { get; set; } = 165.0;
        [DataMember(Name = "bulletDamage")] public double BulletDamage { get; set; } = 25.0;
        [DataMember(Name = "shootMinSeconds")] public double ShootMinSeconds { get; set; } = 1.85;
        [DataMember(Name = "shootRandomExtraSeconds")] public double ShootRandomExtraSeconds { get; set; } = 1.10;
    }

    [DataContract]
    public class DiverBalance
    {
        [DataMember(Name = "hp")] public double Hp { get; set; } = 50.0;
        [DataMember(Name = "points")] public int Points { get; set; } = 35;
        [DataMember(Name = "width")] public double Width { get; set; } = 28.0;
        [DataMember(Name = "height")] public double Height { get; set; } = 42.0;
        [DataMember(Name = "telegraphSeconds")] public double TelegraphSeconds { get; set; } = 0.85;
        [DataMember(Name = "diveBaseSpeed")] public double DiveBaseSpeed { get; set; } = 268.0;
        [DataMember(Name = "diveColumnBonusSpeed")] public double DiveColumnBonusSpeed { get; set; } = 20.0;
        [DataMember(Name = "ramDamage")] public double RamDamage { get; set; } = 35.0;
    }

    [DataContract]
    public class HamsterHopperBalance
    {
        [DataMember(Name = "hp")] public double Hp { get; set; } = 80.0;
        [DataMember(Name = "points")] public int Points { get; set; } = 55;
        [DataMember(Name = "width")] public double Width { get; set; } = 44.0;
        [DataMember(Name = "height")] public double Height { get; set; } = 42.0;
        [DataMember(Name = "firstHamsterLayer")] public int FirstHamsterLayer { get; set; } = 7;
        [DataMember(Name = "spawnChanceLaterWaves")] public double SpawnChanceLaterWaves { get; set; } = 0.35;
        [DataMember(Name = "pelmeniDamage")] public double PelmeniDamage { get; set; } = 20.0;
        [DataMember(Name = "pelmeniFlightSeconds")] public double PelmeniFlightSeconds { get; set; } = 1.3;
        [DataMember(Name = "lobGravity")] public double LobGravity { get; set; } = 620.0;
        [DataMember(Name = "pelmeniWidth")] public double PelmeniWidth { get; set; } = 14.0;
        [DataMember(Name = "pelmeniHeight")] public double PelmeniHeight { get; set; } = 12.0;
        [DataMember(Name = "perchMinY")] public double PerchMinY { get; set; } = 120.0;
        [DataMember(Name = "perchMaxY")] public double PerchMaxY { get; set; } = 162.0;
        [DataMember(Name = "enterSpeed")] public double EnterSpeed { get; set; } = 150.0;
        [DataMember(Name = "hopDurationSeconds")] public double HopDurationSeconds { get; set; } = 0.9;
        [DataMember(Name = "hopArcHeight")] public double HopArcHeight { get; set; } = 48.0;
        [DataMember(Name = "perchPauseSeconds")] public double PerchPauseSeconds { get; set; } = 0.75;
        [DataMember(Name = "attackWindupSeconds")] public double AttackWindupSeconds { get; set; } = 0.45;
        [DataMember(Name = "normalAttacksBeforeTheft")] public int NormalAttacksBeforeTheft { get; set; } = 1;
        [DataMember(Name = "stealTokens")] public int StealTokens { get; set; } = 20;
        [DataMember(Name = "fleeSeconds")] public double FleeSeconds { get; set; } = 2.6;
        [DataMember(Name = "fleeHopDurationSeconds")] public double FleeHopDurationSeconds { get; set; } = 0.55;
    }

    [DataContract]
    public class MatryonaBossBalance
    {
        [DataMember(Name = "hp")] public double Hp { get; set; } = 2500.0;
        [DataMember(Name = "points")] public int Points { get; set; } = 500;
        [DataMember(Name = "width")] public double Width { get; set; } = 132.0;
        [DataMember(Name = "height")] public double Height { get; set; } = 148.0;
        [DataMember(Name = "bossLayer")] public int BossLayer { get; set; } = 12;
        [DataMember(Name = "perchY")] public double PerchY { get; set; } = 72.0;
        [DataMember(Name = "perchMarginX")] public double PerchMarginX { get; set; } = 22.0;
        [DataMember(Name = "enterSpeed")] public double EnterSpeed { get; set; } = 120.0;
        [DataMember(Name = "firstThrowDelaySeconds")] public double FirstThrowDelaySeconds { get; set; } = 1.05;
        [DataMember(Name = "phase2HpRatio")] public double Phase2HpRatio { get; set; } = 0.55;
        [DataMember(Name = "phase1JumpDwellSeconds")] public double Phase1JumpDwellSeconds { get; set; } = 1.25;
        [DataMember(Name = "phase2JumpDwellSeconds")] public double Phase2JumpDwellSeconds { get; set; } = 0.85;
        [DataMember(Name = "jumpDurationSeconds")] public double JumpDurationSeconds { get; set; } = 0.85;
        [DataMember(Name = "jumpArcHeight")] public double JumpArcHeight { get; set; } = 44.0;
        [DataMember(Name = "phase1ThrowIntervalSeconds")] public double Phase1ThrowIntervalSeconds { get; set; } = 2.1;
        [DataMember(Name = "phase2ThrowIntervalSeconds")] public double Phase2ThrowIntervalSeconds { get; set; } = 1.35;
        [DataMember(Name = "phase2FirstThrowDelaySeconds")] public double Phase2FirstThrowDelaySeconds { get; set; } = 0.95;
        [DataMember(Name = "bigPelmeniWidth")] public double BigPelmeniWidth { get; set; } = 28.0;
        [DataMember(Name = "bigPelmeniHeight")] public double BigPelmeniHeight { get; set; } = 24.0;
        [DataMember(Name = "bigPelmeniHp")] public double BigPelmeniHp { get; set; } = 24.0;
        [DataMember(Name = "bigPelmeniDamage")] public double BigPelmeniDamage { get; set; } = 26.0;
        [DataMember(Name = "bigPelmeniFlightSeconds")] public double BigPelmeniFlightSeconds { get; set; } = 1.4;
        [DataMember(Name = "bigPelmeniGravity")] public double BigPelmeniGravity { get; set; } = 620.0;
        [DataMember(Name = "smallPelmeniCount")] public int SmallPelmeniCount { get; set; } = 3;
        [DataMember(Name = "smallPelmeniWidth")] public double SmallPelmeniWidth { get; set; } = 14.0;
        [DataMember(Name = "smallPelmeniHeight")] public double SmallPelmeniHeight { get; set; } = 12.0;
        [DataMember(Name = "smallPelmeniDamage")] public double SmallPelmeniDamage { get; set; } = 16.0;
        [DataMember(Name = "smallPelmeniGravity")] public double SmallPelmeniGravity { get; set; } = 260.0;
        [DataMember(Name = "smallPelmeniFanVelocityX")] public double SmallPelmeniFanVelocityX { get; set; } = 82.0;
        [DataMember(Name = "smallPelmeniLaunchVelocityY")] public double SmallPelmeniLaunchVelocityY { get; set; } = 48.0;
        [DataMember(Name = "smallPelmeniCenterExtraVelocityY")] public double SmallPelmeniCenterExtraVelocityY { get; set; } = 28.0;
        [DataMember(Name = "smallPelmeniLifetimeSeconds")] public double SmallPelmeniLifetimeSeconds { get; set; } = 2.0;
        [DataMember(Name = "summonCount")] public int SummonCount { get; set; } = 2;
        [DataMember(Name = "summonWidth")] public double SummonWidth { get; set; } = 34.0;
        [DataMember(Name = "summonHeight")] public double SummonHeight { get; set; } = 32.0;
        [DataMember(Name = "summonHp")] public double SummonHp { get; set; } = 40.0;
        [DataMember(Name = "summonPoints")] public int SummonPoints { get; set; } = 30;
        [DataMember(Name = "summonPelmeniDamage")] public double SummonPelmeniDamage { get; set; } = 14.0;
    }

    [DataContract]
    public class TutorialBossBalance
    {
        [DataMember(Name = "hp")] public double Hp { get; set; } = 3000.0;
        [DataMember(Name = "points")] public int Points { get; set; } = 500;
        [DataMember(Name = "width")] public double Width { get; set; } = 94.0;
        [DataMember(Name = "height")] public double Height { get; set; } = 115.0;
        [DataMember(Name = "targetY")] public double TargetY { get; set; } = 158.0;
        [DataMember(Name = "phase2HpRatio")] public double Phase2HpRatio { get; set; } = 0.6667;
        [DataMember(Name = "phase3HpThreshold")] public double Phase3HpThreshold { get; set; } = 900.0;
        [DataMember(Name = "phase1Speed")] public double Phase1Speed { get; set; } = 74.0;
        [DataMember(Name = "phase2Speed")] public double Phase2Speed { get; set; } = 96.0;
        [DataMember(Name = "phase1ShootCooldown")] public double Phase1ShootCooldown { get; set; } = 1.55;
        [DataMember(Name = "phase2ShootCooldown")] public double Phase2ShootCooldown { get; set; } = 1.22;
        [DataMember(Name = "phase1TelegraphWindow")] public double Phase1TelegraphWindow { get; set; } = 0.55;
        [DataMember(Name = "phase2TelegraphWindow")] public double Phase2TelegraphWindow { get; set; } = 0.50;
        [DataMember(Name = "phase1FanSpeed")] public double Phase1FanSpeed { get; set; } = 180.0;
        [DataMember(Name = "phase1FanDamage")] public double Phase1FanDamage { get; set; } = 24.0;
        [DataMember(Name = "phase1AimedSpeed")] public double Phase1AimedSpeed { get; set; } = 200.0;
        [DataMember(Name = "phase1AimedDamage")] public double Phase1AimedDamage { get; set; } = 22.0;
        [DataMember(Name = "phase2AimedSpeed")] public double Phase2AimedSpeed { get; set; } = 218.0;
        [DataMember(Name = "phase2FanSpeed")] public double Phase2FanSpeed { get; set; } = 185.0;
        [DataMember(Name = "phase2Damage")] public double Phase2Damage { get; set; } = 22.0;
        [DataMember(Name = "empRemainHpCap")] public double EmpRemainHpCap { get; set; } = 18.0;
    }

    [DataContract]
    public class EnemiesAndBossesBalance
    {
        [DataMember(Name = "asteroidLarge")] public AsteroidLargeBalance AsteroidLarge { get; set; } = new AsteroidLargeBalance();
        [DataMember(Name = "asteroidSmall")] public AsteroidSmallBalance AsteroidSmall { get; set; } = new AsteroidSmallBalance();
        [DataMember(Name = "scout")] public ScoutBalance Scout { get; set; } = new ScoutBalance();
        [DataMember(Name = "diver")] public DiverBalance Diver { get; set; } = new DiverBalance();
        [DataMember(Name = "tutorialBoss")] public TutorialBossBalance TutorialBoss { get; set; } = new TutorialBossBalance();
        [DataMember(Name = "hamsterHopper")] public HamsterHopperBalance HamsterHopper { get; set; } = new HamsterHopperBalance();
        [DataMember(Name = "matryonaBoss")] public MatryonaBossBalance MatryonaBoss { get; set; } = new MatryonaBossBalance();
    }

    [DataContract]
    public class TutorialWavesBalance
    {
        [DataMember(Name = "wave1InitialCount")] public int Wave1InitialCount { get; set; } = 4;
        [DataMember(Name = "wave2InitialCount")] public int Wave2InitialCount { get; set; } = 4;
        [DataMember(Name = "reinforcementKilledRatio")] public double ReinforcementKilledRatio { get; set; } = 0.70;
    }

    [DataContract]
    public class ArcadeWavesBalance
    {
        [DataMember(Name = "baseScouts")] public int BaseScouts { get; set; } = 3;
        [DataMember(Name = "maxScouts")] public int MaxScouts { get; set; } = 6;
        [DataMember(Name = "scoutBaseHp")] public double ScoutBaseHp { get; set; } = 40.0;
        [DataMember(Name = "scoutHpPerTwoWaves")] public double ScoutHpPerTwoWaves { get; set; } = 10.0;
        [DataMember(Name = "scoutPoints")] public int ScoutPoints { get; set; } = 25;
        [DataMember(Name = "diverStartWave")] public int DiverStartWave { get; set; } = 2;
        [DataMember(Name = "maxDivers")] public int MaxDivers { get; set; } = 3;
        [DataMember(Name = "diverHp")] public double DiverHp { get; set; } = 40.0;
        [DataMember(Name = "diverPoints")] public int DiverPoints { get; set; } = 40;
    }

    [DataContract]
    public class PlannedDropBalance
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "name")] public string Name { get; set; }
        [DataMember(Name = "source")] public string Source { get; set; }
        [DataMember(Name = "chancePercent")] public double ChancePercent { get; set; }
        [DataMember(Name = "amount")] public string Amount { get; set; }
    }

    [DataContract]
    public class WavesAndDropsBalance
    {
        [DataMember(Name = "tutorial")] public TutorialWavesBalance Tutorial { get; set; } = new TutorialWavesBalance();
        [DataMember(Name = "arcade")] public ArcadeWavesBalance Arcade { get; set; } = new ArcadeWavesBalance();
        [DataMember(Name = "plannedDrops")] public List<PlannedDropBalance> PlannedDrops { get; set; } = new List<PlannedDropBalance>();
    }

    [DataContract]
    public class PlannedRewardsBalance
    {
        [DataMember(Name = "tutorialCompletionCredits")] public int TutorialCompletionCredits { get; set; }
        [DataMember(Name = "arcadeWaveClearBaseCredits")] public int ArcadeWaveClearBaseCredits { get; set; } = 40;
        [DataMember(Name = "arcadeWaveBonusPerWave")] public int ArcadeWaveBonusPerWave { get; set; } = 15;
        [DataMember(Name = "bossKillCredits")] public int BossKillCredits { get; set; } = 250;
    }

    [DataContract]
    public class PlannedUpgradeBalance
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "name")] public string Name { get; set; }
        [DataMember(Name = "levels")] public List<string> Levels { get; set; } = new List<string>();
        [DataMember(Name = "prices")] public List<int> Prices { get; set; } = new List<int>();
        [DataMember(Name = "unit")] public string Unit { get; set; }
    }

    [DataContract]
    public class PlannedShopItemBalance
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "name")] public string Name { get; set; }
        [DataMember(Name = "price")] public int Price { get; set; }
        [DataMember(Name = "note")] public string Note { get; set; }
    }

    [DataContract]
    public class EconomyBalance
    {
        [DataMember(Name = "plannedRewards")] public PlannedRewardsBalance PlannedRewards { get; set; } = new PlannedRewardsBalance();
        [DataMember(Name = "plannedUpgrades")] public List<PlannedUpgradeBalance> PlannedUpgrades { get; set; } = new List<PlannedUpgradeBalance>();
        [DataMember(Name = "plannedShopItems")] public List<PlannedShopItemBalance> PlannedShopItems { get; set; } = new List<PlannedShopItemBalance>();
    }
}
