using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using MediaPortal.Dialogs;
using MediaPortal.GUI.Library;
using MediaPortal.Configuration;

namespace WorldNews
{
    [PluginIcons("WorldNews.PluginIcon.png", "WorldNews.PluginIconDisabled.png")]
    public class WorldNewsWindow : GUIWindow, ISetupForm
    {
        private const int WindowId = 7979;

        private const int NewsListControlId = 50;

        // Skin contract: control id 50 is the news list. Stock multi-view skin
        // files (Apollo, Titan, Ares, Avalon, DefaultWideHD, ...) declare a
        // facadeview with the same id first and the listcontrol after it, so the
        // list control is resolved explicitly instead of via [SkinControl].
        private GUIListControl newsList = null;

        private WorldNewsSettings settings;
        private NewsLoader loader;
        private List<NewsItem> items;
        private int selectedIndex;
        private bool german;
        private System.Windows.Forms.Timer refreshTimer;
        private volatile bool loading;
        private bool destroyed;
        // Incremented whenever the window publishes its own ticker so a late
        // startup-ticker callback cannot overwrite the loaded news list ticker.
        private int tickerGeneration;

        public WorldNewsWindow()
        {
            GetID = WindowId;
        }

        public override int GetID
        {
            get { return WindowId; }
            set { }
        }

        public override bool Init()
        {
            bool loaded = Load(GUIGraphicsContext.Skin + @"\WorldNews.xml");
            settings = WorldNewsSettings.Load();
            german = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("de", StringComparison.OrdinalIgnoreCase);
            ResetStartupProperties();
            StartStartupTicker(settings);
            return loaded;
        }

        protected override void OnWindowLoaded()
        {
            base.OnWindowLoaded();
            newsList = null;
            List<GUIControl> otherViews = new List<GUIControl>();
            CollectNewsViews(Children, otherViews);
            // Multi-view layouts stack facadeview/thumbnailpanel/filmstrip on the
            // same id; only the list view is populated by this plugin.
            if (newsList != null)
            {
                foreach (GUIControl control in otherViews)
                {
                    control.Visible = false;
                }
            }
        }

        private void CollectNewsViews(GUIControlCollection controls, List<GUIControl> otherViews)
        {
            if (controls == null)
            {
                return;
            }
            foreach (GUIControl control in controls)
            {
                CollectNewsView(control, otherViews);
            }
        }

        private void CollectNewsView(GUIControl control, List<GUIControl> otherViews)
        {
            if (control == null)
            {
                return;
            }
            GUIFacadeControl facade = control as GUIFacadeControl;
            if (facade != null)
            {
                GUIListControl facadeList = facade.ListLayout;
                if (facadeList != null && facadeList.GetID == NewsListControlId && newsList == null)
                {
                    newsList = facadeList;
                }
                else if (control.GetID == NewsListControlId)
                {
                    otherViews.Add(control);
                }
                return;
            }
            GUIGroup group = control as GUIGroup;
            if (group != null)
            {
                CollectNewsViews(group.Children, otherViews);
                return;
            }
            GUIListControl list = control as GUIListControl;
            if (list != null && control.GetID == NewsListControlId)
            {
                if (newsList == null)
                {
                    newsList = list;
                }
                else
                {
                    otherViews.Add(control);
                }
                return;
            }
            if (control.GetID == NewsListControlId)
            {
                otherViews.Add(control);
            }
        }

        public override GUIControl GetControl(int iControlId)
        {
            if (iControlId == NewsListControlId && newsList != null)
            {
                return newsList;
            }
            return base.GetControl(iControlId);
        }

        private void ResetStartupProperties()
        {
            string[] names = { "Status", "Count", "FeedCount", "MergeNews", "ViewMode", "ActiveFeed", "NewsTicker",
                "NewsItemText", "NewsItemDate", "NewsItemTime", "NewsItemAgo", "NewsItemLink", "NewsText", "NewsFrom",
                "NewsLink", "NewsItemDescription", "NewsItemNumber", "NewsItemCount", "NewsItemImage", "NewsTitle",
                "NewsDescription", "NewsDate", "NewsTime", "NewsImage", "NewsItemTitle", "NewsCopyright", "FooterText" };
            foreach (string name in names)
            {
                Set(name, string.Empty);
            }
        }

