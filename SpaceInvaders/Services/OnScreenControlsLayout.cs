using System;

namespace SpaceInvaders.Services
{
    // Состояние нажатия трёх экранных кнопок управления
    public struct OnScreenControlState
    {
        public bool LeftHeld;
        public bool RightHeld;
        public bool FireHeld;
    }

    // Простой прямоугольник в виртуальных координатах (360 x VirtualHeight)
    public readonly struct VirtualRect
    {
        public float X { get; }
        public float Y { get; }
        public float Width { get; }
        public float Height { get; }

        public VirtualRect(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public bool Contains(float px, float py, float padding = 0f) =>
            px >= X - padding &&
            px <= X + Width + padding &&
            py >= Y - padding &&
            py <= Y + Height + padding;
    }

    // Единая геометрия и hit-testing для экранных кнопок ◀ ▶ ОГОНЬ
    public static class OnScreenControlsLayout
    {
        public const float ButtonSize = 54f;
        public const float FireWidth = 92f;
        public const float HorizontalMargin = 16f;
        public const float BottomMargin = 18f;
        public const float ButtonGap = 12f;
        public const float TouchPadding = 8f;

        public static VirtualRect GetLeftButtonRect(float virtualHeight)
        {
            float y = Math.Max(120f, virtualHeight - BottomMargin - ButtonSize);
            return new VirtualRect(HorizontalMargin, y, ButtonSize, ButtonSize);
        }

        public static VirtualRect GetRightButtonRect(float virtualHeight)
        {
            float y = Math.Max(120f, virtualHeight - BottomMargin - ButtonSize);
            return new VirtualRect(HorizontalMargin + ButtonSize + ButtonGap, y, ButtonSize, ButtonSize);
        }

        public static VirtualRect GetFireButtonRect(float virtualWidth, float virtualHeight)
        {
            float y = Math.Max(120f, virtualHeight - BottomMargin - ButtonSize);
            return new VirtualRect(virtualWidth - HorizontalMargin - FireWidth, y, FireWidth, ButtonSize);
        }

        public static OnScreenControlState EvaluateTouches(
            System.Collections.Generic.IEnumerable<(float x, float y)> virtualPoints,
            float virtualWidth,
            float virtualHeight)
        {
            var state = new OnScreenControlState();
            if (virtualPoints == null) return state;

            var left = GetLeftButtonRect(virtualHeight);
            var right = GetRightButtonRect(virtualHeight);
            var fire = GetFireButtonRect(virtualWidth, virtualHeight);

            foreach (var pt in virtualPoints)
            {
                if (left.Contains(pt.x, pt.y, TouchPadding)) state.LeftHeld = true;
                if (right.Contains(pt.x, pt.y, TouchPadding)) state.RightHeld = true;
                if (fire.Contains(pt.x, pt.y, TouchPadding)) state.FireHeld = true;
            }

            return state;
        }
    }
}
