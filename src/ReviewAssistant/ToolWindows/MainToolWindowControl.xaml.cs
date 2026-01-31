using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ReviewAssistant.Models;
using ReviewAssistant.Services;
using System.Windows.Threading;
using EnvDTE;
using EnvDTE80;
using System.IO;

namespace ReviewAssistant.ToolWindows
{
    public partial class MainToolWindowControl : UserControl
    {
        private readonly ObservableCollection<ReviewItem> _items = new ObservableCollection<ReviewItem>();
        private readonly AzureDevOpsClient _adoClient = new AzureDevOpsClient();
        private readonly DTE2 _dte;

        public MainToolWindowControl()
        {
            InitializeComponent();
            ItemsGrid.ItemsSource = _items;

            // Get DTE2 from service
            _dte = (DTE2)System.Runtime.InteropServices.Marshal.GetActiveObject("VisualStudio.DTE.17.0");
        }

        private async void ImportButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string tsv = Clipboard.GetText();
                await Dispatcher.InvokeAsync(() => ImportFromTsv(tsv));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Import failed: {ex.Message}");
            }
        }

        private void ImportFromTsv(string tsv)
        {
            _items.Clear();
            if (string.IsNullOrWhiteSpace(tsv)) return;
            using (StringReader sr = new StringReader(tsv))
            {
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    var parts = line.Split('\t');
                    if (parts.Length < 3) continue;
                    var filePath = parts[0].Trim();
                    if (!int.TryParse(parts[1], out int row)) continue;
                    var finding = parts[2].Trim();
                    var item = new ReviewItem
                    {
                        FilePath = filePath,
                        Line = row,
                        CopilotFinding = finding,
                        Adopt = false,
                        MyComment = string.Empty,
                        Side = Side.None
                    };
                    _items.Add(item);
                }
            }
            // Attempt to auto-resolve Side for items that match PR iteration changes (best-effort)
            Task.Run(async () =>
            {
                if (!string.IsNullOrWhiteSpace(PrNumberTextBox.Text) && int.TryParse(PrNumberTextBox.Text, out int prId))
                {
                    await TryAutoDetectSidesAsync(prId);
                }
            });
        }

        private async Task TryAutoDetectSidesAsync(int prId)
        {
            foreach (var item in _items)
            {
                var side = await _adoClient.DetectSideForFileAsync(item.FilePath, prId);
                item.Side = side;
            }
        }

        private void ItemsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (ItemsGrid.SelectedItem is ReviewItem sel)
            {
                OpenFileAndJump(sel.FilePath, sel.Line);
            }
        }

        private void OpenFileAndJump(string repositoryRelativePath, int line)
        {
            try
            {
                // Try to resolve full path from solution items: naive approach - search solution folder for the relative path
                var solutionFullName = _dte.Solution.FullName;
                var solutionDir = Path.GetDirectoryName(solutionFullName);
                var candidatePath = Path.Combine(solutionDir ?? string.Empty, repositoryRelativePath.TrimStart('/', '\\'));
                if (!File.Exists(candidatePath))
                {
                    // try to search solution items
                    MessageBox.Show($"ファイルが見つかりません: {candidatePath}");
                    return;
                }
                // EnvDTE.Window を明示
                EnvDTE.Window window = _dte.ItemOperations.OpenFile(candidatePath);
                var doc = _dte.ActiveDocument;
                TextSelection sel = (TextSelection)doc.Selection;
                sel.GotoLine(line, true);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"ファイルを開けませんでした: {ex.Message}");
            }
        }

        private async void OpenSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Settings.SettingsWindow();
            // System.Windows.Window を明示してあいまいさを解消
            dlg.Owner = System.Windows.Window.GetWindow(this);
            if (dlg.ShowDialog() == true)
            {
                await _adoClient.LoadSettingsAsync(dlg.CurrentSettings);
            }
        }

        private async void PostButton_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(PrNumberTextBox.Text, out int prId))
            {
                MessageBox.Show("PR番号を正しく入力してください。");
                return;
            }

            var settings = await AzureDevOpsClient.LoadSettingsAsync();
            if (settings == null)
            {
                MessageBox.Show("Settings を設定してください。");
                return;
            }
            await _adoClient.LoadSettingsAsync(settings);

            var toPost = _items.Where(i => i.Adopt).ToList();
            if (!toPost.Any())
            {
                MessageBox.Show("Adopt=true の項目がありません。");
                return;
            }

            foreach (var item in toPost)
            {
                try
                {
                    var ok = await _adoClient.PostReviewThreadAsync(settings.Project, settings.Repository, prId, item);
                    if (!ok)
                    {
                        MessageBox.Show($"Failed to post thread for {item.FilePath} L{item.Line}");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error posting {item.FilePath}: {ex.Message}");
                }
            }

            MessageBox.Show("投稿処理が完了しました。");
        }
    }
}