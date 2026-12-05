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
        private readonly CheckBox imagesBox;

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
            feedBox.SetBounds(16, 38, 660, 320);
            List<string> lines = new List<string>();
            foreach (NewsFeed feed in settings.Feeds)
            {
                lines.Add(feed.Name + "|" + feed.Url);
            }
            feedBox.Text = string.Join("\r\n", lines.ToArray());
            Controls.Add(feedBox);

            Button import = new Button();
            import.Text = "Import OPML...";
            import.SetBounds(16, 370, 150, 28);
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

            Label maxLabel = new Label();
            maxLabel.Text = "Maximum headlines:";
            maxLabel.SetBounds(190, 374, 130, 22);
            Controls.Add(maxLabel);

            maxItemsBox = new NumericUpDown();
            maxItemsBox.Minimum = 5;
            maxItemsBox.Maximum = 200;
            maxItemsBox.Value = Math.Max(5, Math.Min(200, settings.MaxItems));
            maxItemsBox.SetBounds(320, 372, 70, 24);
            Controls.Add(maxItemsBox);

            imagesBox = new CheckBox();
            imagesBox.Text = "Show feed images";
            imagesBox.Checked = settings.ShowImages;
            imagesBox.SetBounds(420, 372, 250, 24);
            Controls.Add(imagesBox);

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
    }
}
