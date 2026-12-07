namespace SpaceInvaders.Services
{
    // Разметка боевого трека Last_Known_Trajectory (единый источник правды со скриптом prepare_music.py):
    // 120 BPM, 4/4, первые 8 тактов (16 с) — вступление один раз, далее 32 такта (64 с) по кругу.
    public static class MusicLoopLayout
    {
        public const int SampleRate = 48000;
        public const int Channels = 2;

        public const int BattleBpm = 120;
        public const int BattleIntroBars = 8;
        public const int BattleBodyBars = 32;

        public const int BattleBarFrames = SampleRate * 60 * 4 / BattleBpm;
        public const int BattleLoopStartFrame = BattleIntroBars * BattleBarFrames;
        public const int BattleBodyFrames = BattleBodyBars * BattleBarFrames;
        public const int BattleTotalFrames = BattleLoopStartFrame + BattleBodyFrames;
    }
}
