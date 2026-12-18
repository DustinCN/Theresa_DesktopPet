using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Theresa
{
    // Everything downloaded stays under the current user's local application data.
    // No listener or model is started by the desktop pet until AI chat is selected.
    sealed class LocalModel : IDisposable
    {
        const string EngineUrl = "https://github.com/ggml-org/llama.cpp/releases/download/b13435/llama-b13435-bin-win-cpu-x64.zip";
        const string EngineHash = "370cb8d2d0c1735a5fb83eec6d4a6916f39566b9fbb864baee9f0d409b47189c";
        const string ModelUrl = "https://huggingface.co/unsloth/Qwen3-4B-Instruct-2507-GGUF/resolve/a06e946bb6b655725eafa393f4a9745d460374c9/Qwen3-4B-Instruct-2507-Q4_K_M.gguf";
        const string ModelHash = "3605803b982cb64aead44f6c1b2ae36e3acdb41d8e46c8a94c6533bc4c67e597";
        const long EngineBytes = 27614131, ModelBytes = 2497281120L;
        static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TheresaDesktopPet", "AI");
        static readonly string Bin = Path.Combine(Folder, "cpu-b13435");
        static readonly string Exe = Path.Combine(Bin, "llama-server.exe");
        static readonly string Model = Path.Combine(Folder, "Qwen3-4B-2507-Q4_K_M.gguf");
        public static bool Installed {
            get { return File.Exists(Exe) && File.Exists(Model) && new FileInfo(Model).Length == ModelBytes; }
        }

        public static async Task Install(IProgress<string> status, CancellationToken cancel)
        {
            if (!Environment.Is64BitOperatingSystem || Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE") == "ARM64")
                throw new NotSupportedException("本地 AI 需要 x64 版 Windows。");
            Directory.CreateDirectory(Folder);
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            using (var client = new HttpClient { Timeout = TimeSpan.FromMinutes(3) }) {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("TheresaDesktopPet/1.1");
                if (!File.Exists(Exe)) {
                    string archive = Path.Combine(Folder, "cpu-b13435.zip");
                    await Download(client, EngineUrl, archive, EngineHash, EngineBytes, "运行组件", status, cancel);
                    status.Report("正在准备运行组件…");
                    string stage = Bin + "-" + Guid.NewGuid().ToString("N");
                    ZipFile.ExtractToDirectory(archive, stage);
                    if (!File.Exists(Path.Combine(stage, "llama-server.exe"))) throw new InvalidDataException("运行组件不完整。");
                    if (Directory.Exists(Bin)) Directory.Move(Bin, stage + "-old");
                    Directory.Move(stage, Bin);
                    File.Delete(archive);
                }
                await Download(client, ModelUrl, Model, ModelHash, ModelBytes, "聊天模型", status, cancel);
            }
        }

        internal static async Task Download(HttpClient client, string url, string path, string sha, long size,
            string label, IProgress<string> status, CancellationToken cancel)
        {
            string temp = path + ".part";
            long offset = File.Exists(temp) ? new FileInfo(temp).Length : 0;
            if (offset > size) offset = 0;
            if (offset < size) {
                status.Report("正在连接，准备下载" + label + "…");
                using (var request = new HttpRequestMessage(HttpMethod.Get, url)) {
                    if (offset > 0) request.Headers.Range = new RangeHeaderValue(offset, null);
                    using (var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel)) {
                        response.EnsureSuccessStatusCode();
                        if (response.StatusCode == HttpStatusCode.PartialContent) {
                            var range = response.Content.Headers.ContentRange;
                            if (range == null || range.From != offset || range.Length != size)
                                throw new InvalidDataException("无法续传，请稍后重试。");
                        } else offset = 0;
                        using (var source = await response.Content.ReadAsStreamAsync())
                        using (var destination = new FileStream(temp, offset == 0 ? FileMode.Create : FileMode.Append,
                            FileAccess.Write, FileShare.None, 131072, true))
                        using (cancel.Register(response.Dispose)) {
                            if (source.CanTimeout) source.ReadTimeout = 90000;
                            var watch = Stopwatch.StartNew();
                            var buffer = new byte[131072];
                            int read;
                            while ((read = await source.ReadAsync(buffer, 0, buffer.Length, cancel)) > 0) {
                                offset += read;
                                if (offset > size) throw new InvalidDataException("文件大小不符，已停止下载。");
                                await destination.WriteAsync(buffer, 0, read, cancel);
                                if (watch.ElapsedMilliseconds >= 250) {
                                    status.Report(string.Format("{0}   {1:P0}   {2} / {3} MB", label, (double)offset / size, offset / 1000000, size / 1000000));
                                    watch.Restart();
                                }
                            }
                        }
                    }
                }
            }
            cancel.ThrowIfCancellationRequested();
            if (offset != size) throw new IOException("下载未完成，可点击继续。");
            status.Report("正在校验" + label + "…");
            string actual;
            using (var hash = SHA256.Create())
            using (var file = File.OpenRead(temp))
                actual = BitConverter.ToString(hash.ComputeHash(file)).Replace("-", "");
            if (!actual.Equals(sha, StringComparison.OrdinalIgnoreCase)) {
                File.Delete(temp);
                throw new InvalidDataException("文件校验失败，已丢弃，请重新下载。");
            }
            cancel.ThrowIfCancellationRequested();
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        Process process;
        HttpClient local;

        async Task Start(CancellationToken token)
        {
            if (process != null && !process.HasExited) return;
            Dispose();
            if (!Installed) throw new InvalidOperationException("本地模型未安装完整。");
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            string key = Guid.NewGuid().ToString("N");
            var start = new ProcessStartInfo {
                FileName = Exe, WorkingDirectory = Bin,
                Arguments = "-m \"" + Model + "\" --host 127.0.0.1 --port " + port +
                    " --api-key " + key + " --no-webui --log-disable -c 6144 -np 1 -t " +
                    Math.Min(8, Math.Max(1, Environment.ProcessorCount / 2)),
                UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden
            };
            local = new HttpClient(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false }) {
                BaseAddress = new Uri("http://127.0.0.1:" + port + "/"), Timeout = TimeSpan.FromMinutes(3)
            };
            local.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
            process = Process.Start(start);
            var startup = Stopwatch.StartNew();
            while (startup.Elapsed.TotalSeconds < 120) {
                await Task.Delay(320, token);
                if (process.HasExited) throw new InvalidOperationException("模型启动失败，请检查可用内存与 CPU。");
                try {
                    using (var health = await local.GetAsync("health", token)) {
                        if (health.IsSuccessStatusCode) return;
                    }
                } catch (HttpRequestException) { }
            }
            throw new TimeoutException("模型加载超时。");
        }

        internal static string RequestBody(Dialogue dialogue, string input)
        {
            var messages = new List<object> { new { role = "system", content = Dialogue.Persona } };
            int budget = 2200;
            for (int i = dialogue.History.Count - 1; i >= 0; i--) {
                var pair = dialogue.History[i];
                budget -= pair.Key.Length + pair.Value.Length;
                if (budget < 0) break;
                messages.Insert(1, new { role = "assistant", content = pair.Value });
                messages.Insert(1, new { role = "user", content = pair.Key });
            }
            messages.Add(new { role = "user", content = input });
            return new JavaScriptSerializer().Serialize(new {
                messages, temperature = .72, top_p = .85, max_tokens = 240, stream = true
            });
        }

        internal static string Delta(string data)
        {
            var obj = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(data);
            var choice = (Dictionary<string,object>)((System.Collections.ArrayList)obj["choices"])[0];
            var delta = (Dictionary<string,object>)choice["delta"];
            return delta.ContainsKey("content") ? delta["content"] as string : null;
        }

        public async Task<string> Reply(Dialogue dialogue, string input, Action<string> update, CancellationToken cancel)
        {
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel)) {
                timeout.CancelAfter(TimeSpan.FromMinutes(4));
                var token = timeout.Token;
                await Start(token);
                update("正在想你的话…");
                var result = new StringBuilder();
                using (var request = new HttpRequestMessage(HttpMethod.Post, "v1/chat/completions")) {
                    request.Content = new StringContent(RequestBody(dialogue, input), Encoding.UTF8, "application/json");
                    using (var response = await local.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token)) {
                        response.EnsureSuccessStatusCode();
                        using (token.Register(response.Dispose))
                        using (var reader = new StreamReader(await response.Content.ReadAsStreamAsync(), Encoding.UTF8)) {
                            string line;
                            while ((line = await reader.ReadLineAsync()) != null) {
                                token.ThrowIfCancellationRequested();
                                if (!line.StartsWith("data:")) continue;
                                var data = line.Substring(5).Trim();
                                if (data == "[DONE]") break;
                                var piece = Delta(data);
                                if (!string.IsNullOrEmpty(piece)) {
                                    result.Append(piece);
                                    update(result.ToString());
                                }
                            }
                        }
                    }
                }
                token.ThrowIfCancellationRequested();
                if (result.Length == 0) throw new IOException("没有收到回答，请重试。");
                return result.ToString().Trim();
            }
        }

        public void Dispose()
        {
            if (local != null) { local.Dispose(); local = null; }
            if (process == null) return;
            try { if (!process.HasExited) process.Kill(); }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
            process.Dispose();
            process = null;
        }
    }
}
