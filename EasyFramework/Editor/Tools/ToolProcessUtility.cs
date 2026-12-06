using System.Text;

namespace EasyFramework.Editor
{
    internal static class ToolProcessUtility
    {
        internal static string Quote(string argument)
        {
            var result = new StringBuilder("\"");
            var slashes = 0;
            foreach (var character in argument)
            {
                if (character == '\\') { slashes++; continue; }
                result.Append('\\', character == '\"' ? slashes * 2 + 1 : slashes);
                result.Append(character);
                slashes = 0;
            }
            return result.Append('\\', slashes * 2).Append('\"').ToString();
        }
    }
}
