using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace RTSmartQuicksaves
{
    /// <summary>The number in a quicksave's display name. No game types, as in Retention.cs.</summary>
    public static class Numbering
    {
        private static readonly Regex s_Digits = new Regex("[0-9]+", RegexOptions.Compiled);

        /// <summary>
        /// One more than the highest number among the names. The newest quicksave is never pruned
        /// and has the highest number, so a number is not used twice.
        /// </summary>
        public static int Next(IEnumerable<string> names, string prefix)
        {
            int highest = 0;
            foreach (string name in names)
            {
                highest = Math.Max(highest, NumberOf(name, prefix));
            }
            return highest + 1;
        }

        /// <summary>
        /// The first number after the prefix; 0 if there is none. The game makes duplicate names
        /// unique with a suffix ("Quick 4 1"), so the last number would be wrong. A save made
        /// in another game language has another prefix; then it is the first number in the name.
        /// </summary>
        public static int NumberOf(string name, string prefix)
        {
            if (string.IsNullOrEmpty(name))
            {
                return 0;
            }
            int start = !string.IsNullOrEmpty(prefix) && name.StartsWith(prefix, StringComparison.Ordinal)
                ? prefix.Length
                : 0;
            // int.MaxValue would overflow Next(); no real name gets there.
            return int.TryParse(s_Digits.Match(name, start).Value, out int n) && n < int.MaxValue ? n : 0;
        }
    }
}
