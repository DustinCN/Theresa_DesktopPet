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
        public event Action<Mode> SelectMode;
        public event Action<int> ResizePet;
        public event Action<bool> SetPin, SetPass, SetGravity;
        public event Action ToggleVisible, Quit, OpenChat;

        T Find<T>(string name) where T : FrameworkElement
        {
            return (T)panel.FindName(name);
        }

        public PetMenu(Artwork artwork, Companion pet, bool pinned, bool pass, bool visible)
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

        void BindArc(string name, bool selected, Action action)
        {
            var button = (Button)arc.FindName(name);
            if (selected) button.Tag = "On";
            button.Click += delegate { Close(); action(); };
        }

        public void SyncZoom(int value)
        {
            zoom.Value = value;
            reset.Content = value + "%";
        }

        public void Place(Point mouse, Rect area, bool fromTray)
        {
            pointer = mouse;
            workArea = area;
            if (fromTray) { PlacePanel(true); return; }
            Content = arc;
            double offset = companion.Radius * .86;
            bool mirror = companion.X - offset - arc.Width < area.Left;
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
            Left = mirror ? companion.X + offset : companion.X - offset - arc.Width;
            Top = Companion.Limit(companion.Y - companion.Height / 2 - arc.Height / 2, area.Top, area.Bottom - arc.Height);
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
