using Rabbithole.Domain.DTOs.Shared;
using Rabbithole.Domain.DTOs.WrapUp;

namespace Rabbithole.Domain.Interfaces.Api.WrapUp
{
    /// <summary>
    /// Finds the wrap-up's top songs, albums and artists in the signed-in user's library: by the id a Rabbithole listen
    /// kept, or by name for listens copied from ListenBrainz. Each result is in the same order as the groups, null where
    /// the library doesn't have it
    /// </summary>
    public interface IWrapUpLibraryService
    {
        Task<SongItem?[]> FindSongs(WrapUpSongGroup[] songs);
        Task<AlbumSummaryItem?[]> FindAlbums(WrapUpAlbumGroup[] albums);
        Task<ArtistSummaryItem?[]> FindArtists(WrapUpArtistGroup[] artists);
    }
}
