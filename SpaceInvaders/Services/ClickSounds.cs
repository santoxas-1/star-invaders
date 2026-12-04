using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Единая точка входа для звуков нажатия: проверяет настройку и находит плеер платформы
    public static class ClickSounds
    {
        public static void Play(ClickSoundKind kind)
        {
            if (!ClickSoundSettings.Enabled)
            {
                return;
            }

            PlayEvenIfDisabled(kind);
        }

        // Щелчок самого выключателя: срабатывает, даже когда звук только что отключили
        public static void PlayEvenIfDisabled(ClickSoundKind kind)
        {
            App.GetService<IClickSoundPlayer>()?.Play(kind);
        }

        // Переключает набор звуков на всех будущих нажатиях
        public static bool ApplyPack(ClickSoundPack pack, string filePath)
        {
            IClickSoundPlayer player = App.GetService<IClickSoundPlayer>();
            return player != null && player.ApplyPack(pack, filePath);
        }
    }
}
