using Rabbithole.Domain.DTOs.Feedback;

namespace Rabbithole.Domain.DTOs.Radio
{
    /// <summary>What radio and stations leave out for the signed-in user: their "Not for me" list, and live recordings if they turned that on</summary>
    public class RadioSongFilter
    {
        public required Blocklist Blocklist { get; init; }

        public required bool SkipLiveSongs { get; init; }
    }
}
