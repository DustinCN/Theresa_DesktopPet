using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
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
                Run();
                TestWindow();
                Console.WriteLine("All " + count + " checks passed.");
                return 0;
            } catch (Exception e) {
                Console.Error.WriteLine(e);
                return 1;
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
            Check(pet.X < x && seen == ((1 << 4) | (1 << 5) | (1 << 10) | (1 << 11)), "four-step walk");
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
            var bitmap = new RenderTargetBitmap((int)Math.Ceiling(element.DesiredSize.Width * 1.5),
                (int)Math.Ceiling(element.DesiredSize.Height * 1.5), 144, 144, PixelFormats.Pbgra32);
            bitmap.Render(element);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bitmap));
            using (Stream s = File.Create("build/" + file + ".png")) png.Save(s);
        }

        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point p);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);

        static void Wait(int milliseconds)
        {
            var frame = new DispatcherFrame();
            var wait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
            wait.Tick += delegate { wait.Stop(); frame.Continue = false; };
            wait.Start();
            Dispatcher.PushFrame(frame);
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

                window.ShowMenu(false);
                Wait(120);
                var menu = Application.Current.Windows.OfType<PetMenu>().Single();
                Check(menu.IsVisible && menu.Top + menu.ActualHeight < view.Pet.Area.Bottom, "menu stays on screen");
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
                Check(view.Pet.Zoom == 120 && !window.Topmost && Math.Abs(pos.X - view.Pet.X) < 1 &&
                    Math.Abs(pos.Y - view.Pet.Y) < 1, "restore size, pin, and position");
            } finally {
                window.Close();
                if (File.Exists(prefs)) File.Delete(prefs);
            }
        }
    }
}
