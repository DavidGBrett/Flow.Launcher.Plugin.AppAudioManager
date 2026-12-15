using NAudio.CoreAudioApi;

namespace Flow.Launcher.Plugin.AppAudioManager
{
    public class OutputDevice : SingleVolumeControl
    {
        private readonly MMDevice _device;

        public string DeviceName { get; }
        public string IconPath => _device.IconPath;

        // Suffixed so devices are distinct from apps in lists and exact name matching
        public override string Name { get; }
        public override string DisplayName => DeviceName;
        public bool IsDefault { get; }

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
            DeviceName = device.FriendlyName;
            Name = $"{DeviceName} [Device]";
            IsDefault = isDefault;
        }
    }
}
