using System;
using System.Collections.Generic;
using System.Windows.Input;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Вкладка «Звуки»: индивидуальная калибровка всех звуков и музыки в дБ, прослушивание и сброс
    public partial class DebugMenuViewModel
    {
        private bool _musicPreviewStarted;
        private bool _savedMusicWasInBattle;
        private bool _savedMusicWasOnMap;
        private int _savedBattlePositionFrames;
        private GameSoundId? _previewingMusicId;
        private string _soundsStatusMessage = string.Empty;

        public IList<DebugSoundRowViewModel> MusicSoundRows { get; private set; } = new List<DebugSoundRowViewModel>();
        public IList<DebugSoundRowViewModel> EffectSoundRows { get; private set; } = new List<DebugSoundRowViewModel>();

        public string SoundsStatusMessage
        {
            get => _soundsStatusMessage;
            private set
            {
                if (SetProperty(ref _soundsStatusMessage, value))
                {
                    OnPropertyChanged(nameof(HasSoundsStatusMessage));
                }
            }
        }

        public bool HasSoundsStatusMessage => !string.IsNullOrWhiteSpace(SoundsStatusMessage);

        public ICommand ResetAllSoundsCommand { get; private set; }

        private void InitializeSoundSettings()
        {
            ResetAllSoundsCommand = new Command(ResetAllSounds);
            RebuildSoundRows();
        }

        private void RebuildSoundRows()
        {
            string dbUnit = Loc("Debug_SoundsDbUnit", "дБ");
            string defaultStatus = Loc("Debug_SoundsDefaultStatus", "По умолчанию (как сейчас)");
            string mutedStatus = Loc("Debug_SoundsMutedStatus", "Звук отключён");
            string multiplierFmt = Loc("Debug_SoundsMultiplierFormat", "Множитель: ×{0:0.00}");
            string ceilingWarn = Loc("Debug_SoundsCeilingWarning", "Потолок плеера (+{0:0.0} дБ): выше усилим при зашивке в код");
            string promptHint = Loc("Debug_SoundsPromptHint", "Введите значение в дБ (от -24.0 до +12.0)");
            string accept = Loc("Common_Ok", "OK");
            string cancel = Loc("Common_Cancel", "Отмена");

            var music = new List<DebugSoundRowViewModel>(4)
            {
                CreateSoundRow(
                    GameSoundId.MusicMenu,
                    Loc("Debug_Sound_MusicMenu_Title", "Музыка главного меню"),
                    Loc("Debug_Sound_MusicMenu_Desc", "Звучит в главном меню, настройках, таблице рекордов и других экранах меню."),
                    dbUnit, defaultStatus, mutedStatus, multiplierFmt, ceilingWarn, promptHint, accept, cancel),
                CreateSoundRow(
                    GameSoundId.MusicMap,
                    Loc("Debug_Sound_MusicMap_Title", "Музыка карты секторов"),
                    Loc("Debug_Sound_MusicMap_Desc", "Звучит на звёздной карте и в «Неизвестном сигнале» (на уровне музыки меню)."),
                    dbUnit, defaultStatus, mutedStatus, multiplierFmt, ceilingWarn, promptHint, accept, cancel),
                CreateSoundRow(
                    GameSoundId.MusicShop,
                    Loc("Debug_Sound_MusicShop_Title", "Музыка космического магазина"),
                    Loc("Debug_Sound_MusicShop_Desc", "Включается в магазине на станции передышки (сейчас +20% к меню)."),
                    dbUnit, defaultStatus, mutedStatus, multiplierFmt, ceilingWarn, promptHint, accept, cancel),
                CreateSoundRow(
                    GameSoundId.MusicBattle,
                    Loc("Debug_Sound_MusicBattle_Title", "Боевая музыка"),
                    Loc("Debug_Sound_MusicBattle_Desc", "Звучит во время боя и обучения (сейчас +13% от прежней базы)."),
                    dbUnit, defaultStatus, mutedStatus, multiplierFmt, ceilingWarn, promptHint, accept, cancel)
            };

            var effects = new List<DebugSoundRowViewModel>(10)
            {
                CreateSoundRow(
                    GameSoundId.PlayerShot,
                    Loc("Debug_Sound_PlayerShot_Title", "Выстрел игрока"),
                    Loc("Debug_Sound_PlayerShot_Desc", "Бластер корабля в бою и обучении (база 50%; для 2–3 стволов — быстрая очередь)."),
                    dbUnit, defaultStatus, mutedStatus, multiplierFmt, ceilingWarn, promptHint, accept, cancel),
                CreateSoundRow(
                    GameSoundId.EnemyHit,
                    Loc("Debug_Sound_EnemyHit_Title", "Попадание по врагу"),
                    Loc("Debug_Sound_EnemyHit_Desc", "Звучит при попадании по врагу, пережившему удар (база 50%, пауза 50 мс)."),
                    dbUnit, defaultStatus, mutedStatus, multiplierFmt, ceilingWarn, promptHint, accept, cancel),
                CreateSoundRow(
                    GameSoundId.EnemyExplosion,
                    Loc("Debug_Sound_EnemyExplosion_Title", "Взрыв врага"),
                    Loc("Debug_Sound_EnemyExplosion_Desc", "Уничтожение врага; у босса и большого астероида звук чуть ниже (база 50%)."),
                    dbUnit, defaultStatus, mutedStatus, multiplierFmt, ceilingWarn, promptHint, accept, cancel),
                CreateSoundRow(
                    GameSoundId.LootToken,
                    Loc("Debug_Sound_LootToken_Title", "Подбор жетона"),
                    Loc("Debug_Sound_LootToken_Desc", "Подбор золотого жетона в бою с восходящей лесенкой тона в серии (база 50%)."),
                    dbUnit, defaultStatus, mutedStatus, multiplierFmt, ceilingWarn, promptHint, accept, cancel),
                CreateSoundRow(
                    GameSoundId.UiTap,
                    Loc("Debug_Sound_UiTap_Title", "Обычное нажатие кнопки"),
                    Loc("Debug_Sound_UiTap_Desc", "Кнопки меню, паузы, стрелка «Назад» и выбор товара в магазине."),
                    dbUnit, defaultStatus, mutedStatus, multiplierFmt, ceilingWarn, promptHint, accept, cancel),
                CreateSoundRow(
                    GameSoundId.UiSelect,
                    Loc("Debug_Sound_UiSelect_Title", "Вкладки и переключатели"),
                    Loc("Debug_Sound_UiSelect_Desc", "Переключение вкладок и тумблеров в интерфейсе."),
                    dbUnit, defaultStatus, mutedStatus, multiplierFmt, ceilingWarn, promptHint, accept, cancel),
                CreateSoundRow(
                    GameSoundId.UiBlocked,
                    Loc("Debug_Sound_UiBlocked_Title", "Заблокированная кнопка"),
                    Loc("Debug_Sound_UiBlocked_Desc", "Нажатие по недоступной кнопке или уже проданному слоту магазина."),
                    dbUnit, defaultStatus, mutedStatus, multiplierFmt, ceilingWarn, promptHint, accept, cancel),
                CreateSoundRow(
                    GameSoundId.ShopOpen,
                    Loc("Debug_Sound_ShopOpen_Title", "Открытие магазина"),
                    Loc("Debug_Sound_ShopOpen_Desc", "Короткий отклик при входе в магазин с экрана паузы."),
                    dbUnit, defaultStatus, mutedStatus, multiplierFmt, ceilingWarn, promptHint, accept, cancel),
                CreateSoundRow(
                    GameSoundId.ShopBuy,
                    Loc("Debug_Sound_ShopBuy_Title", "Успешная покупка"),
                    Loc("Debug_Sound_ShopBuy_Desc", "Двухнотный звон при покупке улучшения или ремонта в магазине."),
                    dbUnit, defaultStatus, mutedStatus, multiplierFmt, ceilingWarn, promptHint, accept, cancel),
                CreateSoundRow(
                    GameSoundId.ShopDenied,
                    Loc("Debug_Sound_ShopDenied_Title", "Отказ покупки"),
                    Loc("Debug_Sound_ShopDenied_Desc", "Приглушённый сигнал, если не хватает жетонов или корпус уже целый."),
                    dbUnit, defaultStatus, mutedStatus, multiplierFmt, ceilingWarn, promptHint, accept, cancel)
            };

            foreach (var row in music)
            {
                row.IsPlayingPreview = _previewingMusicId == row.SoundId;
            }

            MusicSoundRows = music;
            EffectSoundRows = effects;
            OnPropertyChanged(nameof(MusicSoundRows));
            OnPropertyChanged(nameof(EffectSoundRows));
        }

        private DebugSoundRowViewModel CreateSoundRow(
            GameSoundId soundId,
            string title,
            string description,
            string dbUnit,
            string defaultStatus,
            string mutedStatus,
            string multiplierFmt,
            string ceilingWarn,
            string promptHint,
            string accept,
            string cancel)
        {
            return new DebugSoundRowViewModel(
                soundId,
                title,
                description,
                dbUnit,
                defaultStatus,
                mutedStatus,
                multiplierFmt,
                ceilingWarn,
                promptHint,
                accept,
                cancel,
                OnSoundRowChanged,
                PreviewSoundRow);
        }

        private void OnSoundRowChanged(DebugSoundRowViewModel row)
        {
            if (row == null || !DebugSettings.Enabled) return;

            DevSoundSettings.SetOffsetDb(row.SoundId, row.OffsetDb);
            DevSoundSettings.SetEnabled(row.SoundId, row.IsSoundEnabled);
            SoundsStatusMessage = string.Empty;

            if (row.IsMusic)
            {
                App.GetService<IMusicService>()?.ApplyVolume(MusicSettings.VolumePercent);
            }
        }

        private void PreviewSoundRow(DebugSoundRowViewModel row)
        {
            if (row == null || !DebugSettings.Enabled) return;

            if (!row.IsSoundEnabled)
            {
                SoundsStatusMessage = Loc("Debug_SoundsMutedPreviewHint", "Звук выключен тумблером справа — включите его для прослушивания.");
                return;
            }

            SoundsStatusMessage = string.Empty;

            if (!row.IsMusic)
            {
                switch (row.SoundId)
                {
                    case GameSoundId.PlayerShot:
                        ClickSounds.PlayPlayerShot(1);
                        break;
                    case GameSoundId.EnemyHit:
                        ClickSounds.PlayEnemyHit();
                        break;
                    case GameSoundId.EnemyExplosion:
                        ClickSounds.PlayEnemyExplosion(false);
                        break;
                    case GameSoundId.LootToken:
                        ClickSounds.PlayLootToken();
                        break;
                    default:
                        ClickSounds.PlayEvenIfDisabled(DevSoundSettings.ToClickSoundKind(row.SoundId));
                        break;
                }
                return;
            }

            if (_previewingMusicId == row.SoundId)
            {
                RestoreMusicAfterPreview();
                return;
            }

            var music = App.GetService<IMusicService>();
            if (!_musicPreviewStarted)
            {
                _savedMusicWasOnMap = _game != null && _game.IsMapScreenVisible;
                _savedMusicWasInBattle = _game != null && !_game.IsMapScreenVisible;
                _savedBattlePositionFrames = music?.BattlePositionFrames ?? 0;
                _musicPreviewStarted = true;
            }

            switch (row.SoundId)
            {
                case GameSoundId.MusicMenu:
                    music?.PlayMenuLoop();
                    break;
                case GameSoundId.MusicMap:
                    music?.PlayMapLoop();
                    break;
                case GameSoundId.MusicShop:
                    music?.PlayShopLoop();
                    break;
                case GameSoundId.MusicBattle:
                    music?.PlayBattleLoop();
                    break;
            }

            _previewingMusicId = row.SoundId;
            UpdateMusicPreviewFlags();
        }

        public void RestoreMusicAfterPreview()
        {
            if (!_musicPreviewStarted)
            {
                return;
            }

            _musicPreviewStarted = false;
            _previewingMusicId = null;
            UpdateMusicPreviewFlags();

            var music = App.GetService<IMusicService>();
            if (music == null)
            {
                return;
            }

            if (_savedMusicWasOnMap)
            {
                music.RestorePausedMap();
            }
            else if (_savedMusicWasInBattle)
            {
                music.RestorePausedBattle(_savedBattlePositionFrames);
            }
            else if (_game == null)
            {
                music.PlayMenuLoop();
            }
            else
            {
                music.Stop();
            }
            _savedMusicWasOnMap = false;
            _savedMusicWasInBattle = false;
        }

        private void ResetAllSounds()
        {
            if (!DebugSettings.Enabled) return;

            DevSoundSettings.ResetAll();
            RefreshSoundRows();
            App.GetService<IMusicService>()?.ApplyVolume(MusicSettings.VolumePercent);
            SoundsStatusMessage = Loc("Debug_SoundsResetDone", "Все звуки сброшены к стандарту (0.0 дБ).");
        }

        private void RefreshSoundRows()
        {
            if (MusicSoundRows != null)
            {
                foreach (var row in MusicSoundRows)
                {
                    row.RefreshFromSettings();
                }
            }

            if (EffectSoundRows != null)
            {
                foreach (var row in EffectSoundRows)
                {
                    row.RefreshFromSettings();
                }
            }
        }

        private void UpdateMusicPreviewFlags()
        {
            if (MusicSoundRows == null) return;
            foreach (var row in MusicSoundRows)
            {
                row.IsPlayingPreview = _previewingMusicId == row.SoundId;
            }
        }
    }
}
