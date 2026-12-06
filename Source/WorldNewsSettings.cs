using System;
using System.Collections.Generic;
using System.IO;
using MediaPortal.Profile;

namespace WorldNews
{
    internal sealed class WorldNewsSettings
    {
        private const string Section = "WorldNews";

        internal List<NewsFeed> Feeds { get; set; }
        internal int MaxItems { get; set; }
        internal bool ShowImages { get; set; }
        internal bool MergeNews { get; set; }
        internal int ActiveFeedIndex { get; set; }
        internal int RefreshSeconds { get; set; }
        internal string ViewMode { get; set; }

        internal WorldNewsSettings()
        {
            Feeds = new List<NewsFeed>();
            MaxItems = 50;
            ShowImages = true;
            MergeNews = true;
            ActiveFeedIndex = -1;
            RefreshSeconds = 0;
            ViewMode = "List";
        }

        internal static WorldNewsSettings CreateDefault()
        {
            WorldNewsSettings settings = new WorldNewsSettings();
            settings.Feeds.Add(new NewsFeed("BBC World", "https://feeds.bbci.co.uk/news/world/rss.xml"));
            settings.Feeds.Add(new NewsFeed("heise online", "https://www.heise.de/rss/heise-atom.xml"));
            return settings;
        }

        internal static WorldNewsSettings Load()
        {
            WorldNewsSettings settings = CreateDefault();
            try
            {
                using (Settings reader = new MPSettings())
                {
                    string stored = reader.GetValueAsString(Section, "feeds", string.Empty);
                    if (!string.IsNullOrEmpty(stored))
                    {
                        List<NewsFeed> feeds = new List<NewsFeed>();
                        foreach (string line in stored.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            string entry = line.Trim();
                            if (entry.Length == 0)
                            {
                                continue;
                            }
                            string[] parts = entry.Split(new[] { '|' }, 2);
                            if (parts.Length == 2 && parts[0].Trim().Length > 0 && parts[1].Trim().Length > 0)
                            {
                                feeds.Add(new NewsFeed(parts[0].Trim(), parts[1].Trim()));
                            }
                            else if (entry.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                            {
                                feeds.Add(new NewsFeed(new Uri(entry).Host, entry));
                            }
                        }
                        if (feeds.Count > 0)
                        {
                            settings.Feeds = feeds;
                        }
                    }
                    settings.MaxItems = reader.GetValueAsInt(Section, "maxItems", settings.MaxItems);
                    settings.ShowImages = reader.GetValueAsBool(Section, "showImages", settings.ShowImages);
                    settings.MergeNews = reader.GetValueAsBool(Section, "mergeNews", settings.MergeNews);
                    settings.ActiveFeedIndex = reader.GetValueAsInt(Section, "activeFeed", settings.ActiveFeedIndex);
                    settings.RefreshSeconds = reader.GetValueAsInt(Section, "refreshSeconds", settings.RefreshSeconds);
                    settings.ViewMode = reader.GetValueAsString(Section, "viewMode", settings.ViewMode);
                }
            }
            catch
            {
                // Keep defaults.
            }

            if (settings.MaxItems < 5)
            {
                settings.MaxItems = 50;
            }
            return settings;
        }

        internal void Save()
        {
            List<string> lines = new List<string>();
            foreach (NewsFeed feed in Feeds)
            {
                lines.Add(feed.Name.Replace("|", " ").Replace("\n", " ") + "|" + feed.Url);
            }

            using (Settings writer = new MPSettings())
            {
                writer.SetValue(Section, "feeds", string.Join("\n", lines.ToArray()));
                writer.SetValue(Section, "maxItems", MaxItems);
                writer.SetValueAsBool(Section, "showImages", ShowImages);
                writer.SetValueAsBool(Section, "mergeNews", MergeNews);
                writer.SetValue(Section, "activeFeed", ActiveFeedIndex);
                writer.SetValue(Section, "refreshSeconds", RefreshSeconds);
                writer.SetValue(Section, "viewMode", ViewMode);
            }
        }
    }
}
