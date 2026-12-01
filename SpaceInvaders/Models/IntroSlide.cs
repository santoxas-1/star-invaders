namespace SpaceInvaders.Models
{
    // Настроение ИИ на слайде вступления (определяет цвет индикатора и спецэффекты)
    public enum SlideMood
    {
        Alert,
        Irritated,
        Prototype,
        Launch
    }

    // Описание одного слайда сюжетного вступления
    public class IntroSlide
    {
        public int Index { get; set; }
        public string ImageResource { get; set; }
        public string TagKey { get; set; }
        public string TextKey { get; set; }
        public SlideMood Mood { get; set; }
        public string AccentHex { get; set; }
    }
}
