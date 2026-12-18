using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace Theresa
{
    sealed class PetMenu : Window
    {
        readonly FrameworkElement panel;
        readonly Slider zoom;
        readonly Button reset;
        public event Action<Mode> SelectMode;
        public event Action<int> ResizePet;
        public event Action<bool> SetPin, SetPass;
        public event Action ToggleVisible, Quit;

        T Find<T>(string name) where T : FrameworkElement
        {
            return (T)panel.FindName(name);
        }

        public PetMenu(Artwork artwork, Companion pet, bool pinned, bool pass, bool visible)
        {
            Title = "特蕾西娅 · 菜单";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            AllowsTransparency = true;
            WindowStartupLocation = WindowStartupLocation.Manual;
            SizeToContent = SizeToContent.WidthAndHeight;
            Background = Brushes.Transparent;
            using (var data = Artwork.Resource("Menu.xaml")) {
                Content = panel = (FrameworkElement)XamlReader.Load(data);
            }
            Find<Image>("Portrait").Source = artwork.Portrait;
            foreach (Mode mode in Enum.GetValues(typeof(Mode))) {
                RadioButton choice = Find<RadioButton>(mode.ToString());
                choice.IsChecked = mode == pet.Mode;
                choice.Click += delegate {
                    SelectMode(mode);
                    Close();
                };
            }
            zoom = Find<Slider>("Zoom");
            reset = Find<Button>("Reset");
            zoom.Minimum = Companion.MinZoom;
            zoom.Maximum = Companion.MaxZoom;
            SyncZoom(pet.Zoom);
            zoom.ValueChanged += delegate {
                int value = (int)Math.Round(zoom.Value);
                reset.Content = value + "%";
                ResizePet(value);
            };
            reset.Click += delegate { zoom.Value = 100; };

            var pin = Find<CheckBox>("Pin");
            pin.IsChecked = pinned;
            pin.Click += delegate { SetPin(pin.IsChecked == true); };
            var clickThrough = Find<CheckBox>("Pass");
            var hint = Find<TextBlock>("Hint");
            clickThrough.IsChecked = pass;
            hint.Visibility = pass ? Visibility.Visible : Visibility.Collapsed;
            clickThrough.Click += delegate {
                bool enabled = clickThrough.IsChecked == true;
                hint.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
                SetPass(enabled);
            };

            var hide = Find<Button>("HidePet");
            if (!visible) hide.Content = "显示桌宠";
            hide.Click += delegate { Close(); ToggleVisible(); };
            Find<Button>("Quit").Click += delegate { Close(); Quit(); };
            Deactivated += delegate {
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate {
                    if (IsVisible && !IsActive) Close();
                }));
            };
            PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.Key == Key.Escape) Close();
            };
        }

        public void SyncZoom(int value)
        {
            zoom.Value = value;
            reset.Content = value + "%";
        }

        public void Place(Point mouse, Rect area, Companion pet, bool fromTray)
        {
            panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double w = panel.DesiredSize.Width, h = panel.DesiredSize.Height;
            double x = mouse.X - w / 2, y = mouse.Y - h;
            if (!fromTray) {
                x = pet.X + pet.Radius + w <= area.Right
                    ? pet.X + pet.Radius - 7 : pet.X - pet.Radius - w + 7;
                y = pet.Y - pet.Height / 2 - h / 2;
            }
            Left = Companion.Limit(x, area.Left, area.Right - w);
            Top = Companion.Limit(y, area.Top, area.Bottom - h - 24);
        }
    }
}
