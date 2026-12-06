using System;
using System.Collections.Generic;
using Xamarin.Forms;

namespace SpaceInvaders.Controls.SwipeTabs
{
    /// <summary>
    /// Контейнер вкладок-страниц, которые листаются горизонтальным свайпом.
    /// Сам держит только ленту страниц; жест забирает нативный рендерер
    /// (см. SpaceInvaders.Android.Renderers.TabPagerHostRenderer).
    /// Лента страниц всегда разложена подряд, а карусель возит её сдвигом — так
    /// перелистывание не требует повторной раскладки и не дёргается на краях.
    /// </summary>
    public sealed class TabPagerHost : Layout<View>
    {
        readonly HorizontalStrip _strip = new HorizontalStrip();
        readonly PagerGestureLogic _logic = new PagerGestureLogic();

        int _selectedIndex;
        double _pageWidth;
        double _translation;
        double _dragBaseTranslation;
        bool _animating;
        int _animatingTarget;

        public TabPagerHost()
        {
            _strip.HorizontalPadding = DefaultPageHorizontalPadding;
            Children.Add(_strip);
        }

        /// <summary>Страница сменилась по свайпу или тапу: подписчики обновляют индикатор и грузят данные.</summary>
        public event EventHandler<int> PageSelected;

        public static readonly BindableProperty IsSwipeEnabledProperty = BindableProperty.Create(
            nameof(IsSwipeEnabled), typeof(bool), typeof(TabPagerHost), true,
            propertyChanged: (b, o, n) => ((TabPagerHost)b).OnSwipeEnabledChanged());

        /// <summary>Выключено, когда поверх открыт оверлей — тогда свайп не должен работать.</summary>
        public bool IsSwipeEnabled
        {
            get => (bool)GetValue(IsSwipeEnabledProperty);
            set => SetValue(IsSwipeEnabledProperty, value);
        }

        /// <summary>Активная страница (0 — самая левая).</summary>
        public int SelectedIndex => _selectedIndex;

        /// <summary>Боковой отступ содержимого внутри каждой страницы в DIP.</summary>
        /// <remarks>Сама полоса страницы тянется от края до края экрана, а контент внутри сдвинут на эти поля.</remarks>
        public const double DefaultPageHorizontalPadding = 20;

        public static readonly BindableProperty PageHorizontalPaddingProperty = BindableProperty.Create(
            nameof(PageHorizontalPadding), typeof(double), typeof(TabPagerHost), DefaultPageHorizontalPadding,
            coerceValue: (b, v) => Math.Max(0, (double)v),
            propertyChanged: (b, o, n) => ((TabPagerHost)b).OnPageHorizontalPaddingChanged((double)n));

        /// <summary>Боковой отступ содержимого внутри каждой страницы в DIP (в покое совпадает с полями панели).</summary>
        public double PageHorizontalPadding
        {
            get => (double)GetValue(PageHorizontalPaddingProperty);
            set => SetValue(PageHorizontalPaddingProperty, value);
        }

        public int PageCount => _strip.PageCount;

        /// <summary>Ширина одной страницы в DIP (равна ширине видимой области).</summary>
        public double PageWidth => _pageWidth > 0 ? _pageWidth : Math.Max(1, Width);

        /// <summary>Текущий сдвиг ленты в DIP (для отладки жеста).</summary>
        public double TranslationDip => _translation;

        /// <summary>Тело вкладок, которое ездит под пальцем (нужно для скелетона и тестов).</summary>
        public IReadOnlyList<View> Pages => _strip.Pages;

        /// <summary>Заменяет набор страниц (обычно по одному разу при создании панели).</summary>
        public void SetPages(IReadOnlyList<View> pages, int selectedIndex = 0)
        {
            FinishSettle();
            _strip.SetPages(pages);
            _selectedIndex = ClampIndex(selectedIndex);
            _translation = _selectedIndex * PageWidth;
            ApplyTranslation();
            ConfigureLogic();
            ForceLayout();
        }

        /// <summary>Перелистнуть на вкладку программно (тап по переключателю вкладок).</summary>
        public void SelectIndex(int index, bool animated)
        {
            if (_strip.PageCount == 0)
                return;

            int target = ClampIndex(index);
            bool hasPendingMotion = _animating || Math.Abs(_translation - target * PageWidth) > 0.5;
            if (_animating)
                CancelAnimationInPlace();

            if (target == _selectedIndex && !hasPendingMotion)
                return;

            int from = _selectedIndex;
            int skipped = Math.Max(0, Math.Abs(target - from) - 1);
            uint duration = animated ? (uint)Math.Min(MaxTabSwitchDurationMs, MaxSettleDurationMs + TabSwitchStepMs * skipped) : 0;

            if (target != _selectedIndex)
                RaisePageSelected(target);

            if (duration == 0)
            {
                SnapTo(target);
                return;
            }

            AnimateTo(target, duration);
        }

        /// <summary>Экранные жесты ниже — их вызывает нативный рендерер. Координаты и скорость в DIP.</summary>
        public bool HandleTouchBegin(float x, float y)
        {
            if (!IsSwipeEnabled)
                return false;

            if (_animating)
                CancelAnimationInPlace();

            ConfigureLogic();
            _dragBaseTranslation = _translation;
            return _logic.TryBegin(x, y);
        }

