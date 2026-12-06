using System;
using System.Collections.Generic;
using System.Text;
using MediaPortal.Dialogs;
using MediaPortal.GUI.Library;

namespace WorldNews
{
    public class WorldNewsWindow : GUIWindow, ISetupForm
    {
        private const int WindowId = 3358;

        [SkinControl(3)] protected GUIListControl newsList = null;
        [SkinControl(4)] protected GUILabelControl titleLabel = null;
        [SkinControl(5)] protected GUITextScrollUpControl detailText = null;
        [SkinControl(6)] protected GUIImage newsImage = null;
        [SkinControl(7)] protected GUILabelControl statusLabel = null;

        private WorldNewsSettings settings;
        private NewsLoader loader;
        private List<NewsItem> items;
        private int selectedIndex;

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
            return Load(GUIGraphicsContext.Skin + @"\WorldNews.xml");
        }

        protected override void OnPageLoad()
        {
            base.OnPageLoad();
            settings = WorldNewsSettings.Load();
            LoadNews();
        }

        protected override void OnPageDestroy(int newWindowId)
        {
            if (loader != null)
            {
                loader.Dispose();
                loader = null;
            }
            base.OnPageDestroy(newWindowId);
        }

        private void LoadNews()
        {
            if (loader != null)
            {
                loader.Dispose();
            }
            loader = new NewsLoader();

            GUIWaitCursor.Show();
            try
            {
                List<string> errors;
                items = loader.Load(settings.Feeds, settings.MaxItems, out errors);
                FillList();
                if (errors.Count > 0 && statusLabel != null)
                {
                    statusLabel.Label = errors.Count + " feed error(s): " + errors[0];
                }
                else if (statusLabel != null)
                {
                    statusLabel.Label = items.Count + " headlines from " + settings.Feeds.Count + " feeds";
                }
            }
            catch (Exception error)
            {
                ShowMessage("World News", "Could not load the feeds:\n" + error.Message);
            }
            finally
            {
                GUIWaitCursor.Hide();
            }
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

            if (items.Count > 0)
            {
                newsList.SelectedListItemIndex = 0;
                selectedIndex = 0;
                DisplayItem(0);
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
            GUIPropertyManager.SetProperty("#WorldNews.NewsTitle", item.Title);
            GUIPropertyManager.SetProperty("#WorldNews.NewsText", item.Description);
            GUIPropertyManager.SetProperty("#WorldNews.NewsFrom", item.FeedName);
            string dateText = item.Published == DateTime.MinValue ? string.Empty : item.Published.ToString("dd.MM.yyyy");
            string timeText = item.Published == DateTime.MinValue ? string.Empty : item.Published.ToString("HH:mm");
            GUIPropertyManager.SetProperty("#WorldNews.NewsDate", dateText);
            GUIPropertyManager.SetProperty("#WorldNews.NewsTime", timeText);
            GUIPropertyManager.SetProperty("#WorldNews.NewsDescription", item.Description);
            GUIPropertyManager.SetProperty("#WorldNews.NewsImage", item.ImageUrl);
            GUIPropertyManager.SetProperty("#WorldNews.NewsLink", item.Link);
            GUIPropertyManager.SetProperty("#WorldNews.NewsItemText", item.Title);
            GUIPropertyManager.SetProperty("#WorldNews.NewsItemDate", dateText);
            GUIPropertyManager.SetProperty("#WorldNews.NewsItemTime", timeText);
            GUIPropertyManager.SetProperty("#WorldNews.NewsItemImage", item.ImageUrl);
            string ago = string.Empty;
            if (item.Published != DateTime.MinValue)
            {
                TimeSpan age = DateTime.Now - item.Published;
                if (age.TotalMinutes < 60) ago = (int)age.TotalMinutes + " min";
                else if (age.TotalHours < 24) ago = (int)age.TotalHours + " h";
                else ago = (int)age.TotalDays + " d";
            }
            GUIPropertyManager.SetProperty("#WorldNews.NewsItemAgo", ago);
            GUIPropertyManager.SetProperty("#WorldNews.Count", items.Count.ToString());
            titleLabel.Label = item.Title;
            StringBuilder text = new StringBuilder();
            text.AppendLine(item.Description);
            if (!string.IsNullOrEmpty(item.Link))
            {
                text.AppendLine();
                text.AppendLine("Source: " + item.Link);
            }
            text.AppendLine();
            text.AppendLine("REC: reload feeds   MENU: settings   INFO: images on/off");
            detailText.Label = text.ToString();

            if (newsImage != null)
            {
                if (settings.ShowImages && !string.IsNullOrEmpty(item.ImageUrl))
                {
                    try
                    {
                        newsImage.SetFileName(loader.DownloadImage(item.ImageUrl));
                        newsImage.Visible = true;
                    }
                    catch
                    {
                        newsImage.Visible = false;
                    }
                }
                else
                {
                    newsImage.Visible = false;
                }
            }
        }

        public override void OnAction(MediaPortal.GUI.Library.Action action)
        {
            base.OnAction(action);

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_PREVIOUS_MENU)
            {
                GUIWindowManager.ShowPreviousWindow();
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_RECORD)
            {
                LoadNews();
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_INFO)
            {
                settings.ShowImages = !settings.ShowImages;
                settings.Save();
                DisplayItem(selectedIndex);
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_CONTEXT_MENU ||
                action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_ACTIONMENU)
            {
                if (ShowSetup())
                {
                    settings = WorldNewsSettings.Load();
                    LoadNews();
                }
            }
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
            return "RSS, RDF and Atom news reader with OPML import.";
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
