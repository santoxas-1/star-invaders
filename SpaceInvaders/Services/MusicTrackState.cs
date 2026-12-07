namespace SpaceInvaders.Services
{
    // Доступные фоновые музыкальные темы приложения
    public enum MusicTrackKind
    {
        None = 0,
        Menu = 1,
        Shop = 2,
        Battle = 3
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
        public bool ResumeBattleAfterShop { get; private set; }

        public MusicTransitionAction RequestMenu(bool hasLiveTrack, float currentEnvelope)
        {
            IsWanted = true;
            ResumeMenuAfterShop = false;
            ResumeBattleAfterShop = false;
            return TransitionTo(MusicTrackKind.Menu, hasLiveTrack, currentEnvelope);
        }

        public MusicTransitionAction RequestBattle(bool hasLiveTrack, float currentEnvelope)
        {
            IsWanted = true;
            ResumeMenuAfterShop = false;
            ResumeBattleAfterShop = false;
            return TransitionTo(MusicTrackKind.Battle, hasLiveTrack, currentEnvelope);
        }

        public MusicTransitionAction RequestShop(bool hasLiveTrack, float currentEnvelope)
        {
            if (IsWanted)
            {
                if (ActiveTrack == MusicTrackKind.Menu || PendingTrack == MusicTrackKind.Menu)
                {
                    ResumeMenuAfterShop = true;
                    ResumeBattleAfterShop = false;
                }
                else if (ActiveTrack == MusicTrackKind.Battle || PendingTrack == MusicTrackKind.Battle)
                {
                    ResumeBattleAfterShop = true;
                    ResumeMenuAfterShop = false;
                }
            }

            IsWanted = true;
            return TransitionTo(MusicTrackKind.Shop, hasLiveTrack, currentEnvelope);
        }

        public MusicTransitionAction ExitShop(bool hasLiveTrack, float currentEnvelope)
        {
            if (ActiveTrack != MusicTrackKind.Shop && PendingTrack != MusicTrackKind.Shop)
            {
                return MusicTransitionAction.None;
            }

            MusicTrackKind returnTrack = ResumeBattleAfterShop
                ? MusicTrackKind.Battle
                : ResumeMenuAfterShop
                    ? MusicTrackKind.Menu
                    : MusicTrackKind.None;

            ResumeMenuAfterShop = false;
            ResumeBattleAfterShop = false;

            if (returnTrack != MusicTrackKind.None)
            {
                IsWanted = true;
                return TransitionTo(returnTrack, hasLiveTrack, currentEnvelope);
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
            ResumeBattleAfterShop = false;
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

        private MusicTransitionAction TransitionTo(MusicTrackKind target, bool hasLiveTrack, float currentEnvelope)
        {
            if (!hasLiveTrack || ActiveTrack == MusicTrackKind.None)
            {
                ActiveTrack = target;
                PendingTrack = MusicTrackKind.None;
                return MusicTransitionAction.StartActive;
            }

            if (ActiveTrack == target)
            {
                PendingTrack = MusicTrackKind.None;
                return MusicTransitionAction.FadeInActive;
            }

            if (currentEnvelope <= 0.001f)
            {
                ActiveTrack = target;
                PendingTrack = MusicTrackKind.None;
                return MusicTransitionAction.FadeInActive;
            }

            PendingTrack = target;
            return MusicTransitionAction.FadeOutToSwitch;
        }
    }
}
