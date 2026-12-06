using System;
using SkiaSharp;
using SkiaSharp.Views.Forms;
using Xamarin.Forms;

namespace SpaceInvaders.Controls
{
    // Тонкая неоновая шкала состояния корпуса или щита в шапке магазина
    public sealed class ShopStatBarView : ContentView
    {
        public static readonly BindableProperty ProgressProperty = BindableProperty.Create(
            nameof(Progress), typeof(double), typeof(ShopStatBarView), 0.5d,
            propertyChanged: OnVisualPropertyChanged);

        public static readonly BindableProperty FillColorProperty = BindableProperty.Create(
            nameof(FillColor), typeof(Color), typeof(ShopStatBarView), Color.FromHex("#3FB950"),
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

        public double Progress
        {
            get => (double)GetValue(ProgressProperty);
            set => SetValue(ProgressProperty, value);
        }

        public Color FillColor
        {
            get => (Color)GetValue(FillColorProperty);
            set => SetValue(FillColorProperty, value);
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
            HeightRequest = 7;

            _canvasView = new SKCanvasView
            {
                InputTransparent = true,
                HorizontalOptions = LayoutOptions.FillAndExpand,
                VerticalOptions = LayoutOptions.FillAndExpand
            };
            _canvasView.PaintSurface += OnPaintSurface;
            Content = _canvasView;
        }

        private static void OnVisualPropertyChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is ShopStatBarView bar)
            {
                bar._canvasView?.InvalidateSurface();
            }
        }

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

            double clamped = Math.Max(0.0, Math.Min(1.0, Progress));
            if (clamped <= 0.001) return;

            float fillW = Math.Max(h, (float)(w * clamped));
            _paint.Color = FillColor.ToSKColor();
            canvas.DrawRoundRect(0, 0, fillW, h, radius, radius, _paint);
        }
    }
}
