using System.IO;
using Xunit;

// MQTT password encryption in config.json.
public class PasswordStorageTests : IDisposable
{
    readonly string _path = Path.Combine(Path.GetTempPath(), $"pcmqtt-test-{Guid.NewGuid():N}.json");

    public void Dispose() => File.Delete(_path);

    [Fact]
    public void SavedPasswordIsEncryptedAndLoadsAgain()
    {
        var config = new AppConfig();
        config.Mqtt.Host = "broker";
        config.Mqtt.Password = "geheim-ü1";
        ConfigLoader.Save(_path, config);

        Assert.Equal("geheim-ü1", config.Mqtt.Password);   // the live config stays usable
        var text = File.ReadAllText(_path);
        Assert.DoesNotContain("geheim", text);
        Assert.Contains("dpapi:", text);
        var loaded = ConfigLoader.Load(_path);
        Assert.Equal("geheim-ü1", loaded.Mqtt.Password);
        Assert.Equal("broker", loaded.Mqtt.Host);
    }

    [Fact]
    public void PlainTextPasswordIsEncryptedOnLoad()
    {
        File.WriteAllText(_path, """{"Mqtt": {"Host": "broker", "Password": "geheim"}, "Udp": {"Port": 1234}}""");

        Assert.Equal("geheim", ConfigLoader.Load(_path).Mqtt.Password);
        Assert.DoesNotContain("geheim", File.ReadAllText(_path));
        var again = ConfigLoader.Load(_path);
        Assert.Equal("geheim", again.Mqtt.Password);
        Assert.Equal("broker", again.Mqtt.Host);
        Assert.Equal(1234, again.Udp.Port);
    }

    [Fact]
    public void EmptyPasswordLeavesTheFileUnchanged()
    {
        const string json = """{"Mqtt": {"Host": "broker", "Password": ""}}""";
        File.WriteAllText(_path, json);
        Assert.Equal("", ConfigLoader.Load(_path).Mqtt.Password);
        Assert.Equal(json, File.ReadAllText(_path));
    }

    // Not Base64, and Base64 that DPAPI did not produce.
    [Theory]
    [InlineData("dpapi:???")]
    [InlineData("dpapi:AAAA")]
    public void UnreadablePasswordIsEmpty(string stored) => Assert.Equal("", PasswordProtection.Decrypt(stored));
}

// The switch for IP and MAC addresses in HA discovery.
public class AddressTests
{
    static MetricsSnapshot Snapshot(string? mac) => new()
    {
        Network = [new NetworkAdapterMetrics { Id = "ethernet", Name = "Ethernet", Mac = mac }],
    };

    [Fact]
    public void MacIsAdvertisedOnlyWhenPublished()
    {
        Assert.True(HaDiscovery.HasMac(Snapshot("a4:bb:6d:3f:12:9c")));
        Assert.False(HaDiscovery.HasMac(Snapshot(null)));
        Assert.False(HaDiscovery.HasMac(new MetricsSnapshot()));
    }

    // Turning the addresses off has to republish the discovery config.
    [Fact]
    public void SwitchChangesTheFingerprint() =>
        Assert.NotEqual(HaDiscovery.Fingerprint(Snapshot("a4:bb:6d:3f:12:9c"), false),
            HaDiscovery.Fingerprint(Snapshot(null), false));
}
