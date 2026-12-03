using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using SpaceInvaders.Models;
using SpaceInvaders.Services;
using Xamarin.Forms;

namespace SpaceInvaders.ViewModels
{
    public enum UpdateModalState
    {
        Ready = 0,
        Downloading = 1,
        PermissionNeeded = 2,
        Error = 3
    }

    // Модель представления модального окна обновления игры (просмотр изменений, прогресс загрузки, установка)
    public sealed class UpdatePromptViewModel : BaseViewModel
    {
        private readonly AppUpdateInfo _updateInfo;
        private readonly IUpdateService _updateService;
        private readonly IAppPackageInstaller _installer;
        private readonly INavigationService _navigation;
        private readonly ILocalizationService _localization;

        private CancellationTokenSource _downloadCts;
        private string _downloadedApkPath;
        private UpdateModalState _state = UpdateModalState.Ready;
        private double _downloadProgress;
        private string _progressText;
        private string _errorMessage;
        private bool _canInstallNow;
        private bool _isClosing;

        public string CurrentVersion => _updateService?.CurrentVersionName ?? GameConfig.AppVersion;
        public string NewVersion => _updateInfo?.VersionName ?? string.Empty;
        public string VersionTransitionText => $"v{CurrentVersion}  →  v{NewVersion}";

        public string ChannelBadgeText => _updateInfo != null && _updateInfo.IsMilestone
            ? Loc("Update_ChannelStableBadge", "Стабильная версия")
            : Loc("Update_ChannelDevBadge", "Сборка разработчика");

        public string NotesText => !string.IsNullOrWhiteSpace(_updateInfo?.ReleaseNotes)
            ? _updateInfo.ReleaseNotes
            : Loc("Update_DefaultNotes", "Исправления и улучшения новой версии игры.");

        public bool IsReadyState => _state == UpdateModalState.Ready;
        public bool IsDownloadingState => _state == UpdateModalState.Downloading;
        public bool IsPermissionNeededState => _state == UpdateModalState.PermissionNeeded;
        public bool IsErrorState => _state == UpdateModalState.Error;

        public bool CanInstallNow
        {
            get => _canInstallNow;
            private set
            {
                if (SetProperty(ref _canInstallNow, value))
                {
                    (InstallNowCommand as Command)?.ChangeCanExecute();
                    OnPropertyChanged(nameof(PermissionStatusText));
                }
            }
        }

        public string PermissionStatusText => CanInstallNow
            ? Loc("Update_PermissionGranted", "Разрешение выдано — можно запускать установку.")
            : Loc("Update_PermissionWaiting", "Установка пока запрещена в настройках телефона.");

        public string HeaderTitle
        {
            get
            {
                switch (_state)
                {
                    case UpdateModalState.Downloading:
                        return Loc("Update_HeaderDownloading", "ЗАГРУЗКА ОБНОВЛЕНИЯ");
                    case UpdateModalState.PermissionNeeded:
                        return Loc("Update_HeaderPermission", "НУЖНО РАЗРЕШЕНИЕ");
                    case UpdateModalState.Error:
                        return Loc("Update_HeaderError", "ОШИБКА ОБНОВЛЕНИЯ");
                    default:
                        return Loc("Update_HeaderAvailable", "ДОСТУПНО ОБНОВЛЕНИЕ");
                }
            }
        }

        public double DownloadProgress
        {
            get => _downloadProgress;
            private set => SetProperty(ref _downloadProgress, value);
        }

        public string ProgressText
        {
            get => _progressText;
            private set => SetProperty(ref _progressText, value);
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            private set => SetProperty(ref _errorMessage, value);
        }

        public ICommand UpdateCommand { get; }
        public ICommand LaterCommand { get; }
        public ICommand CancelDownloadCommand { get; }
        public ICommand OpenSettingsCommand { get; }
        public ICommand InstallNowCommand { get; }

        public Action CloseOverride { get; set; }

        public UpdatePromptViewModel(
            AppUpdateInfo updateInfo,
            IUpdateService updateService = null,
            IAppPackageInstaller installer = null,
            INavigationService navigation = null,
            ILocalizationService localization = null)
        {
            _updateInfo = updateInfo ?? throw new ArgumentNullException(nameof(updateInfo));
            _updateService = updateService ?? App.GetService<IUpdateService>();
            _installer = installer ?? App.GetService<IAppPackageInstaller>() ?? new DefaultAppPackageInstaller();
            _navigation = navigation ?? App.GetService<INavigationService>();
            _localization = localization ?? App.GetService<ILocalizationService>();

            UpdateCommand = new Command(async () => await StartDownloadAndInstallAsync());
            LaterCommand = new Command(async () => await CloseAsync());
            CancelDownloadCommand = new Command(CancelDownload);
            OpenSettingsCommand = new Command(() => _installer?.OpenUnknownSourcesSettings());
            InstallNowCommand = new Command(async () => await TryLaunchInstallerAsync(), () => CanInstallNow);
        }

