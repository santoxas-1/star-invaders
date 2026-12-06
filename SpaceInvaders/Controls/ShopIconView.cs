using System;
using SkiaSharp;
using SkiaSharp.Views.Forms;
using SpaceInvaders.Models;
using Xamarin.Forms;

namespace SpaceInvaders.Controls
{
    // Векторные иконки для витрины магазина, энергожетонов и эмблемы орбитального торговца (R8)
    public sealed class ShopIconView : ContentView
    {
        public static readonly BindableProperty IconProperty = BindableProperty.Create(
            nameof(Icon), typeof(ShopIconKind), typeof(ShopIconView), ShopIconKind.EnergyToken,
            propertyChanged: OnVisualPropertyChanged);

        public static readonly BindableProperty TintColorProperty = BindableProperty.Create(
            nameof(TintColor), typeof(Color), typeof(ShopIconView), Color.FromHex("#2DD4BF"),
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
        private readonly SKPaint _glowPaint = new SKPaint
        {
            Style = SKPaintStyle.Fill,
            IsAntialias = true,
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3.5f)
        };
        private readonly SKPath _path = new SKPath();

        public ShopIconKind Icon
        {
            get => (ShopIconKind)GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }

        public Color TintColor
        {
            get => (Color)GetValue(TintColorProperty);
            set => SetValue(TintColorProperty, value);
        }

        public ShopIconView()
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
            if (bindable is ShopIconView view)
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
            float stroke = Math.Max(1.8f, s * 0.085f);

            var color = TintColor == Color.Default ? Color.FromHex("#2DD4BF") : TintColor;
            var sk = color.ToSKColor();

            _strokePaint.Color = sk;
            _strokePaint.StrokeWidth = stroke;
            _fillPaint.Color = sk;
            _glowPaint.Color = new SKColor(sk.Red, sk.Green, sk.Blue, 75);

            switch (Icon)
            {
                case ShopIconKind.MerchantEmblem:
                    DrawMerchantEmblem(canvas, cx, cy, s, stroke, sk);
                    break;
                case ShopIconKind.EnergyToken:
                    DrawEnergyToken(canvas, cx, cy, s, stroke, sk);
                    break;
                case ShopIconKind.FireRateModule:
                    DrawFireRateModule(canvas, cx, cy, s, stroke);
                    break;
                case ShopIconKind.DamageModule:
                    DrawDamageModule(canvas, cx, cy, s, stroke);
                    break;
                case ShopIconKind.ShieldModule:
                    DrawShieldModule(canvas, cx, cy, s, stroke, sk);
                    break;
                case ShopIconKind.ThrusterModule:
                    DrawThrusterModule(canvas, cx, cy, s, stroke);
                    break;
                case ShopIconKind.HullPlatingModule:
                    DrawHullPlatingModule(canvas, cx, cy, s, stroke, sk);
                    break;
                case ShopIconKind.ChainArcModule:
                    DrawChainArcModule(canvas, cx, cy, s, stroke);
                    break;
                case ShopIconKind.MultiBarrelModule:
                    DrawMultiBarrelModule(canvas, cx, cy, s, stroke);
                    break;
                case ShopIconKind.HullRepairService:
                    DrawHullRepairService(canvas, cx, cy, s, stroke, sk);
                    break;
                case ShopIconKind.LevelArrow:
                    DrawLevelArrow(canvas, cx, cy, w, h);
                    break;
                case ShopIconKind.Lock:
                    DrawLock(canvas, cx, cy, s, stroke);
                    break;
                case ShopIconKind.CloseCross:
                    DrawCloseCross(canvas, cx, cy, s, stroke);
                    break;
                case ShopIconKind.MagnetModule:
                    DrawMagnetModule(canvas, cx, cy, s, stroke);
                    break;
            }
        }

