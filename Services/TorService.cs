using System;
using System.IO;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AganBrowser.Models;

namespace AganBrowser.Services
{
    public enum TorState
    {
        Kapali,
        Baglaniyor,
        Acik,
        BaglantiKesiliyor,
        BaglantiKesildi,
        YenidenBaglaniyor,
        YenidenKuruldu
    }

    public static class TorService
    {
        private static TorSettings _settings = new();
        private static readonly string _settingsPath;

        public static TorState State { get; private set; } = TorState.Kapali;
        public static int Port => _settings.SocksPort;
        public static bool IsActive => State == TorState.Acik
            || State == TorState.YenidenBaglaniyor
            || State == TorState.YenidenKuruldu;
        public static bool DisclaimerAccepted => _settings.DisclaimerAccepted;
        public static bool SuppressWarnings => _settings.SuppressTorWarnings;

        public static event Action<TorState, int>? StateChanged;

        static TorService()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AganBrowser");
            Directory.CreateDirectory(dir);
            _settingsPath = Path.Combine(dir, "tor_settings.json");
            Load();
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(_settingsPath)) return;
                var s = JsonSerializer.Deserialize<TorSettings>(File.ReadAllText(_settingsPath));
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

        public static void SetDisclaimerAccepted()
        {
            _settings.DisclaimerAccepted = true;
            Save();
        }

        public static void SetSuppressWarnings(bool suppress)
        {
            _settings.SuppressTorWarnings = suppress;
            Save();
        }

        public static void SetPort(int port)
        {
            if (port != 9050 && port != 9150) return;
            _settings.SocksPort = port;
            Save();
        }

        public static void SetEnabled(bool enabled)
        {
            _settings.Enabled = enabled;
            Save();
        }

        public static void SetState(TorState newState)
        {
            if (State == newState) return;
            State = newState;
            StateChanged?.Invoke(State, Port);
        }

        public static async Task<bool> CheckSocks5Async(int port, CancellationToken ct = default)
        {
            try
            {
                using var client = new TcpClient();
                using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                connectCts.CancelAfter(TimeSpan.FromSeconds(2));

                await client.ConnectAsync("127.0.0.1", port, connectCts.Token);

                using var stream = client.GetStream();
                using var sendCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                sendCts.CancelAfter(TimeSpan.FromSeconds(2));

                byte[] greeting = { 0x05, 0x01, 0x00 };
                await stream.WriteAsync(greeting, 0, greeting.Length, sendCts.Token);

                byte[] response = new byte[2];
                int read = await stream.ReadAsync(response, 0, 2, sendCts.Token);
                return read == 2 && response[0] == 0x05 && response[1] == 0x00;
            }
            catch
            {
                return false;
            }
        }
    }
}