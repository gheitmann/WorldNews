using System;
using System.Collections.Generic;
using System.Text;

namespace WorldNews
{
    internal static class NewsTickerBuilder
    {
        public static string Build(IEnumerable<NewsItem> items, string separator, int maxLength)
        {
            if (items == null)
            {
                return string.Empty;
            }
            string divider = string.IsNullOrEmpty(separator) ? "   |   " : separator;
            int limit = maxLength > 0 ? maxLength : 2000;
            StringBuilder builder = new StringBuilder();
            foreach (NewsItem item in items)
            {
                if (item == null || string.IsNullOrEmpty(item.Title))
                {
                    continue;
                }
                string title = item.Title.Trim();
                if (title.Length == 0)
                {
                    continue;
                }
                if (builder.Length > 0)
                {
                    builder.Append(divider);
                }
                builder.Append(title);
                if (builder.Length >= limit)
                {
                    break;
                }
            }
            if (builder.Length > limit)
            {
                builder.Length = limit;
                builder.Append("...");
            }
            return builder.ToString();
        }
    }
}
