using System;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace ReviewAssistant.Settings
{
    public class ExtensionSettings
    {
        public string Organization { get; set; }
        public string Project { get; set; }
        public string Repository { get; set; }
        public string PAT { get; set; }

        private static string GetSettingsPath()
        {
            var app = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ReviewAssistant");
            Directory.CreateDirectory(app);
            return Path.Combine(app, "settings.json");
        }

        public static Task<ExtensionSettings> LoadAsync()
        {
            var path = GetSettingsPath();
            if (!File.Exists(path)) return Task.FromResult<ExtensionSettings>(null);
            var text = File.ReadAllText(path); // “¯ŠúAPI ‚É•ÏX
            var settings = JsonConvert.DeserializeObject<ExtensionSettings>(text);
            return Task.FromResult(settings);
        }

        public Task SaveAsync()
        {
            var path = GetSettingsPath();
            var text = JsonConvert.SerializeObject(this, Formatting.Indented);
            File.WriteAllText(path, text); // “¯ŠúAPI ‚É•ÏX
            return Task.CompletedTask;
        }
    }
}