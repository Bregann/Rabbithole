namespace Rabbithole.Domain.Enums
{
    /// <summary>Whether a release's size fits its format and the album's length</summary>
    public enum ReleaseSizeVerdict
    {
        /// <summary>Not enough to go on: the format or the album's length isn't known</summary>
        Unknown,
        Expected,

        /// <summary>Too small for the format: often a transcode, a fake or missing tracks</summary>
        SuspiciouslySmall,

        /// <summary>Much bigger than the format needs: often extras, a box set or a mislabelled format</summary>
        SuspiciouslyLarge
    }
}
