using System;
using SkiaSharp;
using SkiaSharp.Views.Forms;
using Xamarin.Forms;

namespace SpaceInvaders.Controls
{
    // Тонкая неоновая шкала состояния корпуса с предпросмотром прибавки и плавным заполнением
    public sealed class ShopStatBarView : ContentView
    {
        public static readonly BindableProperty ProgressProperty = BindableProperty.Create(
            nameof(Progress), typeof(double), typeof(ShopStatBarView), 0.5d,
            propertyChanged: OnProgressChanged);

        public static readonly BindableProperty PreviewProgressProperty = BindableProperty.Create(
            nameof(PreviewProgress), typeof(double), typeof(ShopStatBarView), 0.0d,
            propertyChanged: OnVisualPropertyChanged);

        public static readonly BindableProperty FillColorProperty = BindableProperty.Create(
            nameof(FillColor), typeof(Color), typeof(ShopStatBarView), Color.FromHex("#3FB950"),
            propertyChanged: OnVisualPropertyChanged);

        public static readonly BindableProperty PreviewColorProperty = BindableProperty.Create(
            nameof(PreviewColor), typeof(Color), typeof(ShopStatBarView), Color.FromHex("#7786EFAC"),
            propertyChanged: OnVisualPropertyChanged);

        public static readonly BindableProperty TrackColorProperty = BindableProperty.Create(
            nameof(TrackColor), typeof(Color), typeof(ShopStatBarView), Color.FromHex("#243FB950"),
            propertyChanged: OnVisualPropertyChanged);

        private readonly SKCanvasView _canvasView;
        private readonly SKPaint _paint = new SKPaint
        {
            Style = SKPaintStyle.Fill,
            IsAntialias = true
        };
        private double _displayedProgress = 0.5d;
        private bool _hasInitialProgress;

        public double Progress
        {
            get => (double)GetValue(ProgressProperty);
            set => SetValue(ProgressProperty, value);
        }

        public double PreviewProgress
        {
            get => (double)GetValue(PreviewProgressProperty);
            set => SetValue(PreviewProgressProperty, value);
        }

        public Color FillColor
        {
            get => (Color)GetValue(FillColorProperty);
            set => SetValue(FillColorProperty, value);
        }

        public Color PreviewColor
        {
            get => (Color)GetValue(PreviewColorProperty);
            set => SetValue(PreviewColorProperty, value);
        }

        public Color TrackColor
        {
            get => (Color)GetValue(TrackColorProperty);
            set => SetValue(TrackColorProperty, value);
        }

        public ShopStatBarView()
        {
            InputTransparent = true;
            CascadeInputTransparent = true;
            HeightRequest = 8;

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

        private static void OnProgressChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (!(bindable is ShopStatBarView bar))
            {
                return;
            }

            double target = Clamp01((double)newValue);
            if (!bar._hasInitialProgress || bar.Width <= 0)
            {
                bar._hasInitialProgress = true;
                bar._displayedProgress = target;
                bar._canvasView?.InvalidateSurface();
                return;
            }

            double start = bar._displayedProgress;
            if (Math.Abs(target - start) < 0.002)
            {
                bar._displayedProgress = target;
                bar._canvasView?.InvalidateSurface();
                return;
            }

            bar.AbortAnimation("ShopHullBarFill");
            var anim = new Animation(v =>
            {
                bar._displayedProgress = v;
                bar._canvasView?.InvalidateSurface();
            }, start, target);
            anim.Commit(bar, "ShopHullBarFill", 16, 280, OverlayAnimator.EaseOutCubic);
        }

        private static void OnVisualPropertyChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is ShopStatBarView bar)
            {
                bar._canvasView?.InvalidateSurface();
            }
        }

        private static double Clamp01(double value) => Math.Max(0.0, Math.Min(1.0, value));

        private void OnPaintSurface(object sender, SKPaintSurfaceEventArgs e)
        {
            var canvas = e.Surface.Canvas;
            canvas.Clear(SKColors.Transparent);

            float w = e.Info.Width;
            float h = e.Info.Height;
            if (w <= 0 || h <= 0) return;

            float radius = h * 0.5f;
            _paint.Color = TrackColor.ToSKColor();
            canvas.DrawRoundRect(0, 0, w, h, radius, radius, _paint);

            double current = _hasInitialProgress ? Clamp01(_displayedProgress) : Clamp01(Progress);
            double preview = Clamp01(PreviewProgress);

            if (preview > current + 0.001)
            {
                float previewW = Math.Max(h, (float)(w * preview));
                _paint.Color = PreviewColor.ToSKColor();
                canvas.DrawRoundRect(0, 0, previewW, h, radius, radius, _paint);
            }

            if (current <= 0.001) return;

            float fillW = Math.Max(h, (float)(w * current));
            _paint.Color = FillColor.ToSKColor();
            canvas.DrawRoundRect(0, 0, fillW, h, radius, radius, _paint);
        }
    }
}
