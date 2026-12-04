using System;
using System.Collections.Generic;
using System.Windows.Input;
using SpaceInvaders.Services;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Controls
{
    // Верхняя полоса вкладок (4+ разделов) с плавно скользящей нижней линией-индикатором
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class UnderlineTabBar : ContentView
    {
        public static readonly BindableProperty ItemsSourceProperty = BindableProperty.Create(
            nameof(ItemsSource), typeof(IList<SegmentedTabItem>), typeof(UnderlineTabBar), null,
            propertyChanged: OnItemsSourceChanged);

        public static readonly BindableProperty SelectedKeyProperty = BindableProperty.Create(
            nameof(SelectedKey), typeof(string), typeof(UnderlineTabBar), null,
            defaultBindingMode: BindingMode.TwoWay,
            propertyChanged: OnSelectedKeyChanged);

        public static readonly BindableProperty CommandProperty = BindableProperty.Create(
            nameof(Command), typeof(ICommand), typeof(UnderlineTabBar), null);

        private readonly List<Label> _labels = new List<Label>();
        private readonly List<View> _hitBoxes = new List<View>();
        private IThemeService _themeService;
        private ILocalizationService _localizationService;
        private int _selectedIndex = -1;
        private double _lastLayoutWidth = -1;
        private bool _isScrollable;
        private const double ScrollableTabWidth = 96;
        private const double TabSpacing = 4;

        public event EventHandler<string> SelectedKeyChanged;

        public IList<SegmentedTabItem> ItemsSource
        {
            get => (IList<SegmentedTabItem>)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public string SelectedKey
        {
            get => (string)GetValue(SelectedKeyProperty);
            set => SetValue(SelectedKeyProperty, value);
        }

        public ICommand Command
        {
            get => (ICommand)GetValue(CommandProperty);
            set => SetValue(CommandProperty, value);
        }

        public UnderlineTabBar()
        {
            InitializeComponent();
            IndicatorGrid.SizeChanged += OnGridSizeChanged;
            TabScroll.SizeChanged += OnGridSizeChanged;
            ApplyThemeColors();
        }

        protected override void OnParentSet()
        {
            base.OnParentSet();
            if (Parent != null)
            {
                if (Application.Current != null)
                {
                    Application.Current.RequestedThemeChanged -= OnRequestedThemeChanged;
                    Application.Current.RequestedThemeChanged += OnRequestedThemeChanged;
                }
                _themeService = App.GetService<IThemeService>();
                if (_themeService != null)
                {
                    _themeService.ThemeChanged -= OnThemeChanged;
                    _themeService.ThemeChanged += OnThemeChanged;
                }
                _localizationService = App.GetService<ILocalizationService>();
                ApplyThemeColors();
                UpdateIndicatorPosition(animate: false);
            }
            else
            {
                if (Application.Current != null)
                {
                    Application.Current.RequestedThemeChanged -= OnRequestedThemeChanged;
                }
                if (_themeService != null)
                {
                    _themeService.ThemeChanged -= OnThemeChanged;
                }
            }
        }

        private void OnRequestedThemeChanged(object sender, AppThemeChangedEventArgs e)
        {
            Device.BeginInvokeOnMainThread(ApplyThemeColors);
        }

        private void OnThemeChanged(string _)
        {
            Device.BeginInvokeOnMainThread(ApplyThemeColors);
        }

        private static void OnItemsSourceChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is UnderlineTabBar bar)
            {
                bar.RebuildTabs();
            }
        }

        private static void OnSelectedKeyChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is UnderlineTabBar bar)
            {
                bar.SyncSelectedIndexFromKey(animate: true);
            }
        }

        private void OnGridSizeChanged(object sender, EventArgs e)
        {
            double viewport = TabScroll.Width;
            if (viewport <= 0 || Math.Abs(viewport - _lastLayoutWidth) <= 0.5)
            {
                return;
            }

            _lastLayoutWidth = viewport;
            ApplyContentWidth(viewport);
            UpdateIndicatorPosition(animate: false);
        }

        // До 4 вкладок делим ширину поровну, свыше 4 — фиксированная ширина и горизонтальная прокрутка
        private void ApplyContentWidth(double viewport)
        {
            int count = ItemsSource?.Count ?? 0;
            if (viewport <= 0 || count <= 0) return;

            _isScrollable = count > 4;
            TabContentGrid.WidthRequest = _isScrollable
                ? count * ScrollableTabWidth + TabSpacing * (count - 1)
                : viewport;
        }

        private void RebuildTabs()
        {
            _lastLayoutWidth = -1;
            _isScrollable = false;
            _ = TabScroll.ScrollToAsync(0, 0, false);
            _labels.Clear();
            _hitBoxes.Clear();
            TabsGrid.Children.Clear();
            TabsGrid.ColumnDefinitions.Clear();
            IndicatorGrid.ColumnDefinitions.Clear();

            var items = ItemsSource;
            if (items == null || items.Count == 0)
            {
                IndicatorBar.IsVisible = false;
                return;
            }

            IndicatorBar.IsVisible = true;
            _isScrollable = items.Count > 4;
            for (int i = 0; i < items.Count; i++)
            {
                var width = _isScrollable
                    ? new GridLength(ScrollableTabWidth)
                    : GridLength.Star;
                TabsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = width });
                IndicatorGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = width });

                var item = items[i];
                var container = new Grid
                {
                    MinimumHeightRequest = 44,
                    Padding = new Thickness(2, 10),
                    BackgroundColor = Color.Transparent
                };

                var label = new Label
                {
                    Text = item?.Title ?? string.Empty,
                    FontSize = 13,
                    FontAttributes = FontAttributes.Bold,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    LineBreakMode = _isScrollable ? LineBreakMode.NoWrap : LineBreakMode.TailTruncation,
                    MaxLines = 1,
                    InputTransparent = true
                };
                AutomationProperties.SetIsInAccessibleTree(label, false);

                container.Children.Add(label);
                AutomationProperties.SetIsInAccessibleTree(container, true);

                string capturedKey = item?.Key;
                var tap = new TapGestureRecognizer();
                tap.Tapped += (s, e) => OnTabTapped(capturedKey);
                container.GestureRecognizers.Add(tap);

                Grid.SetColumn(container, i);
                TabsGrid.Children.Add(container);
                _labels.Add(label);
                _hitBoxes.Add(container);
            }

            ApplyContentWidth(TabScroll.Width);
            SyncSelectedIndexFromKey(animate: false);
        }

        private void OnTabTapped(string key)
        {
            if (!IsEnabled || string.IsNullOrEmpty(key)) return;
            ClickSounds.Play(ClickSoundKind.Select);
            if (string.Equals(SelectedKey, key, StringComparison.Ordinal)) return;

            SelectedKey = key;
            SelectedKeyChanged?.Invoke(this, key);
            if (Command != null && Command.CanExecute(key))
            {
                Command.Execute(key);
            }
        }

        private void SyncSelectedIndexFromKey(bool animate)
        {
            var items = ItemsSource;
            if (items == null || items.Count == 0)
            {
                _selectedIndex = -1;
                return;
            }

            int idx = -1;
            if (!string.IsNullOrEmpty(SelectedKey))
            {
                for (int i = 0; i < items.Count; i++)
                {
                    if (string.Equals(items[i]?.Key, SelectedKey, StringComparison.Ordinal))
                    {
                        idx = i;
                        break;
                    }
                }
            }

            if (idx < 0) idx = 0;
            _selectedIndex = idx;
            ApplyThemeColors();
            UpdateIndicatorPosition(animate);
        }

        private void UpdateIndicatorPosition(bool animate)
        {
            int count = ItemsSource?.Count ?? 0;
            if (IndicatorBar == null || count <= 0 || _selectedIndex < 0)
            {
                return;
            }

            double spacing = TabSpacing;
            double viewport = TabScroll.Width;
            double contentWidth = _isScrollable
                ? count * ScrollableTabWidth + spacing * (count - 1)
                : Math.Max(0, viewport);
            if (contentWidth <= 0) return;

            double colWidth = (contentWidth - spacing * (count - 1)) / count;
            if (colWidth <= 0) return;

            double targetX = _selectedIndex * (colWidth + spacing);
            ViewExtensions.CancelAnimations(IndicatorBar);
            if (animate)
            {
                _ = IndicatorBar.TranslateTo(targetX, 0, 400, OverlayAnimator.EaseOutQuart);
            }
            else
            {
                IndicatorBar.TranslationX = targetX;
            }

            if (_isScrollable && _selectedIndex < _hitBoxes.Count)
            {
                // Даём раскладке завершиться и мягко центрируем выбранную вкладку
                var target = _hitBoxes[_selectedIndex];
                Device.StartTimer(TimeSpan.FromMilliseconds(30), () =>
                {
                    if (TabScroll.Width > 0)
                    {
                        _ = TabScroll.ScrollToAsync(target, ScrollToPosition.Center, animate);
                    }
                    return false;
                });
            }
        }

        private void ApplyThemeColors()
        {
            // Полоса вкладок лежит прямо поверх живого тёмного космоса в любой теме
            Color activeColor = Color.FromHex("#7DD3FC");
            Color inactiveColor = Color.FromHex("#94A3B8");

            if (IndicatorBar != null)
            {
                IndicatorBar.BackgroundColor = activeColor;
            }

            string selectedSuffix = _localizationService?.CurrentLanguage == "en" ? "selected" : "выбрано";

            for (int i = 0; i < _labels.Count; i++)
            {
                bool active = i == _selectedIndex;
                var label = _labels[i];
                label.TextColor = active ? activeColor : inactiveColor;

                if (i < _hitBoxes.Count)
                {
                    string title = label.Text ?? string.Empty;
                    AutomationProperties.SetName(
                        _hitBoxes[i],
                        active ? $"{title}, {selectedSuffix}" : title);
                }
            }
        }
    }
}
