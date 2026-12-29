namespace Rabbithole.Domain.DTOs.Player.Responses
{
    public class GetSongLevelsDto
    {
        /// <summary>The songs that have been checked. Any others asked for aren't known yet</summary>
        public SongLevelItem[] Levels { get; set; } = [];
    }

    public class SongLevelItem
    {
        public required string SongId { get; set; }

        /// <summary>Average loudness in LUFS. Null when it couldn't be measured, so the song plays as it is</summary>
        public double? LoudnessLufs { get; set; }
    }
}
