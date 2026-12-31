using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

// Loads runtime configuration from JSON (config.json next to the exe).
// v2 schema in sections — old flat (v1.x) configs simply deserialize to
// defaults; there is deliberately no migration code.
static class ConfigLoader
{
    public static AppConfig Load(string path)
    {
        if (!File.Exists(path))
            return new AppConfig();

        AppConfig config;
        try
        {
            config = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(path),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new AppConfig();
        }
        catch (Exception ex)
        {
            // Move the broken file aside: the next save would otherwise
            // overwrite it with defaults and the user's settings would be lost.
            try { File.Move(path, path + ".bad", overwrite: true); } catch { }
            AppLog.Write($"[error] config.json unreadable, moved to config.json.bad, using defaults: {ex.Message}");
            return new AppConfig();
        }

        // Sections may be null when absent from the file (or when reading a v1 config).
        config.General ??= new GeneralConfig();
        config.Mqtt    ??= new MqttConfig();
        config.Udp     ??= new UdpConfig();
        config.Tcp     ??= new TcpConfig();
        config.Serial  ??= new SerialConfig();
        config.Sensors ??= new SensorConfig();
        if (config.General.PublishIntervalSeconds <= 0)
            config.General.PublishIntervalSeconds = 1.0;

        // In memory the password is plain text, in the file it is encrypted.
        // One found in plain text is encrypted in the file right away.
        var stored = config.Mqtt.Password ?? "";
        config.Mqtt.Password = PasswordProtection.Decrypt(stored);
        if (stored.Length > 0 && !PasswordProtection.IsEncrypted(stored))
        {
            try { Save(path, config); }
            catch (Exception ex) { AppLog.Write($"[error] encrypting the MQTT password in config.json: {ex.Message}"); }
        }

        return config;
    }

    // The one place that writes config.json — the UI must not serialize itself.
    public static void Save(string path, AppConfig config)
    {
        var json = JsonSerializer.SerializeToNode(config)!;
        json["Mqtt"]!["Password"] = PasswordProtection.Encrypt(config.Mqtt.Password);
        WriteAtomic(path, json.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    // Crash-safe file write: write a temp file, then swap it in (atomic on
    // NTFS). A power loss or crash mid-write must never leave a truncated
    // config.json — Load would silently fall back to defaults.
    public static void WriteAtomic(string path, string content)
    {
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, content);
        File.Move(tmp, path, overwrite: true);
    }
}

// Encrypts the MQTT password in config.json with Windows DPAPI, so only the
// Windows account that runs the app can read it.
static class PasswordProtection
{
    const string Prefix = "dpapi:";

    public static bool IsEncrypted(string stored) => stored.StartsWith(Prefix, StringComparison.Ordinal);

    public static string Encrypt(string password) => password.Length == 0
        ? ""
        : Prefix + Convert.ToBase64String(ProtectedData.Protect(
            Encoding.UTF8.GetBytes(password), null, DataProtectionScope.CurrentUser));

    // Text without the prefix is returned unchanged. Returns "" when the value
    // was encrypted by another Windows account or is damaged.
    public static string Decrypt(string stored)
    {
        if (!IsEncrypted(stored)) return stored;
        try
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(
                Convert.FromBase64String(stored[Prefix.Length..]), null, DataProtectionScope.CurrentUser));
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            AppLog.Write("[error] The stored MQTT password cannot be decrypted with this Windows account. Enter it again on the Outputs page.");
            return "";
        }
    }
}

sealed class AppConfig
{
    public GeneralConfig General { get; set; } = new();
    public MqttConfig Mqtt { get; set; } = new();
    public UdpConfig Udp { get; set; } = new();
    public TcpConfig Tcp { get; set; } = new();
    public SerialConfig Serial { get; set; } = new();
    public SensorConfig Sensors { get; set; } = new();
}

