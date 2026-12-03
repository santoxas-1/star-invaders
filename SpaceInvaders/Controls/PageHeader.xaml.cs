using System.Windows.Input;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace SpaceInvaders.Controls
{
    // Единая шапка модальных экранов (выровненный заголовок, подзаголовок и опциональная стрелка назад)
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class PageHeader : ContentView
    {
        public static readonly BindableProperty TitleProperty = BindableProperty.Create(
            nameof(Title), typeof(string), typeof(PageHeader), string.Empty);

        public static readonly BindableProperty SubtitleProperty = BindableProperty.Create(
            nameof(Subtitle), typeof(string), typeof(PageHeader), string.Empty,
            propertyChanged: OnSubtitleChanged);

        public static readonly BindableProperty TitleColorProperty = BindableProperty.Create(
            nameof(TitleColor), typeof(Color), typeof(PageHeader), Color.FromHex("#F5B700"));

        public static readonly BindableProperty ShowBackButtonProperty = BindableProperty.Create(
            nameof(ShowBackButton), typeof(bool), typeof(PageHeader), false,
            propertyChanged: OnShowBackButtonChanged);

        public static readonly BindableProperty BackCommandProperty = BindableProperty.Create(
            nameof(BackCommand), typeof(ICommand), typeof(PageHeader), null);

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        public string Subtitle
        {
            get => (string)GetValue(SubtitleProperty);
            set => SetValue(SubtitleProperty, value);
        }

        public Color TitleColor
        {
            get => (Color)GetValue(TitleColorProperty);
            set => SetValue(TitleColorProperty, value);
        }

        public bool ShowBackButton
        {
            get => (bool)GetValue(ShowBackButtonProperty);
            set => SetValue(ShowBackButtonProperty, value);
        }

        public ICommand BackCommand
        {
            get => (ICommand)GetValue(BackCommandProperty);
            set => SetValue(BackCommandProperty, value);
        }

        public bool HasSubtitle => !string.IsNullOrWhiteSpace(Subtitle);

        public PageHeader()
        {
            InitializeComponent();
            UpdateBackGutters();
        }

        private static void OnShowBackButtonChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is PageHeader header)
            {
                header.UpdateBackGutters();
            }
        }

        private void UpdateBackGutters()
        {
            var width = ShowBackButton ? new GridLength(48) : new GridLength(0);
            if (LeftColumn != null) LeftColumn.Width = width;
            if (RightColumn != null) RightColumn.Width = width;
        }

        private static void OnSubtitleChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is PageHeader header)
            {
                header.OnPropertyChanged(nameof(HasSubtitle));
            }
        }
    }
}