        private void DrawMerchantEmblem(SKCanvas canvas, float cx, float cy, float s, float stroke, SKColor sk)
        {
            canvas.DrawCircle(cx, cy, s * 0.34f, _glowPaint);

            // Внешнее орбитальное кольцо и визор независимого брокера
            _strokePaint.Color = new SKColor(sk.Red, sk.Green, sk.Blue, 190);
            _strokePaint.StrokeWidth = stroke * 0.85f;
            canvas.DrawOval(new SKRect(cx - s * 0.42f, cy - s * 0.16f, cx + s * 0.42f, cy + s * 0.16f), _strokePaint);

            _strokePaint.Color = sk;
            _strokePaint.StrokeWidth = stroke;

            // Силуэт шлема/капюшона торговца
            _path.Reset();
            _path.MoveTo(cx, cy - s * 0.34f);
            _path.LineTo(cx + s * 0.24f, cy - s * 0.14f);
            _path.LineTo(cx + s * 0.22f, cy + s * 0.22f);
            _path.LineTo(cx, cy + s * 0.34f);
            _path.LineTo(cx - s * 0.22f, cy + s * 0.22f);
            _path.LineTo(cx - s * 0.24f, cy - s * 0.14f);
            _path.Close();
            _fillPaint.Color = new SKColor(12, 22, 36, 220);
            canvas.DrawPath(_path, _fillPaint);
            canvas.DrawPath(_path, _strokePaint);

            // Светящийся асимметричный монокль-визор брокера
            _fillPaint.Color = new SKColor(245, 183, 0, 240);
            canvas.DrawCircle(cx + s * 0.08f, cy - s * 0.02f, s * 0.08f, _fillPaint);
            _fillPaint.Color = sk;
            canvas.DrawRect(cx - s * 0.14f, cy - s * 0.05f, s * 0.14f, s * 0.06f, _fillPaint);
        }

        private void DrawEnergyToken(SKCanvas canvas, float cx, float cy, float s, float stroke, SKColor sk)
        {
            canvas.DrawCircle(cx, cy, s * 0.30f, _glowPaint);

            // Шестиугольная капсула энергожетона с внутренней искрой
            _path.Reset();
            float rx = s * 0.32f;
            float ry = s * 0.38f;
            _path.MoveTo(cx, cy - ry);
            _path.LineTo(cx + rx, cy - ry * 0.48f);
            _path.LineTo(cx + rx, cy + ry * 0.48f);
            _path.LineTo(cx, cy + ry);
            _path.LineTo(cx - rx, cy + ry * 0.48f);
            _path.LineTo(cx - rx, cy - ry * 0.48f);
            _path.Close();

            _fillPaint.Color = new SKColor(sk.Red, sk.Green, sk.Blue, 52);
            canvas.DrawPath(_path, _fillPaint);
            canvas.DrawPath(_path, _strokePaint);

            // Внутренний разряд энергии
            _path.Reset();
            _path.MoveTo(cx + s * 0.04f, cy - s * 0.20f);
            _path.LineTo(cx - s * 0.09f, cy + s * 0.02f);
            _path.LineTo(cx + s * 0.02f, cy + s * 0.02f);
            _path.LineTo(cx - s * 0.04f, cy + s * 0.20f);
            _path.LineTo(cx + s * 0.09f, cy - s * 0.02f);
            _path.LineTo(cx - s * 0.02f, cy - s * 0.02f);
            _path.Close();
            _fillPaint.Color = new SKColor(254, 240, 138, 250);
            canvas.DrawPath(_path, _fillPaint);
        }

        private void DrawFireRateModule(SKCanvas canvas, float cx, float cy, float s, float stroke)
        {
            canvas.DrawCircle(cx, cy, s * 0.30f, _glowPaint);
            // Три скорострельных импульса вверх
            for (int i = -1; i <= 1; i++)
            {
                float x = cx + i * s * 0.16f;
                float top = cy - s * 0.32f + Math.Abs(i) * s * 0.07f;
                float bot = cy + s * 0.18f + Math.Abs(i) * s * 0.05f;
                canvas.DrawLine(x, bot, x, top, _strokePaint);
            }
            // Шеврон ускорения
            _path.Reset();
            _path.MoveTo(cx - s * 0.24f, cy + s * 0.30f);
            _path.LineTo(cx, cy + s * 0.14f);
            _path.LineTo(cx + s * 0.24f, cy + s * 0.30f);
            canvas.DrawPath(_path, _strokePaint);
        }

