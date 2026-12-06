using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Xml.Linq;

namespace WorldNews
{
    internal sealed class WorldNewsSetupForm : Form
    {
        private readonly WorldNewsSettings settings;
        private readonly TextBox feedBox;
        private readonly NumericUpDown maxItemsBox;
        private readonly NumericUpDown refreshBox;
        private readonly CheckBox imagesBox;
        private readonly CheckBox mergeBox;
        private readonly ComboBox viewBox;

        internal WorldNewsSetupForm(WorldNewsSettings settings)
        {
            this.settings = settings;
            Text = "World News Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(700, 520);

            Label feedsLabel = new Label();
            feedsLabel.Text = "Feeds (one per line, Name|URL or URL):";
            feedsLabel.SetBounds(16, 12, 660, 22);
            Controls.Add(feedsLabel);

            feedBox = new TextBox();
            feedBox.Multiline = true;
            feedBox.ScrollBars = ScrollBars.Vertical;
            feedBox.SetBounds(16, 38, 660, 300);
            List<string> lines = new List<string>();
            foreach (NewsFeed feed in settings.Feeds)
            {
                lines.Add(feed.Name + "|" + feed.Url);
            }
            feedBox.Text = string.Join("\r\n", lines.ToArray());
            Controls.Add(feedBox);

            Button import = new Button();
            import.Text = "Import OPML...";
            import.SetBounds(16, 350, 150, 28);
            import.Click += delegate
            {
                using (OpenFileDialog dialog = new OpenFileDialog())
                {
                    dialog.Filter = "OPML files (*.opml;*.xml)|*.opml;*.xml|All files (*.*)|*.*";
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        ImportOpml(dialog.FileName);
                    }
                }
            };
            Controls.Add(import);

            Button export = new Button();
            export.Text = "Export OPML...";
            export.SetBounds(176, 350, 150, 28);
            export.Click += delegate { ExportOpml(); };
            Controls.Add(export);

            Label maxLabel = new Label();
            maxLabel.Text = "Maximum headlines:";
            maxLabel.SetBounds(340, 354, 130, 22);
            Controls.Add(maxLabel);

            maxItemsBox = new NumericUpDown();
            maxItemsBox.Minimum = 5;
            maxItemsBox.Maximum = 200;
            maxItemsBox.Value = Math.Max(5, Math.Min(200, settings.MaxItems));
            maxItemsBox.SetBounds(470, 352, 60, 24);
            Controls.Add(maxItemsBox);

            imagesBox = new CheckBox();
            imagesBox.Text = "Show feed images";
            imagesBox.Checked = settings.ShowImages;
            imagesBox.SetBounds(16, 390, 200, 24);
            Controls.Add(imagesBox);

            mergeBox = new CheckBox();
            mergeBox.Text = "Merge feeds";
            mergeBox.Checked = settings.MergeNews;
            mergeBox.SetBounds(230, 390, 200, 24);
            Controls.Add(mergeBox);

            Label refreshLabel = new Label();
            refreshLabel.Text = "Refresh (seconds, 0 = off):";
            refreshLabel.SetBounds(430, 390, 180, 22);
            Controls.Add(refreshLabel);

            refreshBox = new NumericUpDown();
            refreshBox.Minimum = 0;
            refreshBox.Maximum = 3600;
            refreshBox.Value = Math.Max(0, Math.Min(3600, settings.RefreshSeconds));
            refreshBox.SetBounds(610, 388, 60, 24);
            Controls.Add(refreshBox);

            Label viewLabel = new Label();
            viewLabel.Text = "View:";
            viewLabel.SetBounds(16, 426, 50, 22);
            Controls.Add(viewLabel);

            viewBox = new ComboBox();
            viewBox.DropDownStyle = ComboBoxStyle.DropDownList;
            viewBox.SetBounds(70, 423, 160, 24);
            viewBox.Items.Add("List");
            viewBox.Items.Add("Compact");
            viewBox.Items.Add("Images");
            viewBox.SelectedItem = settings.ViewMode;
            if (viewBox.SelectedIndex < 0)
            {
                viewBox.SelectedIndex = 0;
            }
            Controls.Add(viewBox);

            Button ok = new Button();
            ok.Text = "OK";
            ok.SetBounds(490, 460, 90, 28);
            ok.Click += delegate
            {
                List<NewsFeed> feeds = ParseFeeds(feedBox.Text);
                if (feeds.Count == 0)
                {
                    MessageBox.Show(this, "Please enter at least one feed URL.", "World News",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                settings.Feeds = feeds;
                settings.MaxItems = (int)maxItemsBox.Value;
                settings.ShowImages = imagesBox.Checked;
                settings.MergeNews = mergeBox.Checked;
                settings.RefreshSeconds = (int)refreshBox.Value;
                settings.ViewMode = viewBox.SelectedItem == null ? "List" : viewBox.SelectedItem.ToString();
                if (settings.ActiveFeedIndex >= settings.Feeds.Count)
                {
                    settings.ActiveFeedIndex = -1;
                }
                settings.Save();
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.SetBounds(590, 460, 90, 28);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
        }

        private static List<NewsFeed> ParseFeeds(string text)
        {
            List<NewsFeed> feeds = new List<NewsFeed>();
            foreach (string raw in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = raw.Trim();
                if (line.Length == 0)
                {
                    continue;
                }
                string[] parts = line.Split(new[] { '|' }, 2);
                if (parts.Length == 2)
                {
                    string name = parts[0].Trim();
                    string url = parts[1].Trim();
                    if (name.Length > 0 && url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                    {
                        feeds.Add(new NewsFeed(name, url));
                    }
                }
                else if (line.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    feeds.Add(new NewsFeed(new Uri(line).Host, line));
                }
            }
            return feeds;
        }

        private void ImportOpml(string file)
        {
            try
            {
                XDocument document = XDocument.Load(file);
                List<string> lines = new List<string>(feedBox.Lines);
                foreach (XElement outline in document.Descendants("outline"))
                {
                    XAttribute url = outline.Attribute("xmlUrl");
                    if (url == null || string.IsNullOrEmpty(url.Value))
                    {
                        continue;
                    }
                    string name = (string)outline.Attribute("title");
                    if (string.IsNullOrEmpty(name))
                    {
                        name = (string)outline.Attribute("text");
                    }
                    if (string.IsNullOrEmpty(name))
                    {
                        name = new Uri(url.Value).Host;
                    }
                    lines.Add(name + "|" + url.Value);
                }
                feedBox.Text = string.Join("\r\n", lines.ToArray());
            }
            catch (Exception error)
            {
                MessageBox.Show(this, "Could not import OPML:\n" + error.Message, "World News",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportOpml()
        {
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Filter = "OPML files (*.opml)|*.opml|All files (*.*)|*.*";
                dialog.FileName = "WorldNews.opml";
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                try
                {
                    XElement body = new XElement("body");
                    foreach (NewsFeed feed in ParseFeeds(feedBox.Text))
                    {
                        body.Add(new XElement("outline",
                            new XAttribute("text", feed.Name),
                            new XAttribute("title", feed.Name),
                            new XAttribute("type", "rss"),
                            new XAttribute("xmlUrl", feed.Url)));
                    }
                    XDocument document = new XDocument(
                        new XElement("opml", new XAttribute("version", "2.0"),
                            new XElement("head", new XElement("title", "World News")),
                            body));
                    document.Save(dialog.FileName);
                }
                catch (Exception error)
                {
                    MessageBox.Show(this, "Could not export OPML:\n" + error.Message, "World News",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
