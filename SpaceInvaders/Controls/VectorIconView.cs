using System;
using SkiaSharp;
using SkiaSharp.Views.Forms;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.Controls
{
    public enum VectorIconKind
    {
        Refresh,
        Star,
        ChevronRight,
        Pause,
        Back,
        Profile,
        Offline
    }

    // Единый векторный рендерер иконок на SkiaSharp без внешних шрифтов и ассетов (R8)
    public sealed class VectorIconView : ContentView
    {
        public static readonly BindableProperty IconProperty = BindableProperty.Create(
            nameof(Icon), typeof(VectorIconKind), typeof(VectorIconView), VectorIconKind.Refresh,
            propertyChanged: OnVisualPropertyChanged);

        public static readonly BindableProperty TintColorProperty = BindableProperty.Create(
            nameof(TintColor), typeof(Color), typeof(VectorIconView), Color.White,
            propertyChanged: OnVisualPropertyChanged);

        public static readonly BindableProperty StrokeThicknessRatioProperty = BindableProperty.Create(
            nameof(StrokeThicknessRatio), typeof(double), typeof(VectorIconView), 0.10d,
            propertyChanged: OnVisualPropertyChanged);

        private readonly SKCanvasView _canvasView;
        private readonly SKPaint _strokePaint = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round,
            IsAntialias = true
        };
        private readonly SKPaint _fillPaint = new SKPaint
        {
            Style = SKPaintStyle.Fill,
            IsAntialias = true
        };
        private readonly SKPath _path = new SKPath();
        private IThemeService _themeService;

        public VectorIconKind Icon
        {
            get => (VectorIconKind)GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }

        public Color TintColor
        {
            get => (Color)GetValue(TintColorProperty);
            set => SetValue(TintColorProperty, value);
        }

        public double StrokeThicknessRatio
        {
            get => (double)GetValue(StrokeThicknessRatioProperty);
            set => SetValue(StrokeThicknessRatioProperty, value);
        }

        public VectorIconView()
        {
            InputTransparent = true;
            CascadeInputTransparent = true;
            AutomationProperties.SetIsInAccessibleTree(this, false);

            _canvasView = new SKCanvasView
            {
                InputTransparent = true,
                HorizontalOptions = LayoutOptions.FillAndExpand,
                VerticalOptions = LayoutOptions.FillAndExpand
            };
            AutomationProperties.SetIsInAccessibleTree(_canvasView, false);
            _canvasView.PaintSurface += OnPaintSurface;

            Content = _canvasView;
        }

        protected override void OnParentSet()
        {
            base.OnParentSet();
            if (Parent != null)
            {
                if (Application.Current != null)
                {
                    Application.Current.RequestedThemeChanged -= OnThemeChanged;
                    Application.Current.RequestedThemeChanged += OnThemeChanged;
                }
                _themeService = App.GetService<IThemeService>();
                if (_themeService != null)
                {
                    _themeService.ThemeChanged -= OnServiceThemeChanged;
                    _themeService.ThemeChanged += OnServiceThemeChanged;
                }
                _canvasView.InvalidateSurface();
            }
            else
            {
                if (Application.Current != null)
                {
                    Application.Current.RequestedThemeChanged -= OnThemeChanged;
                }
                if (_themeService != null)
                {
                    _themeService.ThemeChanged -= OnServiceThemeChanged;
                }
            }
        }

        private void OnThemeChanged(object sender, AppThemeChangedEventArgs e)
        {
            Device.BeginInvokeOnMainThread(() => _canvasView?.InvalidateSurface());
        }

        private void OnServiceThemeChanged(string _)
        {
            Device.BeginInvokeOnMainThread(() => _canvasView?.InvalidateSurface());
        }

        private static void OnVisualPropertyChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is VectorIconView view)
            {
                view._canvasView?.InvalidateSurface();
            }
        }

        private void OnPaintSurface(object sender, SKPaintSurfaceEventArgs e)
        {
            var canvas = e.Surface.Canvas;
            canvas.Clear(SKColors.Transparent);

            float w = e.Info.Width;
            float h = e.Info.Height;
            if (w <= 0 || h <= 0) return;

            float minSide = Math.Min(w, h);
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float stroke = Math.Max(2f, minSide * (float)StrokeThicknessRatio);

            var color = TintColor == Color.Default ? Color.White : TintColor;
            var skColor = color.ToSKColor();
            _strokePaint.Color = skColor;
            _strokePaint.StrokeWidth = stroke;
            _fillPaint.Color = skColor;

            switch (Icon)
            {
                case VectorIconKind.Refresh:
                    DrawRefresh(canvas, cx, cy, minSide, stroke);
                    break;
                case VectorIconKind.Star:
                    DrawStar(canvas, cx, cy, minSide);
                    break;
                case VectorIconKind.ChevronRight:
                    DrawChevronRight(canvas, cx, cy, minSide);
                    break;
                case VectorIconKind.Pause:
                    DrawPause(canvas, cx, cy, minSide);
                    break;
                case VectorIconKind.Back:
                    DrawBack(canvas, cx, cy, minSide);
                    break;
                case VectorIconKind.Profile:
                    DrawProfile(canvas, cx, cy, minSide);
                    break;
                case VectorIconKind.Offline:
                    DrawOffline(canvas, cx, cy, minSide);
                    break;
            }
        }

        private void DrawRefresh(SKCanvas canvas, float cx, float cy, float minSide, float stroke)
        {
            float r = minSide * 0.30f;
            var oval = new SKRect(cx - r, cy - r, cx + r, cy + r);
            _path.Reset();
            _path.AddArc(oval, -45f, 290f);
            canvas.DrawPath(_path, _strokePaint);

            // Стрелка на конце дуги (верх-право, около -45 градусов)
            float angleRad = (float)(-45.0 * Math.PI / 180.0);
            float ax = cx + r * (float)Math.Cos(angleRad);
            float ay = cy + r * (float)Math.Sin(angleRad);
            float head = Math.Max(stroke * 1.9f, minSide * 0.13f);

            _path.Reset();
            _path.MoveTo(ax - head * 0.95f, ay - head * 0.12f);
            _path.LineTo(ax + head * 0.05f, ay + head * 0.12f);
            _path.LineTo(ax - head * 0.05f, ay - head * 0.95f);
            canvas.DrawPath(_path, _strokePaint);
        }

        private void DrawStar(SKCanvas canvas, float cx, float cy, float minSide)
        {
            float outerR = minSide * 0.40f;
            float innerR = outerR * 0.44f;
            _path.Reset();

            for (int i = 0; i < 10; i++)
            {
                float r = (i % 2 == 0) ? outerR : innerR;
                double angle = -Math.PI / 2.0 + i * (Math.PI / 5.0);
                float px = cx + r * (float)Math.Cos(angle);
                float py = cy + r * (float)Math.Sin(angle);
                if (i == 0)
                {
                    _path.MoveTo(px, py);
                }
                else
                {
                    _path.LineTo(px, py);
                }
            }
            _path.Close();
            canvas.DrawPath(_path, _fillPaint);
        }

        private void DrawChevronRight(SKCanvas canvas, float cx, float cy, float minSide)
        {
            float dx = minSide * 0.16f;
            float dy = minSide * 0.28f;
            _path.Reset();
            _path.MoveTo(cx - dx * 0.6f, cy - dy);
            _path.LineTo(cx + dx, cy);
            _path.LineTo(cx - dx * 0.6f, cy + dy);
            canvas.DrawPath(_path, _strokePaint);
        }

        private void DrawPause(SKCanvas canvas, float cx, float cy, float minSide)
        {
            float barW = Math.Max(2.5f, minSide * 0.13f);
            float barH = minSide * 0.46f;
            float gap = minSide * 0.13f;
            float radius = barW * 0.45f;

            canvas.DrawRoundRect(cx - gap * 0.5f - barW, cy - barH * 0.5f, barW, barH, radius, radius, _fillPaint);
            canvas.DrawRoundRect(cx + gap * 0.5f, cy - barH * 0.5f, barW, barH, radius, radius, _fillPaint);
        }

        private void DrawBack(SKCanvas canvas, float cx, float cy, float minSide)
        {
            float head = minSide * 0.19f;
            float tipX = cx - minSide * 0.24f;
            float tailX = cx + minSide * 0.24f;

            _path.Reset();
            _path.MoveTo(tipX + head, cy - head);
            _path.LineTo(tipX, cy);
            _path.LineTo(tipX + head, cy + head);
            _path.MoveTo(tipX + 1f, cy);
            _path.LineTo(tailX, cy);
            canvas.DrawPath(_path, _strokePaint);
        }

        private void DrawProfile(SKCanvas canvas, float cx, float cy, float minSide)
        {
            // Голова и дуга плеч в единой толщине контура с иконкой обновления
            float headRadius = minSide * 0.155f;
            float headCenterY = cy - minSide * 0.15f;
            canvas.DrawCircle(cx, headCenterY, headRadius, _strokePaint);

            float shoulderHalfW = minSide * 0.29f;
            var archRect = new SKRect(
                cx - shoulderHalfW,
                cy + minSide * 0.05f,
                cx + shoulderHalfW,
                cy + minSide * 0.53f);

            _path.Reset();
            _path.AddArc(archRect, 180f, 180f);
            canvas.DrawPath(_path, _strokePaint);
        }

        private void DrawOffline(SKCanvas canvas, float cx, float cy, float minSide)
        {
            // Перечёркнутый сигнал сети
            float baseY = cy + minSide * 0.22f;
            float rOuter = minSide * 0.42f;
            float rInner = minSide * 0.24f;

            _path.Reset();
            _path.AddArc(new SKRect(cx - rOuter, baseY - rOuter, cx + rOuter, baseY + rOuter), -135f, 90f);
            _path.AddArc(new SKRect(cx - rInner, baseY - rInner, cx + rInner, baseY + rInner), -135f, 90f);
            canvas.DrawPath(_path, _strokePaint);

            canvas.DrawCircle(cx, baseY - minSide * 0.03f, Math.Max(2f, minSide * 0.055f), _fillPaint);

            float slash = minSide * 0.27f;
            _path.Reset();
            _path.MoveTo(cx - slash, cy - slash);
            _path.LineTo(cx + slash, cy + slash);
            canvas.DrawPath(_path, _strokePaint);
        }
    }
}
