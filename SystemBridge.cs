using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Media.Imaging;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Status = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

namespace PulseDesktop
{
    public sealed class Track
    {
        public string Title = "", Artist = "", Source = "", Id = "";
        public double Position, Duration, Speed;
        public bool Playing, HasControl, CanSeek, Shuffle;
        public BitmapSource Art;
        public DateTime At = DateTime.UtcNow;
        public double Estimate
        {
            get
            {
                return Math.Max(0, Math.Min(Duration, Position + (Playing ? (DateTime.UtcNow - At).TotalSeconds * Speed : 0)));
            }
        }
    }

    public sealed class Player
    {
        Manager manager;
        Session selected;
        public volatile string[] Ids = new string[0];
        public volatile string Preferred = "";
        public Track Last = new Track();
        public string Error = "";
        public static T AwaitResult<T>(IAsyncOperation<T> operation)
        {
            int t = 0;
            while (operation.Status == AsyncStatus.Started && t++ < 450)
                Thread.Sleep(10);
            if (operation.Status == AsyncStatus.Started)
            {
                operation.Cancel();
                throw new TimeoutException();
            }

            return operation.GetResults();
        }

        public static string Pretty(string name)
        {
            var id = (name ?? "").ToLowerInvariant();
            foreach (string pair in new[]
            {
                "yandexmusic|Яндекс Музыка",
                "yandex.music|Яндекс Музыка",
                "chrome|Chrome",
                "firefox|Firefox",
                "msedge|Edge",
                "spotify|Spotify",
                "music.ui|Музыка",
                "zunemusic|Медиаплеер",
                "telegram|Telegram",
                "vlc|VLC",
                "aimp|AIMP",
                "discord|Discord",
                "opera|Opera",
                "brave|Brave",
                "itunes|iTunes",
                "applemusic|Apple Music"
            }

            )
            {
                string[] p = pair.Split('|');
                if (id.Contains(p[0]))
                    return p[1];
            }

            if (id.Length > 26)
                return "Windows";
            return Path.GetFileNameWithoutExtension(name ?? "");
        }

