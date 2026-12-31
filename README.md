<h1 align="center">PC MQTT Monitor</h1>

<p align="center">
  A lightweight Windows tray app that brings your PC's hardware sensors into <b>Home Assistant</b>:<br>
  CPU, GPU, RAM, drives, network, battery — via <b>MQTT</b> with automatic discovery,<br>
  or as JSON over <b>UDP</b> · <b>TCP</b> · <b>Serial</b> (e.g. for an ESP32 status display)
</p>

<p align="center">
  <a href="https://github.com/mvoss96/PcMqttMonitor/releases/latest"><img src="https://img.shields.io/github/v/release/mvoss96/PcMqttMonitor?label=release" alt="Latest release"></a>
  <img src="https://img.shields.io/github/downloads/mvoss96/PcMqttMonitor/total" alt="Downloads">
  <img src="https://img.shields.io/badge/platform-Windows%2010%2F11-0078d4" alt="Platform">
  <img src="https://img.shields.io/github/license/mvoss96/PcMqttMonitor" alt="License">
</p>

<p align="center">
  <img src="docs/dashboard.png" width="440" alt="Dashboard">
</p>

<details>
  <summary><b>More screenshots</b> — Outputs · Sensors · Settings</summary>
  <p align="center">
    <img src="docs/outputs.png" width="236" alt="Outputs">
    <img src="docs/sensors.png" width="236" alt="Sensors">
    <img src="docs/settings.png" width="236" alt="Settings">
  </p>
</details>

Sensors are read via [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor). All four outputs can run at the same time and are toggled independently in the app.

## Features

- **Hardware metrics**: CPU load/temperature/package power/core voltage, GPU load/temperature/power/fan/VRAM, RAM usage, drive usage, network up/download, uptime, idle time since the last keyboard/mouse input, battery level and mains power on laptops
- **Multiple outputs** ("sinks"), each independently switchable:
  - **MQTT** with availability topic + Last Will, retained values, optional TLS and auth
  - **Home Assistant MQTT Discovery** (opt-in): all sensors appear automatically as one HA device
  - **UDP**: one compact JSON datagram per snapshot to a fixed host:port
  - **TCP**: the app listens on a port and streams line-delimited JSON to every connected client
  - **Serial**: line-delimited JSON to a COM port (e.g. an ESP32 status display)
- **Notifications from Home Assistant**: messages sent to the PC over MQTT appear as Windows notifications, with a notify entity in HA
- **Tray icon with a live value** (optional): CPU/GPU load or temperature, RAM load as a number, or CPU and GPU load or temperature as two bars
- **Modern tray UI**: icon sidebar with dashboard (cards, live bars, 60-second sparklines), outputs, sensor toggles, settings and about pages; light/dark/system theme
- **Two languages**: English and German — follows Windows by default, switchable in Settings (MQTT topics, payloads and HA entity names always stay English)
- **Live apply**: changed settings take effect immediately — outputs are rebuilt on the fly, no app restart
- **Update notification**: checks GitHub releases daily (opt-out) and notifies via tray balloon and an in-app pill — never downloads or installs anything by itself
- **Robust**: auto-reconnect, crash logging, automatic restart on hardware-driver crashes, autostart via Task Scheduler

## Installation

