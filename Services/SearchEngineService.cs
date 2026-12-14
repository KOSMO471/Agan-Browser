using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace AganBrowser.Services
{
    public class SearchEngine
    {
        public string Name { get; set; } = "";
        public string UrlTemplate { get; set; } = "";
        public string Description { get; set; } = "";
    }

    public class SearchEngineSettings
    {
        public string ActiveEngine { get; set; } = "DuckDuckGo";
    }

    public static class SearchEngineService
    {
        private static readonly string _settingsPath;
        private static SearchEngineSettings _settings = new();

        public static IReadOnlyList<SearchEngine> Engines { get; } = new List<SearchEngine>
        {
            new SearchEngine
            {
                Name = "DuckDuckGo",
                UrlTemplate = "https://html.duckduckgo.com/html/?q={q}",
                Description = "Gizlilik odaklı, izleme yapmayan arama motoru"
            },
            new SearchEngine
            {
                Name = "Google",
                UrlTemplate = "https://www.google.com/search?q={q}",
                Description = "Dünyanın en yaygın arama motoru"
            },
            new SearchEngine
            {
                Name = "Mojeek",
                UrlTemplate = "https://www.mojeek.com/search?q={q}",
                Description = "Bağımsız, kendi dizinini kullanan arama motoru"
            }
        };

        public static string ActiveEngineName => _settings.ActiveEngine;

        public static SearchEngine ActiveEngine =>
            Engines.FirstOrDefault(e => e.Name.Equals(_settings.ActiveEngine, StringComparison.OrdinalIgnoreCase))
            ?? Engines[0];

        static SearchEngineService()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AganBrowser");
            Directory.CreateDirectory(dir);
            _settingsPath = Path.Combine(dir, "search_engine.json");
            Load();
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(_settingsPath)) return;
                var s = JsonSerializer.Deserialize<SearchEngineSettings>(File.ReadAllText(_settingsPath));
                if (s != null) _settings = s;
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                File.WriteAllText(_settingsPath, JsonSerializer.Serialize(_settings, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }

        public static void SetActiveEngine(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            if (!Engines.Any(e => e.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) return;
            _settings.ActiveEngine = Engines.First(e => e.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Name;
            Save();
        }

        public static string BuildSearchUrl(string query)
        {
            if (string.IsNullOrEmpty(query)) return "";
            return ActiveEngine.UrlTemplate.Replace("{q}", Uri.EscapeDataString(query));
        }
    }
}