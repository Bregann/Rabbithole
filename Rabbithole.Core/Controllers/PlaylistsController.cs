using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rabbithole.Core.Extensions;
using Rabbithole.Domain.DTOs.Playlists.Requests;
using Rabbithole.Domain.DTOs.Playlists.Responses;
using Rabbithole.Domain.Interfaces.Api.Playlists;

namespace Rabbithole.Core.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class PlaylistsController(IPlaylistsService playlistsService, IPlaylistEditService playlistEditService, IPlaylistSuggestionsService playlistSuggestionsService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<GetPlaylistsDto>> GetPlaylists()
        {
            return Ok(await playlistsService.GetPlaylists());
        }

        [HttpGet]
        public async Task<ActionResult<GetPlaylistDto>> GetPlaylist([FromQuery] string playlistId)
        {
            var result = await playlistsService.GetPlaylist(playlistId);
            return result.ToActionResult();
        }

        [HttpGet]
        public async Task<ActionResult<GetPlaylistSuggestionsDto>> GetPlaylistSuggestions([FromQuery] string playlistId)
        {
            var result = await playlistSuggestionsService.GetPlaylistSuggestions(playlistId);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult<CreatePlaylistDto>> CreatePlaylist([FromBody] CreatePlaylistRequest request)
        {
            var result = await playlistEditService.CreatePlaylist(request);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> RenamePlaylist([FromBody] RenamePlaylistRequest request)
        {
            var result = await playlistEditService.RenamePlaylist(request);
            return result.ToActionResult();
        }

        [HttpDelete]
        public async Task<ActionResult> DeletePlaylist([FromBody] DeletePlaylistRequest request)
        {
            var result = await playlistEditService.DeletePlaylist(request);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> AddSongsToPlaylist([FromBody] AddSongsToPlaylistRequest request)
        {
            var result = await playlistEditService.AddSongsToPlaylist(request);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> RemoveSongFromPlaylist([FromBody] RemoveSongFromPlaylistRequest request)
        {
            var result = await playlistEditService.RemoveSongFromPlaylist(request);
            return result.ToActionResult();
        }

        [HttpPost]
        public async Task<ActionResult> ReorderPlaylist([FromBody] ReorderPlaylistRequest request)
        {
            var result = await playlistEditService.ReorderPlaylist(request);
            return result.ToActionResult();
        }
    }
}
