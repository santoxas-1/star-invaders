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

        // Разметка трека карты секторов (80 BPM, 4/4: 2 такта (6 с) вступление один раз, далее 16 тактов (48 с) по кругу)
        public const int MapBpm = 80;
        public const int MapIntroBars = 2;
        public const int MapBodyBars = 16;

        public const int MapBarFrames = SampleRate * 60 * 4 / MapBpm;
        public const int MapLoopStartFrame = MapIntroBars * MapBarFrames;
        public const int MapBodyFrames = MapBodyBars * MapBarFrames;
        public const int MapTotalFrames = MapLoopStartFrame + MapBodyFrames;
    }
}
