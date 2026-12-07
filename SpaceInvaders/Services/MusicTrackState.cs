namespace SpaceInvaders.Services
{
    // Доступные фоновые музыкальные темы приложения
    public enum MusicTrackKind
    {
        None = 0,
        Menu = 1,
        Shop = 2,
        Battle = 3,
        Map = 4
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

    // Машина состояний фоновой музыки: управляет переключением Меню <-> Магазин <-> Бой <-> Карта
    // независимо от Android AudioTrack, чтобы логику можно было проверять модульными тестами.
    public sealed class MusicTrackState
    {
        private MusicTrackKind _returnTrackAfterShop;

        public MusicTrackKind ActiveTrack { get; private set; }
        public MusicTrackKind PendingTrack { get; private set; }
        public bool IsWanted { get; private set; }
        public bool ResumeMenuAfterShop => _returnTrackAfterShop == MusicTrackKind.Menu;
        public bool ResumeBattleAfterShop => _returnTrackAfterShop == MusicTrackKind.Battle;
        public bool ResumeMapAfterShop => _returnTrackAfterShop == MusicTrackKind.Map;

        public MusicTransitionAction RequestMenu(bool hasLiveTrack, float currentEnvelope)
        {
            IsWanted = true;
            _returnTrackAfterShop = MusicTrackKind.None;
            return TransitionTo(MusicTrackKind.Menu, hasLiveTrack, currentEnvelope);
        }

        public MusicTransitionAction RequestBattle(bool hasLiveTrack, float currentEnvelope)
        {
            IsWanted = true;
            _returnTrackAfterShop = MusicTrackKind.None;
            return TransitionTo(MusicTrackKind.Battle, hasLiveTrack, currentEnvelope);
        }

        public MusicTransitionAction RequestMap(bool hasLiveTrack, float currentEnvelope)
        {
            IsWanted = true;
            _returnTrackAfterShop = MusicTrackKind.None;
            return TransitionTo(MusicTrackKind.Map, hasLiveTrack, currentEnvelope);
        }

        public MusicTransitionAction RequestShop(bool hasLiveTrack, float currentEnvelope)
        {
            if (IsWanted)
            {
                MusicTrackKind current = PendingTrack != MusicTrackKind.None ? PendingTrack : ActiveTrack;
                if (current == MusicTrackKind.Menu || current == MusicTrackKind.Battle || current == MusicTrackKind.Map)
                {
                    _returnTrackAfterShop = current;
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

            MusicTrackKind returnTrack = _returnTrackAfterShop;
            _returnTrackAfterShop = MusicTrackKind.None;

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
            _returnTrackAfterShop = MusicTrackKind.None;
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
