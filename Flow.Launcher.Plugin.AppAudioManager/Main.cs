using System;
using System.Collections.Generic;
using Flow.Launcher.Plugin;
using NAudio.CoreAudioApi;
using System.Diagnostics;
using System.Windows.Forms.Design.Behavior;
using Microsoft.VisualBasic.Devices;
using NAudio.CoreAudioApi.Interfaces;
using System.Configuration;
using System.Linq;
using System.Windows.Controls;

namespace Flow.Launcher.Plugin.AppAudioManager
{
    public class AppAudioManager : IPlugin, IContextMenu, ISettingProvider, ISavable
    {
        private PluginInitContext _context;

        private MMDeviceEnumerator deviceEnumerator;

        private DeviceIconLoader deviceIconLoader;

        private IVolumeControl selectedVolumeControl;

        private Settings _settings;

        public void Init(PluginInitContext context)
        {
            _context = context;

            _settings = context.API.LoadSettingJsonStorage<Settings>();

            deviceEnumerator = new MMDeviceEnumerator();
            deviceIconLoader = new DeviceIconLoader(context.API);

            selectedVolumeControl = null;

        }

        public Control CreateSettingPanel()
        {
            return new SettingsControl(_settings);
        }

        public void Save()
        {
            _context.API.SaveSettingJsonStorage<Settings>();
        }

        public List<Result> Query(Query query)
        {
            if (query.Search.Contains(">"))
            {
                return QuerySelectedVolumeControlOptions(query.Search);
            }

            return QueryVolumeControls(query.Search);
        }

        private List<Result> QuerySelectedVolumeControlOptions(string querySearch)
        {
            var selectedControl = GetSelectedVolumeControl(querySearch);

            if (selectedControl is null)
            {
                return new List<Result>();
            }

            var actionOptions = GetActionOptions(
                querySearch: querySearch,
                volumeControl: selectedControl
            );

            return GetActionOptionResults(
                actionOptions: actionOptions,
                querySearch: querySearch
            );
        }

