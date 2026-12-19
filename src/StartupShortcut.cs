using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Theresa
{
    // The shortcut itself is the setting. Reading the menu never enables startup.
    sealed class StartupShortcut
    {
        const string Description = "特蕾西娅桌宠 · 登录时启动";
        readonly string folder;
        readonly string executable;

        public StartupShortcut() : this(
            Environment.GetFolderPath(Environment.SpecialFolder.Startup, Environment.SpecialFolderOption.DoNotVerify),
            Assembly.GetExecutingAssembly().Location) { }

        internal StartupShortcut(string folder, string executable)
        {
            this.folder = folder;
            this.executable = executable;
        }

        internal string LinkPath
        {
            get {
                if (string.IsNullOrEmpty(folder)) throw new DirectoryNotFoundException();
                return Path.Combine(folder, "特蕾西娅桌宠.lnk");
            }
        }

        public bool Enabled
        {
            get { return File.Exists(LinkPath) && ReadTarget() != null; }
            set {
                string path = LinkPath;
                if (File.Exists(path)) {
                    // Never replace or remove a shortcut made by someone else.
                    if (ReadTarget() == null) throw new IOException("同名快捷方式已存在。");
                    if (!value) File.Delete(path);
                    return;
                }
                if (!value) return;
                Directory.CreateDirectory(folder);
                UseLink(path, delegate(dynamic link) {
                    link.TargetPath = executable;
                    link.WorkingDirectory = Path.GetDirectoryName(executable);
                    link.Description = Description;
                    link.Save();
                });
                if (!File.Exists(path)) throw new IOException("快捷方式未保存。");
            }
        }

        internal string ReadTarget()
        {
            string target = null;
            UseLink(LinkPath, delegate(dynamic link) {
                if (link.Description == Description) target = link.TargetPath;
            });
            return target;
        }

        static void UseLink(string path, Action<dynamic> use)
        {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
            try {
                dynamic link = shell.CreateShortcut(path);
                try { use(link); }
                finally { Marshal.ReleaseComObject(link); }
            } finally { Marshal.ReleaseComObject(shell); }
        }
    }
}
