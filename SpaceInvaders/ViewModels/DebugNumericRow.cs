using System;
using System.Globalization;
using System.Windows.Input;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    // Строка числовой настройки меню разработчика: ползунок, кнопки «−/+» и ручной ввод по тапу
    public sealed class DebugNumericRow : BaseViewModel
    {
        private readonly Action<double> _onChanged;
        private readonly string _format;
        private readonly string _unit;
        private double _value;

        public DebugNumericRow(
            string key,
            string title,
            double value,
            double minimum,
            double maximum,
            double step,
            Action<double> onChanged,
            string format = "0.##",
            string unit = null)
        {
            Key = key;
            TitleText = title;
            Minimum = minimum;
            Maximum = maximum;
            Step = step;
            _onChanged = onChanged;
            _format = format;
            _unit = unit ?? string.Empty;
            _value = Clamp(value);

            DecreaseCommand = new Command(() => SetValue(_value - Step));
            IncreaseCommand = new Command(() => SetValue(_value + Step));
            EditCommand = new Command(async () => await EditAsync());
        }

        public string Key { get; }
        public string TitleText { get; }
        public double Minimum { get; }
        public double Maximum { get; }
        public double Step { get; }
        public string Unit => _unit;

        public double Value
        {
            get => _value;
            set
            {
                double clamped = Clamp(value);
                if (Math.Abs(_value - clamped) < 0.0001) return;
                _value = clamped;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ValueText));
                _onChanged?.Invoke(_value);
            }
        }

        public string ValueText
        {
            get
            {
                string formatted = _value.ToString(_format, CultureInfo.InvariantCulture);
                return string.IsNullOrEmpty(_unit) ? formatted : formatted + " " + _unit;
            }
        }

        public ICommand DecreaseCommand { get; }
        public ICommand IncreaseCommand { get; }
        public ICommand EditCommand { get; }

        // Обновление без обратного вызова: используется при загрузке и синхронизации связанных строк
        public void SetValueSilent(double value)
        {
            double clamped = Clamp(value);
            if (Math.Abs(_value - clamped) < 0.0001) return;
            _value = clamped;
            OnPropertyChanged(nameof(Value));
            OnPropertyChanged(nameof(ValueText));
        }

        private void SetValue(double value)
        {
            Value = value;
        }

        private async System.Threading.Tasks.Task EditAsync()
        {
            var page = Application.Current?.MainPage;
            if (page == null) return;

            string current = _value.ToString(_format, CultureInfo.InvariantCulture);
            string entered = await page.DisplayPromptAsync(
                TitleText,
                string.IsNullOrEmpty(_unit) ? "Введите число" : "Введите число (" + _unit + ")",
                accept: "OK",
                cancel: "Отмена",
                initialValue: current,
                keyboard: Keyboard.Numeric);

            if (string.IsNullOrWhiteSpace(entered)) return;
            if (double.TryParse(entered.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
            {
                Value = parsed;
            }
        }

        private double Clamp(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) value = Minimum;
            if (value < Minimum) value = Minimum;
            if (value > Maximum) value = Maximum;
            if (Step > 0)
            {
                value = Minimum + Math.Round((value - Minimum) / Step) * Step;
                if (value < Minimum) value = Minimum;
                if (value > Maximum) value = Maximum;
            }
            return value;
        }
    }
}
