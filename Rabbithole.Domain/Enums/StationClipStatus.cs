namespace Rabbithole.Domain.Enums
{
    /// <summary>
    /// Where a host clip is: planned (its line not written or not spoken yet), being made, or ready to play. A clip that can't
    /// be made is deleted, and whoever plays it gets another clip
    /// </summary>
    public enum StationClipStatus
    {
        Pending,
        Generating,
        Ready
    }
}
