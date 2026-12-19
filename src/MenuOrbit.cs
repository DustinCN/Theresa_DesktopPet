using System;
using System.Windows;
using System.Windows.Media;

namespace Theresa
{
    // Angles run clockwise from twelve o'clock. Keep the origin at the pet's
    // actual center even when only part of the orbit fits on this monitor.
    sealed class MenuOrbit
    {
        const double Radius = 144, Padding = 44, Turn = Math.PI * 2;
        readonly int count;
        readonly Point center;
        public readonly Rect Bounds;
        public readonly double Scale;
        public double ButtonScale { get; private set; }
        public bool FullCircle { get; private set; }
        double start, step;

        public MenuOrbit(Companion pet, int buttonCount)
        {
            count = buttonCount;
            Scale = pet.Zoom / 100.0;
            double x = pet.X, y = pet.Y - pet.Height / 2;
            double reach = (Radius + Padding) * Scale;
            Bounds = Rect.Intersect(pet.Area, new Rect(x - reach, y - reach, reach * 2, reach * 2));
            center = new Point((x - Bounds.Left) / Scale, (y - Bounds.Top) / Scale);
            double[] space = { center.Y, Bounds.Width / Scale - center.X,
                               Bounds.Height / Scale - center.Y, center.X };

            // Allow room for the hovered button and shadow. On very small
            // displays reduce only the controls until adjacent buttons fit.
            ButtonScale = 1;
            for (;;) {
                FindArc(space, Padding * ButtonScale);
                double chord = 2 * Radius * Math.Sin(step / 2);
                if (chord >= 76 * ButtonScale || ButtonScale <= .5) break;
                ButtonScale = Math.Round(ButtonScale - .05, 2);
            }
        }

        void FindArc(double[] space, double padding)
        {
            // Each nearby edge cuts a forbidden sector out of the circle.
            // Use the longest remaining gap, including the one across zero.
            double first = 0, previous = 0, longest = 0, middle = 0;
            FullCircle = true;
            for (int side = 0; side < space.Length; ++side) {
                double d = (space[side] - padding) / Radius;
                if (d >= 1 - 1e-8) continue;
                double normal = side * Math.PI / 2;
                double half = Math.Acos(Math.Max(-1, d));
                double next = normal - half;
                if (FullCircle) first = next;
                else if (next - previous > longest) {
                    longest = next - previous;
                    middle = (next + previous) / 2;
                }
                previous = normal + half;
                FullCircle = false;
            }
            if (!FullCircle && first + Turn - previous > longest) {
                longest = first + Turn - previous;
                middle = (first + Turn + previous) / 2;
            }
            step = FullCircle ? Turn / count : Math.Min(Turn / count, longest / (count - 1));
            start = middle - (count - 1) * step / 2;
        }

        public Point At(double index)
        {
            double angle = start + index * step;
            return center + new Vector(Math.Sin(angle), -Math.Cos(angle)) * Radius;
        }

        public Geometry Track()
        {
            if (FullCircle) return new EllipseGeometry(center, Radius, Radius);
            var line = new StreamGeometry();
            using (var shape = line.Open()) {
                shape.BeginFigure(At(0), false, false);
                shape.ArcTo(At(count - 1), new Size(Radius, Radius), 0, step * (count - 1) > Math.PI,
                    SweepDirection.Clockwise, true, false);
            }
            return line;
        }

        public Geometry Jewels()
        {
            var gems = new GeometryGroup();
            string pattern = "M0,-8 L5,0 0,8 -5,0Z";
            if (2 * Radius * Math.Sin(step / 2) > 102)
                pattern += " M-13,-3 l2.5,2.5 -2.5,2.5 -2.5,-2.5Z M13,-3 l2.5,2.5 -2.5,2.5 -2.5,-2.5Z";
            Geometry gem = Geometry.Parse(pattern);
            int gaps = FullCircle ? count : count - 1;
            for (int i = 0; i < gaps; ++i) {
                Point p = At(i + .5);
                var transform = Matrix.Identity;
                transform.Scale(ButtonScale, ButtonScale);
                transform.Rotate((start + (i + .5) * step) * 360 / Turn);
                transform.Translate(p.X, p.Y);
                var copy = gem.Clone();
                copy.Transform = new MatrixTransform(transform);
                gems.Children.Add(copy);
            }
            return gems;
        }
    }
}
