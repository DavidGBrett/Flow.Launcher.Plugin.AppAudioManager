<p align="center">
    <img src="Flow.Launcher.Plugin.AppAudioManager\Assets\PluginIcon.png" alt="App Audio Manager Plugin Icon" height="120">
</p>

# App Audio Manager for Flow Launcher

<p align="center">
<a href="https://github.com/DavidGBrett/Flow.Launcher.Plugin.AppAudioManager/releases"><img src="https://img.shields.io/github/downloads/DavidGBrett/Flow.Launcher.Plugin.AppAudioManager/total.svg"></a>
<a href="https://github.com/DavidGBrett/Flow.Launcher.Plugin.AppAudioManager/releases/latest"><img src="https://img.shields.io/github/v/release/DavidGBrett/Flow.Launcher.Plugin.AppAudioManager"></a>
</p>

Control the volume and mute state of individual applications directly from [Flow launcher](https://github.com/Flow-Launcher/Flow.Launcher).

## Usage
- Type ``am`` to list all current audio sessions (grouped by name).
- You can then select one and follow the menu options to change its volume or mute it.
- You can also right-click to get more information about the audio session group.
- Output devices are listed alongside sessions and can be hidden in plugin settings. A device is shown as active when any of its audio sessions has a running stream; this does not necessarily mean sound is audible.
- Select an output device and use the Set as Default Output Device action to change the default playback device.

## Installation

### Plugin Store / Manager
1. Open Flow Launcher
2. Search for ``pm install App Audio Manager by DavidGBrett`` or use the plugin store   
3. Install the plugin

### Manual Debug Install
1. Download this repository
2. Run the file ``debug.ps1``

License
-------
MIT - See LICENSE file for details.