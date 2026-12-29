namespace Rabbithole.Domain.Interfaces.Helpers.Loudness
{
    public interface ILoudnessMeter
    {
        /// <summary>
        /// A song's average loudness in LUFS (EBU R128). Null when it isn't audio ffmpeg can read, or it's silent
        /// </summary>
        /// <exception cref="Exceptions.ExternalServiceException">ffmpeg isn't installed, or took far too long</exception>
        Task<double?> Measure(Stream audio);
    }
}
