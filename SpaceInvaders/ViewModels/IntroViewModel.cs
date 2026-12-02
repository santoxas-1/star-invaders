using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Input;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления 4 слайдов вступления и 2 слайдов эпилога с печатью текста и стеклянными кнопками
    public class IntroViewModel : BaseViewModel
    {
        private readonly List<IntroSlide> _slides;
        private readonly LocalizationResourceManager _loc = LocalizationResourceManager.Instance;
        private readonly DialogController _dialog = new DialogController();
        private readonly FrameLoop _loop;

        public IntroSceneRenderer Renderer { get; }
        public bool IsEpilogue { get; }
        public bool IsPreview { get; }
        public event Action RequestInvalidateCanvases;
        public event Action RequestFinishStory;

        private int _currentIndex;
        private double _slideButtonTimer;
        private bool _wasNextEnabled;

        private static double CharsPerSecond => BalanceService.Current.Config.Timings.IntroDialogCharsPerSecond;
        private static double NextButtonDelaySeconds => BalanceService.Current.Config.Timings.IntroNextButtonDelaySeconds;

        public string VisibleText => _dialog.VisibleText;

        public string SpeakerName => _loc["Story_Speaker_Ares"];
        public string SkipText => _loc["Story_Btn_Skip"];

        public string NextButtonText => _currentIndex >= _slides.Count - 1
            ? _loc[IsEpilogue ? "Story_Btn_Finish" : "Story_Btn_Launch"]
            : _loc["Story_Btn_Next"];

        public string TutorialDoneTitle => _loc["Tutorial_Done_Title"];
        public string TutorialDoneSubtitle => _loc["Tutorial_Done_Subtitle"];
        public string TutorialDoneMainMenu => _loc["Tutorial_Done_MainMenu"];

        public bool ShowExtraSegments => !IsEpilogue;

        public bool IsNextEnabled => _slideButtonTimer >= NextButtonDelaySeconds;

        public double NextButtonOpacity
        {
            get
            {
                if (IsNextEnabled) return 1.0;
                double progress = Math.Max(0, _slideButtonTimer / NextButtonDelaySeconds);
                return 0.35 + 0.15 * progress;
            }
        }

        // Единое голубое матовое стекло для всех кнопок слайдов
        public Color GlassBackgroundColor => _currentIndex >= _slides.Count - 1
            ? Color.FromHex("#267DD3FC")
            : Color.FromHex("#207DD3FC");

        public Color GlassBorderColor => _currentIndex >= _slides.Count - 1
            ? Color.FromHex("#78BAE6FD")
            : Color.FromHex("#66BAE6FD");

        public Color Segment0Color => GetSegmentColor(0);
        public Color Segment1Color => GetSegmentColor(1);
        public Color Segment2Color => GetSegmentColor(2);
        public Color Segment3Color => GetSegmentColor(3);

        public SlideMood CurrentMood => CurrentSlide.Mood;
        public bool IsTyping => _dialog.IsTyping;

        private IntroSlide CurrentSlide => _slides[_currentIndex];

        public ICommand NextCommand { get; }
        public ICommand SkipCommand { get; }
        public ICommand FinishTypingCommand { get; }

        public IntroViewModel() : this(false, 0, false)
        {
        }

        public IntroViewModel(bool isEpilogue, int startSlide = 0, bool isPreview = false)
        {
            IsEpilogue = isEpilogue;
            IsPreview = isPreview;
            _slides = isEpilogue
                ? new List<IntroSlide>
                {
                    new IntroSlide
                    {
                        Index = 0,
                        ImageResource = "SpaceInvaders.Resources.Images.slide_5.jpg",
                        TagKey = "Story_Epilogue_Tag_1",
                        TextKey = "Story_Epilogue_1",
                        Mood = SlideMood.Alert,
                        AccentHex = "#38BDF8"
                    },
                    new IntroSlide
                    {
                        Index = 1,
                        ImageResource = "SpaceInvaders.Resources.Images.slide_6.jpg",
                        TagKey = "Story_Epilogue_Tag_2",
                        TextKey = "Story_Epilogue_2",
                        Mood = SlideMood.Launch,
                        AccentHex = "#3FB950"
                    }
                }
                : new List<IntroSlide>
                {
                    new IntroSlide
                    {
                        Index = 0,
                        ImageResource = "SpaceInvaders.Resources.Images.slide_1.jpg",
                        TagKey = "Story_Tag_1",
                        TextKey = "Story_Intro_1",
                        Mood = SlideMood.Alert,
                        AccentHex = "#F85149"
                    },
                    new IntroSlide
                    {
                        Index = 1,
                        ImageResource = "SpaceInvaders.Resources.Images.slide_2.jpg",
                        TagKey = "Story_Tag_2",
                        TextKey = "Story_Intro_2",
                        Mood = SlideMood.Irritated,
                        AccentHex = "#58A6FF"
                    },
                    new IntroSlide
                    {
                        Index = 2,
                        ImageResource = "SpaceInvaders.Resources.Images.slide_3.jpg",
                        TagKey = "Story_Tag_3",
                        TextKey = "Story_Intro_3",
                        Mood = SlideMood.Prototype,
                        AccentHex = "#38BDF8"
                    },
                    new IntroSlide
                    {
                        Index = 3,
                        ImageResource = "SpaceInvaders.Resources.Images.slide_4.jpg",
                        TagKey = "Story_Tag_4",
                        TextKey = "Story_Intro_4",
                        Mood = SlideMood.Launch,
                        AccentHex = "#3FB950"
                    }
                };

            if (startSlide < 0) startSlide = 0;
            else if (startSlide >= _slides.Count) startSlide = _slides.Count - 1;

            Renderer = new IntroSceneRenderer(isEpilogue, startSlide);
            _loop = new FrameLoop(StepFrame);
            _loc.PropertyChanged += OnLocalizationChanged;

            NextCommand = new Command(OnNextPressed, () => IsNextEnabled);
            SkipCommand = new Command(OnSkipPressed);
            FinishTypingCommand = new Command(CompleteTyping);

            LoadSlide(startSlide);
        }

        public void StartLoop() => _loop.Start();

        public void StopLoop() => _loop.Stop();

        private void StepFrame(double dt)
        {
            UpdateButtonDelay(dt);
            if (_dialog.Update(dt, CharsPerSecond))
            {
                OnPropertyChanged(nameof(VisibleText));
            }
            Renderer.Update((float)dt);
            RequestInvalidateCanvases?.Invoke();
        }

        public void DisposeResources()
        {
            StopLoop();
            _loc.PropertyChanged -= OnLocalizationChanged;
            Renderer.Dispose();
        }

        private void OnLocalizationChanged(object sender, PropertyChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.PropertyName))
            {
                OnPropertyChanged(nameof(SpeakerName));
                OnPropertyChanged(nameof(SkipText));
                OnPropertyChanged(nameof(NextButtonText));
                OnPropertyChanged(nameof(TutorialDoneTitle));
                OnPropertyChanged(nameof(TutorialDoneSubtitle));
                OnPropertyChanged(nameof(TutorialDoneMainMenu));
            }
        }

        private void UpdateButtonDelay(double dt)
        {
            if (_wasNextEnabled) return;

            _slideButtonTimer += dt;
            OnPropertyChanged(nameof(NextButtonOpacity));

            if (_slideButtonTimer >= NextButtonDelaySeconds)
            {
                _wasNextEnabled = true;
                OnPropertyChanged(nameof(IsNextEnabled));
                OnPropertyChanged(nameof(NextButtonOpacity));
                (NextCommand as Command)?.ChangeCanExecute();
            }
        }

        private void OnNextPressed()
        {
            if (!IsNextEnabled)
            {
                return;
            }

            if (_currentIndex < _slides.Count - 1)
            {
                LoadSlide(_currentIndex + 1);
            }
            else
            {
                RequestFinishStory?.Invoke();
            }
        }

        private void OnSkipPressed()
        {
            RequestFinishStory?.Invoke();
        }

        private void LoadSlide(int index)
        {
            _currentIndex = index;
            Renderer.SetSlide(index);

            _dialog.Start(_loc[CurrentSlide.TextKey] ?? string.Empty, CurrentSlide.Mood);
            OnPropertyChanged(nameof(VisibleText));

            // Сброс 0.6 сек задержки кнопки на каждом новом слайде
            _slideButtonTimer = 0;
            _wasNextEnabled = false;
            (NextCommand as Command)?.ChangeCanExecute();

            OnPropertyChanged(nameof(NextButtonText));
            OnPropertyChanged(nameof(GlassBackgroundColor));
            OnPropertyChanged(nameof(GlassBorderColor));
            OnPropertyChanged(nameof(IsNextEnabled));
            OnPropertyChanged(nameof(NextButtonOpacity));
            OnPropertyChanged(nameof(Segment0Color));
            OnPropertyChanged(nameof(Segment1Color));
            OnPropertyChanged(nameof(Segment2Color));
            OnPropertyChanged(nameof(Segment3Color));
        }

        // Мгновенное допечатывание реплики при тапе по плашке рации
        private void CompleteTyping()
        {
            if (_dialog.Complete())
            {
                OnPropertyChanged(nameof(VisibleText));
            }
        }

        private Color GetSegmentColor(int index)
        {
            if (index == _currentIndex)
            {
                return Color.FromHex("#F0F6FC");
            }

            if (index < _currentIndex)
            {
                return Color.FromRgba(240, 246, 252, 0.45);
            }

            return Color.FromHex("#21262D");
        }
    }
}
