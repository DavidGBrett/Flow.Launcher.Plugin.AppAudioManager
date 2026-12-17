using System;

namespace Flow.Launcher.Plugin.AppAudioManager
{
    /// <summary>
    /// Shared volume behaviour for items wrapping a single audio control (a session or a device).
    /// </summary>
    public abstract class SingleVolumeControl : IVolumeControl
    {
        public abstract string Name { get; }
        public virtual string DisplayName => Name;
        public abstract bool IsMuted { get; set; }

        protected abstract float RawVolume { get; set; }

        public float Volume
        {
            get { return RawVolume; }
            set { RawVolume = Math.Clamp(value, 0.0f, 1.0f); }
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
        }

        public void SetVolume(float value)
        {
            Volume = value;
        }

        public void AddVolume(float value)
        {
            Volume += value;
        }

        public string GetVolumeString()
        {
            return $"{Math.Round(Volume * 100)}%";
        }
    }
}
