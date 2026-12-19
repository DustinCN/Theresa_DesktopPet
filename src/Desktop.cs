using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

[assembly: AssemblyTitle("特蕾西娅")]
[assembly: AssemblyProduct("特蕾西娅 · 桌面陪伴")]
[assembly: AssemblyVersion("1.1.2.0")]

namespace Theresa
{
    static class Program
    {
        [STAThread]
        public static void Main()
        {
            bool created;
            using (var restore = new EventWaitHandle(false, EventResetMode.AutoReset,
                @"Local\Theresa.DesktopPet.19fbd642", out created)) {
                if (!created) {
                    restore.Set();
                    return;
                }
                // The pet is a small 2D surface. Avoid keeping display drivers
                // and a GPU context resident for a single animated sprite.
                RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
                var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
                var pet = new DesktopPet();
                var listener = ThreadPool.RegisterWaitForSingleObject(restore, delegate {
                    app.Dispatcher.BeginInvoke(new Action(pet.Restore));
                }, null, Timeout.Infinite, false);
                try { app.Run(pet); }
                finally { listener.Unregister(null); }
            }
        }
    }

    sealed class DesktopPet : Window
    {
        const int ExtendedStyle = -20, ToolWindow = 0x80, NoActivate = 0x08000000, Transparent = 0x20;
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hwnd, int index, int style);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr handle);
        readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background);
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Artwork art = new Artwork();
        readonly string settingsFile;
        readonly WindowInteropHelper native;
        Companion pet;
        PetView view;
        PetMenu menu;
        ChatWindow chat;
        Forms.NotifyIcon tray;
        Drawing.Icon trayIcon;
        double dpi, last;
        bool pressed, pass, disposed, dirty;
        Point start, origin;

        internal DesktopPet(string settingsPath = null)
        {
            settingsFile = settingsPath ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                        "TheresaDesktopPet", "settings.txt");
            Title = "特蕾西娅";
            Width = Height = 1;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Background = Brushes.Transparent;
            Topmost = true;
            Cursor = Cursors.Hand;
            native = new WindowInteropHelper(this);
            SourceInitialized += Initialize;
            MouseLeftButtonDown += Press;
            MouseMove += Drag;
            MouseLeftButtonUp += Release;
            LostMouseCapture += delegate { if (pressed) FinishDrag(); };
            MouseRightButtonUp += delegate {
                if (pressed) return;
                if (menu != null && menu.IsRing) menu.Close();
                else ShowMenu(false);
            };
            MouseWheel += delegate(object sender, MouseWheelEventArgs e) {
                if (pressed || e.Delta == 0) return;
                ResizePet(pet.Zoom + Math.Sign(e.Delta) * 10);
            };
            timer.Tick += Tick;
            Closed += Cleanup;
        }

        void Initialize(object sender, EventArgs e)
        {
            dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
            SetPass(false);
            pet = new Companion(WorkArea(Forms.Screen.PrimaryScreen), 100);
            LoadPosition();
            view = new PetView(pet, art);
            Content = view;
            SyncWindow();
            pet.Welcome(DateTime.Now.Hour);
            trayIcon = Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            tray = new Forms.NotifyIcon {
                Icon = trayIcon, Text = "特蕾西娅 · 双击显示并恢复交互，右键打开菜单", Visible = true
            };
            tray.MouseUp += delegate(object o, Forms.MouseEventArgs args) {
                if (args.Button == Forms.MouseButtons.Right) ShowMenu(true);
            };
            tray.MouseDoubleClick += delegate(object o, Forms.MouseEventArgs args) {
                if (args.Button == Forms.MouseButtons.Left) Restore();
            };
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += ScreensChanged;
            SystemParameters.StaticPropertyChanged += WorkAreaChanged;
            StartClock();
        }

        Rect WorkArea(Forms.Screen screen)
        {
            Drawing.Rectangle r = screen.WorkingArea;
            return new Rect(r.X / dpi, r.Y / dpi, r.Width / dpi, r.Height / dpi);
        }

        Rect AreaAt(Point point)
        {
            return WorkArea(Forms.Screen.FromPoint(new Drawing.Point(
                (int)Math.Round(point.X * dpi), (int)Math.Round(point.Y * dpi))));
        }

        Point Pointer()
        {
            Drawing.Point point = Forms.Cursor.Position;
            return new Point(point.X / dpi, point.Y / dpi);
        }

        void ScreensChanged(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(delegate {
                if (disposed) return;
                dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
                pet.MoveTo(pet.X, pet.Y, AreaAt(new Point(pet.X, pet.Y)));
                if (pet.Gravity) pet.SetGravity(true);
                SyncWindow();
                dirty = true;
            }));
        }

        void WorkAreaChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "WorkArea") ScreensChanged(sender, e);
        }

        void SetPass(bool enabled)
        {
            pass = enabled;
            int flags = GetWindowLong(native.Handle, ExtendedStyle) | ToolWindow | NoActivate;
            SetWindowLong(native.Handle, ExtendedStyle, enabled ? flags | Transparent : flags & ~Transparent);
            if (enabled && pet != null) pet.Say("双击托盘图标，就能再摸摸我。", 4.5);
        }

        void StartClock()
        {
            last = clock.Elapsed.TotalSeconds;
            timer.Interval = TimeSpan.FromMilliseconds(32);
            timer.Start();
        }

        void Tick(object sender, EventArgs e)
        {
            double now = clock.Elapsed.TotalSeconds;
            double dt = now - last;
            last = now;
            if (pet.Falling && menu != null && menu.IsRing) return;
            double before = pet.X, beforeY = pet.Y;
            pet.Advance(dt, pressed || menu != null || IsMouseOver || (chat != null && chat.IsVisible));
            if (before != pet.X || beforeY != pet.Y) {
                if (beforeY != pet.Y) SyncWindow();
                else UpdatePosition();
                dirty = true;
            }
            view.InvalidateVisual();
            double interval = pet.Falling ? 15 : pet.Walking || pet.Pose != ActionPose.None || pet.Voice != null ? 32 :
                pet.Asleep ? 80 : 65;
            if (timer.Interval.TotalMilliseconds != interval) timer.Interval = TimeSpan.FromMilliseconds(interval);
        }

        void SyncWindow()
        {
            view.SetSize();
            Width = view.Width;
            Height = view.Height;
            if (menu != null && menu.IsRing) menu.RefreshArc();
            else UpdatePosition();
            view.InvalidateVisual();
        }

        void UpdatePosition()
        {
            // Only the visual moves away from an edge. Gravity and saved
            // coordinates continue to use the original point at her feet.
            bool ring = menu != null && menu.IsRing;
            view.RingHeight = ring ? menu.RingPetHeight : 0;
            double x = ring ? menu.RingCenter.X : pet.X;
            double y = ring ? menu.RingCenter.Y + pet.Height / 2 : pet.Y;
            Left = Math.Round((x - view.AnchorX) * dpi) / dpi;
            Top = Math.Round((y - view.AnchorY) * dpi) / dpi;
        }

        void ResizePet(int zoom)
        {
            pet.SetZoom(zoom);
            if (menu != null) menu.SyncZoom(pet.Zoom);
            SyncWindow();
            dirty = true;
        }

        void Press(object sender, MouseButtonEventArgs e)
        {
            if (menu != null) { menu.Close(); return; }
            start = Pointer();
            origin = new Point(pet.X, pet.Y);
            pressed = CaptureMouse();
            if (pressed && pet.Falling) {
                pet.Lift();
                Cursor = Cursors.SizeAll;
                view.InvalidateVisual();
            }
            e.Handled = true;
        }

        void Drag(object sender, MouseEventArgs e)
        {
            if (!pressed) return;
            Point mouse = Pointer();
            Vector delta = mouse - start;
            if (pet.Pose != ActionPose.Held) {
                if (delta.Length < 4) return;
                pet.Lift();
                Cursor = Cursors.SizeAll;
            }
            pet.MoveTo(origin.X + delta.X, origin.Y + delta.Y, AreaAt(mouse));
            SyncWindow();
        }

        void FinishDrag()
        {
            pressed = false;
            if (IsMouseCaptured) ReleaseMouseCapture();
            Cursor = Cursors.Hand;
            if (pet.Pose == ActionPose.Held) {
                pet.Release();
                SyncWindow();
                dirty = true;
            }
        }

        void Release(object sender, MouseButtonEventArgs e)
        {
            if (!pressed) return;
            bool tapped = pet.Pose != ActionPose.Held;
            FinishDrag();
            if (tapped) pet.Touch(start.Y < pet.Y - pet.Height * .36);
            view.InvalidateVisual();
        }

        internal void ShowMenu(bool fromTray)
        {
            if (disposed) return;
            if (menu == null) {
                menu = new PetMenu(art, pet, Topmost, pass, IsVisible);
                menu.RingChanged += UpdatePosition;
                menu.ResizePet += ResizePet;
                menu.SetPin += delegate(bool enabled) {
                    Topmost = enabled;
                    if (chat != null) chat.Topmost = enabled;
                    dirty = true;
                };
                menu.SetPass += SetPass;
                menu.SetGravity += delegate(bool enabled) {
                    pet.SetGravity(enabled);
                    if (!pet.Falling) pet.Say(enabled ? "把我举高些，再轻轻松手吧。" : "好，我会留在你放我的地方。", 2.7);
                    dirty = true;
                    SyncWindow();
                    SavePosition();
                };
                menu.OpenChat += ShowChat;
                menu.SelectMode += delegate(Mode mode) {
                    if (!IsVisible) ShowPet();
                    pet.Select(mode);
                    SavePosition();
                };
                menu.ToggleVisible += delegate {
                    if (IsVisible) { if (chat != null) chat.Close(); timer.Stop(); Hide(); SavePosition(); }
                    else Restore();
                };
                menu.Quit += Close;
                menu.Closed += delegate {
                    menu = null;
                    if (!disposed) UpdatePosition();
                    SavePosition();
                };
            }
            Point mouse = Pointer();
            menu.Place(mouse, fromTray ? AreaAt(mouse) : pet.Area, fromTray);
            menu.Show();
            menu.Activate();
            SetForegroundWindow(new WindowInteropHelper(menu).Handle);
        }

        void ShowChat()
        {
            if (!IsVisible) ShowPet();
            if (pet.Mode == Mode.Sleep) pet.Select(Mode.Stay);
            if (chat == null) {
                chat = new ChatWindow(art);
                chat.Closed += delegate { chat = null; };
            }
            chat.Place(pet);
            chat.Topmost = Topmost;
            chat.Show();
            chat.Activate();
            chat.FocusEditor();
        }

        void ShowPet()
        {
            pet.MoveTo(pet.X, pet.Y, AreaAt(new Point(pet.X, pet.Y)));
            SyncWindow();
            Show();
            StartClock();
        }

        public void Restore()
        {
            if (disposed || pet == null) return;
            if (menu != null) menu.Close();
            SetPass(false);
            if (!IsVisible) ShowPet();
            // Raise a non-pinned pet once, without changing its pin preference.
            if (!Topmost) { Topmost = true; Topmost = false; }
            if (pet.Mode != Mode.Sleep) pet.Welcome(DateTime.Now.Hour);
        }

        void LoadPosition()
        {
            try {
                if (!File.Exists(settingsFile)) return;
                string[] values = File.ReadAllLines(settingsFile);
                int x, y, zoom;
                if (values.Length < 4 || !int.TryParse(values[0], out x) ||
                    !int.TryParse(values[1], out y) || !int.TryParse(values[2], out zoom)) return;
                var pt = new Point(x / dpi, y / dpi);
                pet.SetZoom(zoom);
                pet.MoveTo(pt.X, pt.Y, AreaAt(pt));
                Topmost = values[3] != "0";
                if (values.Length >= 5 && values[4] == "1") pet.SetGravity(true);
            } catch (IOException) { }
              catch (UnauthorizedAccessException) { }
        }

        void SavePosition()
        {
            if (pet == null || !dirty) return;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(settingsFile));
                File.WriteAllLines(settingsFile, new string[] { Math.Round(pet.X * dpi).ToString(),
                    Math.Round(pet.Y * dpi).ToString(), pet.Zoom.ToString(), Topmost ? "1" : "0", pet.Gravity ? "1" : "0" });
                dirty = false;
            } catch (IOException) { }
              catch (UnauthorizedAccessException) { }
        }

        void Cleanup(object sender, EventArgs e)
        {
            disposed = true;
            timer.Stop();
            if (chat != null) chat.Close();
            if (menu != null) menu.Close();
            if (tray != null) { tray.Visible = false; tray.Dispose(); trayIcon.Dispose(); }
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= ScreensChanged;
            SystemParameters.StaticPropertyChanged -= WorkAreaChanged;
            SavePosition();
        }
    }
}
