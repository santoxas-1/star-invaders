namespace SpaceInvaders.Models
{
    // Параметры игрового баланса и константы виртуального поля
    public class GameConfig
    {
        // Текущая версия игры (обновляется после каждой пользовательской правки)
        public const string AppVersion = "0.6033";
        public const string ControlSchemeKey = "control.scheme";
        public const string ControlSchemeTouch = "touch";
        public const string ControlSchemeButtons = "buttons";

        // Временный флаг для тестов ИИ: использовать полный «Авангард» (2 пушки) и в бесконечном режиме
        public const bool UseVanguardInEndlessForTests = true;

        // Размеры виртуального экрана (адаптивные под экран телефона)
        public const double VirtualWidth = 360;
        public static double VirtualHeight { get; set; } = 640;

        // Размеры корабля игрока (пропорции под спрайт Ship_v1 590x422)
        public const double PlayerWidth = 62;
        public const double PlayerHeight = 44.3;
        public const double PlayerStartY = 480;
        public const double PlayerMinY = 168;
        public const double PlayerBaseSpeed = 195;
        public const double PlayerBaseAcceleration = 1350;

        // Множители маневровых двигателей для 5 уровней прокачки в ангаре (читаются из ships_and_weapons.json)
        public static double GetEngineUpgradeMultiplier(int level)
        {
            var mults = Services.BalanceService.Current.Config.ShipsAndWeapons.EngineMultipliers;
            if (mults != null && mults.Count >= 5)
            {
                int idx = level - 1;
                if (idx < 0) idx = 0;
                else if (idx >= mults.Count) idx = mults.Count - 1;
                return mults[idx];
            }

            switch (level)
            {
                case 2: return 1.10;
                case 3: return 1.20;
                case 4: return 1.30;
                case 5: return 1.45;
                default: return 1.00;
            }
        }
    }
}