        private void DrawDamageModule(SKCanvas canvas, float cx, float cy, float s, float stroke)
        {
            canvas.DrawCircle(cx, cy, s * 0.30f, _glowPaint);
            float r = s * 0.28f;
            canvas.DrawCircle(cx, cy, r, _strokePaint);
            canvas.DrawCircle(cx, cy, s * 0.09f, _fillPaint);

            float outer = s * 0.40f;
            float inner = s * 0.18f;
            canvas.DrawLine(cx - outer, cy, cx - inner, cy, _strokePaint);
            canvas.DrawLine(cx + inner, cy, cx + outer, cy, _strokePaint);
            canvas.DrawLine(cx, cy - outer, cx, cy - inner, _strokePaint);
            canvas.DrawLine(cx, cy + inner, cx, cy + outer, _strokePaint);
        }

        private void DrawShieldModule(SKCanvas canvas, float cx, float cy, float s, float stroke, SKColor sk)
        {
            canvas.DrawCircle(cx, cy, s * 0.30f, _glowPaint);
            _path.Reset();
            _path.MoveTo(cx, cy - s * 0.35f);
            _path.LineTo(cx + s * 0.28f, cy - s * 0.22f);
            _path.LineTo(cx + s * 0.24f, cy + s * 0.10f);
            _path.LineTo(cx, cy + s * 0.36f);
            _path.LineTo(cx - s * 0.24f, cy + s * 0.10f);
            _path.LineTo(cx - s * 0.28f, cy - s * 0.22f);
            _path.Close();

            _fillPaint.Color = new SKColor(sk.Red, sk.Green, sk.Blue, 52);
            canvas.DrawPath(_path, _fillPaint);
            canvas.DrawPath(_path, _strokePaint);

            _strokePaint.StrokeWidth = stroke * 0.75f;
            canvas.DrawCircle(cx, cy - s * 0.02f, s * 0.11f, _strokePaint);
        }

        private void DrawThrusterModule(SKCanvas canvas, float cx, float cy, float s, float stroke)
        {
            canvas.DrawCircle(cx, cy, s * 0.30f, _glowPaint);
            // Крылья и сопло форсажа
            _path.Reset();
            _path.MoveTo(cx, cy - s * 0.34f);
            _path.LineTo(cx + s * 0.26f, cy + s * 0.12f);
            _path.LineTo(cx + s * 0.10f, cy + s * 0.06f);
            _path.LineTo(cx + s * 0.10f, cy + s * 0.22f);
            _path.LineTo(cx - s * 0.10f, cy + s * 0.22f);
            _path.LineTo(cx - s * 0.10f, cy + s * 0.06f);
            _path.LineTo(cx - s * 0.26f, cy + s * 0.12f);
            _path.Close();
            canvas.DrawPath(_path, _strokePaint);

            // Языки пламени
            canvas.DrawLine(cx - s * 0.06f, cy + s * 0.27f, cx - s * 0.06f, cy + s * 0.38f, _strokePaint);
            canvas.DrawLine(cx + s * 0.06f, cy + s * 0.27f, cx + s * 0.06f, cy + s * 0.38f, _strokePaint);
        }