        public PagerDragOutcome HandleTouchMove(float x, float y)
        {
            var outcome = _logic.Decide(x, y);
            if (outcome == PagerDragOutcome.Horizontal)
            {
                _logic.DragTo(x);
                _translation = ClampDragTranslation(_dragBaseTranslation + _logic.Offset);
                ApplyTranslation();
            }

            return outcome;
        }

        public void HandleTouchEnd(float velocityX)
        {
            if (!_logic.IsDragging)
            {
                _logic.Cancel();
                RunSettle(_selectedIndex);
                return;
            }

            var settle = _logic.Release(velocityX);
            if (settle.TargetIndex != _selectedIndex)
                RaisePageSelected(settle.TargetIndex);

            RunSettle(settle.TargetIndex);
        }

        public void HandleTouchCancel()
        {
            bool wasDragging = _logic.IsDragging;
            _logic.Cancel();

            if (wasDragging)
                RunSettle(_selectedIndex);
            else
                SnapTo(_selectedIndex);
        }

        protected override SizeRequest OnMeasure(double widthConstraint, double heightConstraint)
        {
            var stripRequest = _strip.Measure(widthConstraint, heightConstraint);
            double width = double.IsInfinity(widthConstraint) ? stripRequest.Request.Width : widthConstraint;
            double height = double.IsInfinity(heightConstraint) ? stripRequest.Request.Height : heightConstraint;
            return new SizeRequest(new Size(Math.Max(0, width), Math.Max(0, height)));
        }

        protected override void LayoutChildren(double x, double y, double width, double height)
        {
            if (width > 0)
                _pageWidth = width;

            int count = Math.Max(1, _strip.PageCount);
            _strip.Layout(new Rectangle(x, y, width * count, height));
            ApplyTranslation();
        }

        protected override void OnSizeAllocated(double width, double height)
        {
            base.OnSizeAllocated(width, height);

            if (width > 0 && Math.Abs(width - _pageWidth) > 0.5)
            {
                _pageWidth = width;
                _translation = _selectedIndex * PageWidth;
                ApplyTranslation();
            }

            if (width > 0)
                ConfigureLogic();
        }

        void ConfigureLogic()
        {
            _logic.Enabled = IsSwipeEnabled;
            _logic.Configure(_strip.PageCount, _selectedIndex, (float)PageWidth);
        }

        void OnSwipeEnabledChanged()
        {
            _logic.Enabled = IsSwipeEnabled;
        }

        void OnPageHorizontalPaddingChanged(double padding)
        {
            _strip.HorizontalPadding = padding;
            InvalidateMeasure();
            ForceLayout();
        }

        void RaisePageSelected(int index)
        {
            if (index < 0 || index >= _strip.PageCount)
                return;

            // Текущее _translation не сбрасываем: доезд должен стартовать от реальной позиции ленты.
            _selectedIndex = index;
            ConfigureLogic();
            PageSelected?.Invoke(this, index);
        }

        void ApplyTranslation()
        {
            _strip.TranslationX = -_translation;
        }

        double ClampDragTranslation(double raw)
        {
            double width = PageWidth;
            double maxTranslation = Math.Max(0, (_strip.PageCount - 1) * width);
            double edgeCap = width * PagerGestureLogic.EdgeResistance;

            if (raw < 0)
            {
                double clamped = _dragBaseTranslation > 0.5
                    ? raw * PagerGestureLogic.EdgeResistance
                    : raw;
                return Math.Max(-edgeCap, clamped);
            }

            if (raw > maxTranslation)
            {
                double excess = raw - maxTranslation;
                double clamped = _dragBaseTranslation < maxTranslation - 0.5
                    ? maxTranslation + excess * PagerGestureLogic.EdgeResistance
                    : raw;
                return Math.Min(maxTranslation + edgeCap, clamped);
            }

            return raw;
        }

        /// <summary>Длительность доводки после свайпа: масштабируется по оставшемуся пути (220–650 мс).</summary>
        public static uint ComputeSettleDurationMs(double distance, double pageWidth)
        {
            double absDistance = Math.Abs(distance);
            double safeWidth = Math.Max(1.0, pageWidth);
            double ratio = Math.Min(1.0, absDistance / safeWidth);
            return (uint)Math.Round(MinSettleDurationMs + (MaxSettleDurationMs - MinSettleDurationMs) * ratio);
        }

        /// <summary>Доводка к странице после пальца: подхватывает движение и мягко тормозит.</summary>
        void RunSettle(int targetIndex)
        {
            int target = ClampIndex(targetIndex);
            double to = target * PageWidth;
            double distance = Math.Abs(to - _translation);

            if (distance < 0.5)
            {
                SnapTo(target);
                return;
            }

            uint duration = ComputeSettleDurationMs(distance, PageWidth);
            StartStripAnimation(target, to, duration, SwipeSettleEasing);
        }

        void CompleteSettle(bool cancelled)
        {
            if (cancelled || !_animating)
                return;

            _animating = false;
            SnapTo(_animatingTarget);
        }

