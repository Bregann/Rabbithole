namespace Rabbithole.Domain.Enums
{
    /// <summary>
    /// What a queue item is. Podcast episodes, audiobook parts and a station host's clips play in the same queue as songs,
    /// but aren't scrobbled or favourited
    /// </summary>
    public enum MediaKind
    {
        Song,
        Episode,
        AudiobookPart,
        HostClip
    }
}