        private void DrawHullPlatingModule(SKCanvas canvas, float cx, float cy, float s, float stroke, SKColor sk)
        {
            canvas.DrawCircle(cx, cy, s * 0.30f, _glowPaint);
            _path.Reset();
            _path.MoveTo(cx - s * 0.28f, cy - s * 0.18f);
            _path.LineTo(cx, cy - s * 0.34f);
            _path.LineTo(cx + s * 0.28f, cy - s * 0.18f);
            _path.LineTo(cx + s * 0.28f, cy + s * 0.18f);
            _path.LineTo(cx, cy + s * 0.34f);
            _path.LineTo(cx - s * 0.28f, cy + s * 0.18f);
            _path.Close();

            _fillPaint.Color = new SKColor(sk.Red, sk.Green, sk.Blue, 48);
            canvas.DrawPath(_path, _fillPaint);
            canvas.DrawPath(_path, _strokePaint);

            // Внутренние рёбра жёсткости
            _path.Reset();
            _path.MoveTo(cx - s * 0.16f, cy + s * 0.08f);
            _path.LineTo(cx, cy - s * 0.10f);
            _path.LineTo(cx + s * 0.16f, cy + s * 0.08f);
            canvas.DrawPath(_path, _strokePaint);
        }

        private void DrawChainArcModule(SKCanvas canvas, float cx, float cy, float s, float stroke)
        {
            canvas.DrawCircle(cx, cy, s * 0.30f, _glowPaint);
            _path.Reset();
            _path.MoveTo(cx - s * 0.26f, cy - s * 0.24f);
            _path.LineTo(cx - s * 0.02f, cy - s * 0.06f);
            _path.LineTo(cx - s * 0.12f, cy + s * 0.04f);
            _path.LineTo(cx + s * 0.26f, cy + s * 0.26f);
            canvas.DrawPath(_path, _strokePaint);

            _path.Reset();
            _path.MoveTo(cx - s * 0.02f, cy - s * 0.06f);
            _path.LineTo(cx + s * 0.24f, cy - s * 0.22f);
            canvas.DrawPath(_path, _strokePaint);

            canvas.DrawCircle(cx - s * 0.26f, cy - s * 0.24f, stroke * 0.9f, _fillPaint);
            canvas.DrawCircle(cx + s * 0.24f, cy - s * 0.22f, stroke * 0.9f, _fillPaint);
            canvas.DrawCircle(cx + s * 0.26f, cy + s * 0.26f, stroke * 0.9f, _fillPaint);
        }

        private void DrawMultiBarrelModule(SKCanvas canvas, float cx, float cy, float s, float stroke)
        {
            canvas.DrawCircle(cx, cy, s * 0.32f, _glowPaint);
            // Веер из 3 расходящихся стволов и яркое ядро
            canvas.DrawLine(cx, cy + s * 0.28f, cx, cy - s * 0.34f, _strokePaint);
            canvas.DrawLine(cx - s * 0.06f, cy + s * 0.26f, cx - s * 0.28f, cy - s * 0.24f, _strokePaint);
            canvas.DrawLine(cx + s * 0.06f, cy + s * 0.26f, cx + s * 0.28f, cy - s * 0.24f, _strokePaint);

            canvas.DrawCircle(cx, cy + s * 0.24f, s * 0.10f, _fillPaint);
        }

        private void DrawHullRepairService(SKCanvas canvas, float cx, float cy, float s, float stroke, SKColor sk)
        {
            canvas.DrawCircle(cx, cy, s * 0.30f, _glowPaint);
            float r = s * 0.33f;
            _fillPaint.Color = new SKColor(sk.Red, sk.Green, sk.Blue, 45);
            canvas.DrawCircle(cx, cy, r, _fillPaint);
            canvas.DrawCircle(cx, cy, r, _strokePaint);

            // Медицинско-ремонтный крест корпуса
            float arm = s * 0.18f;
            float thick = Math.Max(stroke * 1.3f, s * 0.11f);
            _fillPaint.Color = sk;
            canvas.DrawRoundRect(cx - arm, cy - thick * 0.5f, arm * 2f, thick, thick * 0.35f, thick * 0.35f, _fillPaint);
            canvas.DrawRoundRect(cx - thick * 0.5f, cy - arm, thick, arm * 2f, thick * 0.35f, thick * 0.35f, _fillPaint);
        }

