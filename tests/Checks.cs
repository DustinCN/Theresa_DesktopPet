using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Theresa
{
    static class Checks
    {
        static int count;
        static void Check(bool ok, string name)
        {
            if (!ok) throw new Exception(name);
            Console.WriteLine("PASS " + name);
            ++count;
        }

        [STAThread]
        public static int Main()
        {
            try {
                RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
                new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                Application.Current.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e) {
                    PrintError(e.Exception);
                    Environment.Exit(1);
                };
                Run();
                Task.Run((Func<Task>)TestDownloads).GetAwaiter().GetResult();
                TestWindow();
                Console.WriteLine("All " + count + " checks passed.");
                return 0;
            } catch (Exception e) {
                PrintError(e);
                return 1;
            }
        }
        static void PrintError(Exception e)
        {
            while (e != null) {
                Console.Error.WriteLine(e.GetType().Name);
                try { Console.Error.WriteLine(e.Message); } catch { }
                try { Console.Error.WriteLine(e.StackTrace); } catch { }
                e = e.InnerException;
            }
        }

        static void Run()
        {
            var area = new Rect(0, 0, 1707, 912);
            var pet = new Companion(area, 100);
            var art = new Artwork();
            var view = new PetView(pet, art);
            Check(pet.Frame == Sprite.Stand && pet.X < area.Right && pet.Y < area.Bottom, "startup");
            pet.Welcome(10);
            pet.Advance(.28, false);
            Render(view, "hello");
            Check(pet.Frame == Sprite.Wave, "welcome");
            pet.Advance(.1, false);
            Check(pet.Frame == Sprite.Wink, "wave animation");
            pet.Touch(true);
            CheckGrounded(pet, "head pat stays grounded");
            Render(view, "pat");
            Check(pet.Frame == Sprite.Happy, "head pat");
            pet.Touch(false);
            Check(pet.Frame == Sprite.Wave && pet.Voice != null, "talk");
            CheckGrounded(pet, "body click stays grounded");
            pet.Select(Mode.Walk);
            double x = pet.X;
            for (int i = 0; i < 20; i++) pet.Advance(.05, true);
            Check(x == pet.X, "pause while interacting");
            int seen = 0;
            for (int i = 0; i < 60; i++) {
                pet.Advance(.04, false);
                seen |= 1 << (int)pet.Frame;
            }
            Check(pet.X < x && seen == (255 << (int)Sprite.Walk0), "eight-frame walk");
            Check(x - pet.X < pet.Height * .45 && pet.LiftHeight == 0, "grounded stroll speed");
            Render(view, "walk");
            pet.MoveTo(0, 1000, area);
            pet.Advance(.04, false);
            Check(!pet.Leftward && pet.X >= pet.Radius, "turn at edge");
            pet.Lift();
            Render(view, "lift");
            Check(pet.Frame == Sprite.Lifted, "drag");
            var other = new Rect(-1707, 0, 1707, 912);
            pet.MoveTo(-1200, 620, other);
            pet.Release();
            pet.Advance(1, false);
            Check(pet.X == -1200 && pet.Y == 620 && pet.Mode == Mode.Stay, "drop on second display");
            pet.Select(Mode.Sleep);
            pet.Advance(3.6, false);
            Render(view, "nap");
            Check(pet.Asleep, "sleep");
            pet.Touch(true);
            Check(pet.Frame == Sprite.Awake, "wake");
            pet.Advance(1.2, false);
            Check(pet.Frame == Sprite.Stand, "return to stand");
            pet.SetZoom(600);
            pet.MoveTo(0, 0, other);
            Check(pet.Zoom == 160 && pet.X <= -pet.Radius && pet.Y > pet.Height, "zoom bound and screen clamp");
            pet.SetZoom(-4);
            pet.MoveTo(0, 0, other);
            pet.Say("双击托盘图标，就能再摸摸我。", 4);
            pet.Advance(.4, false);
            view.SetSize();
            Render(view, "corner");
            Check(pet.Zoom == 60 && view.Below, "move bubble away from top edge");
            int blinks = 0;
            for (int i = 0; i < 200; i++) {
                pet.Advance(.05, false);
                if (pet.Frame == Sprite.Blink) ++blinks;
            }
            Check(blinks > 0, "automatic blink");
            pet.SetZoom(100);
            TestFall(pet, view, area);
            TestChat(art, pet);
            TestStartup(art, pet);
            TestMenuFit();
            var menu = new PetMenu(art, pet, true, false, true);
            var panel = (FrameworkElement)menu.Content;
            Render(panel, "menu");
            int zoom = 0;
            menu.ResizePet += delegate(int n) { zoom = n; };
            var slider = (Slider)panel.FindName("Zoom");
            slider.Value = 130;
            Check(zoom == 130, "size slider");
            ((Button)panel.FindName("Reset")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(zoom == 100, "reset zoom");
            Mode selected = Mode.Stay;
            menu.SelectMode += delegate(Mode m) { selected = m; };
            ((RadioButton)panel.FindName("Walk")).RaiseEvent(new RoutedEventArgs(RadioButton.ClickEvent));
            Check(selected == Mode.Walk, "menu mode binding");
        }

        static void TestStartup(Artwork art, Companion pet)
        {
            // Exercise real Windows shortcut I/O without touching the login folder.
            string folder = Path.GetFullPath("build/startup-" + Guid.NewGuid().ToString("N"));
            string target = System.Reflection.Assembly.GetExecutingAssembly().Location;
            var startup = new StartupShortcut(folder, target);
            var menu = new PetMenu(art, pet, true, false, true, startup);
            try {
                var panel = (FrameworkElement)menu.Content;
                var toggle = (CheckBox)panel.FindName("AutoStart");
                Check(toggle.IsChecked == false && !Directory.Exists(folder), "startup is opt-in");
                toggle.IsChecked = true;
                toggle.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                Check(toggle.IsChecked == true && startup.Enabled &&
                    string.Equals(startup.ReadTarget(), target, StringComparison.OrdinalIgnoreCase), "shortcut targets current executable");
                menu.Close();
                menu = new PetMenu(art, pet, true, false, true, startup);
                panel = (FrameworkElement)menu.Content;
                toggle = (CheckBox)panel.FindName("AutoStart");
                Check(toggle.IsChecked == true, "startup toggle survives reopening settings");
                toggle.IsChecked = false;
                toggle.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                Check(!File.Exists(startup.LinkPath) && !startup.Enabled, "turning startup off removes the shortcut");
                File.WriteAllText(startup.LinkPath, "unrelated file");
                toggle.IsChecked = true;
                toggle.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                Check(toggle.IsChecked == false && File.ReadAllText(startup.LinkPath) == "unrelated file" &&
                    ((TextBlock)panel.FindName("StartupError")).Visibility == Visibility.Visible, "preserve conflicting startup file");
            } finally {
                menu.Close();
                if (File.Exists(startup.LinkPath)) File.Delete(startup.LinkPath);
                if (Directory.Exists(folder)) Directory.Delete(folder);
            }
        }

        static void TestMenuFit()
        {
            foreach (var area in new[] { new Rect(-640, 100, 640, 440), new Rect(80, -1080, 1920, 1080) })
            foreach (int zoom in new[] { 60, 100, 160 }) {
                var pet = new Companion(area, zoom);
                int checkedPositions = 0;
                for (int x = 0; x <= 10; ++x)
                for (int y = 0; y <= 10; ++y) {
                    pet.MoveTo(area.Left + x * area.Width / 10, area.Top + y * area.Height / 10, area);
                    var feet = new Point(pet.X, pet.Y);
                    var center = new Point(pet.X, pet.Y - pet.Height / 2);
                    var layout = new MenuOrbit(pet, 5);
                    var points = new Point[5];
                    double factor = layout.ButtonScale * layout.Scale;
                    for (int i = 0; i < points.Length; i++) {
                        var p = points[i] = layout.Bounds.TopLeft + (Vector)layout.At(i) * layout.Scale;
                        double pad = 38 * factor;
                        if (!area.Contains(new Rect(p.X - pad, p.Y - pad, 2 * pad, 2 * pad)) ||
                            (p - center).Length < pet.Height * .75)
                            throw new Exception("menu clipped or covering pet at " + feet + " zoom " + zoom);
                        for (int j = 0; j < i; ++j)
                            if ((p - points[j]).Length < 72 * factor)
                                throw new Exception("buttons overlap at " + feet + " zoom " + zoom);
                    }
                    if (area.Width > 1000 && x == 5) {
                        if (y == 5 && (!layout.FullCircle || points[2].Y >= center.Y))
                            throw new Exception("full circle in open space");
                        if ((y == 0 && points[2].Y <= center.Y) || (y == 10 && points[2].Y >= center.Y))
                            throw new Exception("menu should open away from horizontal edge");
                    }
                    if (feet != new Point(pet.X, pet.Y) || pet.Zoom != zoom)
                        throw new Exception("arranging the menu changed the pet");
                    checkedPositions++;
                }
                Check(checkedPositions == 121, "menu grid including all edges and corners at " + zoom + "% on " + area);
            }
        }

        static void TestFall(Companion pet, PetView view, Rect area)
        {
            pet.Lift();
            pet.MoveTo(1200, 215, area);
            pet.Release();
            pet.Advance(1, false);
            Check(pet.Y == 215, "no gravity until enabled");
            pet.SetGravity(true);
            pet.Advance(.12, false);
            double first = pet.Y - 215;
            Check(pet.Frame == Sprite.Drop && first > 0 && pet.Voice != null, "begin fall");
            pet.Advance(.12, false);
            Check(pet.Y - 215 > first * 3, "accelerating fall");
            pet.Lift();
            double grabbed = pet.Y;
            pet.Advance(.5, false);
            Check(pet.Y == grabbed && pet.Frame == Sprite.Lifted, "catch in midair");
            pet.Release();
            pet.Advance(.4, false);
            view.SetSize();
            Render(view, "fall");
            Check(pet.Frame == Sprite.Plunge, "fall animation");
            pet.Advance(.6, false);
            Check(pet.Frame == Sprite.Impact && pet.Y == area.Bottom - 1 && pet.Voice != null, "land above taskbar");
            pet.Advance(.4, false);
            Render(view, "impact");
            Check(pet.Frame == Sprite.Dizzy, "high drop reaction");
            pet.Advance(.8, false);
            Check(pet.Frame == Sprite.Recover, "rubbing head");
            pet.Advance(.6, false);
            Check(pet.Frame == Sprite.Rise, "getting up");
            pet.Advance(.3, false);
            Check(pet.Frame == Sprite.Stand, "stand after fall");
            pet.Lift();
            pet.MoveTo(pet.X, area.Bottom - 35, area);
            pet.Release();
            pet.Advance(.4, false);
            Check(pet.Pose == ActionPose.Landing && pet.LiftHeight == 0, "soft landing");
            pet.SetGravity(false);
        }

        static void TestChat(Artwork art, Companion pet)
        {
            var dialogue = new Dialogue();
            var a = dialogue.Story("还记得那片白花吗？");
            Check(a.Contains("源石") && dialogue.Story("后来呢").Contains("找回来"), "story follow-up");
            dialogue.Story("我叫小花");
            Check(dialogue.Story("我叫什么").Contains("小花"), "session name");
            dialogue.Remember("我想听个故事", "小阿米娅");
            string body = LocalModel.RequestBody(dialogue, "后来呢？");
            Check(body.Contains("特蕾西娅") && body.Contains("小阿米娅") && body.Contains("后来呢"), "persona and context");
            Check(LocalModel.Delta("{\"choices\":[{\"delta\":{\"content\":\"博士\"}}]}") == "博士", "streaming decoder");
            var chat = new ChatWindow(art);
            chat.Place(pet);
            var ui = (FrameworkElement)chat.Content;
            ui.Width = chat.Width - 28;
            ui.Height = chat.Height - 28;
            ((Button)ui.FindName("Story")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            ((Button)ui.FindName("Flowers")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Wait(410);
            var messages = (StackPanel)ui.FindName("Messages");
            Check(messages.Children.Count == 3, "chat send and reply");
            Render(ui, "chat");
            ((Button)ui.FindName("Clear")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(messages.Children.Count == 1, "clear chat");
            ((Button)ui.FindName("AI")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Render(ui, "install");
            Check(LocalModel.Installed || ((Border)ui.FindName("InstallPanel")).Visibility == Visibility.Visible, "explicit AI opt-in");
            chat.Close();
        }

        sealed class LocalFixture : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
            {
                bool resume = request.Headers.Range != null;
                var msg = new HttpResponseMessage(resume ? HttpStatusCode.PartialContent : HttpStatusCode.OK);
                msg.Content = new ByteArrayContent(System.Text.Encoding.ASCII.GetBytes(resume ? "bc" : "abc"));
                if (resume) msg.Content.Headers.ContentRange = new ContentRangeHeaderValue(1, 2, 3);
                return Task.FromResult(msg);
            }
        }

        static async Task TestDownloads()
        {
            string target = Path.GetFullPath("build/" + Guid.NewGuid() + ".fixture");
            string sha = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
            var progress = new Progress<string>();
            try {
                using (var client = new HttpClient(new LocalFixture())) {
                    File.WriteAllBytes(target + ".part", new byte[] { 97 });
                    await LocalModel.Download(client, "https://example.invalid/", target, sha, 3, "test", progress, CancellationToken.None);
                    Check(File.ReadAllText(target) == "abc", "resume a partial download and verify its digest");
                    bool refused = false;
                    try {
                        await LocalModel.Download(client, "https://example.invalid/", target, "wrong", 3, "test", progress, CancellationToken.None);
                    } catch (InvalidDataException) { refused = true; }
                    Check(refused && !File.Exists(target + ".part") && File.ReadAllText(target) == "abc", "reject mismatched download");
                }
            } finally { File.Delete(target); File.Delete(target + ".part"); }
        }

        static void CheckGrounded(Companion pet, string name)
        {
            double y = pet.Y;
            double peak = 0;
            for (int i = 0; i < 41; i++) {
                pet.Advance(.02, false);
                peak = Math.Max(peak, Math.Abs(pet.Y - pet.LiftHeight - y));
            }
            Check(peak == 0, name);
        }

        static void Render(FrameworkElement element, string file)
        {
            element.InvalidateVisual();
            element.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            element.Arrange(new Rect(element.DesiredSize));
            element.UpdateLayout();
            SavePreview(Capture(element, element.DesiredSize), file);
        }

        static RenderTargetBitmap Capture(Visual element, Size size)
        {
            var bitmap = new RenderTargetBitmap((int)Math.Ceiling(size.Width * 1.5),
                (int)Math.Ceiling(size.Height * 1.5), 144, 144, PixelFormats.Pbgra32);
            bitmap.Render(element);
            return bitmap;
        }

        static void SavePreview(BitmapSource bitmap, string file)
        {
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bitmap));
            using (Stream s = File.Create("build/" + file + ".png")) png.Save(s);
        }

        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point p);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);

        static void RenderRing(DesktopPet window, PetMenu menu, PetView view, string file)
        {
            var size = new Size(menu.ActualWidth, menu.ActualHeight);
            var preview = new DrawingVisual();
            using (DrawingContext dc = preview.RenderOpen()) {
                var pet = Capture(view, view.RenderSize);
                dc.DrawImage(pet, new Rect(window.Left - menu.Left, window.Top - menu.Top, pet.Width, pet.Height));
                dc.DrawImage(Capture((Canvas)menu.Content, size), new Rect(size));
            }
            SavePreview(Capture(preview, size), file);
        }

        static void CheckRing(DesktopPet window, PetMenu menu, PetView view)
        {
            var arc = (Canvas)menu.Content;
            var sprite = view.PointToScreen(new Point(view.AnchorX, view.AnchorY - view.Pet.Height / 2));
            double dpi = VisualTreeHelper.GetDpi(window).DpiScaleX;
            var anchor = new Point(view.Pet.X * dpi, (view.Pet.Y - view.Pet.Height / 2) * dpi);
            Check((sprite - anchor).Length < 2 && WindowFromPoint(new System.Drawing.Point((int)sprite.X, (int)sprite.Y)) ==
                new WindowInteropHelper(window).Handle, "pet stationary and clickable at " + view.Pet.Zoom + "%");
            double spacing = 0;
            Point previous = new Point();
            double gravityX = 0;
            string[] names = { "ArcGravity", "ArcWalk", "Chat", "ArcSleep", "More" };
            for (int i = 0; i < names.Length; i++) {
                var button = (Button)arc.FindName(names[i]);
                Point pt = button.PointToScreen(new Point(button.ActualWidth / 2, button.ActualHeight / 2));
                if (i == 0) gravityX = pt.X;
                if (i == 1) spacing = (pt - previous).Length;
                Check(Math.Abs((pt - anchor).Length - 144 * view.Pet.Zoom / 100.0 * dpi) < 2 &&
                    (i < 2 || Math.Abs((pt - previous).Length - spacing) < 2) &&
                    WindowFromPoint(new System.Drawing.Point((int)pt.X, (int)pt.Y)) == new WindowInteropHelper(menu).Handle,
                    names[i] + " evenly spaced and clickable at " + view.Pet.Zoom + "%");
                previous = pt;
            }
            Check(gravityX <= previous.X + 1, "gravity and settings stay in left-to-right order");
        }

        static void CheckLiveZoom(DesktopPet window, PetMenu menu, PetView view)
        {
            var arc = (Canvas)menu.Content;
            var button = (Button)arc.FindName("Chat");
            foreach (int percent in new[] { 60, 160, 100 }) {
                while (view.Pet.Zoom != percent) {
                    int old = view.Pet.Zoom;
                    var wheel = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, percent > old ? 120 : -120);
                    if (percent == 160) {
                        wheel.RoutedEvent = Mouse.PreviewMouseWheelEvent;
                        button.RaiseEvent(wheel);
                    } else {
                        wheel.RoutedEvent = Mouse.MouseWheelEvent;
                        window.RaiseEvent(wheel);
                    }
                    if (old == view.Pet.Zoom) throw new Exception("wheel did not change size");
                }
                Wait(150);
                var area = view.Pet.Area;
                double scale = percent / 100.0;
                Check(Math.Abs(menu.ActualHeight - arc.Height * scale) < 1 &&
                    Math.Abs(menu.ActualWidth - arc.Width * scale) < 1 &&
                    menu.Left >= area.Left - 1 && menu.Top >= area.Top - 1 &&
                    menu.Left + menu.ActualWidth <= area.Right + 1 && menu.Top + menu.ActualHeight <= area.Bottom + 1,
                    "live ring size and bounds at " + percent + "%");
                CheckRing(window, menu, view);
                RenderRing(window, menu, view, percent == 100 ? "arc" : "arc-" + percent);
            }
        }

        static void Wait(int milliseconds)
        {
            var frame = new DispatcherFrame();
            var wait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
            wait.Tick += delegate { wait.Stop(); frame.Continue = false; };
            wait.Start();
            Dispatcher.PushFrame(frame);
        }

        static void TestPinnedPosition(string prefs, double dpi, double x, double y, int zoom, string name)
        {
            File.WriteAllLines(prefs, new[] { Math.Round(x * dpi).ToString(), Math.Round(y * dpi).ToString(),
                zoom.ToString(), "1", "0" });
            var window = new DesktopPet(prefs);
            try {
                window.Show();
                var view = (PetView)window.Content;
                var origin = new Point(window.Left, window.Top);
                bool moved = false;
                window.LocationChanged += delegate { moved = true; };
                window.ShowMenu(false);
                Wait(420);
                var menu = Application.Current.Windows.OfType<PetMenu>().Single();
                CheckRing(window, menu, view);
                RenderRing(window, menu, view, "arc-" + name);
                menu.Close();
                Wait(50);
                Check(!moved && origin == new Point(window.Left, window.Top) && view.Pet.Zoom == zoom,
                    "no movement during menu open and close at " + name);
            } finally { window.Close(); }
        }

        static void TestWindow()
        {
            string prefs = Path.GetFullPath("build/checks-" + Guid.NewGuid() + ".txt");
            var window = new DesktopPet(prefs);
            try {
                window.Show();
                Wait(450);
                var view = (PetView)window.Content;
                var center = view.PointToScreen(new Point(view.AnchorX, view.AnchorY - view.Pet.Height * .56));
                Console.WriteLine("Scale " + VisualTreeHelper.GetDpi(window).DpiScaleX + " Area " + view.Pet.Area + " Center " + center);
                var handle = new WindowInteropHelper(window).Handle;
                var pt = new System.Drawing.Point((int)center.X, (int)center.Y);
                Check(WindowFromPoint(pt) == handle, "native sprite hit");
                var inside = pt;
                pt.X -= (int)(view.Pet.Height * .60 * VisualTreeHelper.GetDpi(window).DpiScaleX);
                Check(WindowFromPoint(pt) != handle, "native transparent area click-through");

                var feet = new Point(view.Pet.X, view.Pet.Y);
                var origin = new Point(window.Left, window.Top);
                window.ShowMenu(false);
                Wait(420);
                var menu = Application.Current.Windows.OfType<PetMenu>().Single();
                Check(menu.IsVisible && menu.Top + menu.ActualHeight <= view.Pet.Area.Bottom + 1 &&
                    menu.Left + menu.ActualWidth <= view.Pet.Area.Right + 1 &&
                    feet == new Point(view.Pet.X, view.Pet.Y) && origin == new Point(window.Left, window.Top),
                    "opening the menu preserves both window and pet coordinates");
                CheckRing(window, menu, view);
                menu.Close();
                Wait(80);
                Check(!view.MenuOpen && new Point(window.Left, window.Top) == origin,
                    "closing the menu does not move the pet");
                window.ShowMenu(false);
                Wait(420);
                menu = Application.Current.Windows.OfType<PetMenu>().Single();
                var arc = (FrameworkElement)menu.Content;
                CheckLiveZoom(window, menu, view);
                ((Button)arc.FindName("Chat")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Wait(150);
                var chat = Application.Current.Windows.OfType<ChatWindow>().Single();
                Check(chat.IsVisible && chat.Left + chat.Width <= view.Pet.X && !view.MenuOpen, "open chat from ring");
                ((Button)((FrameworkElement)chat.Content).FindName("Tired")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                chat.Close();
                Wait(100);
                Check(!Application.Current.Windows.OfType<ChatWindow>().Any(), "close chat during pending reply");
                window.ShowMenu(false);
                menu = Application.Current.Windows.OfType<PetMenu>().Single();
                arc = (FrameworkElement)menu.Content;
                ((Button)arc.FindName("ArcGravity")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(view.Pet.Gravity, "gravity button");
                view.Pet.MoveTo(view.Pet.X, view.Pet.Area.Top + view.Pet.Height + 20, view.Pet.Area);
                view.Pet.SetGravity(true);
                double airborneY = view.Pet.Y;
                window.ShowMenu(false);
                Wait(200);
                Check(view.Pet.Falling && view.Pet.Y == airborneY, "opening ring pauses a fall");
                window.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Right) {
                    RoutedEvent = UIElement.MouseRightButtonUpEvent
                });
                Wait(100);
                Check(!view.MenuOpen && view.Pet.Y > airborneY, "right-clicking again dismisses ring and resumes fall");
                Wait(1100);
                Check(view.Pet.Y == view.Pet.Floor, "resumed fall reaches the taskbar");
                window.ShowMenu(false);
                Wait(200);
                menu = Application.Current.Windows.OfType<PetMenu>().Single();
                arc = (FrameworkElement)menu.Content;
                ((Button)arc.FindName("More")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Wait(80);
                Check(!view.MenuOpen && Math.Abs(window.Top + view.AnchorY - view.Pet.Floor) < 1,
                    "opening settings keeps the pet above the taskbar");
                var panel = (FrameworkElement)menu.Content;
                var pass = (CheckBox)panel.FindName("Pass");
                pass.IsChecked = true;
                pass.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                Wait(80);
                Check((GetWindowLong(handle, -20) & 0x20) != 0 && WindowFromPoint(inside) != handle,
                      "full mouse pass-through");
                ((Slider)panel.FindName("Zoom")).Value = 120;
                Check(view.Pet.Zoom == 120 && view.Height == window.Height, "native resize");
                var pin = (CheckBox)panel.FindName("Pin");
                pin.IsChecked = false;
                pin.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                var pos = new Point(view.Pet.X, view.Pet.Y);
                ((Button)panel.FindName("HidePet")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(!window.IsVisible, "hide to tray");
                window.Restore();
                Wait(100);
                Check(window.IsVisible && (GetWindowLong(handle, -20) & 0x20) == 0, "restore with interaction");
                window.Close();
                window = new DesktopPet(prefs);
                window.Show();
                view = (PetView)window.Content;
                Check(view.Pet.Gravity, "restore gravity preference");
                Check(view.Pet.Zoom == 120 && !window.Topmost && Math.Abs(pos.X - view.Pet.X) < 1 &&
                    Math.Abs(pos.Y - view.Pet.Y) < 1, "restore size, pin, and position");
                var area = view.Pet.Area;
                double dpi = VisualTreeHelper.GetDpi(window).DpiScaleX;
                double middle = area.Left + area.Width / 2;
                window.Close();
                TestPinnedPosition(prefs, dpi, middle, area.Bottom - 1, 100, "bottom");
                TestPinnedPosition(prefs, dpi, middle, area.Top + 195, 100, "top");
                TestPinnedPosition(prefs, dpi, middle, area.Top + area.Height / 2 + 92, 100, "center");
                TestPinnedPosition(prefs, dpi, area.Right - 200, area.Bottom - 24, 60, "low");
            } finally {
                window.Close();
                if (File.Exists(prefs)) File.Delete(prefs);
            }
        }
    }
}
