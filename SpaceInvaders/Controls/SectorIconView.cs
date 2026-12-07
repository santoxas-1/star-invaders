using System;
using SkiaSharp;
using SkiaSharp.Views.Forms;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering.Game;
using Xamarin.Forms;

namespace SpaceInvaders.Controls
{
    // Векторный значок узла карты секторов для легенды (?) — рисуется тем же кодом, что и узлы на карте
    public sealed class SectorIconView : ContentView
    {
        public static readonly BindableProperty SectorTypeProperty = BindableProperty.Create(
            nameof(SectorType), typeof(SectorType), typeof(SectorIconView), SectorType.Patrol,
            propertyChanged: OnVisualPropertyChanged);

        private readonly SKCanvasView _canvasView;
        private readonly SKPaint _fillPaint = new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = true };
        private readonly SKPaint _strokePaint = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round,
            IsAntialias = true
        };
        private readonly SKPath _path = new SKPath();

        public SectorType SectorType
        {
            get => (SectorType)GetValue(SectorTypeProperty);
            set => SetValue(SectorTypeProperty, value);
        }

        public SectorIconView()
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

        private static void OnVisualPropertyChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is SectorIconView view)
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

            float s = Math.Min(w, h);
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float radius = s * 0.44f;

            SKColor typeColor = SectorMapRenderer.GetSectorColor(SectorType);

            _fillPaint.Color = new SKColor(12, 18, 30, 235);
            canvas.DrawCircle(cx, cy, radius, _fillPaint);

            _fillPaint.Color = new SKColor(typeColor.Red, typeColor.Green, typeColor.Blue, 46);
            canvas.DrawCircle(cx, cy, radius - 1f, _fillPaint);

            _strokePaint.Color = typeColor;
            _strokePaint.StrokeWidth = Math.Max(1.6f, s * 0.06f);
            canvas.DrawCircle(cx, cy, radius, _strokePaint);

            float iconScale = radius / 14f;
            canvas.Save();
            canvas.Translate(cx, cy);
            canvas.Scale(iconScale, iconScale);
            SectorMapRenderer.DrawSectorIcon(
                canvas,
                _path,
                _fillPaint,
                _strokePaint,
                0f,
                0f,
                14f * 0.58f,
                SectorType,
                typeColor);
            canvas.Restore();
        }
    }
}