        private void DrawLevelArrow(SKCanvas canvas, float cx, float cy, float w, float h)
        {
            float stroke = Math.Max(2.0f, h * 0.18f);
            _strokePaint.StrokeWidth = stroke;

            float halfW = w * 0.36f;
            float headLen = Math.Min(halfW * 0.85f, h * 0.35f);
            float leftX = cx - halfW;
            float rightX = cx + halfW;

            canvas.DrawLine(leftX, cy, rightX, cy, _strokePaint);

            _path.Reset();
            _path.MoveTo(rightX - headLen, cy - headLen);
            _path.LineTo(rightX, cy);
            _path.LineTo(rightX - headLen, cy + headLen);
            canvas.DrawPath(_path, _strokePaint);
        }

        private void DrawLock(SKCanvas canvas, float cx, float cy, float s, float stroke)
        {
            _strokePaint.StrokeWidth = Math.Max(1.6f, stroke * 0.95f);
            float bodyW = s * 0.56f;
            float bodyH = s * 0.40f;
            float bodyLeft = cx - bodyW * 0.5f;
            float bodyTop = cy - s * 0.04f;

            float shackleR = s * 0.17f;
            _path.Reset();
            _path.MoveTo(cx - shackleR, bodyTop);
            _path.LineTo(cx - shackleR, bodyTop - s * 0.12f);
            _path.ArcTo(
                new SKRect(cx - shackleR, bodyTop - s * 0.12f - shackleR, cx + shackleR, bodyTop - s * 0.12f + shackleR),
                180f, 180f, false);
            _path.LineTo(cx + shackleR, bodyTop);
            canvas.DrawPath(_path, _strokePaint);

            float radius = s * 0.10f;
            canvas.DrawRoundRect(bodyLeft, bodyTop, bodyW, bodyH, radius, radius, _fillPaint);
        }

        private void DrawCloseCross(SKCanvas canvas, float cx, float cy, float s, float stroke)
        {
            _strokePaint.StrokeWidth = Math.Max(2.0f, stroke * 1.15f);
            float arm = s * 0.25f;
            canvas.DrawLine(cx - arm, cy - arm, cx + arm, cy + arm, _strokePaint);
            canvas.DrawLine(cx + arm, cy - arm, cx - arm, cy + arm, _strokePaint);
        }

        private void DrawMagnetModule(SKCanvas canvas, float cx, float cy, float s, float stroke)
        {
            canvas.DrawCircle(cx, cy, s * 0.30f, _glowPaint);

            float halfW = s * 0.22f;
            float topY = cy - s * 0.24f;
            float arcBottomY = cy + s * 0.14f;

            _path.Reset();
            _path.MoveTo(cx - halfW, topY);
            _path.LineTo(cx - halfW, arcBottomY - halfW * 0.2f);
            _path.ArcTo(
                new SKRect(cx - halfW, arcBottomY - halfW, cx + halfW, arcBottomY + halfW),
                180f, -180f, false);
            _path.LineTo(cx + halfW, topY);

            _strokePaint.StrokeWidth = Math.Max(2.2f, stroke * 1.25f);
            canvas.DrawPath(_path, _strokePaint);

            // Полюсные наконечники и две дуги притяжения сверху
            _fillPaint.Color = new SKColor(254, 240, 138, 240);
            float tipH = s * 0.08f;
            canvas.DrawRect(cx - halfW - stroke * 0.55f, topY - tipH * 0.3f, stroke * 1.1f, tipH, _fillPaint);
            canvas.DrawRect(cx + halfW - stroke * 0.55f, topY - tipH * 0.3f, stroke * 1.1f, tipH, _fillPaint);

            _strokePaint.StrokeWidth = Math.Max(1.3f, stroke * 0.7f);
            _path.Reset();
            _path.MoveTo(cx - s * 0.12f, cy - s * 0.33f);
            _path.QuadTo(cx, cy - s * 0.42f, cx + s * 0.12f, cy - s * 0.33f);
            canvas.DrawPath(_path, _strokePaint);
        }
    }
}
