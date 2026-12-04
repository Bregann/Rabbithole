using System.ComponentModel.DataAnnotations;

namespace Rabbithole.Domain.DTOs.Library.Requests
{
    public class SetFavouriteRequest
    {
        /// <summary>A song, album or artist id</summary>
        [MaxLength(200)]
        public required string Id { get; set; }

        public required bool IsFavourite { get; set; }
    }
}
