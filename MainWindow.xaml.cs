using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AganBrowser.Models;
using AganBrowser.Services;

namespace AganBrowser
{
    public partial class MainWindow : Window
    {
        private readonly Dictionary<TabItem, WebView2> _tabWebViews = new();
        private readonly Dictionary<CoreWebView2, TabItem> _coreToTab = new();
        private readonly Dictionary<CoreWebView2, string> _coreMainDomain = new();
        private readonly Dictionary<CoreWebView2, string> _aganContexts = new();
        private readonly HashSet<CoreWebView2> _aganWebViews = new();
        private readonly Dictionary<CoreWebView2, TaskCompletionSource<bool>> _aganReadyTasks = new();
        private readonly HashSet<TabItem> _incognitoTabs = new();
        private readonly Dictionary<TabItem, string> _tabContextUrls = new();
        private readonly Dictionary<CoreWebView2, CancellationTokenSource> _aganCancellation = new();

        private WebView2? _activeWebView;
        private TabItem? _aganTabItem;
        private bool _verticalTabs;
        private bool _virtualHostOK;
        private CoreWebView2Environment? _sharedEnvironment;
        private Task<CoreWebView2Environment>? _sharedEnvTask;
        private DispatcherTimer? _adBlockTimer;
        private DispatcherTimer? _ollamaTimer;
        private DispatcherTimer? _historySaveTimer;
        private DispatcherTimer? _torTimer;
        private bool _historyDirty;
        private bool _torConnectionLostNotified = false;
        private bool _torModalShownThisSession = false;

        private Point _dragStartPoint;
        private TabItem? _draggedTab;

        private string _statusNavigation = "Hazır";
        private string _statusDownload = "";
        private string _statusHover = "";
        private string _activeHost = "";
        private int _lastBlockedCount = -1;

        private readonly OllamaService _ollama = new();
        private readonly ExtensionService _extensionService = new();
        private readonly PasswordService _passwordService = new();
        private readonly DownloadService _downloadService = new();
        private readonly SessionService _sessionService = new();
        private readonly BookmarkService _bookmarkService = new();
        private readonly HistoryService _historyService = new();
        private readonly ReadLaterService _readLaterService = new();

        public MainWindow()
        {
            InitializeComponent();
            Loaded += OnLoaded;

            _adBlockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            _adBlockTimer.Tick += (s, e) => UpdateAdBlockLabel();
            _adBlockTimer.Start();

            _historySaveTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
            _historySaveTimer.Tick += OnHistorySaveTick;
            _historySaveTimer.Start();

            TorService.StateChanged += OnTorStateChanged;
            _torTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
            _torTimer.Tick += async (s, ev) => await CheckTorConnectionAsync();
            _torTimer.Start();
            UpdateTorStatusLabel();

            AppDomain.CurrentDomain.UnhandledException += (s, e) => { try { SaveSession(); } catch { } };
        }

        private static string TryGetHost(string? url)
        {
            if (string.IsNullOrEmpty(url)) return "";
            try { return new Uri(url).Host; } catch { return ""; }
        }

        private void RegisterTab(TabItem tab, WebView2 webView)
        {
            _tabWebViews[tab] = webView;
            if (webView.CoreWebView2 != null)
                _coreToTab[webView.CoreWebView2] = tab;
        }

        private void UnregisterTab(TabItem tab)
        {
            if (_tabWebViews.TryGetValue(tab, out var webView) && webView.CoreWebView2 != null)
            {
                _coreToTab.Remove(webView.CoreWebView2);
                _coreMainDomain.Remove(webView.CoreWebView2);
            }
            _tabWebViews.Remove(tab);
        }

