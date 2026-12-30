using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace WorldNews
{
    internal sealed class NewsFeed
    {
        internal string Name { get; set; }
        internal string Url { get; set; }
        internal string Description { get; set; }
        internal string ImageUrl { get; set; }
        internal DateTime LastUpdated { get; set; }

        internal NewsFeed(string name, string url)
        {
            Name = name;
            Url = url;
            Description = string.Empty;
            ImageUrl = string.Empty;
            LastUpdated = DateTime.MinValue;
        }
    }

    internal sealed class NewsItem
    {
        internal string Title { get; set; }
        internal string Link { get; set; }
        internal string Description { get; set; }
        internal string ImageUrl { get; set; }
        internal string FeedName { get; set; }
        internal DateTime Published { get; set; }
    }

    internal sealed class NewsLoader : IDisposable
    {
        private const int RequestTimeoutMilliseconds = 15000;

        private readonly WebClient client;

        internal NewsLoader()
        {
            client = new TimeoutWebClient(RequestTimeoutMilliseconds);
            client.Headers.Add("user-agent", "WorldNews-MediaPortal/2.0 (+https://github.com/gheitmann/WorldNews)");
        }

        /// <summary>
        /// WebClient without a request timeout can block for the operating system
        /// TCP timeout when a feed host stalls, which used to freeze the whole UI.
        /// </summary>
        private sealed class TimeoutWebClient : WebClient
        {
            private readonly int timeout;

            internal TimeoutWebClient(int timeoutMilliseconds)
            {
                timeout = timeoutMilliseconds;
            }

            protected override WebRequest GetWebRequest(Uri address)
            {
                WebRequest request = base.GetWebRequest(address);
                if (request != null)
                {
                    request.Timeout = timeout;
                    HttpWebRequest http = request as HttpWebRequest;
                    if (http != null)
                    {
                        http.ReadWriteTimeout = timeout;
                        http.AllowAutoRedirect = true;
                        http.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                    }
                }
                return request;
            }
        }

        internal List<NewsItem> Load(List<NewsFeed> feeds, int maxItems, out List<string> errors)
        {
            List<NewsItem> items = new List<NewsItem>();
            errors = new List<string>();

            foreach (NewsFeed feed in feeds)
            {
                try
                {
                    byte[] data = client.DownloadData(feed.Url);
                    XDocument document = ParseXml(data);
                    UpdateFeedMetadata(feed, document);
                    List<NewsItem> parsed = ParseDocument(document, feed);
                    items.AddRange(parsed);
                }
                catch (Exception error)
                {
                    errors.Add(feed.Name + ": " + error.Message);
                }
            }

            return MergeNews(items, maxItems);
        }

        /// <summary>
        /// Deduplicates syndicated articles by link (or title when no link is
        /// available) and sorts newest first with a deterministic tie-break.
        /// </summary>
        internal static List<NewsItem> MergeNews(List<NewsItem> items, int maxItems)
        {
            List<NewsItem> unique = new List<NewsItem>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (items != null)
            {
                foreach (NewsItem item in items)
                {
                    if (item == null)
                    {
                        continue;
                    }
                    string key = string.IsNullOrEmpty(item.Link) ? item.Title ?? string.Empty : item.Link;
                    if (string.IsNullOrEmpty(key) || !seen.Add(key))
                    {
                        continue;
                    }
                    unique.Add(item);
                }
            }

            unique.Sort(delegate(NewsItem left, NewsItem right)
            {
                int byDate = right.Published.CompareTo(left.Published);
                if (byDate != 0)
                {
                    return byDate;
                }
                int byLink = string.Compare(left.Link ?? string.Empty, right.Link ?? string.Empty,
                    StringComparison.Ordinal);
                if (byLink != 0)
                {
                    return byLink;
                }
                return string.Compare(left.Title ?? string.Empty, right.Title ?? string.Empty,
                    StringComparison.Ordinal);
            });

            if (maxItems >= 0 && unique.Count > maxItems)
            {
                unique.RemoveRange(maxItems, unique.Count - maxItems);
            }
            return unique;
        }

        internal static XDocument ParseXml(byte[] data)
        {
            // Let the XML parser honor the BOM and the encoding declaration.
            // WebClient.DownloadString decoded some feeds with the wrong
            // codepage, which broke German umlauts in titles.
            using (MemoryStream stream = new MemoryStream(data))
            {
                return XDocument.Load(stream, LoadOptions.PreserveWhitespace);
            }
        }

        private static void UpdateFeedMetadata(NewsFeed feed, XDocument document)
        {
            try
            {
                XElement channel = document.Descendants()
                    .FirstOrDefault(element => element.Name.LocalName == "channel");
                XElement root = channel ?? document.Root;
                if (root == null)
                {
                    return;
                }
                // The feed name is configured by the user in settings; only fall
                // back to the feed title when no name was configured.
                if (string.IsNullOrEmpty(feed.Name))
                {
                    string title = Value(root, "title");
                    if (!string.IsNullOrEmpty(title))
                    {
                        feed.Name = CleanText(title);
                    }
                }
                string description = Value(root, "description");
                if (string.IsNullOrEmpty(description))
                {
                    description = Value(root, "subtitle");
                }
                if (!string.IsNullOrEmpty(description))
                {
                    feed.Description = CleanText(description);
                }
                string image = string.Empty;
                XElement imageElement = root.Elements()
                    .FirstOrDefault(element => element.Name.LocalName == "image");
                if (imageElement != null)
                {
                    image = Value(imageElement, "url");
                }
                if (string.IsNullOrEmpty(image))
                {
                    image = Value(root, "logo");
                }
                if (string.IsNullOrEmpty(image))
                {
                    image = Value(root, "icon");
                }
                if (!string.IsNullOrEmpty(image))
                {
                    feed.ImageUrl = image;
                }
                string updated = Value(root, "lastBuildDate");
                if (string.IsNullOrEmpty(updated))
                {
                    updated = Value(root, "updated");
                }
                if (string.IsNullOrEmpty(updated))
                {
                    updated = Value(root, "pubDate");
                }
                DateTime date;
                if (DateTime.TryParse(updated, out date))
                {
                    feed.LastUpdated = date;
                }
            }
            catch
            {
            }
        }

        private static List<NewsItem> ParseDocument(XDocument document, NewsFeed feed)
        {
            List<NewsItem> result = new List<NewsItem>();
            IEnumerable<XElement> entries = document.Descendants()
                .Where(element => element.Name.LocalName == "item" || element.Name.LocalName == "entry");

            foreach (XElement entry in entries)
            {
                string title = Value(entry, "title");
                if (string.IsNullOrEmpty(title))
                {
                    continue;
                }

                string link = Value(entry, "link");
                if (string.IsNullOrEmpty(link))
                {
                    // Atom feeds often declare self/enclosure links before the
                    // alternate article link; prefer rel="alternate".
                    XElement linkElement = entry.Elements()
                        .FirstOrDefault(element => element.Name.LocalName == "link" &&
                                                  IsAlternateLink(element) &&
                                                  element.Attribute("href") != null);
                    if (linkElement == null)
                    {
                        linkElement = entry.Elements()
                            .FirstOrDefault(element => element.Name.LocalName == "link" &&
                                                      element.Attribute("href") != null);
                    }
                    if (linkElement != null)
                    {
                        link = (string)linkElement.Attribute("href");
                    }
                }

                string description = Value(entry, "description");
                if (string.IsNullOrEmpty(description))
                {
                    description = Value(entry, "summary");
                }
                if (string.IsNullOrEmpty(description))
                {
                    description = Value(entry, "content");
                }

                string image = FindImage(entry, description);
                string publishedText = Value(entry, "pubDate");
                if (string.IsNullOrEmpty(publishedText))
                {
                    publishedText = Value(entry, "published");
                }
                if (string.IsNullOrEmpty(publishedText))
                {
                    publishedText = Value(entry, "updated");
                }
                if (string.IsNullOrEmpty(publishedText))
                {
                    publishedText = Value(entry, "date");
                }

                DateTime published = ParsePublishedDate(publishedText);

                result.Add(new NewsItem
                {
                    Title = CleanText(title),
                    Link = WebUtility.HtmlDecode(link ?? string.Empty).Trim(),
                    Description = CleanText(description),
                    ImageUrl = image,
                    FeedName = feed.Name,
                    Published = published
                });
            }
            return result;
        }

        private static bool IsAlternateLink(XElement element)
        {
            XAttribute rel = element.Attribute("rel");
            return rel == null || rel.Value.Equals("alternate", StringComparison.OrdinalIgnoreCase);
        }

        private static DateTime ParsePublishedDate(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return DateTime.MinValue;
            }
            DateTime parsed;
            if (DateTime.TryParse(text, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out parsed))
            {
                // Sort and display in local time so "time ago" stays consistent
                // while feeds from different time zones compare as instants.
                return parsed.Kind == DateTimeKind.Utc ? parsed.ToLocalTime() : parsed;
            }
            DateTimeOffset offset;
            if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out offset))
            {
                return offset.LocalDateTime;
            }
            return DateTime.MinValue;
        }

        private static string FindImage(XElement entry, string description)
        {
            foreach (XElement element in entry.Descendants())
            {
                if (element.Name.LocalName == "content" || element.Name.LocalName == "thumbnail")
                {
                    XAttribute url = element.Attribute("url");
                    if (url != null && !string.IsNullOrEmpty(url.Value))
                    {
                        return url.Value;
                    }
                }
                if (element.Name.LocalName == "enclosure")
                {
                    XAttribute url = element.Attribute("url");
                    XAttribute type = element.Attribute("type");
                    if (url != null && (type == null || type.Value.StartsWith("image", StringComparison.OrdinalIgnoreCase)))
                    {
                        return url.Value;
                    }
                }
            }

            if (!string.IsNullOrEmpty(description))
            {
                Match image = Regex.Match(description, "<img[^>]+src=[\"']([^\"']+)[\"']",
                    RegexOptions.IgnoreCase);
                if (image.Success)
                {
                    return WebUtility.HtmlDecode(image.Groups[1].Value);
                }
            }
            return string.Empty;
        }

        private static string Value(XElement parent, string localName)
        {
            XElement element = parent.Elements().FirstOrDefault(child => child.Name.LocalName == localName);
            return element == null ? string.Empty : element.Value;
        }

        internal string DownloadImage(string url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return string.Empty;
            }

            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "WorldNews");
            if (!System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.CreateDirectory(folder);
            }
            string extension = System.IO.Path.GetExtension(new Uri(url).LocalPath);
            if (string.IsNullOrEmpty(extension) || extension.Length > 5)
            {
                extension = ".jpg";
            }
            string file = System.IO.Path.Combine(folder, Math.Abs(url.GetHashCode()).ToString() + extension);
            if (System.IO.File.Exists(file) && new System.IO.FileInfo(file).Length > 0)
            {
                return file;
            }
            string temp = file + ".tmp";
            client.DownloadFile(url, temp);
            if (System.IO.File.Exists(file))
            {
                System.IO.File.Delete(file);
            }
            System.IO.File.Move(temp, file);
            return file;
        }

        private static string CleanText(string html)
        {
            if (string.IsNullOrEmpty(html))
            {
                return string.Empty;
            }
            string text = Regex.Replace(html, "<[^>]+>", " ");
            text = WebUtility.HtmlDecode(text);
            text = Regex.Replace(text, @"\s+", " ").Trim();
            return text;
        }

        public void Dispose()
        {
            client.Dispose();
        }
    }
}
