using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Theresa
{
    sealed class PetMenu : Window
    {
        readonly FrameworkElement panel;
        readonly Canvas arc;
        Rect workArea;
        Point pointer;
        readonly Companion companion;
        readonly Slider zoom;
        readonly Button reset;
        bool? mirrored;
        bool syncingZoom;
        public event Action<Mode> SelectMode;
        public event Action<int> ResizePet;
        public event Action<bool> SetPin, SetPass, SetGravity;
        public event Action ToggleVisible, Quit, OpenChat;

        T Find<T>(string name) where T : FrameworkElement
        {
            return (T)panel.FindName(name);
        }

        public PetMenu(Artwork artwork, Companion pet, bool pinned, bool pass, bool visible,
                       StartupShortcut startup = null)
        {
            companion = pet;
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
            using (var data = Artwork.Resource("Arc.xaml")) {
                arc = (Canvas)XamlReader.Load(data);
            }
            bool walking = pet.Mode == Mode.Walk, sleeping = pet.Mode == Mode.Sleep;
            if (walking) ((TextBlock)arc.FindName("WalkTitle")).Text = "停下";
            if (sleeping) ((TextBlock)arc.FindName("SleepTitle")).Text = "唤醒";
            BindArc("ArcWalk", walking, delegate { SelectMode(walking ? Mode.Stay : Mode.Walk); });
            BindArc("ArcSleep", sleeping, delegate { SelectMode(sleeping ? Mode.Stay : Mode.Sleep); });
            BindArc("ArcGravity", pet.Gravity, delegate { SetGravity(!pet.Gravity); });
            ((Button)arc.FindName("ArcGravity")).ToolTip = pet.Gravity ? "关闭重力" : "开启重力，松手后会下落";
            BindArc("Chat", false, delegate { OpenChat(); });
            ((Button)arc.FindName("More")).Click += delegate { PlacePanel(false); };
            Find<Button>("OpenChat").Click += delegate { Close(); OpenChat(); };
            var gravity = Find<CheckBox>("Gravity");
            gravity.IsChecked = pet.Gravity;
            gravity.Click += delegate { SetGravity(gravity.IsChecked == true); };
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
                if (!syncingZoom) ResizePet(value);
            };
            arc.PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e) {
                zoom.Value = companion.Zoom + Math.Sign(e.Delta) * 10;
                e.Handled = true;
            };
            reset.Click += delegate { zoom.Value = 100; };
            BindStartup(startup ?? new StartupShortcut());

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

        void BindStartup(StartupShortcut startup)
        {
            var toggle = Find<CheckBox>("AutoStart");
            var error = Find<TextBlock>("StartupError");
            try {
                toggle.IsChecked = startup.Enabled;
            } catch (Exception) {
                toggle.IsEnabled = false;
                error.Text = "无法读取启动项，请检查 Windows 启动文件夹。";
                error.Visibility = Visibility.Visible;
            }
            toggle.Click += delegate {
                bool enable = toggle.IsChecked == true;
                try {
                    startup.Enabled = enable;
                    error.Visibility = Visibility.Collapsed;
                } catch (Exception) {
                    toggle.IsChecked = !enable;
                    error.Text = "无法修改启动项，请检查启动文件夹权限或同名快捷方式。";
                    error.Visibility = Visibility.Visible;
                }
            };
        }

        void BindArc(string name, bool selected, Action action)
        {
            var button = (Button)arc.FindName(name);
            if (selected) button.Tag = "On";
            button.Click += delegate { Close(); action(); };
        }

        public void SyncZoom(int value)
        {
            syncingZoom = true;
            try { zoom.Value = value; }
            finally { syncingZoom = false; }
            reset.Content = value + "%";
        }

        public void Place(Point mouse, Rect area, bool fromTray)
        {
            pointer = mouse;
            workArea = area;
            if (fromTray) { PlacePanel(true); return; }
            Content = arc;
            RefreshArc();
        }

        public void RefreshArc()
        {
            if (Content != arc) return;
            var area = workArea = companion.Area;
            double offset = companion.Radius * .86;
            double spaceLeft = companion.X - offset - area.Left;
            double spaceRight = area.Right - companion.X - offset;
            // LayoutTransform scales the window and its clickable area together.
            double room = Math.Max(spaceLeft, spaceRight);
            double scale = Math.Min(companion.Zoom / 100.0, area.Height / arc.Height);
            if (room > 0) scale = Math.Min(scale, room / arc.Width);
            double width = arc.Width * scale, height = arc.Height * scale;
            arc.LayoutTransform = new ScaleTransform(scale, scale);
            bool mirror = spaceLeft < width - .001;
            double x = mirror ? companion.X + offset : companion.X - offset - width;
            Left = Companion.Limit(x, area.Left, area.Right - width);
            Top = Companion.Limit(companion.Y - (companion.Height + height) / 2, area.Top, area.Bottom - height);
            if (mirrored == mirror) return;
            mirrored = mirror;
            ((Canvas)arc.FindName("Orbit")).RenderTransform = new ScaleTransform(mirror ? -1 : 1, 1);
            foreach (var child in arc.Children) {
                var b = child as Button;
                if (b == null) continue;
                double left = (double)b.GetAnimationBaseValue(Canvas.LeftProperty);
                if (mirror) left = arc.Width - b.Width - left;
                b.BeginAnimation(Canvas.LeftProperty, new DoubleAnimation(
                    left + (mirror ? -12 : 12), left, TimeSpan.FromMilliseconds(170)) {
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                });
            }
        }

        void PlacePanel(bool fromTray)
        {
            Content = panel;
            var pet = companion;
            var area = workArea;
            var mouse = pointer;
            panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double w = panel.DesiredSize.Width, h = panel.DesiredSize.Height;
            double x = mouse.X - w / 2, y = mouse.Y - h;
            if (!fromTray) {
                x = pet.X - pet.Radius - w >= area.Left
                    ? pet.X - pet.Radius - w + 7 : pet.X + pet.Radius - 7;
                y = pet.Y - pet.Height / 2 - h / 2;
            }
            Left = Companion.Limit(x, area.Left, area.Right - w);
            Top = Companion.Limit(y, area.Top, area.Bottom - h - 24);
        }
    }
}
