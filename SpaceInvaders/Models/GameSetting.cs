using SQLite;

namespace SpaceInvaders.Models
{
    // Пользовательские настройки в базе данных (ключ-значение)
    public class GameSetting
    {
        [PrimaryKey]
        public string Key { get; set; }

        public string Value { get; set; }
    }
}
