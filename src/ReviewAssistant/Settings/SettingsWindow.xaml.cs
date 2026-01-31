using System.Windows;

namespace ReviewAssistant.Settings
{
    public partial class SettingsWindow : Window
    {
        public ExtensionSettings CurrentSettings { get; private set; }

        public SettingsWindow()
        {
            InitializeComponent();
            Loaded += SettingsWindow_Loaded;
        }

        private async void SettingsWindow_Loaded(object sender, RoutedEventArgs e)
        {
            var s = await ExtensionSettings.LoadAsync();
            if (s != null)
            {
                OrgBox.Text = s.Organization ?? "";
                ProjectBox.Text = s.Project ?? "";
                RepoBox.Text = s.Repository ?? "";
                PatBox.Password = s.PAT ?? "";
            }
        }

        private async void Ok_Click(object sender, RoutedEventArgs e)
        {
            CurrentSettings = new ExtensionSettings
            {
                Organization = OrgBox.Text.Trim(),
                Project = ProjectBox.Text.Trim(),
                Repository = RepoBox.Text.Trim(),
                PAT = PatBox.Password
            };
            await CurrentSettings.SaveAsync();
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}