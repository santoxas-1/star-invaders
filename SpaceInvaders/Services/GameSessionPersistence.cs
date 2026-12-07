using System;
using System.Threading.Tasks;
using SpaceInvaders.Models;

namespace SpaceInvaders.Services
{
    // Координатор сохранения/восстановления черновика GameDraft и записи итоговых рекордов
    internal sealed class GameSessionPersistence
    {
        public async Task<GameDraftPayload> TryLoadDraftAsync(IDatabaseService database, bool isTutorial)
        {
            if (database == null) return null;

            try
            {
                var draft = await database.GetDraftAsync(isTutorial);
                if (!GameDraftSerializer.TryDeserialize(draft, out var payload) || payload.IsTutorial != isTutorial)
                {
                    if (draft != null)
                    {
                        await DeleteDraftAsync(database, isTutorial);
                    }
                    return null;
                }

                return payload;
            }
            catch
            {
                return null;
            }
        }

        public async Task SaveDraftAsync(IDatabaseService database, TutorialDirector director, Player player, bool isDevModifiedRun, int battleMusicFrame = 0)
        {
            if (database == null || director == null || player == null) return;

            try
            {
                var payload = director.ExportDraftPayload(player);
                payload.IsDevModifiedRun = isDevModifiedRun;
                payload.BattleMusicFrame = Math.Max(0, battleMusicFrame);
                var draft = GameDraftSerializer.Serialize(payload);
                if (draft != null)
                {
                    await database.SaveDraftAsync(draft);
                }
            }
            catch
            {
            }
        }

        public async Task DeleteDraftAsync(IDatabaseService database, bool isTutorial)
        {
            if (database == null) return;

            try
            {
                await database.DeleteDraftAsync(isTutorial);
            }
            catch
            {
            }
        }

        public async Task<bool> RecordRunScoreAsync(
            IScoreService scoreService,
            IOnlineLeaderboardService onlineLeaderboard,
            int finalScore,
            int finalWave)
        {
            if (scoreService == null || finalScore <= 0) return false;

            int wave = Math.Max(1, finalWave);
            int prevBest = scoreService.SessionBestScore;
            var top = await scoreService.GetTopScoresAsync(1);
            if (top != null && top.Count > 0 && top[0].Score > prevBest)
            {
                prevBest = top[0].Score;
            }

            bool isNewRecord = finalScore > prevBest;
            await scoreService.SaveGameScoreAsync(finalScore, wave);
            SubmitOnlineBestInBackground(onlineLeaderboard, finalScore, wave);
            return isNewRecord;
        }

        private static async void SubmitOnlineBestInBackground(IOnlineLeaderboardService onlineLeaderboard, int score, int wave)
        {
            if (onlineLeaderboard == null || score <= 0) return;

            try
            {
                await onlineLeaderboard.SubmitScoreAsync(score, wave);
            }
            catch
            {
                // Не мешаем завершению боя при отсутствии сети; рекорд остался в очереди на синхронизацию
            }
        }
    }
}
