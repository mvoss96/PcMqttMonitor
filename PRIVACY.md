# Privacy Policy

Applies to: PC MQTT Monitor for Windows (`mvoss96.PcMqttMonitor`), version 2.17.0 and later, published by Marcus Voß.
Last updated: 2026-12-31

## Summary

- The app has no telemetry, analytics, advertising or user account. The publisher receives no sensor data, settings or logs.
- Sensor data is sent only to the outputs you set up: an MQTT broker, a UDP target, TCP clients or a serial device.
- The app itself contacts one internet service, GitHub, to check for updates. This check is on by default and can be turned off.

## Data the app reads and sends

Each enabled output receives a snapshot at the publish interval (1 second by default). It can contain:

- **Identity:** computer name, Windows edition and version, time of the reading
- **Hardware:** CPU, GPU and mainboard names, RAM type and speed
- **Readings:** load, temperature, power, voltage, memory use, fan speeds
- **Drives:** drive letter, name, type, and used, free and total space
- **Network:** for each active adapter its name, local IPv4 address, MAC address, and upload and download rate
- **Usage:** uptime and the seconds since the last keyboard or mouse input. The app does not record which keys are pressed.
- **Battery:** charge level and whether mains power is connected

Most values can be turned off on the Sensors page, including the IP and MAC addresses. The computer name, the Windows version and the names of the CPU and GPU are always part of the snapshot.

## Outputs and recipients

You choose the recipients. No sensor data leaves the PC until you have set up an output.

| Output | Default | Recipient |
| --- | --- | --- |
| MQTT | Inactive until you enter a broker address | The broker you enter, and every client allowed to read from it |
| Home Assistant discovery | Off | The same broker. Adds a device description with the computer name, CPU name and app version, and the MAC address unless addresses are turned off |
| UDP | Off | The host and port you enter |
| TCP | Off | Every client that connects to the port |
| Serial | Off | The device on the COM port you select |

If a recipient is run by someone else, such as a hosted MQTT broker, that operator's privacy terms apply to the data it receives.

To stop sending, turn the output off or exit the app.

## Notifications from Home Assistant

When MQTT is set up, the app subscribes to `<topic root>/<computer name>/notify` and shows messages published there as Windows notifications. This is on by default and can be turned off on the Outputs page. The log file records only that a notification arrived, not its title or text. Windows may keep notifications in its notification center. Anyone allowed to publish to this topic can show a notification on the PC.

## Connections to GitHub and Microsoft

- **Update check:** about one minute after the start and then once a day, the app asks the GitHub API for the latest release. GitHub receives your IP address and the app name and version. Turn this off under Settings. GitHub's privacy statement applies: https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement
- **Installer:** if the .NET 10 Desktop Runtime is missing, the installer downloads it from Microsoft, which receives your IP address. Microsoft's privacy statement applies: https://privacy.microsoft.com/privacystatement

## Data stored on the PC

The app stores these files in its installation folder (`C:\Program Files\PcMqttMonitor`):

- `config.json`: all settings, including the MQTT user name and password. The password is encrypted with the Windows Data Protection API (DPAPI), so only the Windows account that runs the app can decrypt it. The other settings are readable by users of the PC. An unreadable settings file is kept as `config.json.bad`.
- `app.log` and `app.log.bak`: status and error messages, including the addresses of configured recipients and of connected TCP clients. A new file is started at 512 KB and one older file is kept.
- `crash.log`: technical details of crashes. It has no size limit.
- `discovery-cache.json`: the list of sensors announced to Home Assistant.

These files are never uploaded.

## Retention and deletion

- **On the PC:** the files stay until you uninstall the app, which deletes them, or until you delete them yourself. Upgrades keep them.
- **On the MQTT broker:** values are published as retained messages, so the broker keeps the last value of each topic after the app stops or is uninstalled. To remove them, delete the retained messages below `<topic root>/<computer name>/`. Turning off the IP and MAC addresses while the app is connected removes the retained addresses of the active adapters. Turning off Home Assistant discovery while connected removes the device description.
- **At other recipients:** how long data is kept, for example in the Home Assistant history, depends on that system. The publisher has no access to it and cannot delete it.

## Security

- **MQTT:** TLS is optional and off by default. Without TLS, the user name, password and sensor data are sent unencrypted.
- **UDP and serial:** data is sent unencrypted.
- **TCP:** the server listens on all network interfaces, without encryption and without authentication. Anyone who can reach the port can read the snapshots, including IP and MAC addresses unless they are turned off. Enable it only on networks you trust.

## Changes and contact

Changes to this policy are published in this file, and its history is visible in the repository. For questions, open an issue at https://github.com/mvoss96/PcMqttMonitor/issues. Issues are public, so do not post passwords or unedited log files.
