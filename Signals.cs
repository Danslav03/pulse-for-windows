using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using WF = System.Windows.Forms;
using Color = System.Windows.Media.Color;
using Panel = System.Windows.Controls.Panel;

namespace PulseDesktop
{
    public partial class Island
    {
        [DllImport("user32.dll")]
        static extern IntPtr GetKeyboardLayout(uint id);
        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr h, out uint id);
        [StructLayout(LayoutKind.Sequential)]
        struct PadBattery
        {
            public byte Type, Level;
        }

        [DllImport("xinput1_4.dll")]
        static extern uint XInputGetBatteryInformation(uint index, byte type, out PadBattery info);
        [DllImport("shell32.dll")]
        static extern int SHGetKnownFolderPath(ref Guid id, uint flags, IntPtr token, out IntPtr path);
        string plug = "", currentLang = "", outputDevice = "", drives = "", access = "", batteries = "", download = "", deviceText = "";
        bool signalsBusy, caps, signalsFirst = true, lowPower;
        int levelBefore = -3, brightBefore = -1;
        long lastAlarm;
        readonly Dictionary<string, long> partials = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        DateTime lastScan = DateTime.UtcNow;
        string steamPrev = "";
        static string ReadLanguage()
        {
            try
            {
                uint id;
                var th = GetWindowThreadProcessId(Native.GetForegroundWindow(), out id);
                return CultureInfo.GetCultureInfo((int)(GetKeyboardLayout(th).ToInt64() & 65535)).TwoLetterISOLanguageName.ToUpperInvariant();
            }
            catch
            {
                return "";
            }
        }

        static int Brightness()
        {
            try
            {
                using (var q = new System.Management.ManagementObjectSearcher(@"root\WMI", "SELECT CurrentBrightness FROM WmiMonitorBrightness"))
                using (var items = q.Get())
                    foreach (var item in items)
                        using (item)
                            return Convert.ToInt32(item["CurrentBrightness"]);
            }
            catch
            {
            }

            return -1;
        }

