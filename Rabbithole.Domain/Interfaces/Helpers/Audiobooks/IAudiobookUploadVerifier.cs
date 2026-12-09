namespace Rabbithole.Domain.Interfaces.Helpers.Audiobooks
{
    /// <summary>Checks uploaded files are what their names say, by reading them rather than trusting the extension</summary>
    public interface IAudiobookUploadVerifier
    {
        /// <summary>Whether the file reads as audio with a length</summary>
        bool IsAudio(string path);

        /// <summary>Whether the file decodes as an image</summary>
        bool IsImage(string path);
    }
}
