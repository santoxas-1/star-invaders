<div align="center">

<img src="SpaceInvaders/Resources/Images/banner_ru.png" alt="Star Invaders" width="560" />

# Star Invaders — «Космические захватчики»

**Аркадный космический шутер для Android на Xamarin.Forms и SkiaSharp**

[![Release](https://img.shields.io/github/v/release/santoxas-1/star-invaders?label=APK&color=2ea44f&style=flat-square)](https://github.com/santoxas-1/star-invaders/releases/latest)
![Platform](https://img.shields.io/badge/Android-arm64--v8a-3DDC84?style=flat-square&logo=android&logoColor=white)
![Stack](https://img.shields.io/badge/Xamarin.Forms-SkiaSharp-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![Tests](https://img.shields.io/badge/Tests-14%2F14%20passing-2ea44f?style=flat-square)

</div>

---

## Скачать игру (`.apk`)

> Готовые сборки для Android публикуются в **[GitHub Releases](https://github.com/santoxas-1/star-invaders/releases/latest)** и не хранятся в истории Git.

- **Последняя версия:** [`v0.603`](https://github.com/santoxas-1/star-invaders/releases/latest) (`arm64-v8a`)
- **Как установить на телефон:** пошаговая памятка в [`APK/README.md`](APK/README.md)

---

## Что есть в игре

- **Сюжетное вступление:** 6 иллюстрированных слайдов пролога и эпилога с живыми сценками на SkiaSharp.
- **Обучение в 3 этапа:** базовый полёт и стрельба, раскалывающийся астероид и дроны, тренировочный босс в 3 фазах с ЭМИ-разрядом, подкреплением и гиперпрыжком.
- **Бесконечный режим:** нарастающие волны врагов, щит с регенерацией, пауза с обратным отсчётом и таблица рекордов на SQLite.
- **Управление и настройки:** мультитач-перетаскивание, экранные кнопки, клавиатура, светлая/тёмная темы (включая расписание) и языки `RU / EN`.

---

## Запуск из исходников

```powershell
git clone https://github.com/santoxas-1/star-invaders.git
```

1. Откройте [`SpaceInvaders.sln`](SpaceInvaders.sln) в **Visual Studio 2022** (нагрузка *«Разработка мобильных приложений на .NET»*).
2. Выберите стартовый проект **`SpaceInvaders.Android`**.
3. Подключите Android-устройство или запустите эмулятор.
4. Нажмите **F5**.

Для запуска модульных тестов: `dotnet test SpaceInvaders.Tests`. Подробности по окружению и сборке — в [`docs/setup.md`](docs/setup.md).

---

## Документация

| Файл | О чём |
|---|---|
| [`CHANGELOG.md`](CHANGELOG.md) | История версий и изменений |
| [`APK/README.md`](APK/README.md) | Установка `.apk` на Android-телефон |
| [`docs/architecture.md`](docs/architecture.md) | Архитектура, слои, игровой цикл и БД |
| [`docs/setup.md`](docs/setup.md) | Настройка окружения и решение проблем сборки |
| [`balance/README.md`](balance/README.md) | Игровой баланс и синхронизация с Excel (CSV) |
