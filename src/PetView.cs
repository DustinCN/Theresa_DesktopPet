using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Theresa
{
    sealed class Artwork
    {
        public readonly BitmapSource[] Frames = new BitmapSource[26];
        public readonly BitmapSource Portrait;
        // Horizontal center and baseline of the artwork within each square.
        public static readonly int[] Center = { 269, 255, 251, 260, 251, 242, 269, 255, 251, 260, 251, 242,
            267, 250, 252, 263, 266, 261, 247, 247, 247, 247, 247, 247, 247, 247 };
        public static readonly int[] Feet = { 500, 499, 499, 485, 478, 481, 500, 469, 499, 485, 476, 479,
            485, 477, 499, 484, 483, 475, 413, 413, 413, 413, 413, 413, 413, 413 };

        public static Stream Resource(string name)
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        }

        public Artwork()
        {
            LoadSheet("theresa.png", 0);
            LoadSheet("theresa-motion.png", 6);
            LoadSheet("fall.png", 12);
            LoadSheet("walk.png", 18, 4);
            Portrait = new CroppedBitmap(Frames[(int)Sprite.Happy], new Int32Rect(65, 8, 382, 382));
            Portrait.Freeze();
        }

        void LoadSheet(string name, int first, int cols = 3)
        {
            BitmapSource sheet;
            using (Stream stream = Resource(name)) {
                sheet = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            }
            int side = sheet.PixelWidth / cols;
            if (side != (cols == 3 ? 512 : 443) || sheet.PixelHeight / 2 != side)
                throw new InvalidDataException(name);
            sheet = new FormatConvertedBitmap(sheet, PixelFormats.Bgra32, null, 0);
            byte[] pixels = new byte[side * side * 4];
            for (int i = 0; i < cols * 2; ++i) {
                int x = i % cols * sheet.PixelWidth / cols, y = i / cols * sheet.PixelHeight / 2;
                sheet.CopyPixels(new Int32Rect(x, y, side, side), pixels, side * 4, 0);
                // Almost invisible background pixels can otherwise intercept clicks
                // through the Windows layered window. Preserve edge antialiasing.
                for (int a = 3; a < pixels.Length; a += 4)
                    if (pixels[a] < 16) pixels[a] = 0;
                var image = BitmapSource.Create(side, side, 96, 96, PixelFormats.Bgra32, null, pixels, side * 4);
                var cached = new FormatConvertedBitmap(image, PixelFormats.Pbgra32, null, 0);
                Frames[first + i] = new CachedBitmap(cached, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                Frames[first + i].Freeze();
            }
        }
    }

    sealed class PetView : FrameworkElement
    {
        readonly Artwork art;
        public readonly Companion Pet;
        double ringHeight;
        public double RingHeight
        {
            get { return ringHeight; }
            set {
                if (value == ringHeight) return;
                ringHeight = value;
                InvalidateVisual();
            }
        }
        public const int Above = 98;
        public double AnchorY { get { return Above + Pet.Height; } }
        public double AnchorX { get { return Width / 2; } }
        public bool Below { get { return Pet.Y - Pet.Area.Top < Pet.Height + 79; } }
        static readonly Geometry Heart = Geometry.Parse("M0,8 C-2,6 -11,0 -9,-5 C-8,-10 -2,-10 0,-6 C3,-10 9,-10 9,-4 C9,1 3,6 0,8Z");
        static readonly Geometry Star = Geometry.Parse("M0,-9 Q1,-1 7,0 Q1,1 0,9 Q-1,1 -7,0 Q-1,-1 0,-9Z");
        static readonly Brush Rose = ColorBrush("#EC8095");
        static readonly Brush LightRose = ColorBrush("#FFB0BC");
        static readonly Brush Golden = ColorBrush("#F4C371");
        static readonly Brush TextInk = ColorBrush("#503942");
        static readonly Brush Paper = ColorBrush("#FEFFF9F9");
        static readonly Brush Rim = ColorBrush("#F6C9CF");
        static readonly Brush Shadow = ColorBrush("#1F351C32");
        static readonly RadialGradientBrush Ground = new RadialGradientBrush(
            Color.FromArgb(86, 45, 24, 50), Color.FromArgb(0, 45, 24, 50));
        static readonly Typeface Font = new Typeface(new FontFamily("Microsoft YaHei UI"),
            FontStyles.Normal, FontWeights.Medium, FontStretches.Normal);
        static readonly Geometry Snooze = Geometry.Parse("M-5,-6 L5,-6 -5,6 5,6");
        static readonly Pen SnoozeBorder = RoundedPen(Brushes.White, 5.6);
        static readonly Pen SnoozeInk = RoundedPen(ColorBrush("#9A7196"), 2.8);
        static readonly Pen Outline = RoundedPen(Brushes.White, 1.55);

        static SolidColorBrush ColorBrush(string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }

        static Pen RoundedPen(Brush b, double width)
        {
            var pen = new Pen(b, width) { LineJoin = PenLineJoin.Round,
                StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            pen.Freeze();
            return pen;
        }

        public PetView(Companion pet, Artwork artwork)
        {
            Pet = pet;
            art = artwork;
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
            SetSize();
        }

        public void SetSize()
        {
            // Keep the bubble in the same native window, with room to slide
            // toward the monitor interior when the pet is next to an edge.
            Width = Math.Ceiling(Math.Max(468, Pet.Height * 1.55));
            Height = Math.Ceiling(AnchorY + (Below ? 75 : 13));
        }

        protected override void OnRender(DrawingContext dc)
        {
            double h = RingHeight > 0 ? RingHeight : Pet.Height;
            double scale = h / (Pet.Walking ? 405 : 490);
            double x = AnchorX, y = AnchorY - (Pet.Height - h) / 2;
            int frame = (int)Pet.Frame;
            double lift = RingHeight > 0 ? 0 : Pet.LiftHeight;
            if (Pet.Pose != ActionPose.Held && !Pet.Falling) {
                dc.PushOpacity(1 - lift / h * 5);
                dc.DrawEllipse(Ground, null, new Point(x, y - 1), h * (Pet.Asleep ? .48 : .36), h * .037);
                dc.Pop();
            }
            dc.PushTransform(new TranslateTransform(x, y - lift));
            dc.PushTransform(new RotateTransform(Pet.Tilt, 0, -h * .42));
            dc.PushTransform(new ScaleTransform(Pet.Walking && Pet.Leftward ? -scale : scale, scale));
            var image = art.Frames[frame];
            dc.DrawImage(image, new Rect(-Artwork.Center[frame], -Artwork.Feet[frame], image.PixelWidth, image.PixelHeight));
            dc.Pop();
            dc.Pop();
            dc.Pop();

            if (RingHeight > 0) return;
            if (Pet.Pose == ActionPose.Pat) DrawHearts(dc, x, y, h);
            if (Pet.Asleep) DrawSleep(dc, x, y, h);
            if (Pet.Pose == ActionPose.Tumble && Pet.Age < .68) {
                double t = Pet.Age / .68;
                dc.PushOpacity(1 - t * t);
                for (int i = 0; i < 6; i++) {
                    double dx = (i % 2 == 0 ? -1 : 1) * (.32 + (.17 + i * .019) * t);
                    double dy = .1 + (.42 + .23 * (i % 3)) * t * (1 - t);
                    dc.PushTransform(new TranslateTransform(x + dx * h, y - dy * h));
                    dc.PushTransform(new RotateTransform(t * 140 + 25 * i));
                    dc.DrawGeometry(i % 3 == 0 ? Rose : Golden, Outline, Star);
                    dc.Pop(); dc.Pop();
                }
                dc.Pop();
            }
            if (Pet.Voice != null && Pet.VoiceOpacity > 0) DrawBubble(dc, x, y, h);
        }

        void DrawHearts(DrawingContext dc, double x, double y, double h)
        {
            for (int i = 0; i < 7; i++) {
                double t = (Pet.Age - .15 * i) / 1.03;
                if (t < 0 || t > 1) continue;
                double side = (i % 2 == 0 ? -1 : 1);
                double dx = side * (.29 + .2 * t + .05 * Math.Sin(5 * t + i));
                double dy = .67 + .4 * t + (i % 3) * .038;
                double size = h / 184 * (i % 3 == 1 ? .65 : .94) * Math.Min(1, t * 6);
                dc.PushOpacity(Math.Min(1, (1 - t) * 3));
                dc.PushTransform(new TranslateTransform(x + dx * h, y - dy * h));
                dc.PushTransform(new RotateTransform(side * (15 + 12 * Math.Sin(6 * t))));
                dc.PushTransform(new ScaleTransform(size, size));
                if (i % 3 == 1) dc.DrawGeometry(Golden, Outline, Star);
                else dc.DrawGeometry(i % 3 == 2 ? LightRose : Rose, Outline, Heart);
                dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop();
            }
        }

        void DrawSleep(DrawingContext dc, double x, double y, double h)
        {
            double side = Pet.X + h * .62 > Pet.Area.Right ? -1 : 1;
            for (int i = 0; i < 3; i++) {
                double t = (Pet.Time / 3.5 + i / 3.0) % 1;
                double size = h / 185 * (.46 + .72 * t);
                dc.PushOpacity(Math.Sin(t * Math.PI));
                dc.PushTransform(new TranslateTransform(x + side * h * (.29 + .21 * t),
                    y - h * (.64 + .4 * t)));
                dc.PushTransform(new RotateTransform(-11 + Math.Sin(t * 8) * 12));
                dc.PushTransform(new ScaleTransform(size, size));
                dc.DrawGeometry(null, SnoozeBorder, Snooze);
                dc.DrawGeometry(null, SnoozeInk, Snooze);
                dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop();
            }
        }

        void DrawBubble(DrawingContext dc, double x, double y, double h)
        {
            var text = new FormattedText(Pet.Voice, CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight, Font, 14, TextInk, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            double w = Math.Ceiling(text.WidthIncludingTrailingWhitespace) + 49;
            double center = x + Companion.Limit(Pet.X, Pet.Area.Left + w / 2 + 6,
                Pet.Area.Right - w / 2 - 6) - Pet.X;
            double left = Math.Round(center - w / 2);
            double top = Math.Round((Below ? y + 16 : y - h - 65) + (1 - Pet.VoiceOpacity) * 4);
            var bubble = new RectangleGeometry(new Rect(left, top, w, 38), 17, 17);
            double edge = Below ? top : top + 38;
            double tip = Below ? edge - 8 : edge + 8;
            var tail = new StreamGeometry();
            using (var path = tail.Open()) {
                path.BeginFigure(new Point(x - 8, edge + (Below ? 1 : -1)), true, true);
                path.LineTo(new Point(x + 1, tip), true, false);
                path.LineTo(new Point(x + 7, edge + (Below ? 1 : -1)), true, false);
            }
            var shape = new CombinedGeometry(GeometryCombineMode.Union, bubble, tail);
            dc.PushOpacity(Pet.VoiceOpacity);
            dc.PushTransform(new TranslateTransform(0, 3));
            dc.DrawGeometry(Shadow, RoundedPen(Shadow, 3), shape);
            dc.Pop();
            dc.DrawGeometry(Paper, RoundedPen(Rim, 1.25), shape);
            dc.PushTransform(new TranslateTransform(left + 18, top + 19));
            dc.PushTransform(new ScaleTransform(.8, .8));
            dc.DrawGeometry(Rose, null, Star);
            dc.Pop(); dc.Pop();
            dc.DrawText(text, new Point(left + 31, top + (38 - text.Height) / 2));
            dc.Pop();
        }
    }
}
