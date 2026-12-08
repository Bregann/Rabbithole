namespace Rabbithole.Domain.DTOs.Deezer
{
    /// <summary>An artist from Deezer's public API (/search/artist, /artist/{id}, /artist/{id}/related)</summary>
    public class DeezerArtist
    {
        public long Id { get; set; }
        public string Name { get; set; } = "";
        public string? PictureMedium { get; set; }
        public string? PictureBig { get; set; }
        public int NbAlbum { get; set; }
        public int NbFan { get; set; }
    }

    /// <summary>Deezer wraps every list in "data"; an error arrives as HTTP 200 with "error" instead</summary>
    public class DeezerList<T>
    {
        public T[] Data { get; set; } = [];
        public int Total { get; set; }
        public DeezerError? Error { get; set; }
    }

    public class DeezerError
    {
        public string? Type { get; set; }
        public string? Message { get; set; }

        /// <summary>800 is "no data" (not found); 4 is the rate limit</summary>
        public int Code { get; set; }
    }
}
