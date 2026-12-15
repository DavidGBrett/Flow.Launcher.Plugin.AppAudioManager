using System;
using NAudio.CoreAudioApi;

namespace Flow.Launcher.Plugin.AppAudioManager
{
    public class OutputDevice : IVolumeControl
    {
        private readonly MMDevice _device;

        public string DeviceName { get; }

        // Suffixed so devices are distinct from apps in lists and exact name matching
        public string Name { get; }
        public string DisplayName => DeviceName;
        public bool IsDefault { get; }

        public bool IsMuted
        {
            get { return _device.AudioEndpointVolume.Mute; }
            set { _device.AudioEndpointVolume.Mute = value; }
        }

        public float Volume
        {
            get { return _device.AudioEndpointVolume.MasterVolumeLevelScalar; }
            set
            {
                // clamp value between 0.0 and 1.0
                _device.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(value, 0.0f, 1.0f);
            }
        }

        public OutputDevice(MMDevice device, bool isDefault)
        {
            _device = device;
            DeviceName = device.FriendlyName;
            Name = $"{DeviceName} [Device]";
            IsDefault = isDefault;
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
        }

        public void setVolume(float value)
        {
            Volume = value;
        }

        public void addVolume(float value)
        {
            Volume += value;
        }

        public string GetVolumeString()
        {
            return $"{Math.Round(Volume * 100)}%";
        }
    }
}
