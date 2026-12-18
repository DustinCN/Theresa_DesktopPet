using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Theresa
{
    sealed class ChatWindow : Window
    {
        readonly FrameworkElement ui;
        readonly BitmapSource portrait;
        readonly TextBox input;
        readonly StackPanel messages;
        readonly ScrollViewer scroll;
        readonly LocalModel model = new LocalModel();
        Dialogue dialogue = new Dialogue();
        CancellationTokenSource pending;
        bool ai, closed;
        static readonly Brush Pink = Paint("#F7E9ED"), Wine = Paint("#A33E61"), Ink = Paint("#443542");

        static Brush Paint(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        T Find<T>(string name) where T : FrameworkElement { return (T)ui.FindName(name); }
        Button ButtonFor(string name) { return Find<Button>(name); }

        public ChatWindow(Artwork art)
        {
            Title = "特蕾西娅 · 聊天";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            WindowStartupLocation = WindowStartupLocation.Manual;
            ShowInTaskbar = false;
            Width = 416;
            Height = 568;
            using (var stream = Artwork.Resource("Chat.xaml"))
                Content = ui = (FrameworkElement)XamlReader.Load(stream);
            portrait = art.Portrait;
            Find<Image>("Portrait").Source = portrait;
            messages = Find<StackPanel>("Messages");
            scroll = Find<ScrollViewer>("Scroll");
            input = Find<TextBox>("Input");
            input.TextChanged += delegate { Find<TextBlock>("Placeholder").Visibility = input.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
            input.PreviewKeyDown += delegate(object s, KeyEventArgs e) {
                if (e.Key != Key.Return || Keyboard.Modifiers != ModifierKeys.None) return;
                e.Handled = true;
                if (pending == null) Send(input.Text);
            };
            Find<Border>("DragHeader").MouseLeftButtonDown += delegate { DragMove(); };
            ButtonFor("Dismiss").Click += delegate { Close(); };
            ButtonFor("Clear").Click += delegate {
                model.Dispose();
                messages.Children.Clear();
                dialogue = new Dialogue();
                Bubble(Dialogue.Hello, false);
                FocusEditor();
            };
            ButtonFor("Story").Click += delegate { Choose(false); };
            ButtonFor("AI").Click += delegate { Choose(true); };
            ButtonFor("Install").Click += delegate {
                if (pending != null) pending.Cancel(); else Install();
            };
            ButtonFor("Send").Click += delegate {
                if (pending != null) pending.Cancel(); else Send(input.Text);
            };
            ButtonFor("Tired").Click += delegate { Send("今天好累啊。"); };
            ButtonFor("Amiya").Click += delegate { Send("给我讲讲小阿米娅的事吧。"); };
            ButtonFor("Flowers").Click += delegate { Send("还记得那片白花吗？"); };
            PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.Key == Key.Escape) Close();
            };
            Closed += delegate {
                closed = true;
                if (pending != null) pending.Cancel();
                model.Dispose();
            };
            Choose(LocalModel.Installed);
            Bubble(Dialogue.Hello, false);
        }

        public void Place(Companion pet)
        {
            Rect area = pet.Area;
            Height = Math.Min(568, area.Height);
            Width = Math.Min(416, area.Width);
            double left = pet.X - pet.Radius - Width;
            if (left < area.Left) left = pet.X + pet.Radius;
            Left = Companion.Limit(left, area.Left, area.Right - Width);
            Top = Companion.Limit(pet.Y + 14 - Height, area.Top, area.Bottom - Height);
        }

        public void FocusEditor()
        {
            if (input.IsVisible) Keyboard.Focus(input);
        }

        void Choose(bool useAI)
        {
            ai = useAI;
            if (!ai) model.Dispose();
            bool install = ai && !LocalModel.Installed;
            ButtonFor("Story").Background = ai ? Pink : Ink;
            ButtonFor("Story").Foreground = ai ? Wine : Brushes.White;
            ButtonFor("AI").Background = !ai ? Pink : Ink;
            ButtonFor("AI").Foreground = !ai ? Wine : Brushes.White;
            Find<TextBlock>("ModeHint").Text = !ai ? "预设台词 · 可追问「后来呢」 · 关闭即清空" :
                install ? "可选下载 · 聊天内容仅留在本机" : "本机生成 · 可能偏离剧情 · 关闭即清空";
            Find<Border>("InstallPanel").Visibility = install ? Visibility.Visible : Visibility.Collapsed;
            Find<Border>("Composer").Visibility = install ? Visibility.Collapsed : Visibility.Visible;
            Find<WrapPanel>("Suggestions").Visibility = install ? Visibility.Collapsed : Visibility.Visible;
            FocusEditor();
        }

        TextBlock Bubble(string words, bool user)
        {
            var text = new TextBlock {
                Text = words, TextWrapping = TextWrapping.Wrap, LineHeight = 23, FontSize = 14,
                Foreground = user ? Brushes.White : Ink
            };
            var row = new StackPanel { Orientation = Orientation.Horizontal,
                HorizontalAlignment = user ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 14) };
            if (!user) {
                var face = new Image {
                    Width = 34, Height = 34, Source = portrait, VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 0, 8, 0), Clip = new EllipseGeometry(new Point(17,17),17,17)
                };
                RenderOptions.SetBitmapScalingMode(face, BitmapScalingMode.HighQuality);
                row.Children.Add(face);
            }
            row.Children.Add(new Border {
                Background = user ? Wine : Brushes.White, BorderThickness = new Thickness(1),
                BorderBrush = user ? Wine : Paint("#F0DDE3"), Padding = new Thickness(12,8,12,8),
                CornerRadius = user ? new CornerRadius(15,4,15,15) : new CornerRadius(4,15,15,15),
                Child = text, MaxWidth = 260
            });
            messages.Children.Add(row);
            if (messages.Children.Count > 100) messages.Children.RemoveAt(0);
            scroll.ScrollToEnd();
            return text;
        }

        void Busy(bool value)
        {
            if (value) pending = new CancellationTokenSource();
            else { pending.Dispose(); pending = null; }
            foreach (string id in new[] { "AI", "Story", "Clear", "Tired", "Amiya", "Flowers" })
                ButtonFor(id).IsEnabled = !value;
            ButtonFor("Send").Content = value ? "停止" : "发送";
            if (!value) FocusEditor();
        }

        async void Install()
        {
            Busy(true);
            var progress = Find<TextBlock>("Progress");
            var status = new Progress<string>(s => { if (pending != null && !closed) progress.Text = s; });
            ButtonFor("Install").Content = "暂停下载";
            try {
                var token = pending.Token;
                await Task.Run(() => LocalModel.Install(status, token), token);
                if (!closed) Choose(true);
            } catch (Exception e) {
                progress.Text = pending.IsCancellationRequested ? "下载已暂停，进度保存在本机。" :
                    e is InvalidDataException || e is NotSupportedException ? e.Message :
                    "暂时无法完成下载，请检查网络和剩余空间。可续传或切回剧情对话。";
            } finally {
                ButtonFor("Install").Content = "继续下载";
                Busy(false);
            }
        }

        async void Send(string words)
        {
            words = words.Trim();
            if (words.Length == 0 || pending != null) return;
            if (input.Text.Trim() == words) input.Clear();
            Bubble(words, true);
            Busy(true);
            var answer = Bubble(ai ? "正在准备本地模型…" : "…", false);
            try {
                string reply;
                if (ai) {
                    reply = await model.Reply(dialogue, words, delegate(string s) {
                        answer.Text = s;
                        scroll.ScrollToEnd();
                    }, pending.Token);
                } else {
                    await Task.Delay(320, pending.Token);
                    reply = dialogue.Story(words);
                }
                answer.Text = reply;
                dialogue.Remember(words, reply);
            } catch (Exception e) {
                model.Dispose();
                answer.Text = pending.IsCancellationRequested ? "已停止。" :
                    e is InvalidOperationException || e is TimeoutException ? e.Message :
                    "本地回复暂时中断。请重试，或切换到剧情对话。";
                if (input.Text.Length == 0) input.Text = words;
            } finally {
                scroll.ScrollToEnd();
                Busy(false);
            }
        }
    }
}
