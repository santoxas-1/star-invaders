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

    // Модель представления экрана меню разработчика
    public class DebugMenuViewModel : BaseViewModel
    {
        public bool IsDebugEnabled => DebugSettings.Enabled;
        public bool IsDebugDisabled => !DebugSettings.Enabled;

        public List<DebugSlideItem> Slides { get; } = new List<DebugSlideItem>();
        public List<DebugMomentItem> Step1 { get; } = new List<DebugMomentItem>();
        public List<DebugMomentItem> Step2 { get; } = new List<DebugMomentItem>();
        public List<DebugMomentItem> Step3 { get; } = new List<DebugMomentItem>();
        public List<DebugMomentItem> Final { get; } = new List<DebugMomentItem>();

        public ICommand BackCommand { get; }
        public ICommand ResetTutorialCommand { get; }

        public event Action RequestBack;
        public event Action<DebugMoment> RequestJump;
        public event Action<bool, int> RequestPreviewSlide;
        public event Action RequestResetTutorial;

        public DebugMenuViewModel()
        {
            Title = "Меню разработчика";

            BackCommand = new Command(() => RequestBack?.Invoke());
            ResetTutorialCommand = new Command(() => RequestResetTutorial?.Invoke());

            for (int i = 0; i < DebugCatalog.Slides.Length; i++)
            {
                var slide = DebugCatalog.Slides[i];
                bool isEpilogue = slide.IsEpilogue;
                int index = slide.Index;

                Slides.Add(new DebugSlideItem
                {
                    Title = slide.Title,
                    Note = slide.Note,
                    Command = new Command(() => RequestPreviewSlide?.Invoke(isEpilogue, index))
                });
            }

            for (int i = 0; i < DebugCatalog.Moments.Length; i++)
            {
                var info = DebugCatalog.Moments[i];
                DebugMoment moment = info.Moment;

                var item = new DebugMomentItem
                {
                    Title = info.Title,
                    Note = info.Note,
                    Command = new Command(() => RequestJump?.Invoke(moment))
                };

                switch (info.Group)
                {
                    case DebugGroup.Step1:
                        Step1.Add(item);
                        break;
                    case DebugGroup.Step2:
                        Step2.Add(item);
                        break;
                    case DebugGroup.Step3:
                        Step3.Add(item);
                        break;
                    case DebugGroup.Final:
                        Final.Add(item);
                        break;
                }
            }
        }

        // Обновляет видимость списка при возврате на экран
        public void RefreshDebugState()
        {
            OnPropertyChanged(nameof(IsDebugEnabled));
            OnPropertyChanged(nameof(IsDebugDisabled));
        }
    }
}
