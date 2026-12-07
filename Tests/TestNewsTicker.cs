using System;
using System.Collections.Generic;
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

        Console.WriteLine(failures == 0 ? "PASS: NewsTickerBuilder" : "FAIL: NewsTickerBuilder");
        return failures == 0 ? 0 : 1;
    }
}
