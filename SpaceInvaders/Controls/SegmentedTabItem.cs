namespace SpaceInvaders.Controls
{
    // Элемент вкладки для SegmentedTabBar и UnderlineTabBar
    public sealed class SegmentedTabItem
    {
        public string Key { get; set; }
        public string Title { get; set; }

        public SegmentedTabItem()
        {
        }

        public SegmentedTabItem(string key, string title)
        {
            Key = key;
            Title = title;
        }
    }
}