Download the latest `PcMqttMonitorSetup-x.y.z.exe` from the [releases page](https://github.com/mvoss96/PcMqttMonitor/releases/latest) and run it. The installer:

- installs to `C:\Program Files\PcMqttMonitor`
- optionally registers autostart at logon (via Task Scheduler, elevated)
- preserves your `config.json` across upgrades; uninstalling removes it together with the logs
- downloads the .NET 10 Desktop Runtime from Microsoft if it is not installed yet

**Windows on ARM** (e.g. Snapdragon laptops): the app runs under Windows' x64 emulation with fewer sensors. CPU load, RAM, drives, network, uptime and idle time work, as do all outputs and notifications; CPU temperature/power and GPU values are not available, because LibreHardwareMonitor does not support these chips.

> **Upgrading from 1.x**: the 2.0 config schema is sectioned and not backwards compatible. The app starts with defaults; re-enter your broker settings once in the Outputs page (or port your old `config.json` by hand, see below).

### Why does it require administrator rights?

LibreHardwareMonitor needs its kernel driver to read CPU temperature, package power, and voltages — without elevation those values silently read zero. The app therefore runs elevated (`requireAdministrator`), and autostart uses a scheduled task with highest privileges (the registry `Run` key silently skips elevated apps).

## Configuration

Everything is configured in the app (tray icon → window):

- **Outputs**: MQTT (host, port, TLS, credentials, topic root, HA discovery), UDP target, TCP listen port — each with its own enable toggle and live status
- **Sensors**: per-metric checkboxes
- **Settings**: publish interval, autostart, theme (system/light/dark), language (system/en/de), debug logging, update notifications

Changes are saved via the floating save panel and apply immediately. Settings are stored in `config.json` next to the exe:

```json
{
  "General": { "PublishIntervalSeconds": 1, "DebugEnabled": false, "Theme": "system", "UpdateCheckEnabled": true },
  "Mqtt":    { "Enabled": true, "Host": "192.168.1.10", "Port": 1883, "UseTls": false,
               "Username": "", "Password": "", "TopicRoot": "pc", "HaDiscoveryEnabled": true },
  "Udp":     { "Enabled": false, "Host": "", "Port": 5555 },
  "Tcp":     { "Enabled": false, "ListenPort": 5556 },
  "Serial":  { "Enabled": false, "Port": "COM3", "Baud": 115200 },
  "Sensors": { "CpuLoad": true, "CpuTemp": true, "...": true }
}
```

The MQTT password is encrypted with Windows DPAPI: only the Windows account that runs the app can read it, so it has to be entered again after copying the file to another PC or account. A password written into the file by hand is encrypted at the next start.

## MQTT topics

With topic root `pc` and hostname `myhost`:

```
pc/myhost/availability        online | offline   (retained, set via Last Will on unclean disconnect)
pc/myhost/status              full JSON snapshot of all metrics
pc/myhost/cpu/load            12.3               (plain scalar subtopics, retained)
pc/myhost/cpu/temp            45
pc/myhost/cpu/power           28.5
pc/myhost/cpu/voltage         1.225
pc/myhost/gpu/load            5
pc/myhost/gpu/temp            38
pc/myhost/gpu/vram_used       1234
pc/myhost/ram/load            42.1
pc/myhost/drives/c/name       System (C:)        (one subtree per drive, keyed by letter)
pc/myhost/drives/c/type       SSD                (SSD / HDD / USB, omitted if unknown)
pc/myhost/drives/c/percent    61.2
pc/myhost/fans/fan_2/rpm      861                (one subtree per enabled fan channel)
pc/myhost/fans/fan_2/pwm      46.3
pc/myhost/net/ethernet/name   Ethernet           (one subtree per active physical adapter,
pc/myhost/net/ethernet/up     12.3                keyed by the sanitized adapter name; KiB/s)
pc/myhost/net/ethernet/down   345.6
pc/myhost/net/ethernet/ip     192.168.1.23
pc/myhost/net/ethernet/mac    a4:bb:6d:3f:12:9c
pc/myhost/system/uptime       86400              (seconds)
pc/myhost/system/idle         42                 (seconds since the last keyboard/mouse input)
pc/myhost/battery/level       87                 (laptops only; charge in %)
pc/myhost/battery/ac          ON                 (laptops only; ON = plugged in)
...
```

When Home Assistant discovery is enabled, a retained device-discovery config is published under `homeassistant/device/...` and HA picks up all sensors automatically — the PC appears as one device with all its entities:

<p align="center">
  <img src="docs/home-assistant.png" width="420" alt="Home Assistant device page">
</p>

### Notifications from Home Assistant

With **Notifications from HA** checked in the MQTT card (on by default), the app listens on `pc/<host>/notify` and shows every message as a Windows notification. With discovery enabled, the PC also gets a notify entity in Home Assistant:

```yaml
action: notify.send_message
target:
  entity_id: notify.<pc>_notification
data:
  message: The washing machine is done
```

HA's MQTT notify entity sends only the message text, so the notification title is "Home Assistant". For a title of your own, publish JSON to the topic instead:

```yaml
action: mqtt.publish
data:
  topic: pc/<host>/notify
  payload: '{"title": "Washing machine", "message": "Done"}'
```

Retained messages are ignored, so an old message is never shown again after a reconnect. The app shows text only; there are no links or buttons, and nothing is executed.

## UDP / TCP / Serial streams

All stream sinks send the same compact JSON object as the MQTT `status` topic — one object per datagram (UDP) or per line (TCP and serial):

```json
{"TimestampUtc":"2026-08-04T10:56:03Z","Host":"MYHOST","Cpu":{"Name":"AMD Ryzen 5 5600X","Load":8,"TempC":45.5,...},...}
```

Quick ways to consume the TCP stream:

```bash
# shell
nc myhost 5556 | jq .Cpu.Load
```

```python
# python
import socket, json
s = socket.create_connection(("myhost", 5556))
for line in s.makefile():
    print(json.loads(line)["Cpu"]["TempC"])
```

The TCP server listens on **all interfaces without authentication** — anyone who can reach the port can read the metrics (including IP and MAC addresses, unless turned off on the Sensors page). Only enable it on networks you trust.

UDP is fire-and-forget. With many drives, fans or adapters a snapshot can exceed ~1470 bytes and is then sent as a fragmented datagram, which ESP-IDF/lwIP drops by default (IP reassembly is off) — use TCP or serial for microcontrollers in that case. TCP clients that stop reading are dropped after a short write timeout so they can never stall publishing. The serial sink reopens the port automatically when the device is re-plugged — on a microcontroller, just read lines and `deserializeJson` each one (at 115200 baud a ~800-byte snapshot takes ~70 ms, fine for 1-second intervals).

## Building from source

Requires the .NET 10 SDK and (for the installer) [Inno Setup 6](https://jrsoftware.org/isinfo.php).

```powershell
# Single-file exe; needs the .NET 10 Desktop Runtime (the installer downloads it if missing)
dotnet publish PcMqttMonitor.csproj -c Release -r win-x64 -p:PublishSingleFile=true -o publish

# Installer (optional)
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer.iss
```

Run with `--console` to see log output in the launching terminal.

## Privacy

No telemetry: sensor data goes only to the outputs you set up. Details in the [privacy policy](PRIVACY.md).

## License

[MIT](LICENSE). Uses [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) (MPL-2.0) and [MQTTnet](https://github.com/dotnet/MQTTnet) (MIT).
