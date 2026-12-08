using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using WorldNews;

internal static class TestNewsTicker
{
    private static int failures;

    private static void Check(bool condition, string message)
    {
        Console.WriteLine((condition ? "PASS: " : "FAIL: ") + message);
        if (!condition)
        {
            failures++;
        }
    }

    private static NewsItem Item(string title)
    {
        NewsItem item = new NewsItem();
        item.Title = title;
        return item;
    }

    private static int Main()
    {
        List<NewsItem> items = new List<NewsItem>();
        items.Add(Item("Alpha"));
        items.Add(Item(" "));
        items.Add(Item("Beta"));
        items.Add(Item("Gamma"));

        string ticker = NewsTickerBuilder.Build(items, " | ", 100);
        Check(ticker == "Alpha | Beta | Gamma", "ticker joins non-empty titles");

        Check(NewsTickerBuilder.Build(null, " | ", 100) == string.Empty, "null list");
        Check(NewsTickerBuilder.Build(new List<NewsItem>(), " | ", 100) == string.Empty, "empty list");
        Check(NewsTickerBuilder.Build(items, "", 100).Contains("Alpha"), "default separator");
        Check(NewsTickerBuilder.Build(items, " | ", 5) == "Alpha", "max length stops early");

        byte[] latin1 = Encoding.GetEncoding("ISO-8859-1").GetBytes(
            "<?xml version=\"1.0\" encoding=\"ISO-8859-1\"?><rss><channel><title>Grüße &amp; Öl</title></channel></rss>");
        XDocument document = NewsLoader.ParseXml(latin1);
        Check(document.Descendants("title").First().Value == "Grüße & Öl",
            "latin-1 XML keeps German umlauts");

        byte[] utf8 = Encoding.UTF8.GetBytes(
            "<?xml version=\"1.0\" encoding=\"utf-8\"?><rss><channel><title>Ärger über Öl</title></channel></rss>");
        Check(NewsLoader.ParseXml(utf8).Descendants("title").First().Value == "Ärger über Öl",
            "utf-8 XML keeps German umlauts");

        Console.WriteLine(failures == 0 ? "PASS: NewsTickerBuilder" : "FAIL: NewsTickerBuilder");
        return failures == 0 ? 0 : 1;
    }
}
