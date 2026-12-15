namespace Flow.Launcher.Plugin.AppAudioManager
{
    /// <summary>
    /// Something whose volume and mute state can be controlled, e.g. an app or an output device.
    /// </summary>
    public interface IVolumeControl
    {
        string Name { get; }
        string DisplayName { get; }
        bool IsMuted { get; set; }
        void ToggleMute();
        void setVolume(float value);
        void addVolume(float value);
        string GetVolumeString();
    }
}
