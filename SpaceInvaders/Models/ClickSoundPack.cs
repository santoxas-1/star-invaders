using System;
using System.Runtime.Serialization;

namespace SpaceInvaders.Models
{
    // Набор звуков нажатия: встроенный в APK «классический» или скачанный с GitHub
    [DataContract]
    public sealed class ClickSoundPack
    {
        public const string ClassicId = "classic";

        // Встроенный набор виден в списке всегда, даже без сети
        public static ClickSoundPack CreateClassic()
        {
            return new ClickSoundPack
            {
                Id = ClassicId,
                Title = "Классический (в APK)",
                TitleEn = "Classic (in APK)"
            };
        }

        [DataMember(Name = "id")]
        public string Id { get; set; }

        [DataMember(Name = "title")]
        public string Title { get; set; }

        [DataMember(Name = "titleEn")]
        public string TitleEn { get; set; }

        [DataMember(Name = "file")]
        public string FileName { get; set; }

        [DataMember(Name = "bytes")]
        public long Bytes { get; set; }

        public bool IsBuiltIn => string.Equals(Id, ClassicId, StringComparison.Ordinal);

        // Заголовок для списка: русский и английский варианты приходят из манифеста
        public string DisplayTitle(string languageCode)
        {
            bool english = string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase);
            string title = english ? TitleEn : Title;
            return string.IsNullOrWhiteSpace(title) ? (Title ?? Id ?? string.Empty) : title;
        }
    }
}
