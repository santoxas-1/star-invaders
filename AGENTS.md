# AGENTS.md — указатель для ИИ-агентов

Вся служебная документация для ИИ по проекту игры живёт в папке `AGENTS\`.
Документация для людей — в `README.md` и `docs\`.

Читать по порядку:

1. [`AGENTS/AGENTS.md`](AGENTS/AGENTS.md) — жёсткие правила, актуальный статус, стиль кода (точка входа).
2. [`AGENTS/SETUP.md`](AGENTS/SETUP.md) — факты о машине: Visual Studio, Xamarin, Android SDK, JDK, AVD, команды сборки и проверки.
3. [`AGENTS/STAGES.md`](AGENTS/STAGES.md) — этапы проекта, что реально сделано, техдолг.
4. [`AGENTS/TROUBLESHOOTING.md`](AGENTS/TROUBLESHOOTING.md) — уже решённые проблемы: симптом → причина → лечение.
5. [`AGENTS/GIT_WORKFLOW.md`](AGENTS/GIT_WORKFLOW.md) — регламент веток, схемы версий и публикации релизов.
6. [`AGENTS/ORCHESTRATION.md`](AGENTS/ORCHESTRATION.md) — оркестрирование установленных скиллов и экспертов Agency (приоритеты, лимиты, guardrails, маршрутизация).

Спецификации задач для ИИ лежат в `AGENTS/specs/` (см. оглавление [`AGENTS/specs/README.md`](AGENTS/specs/README.md)).
Пользователь — студент, пишет по-русски, файлы в `AGENTS\` не читает: они для следующего ИИ.

История разработки в **69 прошлых чатах (26.11–16.12.2026)** с ИИ-выжимками вынесена на отдельную ветку `docs/ai-chats` (папка `ai-chats/`, навигатор `ai-chats/INDEX.md`, памятка `ai-chats/README_FOR_AI.md`). Чтобы подтянуть её локально без переключения ветки (папка `ai-chats/` уже в `.gitignore`):
```powershell
git fetch origin docs/ai-chats
git checkout origin/docs/ai-chats -- ai-chats
```
