using System;
using System.Collections.Generic;
using System.Windows.Input;
using SpaceInvaders.Models;
using SpaceInvaders.Rendering;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Модель представления 4 слайдов сюжетного вступления с печатью текста и анимацией сцены
    public class IntroViewModel : BaseViewModel
    {
        private readonly List<IntroSlide> _slides;
        private readonly LocalizationResourceManager _loc = LocalizationResourceManager.Instance;

        public IntroSceneRenderer Renderer { get; }
        public event Action RequestInvalidateCanvases;
        public event Action RequestFinishStory;

        private bool _isRunning;
        private DateTime _lastTick;
        private int _currentIndex;
        private string _fullText = string.Empty;
        private string _visibleText = string.Empty;
        private double _typeAccumulator;
        private bool _isTyping;

        private const double CharsPerSecond = 46.0;

        public string VisibleText
        {
            get => _visibleText;
            private set => SetProperty(ref _visibleText, value);
        }

        public string SpeakerName => _loc["Story_Speaker_Ares"];
        public string SkipText => _loc["Story_Btn_Skip"];

        public string NextButtonText => _currentIndex >= _slides.Count - 1
            ? _loc["Story_Btn_Launch"]
            : _loc["Story_Btn_Next"];

        public Color NextButtonColor => _currentIndex >= _slides.Count - 1
            ? Color.FromHex("#238636")
            : Color.FromHex("#1F6FEB");

        public Color Segment0Color => GetSegmentColor(0);
        public Color Segment1Color => GetSegmentColor(1);
        public Color Segment2Color => GetSegmentColor(2);
        public Color Segment3Color => GetSegmentColor(3);

        public SlideMood CurrentMood => CurrentSlide.Mood;
        public bool IsTyping => _isTyping;

        private IntroSlide CurrentSlide => _slides[_currentIndex];

        public ICommand NextCommand { get; }
        public ICommand SkipCommand { get; }
        public ICommand FinishTypingCommand { get; }

        public IntroViewModel()
        {
            Renderer = new IntroSceneRenderer();
            _slides = new List<IntroSlide>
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

            NextCommand = new Command(OnNextPressed);
            SkipCommand = new Command(OnSkipPressed);
            FinishTypingCommand = new Command(CompleteTyping);

            LoadSlide(0);
        }

        public void StartLoop()
        {
            if (_isRunning) return;
            _isRunning = true;
            _lastTick = DateTime.UtcNow;

            Device.StartTimer(TimeSpan.FromMilliseconds(16), () =>
            {
                if (!_isRunning) return false;

                var now = DateTime.UtcNow;
                double dt = (now - _lastTick).TotalSeconds;
                _lastTick = now;

                if (dt > 0.1) dt = 0.1;
                if (dt <= 0) dt = 0.016;

                UpdateTyping(dt);
                Renderer.Update((float)dt);
                RequestInvalidateCanvases?.Invoke();

                return true;
            });
        }

        public void StopLoop()
        {
            _isRunning = false;
        }

        public void DisposeResources()
        {
            StopLoop();
            Renderer.Dispose();
        }

        private void OnNextPressed()
        {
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

            _fullText = _loc[CurrentSlide.TextKey] ?? string.Empty;
            _typeAccumulator = 0;
            _isTyping = _fullText.Length > 0;
            VisibleText = string.Empty;

            OnPropertyChanged(nameof(NextButtonText));
            OnPropertyChanged(nameof(NextButtonColor));
            OnPropertyChanged(nameof(Segment0Color));
            OnPropertyChanged(nameof(Segment1Color));
            OnPropertyChanged(nameof(Segment2Color));
            OnPropertyChanged(nameof(Segment3Color));
        }

        private void UpdateTyping(double dt)
        {
            if (!_isTyping)
            {
                return;
            }

            _typeAccumulator += dt * CharsPerSecond;
            int targetCount = (int)_typeAccumulator;
            if (targetCount >= _fullText.Length)
            {
                VisibleText = _fullText;
                _isTyping = false;
                return;
            }

            if (targetCount > VisibleText.Length)
            {
                VisibleText = _fullText.Substring(0, targetCount);
            }
        }

        // Мгновенное допечатывание реплики при тапе по плашке рации
        private void CompleteTyping()
        {
            if (!_isTyping)
            {
                return;
            }

            VisibleText = _fullText;
            _isTyping = false;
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
