using System;
using System.Collections.Generic;
using WorldNews;

internal static class TestWorldNews
{
    private static void Main()
    {
        List<NewsFeed> feeds = new List<NewsFeed>();
        feeds.Add(new NewsFeed("BBC World", "https://feeds.bbci.co.uk/news/world/rss.xml"));
        feeds.Add(new NewsFeed("heise online", "https://www.heise.de/rss/heise-atom.xml"));

        using (NewsLoader loader = new NewsLoader())
        {
            List<string> errors;
            List<NewsItem> items = loader.Load(feeds, 10, out errors);
            Console.WriteLine("ITEMS: " + items.Count + " ERRORS: " + errors.Count);
            foreach (string error in errors)
            {
                Console.WriteLine("  ERROR: " + error);
            }
            for (int i = 0; i < items.Count; i++)
            {
                Console.WriteLine("  " + items[i].Published.ToString("dd.MM. HH:mm") + " | " +
                                  items[i].FeedName + " | " + items[i].Title);
            }
            if (items.Count > 0 && !string.IsNullOrEmpty(items[0].ImageUrl))
            {
                string image = loader.DownloadImage(items[0].ImageUrl);
                Console.WriteLine("IMAGE: " + image + " " + new System.IO.FileInfo(image).Length);
            }
        }
    }
}
