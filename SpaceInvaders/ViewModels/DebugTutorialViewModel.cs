using System;
using System.Collections.Generic;
using System.Windows.Input;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Элемент строки момента обучения в меню разработчика
    public class DebugMomentItem
    {
        public string Title { get; set; }
        public string Note { get; set; }
        public ICommand Command { get; set; }
    }

    // Элемент строки сюжетного слайда для предпросмотра
    public class DebugSlideItem
    {
        public string Title { get; set; }
        public string Note { get; set; }
        public ICommand Command { get; set; }
    }

    // Модель представления подраздела «Обучение» в меню разработчика
    public class DebugTutorialViewModel : BaseViewModel
    {
        private readonly ILocalizationService _localization;

        public bool IsDebugEnabled => DebugSettings.Enabled;
        public bool IsDebugDisabled => !DebugSettings.Enabled;

        public List<DebugSlideItem> Slides { get; private set; } = new List<DebugSlideItem>();
        public List<DebugMomentItem> Step1 { get; private set; } = new List<DebugMomentItem>();
        public List<DebugMomentItem> Step2 { get; private set; } = new List<DebugMomentItem>();
        public List<DebugMomentItem> Step3 { get; private set; } = new List<DebugMomentItem>();
        public List<DebugMomentItem> Final { get; private set; } = new List<DebugMomentItem>();

        public ICommand BackCommand { get; }
        public ICommand ResetTutorialCommand { get; }

        public event Action RequestBack;
        public event Action<DebugMoment> RequestJump;
        public event Action<bool, int> RequestPreviewSlide;
        public event Action RequestResetTutorial;

        public DebugTutorialViewModel() : this(App.GetService<ILocalizationService>())
        {
        }

        public DebugTutorialViewModel(ILocalizationService localization)
        {
            _localization = localization;
            if (_localization != null)
            {
                _localization.LanguageChanged += OnLanguageChanged;
            }

            BackCommand = new Command(() => RequestBack?.Invoke());
            ResetTutorialCommand = new Command(() => RequestResetTutorial?.Invoke());

            RebuildItems();
        }

        public void Unsubscribe()
        {
            if (_localization != null)
            {
                _localization.LanguageChanged -= OnLanguageChanged;
            }
        }

        // Обновляет видимость и переводы списка при возврате на экран
        public void RefreshDebugState()
        {
            RebuildItems();
            OnPropertyChanged(nameof(IsDebugEnabled));
            OnPropertyChanged(nameof(IsDebugDisabled));
        }

        public string GetLocalized(string key, string fallback = "")
        {
            string value = _localization?.GetString(key);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }

        private void OnLanguageChanged(string _)
        {
            RebuildItems();
        }

        private void RebuildItems()
        {
            Title = GetLocalized("Debug_TutTitle", "Обучение");

            var slides = new List<DebugSlideItem>();
            for (int i = 0; i < DebugCatalog.Slides.Length; i++)
            {
                var slide = DebugCatalog.Slides[i];
                bool isEpilogue = slide.IsEpilogue;
                int index = slide.Index;

                slides.Add(new DebugSlideItem
                {
                    Title = GetLocalized(slide.TitleKey, slide.TitleKey),
                    Note = GetLocalized(slide.NoteKey, slide.NoteKey),
                    Command = new Command(() => RequestPreviewSlide?.Invoke(isEpilogue, index))
                });
            }

            var step1 = new List<DebugMomentItem>();
            var step2 = new List<DebugMomentItem>();
            var step3 = new List<DebugMomentItem>();
            var final = new List<DebugMomentItem>();

            for (int i = 0; i < DebugCatalog.Moments.Length; i++)
            {
                var info = DebugCatalog.Moments[i];
                DebugMoment moment = info.Moment;

                var item = new DebugMomentItem
                {
                    Title = GetLocalized(info.TitleKey, info.TitleKey),
                    Note = GetLocalized(info.NoteKey, info.NoteKey),
                    Command = new Command(() => RequestJump?.Invoke(moment))
                };

                switch (info.Group)
                {
                    case DebugGroup.Step1:
                        step1.Add(item);
                        break;
                    case DebugGroup.Step2:
                        step2.Add(item);
                        break;
                    case DebugGroup.Step3:
                        step3.Add(item);
                        break;
                    case DebugGroup.Final:
                        final.Add(item);
                        break;
                }
            }

            Slides = slides;
            Step1 = step1;
            Step2 = step2;
            Step3 = step3;
            Final = final;

            OnPropertyChanged(nameof(Slides));
            OnPropertyChanged(nameof(Step1));
            OnPropertyChanged(nameof(Step2));
            OnPropertyChanged(nameof(Step3));
            OnPropertyChanged(nameof(Final));
        }
    }
}
