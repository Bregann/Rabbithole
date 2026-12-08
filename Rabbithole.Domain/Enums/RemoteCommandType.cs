namespace Rabbithole.Domain.Enums
{
    /// <summary>What one device can ask another of the same user's devices to do</summary>
    public enum RemoteCommandType
    {
        Play,
        Pause,
        Next,
        Previous,

        /// <summary>Needs PositionSeconds</summary>
        Seek,

        /// <summary>Needs Volume, 0 to 1</summary>
        SetVolume,

        /// <summary>Save the queue where it is, stop, and tell ToDeviceId to carry on from it</summary>
        TransferOut,

        /// <summary>Load the saved queue and play it: the other half of TransferOut</summary>
        ResumeQueue
    }
}
