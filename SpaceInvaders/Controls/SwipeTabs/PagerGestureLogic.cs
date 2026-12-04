using System;

namespace SpaceInvaders.Controls.SwipeTabs
{
    /// <summary>Что делать с жестом: ещё не решили, это вертикальная прокрутка или горизонтальный свайп.</summary>
    public enum PagerDragOutcome
    {
        Ignore,
        Vertical,
        Horizontal
    }

    /// <summary>Куда «довести» карусель после отпускания пальца.</summary>
    public readonly struct PagerSettle
    {
        public PagerSettle(int targetIndex, float targetOffset, bool animated)
        {
            TargetIndex = targetIndex;
            TargetOffset = targetOffset;
            Animated = animated;
        }

        /// <summary>Номер страницы, к которой надо приехать.</summary>
        public int TargetIndex { get; }

        /// <summary>Смещение ленты (в DIP), которое соответствует целевой странице.</summary>
        public float TargetOffset { get; }

        /// <summary>Нужно ли анимировать доводку (если пальцем сдвинули почти до нуля — не нужно).</summary>
        public bool Animated { get; }
    }

    /// <summary>
    /// Чистая логика свайпа по вкладкам: блокировка направления, сопротивление у краёв,
    /// порог перелистывания и выбор целевой страницы. Без UI — поэтому покрывается юнит-тестами.
    /// Все координаты и скорости — в DIP (плотность экрана применяет рендерер).
    /// </summary>
    public sealed class PagerGestureLogic
    {
        /// <summary>Сколько надо протащить палец, чтобы вообще решить «это свайп» (10 dp).</summary>
        public const float DirectionLockDip = 10f;

        /// <summary>Во сколько раз горизонталь должна перевесить вертикаль (доминирующее направление).</summary>
        public const float DirectionLockRatio = 1.2f;

        /// <summary>Доля ширины страницы, после которой свайп считается перелистыванием.</summary>
        public const float CommitFraction = 1f / 3f;

        /// <summary>Скорость «броска» в DIP/с, которой достаточно без прохождения доли ширины.</summary>
        public const float CommitVelocityDipPerSecond = 600f;

        /// <summary>Насколько гасится тяга пальца за краем списка (0.35 — палец едет, страница упирается).</summary>
        public const float EdgeResistance = 0.35f;

        enum DragState
        {
            None,
            Horizontal,
            Vertical
        }

        int _pageCount;
        int _currentIndex;
        float _pageWidth = 1f;
        DragState _state;
        float _startX;
        float _startY;
        float _offset;

        public bool Enabled { get; set; } = true;

        /// <summary>Сколько страниц в ленте.</summary>
        public int PageCount => _pageCount;

        /// <summary>Страница, от которой сейчас считается смещение.</summary>
        public int CurrentIndex => _currentIndex;

        /// <summary>Ширина одной страницы в DIP (равна ширине видимой области).</summary>
        public float PageWidth => _pageWidth;

        /// <summary>Текущее смещение ленты: больше нуля — открывается следующая страница.</summary>
        public float Offset => _state == DragState.Horizontal ? _offset : 0f;

        /// <summary>Жест уже опознан как горизонтальный свайп и карусель едет за пальцем.</summary>
        public bool IsDragging => _state == DragState.Horizontal;

        public void Configure(int pageCount, int currentIndex, float pageWidth)
        {
            _pageCount = Math.Max(0, pageCount);
            _currentIndex = Clamp(currentIndex);
            _pageWidth = Math.Max(1f, pageWidth);
            _state = DragState.None;
            _offset = 0f;
        }

        /// <summary>Текущая страница сменилась (например, анимация доводки завершилась).</summary>
        public void SetCurrentIndex(int index)
        {
            _currentIndex = Clamp(index);
            _offset = 0f;
            _state = DragState.None;
        }

        /// <summary>Начало касания. Возвращает true, если жест вообще может стать свайпом.</summary>
        public bool TryBegin(float x, float y)
        {
            _state = DragState.None;
            _offset = 0f;
            _startX = x;
            _startY = y;
            return Enabled && _pageCount > 1;
        }

        /// <summary>
        /// Решение о направлении жеста. Вызывать на каждом MOVE, пока жест не опознан.
        /// </summary>
        public PagerDragOutcome Decide(float x, float y)
        {
            if (_state != DragState.None)
                return _state == DragState.Horizontal ? PagerDragOutcome.Horizontal : PagerDragOutcome.Vertical;

            float dx = x - _startX;
            float dy = y - _startY;
            float absX = Math.Abs(dx);
            float absY = Math.Abs(dy);

            if (absX < DirectionLockDip && absY < DirectionLockDip)
                return PagerDragOutcome.Ignore;

            if (absX > absY * DirectionLockRatio)
            {
                _state = DragState.Horizontal;
                DragTo(x);
                return PagerDragOutcome.Horizontal;
            }

            _state = DragState.Vertical;
            return PagerDragOutcome.Vertical;
        }

        /// <summary>Ведение карусели за пальцем (вызывать только после Horizontal).</summary>
        public void DragTo(float x)
        {
            if (_state != DragState.Horizontal)
                return;

            _offset = ApplyResistance(-(x - _startX));
        }

        /// <summary>Палец отпущен: выбираем страницу и смещение для анимации доводки.</summary>
        public PagerSettle Release(float velocityX)
        {
            if (_state != DragState.Horizontal)
            {
                _state = DragState.None;
                return new PagerSettle(_currentIndex, -(0) * _pageWidth, false);
            }

            float offset = _offset;
            float velocityOffset = -velocityX;
            float absOffset = Math.Abs(offset);
            int direction = offset > 0f ? 1 : (offset < 0f ? -1 : 0);

            bool pastFraction = absOffset >= _pageWidth * CommitFraction;
            bool flick = Math.Abs(velocityOffset) >= CommitVelocityDipPerSecond &&
                         Math.Sign(velocityOffset) == direction &&
                         absOffset > DirectionLockDip;

            int target = _currentIndex;
            if (direction != 0 && (pastFraction || flick))
                target = Clamp(target + direction);

            _offset = 0f;
            _state = DragState.None;

            float targetOffset = -(target - _currentIndex) * _pageWidth;
            bool animated = Math.Abs(offset - targetOffset) > 0.5f;
            return new PagerSettle(target, targetOffset, animated);
        }

        /// <summary>Отмена свайпа без перелистывания (например, жест забрал родитель).</summary>
        public void Cancel()
        {
            _state = DragState.None;
            _offset = 0f;
        }

        /// <summary>Сопротивление у краёв: за первым и последним экраном страница едет втрое слабее.</summary>
        float ApplyResistance(float rawOffset)
        {
            float offset = rawOffset;
            if (_currentIndex <= 0 && offset < 0f)
                offset = -(-offset * EdgeResistance);
            else if (_currentIndex >= _pageCount - 1 && offset > 0f)
                offset *= EdgeResistance;

            float width = _pageWidth;
            if (offset > width)
                offset = width;
            else if (offset < -width)
                offset = -width;

            return offset;
        }

        int Clamp(int index)
        {
            if (_pageCount <= 0)
                return 0;
            if (index < 0)
                return 0;
            if (index > _pageCount - 1)
                return _pageCount - 1;
            return index;
        }
    }
}