        static bool SensorActive(string kind)
        {
            try
            {
                using (var root = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\" + kind))
                {
                    if (root == null)
                        return false;
                    foreach (string id in root.GetSubKeyNames())
                        using (var entry = root.OpenSubKey(id))
                        {
                            if (entry == null)
                                continue;
                            if (id == "NonPackaged")
                            {
                                foreach (string name in entry.GetSubKeyNames())
                                    using (var app = entry.OpenSubKey(name))
                                        if (InUse(app))
                                            return true;
                            }
                            else if (InUse(entry))
                                return true;
                        }
                }
            }
            catch
            {
            }

            return false;
        }

        static bool InUse(Microsoft.Win32.RegistryKey k)
        {
            return k != null && Convert.ToInt64(k.GetValue("LastUsedTimeStart", 0L)) > 0L && Convert.ToInt64(k.GetValue("LastUsedTimeStop", -1L)) == 0;
        }

        static string PowerDevices()
        {
            var lines = new List<string>();
            try
            {
                for (uint i = 0; i < 4; i++)
                {
                    PadBattery b;
                    if (XInputGetBatteryInformation(i, 0, out b) == 0 && b.Type > 1 && b.Level <= 3)
                        lines.Add("Xbox " + (i + 1) + "  " + new[] { Ui.Text("разряжен"), Ui.Text("низкий"), Ui.Text("средний"), Ui.Text("полный") }[b.Level]);
                }
            }
            catch
            {
            }

            try
            {
                const string key = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
                var paired = Player.AwaitResult(Windows.Devices.Enumeration.DeviceInformation.FindAllAsync("System.Devices.Present:=System.StructuredQueryType.Boolean#True", new[] { key }, Windows.Devices.Enumeration.DeviceInformationKind.Device));
                foreach (var item in paired)
                {
                    object value;
                    if (!item.Properties.TryGetValue(key, out value) || value == null)
                        continue;
                    int pct = Convert.ToInt32(value);
                    if (pct >= 0 && pct <= 100 && item.Name != "")
                        lines.Add(item.Name + "   " + pct + "%");
                }
            }
            catch
            {
            }

            return String.Join("    •    ", lines.Distinct().Take(8));
        }

        static string SteamProgress(string dir)
        {
            try
            {
                if (!Directory.Exists(dir))
                    return "";
                foreach (var f in Directory.EnumerateFiles(dir, "appmanifest_*.acf").Take(512))
                {
                    if (new FileInfo(f).Length > 600000)
                        continue;
                    string t = File.ReadAllText(f);
                    Func<string, long> number = k =>
                    {
                        long n;
                        return Int64.TryParse(Regex.Match(t, "\"" + k + "\"\\s*\"(\\d+)\"").Groups[1].Value, out n) ? n : 0;
                    };
                    long bytes = number("BytesDownloaded"), total = number("BytesToDownload"), state = number("StateFlags");
                    if (total > 0 && bytes < total && (state & 0x100000) != 0)
                        return "Steam   " + Math.Floor(bytes * 100d / total) + "%";
                }
            }
            catch
            {
            }

            return "";
        }

        static string Steam()
        {
            try
            {
                string path = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", "") as string;
                if (String.IsNullOrWhiteSpace(path))
                    return "";
                string dir = Path.Combine(path, "steamapps"), current = SteamProgress(dir);
                if (current != "")
                    return current;
                string libs = Path.Combine(dir, "libraryfolders.vdf");
                if (!File.Exists(libs) || new FileInfo(libs).Length > 1000000)
                    return "";
                foreach (Match m in Regex.Matches(File.ReadAllText(libs), "\"path\"\\s*\"([^\"]+)\""))
                {
                    string other = m.Groups[1].Value.Replace(@"\\", @"\");
                    if (!Regex.IsMatch(other, @"^[A-Za-z]:[\\/]"))
                        continue;
                    string folder = Path.Combine(other, "steamapps");
                    if (String.Equals(Path.GetFullPath(dir), Path.GetFullPath(folder), StringComparison.OrdinalIgnoreCase))
                        continue;
                    current = SteamProgress(folder);
                    if (current != "")
                        return current;
                }
            }
            catch
            {
            }

            return "";
        }

        static string DownloadFolder()
        {
            var id = new Guid("374DE290-123F-4565-9164-39C4925E467B");
            IntPtr p;
            if (SHGetKnownFolderPath(ref id, 0, IntPtr.Zero, out p) != 0)
                return "";
            try
            {
                return Marshal.PtrToStringUni(p);
            }
            finally
            {
                Marshal.FreeCoTaskMem(p);
            }
        }

        string ScanBrowser(string path, out string done)
        {
            done = "";
            long delta = 0;
            var current = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!Directory.Exists(path))
                    return "";
                foreach (string ext in new[]
                {
                    "*.crdownload",
                    "*.part",
                    "*.opdownload"
                }

                )
                {
                    foreach (string f in Directory.EnumerateFiles(path, ext).Take(100))
                    {
                        try
                        {
                            var info = new FileInfo(f);
                            if (info.LastWriteTimeUtc < DateTime.UtcNow.AddMinutes(-20))
                                continue;
                            long bytes = info.Length, old;
                            current[f] = bytes;
                            if (partials.TryGetValue(f, out old))
                                delta += Math.Max(0, bytes - old);
                        }
                        catch
                        {
                        }
                    }
                }

                foreach (string old in partials.Keys.Except(current.Keys))
                {
                    string final = Path.ChangeExtension(old, null);
                    if (File.Exists(final) && File.GetLastWriteTimeUtc(final) > lastScan.AddSeconds(-4))
                        done = Ui.Text("Загружено  ·  ") + Path.GetFileName(final);
                }

                double seconds = Math.Max(.1, (DateTime.UtcNow - lastScan).TotalSeconds);
                partials.Clear();
                foreach (var kv in current)
                    partials[kv.Key] = kv.Value;
                lastScan = DateTime.UtcNow;
                if (current.Count > 0)
                    return "↓ " + current.Count + (delta == 0 ? "" : "    " + (delta / 1048576d / seconds).ToString("0.0") + Ui.Text(" МБ/с"));
            }
            catch
            {
            }

            return "";
        }

        void Toast(string message)
        {
            if (!open && !guard && !conceal && !hasPopup && quietUntil <= DateTime.Now && message != "")
                Tell(message, 2200);
        }

