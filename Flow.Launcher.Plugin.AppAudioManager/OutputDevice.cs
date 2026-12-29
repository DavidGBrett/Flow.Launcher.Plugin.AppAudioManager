using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace Flow.Launcher.Plugin.AppAudioManager
{
    public class OutputDevice : SingleVolumeControl
    {
        private readonly MMDevice _device;
        private readonly string _deviceId;

        public string DeviceName { get; }
        public string IconPath => _device.IconPath;

        // Suffixed so devices are distinct from apps in lists and exact name matching
        public override string Name { get; }
        public override string DisplayName => DeviceName;
        public bool IsDefault { get; private set; }

        public bool IsActive
        {
            get
            {
                var sessions = _device.AudioSessionManager.Sessions;
                for (int i = 0; i < sessions.Count; i++)
                {
                    using var session = sessions[i];
                    if (session.State == AudioSessionState.AudioSessionStateActive)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public override bool IsMuted
        {
            get { return _device.AudioEndpointVolume.Mute; }
            set { _device.AudioEndpointVolume.Mute = value; }
        }

        protected override float RawVolume
        {
            get { return _device.AudioEndpointVolume.MasterVolumeLevelScalar; }
            set { _device.AudioEndpointVolume.MasterVolumeLevelScalar = value; }
        }

        public OutputDevice(MMDevice device, bool isDefault)
        {
            _device = device;
            _deviceId = device.ID;
            DeviceName = device.FriendlyName;
            Name = $"{DeviceName} [Device]";
            IsDefault = isDefault;
        }

        public void SetAsDefault()
        {
            DefaultAudioDevice.SetDefault(_deviceId);
            IsDefault = true;
        }
    }
}
