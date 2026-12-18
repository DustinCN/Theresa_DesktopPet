using System;
using System.Windows;

namespace Theresa
{
    enum Mode { Stay, Walk, Sleep }
    enum ActionPose { None, Greeting, Talk, Pat, Held, Landing, Waking, Drowsy }
    enum Sprite
    {
        Stand, Happy, Wink, Sleep, StepA, PassA,
        Blink, Lifted, Wave, Awake, StepB, PassB
    }

    // All positions are device-independent screen coordinates. The anchor is
    // the point between her feet, so changing pose or zoom keeps her grounded.
    sealed class Companion
    {
        public const int MinZoom = 60, MaxZoom = 160;
        public const double BaseHeight = 184;
        static readonly Sprite[] Steps = { Sprite.StepA, Sprite.PassB, Sprite.StepB, Sprite.PassA };
        static readonly string[] Pats = {
            "唔……再摸一下？", "呵呵，好痒呀。", "博士的手，好暖和。",
            "这次换我摸摸你的头吧。", "嗯，我很喜欢。"
        };
        static readonly string[] Lines = {
            "博士，今天有什么开心的事吗？", "我在听，慢慢说就好。", "一起去看看罗德岛的花吧。",
            "你看，窗边的光刚刚好。", "别忘了给自己留一点时间。",
            "要是累了，就靠过来吧。", "和你一起的时间，我很珍惜。"
        };
        readonly Random random = new Random();
        double actionStart, actionEnd, blinkStart, nextWave, voiceStart, voiceEnd;
        double stride;
        int patIndex, lineIndex;
        public int Zoom { get; private set; }
        public double X, Y;
        public Rect Area { get; private set; }
        public Mode Mode { get; private set; }
        public ActionPose Pose { get; private set; }
        public double Time { get; private set; }
        public double Age { get { return Time - actionStart; } }
        public double Height { get { return BaseHeight * Zoom / 100.0; } }
        public double Radius { get { return Height * .51 + 3; } }
        public bool Leftward { get; private set; }
        public string Voice { get; private set; }
        public double VoiceOpacity
        {
            get { return Limit(Math.Min((Time - voiceStart) / .16, (voiceEnd - Time) / .32), 0, 1); }
        }
        public bool Walking { get { return Mode == Mode.Walk && Pose == ActionPose.None; } }
        public bool Asleep { get { return Frame == Sprite.Sleep; } }
        public bool Blinking { get { return Time >= blinkStart && Time < blinkStart + .15; } }

        public Companion(Rect area, int zoom)
        {
            Area = area;
            SetZoom(zoom);
            MoveTo(area.Right - Radius - 28, area.Bottom - 12, area);
            Leftward = true;
            patIndex = random.Next(Pats.Length);
            lineIndex = random.Next(Lines.Length);
            ScheduleIdle();
        }

        public static double Limit(double n, double min, double max)
        {
            return Math.Max(min, Math.Min(n, max));
        }

        public void MoveTo(double x, double y, Rect area)
        {
            Area = area;
            X = Limit(x, area.Left + Radius, area.Right - Radius);
            Y = Limit(y, area.Top + Height + 9, area.Bottom - 5);
        }

        public void SetZoom(int zoom)
        {
            Zoom = Math.Max(MinZoom, Math.Min(zoom, MaxZoom));
            MoveTo(X, Y, Area);
        }

        void ScheduleIdle()
        {
            blinkStart = Time + 2.4 + random.NextDouble() * 3.6;
            nextWave = Time + random.Next(55, 100);
        }

        void React(ActionPose pose, double seconds)
        {
            actionStart = Time;
            actionEnd = Time + seconds;
            Pose = pose;
            ScheduleIdle();
        }

        public void Say(string text, double seconds)
        {
            Voice = text;
            voiceStart = Time;
            voiceEnd = Time + seconds;
        }

        public void Welcome(int hour)
        {
            React(ActionPose.Greeting, 1.9);
            Say(hour < 5 ? "博士，还没睡吗？" :
                hour < 11 ? "早安，博士。今天也一起吧。" :
                hour < 14 ? "中午好，博士。吃过饭了吗？" :
                hour < 18 ? "下午好，博士。要喝杯茶吗？" :
                "晚上好，博士。辛苦啦。", 4);
        }

