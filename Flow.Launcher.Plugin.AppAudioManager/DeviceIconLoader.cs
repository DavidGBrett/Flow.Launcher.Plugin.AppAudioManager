#nullable enable

using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Flow.Launcher.Plugin.AppAudioManager
{
    internal sealed class DeviceIconLoader
    {
        private readonly IPublicAPI _api;
        private readonly ConcurrentDictionary<string, Lazy<ImageSource?>> _icons = new();

        public DeviceIconLoader(IPublicAPI api)
        {
            _api = api;
        }

        public ImageSource? GetIcon(OutputDevice device)
        {
            string path;
            try
            {
                path = device.IconPath;
            }
            catch (COMException ex)
            {
                _api.LogWarn(nameof(DeviceIconLoader), $"Could not read the icon for {device.DeviceName}: {ex.Message}");
                return null;
            }

            if (string.IsNullOrWhiteSpace(path) || path == "Unknown")
            {
                return null;
            }

            return _icons.GetOrAdd(path, key => new Lazy<ImageSource?>(() => LoadIcon(key))).Value;
        }

        private ImageSource? LoadIcon(string path)
        {
            var resource = Environment.ExpandEnvironmentVariables(path.Trim().TrimStart('@'));
            var index = 0;
            var separator = resource.LastIndexOf(',');
            if (separator >= 0 && int.TryParse(resource.Substring(separator + 1).Trim(), out var resourceIndex))
            {
                index = resourceIndex;
                resource = resource.Substring(0, separator);
            }
            resource = resource.Trim().Trim('"');

            IntPtr icon = IntPtr.Zero;
            try
            {
                if (ExtractIconEx(resource, index, out icon, IntPtr.Zero, 1) != 1 || icon == IntPtr.Zero)
                {
                    _api.LogWarn(nameof(DeviceIconLoader), $"Could not extract device icon from {path}.");
                    return null;
                }

                var image = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                image.Freeze();
                return image;
            }
            // Icon loading is best effort, failures should fall back to the glyph
            catch (Exception ex)
            {
                _api.LogWarn(nameof(DeviceIconLoader), $"Could not load device icon from {path}: {ex.Message}");
                return null;
            }
            finally
            {
                if (icon != IntPtr.Zero)
                {
                    DestroyIcon(icon);
                }
            }
        }

        [DllImport("shell32.dll", EntryPoint = "ExtractIconExW", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern uint ExtractIconEx(string file, int index, out IntPtr largeIcon, IntPtr smallIcon, uint count);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr icon);
    }
}
