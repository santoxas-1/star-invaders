namespace SpaceInvaders.Models
{
    // Чекпоинты обучения, на которые можно прыгнуть из меню разработчика
    public enum DebugMoment
    {
        TutorialFlightStart,
        TutorialFlightMoved,
        TutorialHudHealth,
        TutorialHudShield,
        TutorialHudSettings,
        TutorialAsteroids,
        TutorialRockBroken,
        TutorialWave1,
        TutorialWave1Cleared,
        TutorialWave2,
        TutorialWave2Cleared,
        TutorialBoss,
        TutorialBossPhase2,
        TutorialBossCore,
        TutorialEmpHit,
        TutorialHyperjump,
        TutorialCompleted
    }

    // Разделы списка моментов на экране отладки
    public enum DebugGroup
    {
        Step1,
        Step2,
        Step3,
        Final
    }

    // Описание одного момента в каталоге разработчика
    public class DebugMomentInfo
    {
        public DebugMoment Moment { get; set; }
        public DebugGroup Group { get; set; }
        public string TitleKey { get; set; }
        public string NoteKey { get; set; }
    }

    // Описание одного сюжетного слайда для предпросмотра
    public class DebugSlideInfo
    {
        public bool IsEpilogue { get; set; }
        public int Index { get; set; }
        public string TitleKey { get; set; }
        public string NoteKey { get; set; }
    }

    // Общий каталог слайдов и чекпоинтов для экрана меню разработчика (с ключами локализации)
    public static class DebugCatalog
    {
        public static readonly DebugSlideInfo[] Slides =
        {
            new DebugSlideInfo { IsEpilogue = false, Index = 0, TitleKey = "Debug_Slide_Intro1_Title", NoteKey = "Debug_Slide_Intro1_Note" },
            new DebugSlideInfo { IsEpilogue = false, Index = 1, TitleKey = "Debug_Slide_Intro2_Title", NoteKey = "Debug_Slide_Intro2_Note" },
            new DebugSlideInfo { IsEpilogue = false, Index = 2, TitleKey = "Debug_Slide_Intro3_Title", NoteKey = "Debug_Slide_Intro3_Note" },
            new DebugSlideInfo { IsEpilogue = false, Index = 3, TitleKey = "Debug_Slide_Intro4_Title", NoteKey = "Debug_Slide_Intro4_Note" },
            new DebugSlideInfo { IsEpilogue = true, Index = 0, TitleKey = "Debug_Slide_Epilogue1_Title", NoteKey = "Debug_Slide_Epilogue1_Note" },
            new DebugSlideInfo { IsEpilogue = true, Index = 1, TitleKey = "Debug_Slide_Epilogue2_Title", NoteKey = "Debug_Slide_Epilogue2_Note" }
        };

        public static readonly DebugMomentInfo[] Moments =
        {
            new DebugMomentInfo { Moment = DebugMoment.TutorialFlightStart, Group = DebugGroup.Step1, TitleKey = "Debug_Moment_FlightStart_Title", NoteKey = "Debug_Moment_FlightStart_Note" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialFlightMoved, Group = DebugGroup.Step1, TitleKey = "Debug_Moment_FlightMoved_Title", NoteKey = "Debug_Moment_FlightMoved_Note" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialHudHealth, Group = DebugGroup.Step1, TitleKey = "Debug_Moment_HudHealth_Title", NoteKey = "Debug_Moment_HudHealth_Note" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialHudShield, Group = DebugGroup.Step1, TitleKey = "Debug_Moment_HudShield_Title", NoteKey = "Debug_Moment_HudShield_Note" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialHudSettings, Group = DebugGroup.Step1, TitleKey = "Debug_Moment_HudSettings_Title", NoteKey = "Debug_Moment_HudSettings_Note" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialAsteroids, Group = DebugGroup.Step1, TitleKey = "Debug_Moment_Asteroids_Title", NoteKey = "Debug_Moment_Asteroids_Note" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialRockBroken, Group = DebugGroup.Step1, TitleKey = "Debug_Moment_RockBroken_Title", NoteKey = "Debug_Moment_RockBroken_Note" },

            new DebugMomentInfo { Moment = DebugMoment.TutorialWave1, Group = DebugGroup.Step2, TitleKey = "Debug_Moment_Wave1_Title", NoteKey = "Debug_Moment_Wave1_Note" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialWave1Cleared, Group = DebugGroup.Step2, TitleKey = "Debug_Moment_Wave1Cleared_Title", NoteKey = "Debug_Moment_Wave1Cleared_Note" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialWave2, Group = DebugGroup.Step2, TitleKey = "Debug_Moment_Wave2_Title", NoteKey = "Debug_Moment_Wave2_Note" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialWave2Cleared, Group = DebugGroup.Step2, TitleKey = "Debug_Moment_Wave2Cleared_Title", NoteKey = "Debug_Moment_Wave2Cleared_Note" },

            new DebugMomentInfo { Moment = DebugMoment.TutorialBoss, Group = DebugGroup.Step3, TitleKey = "Debug_Moment_Boss_Title", NoteKey = "Debug_Moment_Boss_Note" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialBossPhase2, Group = DebugGroup.Step3, TitleKey = "Debug_Moment_BossPhase2_Title", NoteKey = "Debug_Moment_BossPhase2_Note" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialBossCore, Group = DebugGroup.Step3, TitleKey = "Debug_Moment_BossCore_Title", NoteKey = "Debug_Moment_BossCore_Note" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialEmpHit, Group = DebugGroup.Step3, TitleKey = "Debug_Moment_EmpHit_Title", NoteKey = "Debug_Moment_EmpHit_Note" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialHyperjump, Group = DebugGroup.Step3, TitleKey = "Debug_Moment_Hyperjump_Title", NoteKey = "Debug_Moment_Hyperjump_Note" },

            new DebugMomentInfo { Moment = DebugMoment.TutorialCompleted, Group = DebugGroup.Final, TitleKey = "Debug_Moment_Completed_Title", NoteKey = "Debug_Moment_Completed_Note" }
        };
    }
}