        public void Select(Mode mode)
        {
            bool waking = Mode == Mode.Sleep;
            Mode = mode;
            stride = 0;
            if (mode == Mode.Sleep) {
                React(ActionPose.Drowsy, 1.15);
                Say("我在这里眯一会儿……", 2.5);
            } else if (waking) {
                React(ActionPose.Waking, 1.05);
                Say("嗯……我醒啦，博士。", 2.4);
            } else if (mode == Mode.Walk) {
                Leftward = X > Area.Left + Area.Width / 2;
                React(ActionPose.None, 0);
                Say("一起走走吧。", 1.9);
            } else {
                React(ActionPose.Greeting, 1.3);
                Say("好，我就待在这里。", 2.5);
            }
        }

        public void Touch(bool head)
        {
            if (Mode == Mode.Sleep) {
                Select(Mode.Stay);
            } else if (head) {
                React(ActionPose.Pat, 2.1);
                Say(Pats[patIndex], 2.6);
                patIndex = (patIndex + 1) % Pats.Length;
            } else {
                React(ActionPose.Talk, 1.65);
                Say(Lines[lineIndex], 3.3);
                lineIndex = (lineIndex + 1) % Lines.Length;
            }
        }

        public void Lift()
        {
            Say(null, 0);
            React(ActionPose.Held, double.PositiveInfinity);
        }

        public void Release()
        {
            if (Pose != ActionPose.Held) return;
            if (Mode == Mode.Walk) Mode = Mode.Stay;
            React(Mode == Mode.Sleep ? ActionPose.Drowsy : ActionPose.Landing, .5);
        }

        public void Advance(double elapsed, bool pauseWalk)
        {
            Time += elapsed;
            if (Pose != ActionPose.None && Time >= actionEnd) Pose = ActionPose.None;
            if (Time >= voiceEnd) Voice = null;
            if (Time >= blinkStart + .15) blinkStart = Time + 2.6 + random.NextDouble() * 3.9;
            if (Mode == Mode.Stay && Pose == ActionPose.None && Time >= nextWave)
                React(ActionPose.Greeting, 1.3);

            if (!Walking || pauseWalk) return;
            // Don't teleport on resume after system sleep or a busy desktop.
            double dt = Math.Min(elapsed, .08);
            stride = (stride + dt / .72) % 1;
            double dx = dt * Height * .29;
            double next = X + (Leftward ? -dx : dx);
            if (next <= Area.Left + Radius) Leftward = false;
            if (next >= Area.Right - Radius) Leftward = true;
            MoveTo(next, Y, Area);
        }

        public Sprite Frame
        {
            get {
                switch (Pose) {
                    case ActionPose.Pat: return Sprite.Happy;
                    case ActionPose.Held: return Sprite.Lifted;
                    case ActionPose.Landing: return Sprite.Blink;
                    case ActionPose.Waking:
                    case ActionPose.Drowsy: return Sprite.Awake;
                    case ActionPose.Talk:
                    case ActionPose.Greeting:
                        return (int)(Age / .30) % 2 == 0 ? Sprite.Wave : Sprite.Wink;
                }
                if (Mode == Mode.Sleep) return Sprite.Sleep;
                if (Walking) return Steps[(int)(stride * 4)];
                return Blinking ? Sprite.Blink : Sprite.Stand;
            }
        }

        // Position changes accompany the drawn poses. Hops follow a parabolic
        // path with zero lift on contact, followed by a smaller rebound.
        public double LiftHeight
        {
            get {
                if (Pose == ActionPose.Held) return Height * .035;
                if (Walking) return Height * .026 * Math.Pow(Math.Sin(stride * 2 * Math.PI), 2);
                if (Pose == ActionPose.Greeting || Pose == ActionPose.Landing) {
                    double phase = Age / .39;
                    double amount = Pose == ActionPose.Landing ? .022 : .044;
                    if (phase >= 1) { phase = (phase - 1) * 1.55; amount *= .32; }
                    return Height * amount * Math.Max(0, 4 * phase * (1 - phase));
                }
                return 0;
            }
        }

        public double Tilt
        {
            get {
                if (Pose == ActionPose.Held) return 5.5 * Math.Sin(8 * Age);
                if (Pose == ActionPose.Pat) return -4 * Math.Sin(Age * 5);
                if (Pose == ActionPose.Greeting || Pose == ActionPose.Talk) return 2.5 * Math.Sin(Age * 6);
                if (Walking) return 1.7 * Math.Cos(stride * Math.PI * 2);
                return .72 * Math.Sin(Time * (Asleep ? 1.3 : 1.65));
            }
        }
    }
}
