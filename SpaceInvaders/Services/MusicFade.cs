using System;

namespace SpaceInvaders.Services
{
    // Огибающая громкости музыки: вход из тишины и затухание идут по S-кривой,
    // чтобы старт не бил по ушам, а уход в бой не обрывался посреди ноты.
    public static class MusicFade
    {
        // Появление музыки меню (запуск приложения и возврат из боя)
        public const int FadeInMs = 1000;

        // Возврат из свёрнутого приложения: звук уже шёл, нужен лишь мягкий подхват
        public const int ResumeMs = 200;

        // Уход в бой: короткое затухание вместо резкого обрыва
        public const int FadeOutMs = 400;

        // Шаг обновления громкости: 10 мс — ступенек не слышно
        public const int TickMs = 10;

        // Нижняя граница для укороченного фейда, отменённого на середине
        public const int MinScaledMs = 100;

        // Доля пути, пройденная к моменту elapsedMs: 0 — тишина, 1 — полная цель.
        // S-кривая плавно трогается с места и так же плавно останавливается,
        // без рывка на первом и последнем шаге.
        public static float Progress(int elapsedMs, int durationMs)
        {
            if (durationMs <= 0)
            {
                return 1f;
            }

            if (elapsedMs <= 0)
            {
                return 0f;
            }

            if (elapsedMs >= durationMs)
            {
                return 1f;
            }

            float part = (float)elapsedMs / durationMs;
            return part * part * (3f - 2f * part);
        }

        // Громкость плеера в текущий момент: значение ползунка умножается на огибающую,
        // поэтому фейд не подменяет пользовательскую настройку громкости
        public static float Value(int elapsedMs, int durationMs, float from, float to)
        {
            float value = from + (to - from) * Progress(elapsedMs, durationMs);

            if (value < 0f)
            {
                return 0f;
            }

            if (value > 1f)
            {
                return 1f;
            }

            return value;
        }

        // Отменённый на середине фейд заканчивают быстрее, но с той же скоростью звука:
        // часть пути пропорционально меньше по времени, иначе возврат в меню «дёрнется»
        public static int ScaleDuration(int durationMs, float part)
        {
            if (part <= 0f || durationMs <= 0)
            {
                return 0;
            }

            if (part >= 1f)
            {
                return durationMs;
            }

            int scaled = (int)Math.Round(durationMs * part, MidpointRounding.AwayFromZero);
            return Math.Max(MinScaledMs, Math.Min(durationMs, scaled));
        }
    }
}
