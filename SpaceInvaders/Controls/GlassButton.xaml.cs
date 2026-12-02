using System.Windows.Input;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Controls
{
    // Переиспользуемая полупрозрачная «стеклянная» кнопка с верхним бликом
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class GlassButton : ContentView
    {
        public static readonly BindableProperty TextProperty = BindableProperty.Create(
            nameof(Text), typeof(string), typeof(GlassButton), string.Empty);

        public static readonly BindableProperty CommandProperty = BindableProperty.Create(
            nameof(Command), typeof(ICommand), typeof(GlassButton));

        public static readonly BindableProperty FillColorProperty = BindableProperty.Create(
            nameof(FillColor), typeof(Color), typeof(GlassButton), Color.FromHex("#207DD3FC"));

        public static readonly BindableProperty BorderColorProperty = BindableProperty.Create(
            nameof(BorderColor), typeof(Color), typeof(GlassButton), Color.FromHex("#66BAE6FD"));

        public static readonly BindableProperty TextColorProperty = BindableProperty.Create(
            nameof(TextColor), typeof(Color), typeof(GlassButton), Color.FromHex("#F0F6FC"));

        public static readonly BindableProperty HighlightColorProperty = BindableProperty.Create(
            nameof(HighlightColor), typeof(Color), typeof(GlassButton), Color.FromHex("#44FFFFFF"));

        public static readonly BindableProperty HighlightMarginProperty = BindableProperty.Create(
            nameof(HighlightMargin), typeof(Thickness), typeof(GlassButton), new Thickness(14, 0));

        public static readonly BindableProperty FontSizeProperty = BindableProperty.Create(
            nameof(FontSize), typeof(double), typeof(GlassButton), 14.5);

        public static readonly BindableProperty CharacterSpacingProperty = BindableProperty.Create(
            nameof(CharacterSpacing), typeof(double), typeof(GlassButton), 1.0);

        public static readonly BindableProperty CornerRadiusProperty = BindableProperty.Create(
            nameof(CornerRadius), typeof(float), typeof(GlassButton), 14f);

        public static readonly BindableProperty ContentPaddingProperty = BindableProperty.Create(
            nameof(ContentPadding), typeof(Thickness), typeof(GlassButton), new Thickness(16, 12));

        public static readonly BindableProperty MinHeightProperty = BindableProperty.Create(
            nameof(MinHeight), typeof(double), typeof(GlassButton), 48d);

        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        public ICommand Command
        {
            get => (ICommand)GetValue(CommandProperty);
            set => SetValue(CommandProperty, value);
        }

        public Color FillColor
        {
            get => (Color)GetValue(FillColorProperty);
            set => SetValue(FillColorProperty, value);
        }

        public Color BorderColor
        {
            get => (Color)GetValue(BorderColorProperty);
            set => SetValue(BorderColorProperty, value);
        }

        public Color TextColor
        {
            get => (Color)GetValue(TextColorProperty);
            set => SetValue(TextColorProperty, value);
        }

        public Color HighlightColor
        {
            get => (Color)GetValue(HighlightColorProperty);
            set => SetValue(HighlightColorProperty, value);
        }

        public Thickness HighlightMargin
        {
            get => (Thickness)GetValue(HighlightMarginProperty);
            set => SetValue(HighlightMarginProperty, value);
        }

        public double FontSize
        {
            get => (double)GetValue(FontSizeProperty);
            set => SetValue(FontSizeProperty, value);
        }

        public double CharacterSpacing
        {
            get => (double)GetValue(CharacterSpacingProperty);
            set => SetValue(CharacterSpacingProperty, value);
        }

        public float CornerRadius
        {
            get => (float)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        public Thickness ContentPadding
        {
            get => (Thickness)GetValue(ContentPaddingProperty);
            set => SetValue(ContentPaddingProperty, value);
        }

        public double MinHeight
        {
            get => (double)GetValue(MinHeightProperty);
            set => SetValue(MinHeightProperty, value);
        }

        public GlassButton()
        {
            InitializeComponent();
            UpdateEnabledVisualState();
        }

        protected override void OnPropertyChanged(string propertyName = null)
        {
            base.OnPropertyChanged(propertyName);
            if (propertyName == IsEnabledProperty.PropertyName)
            {
                UpdateEnabledVisualState();
            }
        }

        private void UpdateEnabledVisualState()
        {
            Opacity = IsEnabled ? 1.0 : 0.42;
            if (ButtonFrame != null)
            {
                ButtonFrame.InputTransparent = !IsEnabled;
            }
        }
    }
}
