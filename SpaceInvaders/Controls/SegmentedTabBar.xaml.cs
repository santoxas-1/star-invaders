using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using SpaceInvaders.Services;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Controls
{
    // Сегментированный переключатель (2-3 вкладки) с плавно скользящей капсулой без бликов
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class SegmentedTabBar : ContentView
    {
        public static readonly BindableProperty ItemsSourceProperty = BindableProperty.Create(
            nameof(ItemsSource), typeof(IList<SegmentedTabItem>), typeof(SegmentedTabBar), null,
            propertyChanged: OnItemsSourceChanged);

        public static readonly BindableProperty SelectedKeyProperty = BindableProperty.Create(
            nameof(SelectedKey), typeof(string), typeof(SegmentedTabBar), null,
            defaultBindingMode: BindingMode.TwoWay,
            propertyChanged: OnSelectedKeyChanged);

        public static readonly BindableProperty CommandProperty = BindableProperty.Create(
            nameof(Command), typeof(ICommand), typeof(SegmentedTabBar), null);

        public static readonly BindableProperty FontSizeProperty = BindableProperty.Create(
            nameof(FontSize), typeof(double), typeof(SegmentedTabBar), 13d,
            propertyChanged: OnItemsSourceChanged);

        private readonly List<Label> _labels = new List<Label>();
        private readonly List<View> _hitBoxes = new List<View>();
        private IThemeService _themeService;
        private ILocalizationService _localizationService;
        private int _selectedIndex = -1;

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

        public double FontSize
        {
            get => (double)GetValue(FontSizeProperty);
            set => SetValue(FontSizeProperty, value);
        }

        public SegmentedTabBar()
        {
            InitializeComponent();
            ContentGrid.SizeChanged += OnContentGridSizeChanged;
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
                UpdateSelectionVisuals(animate: false);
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
            if (bindable is SegmentedTabBar bar)
            {
                bar.RebuildTabs();
            }
        }

        private static void OnSelectedKeyChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is SegmentedTabBar bar)
            {
                bar.SyncSelectedIndexFromKey(animate: true);
            }
        }

        private void OnContentGridSizeChanged(object sender, EventArgs e)
        {
            UpdateThumbPosition(animate: false);
        }

        private void RebuildTabs()
        {
            _labels.Clear();
            _hitBoxes.Clear();

            for (int i = ContentGrid.Children.Count - 1; i >= 0; i--)
            {
                if (ContentGrid.Children[i] != ThumbFrame)
                {
                    ContentGrid.Children.RemoveAt(i);
                }
            }

            ContentGrid.ColumnDefinitions.Clear();

            var items = ItemsSource;
            if (items == null || items.Count == 0)
            {
                ThumbFrame.IsVisible = false;
                return;
            }

            ThumbFrame.IsVisible = true;
            for (int i = 0; i < items.Count; i++)
            {
                ContentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });

                var item = items[i];
                var container = new Grid
                {
                    MinimumHeightRequest = 40,
                    Padding = new Thickness(4, 6),
                    BackgroundColor = Color.Transparent
                };

                var label = new Label
                {
                    Text = item?.Title ?? string.Empty,
                    FontSize = FontSize,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    LineBreakMode = LineBreakMode.WordWrap,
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
                ContentGrid.Children.Add(container);
                _labels.Add(label);
                _hitBoxes.Add(container);
            }

            SyncSelectedIndexFromKey(animate: false);
        }

        private void OnTabTapped(string key)
        {
            if (!IsEnabled || string.IsNullOrEmpty(key))
            {
                return;
            }

            if (string.Equals(SelectedKey, key, StringComparison.Ordinal))
            {
                return;
            }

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

            if (idx < 0)
            {
                idx = 0;
            }

            _selectedIndex = idx;
            UpdateSelectionVisuals(animate);
        }

        private void UpdateSelectionVisuals(bool animate)
        {
            ApplyThemeColors();
            UpdateThumbPosition(animate);
        }

        private void UpdateThumbPosition(bool animate)
        {
            int count = ItemsSource?.Count ?? 0;
            if (ThumbFrame == null || count <= 0 || _selectedIndex < 0 || ContentGrid.Width <= 0)
            {
                return;
            }

            double spacing = ContentGrid.ColumnSpacing;
            double colWidth = (ContentGrid.Width - spacing * (count - 1)) / count;
            if (colWidth <= 0) return;

            double targetX = _selectedIndex * (colWidth + spacing);

            ViewExtensions.CancelAnimations(ThumbFrame);
            if (animate)
            {
                _ = ThumbFrame.TranslateTo(targetX, 0, 160, Easing.CubicOut);
            }
            else
            {
                ThumbFrame.TranslationX = targetX;
            }
        }

        private bool IsLightEffective()
        {
            var theme = _themeService?.CurrentTheme;
            if (string.Equals(theme, "light", StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(theme, "dark", StringComparison.OrdinalIgnoreCase)) return false;
            return Application.Current != null && Application.Current.RequestedTheme == OSAppTheme.Light;
        }

        private void ApplyThemeColors()
        {
            bool isLight = IsLightEffective();

            if (ThumbFrame != null)
            {
                ThumbFrame.BackgroundColor = isLight
                    ? Color.FromHex("#1F6FEB")
                    : Color.FromHex("#2E7DD3FC");
                ThumbFrame.BorderColor = isLight
                    ? Color.FromHex("#1557C0")
                    : Color.FromHex("#88BAE6FD");
            }

            Color activeText = isLight ? Color.White : Color.FromHex("#F0F6FC");
            Color inactiveText = isLight ? Color.FromHex("#1E293B") : Color.FromHex("#94A3B8");
            string selectedSuffix = _localizationService?.CurrentLanguage == "en" ? "selected" : "выбрано";

            for (int i = 0; i < _labels.Count; i++)
            {
                bool active = i == _selectedIndex;
                var label = _labels[i];
                label.TextColor = active ? activeText : inactiveText;
                label.FontAttributes = active ? FontAttributes.Bold : FontAttributes.None;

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
