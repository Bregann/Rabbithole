using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.ActionResults;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Library.Requests;
using Rabbithole.Domain.DTOs.Library.Responses;
using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Api.Library;

namespace Rabbithole.Core.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class LibraryController(
        ILibraryBrowseService libraryBrowseService,
        ILibrarySearchService librarySearchService,
        ILibraryFavouritesService libraryFavouritesService,
        ILibraryCoverArtService libraryCoverArtService,
        ILibraryGenresService libraryGenresService,
        ILibraryYearsService libraryYearsService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetAlbumsDto>> GetAlbums([FromQuery] AlbumSort sort, [FromQuery] int offset = 0, [FromQuery] int size = 60)
        {
            var result = await libraryBrowseService.GetAlbums(sort, offset, size);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<GetAlbumDto>> GetAlbum([FromQuery] string albumId)
        {
            var result = await libraryBrowseService.GetAlbum(albumId);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<GetArtistsDto>> GetArtists()
        {
            return Ok(await libraryBrowseService.GetArtists());
        }

        [HttpGet]
        public async Task<ActionResult<GetArtistDto>> GetArtist([FromQuery] string artistId)
        {
            var result = await libraryBrowseService.GetArtist(artistId);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<GetLikedSongsDto>> GetLikedSongs()
        {
            return Ok(await libraryBrowseService.GetLikedSongs());
        }

        [HttpGet]
        public async Task<ActionResult<GetGenresDto>> GetGenres()
        {
            return Ok(await libraryGenresService.GetGenres());
        }

        [HttpGet]
        public async Task<ActionResult<GetGenreDto>> GetGenre([FromQuery] string genre)
        {
            var result = await libraryGenresService.GetGenre(genre);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<GetAlbumsDto>> GetGenreAlbums([FromQuery] string genre, [FromQuery] int offset = 0, [FromQuery] int size = 60)
        {
            var result = await libraryGenresService.GetGenreAlbums(genre, offset, size);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<GetGenreSongsDto>> GetGenreSongs([FromQuery] string genre, [FromQuery] int offset = 0, [FromQuery] int size = 100)
        {
            var result = await libraryGenresService.GetGenreSongs(genre, offset, size);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<GetGenreShuffleDto>> GetGenreShuffle([FromQuery] string genre)
        {
            var result = await libraryGenresService.GetGenreShuffle(genre);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<GetYearsDto>> GetYears()
        {
            return Ok(await libraryYearsService.GetYears());
        }

        [HttpGet]
        public async Task<ActionResult<GetAlbumsDto>> GetYearAlbums([FromQuery] int fromYear, [FromQuery] int toYear, [FromQuery] int offset = 0, [FromQuery] int size = 60)
        {
            var result = await libraryYearsService.GetYearAlbums(fromYear, toYear, offset, size);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<GetYearSongsDto>> GetYearSongs([FromQuery] int fromYear, [FromQuery] int toYear)
        {
            var result = await libraryYearsService.GetYearSongs(fromYear, toYear);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<SearchLibraryDto>> Search([FromQuery] string query)
        {
            var result = await librarySearchService.Search(query);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> SetFavourite([FromBody] SetFavouriteRequest request)
        {
            var result = await libraryFavouritesService.SetFavourite(request);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<IActionResult> GetCoverArt([FromQuery] string coverArtId, [FromQuery] int size = 300)
        {
            var result = await libraryCoverArtService.GetCoverArt(coverArtId, size);

            if (!result.Success)
            {
                return result.ToErrorResponse();
            }

            // Covers for an id don't change, so let the browser keep them for a week
            return new ProxiedStreamResult(result.Value.Content, result.Value.ContentType) { CacheControl = "private, max-age=604800" };
        }
    }
}