        private void StartStartupTicker(WorldNewsSettings activeSettings)
        {
            if (activeSettings == null || activeSettings.Feeds == null || activeSettings.Feeds.Count == 0)
            {
                return;
            }
            List<NewsFeed> feeds = new List<NewsFeed>();
            if (activeSettings.MergeNews || activeSettings.ActiveFeedIndex < 0 ||
                activeSettings.ActiveFeedIndex >= activeSettings.Feeds.Count)
            {
                feeds.AddRange(activeSettings.Feeds);
            }
            else
            {
                feeds.Add(activeSettings.Feeds[activeSettings.ActiveFeedIndex]);
            }
            // Local file: feeds are loaded on a worker thread as well: file://
            // UNC shares can block a synchronous open on MPMain.
            int startupGeneration = System.Threading.Thread.VolatileRead(ref tickerGeneration);
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                int startupCount;
                string startupError;
                string ticker = LoadStartupTicker(feeds, activeSettings, out startupCount, out startupError);
                try
                {
                    GUIWindowManager.SendThreadCallbackAndWait(delegate(int p1, int p2, object data)
                    {
                        // A window load may have published the full ticker while
                        // this startup snapshot was still being fetched.
                        if (destroyed || startupGeneration != System.Threading.Thread.VolatileRead(ref tickerGeneration))
                        {
                            return 0;
                        }
                        GUIPropertyManager.SetProperty("#WorldNews.NewsTicker", ticker ?? string.Empty);
                        Log.Info("WorldNews startup ticker: items={0} length={1} error={2}", startupCount, ticker == null ? 0 : ticker.Length, startupError);
                        return 0;
                    }, 0, 0, null);
                }
                catch (Exception error)
                {
                    Log.Error("WorldNews startup callback failed: {0}", error.Message);
                }
            });
        }

        private static string LoadStartupTicker(List<NewsFeed> feeds, WorldNewsSettings activeSettings,
            out int startupCount, out string startupError)
        {
            string ticker = string.Empty;
            startupError = string.Empty;
            startupCount = 0;
            try
            {
                using (NewsLoader worker = new NewsLoader())
                {
                    List<string> errors;
                    List<NewsItem> startupItems = worker.Load(feeds,
                        Math.Min(10, Math.Max(1, activeSettings.MaxItems)), out errors);
                    startupCount = startupItems.Count;
                    startupError = errors == null ? string.Empty : string.Join("; ", errors.ToArray());
                    ticker = NewsTickerBuilder.Build(startupItems, "   |   ", 2000);
                }
            }
            catch (Exception error)
            {
                startupError = error.Message;
            }
            return ticker;
        }

        protected override void OnPageLoad()
        {
            base.OnPageLoad();
            destroyed = false;
            loading = false;
            settings = WorldNewsSettings.Load();
            german = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("de", StringComparison.OrdinalIgnoreCase);
            SetTranslations();
            LoadNews(false);

            if (settings.RefreshSeconds > 0)
            {
                refreshTimer = new System.Windows.Forms.Timer();
                refreshTimer.Interval = Math.Max(30000, settings.RefreshSeconds * 1000);
                refreshTimer.Tick += delegate { LoadNews(true); };
                refreshTimer.Start();
            }
        }

        protected override void OnPageDestroy(int newWindowId)
        {
            destroyed = true;
            if (refreshTimer != null)
            {
                refreshTimer.Stop();
                refreshTimer.Dispose();
                refreshTimer = null;
            }
            if (loader != null)
            {
                loader.Dispose();
                loader = null;
            }
            base.OnPageDestroy(newWindowId);
        }

        private void EnsureLoader()
        {
            if (loader == null)
            {
                loader = new NewsLoader();
            }
        }

        private void LoadNews(bool preserveSelection)
        {
            if (loading)
            {
                return;
            }
            loading = true;

            string previousLink = null;
            if (preserveSelection && items != null && selectedIndex >= 0 && selectedIndex < items.Count)
            {
                previousLink = items[selectedIndex].Link;
            }

            WorldNewsSettings activeSettings = settings;
            List<NewsFeed> feeds = new List<NewsFeed>();
            if (activeSettings.MergeNews || activeSettings.ActiveFeedIndex < 0 ||
                activeSettings.ActiveFeedIndex >= activeSettings.Feeds.Count)
            {
                feeds.AddRange(activeSettings.Feeds);
            }
            else
            {
                feeds.Add(activeSettings.Feeds[activeSettings.ActiveFeedIndex]);
            }

            // Feeds are fetched on a worker thread. Loading them on the UI thread
            // froze MediaPortal for the duration of a slow or dead feed host.
            Set("Status", T("Lade Feeds...", "Loading feeds..."));
            NewsLoadResult pending = new NewsLoadResult();
            pending.PreviousLink = previousLink;

            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                List<string> errors = new List<string>();
                try
                {
                    using (NewsLoader worker = new NewsLoader())
                    {
                        pending.Items = worker.Load(feeds, activeSettings.MaxItems, out errors);
                    }
                }
                catch (Exception error)
                {
                    errors.Add(error.Message);
                    pending.Items = new List<NewsItem>();
                }
                pending.Errors = errors;
                try
                {
                    GUIWindowManager.SendThreadCallback(OnNewsLoaded, 0, 0, pending);
                }
                catch
                {
                    loading = false;
                }
            });
        }

        private sealed class NewsLoadResult
        {
            internal List<NewsItem> Items;
            internal List<string> Errors;
            internal string PreviousLink;
        }

        private int OnNewsLoaded(int param1, int param2, object data)
        {
            NewsLoadResult result = data as NewsLoadResult;
            loading = false;
            if (destroyed || result == null)
            {
                return 0;
            }

            items = result.Items ?? new List<NewsItem>();
            List<string> errors = result.Errors ?? new List<string>();
            MediaPortal.GUI.Library.Log.Info("WorldNews: loaded " + items.Count + " item(s), " +
                errors.Count + " error(s), merge=" + settings.MergeNews + ", activeFeed=" + settings.ActiveFeedIndex);
            FillList();
            ApplyFeedProperties();
            Set("Count", items.Count.ToString(CultureInfo.InvariantCulture));
            Set("FeedCount", settings.Feeds.Count.ToString(CultureInfo.InvariantCulture));
            Set("MergeNews", settings.MergeNews ? "true" : "false");
            Set("ViewMode", settings.ViewMode);
            Set("ActiveFeed", settings.ActiveFeedIndex < 0 || settings.ActiveFeedIndex >= settings.Feeds.Count
                ? T("Alle Feeds", "All feeds")
                : settings.Feeds[settings.ActiveFeedIndex].Name);
            if (errors.Count > 0)
            {
                Set("Status", errors.Count + T(" Feed-Fehler: ", " feed error(s): ") + errors[0]);
            }
            else
            {
                string feedWord = settings.Feeds.Count == 1 ? T(" Feed", " feed") : T(" Feeds", " feeds");
                Set("Status", items.Count + T(" Schlagzeilen aus ", " headlines from ") +
                    (settings.MergeNews ? settings.Feeds.Count : 1) + feedWord);
            }
            // Publish the window ticker and invalidate any older startup ticker.
            System.Threading.Interlocked.Increment(ref tickerGeneration);
            Set("NewsTicker", NewsTickerBuilder.Build(items, "   |   ", 2000));

            if (items.Count > 0)
            {
                int index = 0;
                if (result.PreviousLink != null)
                {
                    for (int i = 0; i < items.Count; i++)
                    {
                        if (items[i].Link == result.PreviousLink)
                        {
                            index = i;
                            break;
                        }
                    }
                }
                selectedIndex = index;
                if (newsList != null)
                {
                    newsList.SelectedListItemIndex = index;
                }
                DisplayItem(index);
            }
            else
            {
                ClearItemProperties();
            }
            return 0;
        }

        private void FillList()
        {
            if (newsList == null)
            {
                return;
            }
            newsList.Clear();
            for (int i = 0; i < items.Count; i++)
            {
                NewsItem item = items[i];
                GUIListItem listItem = new GUIListItem(item.Title);
                listItem.ItemId = i;
                listItem.Label2 = item.FeedName;
                listItem.Label3 = item.Published == DateTime.MinValue
                    ? string.Empty
                    : item.Published.ToString("dd.MM. HH:mm");
                listItem.OnItemSelected += OnItemSelected;
                newsList.Add(listItem);
            }
        }

        private void OnItemSelected(GUIListItem item, GUIControl parent)
        {
            if (item != null)
            {
                DisplayItem(item.ItemId);
            }
        }

        private void DisplayItem(int index)
        {
            if (items == null || index < 0 || index >= items.Count)
            {
                return;
            }
            selectedIndex = index;
            NewsItem item = items[index];
            string dateText = item.Published == DateTime.MinValue ? string.Empty : item.Published.ToString("dd.MM.yyyy");
            string timeText = item.Published == DateTime.MinValue ? string.Empty : item.Published.ToString("HH:mm");
            string ago = string.Empty;
            if (item.Published != DateTime.MinValue)
            {
                TimeSpan age = DateTime.Now - item.Published;
                if (age.TotalMinutes < 60) ago = (int)age.TotalMinutes + " min";
                else if (age.TotalHours < 24) ago = (int)age.TotalHours + " h";
                else ago = (int)age.TotalDays + " d";
            }

            Set("NewsItemText", item.Title);
            Set("NewsItemDate", dateText);
            Set("NewsItemTime", timeText);
            Set("NewsItemAgo", ago);
            Set("NewsItemLink", item.Link);
            Set("NewsText", item.Description);
            Set("NewsFrom", item.FeedName);
            Set("NewsLink", item.Link);
            Set("NewsItemDescription", item.Description);
            Set("NewsItemNumber", (index + 1).ToString(CultureInfo.InvariantCulture));
            Set("NewsItemCount", items.Count.ToString(CultureInfo.InvariantCulture));

            if (settings.ShowImages && !string.IsNullOrEmpty(item.ImageUrl))
            {
                try
                {
                    EnsureLoader();
                    Set("NewsItemImage", loader.DownloadImage(item.ImageUrl));
                }
                catch
                {
                    Set("NewsItemImage", string.Empty);
                }
            }
            else
            {
                Set("NewsItemImage", string.Empty);
            }
        }

        private void ApplyFeedProperties()
        {
            if (!settings.MergeNews && settings.ActiveFeedIndex >= 0 && settings.ActiveFeedIndex < settings.Feeds.Count)
            {
                NewsFeed feed = settings.Feeds[settings.ActiveFeedIndex];
                Set("NewsTitle", feed.Name);
                Set("NewsDescription", feed.Description);
                Set("NewsDate", feed.LastUpdated == DateTime.MinValue ? string.Empty : feed.LastUpdated.ToString("dd.MM.yyyy"));
                Set("NewsTime", feed.LastUpdated == DateTime.MinValue ? string.Empty : feed.LastUpdated.ToString("HH:mm"));
                if (settings.ShowImages && !string.IsNullOrEmpty(feed.ImageUrl))
                {
                    try
                    {
                        EnsureLoader();
                        Set("NewsImage", loader.DownloadImage(feed.ImageUrl));
                    }
                    catch
                    {
                        Set("NewsImage", string.Empty);
                    }
                }
                else
                {
                    Set("NewsImage", string.Empty);
                }
            }
            else
            {
                Set("NewsTitle", T("Weltnachrichten", "World News"));
                Set("NewsDescription", T("Zusammengeführte Feeds", "Merged feeds"));
                Set("NewsDate", DateTime.Now.ToString("dd.MM.yyyy"));
                Set("NewsTime", DateTime.Now.ToString("HH:mm"));
                Set("NewsImage", string.Empty);
            }
        }

        private void ClearItemProperties()
        {
            Set("NewsItemText", string.Empty);
            Set("NewsItemDate", string.Empty);
            Set("NewsItemTime", string.Empty);
            Set("NewsItemAgo", string.Empty);
            Set("NewsItemLink", string.Empty);
            Set("NewsItemImage", string.Empty);
            Set("NewsText", string.Empty);
            Set("NewsFrom", string.Empty);
            Set("NewsLink", string.Empty);
            Set("NewsItemDescription", string.Empty);
            Set("NewsItemNumber", string.Empty);
            Set("NewsItemCount", "0");
        }

        private void ShowFeedMenu()
        {
            GUIDialogMenu menu = (GUIDialogMenu)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_MENU);
            if (menu == null)
            {
                return;
            }
            menu.Reset();
            menu.SetHeading(T("Nachrichtenquelle", "News source"));
            menu.Add(T("Alle Feeds", "All feeds"));
            foreach (NewsFeed feed in settings.Feeds)
            {
                menu.Add(feed.Name);
            }
            menu.DoModal(GetID);
            if (menu.SelectedLabel == 0)
            {
                settings.MergeNews = true;
                settings.ActiveFeedIndex = -1;
            }
            else if (menu.SelectedLabel > 0 && menu.SelectedLabel <= settings.Feeds.Count)
            {
                settings.MergeNews = false;
                settings.ActiveFeedIndex = menu.SelectedLabel - 1;
            }
            else
            {
                return;
            }
            settings.Save();
            LoadNews(false);
        }

        private void ToggleMerge()
        {
            settings.MergeNews = !settings.MergeNews;
            if (settings.MergeNews)
            {
                settings.ActiveFeedIndex = -1;
            }
            else if (settings.ActiveFeedIndex < 0 && settings.Feeds.Count > 0)
            {
                settings.ActiveFeedIndex = 0;
            }
            settings.Save();
            LoadNews(false);
        }

        private void CycleView()
        {
            if (settings.ViewMode == "List")
            {
                settings.ViewMode = "Compact";
            }
            else if (settings.ViewMode == "Compact")
            {
                settings.ViewMode = "Images";
            }
            else
            {
                settings.ViewMode = "List";
            }
            settings.Save();
            Set("ViewMode", settings.ViewMode);
        }

        private void ChangeFeed(int delta)
        {
            if (settings.Feeds.Count == 0)
            {
                return;
            }
            if (settings.MergeNews)
            {
                settings.MergeNews = false;
                settings.ActiveFeedIndex = 0;
            }
            else
            {
                settings.ActiveFeedIndex += delta;
                if (settings.ActiveFeedIndex < 0)
                {
                    settings.ActiveFeedIndex = settings.Feeds.Count - 1;
                }
                else if (settings.ActiveFeedIndex >= settings.Feeds.Count)
                {
                    settings.ActiveFeedIndex = 0;
                }
            }
            settings.Save();
            LoadNews(false);
        }

        private void SetTranslations()
        {
            Set("TranslationFeed", T("Quelle", "Source"));
            Set("TranslationMerge", T("Feeds zusammenführen", "Merge feeds"));
            Set("TranslationView", T("Ansicht", "View"));
            Set("TranslationRefresh", T("Aktualisieren", "Refresh"));
            Set("FooterText", T("MENU: Einstellungen   INFO: Bilder   REC: Aktualisieren   LINKS/RECHTS: Quelle   BACK: zurück",
                "MENU: settings   INFO: images   REC: refresh   LEFT/RIGHT: source   BACK: exit"));
        }

        private void Set(string name, string value)
        {
            GUIPropertyManager.SetProperty("#WorldNews." + name, value ?? string.Empty);
        }

        private string T(string de, string en)
        {
            return german ? de : en;
        }

        public override void OnAction(MediaPortal.GUI.Library.Action action)
        {
            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_PREVIOUS_MENU)
            {
                GUIWindowManager.ShowPreviousWindow();
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_RECORD)
            {
                LoadNews(true);
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_INFO)
            {
                settings.ShowImages = !settings.ShowImages;
                settings.Save();
                ApplyFeedProperties();
                DisplayItem(selectedIndex);
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_CONTEXT_MENU ||
                action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_ACTIONMENU)
            {
                if (ShowSetup())
                {
                    settings = WorldNewsSettings.Load();
                    LoadNews(false);
                }
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_MOVE_LEFT)
            {
                ChangeFeed(-1);
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_MOVE_RIGHT)
            {
                ChangeFeed(1);
                return;
            }

            base.OnAction(action);
        }

        protected override void OnClicked(int controlId, GUIControl control,
            MediaPortal.GUI.Library.Action.ActionType actionType)
        {
            switch (controlId)
            {
                case 2:
                    ShowFeedMenu();
                    return;
                case 3:
                    ToggleMerge();
                    return;
                case 4:
                    CycleView();
                    return;
                case 9:
                    LoadNews(true);
                    return;
            }
            base.OnClicked(controlId, control, actionType);
        }

        private bool ShowSetup()
        {
            WorldNewsSettings current = WorldNewsSettings.Load();
            using (WorldNewsSetupForm form = new WorldNewsSetupForm(current))
            {
                return form.ShowDialog() == System.Windows.Forms.DialogResult.OK;
            }
        }

        private void ShowMessage(string heading, string line)
        {
            GUIDialogOK dialog = (GUIDialogOK)GUIWindowManager.GetWindow(
                (int)GUIWindow.Window.WINDOW_DIALOG_OK);
            if (dialog == null)
            {
                return;
            }
            dialog.SetHeading(heading);
            dialog.SetLine(1, line);
            dialog.DoModal(GetID);
        }

        #region ISetupForm

        public string PluginName()
        {
            return "World News";
        }

        public string Description()
        {
            return "RSS, RDF and Atom news reader with feeds, merging, views and OPML import/export.";
        }

        public string Author()
        {
            return "Backdrop project";
        }

        public void ShowPlugin()
        {
            ShowSetup();
        }

        public bool CanEnable()
        {
            return true;
        }

        public int GetWindowId()
        {
            return WindowId;
        }

        public bool DefaultEnabled()
        {
            return true;
        }

        public bool HasSetup()
        {
            return true;
        }

        public bool GetHome(out string strButtonText, out string strButtonImage,
            out string strButtonImageFocus, out string strPictureImage)
        {
            strButtonText = PluginName();
            strButtonImage = string.Empty;
            strButtonImageFocus = string.Empty;
            strPictureImage = string.Empty;
            return true;
        }

        #endregion
    }
}
