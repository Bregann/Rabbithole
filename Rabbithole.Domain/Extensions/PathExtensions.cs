namespace Rabbithole.Domain.Extensions
{
    public static class PathExtensions
    {
        /// <summary>The path from rootPath to fullPath, always with forward slashes so it reads the same on every OS</summary>
        public static string ToRelativePath(this string fullPath, string rootPath)
        {
            return Path.GetRelativePath(rootPath, fullPath).Replace('\\', '/');
        }
    }
}