        public void HandlePageAppearing()
        {
            RefreshPermissionState();
        }

        public void RefreshPermissionState()
        {
            if (_state != UpdateModalState.PermissionNeeded)
            {
                return;
            }

            CanInstallNow = !string.IsNullOrEmpty(_downloadedApkPath) &&
                            _installer != null &&
                            _installer.CanRequestPackageInstalls();
        }

        public void HandlePageDisappearing()
        {
            CancelDownloadInternal();
        }

        public async Task StartDownloadAndInstallAsync()
        {
            if (_state == UpdateModalState.Downloading || _updateService == null)
            {
                return;
            }

            SetState(UpdateModalState.Downloading);
            DownloadProgress = 0;
            ProgressText = Loc("Update_PreparingDownload", "Подготовка загрузки...");

            CancelDownloadInternal();
            _downloadCts = new CancellationTokenSource();
            var ct = _downloadCts.Token;

            var progress = new Progress<UpdateDownloadProgress>(p =>
            {
                RunOnUiThread(() =>
                {
                    if (_state != UpdateModalState.Downloading) return;
                    DownloadProgress = p.Fraction;
                    ProgressText = FormatProgress(p);
                });
            });

            try
            {
                _downloadedApkPath = await _updateService.DownloadUpdateAsync(_updateInfo, progress, ct);
                if (ct.IsCancellationRequested)
                {
                    SetState(UpdateModalState.Ready);
                    return;
                }

                await TryLaunchInstallerAsync();
            }
            catch (OperationCanceledException)
            {
                SetState(UpdateModalState.Ready);
            }
            catch (Exception)
            {
                ErrorMessage = Loc("Update_DownloadFailed", "Не удалось загрузить обновление. Проверьте подключение к интернету.");
                SetState(UpdateModalState.Error);
            }
        }

        public async Task TryLaunchInstallerAsync()
        {
            if (string.IsNullOrEmpty(_downloadedApkPath))
            {
                ErrorMessage = Loc("Update_InstallFailed", "Файл обновления не найден. Попробуйте скачать снова.");
                SetState(UpdateModalState.Error);
                return;
            }

            if (!_installer.CanRequestPackageInstalls())
            {
                SetState(UpdateModalState.PermissionNeeded);
                RefreshPermissionState();
                return;
            }

            bool launched = _installer.LaunchApkInstaller(_downloadedApkPath);
            if (!launched)
            {
                ErrorMessage = Loc("Update_InstallFailed", "Не удалось запустить установщик Android. Попробуйте ещё раз.");
                SetState(UpdateModalState.Error);
                return;
            }

            await CloseAsync();
        }

        public void CancelDownload()
        {
            CancelDownloadInternal();
            if (_state == UpdateModalState.Downloading)
            {
                SetState(UpdateModalState.Ready);
            }
        }

        private async Task CloseAsync()
        {
            if (_isClosing) return;
            _isClosing = true;
            CancelDownloadInternal();

            if (CloseOverride != null)
            {
                CloseOverride.Invoke();
                return;
            }

            if (_navigation != null)
            {
                await _navigation.PopModalAsync(true);
            }
        }

        private void CancelDownloadInternal()
        {
            try
            {
                _downloadCts?.Cancel();
                _downloadCts?.Dispose();
            }
            catch
            {
                // Игнорируем ошибку отмены
            }
            finally
            {
                _downloadCts = null;
            }
        }

        private void SetState(UpdateModalState next)
        {
            _state = next;
            OnPropertyChanged(nameof(HeaderTitle));
            OnPropertyChanged(nameof(IsReadyState));
            OnPropertyChanged(nameof(IsDownloadingState));
            OnPropertyChanged(nameof(IsPermissionNeededState));
            OnPropertyChanged(nameof(IsErrorState));
            if (next == UpdateModalState.PermissionNeeded)
            {
                RefreshPermissionState();
            }
        }

        private string FormatProgress(UpdateDownloadProgress p)
        {
            var culture = _localization?.CurrentCulture ?? CultureInfo.CurrentCulture;
            if (p.TotalBytes > 0)
            {
                int percent = (int)Math.Round(p.Fraction * 100.0);
                double receivedMb = p.BytesReceived / (1024.0 * 1024.0);
                double totalMb = p.TotalBytes / (1024.0 * 1024.0);
                return string.Format(culture, "{0}%  •  {1:0.0} / {2:0.0} {3}",
                    percent, receivedMb, totalMb, Loc("Update_Megabytes", "МБ"));
            }

            double loadedMb = p.BytesReceived / (1024.0 * 1024.0);
            return string.Format(culture, "{0:0.0} {1}", loadedMb, Loc("Update_Megabytes", "МБ"));
        }

        private string Loc(string key, string fallback)
        {
            string value = _localization?.GetString(key);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }

        private static void RunOnUiThread(Action action)
        {
            try
            {
                Device.BeginInvokeOnMainThread(action);
            }
            catch (InvalidOperationException)
            {
                action();
            }
        }
    }
}