sealed class GeneralConfig
{
    public double PublishIntervalSeconds { get; set; } = 1.0;
    public bool DebugEnabled { get; set; } = false;
    // UI color mode: "system" (follow Windows), "light" or "dark".
    // Applies right after Save.
    public string Theme { get; set; } = "system";
    // UI language: "system" (follow Windows), "en" or "de". Restart to apply.
    public string Language { get; set; } = "system";
    // Daily check against GitHub releases; shows a tray notification when a
    // newer version exists. Notify-only — never downloads or installs anything.
    public bool UpdateCheckEnabled { get; set; } = true;
    // Tray icon content: "logo", or a live value ("cpu_load", "cpu_temp",
    // "gpu_load", "gpu_temp", "ram_load", "load_bars", "load_bars_ram",
    // "temp_bars"); see TrayIcon.
    // Default: CPU, GPU and RAM load as three bars.
    public string TrayIcon { get; set; } = "load_bars_ram";
}

// Each sink CLONES its config section at construction: on Save the UI writes
// the new values into the live config BEFORE the old sinks are disposed, and a
// sink shutting down must still act under the settings it was started with —
// e.g. publish its MQTT "offline" under the old topic root, not the new one.
sealed class MqttConfig
{
    // The sink is only created when Enabled AND Host is set.
    public bool Enabled { get; set; } = true;
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 1883;
    // TLS-encrypted connection to the broker (typically port 8883).
    public bool UseTls { get; set; } = false;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string TopicRoot { get; set; } = "pc";
    // Opt-in: publish a Home Assistant device-discovery config so all sensors
    // appear in HA automatically. Off by default — enabled via the Settings tab.
    public bool HaDiscoveryEnabled { get; set; } = false;
    // Show messages published to <topicRoot>/<host>/notify as Windows
    // notifications; with discovery on, HA gets a notify entity for it.
    public bool NotificationsEnabled { get; set; } = true;

    public MqttConfig Clone() => (MqttConfig)MemberwiseClone();
}

// Sends each snapshot as one JSON datagram to Host:Port.
sealed class UdpConfig
{
    public bool Enabled { get; set; } = false;
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 5555;

    public UdpConfig Clone() => (UdpConfig)MemberwiseClone();
}

// Listens on ListenPort and streams line-delimited JSON to every connected client.
sealed class TcpConfig
{
    public bool Enabled { get; set; } = false;
    public int ListenPort { get; set; } = 5556;
}

// Writes line-delimited JSON to a serial port (e.g. an ESP32 status display).
sealed class SerialConfig
{
    public bool Enabled { get; set; } = false;
    public string Port { get; set; } = string.Empty;   // e.g. "COM3"
    public int Baud { get; set; } = 115200;

    public SerialConfig Clone() => (SerialConfig)MemberwiseClone();
}

// Feature flags that enable/disable specific metrics.
sealed class SensorConfig
{
    public bool CpuLoad { get; set; } = true;
    public bool CpuTemp { get; set; } = true;
    public bool GpuLoad { get; set; } = true;
    public bool GpuTemp { get; set; } = true;
    public bool RamLoad { get; set; } = true;
    public bool RamUsed { get; set; } = true;
    public bool RamTotal { get; set; } = true;
    public bool CpuPackagePower { get; set; } = true;
    public bool CpuCoreVoltage { get; set; } = true;
    public bool GpuBoardPower { get; set; } = true;
    public bool GpuMemoryLoad { get; set; } = true;
    public bool GpuMemoryUsed { get; set; } = true;
    public bool GpuMemoryTotal { get; set; } = true;
    public bool MotherboardName { get; set; } = true;
    // Per-channel fan selection, keyed by the stable sensor-derived id
    // ("fan_2", "gpu_fan_1"). Channels detected at startup that are missing
    // here get a default: enabled when the fan was spinning. Enabled channels
    // are always published, even at 0 RPM (GPU zero-RPM mode stays visible).
    public Dictionary<string, bool> FanChannels { get; set; } = new();
    public bool Drives { get; set; } = true;
    public bool Uptime { get; set; } = true;
    public bool Idle { get; set; } = true;
    public bool Battery { get; set; } = true;
    public bool NetworkUpload { get; set; } = true;
    public bool NetworkDownload { get; set; } = true;
    // IP and MAC address of the adapters. Off also removes the MAC address
    // from the Home Assistant device.
    public bool NetworkAddresses { get; set; } = true;
}
