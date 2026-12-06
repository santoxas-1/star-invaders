namespace SpaceInvaders.Services
{
    // Доступные фоновые музыкальные темы приложения
    public enum MusicTrackKind
    {
        None = 0,
        Menu = 1,
        Shop = 2
    }

    // Действие плеера после изменения состояния фоновых треков
    public enum MusicTransitionAction
    {
        None = 0,
        StartActive = 1,
        FadeInActive = 2,
        FadeOutToSwitch = 3,
        FadeOutAndRelease = 4
    }

    // Машина состояний фоновой музыки: управляет переключением Меню <-> Магазин <-> Бой
    // независимо от Android AudioTrack, чтобы логику можно было проверять модульными тестами.
    public sealed class MusicTrackState
    {
        public MusicTrackKind ActiveTrack { get; private set; }
        public MusicTrackKind PendingTrack { get; private set; }
        public bool IsWanted { get; private set; }
        public bool ResumeMenuAfterShop { get; private set; }

        public MusicTransitionAction RequestMenu(bool hasLiveTrack, float currentEnvelope)
        {
            IsWanted = true;
            ResumeMenuAfterShop = false;

            if (!hasLiveTrack || ActiveTrack == MusicTrackKind.None)
            {
                ActiveTrack = MusicTrackKind.Menu;
                PendingTrack = MusicTrackKind.None;
                return MusicTransitionAction.StartActive;
            }

            if (ActiveTrack == MusicTrackKind.Menu)
            {
                PendingTrack = MusicTrackKind.None;
                return MusicTransitionAction.FadeInActive;
            }

            if (currentEnvelope <= 0.001f)
            {
                ActiveTrack = MusicTrackKind.Menu;
                PendingTrack = MusicTrackKind.None;
                return MusicTransitionAction.FadeInActive;
            }

            PendingTrack = MusicTrackKind.Menu;
            return MusicTransitionAction.FadeOutToSwitch;
        }

        public MusicTransitionAction RequestShop(bool hasLiveTrack, float currentEnvelope)
        {
            if (IsWanted && (ActiveTrack == MusicTrackKind.Menu || PendingTrack == MusicTrackKind.Menu))
            {
                ResumeMenuAfterShop = true;
            }

            IsWanted = true;

            if (!hasLiveTrack || ActiveTrack == MusicTrackKind.None)
            {
                ActiveTrack = MusicTrackKind.Shop;
                PendingTrack = MusicTrackKind.None;
                return MusicTransitionAction.StartActive;
            }

            if (ActiveTrack == MusicTrackKind.Shop)
            {
                PendingTrack = MusicTrackKind.None;
                return MusicTransitionAction.FadeInActive;
            }

            if (currentEnvelope <= 0.001f)
            {
                ActiveTrack = MusicTrackKind.Shop;
                PendingTrack = MusicTrackKind.None;
                return MusicTransitionAction.FadeInActive;
            }

            PendingTrack = MusicTrackKind.Shop;
            return MusicTransitionAction.FadeOutToSwitch;
        }

        public MusicTransitionAction ExitShop(bool hasLiveTrack, float currentEnvelope)
        {
            if (ActiveTrack != MusicTrackKind.Shop && PendingTrack != MusicTrackKind.Shop)
            {
                return MusicTransitionAction.None;
            }

            if (ResumeMenuAfterShop)
            {
                ResumeMenuAfterShop = false;
                IsWanted = true;

                if (!hasLiveTrack || ActiveTrack == MusicTrackKind.None)
                {
                    ActiveTrack = MusicTrackKind.Menu;
                    PendingTrack = MusicTrackKind.None;
                    return MusicTransitionAction.StartActive;
                }

                if (ActiveTrack == MusicTrackKind.Menu)
                {
                    PendingTrack = MusicTrackKind.None;
                    return MusicTransitionAction.FadeInActive;
                }

                if (currentEnvelope <= 0.001f)
                {
                    ActiveTrack = MusicTrackKind.Menu;
                    PendingTrack = MusicTrackKind.None;
                    return MusicTransitionAction.FadeInActive;
                }

                PendingTrack = MusicTrackKind.Menu;
                return MusicTransitionAction.FadeOutToSwitch;
            }

            IsWanted = false;
            PendingTrack = MusicTrackKind.None;

            if (!hasLiveTrack)
            {
                ActiveTrack = MusicTrackKind.None;
                return MusicTransitionAction.None;
            }

            return MusicTransitionAction.FadeOutAndRelease;
        }

        public MusicTransitionAction StopAll(bool hasLiveTrack)
        {
            IsWanted = false;
            ResumeMenuAfterShop = false;
            PendingTrack = MusicTrackKind.None;

            if (!hasLiveTrack)
            {
                ActiveTrack = MusicTrackKind.None;
                return MusicTransitionAction.None;
            }

            return MusicTransitionAction.FadeOutAndRelease;
        }

        public bool CompletePendingSwitch()
        {
            if (!IsWanted || PendingTrack == MusicTrackKind.None)
            {
                return false;
            }

            ActiveTrack = PendingTrack;
            PendingTrack = MusicTrackKind.None;
            return true;
        }

        public void MarkReleased()
        {
            ActiveTrack = MusicTrackKind.None;
            PendingTrack = MusicTrackKind.None;
        }
    }
}
