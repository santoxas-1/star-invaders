namespace SpaceInvaders.Rendering.Game
{
    // Геометрия капсулы счётчика боевого HUD (жетоны и очки) в виртуальных единицах канваса:
    // единая точка правды, чтобы Skia-капсула жетонов и Xamarin-плашка очков совпадали по виду
    public static class HudCapsuleMetrics
    {
        public const float Height = 26f;
        public const float Radius = 9f;
        public const float BorderWidth = 1f;
        public const float TextSize = 11.2f;
        public const float MinWidth = 48f;
        public const float BaseWidth = 24f;
        public const float CharWidth = 6.8f;
        public const float TopOffset = 13f;
    }
}
