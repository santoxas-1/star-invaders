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
        public string Title { get; set; }
        public string Note { get; set; }
    }

    // Описание одного сюжетного слайда для предпросмотра
    public class DebugSlideInfo
    {
        public bool IsEpilogue { get; set; }
        public int Index { get; set; }
        public string Title { get; set; }
        public string Note { get; set; }
    }

    // Общий каталог слайдов и чекпоинтов для экрана меню разработчика
    public static class DebugCatalog
    {
        public static readonly DebugSlideInfo[] Slides =
        {
            new DebugSlideInfo { IsEpilogue = false, Index = 0, Title = "Вступление 1", Note = "Тревога и вторжение" },
            new DebugSlideInfo { IsEpilogue = false, Index = 1, Title = "Вступление 2", Note = "Повреждение «Стрижа»" },
            new DebugSlideInfo { IsEpilogue = false, Index = 2, Title = "Вступление 3", Note = "Прототип «Авангард»" },
            new DebugSlideInfo { IsEpilogue = false, Index = 3, Title = "Вступление 4", Note = "Вылет с орбиты" },
            new DebugSlideInfo { IsEpilogue = true, Index = 0, Title = "Эпилог 1", Note = "Дрейф после прыжка" },
            new DebugSlideInfo { IsEpilogue = true, Index = 1, Title = "Эпилог 2", Note = "Станция и «Стриж-1»" }
        };

        public static readonly DebugMomentInfo[] Moments =
        {
            new DebugMomentInfo { Moment = DebugMoment.TutorialFlightStart, Group = DebugGroup.Step1, Title = "Старт полёта", Note = "Ожидание касания, оружие выключено" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialFlightMoved, Group = DebugGroup.Step1, Title = "Полёт проверен", Note = "Реплика перед появлением астероидов" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialHudHealth, Group = DebugGroup.Step1, Title = "Подсказка: корпус", Note = "Подсветка шкалы прочности" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialHudShield, Group = DebugGroup.Step1, Title = "Подсказка: щит", Note = "Подсветка шкалы щита" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialHudSettings, Group = DebugGroup.Step1, Title = "Подсказка: пауза", Note = "Подсветка шестерёнки настроек" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialAsteroids, Group = DebugGroup.Step1, Title = "Пояс астероидов", Note = "3 больших и 5 малых астероидов" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialRockBroken, Group = DebugGroup.Step1, Title = "Камень разбит", Note = "Пауза и реплика после астероидов" },

            new DebugMomentInfo { Moment = DebugMoment.TutorialWave1, Group = DebugGroup.Step2, Title = "Волна 1: разведчики", Note = "4 разведчика и подкрепление на 70%" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialWave1Cleared, Group = DebugGroup.Step2, Title = "После волны 1", Note = "Зазор 3.5 с перед волной 2" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialWave2, Group = DebugGroup.Step2, Title = "Волна 2: камикадзе", Note = "Разведчики, пикирующие и подкрепление" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialWave2Cleared, Group = DebugGroup.Step2, Title = "После волны 2", Note = "Пауза 1.5 с перед боссом" },

            new DebugMomentInfo { Moment = DebugMoment.TutorialBoss, Group = DebugGroup.Step3, Title = "Босс: фаза 1", Note = "Перехватчик роя, 3000 HP" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialBossPhase2, Group = DebugGroup.Step3, Title = "Босс: фаза 2", Note = "2000 / 3000 HP, смена залпов" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialBossCore, Group = DebugGroup.Step3, Title = "Заряд ядра", Note = "900 HP, фаза 3, неуязвим" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialEmpHit, Group = DebugGroup.Step3, Title = "Удар ЭМИ", Note = "Луч ЭМИ, щит 0, орудия выжжены" },
            new DebugMomentInfo { Moment = DebugMoment.TutorialHyperjump, Group = DebugGroup.Step3, Title = "Гиперпрыжок", Note = "Финал боя, через 3 с — эпилог" },

            new DebugMomentInfo { Moment = DebugMoment.TutorialCompleted, Group = DebugGroup.Final, Title = "Обучение пройдено", Note = "Запись флага и окно завершения" }
        };
    }
}