        static BitmapSource Cover(IRandomAccessStreamReference reference)
        {
            if (reference == null)
                return null;
            try
            {
                using (var stream = AwaitResult(reference.OpenReadAsync()))
                {
                    if (stream.Size == 0 || stream.Size > 12000000)
                        return null;
                    using (var data = new DataReader(stream.GetInputStreamAt(0)))
                    {
                        uint n = AwaitResult(data.LoadAsync((uint)stream.Size));
                        var buffer = new byte[n];
                        data.ReadBytes(buffer);
                        using (var ms = new MemoryStream(buffer))
                        {
                            var bmp = new BitmapImage();
                            bmp.BeginInit();
                            bmp.CacheOption = BitmapCacheOption.OnLoad;
                            bmp.DecodePixelWidth = 160;
                            bmp.StreamSource = ms;
                            bmp.EndInit();
                            bmp.Freeze();
                            return bmp;
                        }
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        public Track Read()
        {
            try
            {
                if (manager == null)
                    manager = AwaitResult(Manager.RequestAsync());
                var list = manager.GetSessions();
                var s = manager.GetCurrentSession();
                if (s == null || s.GetPlaybackInfo().PlaybackStatus != Status.Playing)
                {
                    foreach (var other in list)
                        if (other.GetPlaybackInfo().PlaybackStatus == Status.Playing)
                        {
                            s = other;
                            break;
                        }
                }

                Ids = list.Select(x => x.SourceAppUserModelId).Distinct().Take(32).ToArray();
                string request = Preferred;
                if (request != "")
                    s = list.FirstOrDefault(x => x.SourceAppUserModelId == request) ?? s;
                selected = s;
                Error = "";
                if (s == null)
                    return Last = new Track();
                var p = s.GetPlaybackInfo();
                var t = s.GetTimelineProperties();
                var d = AwaitResult(s.TryGetMediaPropertiesAsync());
                if (d == null)
                    return Last = new Track();
                var v = new Track
                {
                    Title = d.Title ?? "",
                    Artist = d.Artist ?? "",
                    Source = Pretty(s.SourceAppUserModelId),
                    Id = s.SourceAppUserModelId,
                    Duration = Math.Max(0, t.EndTime.TotalSeconds),
                    Position = t.Position.TotalSeconds,
                    Speed = p.PlaybackRate ?? 1,
                    Playing = p.PlaybackStatus == Status.Playing,
                    HasControl = true,
                    CanSeek = p.Controls.IsPlaybackPositionEnabled,
                    Shuffle = p.IsShuffleActive ?? false
                };
                if (v.Playing && t.LastUpdatedTime > DateTimeOffset.UtcNow.AddHours(-10))
                    v.Position += Math.Max(0, (DateTimeOffset.UtcNow - t.LastUpdatedTime).TotalSeconds) * v.Speed;
                v.Art = Last.Title == v.Title && Last.Artist == v.Artist && Last.Id == v.Id ? Last.Art : Cover(d.Thumbnail);
                if (String.IsNullOrWhiteSpace(v.Title))
                    v.Title = v.Source;
                return Last = v;
            }
            catch (Exception e)
            {
                Error = e.GetType().Name;
                manager = null;
                return Last = new Track();
            }
        }

        public bool Command(string what, double ratio = 0)
        {
            var s = selected;
            if (s == null)
                return false;
            try
            {
                switch (what)
                {
                    case "prev":
                        return AwaitResult(s.TrySkipPreviousAsync());
                    case "next":
                        return AwaitResult(s.TrySkipNextAsync());
                    case "play":
                        return AwaitResult(s.TryTogglePlayPauseAsync());
                    case "shuffle":
                        return AwaitResult(s.TryChangeShuffleActiveAsync(!Last.Shuffle));
                    case "repeat":
                        var r = s.GetPlaybackInfo().AutoRepeatMode;
                        return AwaitResult(s.TryChangeAutoRepeatModeAsync(r == Windows.Media.MediaPlaybackAutoRepeatMode.Track ? Windows.Media.MediaPlaybackAutoRepeatMode.None : Windows.Media.MediaPlaybackAutoRepeatMode.Track));
                    case "seek":
                        return Last.CanSeek && Last.Duration > 0 && AwaitResult(s.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(Last.Duration * Math.Max(0, Math.Min(1, ratio))).Ticks));
                }
            }
            catch
            {
            }

            return false;
        }
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class Enumerator
    {
    }

    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevices
    {
        void Unused();
        void GetDefaultAudioEndpoint(int flow, int role, out IDevice device);
    }

    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice
    {
        void Activate(ref Guid iid, int cls, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object z);
    }

    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVolume
    {
        void Register();
        void Unregister();
        void ChannelCount();
        void SetMaster();
        void SetLevel(float x, ref Guid ctx);
        void GetMaster();
        void GetLevel(out float x);
        void SetChannel();
        void SetScalar();
        void GetChannel();
        void GetScalar();
        void Mute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
        void IsMuted([MarshalAs(UnmanagedType.Bool)] out bool muted);
        void Step();
        void Up(ref Guid ctx);
        void Down(ref Guid ctx);
    }

    public static class Sound
    {
        public static int Level(bool mic = false, int change = 0, bool toggle = false, int set = -1)
        {
            IDevices devices = null;
            IDevice d = null;
            IVolume v = null;
            try
            {
                devices = (IDevices)new Enumerator();
                devices.GetDefaultAudioEndpoint(mic ? 1 : 0, mic ? 2 : 1, out d);
                Guid id = typeof(IVolume).GUID, ctx = Guid.Empty;
                object obj;
                d.Activate(ref id, 23, IntPtr.Zero, out obj);
                v = (IVolume)obj;
                bool mute;
                v.IsMuted(out mute);
                float x;
                v.GetLevel(out x);
                if (toggle)
                {
                    mute = !mute;
                    v.Mute(mute, ref ctx);
                }

                if (set >= 0 || change != 0)
                {
                    x = Math.Max(0, Math.Min(100, set >= 0 ? set : x * 100 + change)) / 100f;
                    v.SetLevel(x, ref ctx);
                    if (mute)
                    {
                        mute = false;
                        v.Mute(false, ref ctx);
                    }
                }

                return mute ? -1 : (int)Math.Round(x * 100);
            }
            catch
            {
                return -2;
            }
            finally
            {
                if (v != null)
                    Marshal.ReleaseComObject(v);
                if (d != null)
                    Marshal.ReleaseComObject(d);
                if (devices != null)
                    Marshal.ReleaseComObject(devices);
            }
        }
    }

    public sealed class Notice
    {
        public string Source, Head, Body;
        public bool Call;
        public static string Identify(string s)
        {
            var k = (s ?? "").ToLowerInvariant();
            if (k.Contains("telegram") || k.Contains("телеграм"))
                return "Telegram";
            if (k.Contains("discord") || k.Contains("дискорд"))
                return "Discord";
            return "";
        }

        public static bool IsCall(string text)
        {
            string s = (text ?? "").ToLowerInvariant();
            return s.Contains("входящий звонок") || s.Contains("вам звонит") || s.Contains("звонит вам") || s.Contains("вызывает вас") || s.Contains("incoming call") || s.Contains("is calling you");
        }
    }

    public sealed class Feed
    {
        public string State = "";
        uint last;
        DateTimeOffset enabledAt = DateTimeOffset.Now;
        public Notice Check()
        {
            try
            {
                var l = UserNotificationListener.Current;
                if (l.GetAccessStatus() != UserNotificationListenerAccessStatus.Allowed)
                {
                    State = Ui.Text("Нет доступа к уведомлениям");
                    return null;
                }

                var all = Player.AwaitResult(l.GetNotificationsAsync(NotificationKinds.Toast));
                State = Ui.Text("Ожидаю новые уведомления");
                Notice item = null;
                foreach (var u in all.OrderBy(x => x.CreationTime))
                {
                    if (u.CreationTime < enabledAt || (last == u.Id && u.CreationTime == enabledAt))
                        continue;
                    last = u.Id;
                    enabledAt = u.CreationTime;
                    string name = Notice.Identify(u.AppInfo.AppUserModelId + " " + u.AppInfo.DisplayInfo.DisplayName);
                    if (name == "")
                        continue;
                    var b = u.Notification.Visual.GetBinding(KnownNotificationBindings.ToastGeneric);
                    if (b == null)
                        continue;
                    var parts = b.GetTextElements().Select(x => x.Text).Where(x => !String.IsNullOrWhiteSpace(x)).ToList();
                    if (parts.Count < 1)
                        continue;
                    var whole = String.Join(" ", parts);
                    item = new Notice
                    {
                        Source = name,
                        Head = parts.First(),
                        Body = String.Join(" ", parts.Skip(1)),
                        Call = name == "Discord" && Notice.IsCall(whole)
                    };
                }

                return item;
            }
            catch (Exception e)
            {
                State = Ui.Text("Служба недоступна · ") + e.GetType().Name;
                return null;
            }
        }

        public static bool Open(string source)
        {
            foreach (var p in Process.GetProcessesByName(source))
                using (p)
                {
                    if (p.MainWindowHandle == IntPtr.Zero)
                        continue;
                    return Native.Focus(p.MainWindowHandle);
                }

            return false;
        }

        public static bool DiscordAction(bool accept)
        {
            foreach (var p in Process.GetProcessesByName("Discord"))
                using (p)
                {
                    var h = p.MainWindowHandle;
                    if (h == IntPtr.Zero)
                        continue;
                    try
                    {
                        var root = AutomationElement.FromHandle(h);
                        var buttons = root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button));
                        AutomationElement yes = null, no = null;
                        foreach (AutomationElement b in buttons)
                        {
                            string n = (b.Current.Name ?? "").Trim().ToLowerInvariant();
                            if (b.Current.IsOffscreen || !b.Current.IsEnabled)
                                continue;
                            if (new[]
                            {
                                "ответить",
                                "принять вызов",
                                "принять звонок",
                                "ответить на звонок",
                                "answer call",
                                "accept call",
                                "join call",
                                "answer",
                                "принять",
                                "accept"
                            }.Contains(n))
                                yes = b;
                            if (new[]
                            {
                                "отклонить звонок",
                                "отклонить вызов",
                                "отклонить",
                                "decline call",
                                "decline",
                                "ignore call",
                                "отбой"
                            }.Contains(n))
                                no = b;
                        }

                        if (yes == null || no == null)
                            continue;
                        var parent = TreeWalker.ControlViewWalker.GetParent(yes);
                        if (parent == null || !Automation.Compare(parent, TreeWalker.ControlViewWalker.GetParent(no)))
                            continue;
                        object pattern;
                        if ((accept ? yes : no).TryGetCurrentPattern(InvokePattern.Pattern, out pattern))
                        {
                            ((InvokePattern)pattern).Invoke();
                            return true;
                        }
                    }
                    catch
                    {
                    }
                }

            return false;
        }
    }

    public static class Native
    {
        // Keep the overlay out of Alt+Tab without preventing focus for text entry.
        internal static int OverlayStyle(int style)
        {
            const int WS_EX_TOOLWINDOW = 0x00000080;
            const int WS_EX_APPWINDOW  = 0x00040000;
            return (style | WS_EX_TOOLWINDOW) & ~WS_EX_APPWINDOW;
        }

        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint key);
        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")]
        public static extern uint GetClipboardSequenceNumber();
        [DllImport("user32.dll")]
        public static extern IntPtr GetClipboardOwner();
        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")]
        static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr h, int action);
        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr h, out uint id);
        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr h, out NativeRect r);
        [DllImport("user32.dll")]
        static extern bool GetLastInputInfo(ref InputState st);
        [StructLayout(LayoutKind.Sequential)]
        struct InputState
        {
            public uint cb, dw;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct NativeRect
        {
            public int l, t, r, b;
        }

        public static bool Focus(IntPtr h)
        {
            if (IsIconic(h))
                ShowWindow(h, 9);
            return SetForegroundWindow(h);
        }

        public static string Active(IntPtr h)
        {
            uint id;
            GetWindowThreadProcessId(h, out id);
            if (id == 0)
                return "";
            try
            {
                using (var p = Process.GetProcessById((int)id))
                    return p.ProcessName;
            }
            catch
            {
                return "";
            }
        }

        public static bool Idle()
        {
            var st = new InputState
            {
                cb = 8
            };
            return GetLastInputInfo(ref st) && unchecked((uint)Environment.TickCount - st.dw) > 180000;
        }

        public static bool Full(IntPtr h)
        {
            NativeRect r;
            if (!GetWindowRect(h, out r))
                return false;
            var b = System.Windows.Forms.Screen.FromHandle(h).Bounds;
            return r.l <= b.Left && r.r >= b.Right && r.t <= b.Top && r.b >= b.Bottom && Active(h) != "explorer";
        }

        public static string Selection()
        {
            try
            {
                var cur = AutomationElement.FocusedElement;
                if (cur == null || cur.Current.IsPassword)
                    return "";
                object obj;
                if (cur.TryGetCurrentPattern(TextPattern.Pattern, out obj))
                {
                    var sel = ((TextPattern)obj).GetSelection();
                    if (sel.Length > 0)
                        return sel[0].GetText(1000).Trim();
                }
            }
            catch
            {
            }

            return "";
        }

        // Never probe a network share when validating a dropped path.
        internal static bool IsLocalPath(string path)
        {
            if (String.IsNullOrWhiteSpace(path) || path.Length < 3 || path.Length > 32767 ||
                path[1] != ':' || (path[2] != '\\' && path[2] != '/') ||
                path.IndexOf(':', 2) >= 0 || path.IndexOfAny(Path.GetInvalidPathChars()) >= 0) return false;
            try
            {
                string full = Path.GetFullPath(path);
                if (!String.Equals(full, path.Replace('/', '\\'), StringComparison.OrdinalIgnoreCase)) return false;
                DriveType type = new DriveInfo(full.Substring(0, 3)).DriveType;
                return type == DriveType.Fixed || type == DriveType.Removable || type == DriveType.CDRom || type == DriveType.Ram;
            }
            catch { return false; }
        }

        internal static bool IsPinnedProgram(string path)
        {
            return IsLocalPath(path) && (path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase));
        }

        public static void OpenTarget(string path)
        {
            if (String.IsNullOrEmpty(path)) return;
            var inf = new ProcessStartInfo(path)
            {
                UseShellExecute = true
            };
            Process.Start(inf);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Memory
        {
            public uint size, used;
            public ulong total, available, pf, pf2, virt, virt2, ext;
        }

        [DllImport("kernel32.dll")]
        static extern bool GlobalMemoryStatusEx(ref Memory m);
        [DllImport("kernel32.dll")]
        static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
        [DllImport("nvml.dll")]
        static extern int nvmlInit_v2();
        [DllImport("nvml.dll")]
        static extern int nvmlDeviceGetHandleByIndex_v2(uint i, out IntPtr d);
        [DllImport("nvml.dll")]
        static extern int nvmlDeviceGetUtilizationRates(IntPtr dev, out Utilization val);
        [DllImport("nvml.dll")]
        static extern int nvmlDeviceGetTemperature(IntPtr dev, uint sensor, out uint temp);
        [StructLayout(LayoutKind.Sequential)]
        struct Utilization
        {
            public uint gpu, mem;
        }

        static long total, idle;
        static IntPtr gpuHandle;
        static bool nv;
        public static int CPU = -1, GPU = -1, RAM = -1, Temp = -1, Fps = -1, Ping = -1;
        public static void Sample(bool gaming)
        {
            long i, k, u;
            if (GetSystemTimes(out i, out k, out u))
            {
                if (total > 0 && k + u > total)
                    CPU = (int)Math.Max(0, Math.Min(100, Math.Round(100.0 * (1.0 - (i - idle) / (double)(k + u - total)))));
                total = k + u;
                idle = i;
            }

            Memory m = new Memory
            {
                size = (uint)Marshal.SizeOf(typeof(Memory))
            };
            if (GlobalMemoryStatusEx(ref m))
                RAM = (int)m.used;
            if (!gaming)
                return;
            try
            {
                if (!nv)
                {
                    nv = true;
                    if (nvmlInit_v2() == 0)
                        nvmlDeviceGetHandleByIndex_v2(0, out gpuHandle);
                }

                if (gpuHandle != IntPtr.Zero)
                {
                    Utilization val;
                    uint tm;
                    if (nvmlDeviceGetUtilizationRates(gpuHandle, out val) == 0)
                        GPU = (int)val.gpu;
                    if (nvmlDeviceGetTemperature(gpuHandle, 0, out tm) == 0)
                        Temp = (int)tm;
                }
            }
            catch
            {
            }

            Fps = RTSS();
        }

        public static int DecodeFps(uint start, uint end, uint n)
        {
            uint ms = unchecked(end - start);
            return ms > 0 && ms <= 10000 && n > 0 && n < 50000 ? (int)Math.Round(1000.0 * n / ms) : -1;
        }

        public static int RTSS()
        {
            try
            {
                using (var map = MemoryMappedFile.OpenExisting("RTSSSharedMemoryV2", MemoryMappedFileRights.Read))
                using (var r = map.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read))
                {
                    if (r.ReadUInt32(0) != 0x52545353 || r.ReadUInt32(4) < 0x20000)
                        return -1;
                    int stride = r.ReadInt32(8), offset = r.ReadInt32(12), n = r.ReadInt32(16);
                    if (stride < 280 || n > 4096 || offset < 20)
                        return -1;
                    uint id;
                    GetWindowThreadProcessId(GetForegroundWindow(), out id);
                    for (int j = 0; j < n; j++)
                    {
                        long at = offset + (long)stride * j;
                        if (at + 280 > r.Capacity)
                            break;
                        if (id > 0 && r.ReadUInt32(at) == id)
                            return DecodeFps(r.ReadUInt32(at + 268), r.ReadUInt32(at + 272), r.ReadUInt32(at + 276));
                    }
                }
            }
            catch
            {
            }

            return -1;
        }
    }
}
