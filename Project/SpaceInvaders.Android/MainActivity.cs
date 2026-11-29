using System;
using Android.App;
using Android.Content.PM;
using Android.Runtime;
using Android.OS;

namespace SpaceInvaders.Droid
{
    // Главная активность приложения Android
    [Activity(Label = "Star Invaders", Icon = "@mipmap/icon", Theme = "@style/MainTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize)]
    public class MainActivity : global::Xamarin.Forms.Platform.Android.FormsAppCompatActivity
    {
        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            // Инициализация Xamarin.Essentials и Xamarin.Forms
            Xamarin.Essentials.Platform.Init(this, savedInstanceState);
            global::Xamarin.Forms.Forms.Init(this, savedInstanceState);

            // Загрузка общего приложения
            LoadApplication(new App());
        }

        // Обработка разрешений от пользователя
        public override void OnRequestPermissionsResult(int requestCode, string[] permissions, [GeneratedEnum] Android.Content.PM.Permission[] grantResults)
        {
            Xamarin.Essentials.Platform.OnRequestPermissionsResult(requestCode, permissions, grantResults);
            base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        }

        // Перехват клавиш клавиатуры (стрелки, пробел, P) для управления игрой
        public override bool OnKeyDown(Android.Views.Keycode keyCode, Android.Views.KeyEvent e)
        {
            var keyboard = SpaceInvaders.App.GetService<SpaceInvaders.Services.IKeyboardService>();
            if (keyboard != null)
            {
                keyboard.HandleKeyDown((int)keyCode);
            }
            return base.OnKeyDown(keyCode, e);
        }

        public override bool OnKeyUp(Android.Views.Keycode keyCode, Android.Views.KeyEvent e)
        {
            var keyboard = SpaceInvaders.App.GetService<SpaceInvaders.Services.IKeyboardService>();
            if (keyboard != null)
            {
                keyboard.HandleKeyUp((int)keyCode);
            }
            return base.OnKeyUp(keyCode, e);
        }
    }
}