        private IVolumeControl GetSelectedVolumeControl(string querySearch)
        {
            if (selectedVolumeControl is not null)
            {
                return selectedVolumeControl;
            }

            // The user typed the > manually, so try to use an exact match if possible
            var selectedControlName = querySearch.Split(">")[0].Trim();

            var activeOutputDeviceEndpoints = GetActiveOutputDeviceEndpoints();

            // check which sessions and devices exactly match the name
            var exactMatches = GetOutputDevices(activeOutputDeviceEndpoints, filter: selectedControlName)
                .Cast<IVolumeControl>()
                .Concat(GetAudioSessionGroups(activeOutputDeviceEndpoints, filter: selectedControlName))
                .Where((control)=>control.Name.Equals(selectedControlName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var hasSingleExactMatch = exactMatches.Count == 1;

            return hasSingleExactMatch ? exactMatches[0] : null;
        }

        private List<Result> QueryVolumeControls(string querySearch)
        {
            selectedVolumeControl = null;

            var results = new List<Result>();
            var activeOutputDeviceEndpoints = GetActiveOutputDeviceEndpoints();

            foreach (var device in GetOutputDevices(activeOutputDeviceEndpoints, filter: querySearch))
            {
                var icon = deviceIconLoader.GetIcon(device);

                var activityState = device.IsActive ? "Active" : "Inactive";
                var defaultState = device.IsDefault ? "Default | " : string.Empty;
                var subtitle = $"{activityState} | {defaultState}Volume: {device.GetVolumeString()} | Muted: {device.IsMuted}";

                results.Add(new Result{
                    Title = device.Name,
                    SubTitle = subtitle,
                    Icon = icon is null ? null : () => icon,
                    Glyph = icon is null ? new GlyphInfo("Segoe MDL2 Assets", "\uE767") : null,
                    ContextData = device,
                    Score = scoreDevice(device),
                    Action = _ =>
                    {
                        selectedVolumeControl = device;
                        _context.API.ChangeQuery($"{_context.CurrentPluginMetadata.ActionKeyword} {device.Name} >");
                        return false;
                    }
                });
            }

            var audioSessionGroups = GetAudioSessionGroups(activeOutputDeviceEndpoints, filter: querySearch);

            foreach (var sessionGroup in audioSessionGroups)
            {
                string sessionState = sessionGroup.State switch
                {
                    AudioSessionState.AudioSessionStateActive => "Active",
                    AudioSessionState.AudioSessionStateInactive => "Inactive",
                    AudioSessionState.AudioSessionStateExpired => "Expired",
                    _ => "Unknown"
                };

                results.Add(new Result{
                    Title = sessionGroup.Name,
                    SubTitle = $"{sessionState} | Volume: {sessionGroup.GetVolumeString()} | Muted: {sessionGroup.IsMuted}",
                    IcoPath = sessionGroup.IconPath,
                    ContextData = sessionGroup,
                    Score = scoreSessionGroup(sessionGroup),
                    Action = _ =>
                    {
                        selectedVolumeControl = sessionGroup;
                        _context.API.ChangeQuery($"{_context.CurrentPluginMetadata.ActionKeyword} {sessionGroup.Name} >");
                        return false;
                    }
                });
            }

            return results;
        }

        private List<MMDevice> GetActiveOutputDeviceEndpoints()
        {
            return deviceEnumerator
                .EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)
                .ToList();
        }

        private List<OutputDevice> GetOutputDevices(List<MMDevice> activeOutputDeviceEndpoints, string filter)
        {
            if (!_settings.ShowOutputDevices) return new List<OutputDevice>();

            string defaultDeviceId = null;
            try
            {
                using var defaultDevice = deviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
                defaultDeviceId = defaultDevice.ID;
            }
            catch (System.Runtime.InteropServices.COMException)
            {
                // no default device, nothing is marked as default
            }

            return activeOutputDeviceEndpoints
                .Select((d)=>new OutputDevice(d, isDefault: d.ID == defaultDeviceId))
                .Where((d)=>string.IsNullOrEmpty(filter) || d.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        private int scoreDevice(OutputDevice device)
        {
            var score = 0;

            if (device.IsActive) score += 25;
            if (device.IsDefault) score += 15;
            if (device.IsMuted) score += 20;
            if (device.Volume != 1) score += 10;

            return score;
        }

        private List<AudioSessionGroup> GetAudioSessionGroups(List<MMDevice> activeOutputDeviceEndpoints, string filter)
        {
            var audioSessionFactory = new AudioSessionFactory();

            Dictionary<string, AudioSessionGroup> audioSessionGroups = new Dictionary<string, AudioSessionGroup>();

            foreach (var device in activeOutputDeviceEndpoints)
            {

                var sessions = device.AudioSessionManager.Sessions;

                for (int i = 0; i < sessions.Count; i++)
                {
                    
                    var sessionInfo = audioSessionFactory.create(sessions[i]);

                    // skip sessions without a name matching the search query
                    if (!string.IsNullOrEmpty(filter) &&
                        !sessionInfo.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    AudioSessionGroup sessionGroup;

                    if (audioSessionGroups.ContainsKey(sessionInfo.Name))
                    {
                        audioSessionGroups[sessionInfo.Name].AudioSessions.Add(sessionInfo);
                        continue;
                    }
                    else
                    {
                        sessionGroup = new AudioSessionGroup(sessionInfo);
                        audioSessionGroups.Add(sessionInfo.Name, sessionGroup);
                    }
                }
            }

            return audioSessionGroups.Values.ToList();
        }

        private int scoreSessionGroup(AudioSessionGroup audioSessionGroup)
        {
            var score = 0;

            // prioritize active state, ie playing audio
            if (audioSessionGroup.State == AudioSessionState.AudioSessionStateActive)
            {
                score += 50;
            }

            // prioritise muted
            if (audioSessionGroup.IsMuted)
            {
                score += 20;
            }

            // prioritise any group where a session is not at max volume
            if (audioSessionGroup.AudioSessions.Any((s)=>s.Volume != 1))
            {
                score += 10;
            }

            return score;
        }

        public float ParseVolumeQuery(string querySearch, string keyword, float defaultVolume=0.05f)
        {
            // split the query at the keyword to isolate the volume part
            string[] parts = querySearch.Split(new[] { keyword }, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length <= 1)  return defaultVolume;

            // Try to parse the volume part after the keyword
            bool successfulParse = float.TryParse(
                parts[1].Trim().TrimEnd('%'), out float parsedVolume);

            if (! successfulParse) return defaultVolume;

            return parsedVolume / 100f;
        }

        public List<ActionOption> GetActionOptions(string querySearch, IVolumeControl volumeControl)
        {
            List<ActionOption> actionOptions = new List<ActionOption>();
            
            // Toggle Mute Action
            actionOptions.Add(new ActionOption(
                Names: new List<string> { "Toggle Mute", "Unmute" },
                CreateResult: () => new Result
                {
                    Title = "Toggle Mute",
                    Glyph = new GlyphInfo("sans-serif", "🔇"),
                    SubTitle = $"Current mute status: {volumeControl.IsMuted}",
                    Action = _ =>
                    {
                        volumeControl.ToggleMute();

                        _context.API.ReQuery();
                        return true;
                    }
                }
            ));

            // Increase Volume Action
            actionOptions.Add(new ActionOption(
                Names: new List<string> { "Increase Volume", "+" },
                CreateResult: () => new Result
                {
                    Title = "Increase Volume",
                    Glyph = new GlyphInfo("sans-serif", "＋"),
                    SubTitle = $"Current volume: {volumeControl.GetVolumeString()}",
                    Action = _ =>
                    {
                        _context.API.ChangeQuery($"{_context.CurrentPluginMetadata.ActionKeyword} {volumeControl.Name} > vol+ ");
                        return false;
                    }
                },
                SubOptionKeyword: " vol+",
                GetSubOptions: ()=>new List<ActionOption>(){new ActionOption(
                    Names: new List<string> {},
                    CreateResult: () =>
                    {
                        float increaseAmount = ParseVolumeQuery(
                            querySearch: querySearch,
                            keyword: " vol+",
                            defaultVolume: 0.05f
                        );

                        return new Result
                        {
                            Title = $"Increase Volume by {Math.Round(increaseAmount * 100)}%",
                            Glyph = new GlyphInfo("sans-serif", "＋"),
                            SubTitle = $"Current volume: {volumeControl.GetVolumeString()}",
                            Action = _ =>
                            {
                                volumeControl.AddVolume(increaseAmount);

                                _context.API.ReQuery();
                                return true;
                            }
                        };
                    })
                }
            ));

            // Decrease Volume Action
            actionOptions.Add(new ActionOption(
                Names: new List<string> { "Decrease Volume", "-" },
                CreateResult: () => new Result
                {
                    Title = "Decrease Volume",
                    Glyph = new GlyphInfo("sans-serif", "－"),
                    SubTitle = $"Current volume: {volumeControl.GetVolumeString()}",
                    Action = _ =>
                    {
                        _context.API.ChangeQuery($"{_context.CurrentPluginMetadata.ActionKeyword} {volumeControl.Name} > vol- ");
                        return false;
                    }
                },
                SubOptionKeyword: " vol-",
                GetSubOptions: ()=>new List<ActionOption>(){new ActionOption(
                    Names: new List<string> {},
                    CreateResult: () =>
                    {
                        float decreaseAmount = ParseVolumeQuery(
                            querySearch: querySearch,
                            keyword: " vol-",
                            defaultVolume: 0.05f
                        );

                        return new Result
                        {
                            Title = $"Decrease Volume by {Math.Round(decreaseAmount * 100)}%",
                            Glyph = new GlyphInfo("sans-serif", "－"),
                            SubTitle = $"Current volume: {volumeControl.GetVolumeString()}",
                            Action = _ =>
                            {
                                volumeControl.AddVolume(-decreaseAmount);

                                _context.API.ReQuery();
                                return true;
                            }
                        };
                    })
                }
            ));

            // Set Specific Volume Action
            actionOptions.Add(new ActionOption(
                Names: new List<string> { "Set Volume", "=" },
                CreateResult: () => new Result
                {
                    Title = "Set Volume",
                    Glyph = new GlyphInfo("sans-serif", "＝"),
                    SubTitle = $"Current volume: {volumeControl.GetVolumeString()}",
                    Action = _ =>
                    {
                        _context.API.ChangeQuery($"{_context.CurrentPluginMetadata.ActionKeyword} {volumeControl.Name} > vol= ");
                        return false;
                    }
                },
                SubOptionKeyword: " vol=",
                GetSubOptions: ()=>new List<ActionOption>(){new ActionOption(
                    Names: new List<string> {},
                    CreateResult: () =>
                    {
                        float targetVolume = ParseVolumeQuery(
                            querySearch: querySearch,
                            keyword: " vol=",
                            defaultVolume: 0.5f
                        );

                        return new Result
                        {
                            Title = $"Set Volume to {Math.Round(targetVolume * 100)}%",
                            Glyph = new GlyphInfo("sans-serif", "＝"),
                            SubTitle = $"Current volume: {volumeControl.GetVolumeString()}",
                            Action = _ =>
                            {
                                volumeControl.SetVolume(targetVolume);

                                _context.API.ReQuery();
                                return true;
                            }
                        };
                    })
                }
            ));

            // Set as Default Output Device Action
            if (volumeControl is OutputDevice outputDevice)
            {
                actionOptions.Add(new ActionOption(
                    Names: new List<string> { "Set as Default Output Device", "Default" },
                    CreateResult: () => new Result
                    {
                        Title = outputDevice.IsDefault
                            ? "Default Output Device"
                            : "Set as Default Output Device",
                        Glyph = new GlyphInfo("Segoe MDL2 Assets", outputDevice.IsDefault ? "\uE735" : "\uE734"),
                        Action = _ =>
                        {
                            if (outputDevice.IsDefault)
                            {
                                return false;
                            }

                            outputDevice.SetAsDefault();

                            _context.API.ReQuery();
                            return true;
                        }
                    }
                ));
            }
            
            return actionOptions;
        }

        public List<Result> GetActionOptionResults(List<ActionOption> actionOptions, string querySearch)
        {
            var results = new List<Result>();

            string optionFilter = querySearch.Split(">")[1].Trim().ToLower();

            foreach (var actionOption in actionOptions)
            {
                // check if we match the suboptionkeyword for this option
                if (
                    !string.IsNullOrEmpty(actionOption.SubOptionKeyword) 
                    && querySearch.Contains(actionOption.SubOptionKeyword)
                ){
                    // go through each suboption and get their results
                    var subActionResults = new List<Result>();
                    foreach (var subAction in actionOption.GetSubOptions())
                    {
                        subActionResults.Add(subAction.CreateResult());
                    }
                    return subActionResults;
                }

                // otherwise check if one of the options names matches the current search filter
                else if (actionOption.Names.Any((name)=>name.ToLower().Contains(optionFilter)))
                {
                    results.Add(actionOption.CreateResult());
                }
            }

            return results;
        }

        public List<Result> LoadContextMenus(Result selectedResult)
        {
            var results = new List<Result>();
            var control = (IVolumeControl)selectedResult.ContextData;
            var name = control.DisplayName;

            results.Add( new Result
            {
                Title = "Copy Name to Clipboard",
                SubTitle = name,
                Glyph = new GlyphInfo("sans-serif", "Ｎ"),
                Action = _ =>
                {
                    _context.API.CopyToClipboard(name);
                    return true;
                }
            });

            if (control is not AudioSessionGroup session)
            {
                return results;
            }

            var processIDs = session.GetUniqueProcessIds();
            string processIDString = string.Join(",",processIDs);
            results.Add( new Result
            {
                Title = processIDs.Count == 1 ?
                "Copy Process ID to Clipboard"
                : "Copy Process IDs to Clipboard",
                SubTitle = processIDString,
                Glyph = new GlyphInfo("sans-serif", "ID"),
                Action = _ =>
                {
                    _context.API.CopyToClipboard(processIDString);
                    return true;
                }
            });


            var processPaths = session.GetUniqueProcessFilePaths();
            string processPathString = string.Join(",",processPaths);
            results.Add( new Result
            {
                Title = processPaths.Count == 1 ?
                "Copy Process Path to Clipboard"
                : "Copy Paths of Grouped Processes to Clipboard",
                SubTitle = processPathString,
                Glyph = new GlyphInfo("sans-serif", " \\"),
                Action = _ =>
                {
                    _context.API.CopyToClipboard(processPathString);
                    return true;
                }
            });

            return results;
        }
    }
}