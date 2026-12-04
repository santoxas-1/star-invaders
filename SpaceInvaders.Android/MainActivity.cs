using System;
using Android.App;
using Android.Content.PM;
using Android.Runtime;
using Android.OS;
using Android.Views;
using Microsoft.Extensions.DependencyInjection;
using SpaceInvaders.Droid.Services;
using SpaceInvaders.Services;

namespace SpaceInvaders.Droid
{
    // Главная активность приложения Android
    [Activity(Label = "Star Invaders", Icon = "@mipmap/icon", Theme = "@style/MainTheme", MainLauncher = true, ScreenOrientation = ScreenOrientation.Portrait, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize)]
    public class MainActivity : global::Xamarin.Forms.Platform.Android.FormsAppCompatActivity
    {
        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            // Инициализация Xamarin.Essentials и Xamarin.Forms
            Xamarin.Essentials.Platform.Init(this, savedInstanceState);
            global::Xamarin.Forms.Forms.Init(this, savedInstanceState);

            // Системные панели в тон ночного космоса #050811 без заезда под вырез камеры
            if (Build.VERSION.SdkInt >= BuildVersionCodes.Lollipop)
            {
                Window.AddFlags(WindowManagerFlags.DrawsSystemBarBackgrounds);
                Window.ClearFlags(WindowManagerFlags.TranslucentStatus);
                var spaceColor = Android.Graphics.Color.Rgb(5, 8, 17);
                Window.SetStatusBarColor(spaceColor);
                Window.SetNavigationBarColor(spaceColor);
            }

            // Загрузка общего приложения с регистрацией Android-установщика обновлений
            LoadApplication(new App(services =>
            {
                services.AddSingleton<IAppPackageInstaller, AndroidAppPackageInstaller>();
                services.AddSingleton<IMusicService, AndroidMusicService>();
                services.AddSingleton<IClickSoundPlayer, AndroidClickSoundService>();
            }));

            // Прогреваем SoundPool заранее: иначе первый тап приходится на момент,
            // когда WAV ещё не загружены, и звук пропадает
            try
            {
                App.GetService<IClickSoundPlayer>();
            }
            catch (Exception ex)
            {
                Android.Util.Log.Warn("SpaceInvadersClick", "Не удалось прогреть звуки нажатия: " + ex.Message);
            }
        }

        // Проброс нажатий аппаратной/внешней клавиатуры в общий IKeyboardService
        public override bool OnKeyDown(Keycode keyCode, KeyEvent e)
        {
            if (keyCode != Keycode.Back)
            {
                App.GetService<IKeyboardService>()?.HandleKeyDown((int)keyCode);
            }
            return base.OnKeyDown(keyCode, e);
        }

        public override bool OnKeyUp(Keycode keyCode, KeyEvent e)
        {
            if (keyCode != Keycode.Back)
            {
                App.GetService<IKeyboardService>()?.HandleKeyUp((int)keyCode);
            }
            return base.OnKeyUp(keyCode, e);
        }

        // Обработка разрешений от пользователя
        public override void OnRequestPermissionsResult(int requestCode, string[] permissions, [GeneratedEnum] Android.Content.PM.Permission[] grantResults)
        {
            Xamarin.Essentials.Platform.OnRequestPermissionsResult(requestCode, permissions, grantResults);
            base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        }
    }
}