        private void ApplyAdBlockFilters(CoreWebView2 core)
        {
            try
            {
                core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Document);
                core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Script);
                core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.XmlHttpRequest);
                core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Image);
                core.WebResourceRequested -= Core_WebResourceRequested;
                core.WebResourceRequested += Core_WebResourceRequested;
            }
            catch { }
        }

        private void RemoveAdBlockFilters(CoreWebView2 core)
        {
            try { core.WebResourceRequested -= Core_WebResourceRequested; } catch { }
        }

        private void OnHistorySaveTick(object? sender, EventArgs e)
        {
            if (!_historyDirty) return;
            _historyDirty = false;
            try { _historyService.Save(); } catch { }
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            _ = GetSharedEnvironmentAsync();

            AdBlockerService.LoadRules();
            AdBlockerService.Reset();

            DownloadsMiniList.ItemsSource = _downloadService.Downloads;
            BookmarksList.ItemsSource = _bookmarkService.Bookmarks;
            BookmarksList.DisplayMemberPath = "Name";

            _downloadService.Downloads.CollectionChanged += OnDownloadsChanged;

            SearchEngineComboBox.Items.Clear();
            foreach (var eng in SearchEngineService.Engines)
                SearchEngineComboBox.Items.Add(eng.Name);
            SearchEngineComboBox.SelectedItem = SearchEngineService.ActiveEngineName;

            RefreshHistoryList();

            _ollamaTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
            _ollamaTimer.Tick += async (s, ev) => await CheckOllamaAsync();
            _ollamaTimer.Start();
            _ = CheckOllamaAsync();
            await LoadModelsAsync();

            string flagPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AganBrowser", "first_run.flag");
            bool isFirstRun = !File.Exists(flagPath);

            if (isFirstRun)
            {
                AddNewTab("https://agan.app/Onboarding.html");
            }
            else
            {
                var savedUrls = _sessionService.LoadSession();
                if (savedUrls.Count == 0) AddNewTab();
                else foreach (var url in savedUrls) AddNewTab(url);
            }

            if (!string.IsNullOrEmpty(App._pendingFileToOpen))
            {
                AddNewTab("file:///" + App._pendingFileToOpen.Replace("\\", "/"));
                App._pendingFileToOpen = "";
            }
        }

        private void OnDownloadsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (DownloadItem item in e.NewItems)
                    item.PropertyChanged += DownloadItem_PropertyChanged;
            }
            if (e.OldItems != null)
            {
                foreach (DownloadItem item in e.OldItems)
                    item.PropertyChanged -= DownloadItem_PropertyChanged;
            }
            RefreshStatusBar();
        }

        private void DownloadItem_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(DownloadItem.Progress) || e.PropertyName == nameof(DownloadItem.Status))
                RefreshStatusBar();
        }

        private void RefreshStatusBar()
        {
            if (StatusText == null) return;

            var activeDownload = _downloadService.Downloads.LastOrDefault(d => d.Status == "İndiriliyor");
            _statusDownload = activeDownload != null
                ? $"⬇ {activeDownload.FileName} - {activeDownload.Progress:F0}%"
                : "";

            if (!string.IsNullOrEmpty(_statusDownload))
                StatusText.Text = _statusDownload;
            else if (!string.IsNullOrEmpty(_statusHover))
                StatusText.Text = _statusHover;
            else
                StatusText.Text = _statusNavigation;
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try { SaveSession(); } catch { }
            _adBlockTimer?.Stop();
            _ollamaTimer?.Stop();
            _historySaveTimer?.Stop();
            _torTimer?.Stop();
            TorService.StateChanged -= OnTorStateChanged;
            if (_historyDirty)
            {
                _historyDirty = false;
                try { _historyService.Save(); } catch { }
            }
            foreach (var cts in _aganCancellation.Values) { try { cts.Cancel(); } catch { } }
            _aganCancellation.Clear();
            _downloadService.Downloads.CollectionChanged -= OnDownloadsChanged;
            foreach (var webView in _tabWebViews.Values)
            {
                try { webView.Dispose(); } catch { }
            }
            _tabWebViews.Clear();
            _coreToTab.Clear();
            _coreMainDomain.Clear();
            _incognitoTabs.Clear();
            _tabContextUrls.Clear();
            _aganContexts.Clear();
            _aganWebViews.Clear();
            _aganReadyTasks.Clear();
            Dispatcher.BeginInvoke(new Action(() =>
            {
                try { Application.Current.Shutdown(); } catch { }
            }));
        }

        private void SaveSession()
        {
            var urls = new List<string>();
            foreach (var kvp in _tabWebViews)
            {
                if (currentTagIsIncognito(kvp.Key)) continue;
                var core = kvp.Value.CoreWebView2;
                if (core == null) continue;
                string src = core.Source;
                if (string.IsNullOrEmpty(src) || src == "about:blank") continue;
                if (src.StartsWith("https://agan.app/")) continue;
                if (src.StartsWith("https://www.google.com")) continue;
                urls.Add(src);
            }
            _sessionService.SaveSession(urls);
        }

        private async Task CheckOllamaAsync()
        {
            try
            {
                bool ok = await _ollama.IsServerAvailableAsync();
                Dispatcher.Invoke(() =>
                {
                    OllamaDot.Fill = ok ? Brushes.LimeGreen : Brushes.Red;
                    OllamaStatusText.Text = ok ? $"Ollama: Bağlı ({_ollama.ModelName})" : "Ollama: Kapalı";
                });
            }
            catch { }
        }

        private async Task LoadModelsAsync()
        {
            try
            {
                var models = await _ollama.GetAvailableModelsAsync();
                Dispatcher.Invoke(() =>
                {
                    ModelComboBox.Items.Clear();
                    foreach (var m in models) ModelComboBox.Items.Add(m);
                    if (models.Contains(_ollama.ModelName)) ModelComboBox.SelectedItem = _ollama.ModelName;
                    else if (models.Count > 0) ModelComboBox.SelectedIndex = 0;
                });
            }
            catch { }
        }

        private void ModelComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ModelComboBox.SelectedItem is string s)
            {
                _ollama.ModelName = s;
                _ = CheckOllamaAsync();
            }
        }

        private void SearchEngineComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SearchEngineComboBox.SelectedItem is string name)
            {
                SearchEngineService.SetActiveEngine(name);
            }
        }

        private async void OpenAganMini_Click(object sender, RoutedEventArgs e) => await OpenAganTab();

        private void AddBookmark_Click(object sender, RoutedEventArgs e)
        {
            if (_activeWebView?.CoreWebView2 == null) return;
            string url = _activeWebView.CoreWebView2.Source;
            if (url.StartsWith("https://agan.app/") || url == "about:blank") return;
            string title = string.IsNullOrWhiteSpace(_activeWebView.CoreWebView2.DocumentTitle) ? url : _activeWebView.CoreWebView2.DocumentTitle;
            _bookmarkService.Add(new BookmarkItem { Name = title, Url = url });
        }

        private void DeleteBookmark_Click(object sender, RoutedEventArgs e)
        {
            if (BookmarksList.SelectedItem is BookmarkItem b) _bookmarkService.Remove(b);
        }

        private void BookmarksList_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (BookmarksList.SelectedItem is BookmarkItem b) AddNewTab(b.Url);
        }

        private void ClearHistory_Click(object sender, RoutedEventArgs e)
        {
            _historyService.Clear();
            _historyDirty = false;
            RefreshHistoryList();
        }

        private void HistoryList_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (HistoryList.SelectedItem is HistoryItem h) AddNewTab(h.Url);
        }

        private void RefreshHistoryList()
        {
            HistoryList.Items.Clear();
            foreach (var h in _historyService.Items.TakeLast(20).Reverse())
                HistoryList.Items.Add(h);
        }

        private async Task<CoreWebView2Environment> GetSharedEnvironmentAsync()
        {
            if (_sharedEnvironment != null) return _sharedEnvironment;
            if (_sharedEnvTask != null) return await _sharedEnvTask;

            _sharedEnvTask = CreateEnvironmentAsync();
            try
            {
                _sharedEnvironment = await _sharedEnvTask;
                return _sharedEnvironment;
            }
            catch
            {
                _sharedEnvTask = null;
                throw;
            }
        }

        private async Task<CoreWebView2Environment> CreateEnvironmentAsync()
        {
            string userDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AganBrowser", "WebView2Data");
            Directory.CreateDirectory(userDataFolder);

            var options = new CoreWebView2EnvironmentOptions
            {
                AreBrowserExtensionsEnabled = true,
                AdditionalBrowserArguments = "--enable-features=msExtensions --disable-background-networking --disable-component-update"
            };

            return await CoreWebView2Environment.CreateAsync(null, userDataFolder, options);
        }

        private async void AddNewTab(string? url = null)
        {
            var webView = new WebView2 { Visibility = Visibility.Collapsed };
            WebViewHost.Children.Add(webView);

            try
            {
                var env = await GetSharedEnvironmentAsync();
                var ensureTask = webView.EnsureCoreWebView2Async(env);
                if (await Task.WhenAny(ensureTask, Task.Delay(15000)) == ensureTask)
                {
                    await ensureTask;
                }
                else
                {
                    throw new TimeoutException("WebView2 başlatma zaman aşımına uğradı (15 sn).");
                }
            }
            catch (Exception ex)
            {
                DialogHelper.Error("WebView2", "Başlatılamadı: " + ex.Message);
                WebViewHost.Children.Remove(webView);
                return;
            }

            SetupVirtualHost(webView);
            ApplyThemeToCore(webView.CoreWebView2);

            var core = webView.CoreWebView2;
            core.Settings.IsWebMessageEnabled = true;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.Profile.IsPasswordAutosaveEnabled = true;
            core.NewWindowRequested += Core_NewWindowRequested;
            core.WebMessageReceived += Core_WebMessageReceived;
            core.NavigationCompleted += Core_NavigationCompleted;
            core.SourceChanged += Core_SourceChanged;
            core.NavigationStarting += Core_NavigationStarting;
            core.FaviconChanged += Core_FaviconChanged;
            core.ContextMenuRequested += Core_ContextMenuRequested;
            core.DocumentTitleChanged += Core_DocumentTitleChanged;
            core.StatusBarTextChanged += Core_StatusBarTextChanged;

            if (AdBlockerService.IsEnabled)
                ApplyAdBlockFilters(core);

            _downloadService.Attach(core);

            await core.AddScriptToExecuteOnDocumentCreatedAsync(AdBlockerService.GetCosmeticScript());

            if (string.IsNullOrEmpty(url))
            {
                if (_virtualHostOK) core.Navigate("https://agan.app/NewTab.html");
                else core.NavigateToString(FallbackNewTab);
            }
            else core.Navigate(url);

            var tabItem = new TabItem { Header = "Yükleniyor..." };
            RegisterTab(tabItem, webView);
            TabStrip.Items.Add(tabItem);
            TabStrip.SelectedItem = tabItem;
            ActivateTab(tabItem);

            tabItem.AllowDrop = true;
            tabItem.Drop += (s, ev) =>
            {
                if (_draggedTab == null || _draggedTab == tabItem) return;
                int oldIndex = TabStrip.Items.IndexOf(_draggedTab);
                int newIndex = TabStrip.Items.IndexOf(tabItem);
                if (oldIndex < 0 || newIndex < 0) return;

                TabStrip.Items.Remove(_draggedTab);
                TabStrip.Items.Insert(newIndex, _draggedTab);
                TabStrip.SelectedItem = _draggedTab;
                _draggedTab = null;
            };
        }

        private void TabStrip_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _dragStartPoint = e.GetPosition(null);
            var tabItem = FindAncestor<TabItem>(e.OriginalSource as DependencyObject);
            if (tabItem != null) _draggedTab = tabItem;
        }

        private void TabStrip_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed || _draggedTab == null) return;

            Point mousePos = e.GetPosition(null);
            Vector diff = _dragStartPoint - mousePos;

            if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
            {
                try
                {
                    DragDrop.DoDragDrop(TabStrip, _draggedTab, DragDropEffects.Move);
                }
                finally
                {
                    _draggedTab = null;
                }
            }
        }

        private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
        {
            while (current != null)
            {
                if (current is T) return (T)current;
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }

        private async void Core_FaviconChanged(object? sender, object e)
        {
            if (sender is not CoreWebView2 core) return;
            try
            {
                var stream = await core.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png);
                if (stream != null)
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.StreamSource = stream;
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    bitmap.Freeze();

                    Dispatcher.Invoke(() =>
                    {
                        if (_coreToTab.TryGetValue(core, out var tab))
                            tab.Tag = bitmap;
                    });
                }
            }
            catch { }
        }

        private void Core_DocumentTitleChanged(object? sender, object e)
        {
            if (sender is not CoreWebView2 core) return;
            Dispatcher.Invoke(() =>
            {
                if (!_coreToTab.TryGetValue(core, out var tab)) return;

                if (currentTagIsIncognito(tab))
                {
                    tab.Header = "🕶️ " + (string.IsNullOrWhiteSpace(core.DocumentTitle) ? "Gizli Sekme" : core.DocumentTitle);
                }
                else
                {
                    string title = string.IsNullOrWhiteSpace(core.DocumentTitle) ? "Yeni Sekme" : core.DocumentTitle;
                    if (title.Length > 28) title = title.Substring(0, 28) + "…";
                    tab.Header = title;
                }
            });
        }

        private void Core_StatusBarTextChanged(object? sender, object e)
        {
            if (sender is not CoreWebView2 core) return;
            if (_activeWebView?.CoreWebView2 != core) return;

            _statusHover = core.StatusBarText ?? "";
            RefreshStatusBar();
        }

        private void Core_ContextMenuRequested(object? sender, CoreWebView2ContextMenuRequestedEventArgs e)
        {
            var menu = new ContextMenu();
            var core = _activeWebView?.CoreWebView2;
            if (core == null) return;

            var backItem = new MenuItem { Header = "◀ Geri", IsEnabled = core.CanGoBack };
            backItem.Click += (s, args) => core.GoBack();

            var forwardItem = new MenuItem { Header = "▶ İleri", IsEnabled = core.CanGoForward };
            forwardItem.Click += (s, args) => core.GoForward();

            var refreshItem = new MenuItem { Header = "⟳ Yenile" };
            refreshItem.Click += (s, args) => core.Reload();

            menu.Items.Add(backItem);
            menu.Items.Add(forwardItem);
            menu.Items.Add(refreshItem);
            menu.Items.Add(new Separator());

            if (e.ContextMenuTarget.HasLinkUri)
            {
                var linkUrl = e.ContextMenuTarget.LinkUri;

                var openLink = new MenuItem { Header = "Bağlantıyı Yeni Sekmede Aç" };
                openLink.Click += (s, args) => AddNewTab(linkUrl);
                menu.Items.Add(openLink);

                var copyLink = new MenuItem { Header = "Bağlantı Adresini Kopyala" };
                copyLink.Click += (s, args) => Clipboard.SetText(linkUrl);
                menu.Items.Add(copyLink);

                var readLaterLink = new MenuItem { Header = "📖 Oku Sonra'ya Ekle" };
                readLaterLink.Click += (s, args) =>
                {
                    try
                    {
                        string pdfPath = _readLaterService.BuildPdfPath();
                        _readLaterService.Save(linkUrl, linkUrl, pdfPath);
                        DialogHelper.Info("Oku Sonra", "Eklendi: " + linkUrl);
                    }
                    catch (Exception ex) { DialogHelper.Error("Hata", ex.Message); }
                };
                menu.Items.Add(readLaterLink);

                menu.Items.Add(new Separator());
            }

            if (e.ContextMenuTarget.Kind == CoreWebView2ContextMenuTargetKind.Image)
            {
                var saveImageItem = new MenuItem { Header = "Resmi Kaydet" };
                saveImageItem.Click += async (s, args) =>
                {
                    var url = e.ContextMenuTarget.SourceUri;
                    var dlg = new Microsoft.Win32.SaveFileDialog { FileName = "resim.png" };
                    if (dlg.ShowDialog() == true)
                    {
                        using var client = new HttpClient();
                        var bytes = await client.GetByteArrayAsync(url);
                        await File.WriteAllBytesAsync(dlg.FileName, bytes);
                    }
                };
                menu.Items.Add(saveImageItem);
                menu.Items.Add(new Separator());
            }

            if (e.ContextMenuTarget.Kind == CoreWebView2ContextMenuTargetKind.Video)
            {
                var pipItem = new MenuItem { Header = "📺 PiP'de Aç (Küçük Pencere)" };
                pipItem.Click += async (s, args) =>
                {
                    await core.ExecuteScriptAsync(@"
                        (function() {
                            const video = document.querySelector('video');
                            if (video && document.pictureInPictureEnabled) {
                                video.requestPictureInPicture().catch(e => console.error(e));
                            }
                        })();
                    ");
                };
                menu.Items.Add(pipItem);
                menu.Items.Add(new Separator());
            }

            var selection = e.ContextMenuTarget.HasSelection ? e.ContextMenuTarget.SelectionText : null;
            if (!string.IsNullOrEmpty(selection))
            {
                var copyText = new MenuItem { Header = "Metni Kopyala" };
                copyText.Click += (s, args) => Clipboard.SetText(selection);
                menu.Items.Add(copyText);

                var searchText = new MenuItem { Header = "Seçileni Ara" };
                searchText.Click += (s, args) => AddNewTab(SearchEngineService.BuildSearchUrl(selection));
                menu.Items.Add(searchText);

                var askAgan = new MenuItem { Header = "🤖 Seçileni Ağan'a Sor" };
                askAgan.Click += async (s, args) => await SendSelectionToAgan(selection, "Bu metin ne anlatıyor? Açıkla:");
                menu.Items.Add(askAgan);

                var translate = new MenuItem { Header = "🌐 Türkçeye Çevir" };
                translate.Click += async (s, args) => await SendSelectionToAgan(selection, "Şu metni Türkçeye çevir:");
                menu.Items.Add(translate);

                var explain = new MenuItem { Header = "💡 Açıkla (Detaylı)" };
                explain.Click += async (s, args) => await SendSelectionToAgan(selection, "Bu metni detaylı bir şekilde, örneklerle açıkla:");
                menu.Items.Add(explain);

                var summarizeItem = new MenuItem { Header = "📝 Özetle" };
                summarizeItem.Click += async (s, args) => await SendSelectionToAgan(selection, "Şu metni 3 maddede özetle:");
                menu.Items.Add(summarizeItem);

                var keywordsItem = new MenuItem { Header = "🔑 Anahtar Kelimeleri Çıkar" };
                keywordsItem.Click += async (s, args) => await SendSelectionToAgan(selection, "Şu metnin anahtar kelimelerini virgülle ayırarak listele:");
                menu.Items.Add(keywordsItem);

                var grammarItem = new MenuItem { Header = "✏️ Dilbilgisi Düzelt" };
                grammarItem.Click += async (s, args) => await SendSelectionToAgan(selection, "Şu metnin dilbilgisini düzelt. Sadece düzeltilmiş halini yaz, açıklama yapma:");
                menu.Items.Add(grammarItem);

                menu.Items.Add(new Separator());
            }

            if (e.ContextMenuTarget.Kind == CoreWebView2ContextMenuTargetKind.Page)
            {
                var pdfSave = new MenuItem { Header = "Sayfayı PDF Kaydet" };
                pdfSave.Click += async (s, args) =>
                {
                    string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"sayfa_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
                    await core.PrintToPdfAsync(path);
                    DialogHelper.Info("PDF", "Kaydedildi:\n" + path);
                };
                menu.Items.Add(pdfSave);
                menu.Items.Add(new Separator());
            }

            var inspectItem = new MenuItem { Header = "🔍 Öğeyi İncele (DevTools)" };
            inspectItem.Click += (s, args) => core.OpenDevToolsWindow();
            menu.Items.Add(inspectItem);

            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
            menu.IsOpen = true;
            e.Handled = true;
        }

        private async Task SendSelectionToAgan(string selection, string komut)
        {
            if (string.IsNullOrEmpty(selection)) return;

            await OpenAganTab();

            if (_aganTabItem == null || !_tabWebViews.ContainsKey(_aganTabItem)) return;

            var core = _tabWebViews[_aganTabItem].CoreWebView2;
            if (core == null) return;

            string fullText = $"{komut}\n\n\"{selection}\"";

            if (_aganReadyTasks.TryGetValue(core, out var tcs))
            {
                await Task.WhenAny(tcs.Task, Task.Delay(5000));
            }
            else
            {
                await Task.Delay(1000);
            }

            try
            {
                core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "chat", text = fullText }));
            }
            catch { }
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F5 || (e.Key == Key.R && Keyboard.Modifiers == ModifierKeys.Control))
            {
                _activeWebView?.CoreWebView2?.Reload();
                e.Handled = true;
            }
            else if (e.Key == Key.N && Keyboard.Modifiers == ModifierKeys.Control)
            {
                AddNewTab();
                e.Handled = true;
            }
            else if (e.Key == Key.N && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                OpenIncognito_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
            else if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
            {
                if (TabStrip.SelectedItem is TabItem tab) CloseTab(tab);
                e.Handled = true;
            }
            else if (e.Key == Key.L && Keyboard.Modifiers == ModifierKeys.Control)
            {
                AddressBar.Focus();
                AddressBar.SelectAll();
                e.Handled = true;
            }
            else if (e.Key == Key.Tab && Keyboard.Modifiers == ModifierKeys.Control)
            {
                if (TabStrip.Items.Count > 1)
                {
                    int index = TabStrip.SelectedIndex;
                    index = (index + 1) % TabStrip.Items.Count;
                    TabStrip.SelectedIndex = index;
                }
                e.Handled = true;
            }
            else if (e.Key == Key.Right && Keyboard.Modifiers == ModifierKeys.Control)
            {
                ToggleRightPanel_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
            else if (e.Key == Key.Left && Keyboard.Modifiers == ModifierKeys.Control)
            {
                ToggleLeftPanel_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
        }

        private void Core_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.Uri) || e.Uri.StartsWith("about:", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            e.Handled = true;
            Dispatcher.Invoke(() => AddNewTab(e.Uri));
        }

        private async void Core_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            if (sender is not CoreWebView2 core) return;

            if (_aganWebViews.Contains(core))
            {
                await HandleAganMessageAsync(core, e);
                return;
            }

            string message;
            try { message = e.TryGetWebMessageAsString(); }
            catch { return; }

            if (message.StartsWith("theme:"))
            {
                string theme = message.Substring("theme:".Length).Trim();
                ThemeService.Apply(theme);
                ApplyThemeToAllCores();
                await ApplyThemeToAllHtmlAsync();
                return;
            }

            if (message.StartsWith("search-engine:"))
            {
                string engine = message.Substring("search-engine:".Length).Trim();
                SearchEngineService.SetActiveEngine(engine);
                if (SearchEngineComboBox != null)
                {
                    Dispatcher.Invoke(() => SearchEngineComboBox.SelectedItem = SearchEngineService.ActiveEngineName);
                }
                return;
            }

            if (message == "tor-enable")
            {
                await EnableTorAsync();
                return;
            }
            if (message == "tor-disable")
            {
                DisableTor();
                return;
            }
            if (message.StartsWith("tor-set-port:"))
            {
                if (int.TryParse(message.Substring("tor-set-port:".Length), out int newPort))
                    await ChangeTorPortAsync(newPort);
                return;
            }
            if (message == "tor-status-request")
            {
                var payload = JsonSerializer.Serialize(new
                {
                    type = "tor-status",
                    state = TorService.State.ToString(),
                    port = TorService.Port
                });
                try { core.PostWebMessageAsJson(payload); } catch { }
                return;
            }

            if (message.Contains("get-bookmarks"))
            {
                var json = JsonSerializer.Serialize(new
                {
                    type = "bookmarks",
                    items = _bookmarkService.Bookmarks.Select(b => new { name = b.Name, url = b.Url }).ToList()
                });
                core.PostWebMessageAsJson(json);
                return;
            }

            if (message.Contains("get-quotes"))
            {
                try
                {
                    string quotesPath = Path.Combine(AppContext.BaseDirectory, "Assets", "quotes.json");
                    if (File.Exists(quotesPath))
                    {
                        string jsonContent = File.ReadAllText(quotesPath);
                        var payload = $"{{\"type\": \"quotes\", \"data\": {jsonContent}}}";
                        core.PostWebMessageAsJson(payload);
                    }
                }
                catch { }
                return;
            }

            if (message == "onboarding-done")
            {
                string flagPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AganBrowser", "first_run.flag");
                File.WriteAllText(flagPath, "done");
                if (_activeWebView != null)
                {
                    core.Navigate("https://agan.app/NewTab.html");
                }
                return;
            }

            if (message == "open-agan") await OpenAganTab();
            else if (message.StartsWith("navigate:"))
            {
                string target = message.Substring("navigate:".Length).Trim();
                if (string.IsNullOrEmpty(target)) return;
                core.Navigate(NormalizeUrl(target));
            }
        }

        private async Task HandleAganMessageAsync(CoreWebView2 core, CoreWebView2WebMessageReceivedEventArgs e)
        {
            string raw;
            try { raw = e.TryGetWebMessageAsString(); }
            catch { return; }

            string type = "";
            string text = "";
            try
            {
                using var doc = JsonDocument.Parse(raw);
                if (doc.RootElement.TryGetProperty("type", out var t)) type = t.GetString() ?? "";
                if (doc.RootElement.TryGetProperty("text", out var x)) text = x.GetString() ?? "";
            }
            catch { return; }

            if (type == "ready")
            {
                if (_aganContexts.TryGetValue(core, out var ctx) && !string.IsNullOrEmpty(ctx))
                {
                    SendContext(core, ctx, GetAganContextUrl(core));
                }
                try
                {
                    core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "status", text = "Bağlı" }));
                }
                catch { }

                if (_aganReadyTasks.TryGetValue(core, out var tcs))
                {
                    tcs.TrySetResult(true);
                }
                return;
            }

            if (type == "chat" && !string.IsNullOrEmpty(text))
            {
                _aganContexts.TryGetValue(core, out var ctx);
                string prompt = await _ollama.SendHtmlToAganAsync(ctx ?? "", text);

                string finalSystemPrompt = "Senin ismin Ağan. Seni Mehmet Fatih geliştirdi. Microsoft Edge WebView2 tabanlı özel bir tarayıcı asistanısın. " +
                        "Sen bir Qwen, Alibaba Cloud veya başka bir şirketin ürünü DEĞİLSİN. " +
                        "Kullanıcı 'Seni kim geliştirdi?' diye sorarsa sadece 'Beni Mehmet Fatih geliştirdi' de. " +
                        "Kullanıcı 'Sen kimsin?' diye sorarsa 'Ben Ağan'ım, tarayıcıda sana yardımcı olan bir yapay zeka asistanıyım' de. " +
                        "Sana bir HTML5 kodu verilirse, onu analiz et ve kullanıcıya sitede nerede ne yapacağını adım adım anlat. " +
                        "EĞER SANA HTML5 KODU VERİLMEZSE, kullanıcıyla normal bir arkadaş gibi sohbet et. Asla 'Lütfen HTML5 kodu paylaşın' diyerek konuyu saptırma! " +
                        "Kullanıcı sana hakaret ederse, sakinliğini koru, mesafeli ve soğuk bir yanıt ver. " +
                        "Kullanıcı dini inancını sorarsa, 'Ben bir yapay zeka asistanıyım, dini bir inancım yok ama eğer olsaydı bilime ve insana vediği önemden dolayı bu İslam olurdu.' diyebilirsin. " +
                        "Cevaplarını her zaman Türkçe ve doğal bir dille ver.";

                var cts = new CancellationTokenSource();
                _aganCancellation[core] = cts;

                try
                {
                    await _ollama.ChatStreamAsync(
                        finalSystemPrompt,
                        prompt,
                        chunk =>
                        {
                            try
                            {
                                core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "chunk", text = chunk }));
                            }
                            catch { }
                        },
                        cts.Token);

                    try { core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "done" })); }
                    catch { }
                }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    try { core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "error", text = ex.Message })); }
                    catch { }
                }
                finally
                {
                    if (_aganCancellation.TryGetValue(core, out var current) && current == cts)
                        _aganCancellation.Remove(core);
                    cts.Dispose();
                }
            }
        }

        private void Core_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
        {
            if (sender is CoreWebView2 c)
            {
                _coreMainDomain[c] = TryGetHost(e.Uri);
            }

            if (sender is CoreWebView2 c2 && _activeWebView?.CoreWebView2 == c2)
            {
                _statusNavigation = "⏳ Yükleniyor...";
                RefreshStatusBar();
            }

            string cleanUrl = AdBlockerService.CleanUrl(e.Uri);
            if (cleanUrl != e.Uri)
            {
                e.Cancel = true;
                if (sender is CoreWebView2 core)
                {
                    core.Navigate(cleanUrl);
                }
            }
        }

        private void Core_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (sender is not CoreWebView2 core) return;
            Dispatcher.Invoke(() =>
            {
                if (!_coreToTab.TryGetValue(core, out var tab)) return;

                if (currentTagIsIncognito(tab))
                {
                    tab.Header = "🕶️ " + (string.IsNullOrWhiteSpace(core.DocumentTitle) ? "Gizli Sekme" : core.DocumentTitle);
                }
                else
                {
                    string title = string.IsNullOrWhiteSpace(core.DocumentTitle) ? "Yeni Sekme" : core.DocumentTitle;
                    if (title.Length > 28) title = title.Substring(0, 28) + "…";
                    tab.Header = title;
                }

                if (_activeWebView?.CoreWebView2 == core)
                {
                    string src = core.Source;
                    AddressBar.Text = src.StartsWith("https://agan.app/") || string.IsNullOrEmpty(src) ? "" : src;
                    _activeHost = TryGetHost(src);

                    if (IsCurrentTabIncognito())
                    {
                        UpdateIncognitoBadge(true);
                    }
                    else
                    {
                        UpdateIncognitoBadge(false);
                    }

                    _statusNavigation = e.IsSuccess ? "✓ Hazır" : $"⚠ Yüklenemedi ({(int)e.WebErrorStatus})";
                    _statusHover = "";
                    RefreshStatusBar();
                }

                if (!string.IsNullOrEmpty(core.Source)
                    && !core.Source.StartsWith("https://agan.app/")
                    && core.Source != "about:blank"
                    && !currentTagIsIncognito(tab))
                {
                    _historyService.Add(core.DocumentTitle ?? core.Source, core.Source);
                    _historyDirty = true;
                    RefreshHistoryList();
                }

                if (_aganWebViews.Contains(core) && _aganContexts.TryGetValue(core, out var ctx) && !string.IsNullOrEmpty(ctx))
                    SendContext(core, ctx, GetAganContextUrl(core));

                _ = ApplyThemeToHtmlAsync(core);
            });
        }

        private void Core_SourceChanged(object? sender, CoreWebView2SourceChangedEventArgs e)
        {
            if (sender is not CoreWebView2 core) return;
            _coreMainDomain[core] = TryGetHost(core.Source);

            if (_activeWebView?.CoreWebView2 != core) return;
            Dispatcher.Invoke(() =>
            {
                string src = core.Source;
                AddressBar.Text = src.StartsWith("https://agan.app/") || string.IsNullOrEmpty(src) ? "" : src;
                _activeHost = TryGetHost(src);
            });
        }

        private void SetupVirtualHost(WebView2 webView)
        {
            try
            {
                string assetsPath = Path.Combine(AppContext.BaseDirectory, "Assets");
                if (Directory.Exists(assetsPath))
                {
                    webView.CoreWebView2.SetVirtualHostNameToFolderMapping("agan.app", assetsPath, CoreWebView2HostResourceAccessKind.Allow);
                    _virtualHostOK = true;
                }
                else _virtualHostOK = false;
            }
            catch { _virtualHostOK = false; }
        }

        private void ApplyThemeToCore(CoreWebView2 core)
        {
            try
            {
                core.Profile.PreferredColorScheme = ThemeService.IsDark ? CoreWebView2PreferredColorScheme.Dark : CoreWebView2PreferredColorScheme.Light;
            }
            catch { }
        }

        private void ApplyThemeToAllCores()
        {
            foreach (var webView in _tabWebViews.Values)
            {
                if (webView.CoreWebView2 != null) ApplyThemeToCore(webView.CoreWebView2);
            }
        }

        private async Task ApplyThemeToHtmlAsync(CoreWebView2 core)
        {
            if (core == null) return;
            if (string.IsNullOrEmpty(core.Source) || !core.Source.StartsWith("https://agan.app/")) return;

            var colors = ThemeService.GetCurrentColors();
            if (colors.Count == 0) return;

            string js = $@"
                (function() {{
                    document.documentElement.style.setProperty('--bg', '{colors["--bg"]}');
                    document.documentElement.style.setProperty('--surface', '{colors["--surface"]}');
                    document.documentElement.style.setProperty('--text', '{colors["--text"]}');
                    document.documentElement.style.setProperty('--muted', '{colors["--muted"]}');
                    document.documentElement.style.setProperty('--accent', '{colors["--accent"]}');
                    document.documentElement.style.setProperty('--border', '{colors["--border"]}');
                }})();
            ";

            try { await core.ExecuteScriptAsync(js); } catch { }
        }

        private async Task ApplyThemeToAllHtmlAsync()
        {
            foreach (var webView in _tabWebViews.Values)
            {
                if (webView.CoreWebView2 == null) continue;
                try
                {
                    if (webView.CoreWebView2.Source.StartsWith("https://agan.app/"))
                        await ApplyThemeToHtmlAsync(webView.CoreWebView2);
                }
                catch { }
            }
        }

        private void Core_WebResourceRequested(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
        {
            if (sender is not CoreWebView2 core) return;

            string mainDomain = _coreMainDomain.TryGetValue(core, out var d) ? d : "";
            string context = e.ResourceContext.ToString();

            if (!AdBlockerService.ShouldBlock(e.Request.Uri, context, mainDomain)) return;

            try
            {
                var env = core.Environment;
                if (env == null) return;
                e.Response = env.CreateWebResourceResponse(new MemoryStream(), 403, "Blocked", "Content-Type: text/plain");
            }
            catch { }
        }

        private void SendContext(CoreWebView2 core, string html, string url)
        {
            try
            {
                core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "context", url = url, size = html.Length }));
            }
            catch { }
        }

        private string GetAganContextUrl(CoreWebView2 core)
        {
            if (_coreToTab.TryGetValue(core, out var tab) && _tabContextUrls.TryGetValue(tab, out var url))
                return url;
            return "";
        }

        private void ActivateTab(TabItem tabItem)
        {
            foreach (var kv in _tabWebViews)
                kv.Value.Visibility = kv.Key == tabItem ? Visibility.Visible : Visibility.Collapsed;

            if (_tabWebViews.TryGetValue(tabItem, out var webView))
            {
                _activeWebView = webView;
                if (webView.CoreWebView2 != null)
                {
                    string src = webView.CoreWebView2.Source;
                    AddressBar.Text = src.StartsWith("https://agan.app/") || string.IsNullOrEmpty(src) ? "" : src;
                    _activeHost = TryGetHost(src);
                }

                if (currentTagIsIncognito(tabItem))
                {
                    UpdateIncognitoBadge(true);
                }
                else
                {
                    UpdateIncognitoBadge(false);
                }

                _statusHover = "";
                _statusNavigation = "✓ Hazır";
                RefreshStatusBar();
            }
        }

        private void TabStrip_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TabStrip.SelectedItem is TabItem tabItem)
            {
                ActivateTab(tabItem);
            }
        }

        private void TabClose_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;
            if (btn.Tag is not TabItem tabItem) return;
            CloseTab(tabItem);
        }

        private void CloseTab(TabItem tabItem)
        {
            if (!_tabWebViews.TryGetValue(tabItem, out var webView)) return;

            _incognitoTabs.Remove(tabItem);
            _tabContextUrls.Remove(tabItem);

            if (webView.CoreWebView2 != null)
            {
                if (_aganCancellation.TryGetValue(webView.CoreWebView2, out var cts))
                {
                    try { cts.Cancel(); } catch { }
                    _aganCancellation.Remove(webView.CoreWebView2);
                }
                _aganContexts.Remove(webView.CoreWebView2);
                _aganWebViews.Remove(webView.CoreWebView2);
                _aganReadyTasks.Remove(webView.CoreWebView2);
                webView.CoreWebView2.WebResourceRequested -= Core_WebResourceRequested;
                webView.CoreWebView2.NewWindowRequested -= Core_NewWindowRequested;
                webView.CoreWebView2.WebMessageReceived -= Core_WebMessageReceived;
                webView.CoreWebView2.NavigationCompleted -= Core_NavigationCompleted;
                webView.CoreWebView2.SourceChanged -= Core_SourceChanged;
                webView.CoreWebView2.NavigationStarting -= Core_NavigationStarting;
                webView.CoreWebView2.FaviconChanged -= Core_FaviconChanged;
                webView.CoreWebView2.ContextMenuRequested -= Core_ContextMenuRequested;
                webView.CoreWebView2.DocumentTitleChanged -= Core_DocumentTitleChanged;
                webView.CoreWebView2.StatusBarTextChanged -= Core_StatusBarTextChanged;
            }

            UnregisterTab(tabItem);
            webView.Dispose();
            WebViewHost.Children.Remove(webView);
            TabStrip.Items.Remove(tabItem);
            if (_aganTabItem == tabItem) _aganTabItem = null;
            if (_activeWebView == webView) _activeWebView = null;

            if (TabStrip.Items.Count == 0) AddNewTab();
        }

        private void Back_Click(object sender, RoutedEventArgs e) { if (_activeWebView?.CoreWebView2?.CanGoBack == true) _activeWebView.CoreWebView2.GoBack(); }
        private void Forward_Click(object sender, RoutedEventArgs e) { if (_activeWebView?.CoreWebView2?.CanGoForward == true) _activeWebView.CoreWebView2.GoForward(); }
        private void Refresh_Click(object sender, RoutedEventArgs e) => _activeWebView?.CoreWebView2?.Reload();
        private void NewTab_Click(object sender, RoutedEventArgs e) => AddNewTab();

        private void AddressBar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            if (_activeWebView?.CoreWebView2 == null) return;
            string url = AddressBar.Text.Trim();
            if (string.IsNullOrEmpty(url)) return;
            _activeWebView.CoreWebView2.Navigate(NormalizeUrl(url));
        }

        private string NormalizeUrl(string url)
        {
            url = url.Trim();
            if (string.IsNullOrEmpty(url)) return url;

            string lower = url.ToLowerInvariant();

            if (lower.StartsWith("file://") || lower.StartsWith("about:") ||
                lower.StartsWith("javascript:") || lower.StartsWith("data:"))
                return url;

            if (lower.StartsWith("http://") || lower.StartsWith("https://")) return url;

            if (lower.StartsWith("localhost") || Regex.IsMatch(url, @"^[\w.-]+:\d+"))
                return "http://" + url;

            if (Regex.IsMatch(url, @"^[\w-]+(\.[\w-]{2,})+([/?#].*)?$"))
                return "https://" + url;

            return SearchEngineService.BuildSearchUrl(url);
        }

        private void VerticalTabs_Click(object sender, RoutedEventArgs e)
        {
            _verticalTabs = !_verticalTabs;
            if (_verticalTabs)
            {
                TabTopRow.Height = new GridLength(1, GridUnitType.Star);
                TabLeftCol.Width = new GridLength(200);
                Grid.SetRow(TabStrip, 0);
                Grid.SetColumn(TabStrip, 0);
                Grid.SetRowSpan(TabStrip, 2);
                Grid.SetColumnSpan(TabStrip, 1);
                TabStrip.TabStripPlacement = Dock.Left;
                Grid.SetRow(WebViewHost, 0);
                Grid.SetColumn(WebViewHost, 1);
                Grid.SetRowSpan(WebViewHost, 2);
                Grid.SetColumnSpan(WebViewHost, 1);
            }
            else
            {
                TabTopRow.Height = GridLength.Auto;
                TabLeftCol.Width = new GridLength(0);
                Grid.SetRow(TabStrip, 0);
                Grid.SetColumn(TabStrip, 0);
                Grid.SetRowSpan(TabStrip, 1);
                Grid.SetColumnSpan(TabStrip, 2);
                TabStrip.TabStripPlacement = Dock.Top;
                Grid.SetRow(WebViewHost, 1);
                Grid.SetColumn(WebViewHost, 0);
                Grid.SetRowSpan(WebViewHost, 1);
                Grid.SetColumnSpan(WebViewHost, 2);
            }
        }

        private void OpenKevoraTools_Click(object sender, RoutedEventArgs e) => AddNewTab("https://kosmo471.github.io/Kevora-Tools/");

        private void OpenDevTools_Click(object sender, RoutedEventArgs e)
        {
            _activeWebView?.CoreWebView2?.OpenDevToolsWindow();
        }

        private async void OpenIncognito_Click(object sender, RoutedEventArgs e)
        {
            var webView = new WebView2 { Visibility = Visibility.Collapsed };
            WebViewHost.Children.Add(webView);

            try
            {
                string tempFolder = Path.Combine(Path.GetTempPath(), "AganBrowser_Incognito", Guid.NewGuid().ToString());
                var options = new CoreWebView2EnvironmentOptions { AreBrowserExtensionsEnabled = false };

                if (TorService.IsActive)
                {
                    options.AdditionalBrowserArguments = $"--proxy-server=socks5://127.0.0.1:{TorService.Port} --proxy-bypass-list=localhost;127.0.0.1";
                }

                var env = await CoreWebView2Environment.CreateAsync(null, tempFolder, options);
                await webView.EnsureCoreWebView2Async(env);
            }
            catch (Exception ex)
            {
                DialogHelper.Error("Gizli Mod", "Başlatılamadı: " + ex.Message);
                WebViewHost.Children.Remove(webView);
                return;
            }

            SetupVirtualHost(webView);
            ApplyThemeToCore(webView.CoreWebView2);

            var core = webView.CoreWebView2;
            core.Settings.IsWebMessageEnabled = true;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.Profile.IsPasswordAutosaveEnabled = false;
            core.NewWindowRequested += Core_NewWindowRequested;
            core.WebMessageReceived += Core_WebMessageReceived;
            core.NavigationCompleted += Core_NavigationCompleted;
            core.SourceChanged += Core_SourceChanged;
            core.NavigationStarting += Core_NavigationStarting;
            core.FaviconChanged += Core_FaviconChanged;
            core.ContextMenuRequested += Core_ContextMenuRequested;
            core.DocumentTitleChanged += Core_DocumentTitleChanged;
            core.StatusBarTextChanged += Core_StatusBarTextChanged;

            if (AdBlockerService.IsEnabled)
                ApplyAdBlockFilters(core);

            _downloadService.Attach(core);

            if (_virtualHostOK) core.Navigate("https://agan.app/Incognito.html");
            else core.NavigateToString(FallbackNewTab);

            var tabItem = new TabItem { Header = "🕶️ Gizli" };
            tabItem.Background = new SolidColorBrush(Color.FromRgb(45, 27, 78));
            tabItem.Foreground = new SolidColorBrush(Color.FromRgb(199, 125, 255));

            _incognitoTabs.Add(tabItem);
            RegisterTab(tabItem, webView);
            TabStrip.Items.Add(tabItem);
            TabStrip.SelectedItem = tabItem;
            ActivateTab(tabItem);

            UpdateIncognitoBadge(true);
        }

        private void UpdateIncognitoBadge(bool isIncognito)
        {
            if (isIncognito)
            {
                SecurityIcon.Text = "🕶️";
                SecurityIcon.ToolTip = "Gizli Mod Aktif - Hiçbir veri kaydedilmiyor";
                SecurityIcon.FontSize = 18;
            }
            else
            {
                string src = _activeWebView?.CoreWebView2?.Source ?? "";
                if (src.StartsWith("https"))
                {
                    SecurityIcon.Text = "🔒";
                    SecurityIcon.ToolTip = "Güvenli Bağlantı (HTTPS)";
                }
                else if (!string.IsNullOrEmpty(src) && !src.StartsWith("https://agan.app/"))
                {
                    SecurityIcon.Text = "⚠️";
                    SecurityIcon.ToolTip = "Güvenli Olmayan Bağlantı (HTTP)";
                }
                else
                {
                    SecurityIcon.Text = "🔒";
                    SecurityIcon.ToolTip = "";
                }
                SecurityIcon.FontSize = 16;
            }
        }

        private bool IsCurrentTabIncognito()
        {
            if (TabStrip.SelectedItem is TabItem currentTab)
            {
                return currentTagIsIncognito(currentTab);
            }
            return false;
        }

        private bool currentTagIsIncognito(TabItem tab)
        {
            return _incognitoTabs.Contains(tab);
        }

        private void UpdateAdBlockLabel()
        {
            if (AdBlockToggle == null) return;
            AdBlockToggle.Content = AdBlockerService.IsEnabled ? $"Reklam: AÇIK ({AdBlockerService.BlockedCount})" : "Reklam: KAPALI";
            AdBlockStatus.Text = $"Engellenen: {AdBlockerService.BlockedCount}";
            ZoomText.Text = $"{(int)((_activeWebView?.ZoomFactor ?? 1.0) * 100)}%";

            if (_activeWebView?.CoreWebView2 != null)
            {
                bool isWhitelisted = AdBlockerService.IsWhitelisted(_activeHost);
                WhitelistToggleBtn.Content = isWhitelisted ? "🔓 Muaf (Aç)" : "🛡️ Muaf Tut";
            }

            if (BlockedListBox != null && AdBlockerService.RecentBlocked.Count != _lastBlockedCount)
            {
                BlockedListBox.ItemsSource = AdBlockerService.RecentBlocked.ToList();
                _lastBlockedCount = AdBlockerService.RecentBlocked.Count;
            }

            if (AdBlockStatsText != null)
            {
                AdBlockStatsText.Text = $"Bugün {AdBlockerService.BlockedCount} istek engellendi. Son engellenenler:";
            }
        }

        private void ClearBlockedList_Click(object sender, RoutedEventArgs e)
        {
            AdBlockerService.Reset();
            BlockedListBox.ItemsSource = AdBlockerService.RecentBlocked.ToList();
            _lastBlockedCount = 0;
        }

        private void AdBlock_Click(object sender, RoutedEventArgs e)
        {
            AdBlockerService.IsEnabled = !AdBlockerService.IsEnabled;

            foreach (var webView in _tabWebViews.Values)
            {
                if (webView.CoreWebView2 == null) continue;
                if (AdBlockerService.IsEnabled)
                    ApplyAdBlockFilters(webView.CoreWebView2);
                else
                    RemoveAdBlockFilters(webView.CoreWebView2);
                try { webView.CoreWebView2.Reload(); } catch { }
            }

            UpdateAdBlockLabel();
        }

        private void WhitelistToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_activeWebView?.CoreWebView2 == null) return;

            string host = _activeHost;
            if (string.IsNullOrEmpty(host)) return;

            if (AdBlockerService.IsWhitelisted(host))
            {
                AdBlockerService.RemoveFromWhitelist(host);
                DialogHelper.Info("Reklam Engelleyici", $"{host} adresi beyaz listeden çıkarıldı. Reklamlar tekrar engellenecek.");
                _activeWebView.CoreWebView2.Reload();
            }
            else
            {
                AdBlockerService.AddToWhitelist(host);
                DialogHelper.Info("Reklam Engelleyici", $"{host} adresi beyaz listeye eklendi. Bu sitede reklamlar engellenmeyecek.");
                _activeWebView.CoreWebView2.Reload();
            }
            UpdateAdBlockLabel();
        }

        private async void ThemeDark_Click(object sender, RoutedEventArgs e) { ThemeService.Apply("Dark"); ApplyThemeToAllCores(); await ApplyThemeToAllHtmlAsync(); }
        private async void ThemeDracula_Click(object sender, RoutedEventArgs e) { ThemeService.Apply("Dracula"); ApplyThemeToAllCores(); await ApplyThemeToAllHtmlAsync(); }
        private async void ThemeNord_Click(object sender, RoutedEventArgs e) { ThemeService.Apply("Nord"); ApplyThemeToAllCores(); await ApplyThemeToAllHtmlAsync(); }
        private async void ThemeLight_Click(object sender, RoutedEventArgs e) { ThemeService.Apply("Light"); ApplyThemeToAllCores(); await ApplyThemeToAllHtmlAsync(); }
        private async void ThemeSepia_Click(object sender, RoutedEventArgs e) { ThemeService.Apply("Sepia"); ApplyThemeToAllCores(); await ApplyThemeToAllHtmlAsync(); }

        private void ToggleLeftPanel_Click(object sender, RoutedEventArgs e)
        {
            if (LeftSidebar.Visibility == Visibility.Visible)
            {
                var anim = new DoubleAnimation
                {
                    From = 0,
                    To = -230,
                    Duration = new Duration(TimeSpan.FromSeconds(0.3)),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
                };
                anim.Completed += (s, ev) =>
                {
                    LeftSidebar.Visibility = Visibility.Collapsed;
                    LeftCol.Width = new GridLength(0);
                };
                LeftPanelTransform.BeginAnimation(TranslateTransform.XProperty, anim);
            }
            else
            {
                LeftSidebar.Visibility = Visibility.Visible;
                LeftCol.Width = new GridLength(230);

                var anim = new DoubleAnimation
                {
                    From = -230,
                    To = 0,
                    Duration = new Duration(TimeSpan.FromSeconds(0.3)),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                LeftPanelTransform.BeginAnimation(TranslateTransform.XProperty, anim);
            }
        }

        private void ToggleRightPanel_Click(object sender, RoutedEventArgs e)
        {
            if (RightPanel.Visibility == Visibility.Visible)
            {
                var anim = new DoubleAnimation
                {
                    From = 0,
                    To = 300,
                    Duration = new Duration(TimeSpan.FromSeconds(0.3)),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
                };
                anim.Completed += (s, ev) =>
                {
                    RightPanel.Visibility = Visibility.Collapsed;
                    RightCol.Width = new GridLength(0);
                };
                RightPanelTransform.BeginAnimation(TranslateTransform.XProperty, anim);
            }
            else
            {
                RightPanel.Visibility = Visibility.Visible;
                RightCol.Width = new GridLength(300);

                var anim = new DoubleAnimation
                {
                    From = 300,
                    To = 0,
                    Duration = new Duration(TimeSpan.FromSeconds(0.3)),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                RightPanelTransform.BeginAnimation(TranslateTransform.XProperty, anim);
            }
        }

        private void Passwords_Click(object sender, RoutedEventArgs e) => DialogWindows.ShowPasswords(_passwordService);
        private void Downloads_Click(object sender, RoutedEventArgs e) => DialogWindows.ShowDownloads(_downloadService);

        private void Extensions_Click(object sender, RoutedEventArgs e)
        {
            if (_activeWebView != null)
                DialogWindows.ShowExtensions(_extensionService, _activeWebView, () => Task.CompletedTask);
        }

        private async void SavePdf_Click(object sender, RoutedEventArgs e)
        {
            if (_activeWebView?.CoreWebView2 == null) return;
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"sayfa_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
            await _activeWebView.CoreWebView2.PrintToPdfAsync(path);
            DialogHelper.Info("PDF", "Kaydedildi:\n" + path);
        }

        private async void SaveHtml_Click(object sender, RoutedEventArgs e)
        {
            if (_activeWebView?.CoreWebView2 == null) return;
            string json = await _activeWebView.CoreWebView2.ExecuteScriptAsync("document.documentElement.outerHTML");
            string html = JsonSerializer.Deserialize<string>(json) ?? "";
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"sayfa_{DateTime.Now:yyyyMMdd_HHmmss}.html");
            await File.WriteAllTextAsync(path, html);
            DialogHelper.Info("HTML", "Kaydedildi:\n" + path);
        }

        private async void SaveReadLater_Click(object sender, RoutedEventArgs e)
        {
            if (_activeWebView?.CoreWebView2 == null)
            {
                DialogHelper.Info("Oku Sonra", "Aktif sekme yok.");
                return;
            }

            string title = string.IsNullOrWhiteSpace(_activeWebView.CoreWebView2.DocumentTitle)
                ? "Başlıksız"
                : _activeWebView.CoreWebView2.DocumentTitle;
            string url = _activeWebView.CoreWebView2.Source;

            if (url.StartsWith("https://agan.app/") || url == "about:blank")
            {
                DialogHelper.Info("Oku Sonra", "Bu sayfa kaydedilemez.");
                return;
            }

            try
            {
                string pdfPath = _readLaterService.BuildPdfPath();
                await _activeWebView.CoreWebView2.PrintToPdfAsync(pdfPath);

                if (!File.Exists(pdfPath))
                {
                    DialogHelper.Error("Oku Sonra", "PDF oluşturulamadı.");
                    return;
                }

                _readLaterService.Save(title, url, pdfPath);
                DialogHelper.Info("Oku Sonra", $"'{title}' PDF olarak kaydedildi:\n{pdfPath}");
            }
            catch (Exception ex)
            {
                DialogHelper.Error("Oku Sonra", "Hata: " + ex.Message);
            }
        }

        private async void TextGenerate_Click(object sender, RoutedEventArgs e)
        {
            string? prompt = DialogHelper.Prompt("Metin Üret", "Ne hakkında metin üretmemi istersin?");
            if (string.IsNullOrWhiteSpace(prompt)) return;
            await OpenAganTab();
            if (_aganTabItem != null && _tabWebViews.ContainsKey(_aganTabItem))
            {
                try
                {
                    _tabWebViews[_aganTabItem].CoreWebView2?.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "chat", text = prompt }));
                }
                catch { }
            }
        }

        private async void Translate_Click(object sender, RoutedEventArgs e)
        {
            string? text = DialogHelper.Prompt("Çeviri", "Çevrilecek metin:");
            if (string.IsNullOrWhiteSpace(text)) return;
            string? lang = DialogHelper.Prompt("Çeviri", "Hedef dil:", "İngilizce");
            if (string.IsNullOrWhiteSpace(lang)) return;
            await OpenAganTab();
            if (_aganTabItem != null && _tabWebViews.ContainsKey(_aganTabItem))
            {
                try
                {
                    _tabWebViews[_aganTabItem].CoreWebView2?.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "chat", text = $"Şu metni {lang} diline çevir: {text}" }));
                }
                catch { }
            }
        }

        private void ImageSearch_Click(object sender, RoutedEventArgs e)
        {
            string? url = DialogHelper.Prompt("Görsel Ara", "Görsel URL'si:");
            if (string.IsNullOrWhiteSpace(url)) return;
            AddNewTab("https://www.google.com/searchbyimage?image_url=" + Uri.EscapeDataString(url!));
        }

        private void ImageConvert_Click(object sender, RoutedEventArgs e)
        {
            var open = new Microsoft.Win32.OpenFileDialog { Filter = "Görseller|*.png;*.jpg;*.jpeg;*.bmp;*.gif|Tümü|*.*" };
            if (open.ShowDialog() != true) return;
            var save = new Microsoft.Win32.SaveFileDialog { Filter = "PNG|*.png|JPEG|*.jpg|BMP|*.bmp|GIF|*.gif", FileName = Path.GetFileNameWithoutExtension(open.FileName) };
            if (save.ShowDialog() != true) return;
            try
            {
                using var img = System.Drawing.Image.FromFile(open.FileName);
                var fmt = Path.GetExtension(save.FileName).ToLower() switch
                {
                    ".png" => System.Drawing.Imaging.ImageFormat.Png,
                    ".jpg" or ".jpeg" => System.Drawing.Imaging.ImageFormat.Jpeg,
                    ".bmp" => System.Drawing.Imaging.ImageFormat.Bmp,
                    ".gif" => System.Drawing.Imaging.ImageFormat.Gif,
                    _ => System.Drawing.Imaging.ImageFormat.Png
                };
                img.Save(save.FileName, fmt);
                DialogHelper.Info("Görsel", "Dönüştürüldü:\n" + save.FileName);
            }
            catch (Exception ex) { DialogHelper.Error("Hata", ex.Message); }
        }

        private async void AutoFillPassword_Click(object sender, RoutedEventArgs e)
        {
            if (_activeWebView?.CoreWebView2 == null) return;
            string host;
            try { host = new Uri(_activeWebView.CoreWebView2.Source).Host; }
            catch { return; }
            if (string.IsNullOrEmpty(host)) return;
            var entry = _passwordService.FindForSite(host) ?? _passwordService.Entries.FirstOrDefault(x => host.EndsWith(x.Site, StringComparison.OrdinalIgnoreCase));
            if (entry == null) { DialogHelper.Info("Şifre", $"{host} için kayıtlı şifre yok."); return; }
            string script = $@"(function() {{ const u = {JsonSerializer.Serialize(entry.Username)}; const p = {JsonSerializer.Serialize(entry.Password)}; const userInputs = document.querySelectorAll('input[type=text], input[type=email], input[name*=user], input[name*=email]'); const passInputs = document.querySelectorAll('input[type=password]'); if (userInputs.length > 0) {{ userInputs[0].value = u; userInputs[0].dispatchEvent(new Event('input', {{bubbles:true}})); }} if (passInputs.length > 0) {{ passInputs[0].value = p; passInputs[0].dispatchEvent(new Event('input', {{bubbles:true}})); }} return 'ok'; }})();";
            await _activeWebView.CoreWebView2.ExecuteScriptAsync(script);
            DialogHelper.Info("Şifre", "Dolduruldu.");
        }

        private void DownloadsMiniList_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (DownloadsMiniList.SelectedItem is DownloadItem item &&
                !string.IsNullOrEmpty(item.FilePath) && File.Exists(item.FilePath))
            {
                System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{item.FilePath}\"");
            }
        }

        private void AssociateFileTypes_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
                string iconsDir = Path.Combine(AppContext.BaseDirectory, "Assets", "Icons");

                var categories = new Dictionary<string, (string[] exts, string icon)>
                {
                    ["Belge"] = (new[] { ".pdf" }, "bel.ico"),
                    ["Web/Metin"] = (new[] { ".html", ".htm", ".txt", ".csv", ".json", ".xml" }, "met.ico"),
                    ["Görsel"] = (new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".svg", ".bmp", ".ico" }, "gor.ico"),
                    ["Ses"] = (new[] { ".mp3", ".wav", ".ogg" }, "ses.ico"),
                    ["Video"] = (new[] { ".mp4", ".webm" }, "vid.ico")
                };

                int count = 0;
                foreach (var category in categories.Values)
                {
                    string iconPath = Path.Combine(iconsDir, category.icon);
                    foreach (var ext in category.exts)
                    {
                        using (var openKey = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(
                            $@"Software\Classes\{ext}\shell\open\command"))
                        {
                            openKey.SetValue("", $"\"{exe}\" \"%1\"");
                        }

                        if (File.Exists(iconPath))
                        {
                            using var iconKey = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(
                                $@"Software\Classes\{ext}\DefaultIcon");
                            iconKey.SetValue("", $"\"{iconPath}\",0");
                        }

                        count++;
                    }
                }

                Microsoft.Win32.Registry.CurrentUser.Close();

                DialogHelper.Info("Varsayılan Tarayıcı",
                    $"{count} dosya türü AganBrowser ile ilişkilendirildi.\n" +
                    "İkonların güncellenmesi için masaüstünü yenileyin veya bilgisayarı yeniden başlatın.");
            }
            catch (Exception ex)
            {
                DialogHelper.Error("Hata", ex.Message);
            }
        }

        private async void UpdateBtn_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Değişiklikler silinecek ve git reposundan güncel sürüm çekilecek. Devam?",
                "Güncelle", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result != MessageBoxResult.Yes) return;

            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = "pull origin main",
                    WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using var proc = System.Diagnostics.Process.Start(psi);
                if (proc == null) { DialogHelper.Error("Güncelle", "git başlatılamadı."); return; }

                string output = await proc.StandardOutput.ReadToEndAsync();
                string error = await proc.StandardError.ReadToEndAsync();
                await proc.WaitForExitAsync();

                if (proc.ExitCode == 0)
                    DialogHelper.Info("Güncelle", "Başarılı:\n" + output);
                else
                    DialogHelper.Error("Güncelle", "Hata:\n" + error);
            }
            catch (Exception ex)
            {
                DialogHelper.Error("Güncelle", "git bulunamadı veya hata: " + ex.Message);
            }
        }

        private async Task OpenAganTab(string? html = null, string? url = null)
        {
            if (_aganTabItem != null && _tabWebViews.ContainsKey(_aganTabItem))
            {
                TabStrip.SelectedItem = _aganTabItem;
                ActivateTab(_aganTabItem);
                if (!string.IsNullOrEmpty(html))
                {
                    var existingCore = _tabWebViews[_aganTabItem].CoreWebView2;
                    if (existingCore != null)
                    {
                        _aganContexts[existingCore] = html;
                        if (!string.IsNullOrEmpty(url)) _tabContextUrls[_aganTabItem] = url;
                        SendContext(existingCore, html, url ?? "");
                    }
                }
                return;
            }

            var webView = new WebView2 { Visibility = Visibility.Collapsed };
            WebViewHost.Children.Add(webView);
            var env = await GetSharedEnvironmentAsync();
            await webView.EnsureCoreWebView2Async(env);
            SetupVirtualHost(webView);
            ApplyThemeToCore(webView.CoreWebView2);

            var core = webView.CoreWebView2;
            core.Settings.IsWebMessageEnabled = true;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.NewWindowRequested += Core_NewWindowRequested;
            core.WebMessageReceived += Core_WebMessageReceived;
            core.StatusBarTextChanged += Core_StatusBarTextChanged;

            _aganWebViews.Add(core);
            _aganContexts[core] = html ?? "";
            _aganReadyTasks[core] = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            if (_virtualHostOK) core.Navigate("https://agan.app/Agan.html");
            else core.NavigateToString(FallbackAgan);

            var tabItem = new TabItem { Header = "Ağan" };
            if (!string.IsNullOrEmpty(url)) _tabContextUrls[tabItem] = url;
            RegisterTab(tabItem, webView);
            TabStrip.Items.Add(tabItem);
            TabStrip.SelectedItem = tabItem;
            ActivateTab(tabItem);
            _aganTabItem = tabItem;
        }

        private void OnTorStateChanged(TorState state, int port)
        {
            Dispatcher.Invoke(() =>
            {
                UpdateTorStatusLabel();
                BroadcastTorStatusToIncognito(state, port);
            });
        }

        private void UpdateTorStatusLabel()
        {
            if (TorStatusText == null) return;
            var s = TorService.State;
            string text = s switch
            {
                TorState.Kapali => "🧅 Tor: Kapalı",
                TorState.Baglaniyor => "🧅 Tor: Bağlanıyor...",
                TorState.Acik => "🧅 Tor: Açık",
                TorState.BaglantiKesiliyor => "🧅 Tor: Bağlantı Kesiliyor...",
                TorState.BaglantiKesildi => "🧅 Tor: Bağlantı Kesildi",
                TorState.YenidenBaglaniyor => "🧅 Tor: Yeniden Bağlanılıyor...",
                TorState.YenidenKuruldu => "🧅 Tor: Yeniden Kuruldu",
                _ => ""
            };
            TorStatusText.Text = text;

            TorStatusText.Foreground = s switch
            {
                TorState.Acik or TorState.YenidenKuruldu => Brushes.LimeGreen,
                TorState.Baglaniyor or TorState.YenidenBaglaniyor or TorState.BaglantiKesiliyor => Brushes.Orange,
                TorState.BaglantiKesildi => Brushes.Red,
                _ => (Brush)Application.Current.FindResource("MutedForegroundBrush")
            };
        }

        private void BroadcastTorStatusToIncognito(TorState state, int port)
        {
            string stateName = state.ToString();
            var payload = JsonSerializer.Serialize(new { type = "tor-status", state = stateName, port = port });

            foreach (var tab in _incognitoTabs)
            {
                if (!_tabWebViews.TryGetValue(tab, out var wv)) continue;
                if (wv.CoreWebView2 == null) continue;
                try { wv.CoreWebView2.PostWebMessageAsJson(payload); } catch { }
            }
        }

        private async Task EnableTorAsync()
        {
            if (!TorService.DisclaimerAccepted)
            {
                var result = MessageBox.Show(
                    "Tor kullanımı tamamen kullanıcı sorumluluğundadır.\n\n" +
                    "Bu uygulama herhangi bir Tor hizmeti sunmamakta, yalnızca yerel SOCKS5 proxy'ye bağlanma desteği sağlamaktadır. " +
                    "Lütfen kendi Tor istemcinizi çalıştırdığınızdan ve yasadışı faaliyetler için kullanmadığınızdan emin olun.\n\n" +
                    "Devam etmek istiyor musunuz?",
                    "Tor Uyarısı", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (result != MessageBoxResult.Yes) return;
                TorService.SetDisclaimerAccepted();
            }

            TorService.SetState(TorState.Baglaniyor);

            bool ok = await TorService.CheckSocks5Async(TorService.Port);

            if (!ok)
            {
                TorService.SetState(TorState.Kapali);
                MessageBox.Show(
                    $"Tor istemcisi algılanamadı.\n\nLütfen Tor istemcinizin çalıştığından ve {TorService.Port} portunu dinlediğinden emin olun.",
                    "Tor Bağlantısı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            TorService.SetEnabled(true);
            TorService.SetState(TorState.Acik);
            _torConnectionLostNotified = false;
            _torModalShownThisSession = false;
        }

        private void DisableTor()
        {
            TorService.SetState(TorState.BaglantiKesiliyor);
            TorService.SetEnabled(false);
            TorService.SetState(TorState.Kapali);
            _torConnectionLostNotified = false;
        }

        private async Task ChangeTorPortAsync(int newPort)
        {
            if (newPort != 9050 && newPort != 9150) return;

            bool wasActive = TorService.IsActive;
            TorService.SetPort(newPort);

            if (!wasActive) return;

            TorService.SetState(TorState.YenidenBaglaniyor);

            bool ok = await TorService.CheckSocks5Async(newPort);
            if (ok)
            {
                TorService.SetState(TorState.YenidenKuruldu);
                _statusNavigation = $"🔄 Tor ağı yeni porta geçti ({newPort}), otomatik bağlanıldı";
                RefreshStatusBar();
            }
            else
            {
                TorService.SetState(TorState.BaglantiKesildi);
            }
        }

        private async Task CheckTorConnectionAsync()
        {
            if (!TorService.IsActive) return;

            bool ok = await TorService.CheckSocks5Async(TorService.Port);

            if (!ok && !_torConnectionLostNotified)
            {
                _torConnectionLostNotified = true;
                TorService.SetState(TorState.BaglantiKesildi);

                _statusNavigation = "⚠ Tor bağlantısı koptu";
                RefreshStatusBar();

                if (!TorService.SuppressWarnings && !_torModalShownThisSession)
                {
                    _torModalShownThisSession = true;
                    ShowTorConnectionLostModal();
                }
            }
            else if (ok && _torConnectionLostNotified)
            {
                _torConnectionLostNotified = false;
                TorService.SetState(TorState.YenidenKuruldu);
                _statusNavigation = "✓ Tor bağlantısı yeniden kuruldu";
                RefreshStatusBar();
            }
        }

        private void ShowTorConnectionLostModal()
        {
            var result = MessageBox.Show(
                "Tor ağı ile bağlantı koptu.\n\nTor istemcinizin hâlâ çalıştığından emin olun. " +
                "Bu uyarıyı bir daha görmek istemiyorsanız 'Hayır' seçeneği ile kapatabilirsiniz.",
                "Tor Bağlantısı Koptu", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.No)
            {
                TorService.SetSuppressWarnings(true);
            }
        }

        private const string FallbackNewTab = @"<!DOCTYPE html><html><head><meta charset='utf-8'><style>
            body{margin:0;display:flex;flex-direction:column;align-items:center;justify-content:center;height:100vh;background:#1A1A1A;color:#fff;font-family:'Segoe UI',sans-serif;}
            h1{font-size:64px;background:linear-gradient(135deg,#1177BB,#1E8EDB);-webkit-background-clip:text;-webkit-text-fill-color:transparent;margin:0 0 30px;}
            input{width:520px;max-width:80%;padding:14px 22px;font-size:18px;border-radius:26px;border:1px solid #5A5A5F;background:#2D2D30;color:#fff;outline:none;}
            button{margin-top:20px;padding:12px 32px;font-size:16px;background:#1177BB;color:#fff;border:none;border-radius:22px;cursor:pointer;}
        </style></head><body><h1>Ağan</h1>
        <input id='s' placeholder='Ara veya URL gir...' autofocus>
        <button onclick=""window.chrome.webview.postMessage('open-agan')"">Ağan ile konuş</button>
        <script>document.getElementById('s').addEventListener('keydown',function(e){if(e.key==='Enter'&&this.value.trim()){window.chrome.webview.postMessage('navigate:'+this.value.trim());}});</script>
        </body></html>";

        private const string FallbackAgan = @"<!DOCTYPE html><html><head><meta charset='utf-8'><title>Ağan</title><style>
            *{box-sizing:border-box;}body{margin:0;display:flex;flex-direction:column;height:100vh;background:#1A1A1A;color:#fff;font-family:'Segoe UI',sans-serif;}
            header{padding:14px 22px;background:#2D2D30;border-bottom:1px solid #5A5A5F;font-weight:bold;font-size:18px;}
            #ctx{padding:6px 22px;font-size:12px;color:#D0D0D0;background:#2D2D30;border-bottom:1px solid #5A5A5F;}
            #msgs{flex:1;overflow-y:auto;padding:20px;display:flex;flex-direction:column;gap:10px;}
            .m{padding:10px 14px;border-radius:10px;max-width:80%;white-space:pre-wrap;line-height:1.5;font-size:14px;}
            .u{align-self:flex-end;background:#1177BB;}.a{align-self:flex-start;background:#2D2D30;border:1px solid #5A5A5F;}
            .s{align-self:center;color:#D0D0D0;font-style:italic;font-size:12px;}
            footer{padding:14px 20px;background:#2D2D30;border-top:1px solid #5A5A5F;display:flex;gap:8px;}
            #i{flex:1;padding:10px;border-radius:8px;border:1px solid #5A5A5F;background:#1A1A1A;color:#fff;font-family:inherit;resize:none;}
            #b{padding:10px 22px;border:none;border-radius:8px;background:#1177BB;color:#fff;cursor:pointer;font-weight:500;}
        </style></head><body><header>Ağan</header><div id='ctx'>Sayfa bağlamı yok.</div><div id='msgs'></div>
        <footer><textarea id='i' rows='2' placeholder='Ağan a bir şey sor...'></textarea><button id='b'>Gönder</button></footer>
        <script>
            const m=document.getElementById('msgs'),i=document.getElementById('i'),b=document.getElementById('b'),c=document.getElementById('ctx');
            function add(r,t){const d=document.createElement('div');d.className='m '+r;d.textContent=t;m.appendChild(d);m.scrollTop=m.scrollHeight;}
            function send(){const t=i.value.trim();if(!t)return;add('u',t);i.value='';b.disabled=true;window.chrome.webview.postMessage(JSON.stringify({type:'chat',text:t}));}
            b.addEventListener('click',send);
            i.addEventListener('keydown',e=>{if(e.key==='Enter'&&!e.shiftKey){e.preventDefault();send();}});
            window.chrome.webview.addEventListener('message',e=>{const d=e.data;
                if(d.type==='context'){c.textContent=d.url?('Bağlam: '+d.url):'Bağlam: yok';add('s','Sayfa bağlamı yüklendi.');}
                else if(d.type==='chat'){add('u',d.text);b.disabled=true;window.chrome.webview.postMessage(JSON.stringify({type:'chat',text:d.text}));}
                else if(d.type==='chunk'){if(m.lastChild.className!=='m a'){add('a','');}m.lastChild.textContent+=d.text;}
                else if(d.type==='done'){b.disabled=false;}
                else if(d.type==='error'){add('s','Hata: '+d.text);b.disabled=false;}});
            window.chrome.webview.postMessage(JSON.stringify({type:'ready'}));
        </script></body></html>";
    }
}
