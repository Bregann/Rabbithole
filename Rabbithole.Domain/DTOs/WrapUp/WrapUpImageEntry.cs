namespace Rabbithole.Domain.DTOs.WrapUp
{
    /// <summary>One row on the share image: a song or an artist, with its artwork when the library has it</summary>
    public class WrapUpImageEntry
    {
        public required string Title { get; set; }

        /// <summary>The song's artist; artists have none</summary>
        public string? Subtitle { get; set; }

        /// <summary>The cover or artist picture as an encoded image (JPEG, PNG...), or null to draw a placeholder</summary>
        public byte[]? Image { get; set; }
    }
}
