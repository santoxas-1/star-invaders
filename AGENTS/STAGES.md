# STAGES.md — этапы проекта и техдолг (для ИИ)

Документация по этапам для человека — [`docs/roadmap.md`](../docs/roadmap.md), [`docs/implementation-plan.md`](../docs/implementation-plan.md), [`docs/plan.md`](../docs/plan.md) и [`docs/00-status.md`](../docs/00-status.md).

---

## 1. Статус этапов

| Этап / версия | Название | Состояние |
|---|---|---|
| 0 | Планирование, архитектура, чек-лист | **✅ завершён** |
| 1–5 | Каркас решения, страницы, ядро, SkiaSharp, управление, экраны | **✅ завершён** |
| 6 | SQLite (`ScoreRecord`, `GameDraft`, `GameSetting`) | **✅ завершён** (`GameDraft` с `SchemaVersion`/`PayloadJson` подключён в `OnDisappearing` и `App.OnSleep()`) |
| 7 | Темы, локализация RU/EN, звук | **✅ темы и локализация завершены** (`AppThemeBinding` + `CultureInfo` на всех UI-экранах; звук перенесён в `v0.8` по решению пользователя) |
| 8–9 (`v0.1`–`v0.603`) | Интро-слайды, 3-шаговое обучение + босс (3 стадии), бесконечный режим, скрытое меню разработчика | **✅ завершён** |
| 9.5 (рефакторинг и тесты) | Модульная ООП-архитектура: DI, `INavigationService`, `EnemyBase`, `BattleWorld`, `FrameLoop`, `Controls/GlassButton`, ввод с клавиатуры и `SpaceInvaders.Tests` (MSTest) | **✅ завершён** |
| **10 (`v0.65` / `v0.604`)** | **Закрытие обязательных требований ТЗ (`AppShell` со скрытыми системными панелями, кнопки на `MenuPage`, локализация + темы на `ResultsPage`/`ScoresPage`/`AboutPage`, `GameDraft` автосейв/восстановление, выбор «Пальцем / Экранные кнопки», портретная фиксация)** — [`specs/v0.65-tz-closure.md`](specs/v0.65-tz-closure.md) | **✅ завершён** |
| **11 (`v0.7`)** | **Ангар, экономика (кредиты/лом + Магнит) и послойный визуальный обвес «Стрижа»** — [`specs/v0.7-hangar-swift.md`](specs/v0.7-hangar-swift.md) | **⬜ следующий** |
| **12 (`v0.8`)** | **Арсенал (5 пушек на корпусе), Конструктор врагов (`5×5×5×5 = 625+` сборок с ролями и элитными надстройками) и полный звук (`IAudioService`)** — [`specs/v0.8-arsenal-bestiary-audio.md`](specs/v0.8-arsenal-bestiary-audio.md) | **⬜ в планах** |
| **13 (`v0.9`)** | **Космическая карта секторов + накапливаемые модули (без таймера, 16 модулей, передышка, 4 босса с новыми моделями, Новый круг)** — [`specs/v0.9-sector-map-modules.md`](specs/v0.9-sector-map-modules.md) | **⬜ в планах** |
| **14 (`v1.0`)** | **Нарратив Ареса-2, 15 достижений (с открытием модулей), Кодекс и финальная полировка** — [`specs/v1.0-narrative-achievements-codex.md`](specs/v1.0-narrative-achievements-codex.md) | **⬜ в планах** |

---

## 2. Инфраструктура и релизы

1. Корень Git в `Project\`, `*.apk` и кэши сборки в `.gitignore`.
2. Подрелизы `0.<chat>0<build>` публикуются через `scripts/publish-release.ps1` (хранятся все основные релизы `v0.1`..`v0.6` и до 5 последних подрелизов).
3. Чистка кэшей — `scripts/clean-build.ps1` и MSBuild-цель `CleanStaleMsym`.

---

## 3. Оставшийся техдолг (некритичный)

1. **Звуковая подсистема:** по решению пользователя в `v0.65` отложена до `v0.8` (`IAudioService` + `Assets/Sounds/`).
2. **Альбомная ориентация:** по решению пользователя не поддерживается; приложение зафиксировано в портретном режиме (`MainActivity.cs`).
3. **Keystore:** при желании вынести пароль подписи из `SpaceInvaders.Android.csproj` в локальный `Directory.Build.props`.
