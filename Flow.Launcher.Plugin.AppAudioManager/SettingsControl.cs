using System.Windows;
using System.Windows.Controls;

namespace Flow.Launcher.Plugin.AppAudioManager
{
    public class SettingsControl : UserControl
    {
        public SettingsControl(Settings settings)
        {
            var panel = new StackPanel
            {
                Margin = FindMargin("SettingPanelMargin", new Thickness(70, 13.5, 18, 13.5))
            };

            var showDevices = new CheckBox
            {
                Content = "Show output devices (e.g. Speakers/Headphones)",
                IsChecked = settings.ShowOutputDevices,
                Margin = FindMargin("SettingPanelItemTopBottomMargin", new Thickness(0, 4.5, 0, 4.5))
            };

            showDevices.Checked += (_, _) => settings.ShowOutputDevices = true;
            showDevices.Unchecked += (_, _) => settings.ShowOutputDevices = false;

            panel.Children.Add(showDevices);
            Content = panel;
        }

        private static Thickness FindMargin(string resourceKey, Thickness fallback)
        {
            return Application.Current?.TryFindResource(resourceKey) is Thickness margin ? margin : fallback;
        }
    }
}
