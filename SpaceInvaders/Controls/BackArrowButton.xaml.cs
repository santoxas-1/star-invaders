using System;
using System.Windows.Input;
using SkiaSharp;
using SkiaSharp.Views.Forms;
using SpaceInvaders.Services;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Controls
{
    // Квадратная кнопка «Назад» 40×40 с геометрически отцентрированной векторной стрелкой
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class BackArrowButton : ContentView
    {
        private static readonly SKColor LightArrowColor = SKColor.Parse("#16202A");
        private static readonly SKColor DarkArrowColor = SKColor.Parse("#F0F6FC");

        private readonly SKPaint _arrowPaint = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round,
            IsAntialias = true
        };

        private bool _isAnimatingTap;
        private IThemeService _themeService;

        public static readonly BindableProperty CommandProperty = BindableProperty.Create(
            nameof(Command), typeof(ICommand), typeof(BackArrowButton));

        public ICommand Command
        {
            get => (ICommand)GetValue(CommandProperty);
            set => SetValue(CommandProperty, value);
        }

        public BackArrowButton()
        {
            InitializeComponent();
        }

        protected override void OnParentSet()
        {
            base.OnParentSet();
            ViewExtensions.CancelAnimations(this);
            Scale = 1.0;
            _isAnimatingTap = false;

            if (Parent != null)
            {
                if (Application.Current != null)
                {
                    Application.Current.RequestedThemeChanged -= OnRequestedThemeChanged;
                    Application.Current.RequestedThemeChanged += OnRequestedThemeChanged;
                }

                _themeService = App.GetService<IThemeService>();
                if (_themeService != null)
                {
                    _themeService.ThemeChanged -= OnThemeChanged;
                    _themeService.ThemeChanged += OnThemeChanged;
                }
                ArrowCanvas?.InvalidateSurface();
            }
            else
            {
                if (Application.Current != null)
                {
                    Application.Current.RequestedThemeChanged -= OnRequestedThemeChanged;
                }
                if (_themeService != null)
                {
                    _themeService.ThemeChanged -= OnThemeChanged;
                }
            }
        }

        private void OnRequestedThemeChanged(object sender, AppThemeChangedEventArgs e)
        {
            Device.BeginInvokeOnMainThread(() => ArrowCanvas?.InvalidateSurface());
        }

        private void OnThemeChanged(string _)
        {
            Device.BeginInvokeOnMainThread(() => ArrowCanvas?.InvalidateSurface());
        }

        private void OnPaintSurface(object sender, SKPaintSurfaceEventArgs e)
        {
            var canvas = e.Surface.Canvas;
            canvas.Clear(SKColors.Transparent);

            float w = e.Info.Width;
            float h = e.Info.Height;
            if (w <= 0 || h <= 0) return;

            bool isLight = Application.Current?.RequestedTheme == OSAppTheme.Light;
            _arrowPaint.Color = isLight ? LightArrowColor : DarkArrowColor;
            _arrowPaint.StrokeWidth = Math.Max(2f, w * 0.056f);

            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float halfSpan = w * 0.205f;
            float wing = w * 0.145f;

            float leftX = cx - halfSpan;
            float rightX = cx + halfSpan;

            canvas.DrawLine(leftX, cy, rightX, cy, _arrowPaint);

            using (var chevron = new SKPath())
            {
                chevron.MoveTo(leftX + wing, cy - wing);
                chevron.LineTo(leftX, cy);
                chevron.LineTo(leftX + wing, cy + wing);
                canvas.DrawPath(chevron, _arrowPaint);
            }
        }

        private async void OnTapped(object sender, EventArgs e)
        {
            if (!IsEnabled || _isAnimatingTap) return;

            var command = Command;
            if (command != null && !command.CanExecute(null)) return;

            ClickSounds.Play(ClickSoundKind.Tap);

            _isAnimatingTap = true;
            try
            {
                await this.ScaleTo(0.92, 75, Easing.CubicOut);
                if (IsEnabled && command != null && command.CanExecute(null))
                {
                    command.Execute(null);
                }
                await this.ScaleTo(1.0, 80, Easing.CubicOut);
            }
            catch
            {
            }
            finally
            {
                Scale = 1.0;
                _isAnimatingTap = false;
            }
        }
    }
}
