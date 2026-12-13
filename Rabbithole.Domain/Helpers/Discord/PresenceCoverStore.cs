using Rabbithole.Domain.DTOs.Discord;
using Rabbithole.Domain.Interfaces.Helpers.Discord;
using System.Buffers.Text;
using System.Security.Cryptography;

namespace Rabbithole.Domain.Helpers.Discord
{
    /// <summary>
    /// Kept in memory: a restart only loses links to covers Discord has already fetched and cached. Each cover lasts a day
    /// from when it was last asked for, and expired ones are cleared out whenever a new one is added
    /// </summary>
    public class PresenceCoverStore(TimeProvider timeProvider) : IPresenceCoverStore
    {
        public static readonly TimeSpan CoverLifetime = TimeSpan.FromHours(24);

        // 96 random bits: 16 characters in a link, and not guessable
        private const int CodeBytes = 12;

        private readonly Lock _lock = new();
        private readonly Dictionary<string, PresenceCover> _coversByCode = [];
        private readonly Dictionary<(int UserId, string CoverArtId), string> _codesByCover = [];

        public string Add(int userId, string coverArtId)
        {
            var now = timeProvider.GetUtcNow();

            lock (_lock)
            {
                RemoveExpired(now);

                var key = (userId, coverArtId);
                var cover = new PresenceCover { UserId = userId, CoverArtId = coverArtId, ExpiresAt = now + CoverLifetime };

                if (!_codesByCover.TryGetValue(key, out var code))
                {
                    code = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(CodeBytes));
                    _codesByCover[key] = code;
                }

                _coversByCode[code] = cover;
                return code;
            }
        }

        public PresenceCover? Get(string code)
        {
            lock (_lock)
            {
                return _coversByCode.TryGetValue(code, out var cover) && cover.ExpiresAt > timeProvider.GetUtcNow() ? cover : null;
            }
        }

        private void RemoveExpired(DateTimeOffset now)
        {
            foreach (var (code, cover) in _coversByCode.Where(x => x.Value.ExpiresAt <= now).ToArray())
            {
                _coversByCode.Remove(code);
                _codesByCover.Remove((cover.UserId, cover.CoverArtId));
            }
        }
    }
}