        async void PollSignals()
        {
            if (signalsBusy || closed)
                return;
            if (cfg.Events)
            {
                var power = WF.SystemInformation.PowerStatus;
                string status = power.PowerLineStatus.ToString();
                if (plug != "" && status != plug && status != "Unknown")
                    Toast(status == "Online" ? Ui.Text("Зарядка подключена") : Ui.Text("Питание от батареи"));
                plug = status;
                bool low = Stat(6) != "" && power.BatteryLifePercent <= .2 && status == "Offline";
                if (low && !lowPower)
                    Toast(Ui.Text("Мало заряда  ·  ") + Stat(6));
                lowPower = low;
                string lang = ReadLanguage();
                if (currentLang != "" && lang != currentLang && lang != "")
                    Toast(Ui.Text("Раскладка   ") + lang);
                currentLang = lang;
                bool on = WF.Control.IsKeyLocked(WF.Keys.CapsLock);
                if (!signalsFirst && caps != on)
                    Toast("Caps Lock   " + (on ? Ui.Text("вкл") : Ui.Text("выкл")));
                caps = on;
                int level = Sound.Level();
                if (levelBefore != -3 && levelBefore != level && level != -2)
                    Toast(level < 0 ? Ui.Text("Звук выключен") : Ui.Text("Громкость   ") + level + "%");
                levelBefore = level;
                signalsFirst = false;
            }

            if (cfg.Reminder)
            {
                long now = DateTime.UtcNow.Ticks;
                var soon = cfg.Notes.FirstOrDefault(x => !x.Done && x.Due > now + TimeSpan.TicksPerMinute * 14 && x.Due <= now + TimeSpan.TicksPerMinute * 15);
                if (soon != null && lastAlarm != soon.Due && !open && !hasPopup && !conceal)
                {
                    Toast(Ui.Text("Через 15 мин  ·  ") + soon.Text);
                    lastAlarm = soon.Due;
                }
            }

            bool eventsOn = cfg.Events && tickN % 20 == 1, bt = cfg.Devices && (deviceText == "" || tickN % 150 == 1);
            bool priv = cfg.Privacy && tickN % 10 == 1, dl = cfg.Downloads && tickN % 10 == 1;
            if (!eventsOn && !bt && !priv && !dl)
                return;
            signalsBusy = true;
            string update = "", display = "", d = "", dlStatus = "", done = "", audioOut = "", steam = steamPrev, nowUsing = "";
            int br = -1;
            try
            {
                await Task.Run(() =>
                {
                    if (dl)
                    {
                        dlStatus = ScanBrowser(DownloadFolder(), out done);
                        if (tickN % 50 == 1)
                            steam = Steam();
                        dlStatus = String.Join("  ", new[] { dlStatus, steam }.Where(s => s != ""));
                    }

                    if (priv)
                        nowUsing = String.Join("  ", new[] { SensorActive("microphone") ? Ui.Text("МИК") : "", SensorActive("webcam") ? Ui.Text("КАМ") : "" }.Where(x => x != ""));
                    if (eventsOn)
                    {
                        try
                        {
                            d = String.Join(" ", DriveInfo.GetDrives().Where(x => x.DriveType == DriveType.Removable && x.IsReady).Select(x => x.Name));
                        }
                        catch
                        {
                        }

                        try
                        {
                            var id = Windows.Media.Devices.MediaDevice.GetDefaultAudioRenderId(Windows.Media.Devices.AudioDeviceRole.Default);
                            if (id != "")
                                audioOut = Player.AwaitResult(Windows.Devices.Enumeration.DeviceInformation.CreateFromIdAsync(id)).Name;
                        }
                        catch
                        {
                        }

                        br = Brightness();
                    }

                    if (bt)
                        display = PowerDevices();
                });
                if (closed || guard)
                    return;
                string previous = access + download + batteries;
                if (dl && cfg.Downloads)
                {
                    download = dlStatus;
                    steamPrev = steam;
                    update = done;
                }

                if (priv && cfg.Privacy)
                {
                    if (access != nowUsing && nowUsing != "")
                        update = Ui.Text("Активно   ") + nowUsing;
                    access = nowUsing;
                }

                if (bt && cfg.Devices)
                {
                    batteries = display;
                    deviceText = display == "" ? Ui.Text("Windows не сообщает заряд устройств") : display;
                }

                if (eventsOn && cfg.Events)
                {
                    if (br >= 0 && brightBefore >= 0 && br != brightBefore)
                        update = Ui.Text("Яркость   ") + br + "%";
                    brightBefore = br;
                    if (outputDevice != "" && audioOut != "" && audioOut != outputDevice)
                        update = Ui.Text("Вывод   ") + audioOut;
                    outputDevice = audioOut;
                    if (drives != null && drives != d && tickN > 2)
                        update = d == "" ? Ui.Text("Накопитель отключён") : "USB   " + d;
                    drives = d;
                }

                if (!open && !hasPopup && !conceal && previous != access + download + batteries)
                    Small(true);
                Toast(update);
            }
            finally
            {
                signalsBusy = false;
            }
        }

        void SignalPanel(StackPanel list)
        {
            Add(list, Toggle(Ui.Text("Зарядка, звук, USB, яркость, раскладка"), cfg.Events, v =>
            {
                cfg.Events = v;
                signalsFirst = true;
            }));
            Add(list, Toggle(Ui.Text("Батареи Bluetooth и Xbox"), cfg.Devices, v =>
            {
                cfg.Devices = v;
                deviceText = batteries = "";
            }));
            if (cfg.Devices)
                Add(list, Live(() => deviceText == "" ? Ui.Text("Проверяю устройства…") : deviceText, 12, accent, false, 420));
            Add(list, Toggle(Ui.Text("Уведомления о загрузках браузера и Steam"), cfg.Downloads, v =>
            {
                cfg.Downloads = v;
                download = steamPrev = "";
            }));
            Add(list, Toggle(Ui.Text("Индикатор микрофона и камеры"), cfg.Privacy, v =>
            {
                cfg.Privacy = v;
                access = "";
            }));
            Add(list, Toggle(Ui.Text("Напомнить об идее за 15 минут"), cfg.Reminder, v => cfg.Reminder = v));
            Add(list, CopyText(Ui.Text("Локальная проверка папки загрузок, статусов Steam и доступа по данным Windows. Файлы браузера не открываются. Индикаторы зависят от драйверов и обновлений Windows."), 12, 413));
        }
    }
}