        void CancelAnimationInPlace()
        {
            if (!_animating)
                return;

            _animating = false;
            this.AbortAnimation(SettleAnimationName);
        }

        void FinishSettle()
        {
            if (!_animating)
                return;

            _animating = false;
            this.AbortAnimation(SettleAnimationName);
            SnapTo(_animatingTarget);
        }

        void SnapTo(int targetIndex)
        {
            int target = ClampIndex(targetIndex);
            _selectedIndex = target;
            _translation = target * PageWidth;
            ApplyTranslation();
            ConfigureLogic();
        }

        /// <summary>Программный перелист (тап по вкладке): мягкий старт и мягкое торможение от текущей позиции.</summary>
        void AnimateTo(int targetIndex, uint durationMs)
        {
            double to = targetIndex * PageWidth;
            if (Math.Abs(to - _translation) < 0.5)
            {
                SnapTo(targetIndex);
                return;
            }

            StartStripAnimation(targetIndex, to, durationMs, TabSwitchEasing);
        }

        void StartStripAnimation(int targetIndex, double to, uint durationMs, Easing easing)
        {
            _animating = true;
            _animatingTarget = targetIndex;

            var animation = new Animation(v =>
            {
                _translation = v;
                ApplyTranslation();
            }, _translation, to, Easing.Linear);

            animation.Commit(this, SettleAnimationName, 16, durationMs, easing,
                (v, c) => CompleteSettle(c), () => false);
        }

        const string SettleAnimationName = "TabPagerSettle";
        const uint MinSettleDurationMs = 220;
        const uint MaxSettleDurationMs = 650;
        const uint TabSwitchStepMs = 90;
        const uint MaxTabSwitchDurationMs = 1000;

        /// <summary>После отпускания пальца: сразу продолжает ход без паузы на старте и мягко тормозит.</summary>
        static readonly Easing SwipeSettleEasing = Easing.CubicOut;

        /// <summary>При тапе по вкладке: мягкий старт с места и мягкое торможение у цели.</summary>
        static readonly Easing TabSwitchEasing = Easing.SinInOut;

        static int ClampIndex(int index, int pageCount)
        {
            if (pageCount <= 0)
                return 0;
            if (index < 0)
                return 0;
            return index > pageCount - 1 ? pageCount - 1 : index;
        }

        int ClampIndex(int index) => ClampIndex(index, _strip.PageCount);

        /// <summary>Лента страниц: стоят подряд навсегда, двигается только её сдвиг.</summary>
        sealed class HorizontalStrip : Layout<View>
        {
            readonly List<View> _pages = new List<View>();
            double _horizontalPadding;

            public IReadOnlyList<View> Pages => _pages;

            public int PageCount => _pages.Count;

            public double HorizontalPadding
            {
                get => _horizontalPadding;
                set
                {
                    double clamped = Math.Max(0, value);
                    if (Math.Abs(_horizontalPadding - clamped) < 0.01)
                        return;

                    _horizontalPadding = clamped;
                    InvalidateMeasure();
                    ForceLayout();
                }
            }

            public void SetPages(IReadOnlyList<View> pages)
            {
                foreach (var page in _pages)
                    Children.Remove(page);

                _pages.Clear();

                if (pages != null)
                {
                    foreach (var page in pages)
                    {
                        if (page == null)
                            continue;

                        _pages.Add(page);
                        Children.Add(page);
                    }
                }

                ForceLayout();
            }

            protected override SizeRequest OnMeasure(double widthConstraint, double heightConstraint)
            {
                double pad = _horizontalPadding;
                double pageConstraint = double.IsInfinity(widthConstraint)
                    ? widthConstraint
                    : Math.Max(0, widthConstraint - 2 * pad);
                double width = 0;
                double height = heightConstraint;

                foreach (var page in _pages)
                {
                    var request = page.Measure(pageConstraint, heightConstraint);
                    width = Math.Max(width, request.Request.Width + 2 * pad);
                    if (heightConstraint <= 0 || double.IsInfinity(heightConstraint))
                        height = Math.Max(height, request.Request.Height);
                }

                if (double.IsInfinity(height) || height <= 0)
                    height = 0;
                if (double.IsInfinity(width))
                    width = 0;

                return new SizeRequest(new Size(width, height));
            }

            protected override void LayoutChildren(double x, double y, double width, double height)
            {
                int count = _pages.Count;
                if (count == 0)
                    return;

                double pageWidth = width / count;

                if (pageWidth <= 0)
                    return;

                // Каждая страница занимает полный слот width/count, но её содержимое
                // отступает на HorizontalPadding с обеих сторон — в покое те же поля 20 dp,
                // а при свайпе полотно не обрезается в 20 dp от края экрана.
                double pad = Math.Min(_horizontalPadding, pageWidth / 2);
                double contentWidth = Math.Max(0, pageWidth - 2 * pad);

                for (var i = 0; i < count; i++)
                {
                    var page = _pages[i];
                    if (page == null)
                        continue;

                    page.Layout(new Rectangle(x + i * pageWidth + pad, y, contentWidth, height));
                }
            }
        }
    }
}