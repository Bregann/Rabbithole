using Rabbithole.Domain.Enums;
using Rabbithole.Domain.Interfaces.Helpers.Audiobooks;
using Rabbithole.Domain.Interfaces.Helpers.Settings;

namespace Rabbithole.Domain.Helpers.Audiobooks
{
    public class AudiobookPathHelper(IEnvironmentalSettingHelper environmentalSettingHelper) : IAudiobookPathHelper
    {
        public string? GetRootPath()
        {
            try
            {
                var path = environmentalSettingHelper.GetEnvironmentalSettingValue(EnvironmentalSettingEnum.AudiobooksPath);
                return string.IsNullOrWhiteSpace(path) ? null : Path.GetFullPath(path.Trim());
            }
            catch (KeyNotFoundException)
            {
                return null;
            }
        }

        public string? ResolvePath(string relativePath)
        {
            var root = GetRootPath();

            if (root == null)
            {
                return null;
            }

            var rootWithSeparator = Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar;
            var fullPath = Path.GetFullPath(Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar)));

            // Stored paths come from the scan, but never let one reach outside the folder
            return fullPath.StartsWith(rootWithSeparator, StringComparison.Ordinal) ? fullPath : null;
        }
    }
}
