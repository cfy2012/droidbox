using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DroidBox
{
    // DroidBox：在电脑上一键跑一个安卓手机（Google 官方模拟器 + 屏幕镜像）
    // 目录约定（程序旁边）：
    //   DroidBox.exe
    //   kit\emulator\emulator.exe
    //   kit\system-images\android-33\google_apis\x86_64\*.img
    //   kit\platform-tools\adb.exe
    //   kit\scrcpy\scrcpy.exe
    class Box : Form
    {
        TextBox log;
        Button btnStart, btnApk, btnStop;
        Label status;
        string root, avdHome;
        const string AvdName = "droidbox";

        public Box()
        {
            Text = "DroidBox · 电脑上的安卓手机";
            Size = new Size(640, 470);
            MinimumSize = new Size(540, 390);
            BackColor = Color.FromArgb(22, 22, 24);
            ForeColor = Color.FromArgb(235, 235, 235);
            Font = new Font("Microsoft YaHei UI", 9f);
            StartPosition = FormStartPosition.CenterScreen;

            root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "kit");
            var a = Environment.GetCommandLineArgs();
            for (int i = 1; i < a.Length - 1; i++) if (a[i] == "--sdk") root = a[i + 1];
            avdHome = PickAvdHome();

            var title = new Label();
            title.Text = "DroidBox";
            title.Font = new Font("Microsoft YaHei UI", 16f, FontStyle.Bold);
            title.ForeColor = Color.White;
            title.SetBounds(22, 14, 300, 34);
            Controls.Add(title);

            status = new Label();
            status.Text = "未启动";
            status.ForeColor = Color.FromArgb(150, 150, 150);
            status.SetBounds(24, 50, 580, 22);
            Controls.Add(status);

            btnStart = MakeButton("启动手机", 24, 82, 160, 46, Color.FromArgb(16, 108, 74));
            btnStart.Click += (s, e) => Run("start");
            Controls.Add(btnStart);

            btnApk = MakeButton("安装 APK", 196, 82, 140, 46, Color.FromArgb(46, 46, 52));
            btnApk.Click += (s, e) => Run("apk");
            Controls.Add(btnApk);

            btnStop = MakeButton("关闭手机", 348, 82, 140, 46, Color.FromArgb(46, 46, 52));
            btnStop.Click += (s, e) => KillEmulator();
            Controls.Add(btnStop);

            log = new TextBox();
            log.Multiline = true;
            log.ScrollBars = ScrollBars.Vertical;
            log.ReadOnly = true;
            log.BackColor = Color.FromArgb(14, 14, 16);
            log.ForeColor = Color.FromArgb(170, 210, 190);
            log.BorderStyle = BorderStyle.None;
            log.Font = new Font("Consolas", 9f);
            log.SetBounds(24, 144, 576, 270);
            log.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            Controls.Add(log);

            Say("组件目录：" + root);
            PrepareKit();

            // 屁股后面带 --auto 就直接开跑（桌面快捷方式 / 命令行用）
            foreach (var s in a)
                if (s == "--auto")
                    Shown += (o, e) => Run("start");
        }

        // 第一次运行：把同目录下的组件包解开成 kit\，分卷自动合并
        void PrepareKit()
        {
            string emu = Path.Combine(root, @"emulator\emulator.exe");
            string img = Path.Combine(root, @"system-images\android-33\google_apis\x86_64\system.img");
            if (File.Exists(emu) && File.Exists(img)) return;

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string p1 = Path.Combine(baseDir, "DroidBox-Kit-1.zip");
            if (File.Exists(p1) && !File.Exists(emu))
            {
                Say("解压组件包 1/2（emulator、adb）…");
                try { Extract(p1, baseDir); } catch (Exception ex) { Say("! 解压失败：" + ex.Message); }
            }

            string first = Path.Combine(baseDir, "DroidBox-Kit-2.zip.001");
            if (File.Exists(first) && !File.Exists(img))
            {
                string joined = Path.Combine(baseDir, "DroidBox-Kit-2.zip");
                try
                {
                    if (!File.Exists(joined))
                    {
                        Say("合并系统镜像分卷…");
                        using (var o = File.Create(joined))
                            for (int i = 1; ; i++)
                            {
                                string part = Path.Combine(baseDir, string.Format("DroidBox-Kit-2.zip.{0:000}", i));
                                if (!File.Exists(part)) break;
                                using (var f = File.OpenRead(part)) f.CopyTo(o, 4 << 20);
                            }
                    }
                    Say("解压组件包 2/2（Android 13 系统镜像，约 8G，慢点）…");
                    Extract(joined, baseDir);
                    try { File.Delete(joined); } catch { }
                }
                catch (Exception ex) { Say("! 解压失败：" + ex.Message); }
            }

            if (File.Exists(emu) && File.Exists(img)) Say("组件就绪");
            else Say("! 组件不完整：需要 DroidBox-Kit-1.zip 与 DroidBox-Kit-2.zip.001~004 放在本程序同目录");
        }

        void Extract(string zipPath, string dir)
        {
            using (var z = System.IO.Compression.ZipFile.OpenRead(zipPath))
                foreach (var e in z.Entries)
                {
                    if (string.IsNullOrEmpty(e.Name)) continue;
                    string t = Path.Combine(dir, e.FullName.Replace('/', Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(Path.GetDirectoryName(t));
                    e.ExtractToFile(t, true);
                }
        }

        // 选一个剩余空间最大的盘放虚拟机（模拟器要预占 8G 左右）
        string PickAvdHome()
        {
            string best = null; long max = 0;
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType != DriveType.Fixed || !d.IsReady) continue;
                    if (d.AvailableFreeSpace > max) { max = d.AvailableFreeSpace; best = d.RootDirectory.FullName; }
                }
                catch { }
            }
            if (best != null && max > 12L * 1024 * 1024 * 1024)
                return Path.Combine(best, "DroidBoxAVD");
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DroidBox", "avd");
        }

        Button MakeButton(string text, int x, int y, int w, int h, Color back)
        {
            var b = new Button();
            b.Text = text;
            b.SetBounds(x, y, w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = back;
            b.ForeColor = Color.White;
            b.Font = new Font("Microsoft YaHei UI", 10f);
            b.Cursor = Cursors.Hand;
            return b;
        }

        void Say(string s)
        {
            if (log.InvokeRequired) { log.BeginInvoke(new Action(() => Say(s))); return; }
            log.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s + Environment.NewLine);
        }

        void Stat(string s)
        {
            if (status.InvokeRequired) { status.BeginInvoke(new Action(() => Stat(s))); return; }
            status.Text = s;
        }

        void Run(string mode)
        {
            btnStart.Enabled = btnApk.Enabled = false;
            Task.Run(() =>
            {
                try
                {
                    if (mode == "apk") { InstallPicked(); return; }

                    if (Online()) { Say("手机已经开着，直接开画面"); StartMirror(); return; }
                    if (!File.Exists(EmuPath)) { Say("! kit 组件包不完整，找不到 emulator.exe"); return; }

                    EnsureAvd();
                    Stat("正在启动安卓…");
                    Say("启动模拟器（首次开机约 1 分钟）");
                    Start(EmuPath, "-avd " + AvdName + " -no-snapshot -no-boot-anim -gpu swiftshader_indirect -memory 2048 -partition-size 2047", false);
                    Thread.Sleep(3000);

                    if (!WaitBoot(300))
                    {
                        Say("! 开机超时。检查：BIOS 里开 VT-x/SVM，Windows 里开“虚拟机平台”或 Hyper-V；内存至少留 3G。");
                        return;
                    }
                    Say("安卓已开机");
                    Stat("就绪");
                    StartMirror();
                }
                catch (Exception ex) { Say("! " + ex.Message); }
                finally
                {
                    Action re = () => { btnStart.Enabled = btnApk.Enabled = true; };
                    if (btnStart.InvokeRequired) btnStart.BeginInvoke(re); else re();
                }
            });
        }

        string EmuPath { get { return Path.Combine(root, @"emulator\emulator.exe"); } }
        string AdbPath { get { return Path.Combine(root, @"platform-tools\adb.exe"); } }

        void Env()
        {
            Environment.SetEnvironmentVariable("ANDROID_SDK_ROOT", root);
            Environment.SetEnvironmentVariable("ANDROID_HOME", root);
            Environment.SetEnvironmentVariable("ANDROID_AVD_HOME", avdHome);
        }

        Process Start(string exe, string args, bool quiet)
        {
            Env();
            var psi = new ProcessStartInfo(exe, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            if (quiet) { psi.RedirectStandardOutput = true; psi.RedirectStandardError = true; }
            return Process.Start(psi);
        }

        string Adb(string args)
        {
            if (!File.Exists(AdbPath)) return "";
            var p = Start(AdbPath, args, true);
            string o = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
            p.WaitForExit(60000);
            return o;
        }

        bool Online()
        {
            try { return Adb("devices").Contains("emulator-5554\tdevice"); }
            catch { return false; }
        }

        void EnsureAvd()
        {
            string dir = Path.Combine(avdHome, AvdName + ".avd");
            string ini = Path.Combine(avdHome, AvdName + ".ini");
            Directory.CreateDirectory(dir);
            File.WriteAllText(ini,
                "avd.ini.encoding=UTF-8" + Environment.NewLine +
                "path=" + dir + Environment.NewLine +
                "target=android-33" + Environment.NewLine);
            string cfg = Path.Combine(dir, "config.ini");
            if (!File.Exists(cfg))
            {
                Say("首次运行：创建虚拟机");
                File.WriteAllText(cfg,
                    "avd.ini.encoding=UTF-8" + Environment.NewLine +
                    "abi.type=x86_64" + Environment.NewLine +
                    "hw.cpu.arch=x86_64" + Environment.NewLine +
                    "hw.cpu.ncore=4" + Environment.NewLine +
                    "hw.ramSize=2048M" + Environment.NewLine +
                    "vm.heapSize=256M" + Environment.NewLine +
                    "disk.dataPartition.size=2047M" + Environment.NewLine +
                    "hw.lcd.width=1080" + Environment.NewLine +
                    "hw.lcd.height=2340" + Environment.NewLine +
                    "hw.lcd.density=440" + Environment.NewLine +
                    "hw.keyboard=yes" + Environment.NewLine +
                    "hw.mainKeys=no" + Environment.NewLine +
                    "hw.gpu.enabled=yes" + Environment.NewLine +
                    "hw.gpu.mode=swiftshader_indirect" + Environment.NewLine +
                    "hw.audioInput=no" + Environment.NewLine +
                    "hw.audioOutput=yes" + Environment.NewLine +
                    "image.sysdir.1=system-images\\android-33\\google_apis\\x86_64\\" + Environment.NewLine +
                    "skin.dynamic=yes" + Environment.NewLine +
                    "tag.id=google_apis" + Environment.NewLine +
                    "tag.display=Google APIs" + Environment.NewLine +
                    "showDeviceFrame=no" + Environment.NewLine);
            }
        }

        bool WaitBoot(int seconds)
        {
            var sw = Stopwatch.StartNew();
            while (sw.Elapsed.TotalSeconds < seconds)
            {
                try { if (Adb("shell getprop sys.boot_completed").Trim().Contains("1")) return true; }
                catch { }
                Thread.Sleep(4000);
            }
            return false;
        }

        void InstallPicked()
        {
            string file = null;
            var t = new Thread(() =>
            {
                using (var d = new OpenFileDialog())
                {
                    d.Title = "选择要装进手机的 APK";
                    d.Filter = "安卓应用 (*.apk)|*.apk";
                    d.Multiselect = true;
                    if (d.ShowDialog() == DialogResult.OK) file = string.Join("|", d.FileNames);
                }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (string.IsNullOrEmpty(file)) { Stat("已取消"); return; }
            if (!Online()) { Say("! 手机还没启动，先点“启动手机”"); return; }

            foreach (var f in file.Split('|'))
            {
                Say("安装 " + Path.GetFileName(f) + " …");
                var o = Adb("install -r \"" + f + "\"");
                Say(o.Trim().Contains("Success") ? "  装好了" : "  " + o.Trim());
            }
            Stat("APK 安装完成");
        }

        void StartMirror()
        {
            Say("手机窗口应该已经弹出来了（任务栏里叫 Android Emulator）");
            Thread.Sleep(800);
        }

        void KillEmulator()
        {
            Say("关闭手机…");
            try { Adb("emu kill"); } catch { }
            Thread.Sleep(1500);
            foreach (var n in new[] { "qemu-system-x86_64-headless", "qemu-system-x86_64", "scrcpy" })
                foreach (var p in Process.GetProcessesByName(n))
                    try { p.Kill(); } catch { }
            Stat("已关闭");
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.Run(new Box());
        }
    }
}
