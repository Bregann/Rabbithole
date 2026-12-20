using Microsoft.EntityFrameworkCore;
using Rabbithole.Domain.Database.Context;
using Rabbithole.Domain.DTOs.Radio;
using Rabbithole.Domain.Interfaces.Api.Feedback;
using Rabbithole.Domain.Interfaces.Api.Radio;
using Rabbithole.Domain.Interfaces.Helpers.Auth;

namespace Rabbithole.Domain.Services.Radio
{
    /// <summary>
    /// The songs radio and stations leave out: the user's "Not for me" list, and live recordings when the user turned that
    /// on in Settings. Shared so the two can't drift apart
    /// </summary>
    public class RadioSongFilterService(
        AppDbContext context,
        IBlocklistService blocklistService,
        ICurrentUserHelper currentUserHelper) : IRadioSongFilterService
    {
        public async Task<RadioSongFilter> GetFilter()
        {
            var userId = currentUserHelper.UserId;
            var skipLive = await context.Users.Where(x => x.Id == userId).Select(x => x.RadioSkipsLiveSongs).FirstOrDefaultAsync();

            return new RadioSongFilter
            {
                Blocklist = await blocklistService.GetBlocklist(),
                SkipLiveSongs = skipLive
            };
        }
    }
}
