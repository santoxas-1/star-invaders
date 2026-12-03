using System;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Input;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering;
using SpaceInvaders.Services;
using Xamarin.Essentials;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления главного меню с независимыми черновиками бесконечного режима и обучения
    public class MenuViewModel : BaseViewModel
    {
        private readonly IDatabaseService _database;
        private readonly ILocalizationService _localization;
        private readonly LocalizationResourceManager _loc = LocalizationResourceManager.Instance;
        private readonly SpaceBackgroundRenderer _background = new SpaceBackgroundRenderer();

        private SKBitmap _bannerBitmap;
        private SKBitmap _bannerGlowBitmap;
        private string _loadedLang;
        private readonly SKPaint _bannerPaint = new SKPaint
        {
            IsAntialias = false,
            FilterQuality = SKFilterQuality.None
        };
        private readonly SKPaint _bannerGlowPaint = new SKPaint
        {
            IsAntialias = true,
            FilterQuality = SKFilterQuality.Low
        };

        private readonly FrameLoop _loop;

        private const float BannerTransitionSeconds = 0.48f;
        private const float StarImpulseDurationSeconds = 0.60f;

        private bool _canContinue;
        private bool _hasTutorialDraft;
        private int _savedEndlessWave = 1;
        private int _savedEndlessScore;
        private bool _savedEndlessIsExpedition;
        private int _savedEndlessSectorDistance = 1;
        private int _savedEndlessSectorWave = 1;
        private int _savedEndlessSectorTotalWaves = 3;
        private string _debugAlertMessage = string.Empty;
        private bool _targetBannerHidden;
        private bool _bannerTransitionHiding;
        private float _bannerHideProgress;
        private bool _starImpulseActive;
        private float _starImpulseElapsed;

        public event Action RequestInvalidateBackground;
        public event Action RequestContinueEndless;
        public event Action RequestStartFreshEndless;
        public event Action RequestShowNewGameConfirm;
        public event Action RequestStartTutorialIntro;
        public event Action RequestContinueTutorial;
        public event Action RequestShowTutorialPrompt;
        public event Action RequestOpenScores;
        public event Action RequestOpenSettings;
        public event Action RequestOpenAbout;
        public event Action RequestOpenDebugMenu;

        public string ContinueText => Loc("Menu_Continue", "ПРОДОЛЖИТЬ");
        public string NewGameText => Loc("Menu_NewGame", "НОВАЯ ИГРА");
        public string TutorialText => Loc("Menu_Tutorial", "ОБУЧЕНИЕ");
        public string ScoresText => Loc("Menu_Scores", "ТАБЛИЦА РЕКОРДОВ");
        public string SettingsText => Loc("Menu_Settings", "НАСТРОЙКИ");
        public string AboutText => Loc("Menu_About", "О ПРОГРАММЕ");
        public string DebugMenuText => Loc("Menu_DebugMenu", "МЕНЮ РАЗРАБОТЧИКА");

        public string ConfirmNewGameTitle => Loc("Menu_ConfirmNewGameTitle", "НОВАЯ ИГРА");
        public string ConfirmNewGameStartText => Loc("Menu_ConfirmNewGameStart", "НАЧАТЬ ЗАНОВО");
        public string ConfirmCancelText => Loc("Menu_ConfirmCancel", "ОТМЕНА");

        public string ConfirmNewGameBody
        {
            get
            {
                var culture = _localization?.CurrentCulture ?? _loc.Service?.CurrentCulture ?? CultureInfo.CurrentCulture;
                if (_savedEndlessIsExpedition)
                {
                    string secFmt = Loc(
                        "Menu_ConfirmNewGameSectorFormat",
                        "У вас есть незавершённый вылет (Сектор {0}, волна {1}/{2}, счёт: {3}). Начать новую игру с 1-го сектора? Текущий прогресс вылета будет потерян.");
                    return string.Format(
                        culture,
                        secFmt,
                        Math.Max(1, _savedEndlessSectorDistance),
                        Math.Max(1, _savedEndlessSectorWave),
                        Math.Max(1, _savedEndlessSectorTotalWaves),
                        Math.Max(0, _savedEndlessScore).ToString("N0", culture));
                }

                string fmt = Loc(
                    "Menu_ConfirmNewGameBodyFormat",
                    "У вас есть незавершённый вылет (волна {0}, счёт: {1}). Начать новую игру с 1-й волны? Текущий прогресс вылета будет потерян.");
                return string.Format(culture, fmt, Math.Max(1, _savedEndlessWave), Math.Max(0, _savedEndlessScore).ToString("N0", culture));
            }
        }

        public string TutorialPromptTitle => Loc("Menu_TutorialPromptTitle", "ОБУЧЕНИЕ");
        public string TutorialPromptBody => Loc(
            "Menu_TutorialPromptBody",
            "У вас есть незавершённое обучение. Продолжить с сохранённого момента или начать сначала с пролога?");
        public string TutorialContinueText => Loc("Menu_TutorialContinue", "ПРОДОЛЖИТЬ");
        public string TutorialRestartText => Loc("Menu_TutorialRestart", "С НАЧАЛА");

        public string DebugAlertTitle => Loc("Debug_AlertTitle", "Отладка");
        public string OkText => Loc("Common_Ok", "ОК");

        public string DebugAlertMessage
        {
            get => _debugAlertMessage;
            set => SetProperty(ref _debugAlertMessage, value);
        }

        public bool CanContinue
        {
            get => _canContinue;
            private set
            {
                if (SetProperty(ref _canContinue, value))
                {
                    (ContinueCommand as Command)?.ChangeCanExecute();
                }
            }
        }

        public bool HasTutorialDraft
        {
            get => _hasTutorialDraft;
            private set => SetProperty(ref _hasTutorialDraft, value);
        }

        public int SavedEndlessWave => _savedEndlessWave;
        public int SavedEndlessScore => _savedEndlessScore;

        public bool ShowDebugButton => DebugSettings.Enabled;

        public string VersionText
        {
            get
            {
                string ver = null;
                try
                {
                    ver = AppInfo.VersionString;
                }
                catch
                {
                }
                if (string.IsNullOrWhiteSpace(ver))
                {
                    ver = GameConfig.AppVersion;
                }
                return DebugSettings.Enabled ? $"v{ver} DEV" : $"v{ver}";
            }
        }

        public Color VersionTextColor => DebugSettings.Enabled
            ? Color.FromHex("#7DD3FC")
            : Color.FromHex("#8B949E");

        public double VersionOpacity => DebugSettings.Enabled ? 1.0 : 0.72;

        public ICommand ContinueCommand { get; }
        public ICommand NewGameCommand { get; }
        public ICommand TutorialCommand { get; }
        public ICommand OpenScoresCommand { get; }
        public ICommand OpenSettingsCommand { get; }
        public ICommand OpenAboutCommand { get; }
        public ICommand OpenDebugMenuCommand { get; }

        public MenuViewModel() : this(
            App.GetService<IDatabaseService>(),
            App.GetService<ILocalizationService>())
        {
        }

        public MenuViewModel(IDatabaseService database, ILocalizationService localization = null)
        {
            _database = database;
            _localization = localization;
            _loop = new FrameLoop(StepBackground);
            _loc.PropertyChanged += OnLocalizationChanged;
            if (_localization != null)
            {
                _localization.LanguageChanged += _ => RefreshLocalizedContent();
            }
            EnsureBannerLoaded();

            ContinueCommand = new Command(() =>
            {
                if (!CanContinue) return;
                RequestContinueEndless?.Invoke();
            }, () => CanContinue);

            NewGameCommand = new Command(async () =>
            {
                await RefreshDraftStateAsync();
                if (CanContinue)
                {
                    OnPropertyChanged(nameof(ConfirmNewGameBody));
                    RequestShowNewGameConfirm?.Invoke();
                }
                else
                {
                    RequestStartFreshEndless?.Invoke();
                }
            });

            TutorialCommand = new Command(async () =>
            {
                await RefreshDraftStateAsync();
                if (HasTutorialDraft)
                {
                    RequestShowTutorialPrompt?.Invoke();
                }
                else
                {
                    RequestStartTutorialIntro?.Invoke();
                }
            });

            OpenScoresCommand = new Command(() => RequestOpenScores?.Invoke());
            OpenSettingsCommand = new Command(() => RequestOpenSettings?.Invoke());
            OpenAboutCommand = new Command(() => RequestOpenAbout?.Invoke());
            OpenDebugMenuCommand = new Command(() => RequestOpenDebugMenu?.Invoke());
        }

        private void OnLocalizationChanged(object sender, PropertyChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.PropertyName))
            {
                RefreshLocalizedContent();
            }
        }

        private void RefreshLocalizedContent()
        {
            OnPropertyChanged(nameof(ContinueText));
            OnPropertyChanged(nameof(NewGameText));
            OnPropertyChanged(nameof(TutorialText));
            OnPropertyChanged(nameof(ScoresText));
            OnPropertyChanged(nameof(SettingsText));
            OnPropertyChanged(nameof(AboutText));
            OnPropertyChanged(nameof(DebugMenuText));
            OnPropertyChanged(nameof(ConfirmNewGameTitle));
            OnPropertyChanged(nameof(ConfirmNewGameBody));
            OnPropertyChanged(nameof(ConfirmNewGameStartText));
            OnPropertyChanged(nameof(ConfirmCancelText));
            OnPropertyChanged(nameof(TutorialPromptTitle));
            OnPropertyChanged(nameof(TutorialPromptBody));
            OnPropertyChanged(nameof(TutorialContinueText));
            OnPropertyChanged(nameof(TutorialRestartText));
            OnPropertyChanged(nameof(DebugAlertTitle));
            OnPropertyChanged(nameof(OkText));
            EnsureBannerLoaded();
            RequestInvalidateBackground?.Invoke();
        }

        // Полное обновление текстов, состояния черновиков и флага режима разработчика при появлении меню
        public async Task RefreshStateAsync()
        {
            RefreshLocalizedContent();
            NotifyDebugChanged();
            await RefreshDraftStateAsync();
        }

        // Проверка раздельных черновиков бесконечного режима и обучения в БД
        public async Task RefreshDraftStateAsync()
        {
            if (_database == null)
            {
                CanContinue = false;
                HasTutorialDraft = false;
                return;
            }

            try
            {
                var endlessDraft = await _database.GetDraftAsync(isTutorial: false);
                if (GameDraftSerializer.TryDeserialize(endlessDraft, out var endlessPayload) && !endlessPayload.IsTutorial)
                {
                    _savedEndlessWave = Math.Max(1, endlessPayload.ArcadeWaveNumber);
                    _savedEndlessScore = Math.Max(0, endlessPayload.Score);
                    if (endlessPayload.Expedition != null && endlessPayload.Expedition.IsExpedition)
                    {
                        _savedEndlessIsExpedition = true;
                        var map = SectorMapGenerator.Generate(
                            endlessPayload.Expedition.MapSeed != 0 ? endlessPayload.Expedition.MapSeed : 42UL,
                            Math.Max(0, endlessPayload.Expedition.LoopIndex));
                        var node = map.GetNode(endlessPayload.Expedition.CurrentNodeId) ?? map.GetStartNode();
                        int layer = node != null ? node.Layer : 1;
                        _savedEndlessSectorDistance = Math.Max(0, endlessPayload.Expedition.LoopIndex) * SectorMapGraph.DefaultLayersCount + layer;
                        _savedEndlessSectorTotalWaves = Math.Max(1, endlessPayload.Expedition.SectorWaveCount);
                        _savedEndlessSectorWave = Math.Max(1, Math.Min(_savedEndlessSectorTotalWaves, endlessPayload.Expedition.SectorWaveIndex));
                    }
                    else
                    {
                        _savedEndlessIsExpedition = false;
                        _savedEndlessSectorDistance = 1;
                        _savedEndlessSectorWave = 1;
                        _savedEndlessSectorTotalWaves = 3;
                    }
                    CanContinue = true;
                }
                else
                {
                    if (endlessDraft != null)
                    {
                        await TryDeleteDraftSafeAsync(isTutorial: false);
                    }
                    _savedEndlessWave = 1;
                    _savedEndlessScore = 0;
                    _savedEndlessIsExpedition = false;
                    CanContinue = false;
                }
            }
            catch
            {
                _savedEndlessWave = 1;
                _savedEndlessScore = 0;
                _savedEndlessIsExpedition = false;
                CanContinue = false;
            }

            try
            {
                var tutorialDraft = await _database.GetDraftAsync(isTutorial: true);
                if (GameDraftSerializer.TryDeserialize(tutorialDraft, out var tutPayload) && tutPayload.IsTutorial)
                {
                    HasTutorialDraft = true;
                }
                else
                {
                    if (tutorialDraft != null)
                    {
                        await TryDeleteDraftSafeAsync(isTutorial: true);
                    }
                    HasTutorialDraft = false;
                }
            }
            catch
            {
                HasTutorialDraft = false;
            }

            OnPropertyChanged(nameof(ConfirmNewGameBody));
        }

        private async Task TryDeleteDraftSafeAsync(bool isTutorial)
        {
            if (_database == null) return;
            try
            {
                await _database.DeleteDraftAsync(isTutorial);
            }
            catch
            {
            }
        }

        // Подтверждённое удаление старого черновика бесконечного режима перед стартом новой игры
        public async Task ConfirmStartFreshEndlessAsync()
        {
            if (_database != null)
            {
                try
                {
                    await _database.DeleteDraftAsync(isTutorial: false);
                }
                catch
                {
                }
            }
            _savedEndlessWave = 1;
            _savedEndlessScore = 0;
            _savedEndlessIsExpedition = false;
            CanContinue = false;
            RequestStartFreshEndless?.Invoke();
        }

        // Подтверждённое удаление черновика обучения и старт с 1-го слайда пролога (не затрагивая бесконечный режим)
        public async Task ConfirmRestartTutorialFromPrologueAsync()
        {
            if (_database != null)
            {
                try
                {
                    await _database.DeleteDraftAsync(isTutorial: true);
                }
                catch
                {
                }
            }
            HasTutorialDraft = false;
            RequestStartTutorialIntro?.Invoke();
        }

        public void ConfirmContinueTutorial()
        {
            RequestContinueTutorial?.Invoke();
        }

        // Обновление отображения версии и кнопки отладки после переключения скрытого режима
        public void NotifyDebugChanged()
        {
            OnPropertyChanged(nameof(ShowDebugButton));
            OnPropertyChanged(nameof(VersionText));
            OnPropertyChanged(nameof(VersionTextColor));
            OnPropertyChanged(nameof(VersionOpacity));
        }

        public string PrepareDebugToggleMessage(bool enabled)
        {
            string msg = Loc(
                enabled ? "Debug_AlertEnabled" : "Debug_AlertDisabled",
                enabled ? "Режим разработчика включён" : "Режим разработчика выключен");
            DebugAlertMessage = msg;
            OnPropertyChanged(nameof(DebugAlertTitle));
            OnPropertyChanged(nameof(OkText));
            return msg;
        }

        private string Loc(string key, string fallback)
        {
            if (_localization != null)
            {
                string val = _localization.GetString(key);
                if (!string.IsNullOrEmpty(val))
                {
                    return val;
                }
            }

            string fromManager = _loc[key];
            return string.IsNullOrEmpty(fromManager) ? fallback : fromManager;
        }

        private void EnsureBannerLoaded()
        {
            string lang = _localization?.CurrentLanguage ?? _loc.Service?.CurrentLanguage ?? "ru";
            if (_bannerBitmap != null && _bannerGlowBitmap != null && _loadedLang == lang)
            {
                return;
            }

            _loadedLang = lang;
            _bannerBitmap?.Dispose();
            _bannerBitmap = null;
            _bannerGlowBitmap?.Dispose();
            _bannerGlowBitmap = CreateBannerGlowBitmap(lang);

            string resName = lang == "en"
                ? "SpaceInvaders.Resources.Images.banner_en.png"
                : "SpaceInvaders.Resources.Images.banner_ru.png";

            var assembly = typeof(MenuViewModel).GetTypeInfo().Assembly;
            try
            {
                using (var stream = assembly.GetManifestResourceStream(resName))
                {
                    if (stream != null)
                    {
                        _bannerBitmap = SKBitmap.Decode(stream);
                        RemoveBannerStars(_bannerBitmap);
                    }
                }
            }
            catch
            {
            }
        }

        // Одноразовое запекание мягкого свечения заголовка, чтобы не запускать CPU blur каждый кадр
        private static SKBitmap CreateBannerGlowBitmap(string lang)
        {
            const int w = 240;
            const int h = 100;
            var bitmap = new SKBitmap(w, h, SKColorType.Rgba8888, SKAlphaType.Premul);
            using (var canvas = new SKCanvas(bitmap))
            using (var paint = new SKPaint
            {
                IsAntialias = true,
                Color = lang == "en"
                    ? new SKColor(0, 210, 255, 255)
                    : new SKColor(255, 140, 30, 255),
                MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 14f)
            })
            {
                canvas.Clear(SKColors.Transparent);
                canvas.DrawOval(w * 0.5f, h * 0.5f, w * 0.34f, h * 0.28f, paint);
            }
            return bitmap;
        }

        // Убирает декоративные пиксельные звёздочки из баннера, чтобы при увеличении не было лишних точек
        private static void RemoveBannerStars(SKBitmap bmp)
        {
            if (bmp == null) return;
            SKColor[] pixels = bmp.Pixels;
            if (pixels == null || pixels.Length == 0) return;

            bool modified = false;
            for (int i = 0; i < pixels.Length; i++)
            {
                var c = pixels[i];
                if (c.Alpha == 0) continue;

                bool isStarCenter = c.Red == 255 && c.Green == 255 && c.Blue == 255;
                bool isStarArm = c.Alpha < 190 && c.Blue == 255 && c.Green >= 200;
                if (isStarCenter || isStarArm)
                {
                    pixels[i] = SKColors.Transparent;
                    modified = true;
                }
            }

            if (modified)
            {
                bmp.Pixels = pixels;
            }
        }

        public void StartBackgroundLoop() => _loop.Start();

        public void StopBackgroundLoop() => _loop.Stop();

        public void SetPanelOverlayActive(bool active, bool pulseStars = true)
        {
            _targetBannerHidden = active;
            _bannerTransitionHiding = active;
            if (pulseStars)
            {
                TriggerLaunchStarImpulse();
            }
        }

        public void TriggerLaunchStarImpulse()
        {
            _starImpulseActive = true;
            _starImpulseElapsed = 0f;
        }

        public static void EvaluateBannerTransition(float progress, bool isHiding, out float offsetY, out float alphaRatio)
        {
            float p = Math.Max(0f, Math.Min(1f, progress));
            if (isHiding)
            {
                float pos = EaseInOutCubic(p);
                offsetY = -140f * pos;
                float fadeT = Math.Min(1f, p / 0.36f);
                alphaRatio = 1f - EaseOutCubic(fadeT);
            }
            else
            {
                float r = 1f - p;
                float posReturn = EaseOutQuart(r);
                offsetY = -140f * (1f - posReturn);
                float fadeInT = r <= 0.40f ? 0f : Math.Min(1f, (r - 0.40f) / 0.60f);
                alphaRatio = EaseOutCubic(fadeInT);
            }
        }

        public static float EvaluateStarImpulseMultiplier(float elapsed, float duration)
        {
            if (duration <= 0f || elapsed <= 0f || elapsed >= duration)
            {
                return 1f;
            }

            float u = elapsed / duration;
            float ramp = SmoothStep(0f, 0.22f, u);
            float decay = (float)Math.Pow(1f - u, 1.75);
            return 1f + 2.0f * ramp * decay;
        }

        private static float EaseOutCubic(float t)
        {
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        private static float EaseOutQuart(float t)
        {
            float inv = 1f - t;
            float inv2 = inv * inv;
            return 1f - inv2 * inv2;
        }

        private static float EaseInOutCubic(float t)
        {
            return t < 0.5f
                ? 4f * t * t * t
                : 1f - (float)Math.Pow(-2f * t + 2f, 3) * 0.5f;
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            if (edge1 <= edge0) return x >= edge1 ? 1f : 0f;
            float t = Math.Max(0f, Math.Min(1f, (x - edge0) / (edge1 - edge0)));
            return t * t * (3f - 2f * t);
        }

        private void StepBackground(double dt)
        {
            float vh = (float)GameConfig.VirtualHeight;
            if (vh <= 0) vh = 640f;

            float fdt = (float)dt;
            float target = _targetBannerHidden ? 1f : 0f;
            if (Math.Abs(_bannerHideProgress - target) > 0.001f)
            {
                float step = fdt / BannerTransitionSeconds;
                if (_bannerHideProgress < target)
                {
                    _bannerHideProgress = Math.Min(1f, _bannerHideProgress + step);
                }
                else
                {
                    _bannerHideProgress = Math.Max(0f, _bannerHideProgress - step);
                }
            }
            else
            {
                _bannerHideProgress = target;
            }

            if (_starImpulseActive)
            {
                _starImpulseElapsed += fdt;
                if (_starImpulseElapsed >= StarImpulseDurationSeconds)
                {
                    _starImpulseActive = false;
                    _starImpulseElapsed = 0f;
                    _background.SpeedMultiplier = 1f;
                }
                else
                {
                    _background.SpeedMultiplier = EvaluateStarImpulseMultiplier(_starImpulseElapsed, StarImpulseDurationSeconds);
                }
            }
            else
            {
                _background.SpeedMultiplier = 1f;
            }

            _background.Update(fdt, (float)GameConfig.VirtualWidth, vh);
            RequestInvalidateBackground?.Invoke();
        }

        // Отрисовка живого космоса и приподнятого ретро-заголовка над колонкой из 6–7 кнопок
        public void DrawBackground(SKCanvas canvas, int width, int height)
        {
            if (canvas == null || width <= 0 || height <= 0)
            {
                return;
            }

            EnsureBannerLoaded();

            float scale = (float)width / (float)GameConfig.VirtualWidth;
            float virtualHeight = (float)height / scale;
            GameConfig.VirtualHeight = virtualHeight;

            canvas.Save();
            canvas.Scale(scale, scale);

            float vw = (float)GameConfig.VirtualWidth;
            _background.Draw(canvas, vw, virtualHeight);

            EvaluateBannerTransition(_bannerHideProgress, _bannerTransitionHiding, out float bannerOffsetY, out float alphaRatio);
            byte bannerAlpha = (byte)Math.Round(255f * alphaRatio);
            if (_bannerBitmap != null && bannerAlpha > 2)
            {
                var srcRect = new SKRect(44, 10, _bannerBitmap.Width - 44, _bannerBitmap.Height - 8);
                float dstW = vw * 0.92f;
                float dstH = 140f;
                float floatY = (float)Math.Sin(_background.AnimTime * 1.7f) * 3.0f;
                float cx = vw * 0.5f;
                float cy = virtualHeight * 0.205f + floatY + bannerOffsetY;

                if (_bannerGlowBitmap != null)
                {
                    float glowPulse = 0.75f + 0.25f * (float)Math.Sin(_background.AnimTime * 2.4f);
                    byte glowAlpha = (byte)(36 * glowPulse * alphaRatio);
                    _bannerGlowPaint.Color = new SKColor(255, 255, 255, glowAlpha);
                    var glowRect = new SKRect(cx - dstW * 0.56f, cy - dstH * 0.68f, cx + dstW * 0.56f, cy + dstH * 0.68f);
                    canvas.DrawBitmap(_bannerGlowBitmap, glowRect, _bannerGlowPaint);
                }

                _bannerPaint.Color = new SKColor(255, 255, 255, bannerAlpha);
                var dstRect = new SKRect(cx - dstW * 0.5f, cy - dstH * 0.5f, cx + dstW * 0.5f, cy + dstH * 0.5f);
                canvas.DrawBitmap(_bannerBitmap, srcRect, dstRect, _bannerPaint);
            }

            canvas.Restore();
        }
    }
}
