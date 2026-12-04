namespace Rabbithole.Domain.Helpers.FakeNavidrome
{
    /// <summary>FNV-1a. string.GetHashCode changes every run, and the fake library has to look the same each time</summary>
    public static class StableHash
    {
        public static int Of(string value)
        {
            unchecked
            {
                var hash = 2166136261;
                foreach (var c in value)
                {
                    hash = (hash ^ c) * 16777619;
                }

                return (int)(hash & 0x7FFFFFFF);
            }
        }
    }
}
