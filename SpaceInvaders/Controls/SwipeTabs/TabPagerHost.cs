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
        double _pageGap = DefaultPageGap;
        double _translation;
        bool _animating;
        int _animatingTarget;

        public TabPagerHost()
        {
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

        /// <summary>Зазор между соседними страницами в DIP: виден в момент перелистывания.</summary>
        /// <remarks>Равен отступу карточки от края экрана (20 dp), чтобы щель выглядела «своей».</remarks>
        public const double DefaultPageGap = 20;

        /// <summary>Доля ширины страницы, на которой зазор раскрывается полностью.</summary>
        const double GapFullFraction = 0.15;

        /// <summary>Зазор между соседними страницами в DIP.</summary>
        public double PageGap
        {
            get => _pageGap;
            set
            {
                if (value < 0)
                    return;

                _pageGap = value;
                UpdatePageGap();
            }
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
            if (_animating)
                FinishSettle();

            if (target == _selectedIndex)
                return;

            int from = _selectedIndex;
            int skipped = Math.Abs(target - from) - 1;
            uint duration = animated ? (uint)Math.Min(650, 380 + 100 * skipped) : 0;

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
                FinishSettle();

            ConfigureLogic();
            return _logic.TryBegin(x, y);
        }

        public PagerDragOutcome HandleTouchMove(float x, float y)
        {
            var outcome = _logic.Decide(x, y);
            if (outcome == PagerDragOutcome.Horizontal)
            {
                _logic.DragTo(x);
                _translation = _selectedIndex * PageWidth + _logic.Offset;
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

        void RaisePageSelected(int index)
        {
            if (index < 0 || index >= _strip.PageCount)
                return;

            _selectedIndex = index;
            _translation = index * PageWidth;
            ConfigureLogic();
            PageSelected?.Invoke(this, index);
        }

        void ApplyTranslation()
        {
            _strip.TranslationX = -_translation;
            UpdatePageGap();
        }

        /// <summary>
        /// Раздвигает соседние страницы на зазор, пока карусель едет между ними.
        /// Страницы не сжимаются: каждая сдвигается от границы на половину зазора,
        /// поэтому в покое страница занимает экран полностью, а новая выезжает ровно от края.
        /// </summary>
        void UpdatePageGap()
        {
            var pages = _strip.Pages;
            int count = pages.Count;
            if (count == 0)
                return;

            double width = PageWidth;
            double halfGap = 0;
            int boundary = 0;

            // Зазор нужен только там, где стык двух страниц реально виден в кадре.
            // У краёв (перетаскивание за первую/последнюю страницу) стык вне экрана —
            // сдвигать страницы нельзя, иначе у края появляется полоска фона.
            if (width > 0 && count > 1)
            {
                double maxTranslation = (count - 1) * width;
                bool seamVisible = _translation > 0.5 && _translation < maxTranslation - 0.5;

                if (seamVisible)
                {
                    double position = _translation / width;
                    double fraction = Math.Min(position - Math.Floor(position), 1 - (position - Math.Floor(position)));
                    double open = Math.Min(1, fraction / GapFullFraction);
                    halfGap = _pageGap * open / 2;
                    boundary = Math.Min((int)Math.Floor(position), count - 2);
                }
            }

            for (var i = 0; i < count; i++)
            {
                var page = pages[i];
                if (page != null)
                    page.TranslationX = halfGap <= 0 ? 0 : (i <= boundary ? -halfGap : halfGap);
            }
        }

        /// <summary>Доводка к странице: анимированно или мгновенно, если анимировать нечего.</summary>
        void RunSettle(int targetIndex)
        {
            int target = ClampIndex(targetIndex);
            double to = target * PageWidth;

            if (Math.Abs(to - _translation) < 0.5)
            {
                SnapTo(target);
                return;
            }

            _animating = true;
            _animatingTarget = target;

            var animation = new Animation(v =>
            {
                _translation = v;
                ApplyTranslation();
            }, _translation, to, Easing.Linear);

            animation.Commit(this, SettleAnimationName, 16, SettleDurationMs, PagerEasing,
                (v, c) => CompleteSettle(), () => false);
        }

        void CompleteSettle()
        {
            if (!_animating)
                return;

            _animating = false;
            SnapTo(_animatingTarget);
        }

        void FinishSettle()
        {
            if (!_animating)
                return;

            this.AbortAnimation(SettleAnimationName);
            CompleteSettle();
        }

        void SnapTo(int targetIndex)
        {
            int target = ClampIndex(targetIndex);
            _selectedIndex = target;
            _translation = target * PageWidth;
            ApplyTranslation();
            ConfigureLogic();
        }

        /// <summary>Программный перелист: та же доводка, но от текущей страницы к целевой.</summary>
        void AnimateTo(int targetIndex, uint durationMs)
        {
            _animating = true;
            _animatingTarget = targetIndex;

            double to = targetIndex * PageWidth;
            var animation = new Animation(v =>
            {
                _translation = v;
                ApplyTranslation();
            }, _translation, to, Easing.Linear);

            animation.Commit(this, SettleAnimationName, 16, durationMs, PagerEasing,
                (v, c) => CompleteSettle(), () => false);
        }

        const string SettleAnimationName = "TabPagerSettle";
        const uint SettleDurationMs = 520;

        /// <summary>Мягкий разгон и мягкое торможение без отскока — доводка ощущается плавной.</summary>
        static readonly Easing PagerEasing = Easing.SinInOut;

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

            public IReadOnlyList<View> Pages => _pages;

            public int PageCount => _pages.Count;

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
                double width = 0;
                double height = heightConstraint;

                foreach (var page in _pages)
                {
                    var request = page.Measure(widthConstraint, heightConstraint);
                    width = Math.Max(width, request.Request.Width);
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

                for (var i = 0; i < count; i++)
                {
                    var page = _pages[i];
                    if (page == null)
                        continue;

                    page.Layout(new Rectangle(x + i * pageWidth, y, pageWidth, height));
                }
            }
        }
    }
}