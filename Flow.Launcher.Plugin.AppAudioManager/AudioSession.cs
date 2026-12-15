using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Xml.Linq;
using Microsoft.VisualBasic.Devices;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using Windows.Management.Deployment;

namespace Flow.Launcher.Plugin.AppAudioManager
{
    public class AudioSession : SingleVolumeControl
    {
        private AudioSessionControl _session;
        public override string Name { get; }
        public int ProcessId { get;}
        public string? ProcessFilePath { get; }
        public string IconPath { get; }
        public AudioSessionState State
        {
            get { return _session.State; }
        }
        protected override float RawVolume
        {
            get { return _session.SimpleAudioVolume.Volume; }
            set { _session.SimpleAudioVolume.Volume = value; }
        }

        public override bool IsMuted
        {
            get { return _session.SimpleAudioVolume.Mute; }
            set { _session.SimpleAudioVolume.Mute = value; }
        }

        public AudioSession(AudioSessionControl session, string name, int processId, string? processFilePath, string iconPath)
        {
            _session = session;
            Name = name;
            ProcessId = processId;
            ProcessFilePath = processFilePath;
            IconPath = iconPath;
        }

        public void Dispose()
        {
            _session.Dispose();
        }
    }
}