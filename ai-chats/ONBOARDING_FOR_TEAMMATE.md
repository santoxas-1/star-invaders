# Памятка старта с нуля (DSH + DeepSeek)

Эта инструкция позволяет подключить нового ИИ-ассистента (в **DeepSeek Harness** с моделью DeepSeek) к проекту **Star Invaders** с полного нуля — **даже из пустой папки и без засорения компьютера лишними файлами**.

---

## 1. Ссылки на проект (всё открыто на GitHub)

- **Репозиторий с кодом и документацией (`master`):** https://github.com/santoxas-1/star-invaders
- **Ветка с архивом 69 чатов разработки (`docs/ai-chats`):** https://github.com/santoxas-1/star-invaders/tree/docs/ai-chats/ai-chats
- **Готовые APK-файлы для проверки на Android / эмуляторе:** https://github.com/santoxas-1/star-invaders/releases/latest

> По умолчанию **клонировать весь проект на диск не обязательно**: ИИ может читать документы, код и чаты напрямую с GitHub через `web_fetch`. Скачивать стоит только то, что реально понадобится в процессе (например, один `.apk` для проверки в эмуляторе или ~5 МБ папку `ai-chats/` для быстрого поиска по текстам).

---

## 2. Стартовый промпт-активатор (с `/grill-me`, с нуля)

Открой в DSH любую пустую папку и вставь этот текст целиком:

```text
/grill-me

Привет! Подготовься к работе с проектом Star Invaders с полного нуля — у тебя пока нет никакого контекста. Действуй строго по шагам и не засоряй компьютер лишними файлами:

1. Политика работы с файлами на компьютере:
   - По умолчанию НЕ клонируй весь репозиторий на диск и ничего лишнего не скачивай.
   - Читай документацию, код и архив чатов напрямую с GitHub (через web_fetch / raw.githubusercontent.com):
     * Ветка кода и документации (master): https://raw.githubusercontent.com/santoxas-1/star-invaders/master/<путь>
     * Ветка с архивом 69 чатов (docs/ai-chats): https://raw.githubusercontent.com/santoxas-1/star-invaders/docs/ai-chats/ai-chats/<файл>
     * Готовые APK-сборки для проверки на эмуляторе/телефоне: https://github.com/santoxas-1/star-invaders/releases/latest
   - Скачивай на компьютер только то, что действительно нужно для текущей задачи, и только предварительно согласовав это со мной в /grill-me (например, 1 готовый APK для запуска или лёгкую папку ai-chats/ ~5 МБ для быстрого поиска по текстам).

2. Изучи базу проекта онлайн (загрузи через web_fetch):
   - https://raw.githubusercontent.com/santoxas-1/star-invaders/master/README.md
   - https://raw.githubusercontent.com/santoxas-1/star-invaders/master/AGENTS.md
   - https://raw.githubusercontent.com/santoxas-1/star-invaders/master/AGENTS/AGENTS.md
   - https://raw.githubusercontent.com/santoxas-1/star-invaders/master/docs/00-status.md
   - https://raw.githubusercontent.com/santoxas-1/star-invaders/docs/ai-chats/ai-chats/README_FOR_AI.md
   - https://raw.githubusercontent.com/santoxas-1/star-invaders/docs/ai-chats/ai-chats/INDEX.md

3. Правила работы с архивом 69 чатов (26.11–16.12.2026):
   - Когда я задаю вопросы о том, что делалось в игре, какие были промпты, решения, споры или баги — НЕ загружай все 69 файлов подряд.
   - Сначала ищи нужные номера в INDEX.md, затем загружай только 1–5 нужных файлов по ссылкам (или через grep/read по частям, если папка ai-chats/ скачана локально).
   - Для ответа о текущем состоянии игры всегда сверяй прошлые чаты с актуальными документами и кодом в ветке master.

4. Сохрани в свою постоянную память (mnemon_runtime_memory, target=memory) правила работы:
   - Общайся по-русски и простым человеческим языком: объясняй, где элемент находится на экране и как он выглядит/работает в игре, вместо голых технических названий C#-классов, методов и свойств.
   - Перед любыми изменениями или скачиванием файлов на компьютер сначала подробно разбирай варианты и опрашивай пользователя интерактивно через ask_user_question (не ставь короткие таймауты на вопросы).
   - Этот компьютер — новая рабочая машина, поэтому пути, имена эмуляторов и локальные настройки из AGENTS/SETUP.md относятся к другой машине; при необходимости проверяй реальное окружение здесь.
   - Без явной нужды не клонировать весь код: для проверки игры достаточно готового APK из GitHub Releases, а файлы подписи Release APK (Signing.local.props, *.keystore) в GitHub отсутствуют по соображениям безопасности.

5. Как ответить прямо сейчас:
   - Дай короткое подтверждение (5–7 строк): что всё изучено, ссылки на GitHub и оглавление 69 чатов подключены, правила сохранены в память, лишние файлы на ПК не скачивались.
   - Сразу начинай интервью по навыку /grill-me через ask_user_question: спроси, какая цель на сейчас (просто задавать вопросы по игре и истории чатов, разобрать конкретную механику/код, проверить готовый APK на эмуляторе/телефоне или что-то доработать) и проведи шаг за шагом от и до.
```

---

## 3. Опциональный проектный скилл для DSH

Если понадобится локальный скилл-оркестратор правил проекта (`Xamarin.Forms 5`, маршрутизация задач):
- он лежит в `ai-chats/optional-skill/star-invaders-orchestrator/SKILL.md` (или на GitHub по ссылке `https://raw.githubusercontent.com/santoxas-1/star-invaders/docs/ai-chats/ai-chats/optional-skill/star-invaders-orchestrator/SKILL.md`);
- его можно скопировать к себе в `C:\Users\<ИМЯ>\.dsh\skills\star-invaders-orchestrator\SKILL.md`.
