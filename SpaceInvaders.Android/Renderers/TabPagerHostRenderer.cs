using Android.Content;
using Android.Views;
using SpaceInvaders.Controls.SwipeTabs;
using Xamarin.Forms;
using Xamarin.Forms.Platform.Android;

[assembly: ExportRenderer(typeof(TabPagerHost), typeof(SpaceInvaders.Droid.Renderers.TabPagerHostRenderer))]

namespace SpaceInvaders.Droid.Renderers
{
    /// <summary>
    /// Перехватывает горизонтальный свайп над вкладками, пока вертикальные списки внутри
    /// спокойно прокручиваются: решение принимается только когда горизонталь заметно перевесила.
    /// Содержимое вкладок раскладывает <see cref="VisualElementPackager"/>.
    /// </summary>
    public sealed class TabPagerHostRenderer : VisualElementRenderer<TabPagerHost>
    {
        /// <summary>Полоса у краёв экрана, где свайп не начинаем (случайные касания).</summary>
        const float EdgeDeadZoneDip = 20f;

        /// <summary>Запас к системному порогу касания, чтобы не спорить с мелкими тапами.</summary>
        const float ExtraSlopDip = 2f;

        VisualElementPackager _packager;
        VelocityTracker _velocityTracker;

        bool _tracking;
        bool _dragging;
        float _downXDip;
        float _downYDip;
        float _slopDip;

        public TabPagerHostRenderer(Context context) : base(context)
        {
            float density = context.Resources.DisplayMetrics.Density;
            int systemSlop = ViewConfiguration.Get(context)?.ScaledTouchSlop ?? 0;
            _slopDip = systemSlop / density + ExtraSlopDip;
            SetClipChildren(true);
        }

        protected override void OnElementChanged(ElementChangedEventArgs<TabPagerHost> e)
        {
            base.OnElementChanged(e);

            if (e.OldElement != null)
            {
                _packager?.Dispose();
                _packager = null;
                CancelGesture();
            }

            if (e.NewElement != null)
            {
                _packager = new VisualElementPackager(this);
                _packager.Load();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _packager?.Dispose();
                _packager = null;
                ReleaseVelocityTracker();
            }

            base.Dispose(disposing);
        }

        public override bool DispatchTouchEvent(MotionEvent e)
        {
            switch (e.ActionMasked)
            {
                case MotionEventActions.Down:
                    BeginGesture(e);
                    break;

                case MotionEventActions.Move:
                    _velocityTracker?.AddMovement(e);

                    // Ведём страницу прямо здесь: после перехвата Xamarin ставит на вьюху
                    // свой слушатель касаний, и OnTouchEvent для MOVE уже не вызывается.
                    if (TrackMove(e))
                        return true;
                    break;

                case MotionEventActions.Up:
                case MotionEventActions.Cancel:
                    if (_tracking && _dragging)
                    {
                        EndGesture(e, e.ActionMasked == MotionEventActions.Cancel);
                        return true;
                    }
                    break;
            }

            return base.DispatchTouchEvent(e);
        }

        /// <summary>Ведёт страницу за пальцем; возвращает true, если жест уже наш.</summary>
        bool TrackMove(MotionEvent e)
        {
            if (!_tracking)
                return false;

            if (!_dragging)
            {
                if (!ShouldTrackMove(e))
                    return false;

                _dragging = true;
                Parent?.RequestDisallowInterceptTouchEvent(true);
            }

            Element?.HandleTouchMove(ToDip(e.GetX()), ToDip(e.GetY()));
            return true;
        }

        public override bool OnInterceptTouchEvent(MotionEvent ev)
        {
            switch (ev.ActionMasked)
            {
                case MotionEventActions.Down:
                    return false;

                case MotionEventActions.Move:
                    if (_dragging)
                        return true;

                    if (!_tracking)
                        return false;

                    _velocityTracker?.AddMovement(ev);

                    if (ShouldTrackMove(ev))
                    {
                        _dragging = true;
                        Parent?.RequestDisallowInterceptTouchEvent(true);
                        return true;
                    }

                    return false;

                default:
                    return false;
            }
        }

        public override bool OnTouchEvent(MotionEvent e)
        {
            switch (e.ActionMasked)
            {
                case MotionEventActions.Down:
                    if (!_tracking)
                        BeginGesture(e);
                    return _tracking;

                case MotionEventActions.Move:
                    if (!_tracking)
                        return false;

                    _velocityTracker?.AddMovement(e);

                    if (_dragging)
                    {
                        Element?.HandleTouchMove(ToDip(e.GetX()), ToDip(e.GetY()));
                        return true;
                    }

                    if (ShouldTrackMove(e))
                        _dragging = true;

                    return _dragging;

                case MotionEventActions.Up:
                    EndGesture(e, cancelled: false);
                    return true;

                case MotionEventActions.Cancel:
                    EndGesture(e, cancelled: true);
                    return true;
            }

            return false;
        }

        void BeginGesture(MotionEvent e)
        {
            if (e.PointerCount > 1)
            {
                CancelGesture();
                return;
            }

            float density = Resources.DisplayMetrics.Density;
            float x = ToDip(e.GetX());
            float y = ToDip(e.GetY());
            float widthDip = Width / density;

            bool insideDeadZone = x < EdgeDeadZoneDip || x > widthDip - EdgeDeadZoneDip;
            if (insideDeadZone)
            {
                CancelGesture();
                return;
            }

            var element = Element;
            if (element == null)
            {
                CancelGesture();
                return;
            }

            ReleaseVelocityTracker();
            _velocityTracker = VelocityTracker.Obtain();
            _velocityTracker?.AddMovement(e);

            _downXDip = x;
            _downYDip = y;
            _dragging = false;
            _tracking = element.HandleTouchBegin(x, y);
        }

        bool ShouldTrackMove(MotionEvent e)
        {
            float x = ToDip(e.GetX());
            float y = ToDip(e.GetY());

            float dx = System.Math.Abs(x - _downXDip);
            float dy = System.Math.Abs(y - _downYDip);

            if (dx < _slopDip && dy < _slopDip)
                return false;

            var outcome = Element?.HandleTouchMove(x, y) ?? PagerDragOutcome.Ignore;

            if (outcome == PagerDragOutcome.Vertical)
            {
                CancelGesture();
                return false;
            }

            return outcome == PagerDragOutcome.Horizontal;
        }

        void EndGesture(MotionEvent e, bool cancelled)
        {
            if (_tracking && !cancelled)
            {
                _velocityTracker?.AddMovement(e);
                _velocityTracker?.ComputeCurrentVelocity(1000);

                float velocityDip = 0f;
                if (_dragging && _velocityTracker != null)
                {
                    float density = Resources.DisplayMetrics.Density;
                    velocityDip = _velocityTracker.XVelocity / density;
                }

                if (_dragging)
                    Element?.HandleTouchEnd(velocityDip);
                else
                    Element?.HandleTouchCancel();
            }
            else if (_tracking)
            {
                Element?.HandleTouchCancel();
            }

            CancelGesture();
        }

        void CancelGesture()
        {
            _tracking = false;
            _dragging = false;
            ReleaseVelocityTracker();
        }

        void ReleaseVelocityTracker()
        {
            _velocityTracker?.Recycle();
            _velocityTracker = null;
        }

        float ToDip(float px) => px / Resources.DisplayMetrics.Density;
    }
}