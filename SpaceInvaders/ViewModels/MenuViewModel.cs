using System;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Input;
using SkiaSharp;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering;
using SpaceInvaders.Services;
using Xamarin.Essentials;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления главного меню с одной стеклянной кнопкой «Новая игра» и живым фоном
    public class MenuViewModel : BaseViewModel
    {
        private readonly LocalizationResourceManager _loc = LocalizationResourceManager.Instance;
        private readonly SpaceBackgroundRenderer _background = new SpaceBackgroundRenderer();

        private SKBitmap _bannerBitmap;
        private string _loadedLang;
        private readonly SKPaint _bannerPaint = new SKPaint
        {
            IsAntialias = false,
            FilterQuality = SKFilterQuality.None
        };
        private readonly SKPaint _bannerGlowPaint = new SKPaint
        {
            IsAntialias = true,
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 14f)
        };

        private readonly FrameLoop _loop;

        public event Action RequestInvalidateBackground;
        public event Action RequestStartNewGame;
        public event Action RequestStartEndlessMode;
        public event Action RequestOpenScores;
        public event Action RequestOpenSettings;
        public event Action RequestOpenAbout;
        public event Action RequestOpenDebugMenu;

        public string NewGameText => _loc["Menu_NewGame"];
        public string EndlessModeText => _loc["Menu_EndlessMode"];
        public string ScoresText => _loc["Menu_Scores"];
        public string SettingsText => _loc["Menu_Settings"];
        public string AboutText => _loc["Menu_About"];
        public string DebugMenuText => _loc["Menu_DebugMenu"];
        public bool ShowEndlessButton => Preferences.Get(GameConfig.TutorialCompletedKey, false);
        public bool ShowDebugButton => DebugSettings.Enabled;

        public string VersionText
        {
            get
            {
                string ver = AppInfo.VersionString;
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

        public ICommand NewGameCommand { get; }
        public ICommand EndlessModeCommand { get; }
        public ICommand OpenScoresCommand { get; }
        public ICommand OpenSettingsCommand { get; }
        public ICommand OpenAboutCommand { get; }
        public ICommand OpenDebugMenuCommand { get; }

        public MenuViewModel()
        {
            _loop = new FrameLoop(StepBackground);
            _loc.PropertyChanged += OnLocalizationChanged;
            EnsureBannerLoaded();

            NewGameCommand = new Command(() =>
            {
                RequestStartNewGame?.Invoke();
            });

            EndlessModeCommand = new Command(() =>
            {
                RequestStartEndlessMode?.Invoke();
            });

            OpenScoresCommand = new Command(() =>
            {
                RequestOpenScores?.Invoke();
            });

            OpenSettingsCommand = new Command(() =>
            {
                RequestOpenSettings?.Invoke();
            });

            OpenAboutCommand = new Command(() =>
            {
                RequestOpenAbout?.Invoke();
            });

            OpenDebugMenuCommand = new Command(() =>
            {
                RequestOpenDebugMenu?.Invoke();
            });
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
            OnPropertyChanged(nameof(NewGameText));
            OnPropertyChanged(nameof(EndlessModeText));
            OnPropertyChanged(nameof(ScoresText));
            OnPropertyChanged(nameof(SettingsText));
            OnPropertyChanged(nameof(AboutText));
            OnPropertyChanged(nameof(DebugMenuText));
            EnsureBannerLoaded();
            RequestInvalidateBackground?.Invoke();
        }

        // Обновление видимости кнопки «Бесконечный режим» и статуса отладки при возврате на главный экран
        public void RefreshUnlockState()
        {
            RefreshLocalizedContent();
            OnPropertyChanged(nameof(ShowEndlessButton));
            NotifyDebugChanged();
        }

        // Обновление отображения версии и кнопки отладки после переключения скрытого режима
        public void NotifyDebugChanged()
        {
            OnPropertyChanged(nameof(ShowDebugButton));
            OnPropertyChanged(nameof(VersionText));
            OnPropertyChanged(nameof(VersionTextColor));
            OnPropertyChanged(nameof(VersionOpacity));
        }

        private void EnsureBannerLoaded()
        {
            string lang = _loc.Service?.CurrentLanguage ?? "ru";
            if (_bannerBitmap != null && _loadedLang == lang)
            {
                return;
            }

            _loadedLang = lang;
            _bannerBitmap?.Dispose();
            _bannerBitmap = null;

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

        // Убирает декоративные пиксельные звёздочки из баннера, чтобы при увеличении не было лишних точек
        private static void RemoveBannerStars(SKBitmap bmp)
        {
            if (bmp == null) return;
            int w = bmp.Width;
            int h = bmp.Height;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var c = bmp.GetPixel(x, y);
                    if (c.Alpha == 0) continue;

                    bool isStarCenter = c.Red == 255 && c.Green == 255 && c.Blue == 255;
                    bool isStarArm = c.Alpha < 190 && c.Blue == 255 && c.Green >= 200;
                    if (isStarCenter || isStarArm)
                    {
                        bmp.SetPixel(x, y, SKColors.Transparent);
                    }
                }
            }
        }

        public void StartBackgroundLoop() => _loop.Start();

        public void StopBackgroundLoop() => _loop.Stop();

        private void StepBackground(double dt)
        {
            float vh = (float)GameConfig.VirtualHeight;
            if (vh <= 0) vh = 640f;

            _background.Update((float)dt, (float)GameConfig.VirtualWidth, vh);
            RequestInvalidateBackground?.Invoke();
        }

        // Отрисовка живого космоса и увеличенного ретро-заголовка без размытия пикселей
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

            if (_bannerBitmap != null)
            {
                // Обрезаем боковые отступы баннера, чтобы надпись заняла почти всю ширину экрана
                var srcRect = new SKRect(44, 10, _bannerBitmap.Width - 44, _bannerBitmap.Height - 8);
                float dstW = vw * 0.94f;
                float dstH = 148f;
                float floatY = (float)Math.Sin(_background.AnimTime * 1.7f) * 3.5f;
                float cx = vw * 0.5f;
                float cy = virtualHeight * 0.28f + floatY;

                float glowPulse = 0.75f + 0.25f * (float)Math.Sin(_background.AnimTime * 2.4f);
                _bannerGlowPaint.Color = _loadedLang == "en"
                    ? new SKColor(0, 210, 255, (byte)(36 * glowPulse))
                    : new SKColor(255, 140, 30, (byte)(36 * glowPulse));
                canvas.DrawOval(cx, cy, dstW * 0.46f, dstH * 0.48f, _bannerGlowPaint);

                var dstRect = new SKRect(cx - dstW * 0.5f, cy - dstH * 0.5f, cx + dstW * 0.5f, cy + dstH * 0.5f);
                canvas.DrawBitmap(_bannerBitmap, srcRect, dstRect, _bannerPaint);
            }

            canvas.Restore();
        }
    }
}
