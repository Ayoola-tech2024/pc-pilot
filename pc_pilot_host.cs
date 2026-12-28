using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PcPilotHost
{
    static class Win32
    {
        public const int WH_KEYBOARD_LL = 13;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_CLOSE = 0x0010;
        public const int VK_ESCAPE = 0x1B;
        public const int VK_F7 = 0x76;
        public const int VK_F8 = 0x77;
        public const int VK_F9 = 0x78;
        public const int VK_VOLUME_MUTE = 0xAD;
        public const int VK_VOLUME_DOWN = 0xAE;
        public const int VK_VOLUME_UP = 0xAF;
        public const int VK_MEDIA_NEXT_TRACK = 0xB0;
        public const int VK_MEDIA_PREV_TRACK = 0xB1;
        public const int VK_MEDIA_PLAY_PAUSE = 0xB3;

        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_LAYERED = 0x80000;
        public const int WS_EX_TRANSPARENT = 0x20;
        public const int WS_EX_TOPMOST = 0x8;
        public const int WS_EX_TOOLWINDOW = 0x80;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;

        public const int SW_RESTORE = 9;
        public const int SW_MINIMIZE = 6;
        public const int SW_MAXIMIZE = 3;
        public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        public const uint MOUSEEVENTF_LEFTUP = 0x0004;
        public const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        public const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        public const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        public const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
        public const uint MOUSEEVENTF_WHEEL = 0x0800;

        public const uint INPUT_KEYBOARD = 1;
        public const uint KEYEVENTF_KEYUP = 0x0002;
        public const uint KEYEVENTF_UNICODE = 0x0004;

        public const int SM_CXSCREEN = 0;
        public const int SM_CYSCREEN = 1;
        public const int SM_XVIRTUALSCREEN = 76;
        public const int SM_YVIRTUALSCREEN = 77;
        public const int SM_CXVIRTUALSCREEN = 78;
        public const int SM_CYVIRTUALSCREEN = 79;

        public const int PROCESS_PER_MONITOR_DPI_AWARE = 2;
        public const int MDT_EFFECTIVE_DPI = 0;
        public const uint MONITOR_DEFAULTTONEAREST = 2;
        public static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        public delegate void WaveProc(IntPtr hWave, uint uMsg, IntPtr dwInstance, IntPtr dwParam1, IntPtr dwParam2);
        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);
        [DllImport("shcore.dll")] public static extern int SetProcessDpiAwareness(int awareness);
        [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
        [DllImport("user32.dll")] public static extern int GetSystemMetrics(int nIndex);
        [DllImport("user32.dll")] public static extern bool SetCursorPos(int X, int Y);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT lpPoint);
        [DllImport("user32.dll")] public static extern void mouse_event(uint dwFlags, int dx, int dy, int dwData, UIntPtr dwExtraInfo);
        [DllImport("user32.dll")] public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
        [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint dwAffinity);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool LockWorkStation();
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("kernel32.dll")] public static extern ulong GetTickCount64();
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
        [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto)] public static extern IntPtr GetModuleHandle(string lpModuleName);

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X; public int Y; }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int cx; public int cy; }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)]
        public struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }
        [StructLayout(LayoutKind.Sequential)] public struct FILETIME { public uint dwLowDateTime; public uint dwHighDateTime; }
        [StructLayout(LayoutKind.Sequential)]
        public struct AccentPolicy
        {
            public int AccentState;
            public int AccentFlags;
            public uint GradientColor;
            public int AnimationId;
        }
        [StructLayout(LayoutKind.Sequential)]
        public struct WindowCompositionAttributeData
        {
            public int Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }
        [DllImport("kernel32.dll", SetLastError = true)] public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern bool GetSystemTimes(out FILETIME lpIdleTime, out FILETIME lpKernelTime, out FILETIME lpUserTime);
        [DllImport("user32.dll")] public static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }
        public const byte AC_SRC_OVER = 0x00;
        public const byte AC_SRC_ALPHA = 0x01;
        public const int ULW_ALPHA = 0x02;

        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr hDC);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr hObject);
        [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pprSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

        [StructLayout(LayoutKind.Sequential)] public struct INPUT { public uint type; public InputUnion U; }
        [StructLayout(LayoutKind.Explicit)] public struct InputUnion { [FieldOffset(0)] public KEYBDINPUT ki; [FieldOffset(0)] public MOUSEINPUT mi; }
        [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public UIntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public UIntPtr dwExtraInfo; }

        public static void EnablePerMonitorDpi()
        {
            try
            {
                if (SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2)) return;
            }
            catch { }
            try
            {
                if (SetProcessDpiAwareness(PROCESS_PER_MONITOR_DPI_AWARE) == 0) return;
            }
            catch { }
            try { SetProcessDPIAware(); } catch { }
        }

        public static uint GetMonitorDpi(Rectangle bounds)
        {
            try
            {
                POINT pt = new POINT { X = bounds.Left + bounds.Width / 2, Y = bounds.Top + bounds.Height / 2 };
                IntPtr hmon = MonitorFromPoint(pt, MONITOR_DEFAULTTONEAREST);
                if (hmon != IntPtr.Zero)
                {
                    uint dx = 96, dy = 96;
                    if (GetDpiForMonitor(hmon, MDT_EFFECTIVE_DPI, out dx, out dy) == 0 && dx >= 72)
                        return dx;
                }
            }
            catch { }
            return 96;
        }

        public const int WAVE_FORMAT_PCM = 1;
        public const int CALLBACK_FUNCTION = 0x00030000;
        public const int WIM_DATA = 0x3C0;
        public const int WOM_DONE = 0x3BD;
        public const uint WAVE_MAPPER = 0xFFFFFFFF;

        [StructLayout(LayoutKind.Sequential)]
        public struct WAVEFORMATEX
        {
            public ushort wFormatTag, nChannels;
            public uint nSamplesPerSec, nAvgBytesPerSec;
            public ushort nBlockAlign, wBitsPerSample, cbSize;
        }
        [StructLayout(LayoutKind.Sequential)]
        public struct WAVEHDR
        {
            public IntPtr lpData;
            public uint dwBufferLength, dwBytesRecorded;
            public IntPtr dwUser;
            public uint dwFlags, dwLoops;
            public IntPtr lpNext, reserved;
        }

        [DllImport("winmm.dll")] public static extern int waveInOpen(out IntPtr phwi, uint uDeviceID, ref WAVEFORMATEX pwfx, WaveProc dwCallback, IntPtr dwInstance, int fdwOpen);
        [DllImport("winmm.dll")] public static extern int waveInPrepareHeader(IntPtr hwi, IntPtr pwh, int cbwh);
        [DllImport("winmm.dll")] public static extern int waveInAddBuffer(IntPtr hwi, IntPtr pwh, int cbwh);
        [DllImport("winmm.dll")] public static extern int waveInStart(IntPtr hwi);
        [DllImport("winmm.dll")] public static extern int waveInStop(IntPtr hwi);
        [DllImport("winmm.dll")] public static extern int waveInReset(IntPtr hwi);
        [DllImport("winmm.dll")] public static extern int waveInUnprepareHeader(IntPtr hwi, IntPtr pwh, int cbwh);
        [DllImport("winmm.dll")] public static extern int waveInClose(IntPtr hwi);

        [DllImport("winmm.dll")] public static extern int waveOutOpen(out IntPtr phwo, uint uDeviceID, ref WAVEFORMATEX pwfx, WaveProc dwCallback, IntPtr dwInstance, int fdwOpen);
        [DllImport("winmm.dll")] public static extern int waveOutPrepareHeader(IntPtr hwo, IntPtr pwh, int cbwh);
        [DllImport("winmm.dll")] public static extern int waveOutWrite(IntPtr hwo, IntPtr pwh, int cbwh);
        [DllImport("winmm.dll")] public static extern int waveOutReset(IntPtr hwo);
        [DllImport("winmm.dll")] public static extern int waveOutUnprepareHeader(IntPtr hwo, IntPtr pwh, int cbwh);
        [DllImport("winmm.dll")] public static extern int waveOutClose(IntPtr hwo);
    }

    static class Out
    {
        private static readonly object _lock = new object();
        private static readonly JavaScriptSerializer _json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        public static void Emit(Dictionary<string, object> obj)
        {
            string line = _json.Serialize(obj);
            lock (_lock)
            {
                Console.Out.WriteLine(line);
                Console.Out.Flush();
            }
        }
    }

    class AudioInput
    {
        private IntPtr _hWave = IntPtr.Zero;
        private Win32.WaveProc _cb;
        private readonly List<IntPtr> _hdrPtrs = new List<IntPtr>();
        private readonly List<IntPtr> _bufPtrs = new List<IntPtr>();
        private volatile bool _running, _muted;
        private const int BufCount = 4, BufBytes = 3200; // 100ms @ 16kHz mono PCM16

        public bool Muted { get { return _muted; } set { _muted = value; } }

        public bool Start()
        {
            if (_running) return true;
            _cb = Callback;
            var fmt = new Win32.WAVEFORMATEX
            {
                wFormatTag = Win32.WAVE_FORMAT_PCM, nChannels = 1,
                nSamplesPerSec = 16000, wBitsPerSample = 16,
                nBlockAlign = 2, nAvgBytesPerSec = 32000
            };
            if (Win32.waveInOpen(out _hWave, Win32.WAVE_MAPPER, ref fmt, _cb, IntPtr.Zero, Win32.CALLBACK_FUNCTION) != 0)
                return false;
            _running = true;
            int hdrSize = Marshal.SizeOf(typeof(Win32.WAVEHDR));
            for (int i = 0; i < BufCount; i++)
            {
                IntPtr buf = Marshal.AllocHGlobal(BufBytes);
                IntPtr hdrPtr = Marshal.AllocHGlobal(hdrSize);
                Marshal.StructureToPtr(new Win32.WAVEHDR { lpData = buf, dwBufferLength = BufBytes }, hdrPtr, false);
                Win32.waveInPrepareHeader(_hWave, hdrPtr, hdrSize);
                Win32.waveInAddBuffer(_hWave, hdrPtr, hdrSize);
                _bufPtrs.Add(buf);
                _hdrPtrs.Add(hdrPtr);
            }
            Win32.waveInStart(_hWave);
            return true;
        }

        private void Callback(IntPtr hWave, uint uMsg, IntPtr dwInstance, IntPtr dwParam1, IntPtr dwParam2)
        {
            if (uMsg != Win32.WIM_DATA || !_running) return;
            try
            {
                var hdr = (Win32.WAVEHDR)Marshal.PtrToStructure(dwParam1, typeof(Win32.WAVEHDR));
                if (hdr.dwBytesRecorded > 0 && !_muted)
                {
                    byte[] data = new byte[hdr.dwBytesRecorded];
                    Marshal.Copy(hdr.lpData, data, 0, data.Length);
                    int peak = 0;
                    for (int i = 0; i + 1 < data.Length; i += 2)
                    {
                        short s = BitConverter.ToInt16(data, i);
                        int a = s < 0 ? -s : s;
                        if (a > peak) peak = a;
                    }
                    Out.Emit(new Dictionary<string, object> {
                        { "type", "audio" },
                        { "data", Convert.ToBase64String(data) },
                        { "peak", peak }
                    });
                }
                if (_running) Win32.waveInAddBuffer(_hWave, dwParam1, Marshal.SizeOf(typeof(Win32.WAVEHDR)));
            }
            catch { }
        }

        public void Stop()
        {
            if (!_running) return;
            _running = false;
            try
            {
                Win32.waveInStop(_hWave);
                Win32.waveInReset(_hWave);
                int hdrSize = Marshal.SizeOf(typeof(Win32.WAVEHDR));
                foreach (var h in _hdrPtrs) { Win32.waveInUnprepareHeader(_hWave, h, hdrSize); Marshal.FreeHGlobal(h); }
                foreach (var b in _bufPtrs) Marshal.FreeHGlobal(b);
                _hdrPtrs.Clear(); _bufPtrs.Clear();
                Win32.waveInClose(_hWave);
            }
            catch { }
            _hWave = IntPtr.Zero;
        }
    }

    class AudioOutput
    {
        private IntPtr _hWave = IntPtr.Zero;
        private Win32.WaveProc _cb;
        private readonly object _lock = new object();
        private readonly HashSet<IntPtr> _inFlight = new HashSet<IntPtr>();
        private int _hdrSize = Marshal.SizeOf(typeof(Win32.WAVEHDR));
        private volatile bool _running;

        public bool Start()
        {
            if (_running) return true;
            _cb = Callback;
            var fmt = new Win32.WAVEFORMATEX
            {
                wFormatTag = Win32.WAVE_FORMAT_PCM, nChannels = 1,
                nSamplesPerSec = 24000, wBitsPerSample = 16,
                nBlockAlign = 2, nAvgBytesPerSec = 48000
            };
            if (Win32.waveOutOpen(out _hWave, Win32.WAVE_MAPPER, ref fmt, _cb, IntPtr.Zero, Win32.CALLBACK_FUNCTION) != 0)
                return false;
            _running = true;
            return true;
        }

        public void Write(byte[] pcm)
        {
            if (!_running || pcm == null || pcm.Length == 0) return;
            IntPtr buf = Marshal.AllocHGlobal(pcm.Length);
            Marshal.Copy(pcm, 0, buf, pcm.Length);
            IntPtr hdrPtr = Marshal.AllocHGlobal(_hdrSize);
            Marshal.StructureToPtr(new Win32.WAVEHDR { lpData = buf, dwBufferLength = (uint)pcm.Length }, hdrPtr, false);
            lock (_lock)
            {
                _inFlight.Add(hdrPtr);
                Win32.waveOutPrepareHeader(_hWave, hdrPtr, _hdrSize);
                Win32.waveOutWrite(_hWave, hdrPtr, _hdrSize);
            }
        }

        public void Clear() { if (_running) { try { Win32.waveOutReset(_hWave); } catch { } } }

        private void Callback(IntPtr hWave, uint uMsg, IntPtr dwInstance, IntPtr dwParam1, IntPtr dwParam2)
        {
            if (uMsg != Win32.WOM_DONE) return;
            ThreadPool.QueueUserWorkItem(_ => {
                lock (_lock)
                {
                    if (!_inFlight.Remove(dwParam1)) return;
                    try
                    {
                        var hdr = (Win32.WAVEHDR)Marshal.PtrToStructure(dwParam1, typeof(Win32.WAVEHDR));
                        Win32.waveOutUnprepareHeader(_hWave, dwParam1, _hdrSize);
                        if (hdr.lpData != IntPtr.Zero) Marshal.FreeHGlobal(hdr.lpData);
                        Marshal.FreeHGlobal(dwParam1);
                    }
                    catch { }
                }
            });
        }

        public void Stop()
        {
            if (!_running) return;
            _running = false;
            try { Win32.waveOutReset(_hWave); Win32.waveOutClose(_hWave); } catch { }
        }
    }

    class HudPill : Form
    {
        private const int CompactW = 412, CompactH = 44;
        private const int ExpandedW = 568, ExpandedH = 72;

        private string _state = "Connecting", _text = "Starting PC Pilot...";
        private string _costText = "";
        private int _cpuPct = 0, _ramPct = 0, _battPct = -1;
        private bool _charging = false;
        private string _topRamText = "";
        private Color _dotColor = Color.FromArgb(56, 189, 248);
        private float _level = 0f;
        private bool _isOutputLevel = false;
        private readonly float[] _bars = new float[14];
        private System.Windows.Forms.Timer _animTimer;
        private Rectangle _monitorBounds;

        private int _hoverBtn = 0; // 0=none, 1=mute, 2=stop
        private bool _hovered = false;
        private bool _muted = false;
        private bool _dragging = false;
        private bool _userDragged = false;
        private System.Drawing.Point _dragOffset;
        private float _curW = CompactW, _curH = CompactH;
        private int _lastRegW = 0, _lastRegH = 0;
        public Action<string> OnButtonClick;

        private Rectangle MuteRect { get { return new Rectangle(Width - 72, 9, 26, 26); } }
        private Rectangle StopRect { get { return new Rectangle(Width - 40, 9, 26, 26); } }

        public HudPill()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new System.Drawing.Size(CompactW, CompactH);
            BackColor = Color.FromArgb(12, 18, 34);
            DoubleBuffered = true;
            Opacity = 0.90; // Glass translucency backed by Windows Acrylic blur
            _monitorBounds = Screen.PrimaryScreen != null
                ? Screen.PrimaryScreen.Bounds
                : new Rectangle(0, 0, Win32.GetSystemMetrics(Win32.SM_CXSCREEN), Win32.GetSystemMetrics(Win32.SM_CYSCREEN));
            Location = new System.Drawing.Point(_monitorBounds.Left + (_monitorBounds.Width - CompactW) / 2, _monitorBounds.Top + 10);

            _animTimer = new System.Windows.Forms.Timer { Interval = 36 };
            _animTimer.Tick += OnAnimTick;
        }

        private bool ShouldExpand()
        {
            if (_hovered || _dragging) return true;
            string s = (_state ?? "").ToLowerInvariant();
            if (s.Contains("speak") || s.Contains("act") || s.Contains("think") || s.Contains("confirm")) return true;
            return false;
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            bool dirty = false;
            bool activeWave = _level > 0.02f;
            for (int i = 0; i < _bars.Length - 1; i++)
            {
                _bars[i] = _bars[i + 1];
                if (_bars[i] > 0.02f) activeWave = true;
            }
            _bars[_bars.Length - 1] = _level;
            _level *= 0.68f;
            if (_level < 0.02f) _level = 0f;
            if (activeWave) dirty = true;

            float targetW = ShouldExpand() ? ExpandedW : CompactW;
            float targetH = ShouldExpand() ? ExpandedH : CompactH;
            if (Math.Abs(_curW - targetW) > 0.6f || Math.Abs(_curH - targetH) > 0.6f)
            {
                int centerX = Left + Width / 2;
                _curW += (targetW - _curW) * 0.28f;
                _curH += (targetH - _curH) * 0.28f;
                if (Math.Abs(_curW - targetW) <= 0.8f) _curW = targetW;
                if (Math.Abs(_curH - targetH) <= 0.8f) _curH = targetH;
                int nw = (int)Math.Round(_curW);
                int nh = (int)Math.Round(_curH);
                int nx = centerX - nw / 2;
                Rectangle vb = Screen.FromPoint(new System.Drawing.Point(centerX, Top + 10)).Bounds;
                nx = Math.Max(vb.Left + 8, Math.Min(vb.Right - nw - 8, nx));
                SetBounds(nx, Top, nw, nh);
                UpdatePillRegion();
                dirty = true;
            }
            if (dirty) Invalidate();
        }

        private void UpdatePillRegion()
        {
            if (Width == _lastRegW && Height == _lastRegH) return;
            _lastRegW = Width; _lastRegH = Height;
            int radius = Math.Min(Height, 44);
            using (var gp = CreateRoundedRect(0, 0, Width, Height, radius))
                Region = new Region(gp);
        }

        private static GraphicsPath CreateRoundedRect(int x, int y, int w, int h, int diameter)
        {
            var gp = new GraphicsPath();
            int d = Math.Max(8, Math.Min(diameter, Math.Min(w, h)));
            gp.AddArc(x, y, d, d, 180, 90);
            gp.AddArc(x + w - d, y, d, d, 270, 90);
            gp.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            gp.AddArc(x, y + h - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }

        private void EnableAcrylicGlass()
        {
            try
            {
                var accent = new Win32.AccentPolicy
                {
                    AccentState = 4, // ACCENT_ENABLE_ACRYLICBLURBEHIND
                    AccentFlags = 2,
                    GradientColor = 0xCC16100C // subtle dark slate tint (AABBGGRR)
                };
                int size = Marshal.SizeOf(accent);
                IntPtr ptr = Marshal.AllocHGlobal(size);
                try
                {
                    Marshal.StructureToPtr(accent, ptr, false);
                    var data = new Win32.WindowCompositionAttributeData { Attribute = 19, SizeOfData = size, Data = ptr };
                    Win32.SetWindowCompositionAttribute(Handle, ref data);
                }
                finally { Marshal.FreeHGlobal(ptr); }
            }
            catch { }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Win32.WS_EX_NOACTIVATE | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_TOPMOST;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int ex = Win32.GetWindowLong(Handle, Win32.GWL_EXSTYLE);
            Win32.SetWindowLong(Handle, Win32.GWL_EXSTYLE, (ex & ~Win32.WS_EX_TRANSPARENT) | Win32.WS_EX_LAYERED | Win32.WS_EX_TOPMOST | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE);
            try { Win32.SetWindowDisplayAffinity(Handle, Win32.WDA_EXCLUDEFROMCAPTURE); } catch { }
            EnableAcrylicGlass();
            UpdatePillRegion();
            _animTimer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _animTimer != null) { _animTimer.Stop(); _animTimer.Dispose(); _animTimer = null; }
            base.Dispose(disposing);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        public void SetMuted(bool muted)
        {
            if (InvokeRequired) { try { BeginInvoke((Action)(() => SetMuted(muted))); } catch { } return; }
            _muted = muted;
            Invalidate();
        }

        public void SetVitals(int cpuPct, int ramPct, int battPct, bool charging, string topRamText)
        {
            if (InvokeRequired) { try { BeginInvoke((Action)(() => SetVitals(cpuPct, ramPct, battPct, charging, topRamText))); } catch { } return; }
            _cpuPct = cpuPct;
            _ramPct = ramPct;
            _battPct = battPct;
            _charging = charging;
            _topRamText = topRamText ?? "";
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                System.Drawing.Point screenPt = PointToScreen(e.Location);
                int nx = screenPt.X - _dragOffset.X;
                int ny = screenPt.Y - _dragOffset.Y;
                int vx = Win32.GetSystemMetrics(Win32.SM_XVIRTUALSCREEN);
                int vy = Win32.GetSystemMetrics(Win32.SM_YVIRTUALSCREEN);
                int vw = Win32.GetSystemMetrics(Win32.SM_CXVIRTUALSCREEN);
                int vh = Win32.GetSystemMetrics(Win32.SM_CYVIRTUALSCREEN);
                nx = Math.Max(vx + 4, Math.Min(vx + vw - Width - 4, nx));
                ny = Math.Max(vy + 4, Math.Min(vy + vh - Height - 4, ny));
                Location = new System.Drawing.Point(nx, ny);
                return;
            }
            int hit = MuteRect.Contains(e.Location) ? 1 : (StopRect.Contains(e.Location) ? 2 : 0);
            if (hit != _hoverBtn)
            {
                _hoverBtn = hit;
                Cursor = hit > 0 ? Cursors.Hand : Cursors.SizeAll;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (!_dragging) _hovered = false;
            if (_hoverBtn != 0) { _hoverBtn = 0; Cursor = Cursors.Default; }
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (MuteRect.Contains(e.Location) && OnButtonClick != null) { OnButtonClick("mute"); return; }
            if (StopRect.Contains(e.Location) && OnButtonClick != null) { OnButtonClick("stop"); return; }
            _dragging = true;
            _userDragged = true;
            _dragOffset = e.Location;
            Capture = true;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging) { _dragging = false; Capture = false; }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (MuteRect.Contains(e.Location) || StopRect.Contains(e.Location)) return;
            // Double-click snaps Dynamic Island cleanly back to top-center
            _userDragged = false;
            Rectangle mon = Screen.FromPoint(Location).Bounds;
            _monitorBounds = mon;
            Location = new System.Drawing.Point(mon.Left + (mon.Width - Width) / 2, mon.Top + 10);
        }

        public void MoveToMonitor(Rectangle bounds)
        {
            if (InvokeRequired) { try { BeginInvoke((Action)(() => MoveToMonitor(bounds))); } catch { } return; }
            if (_userDragged || bounds.Width <= 0 || bounds.Height <= 0) return;
            if (_monitorBounds == bounds) return;
            _monitorBounds = bounds;
            Location = new System.Drawing.Point(bounds.Left + (bounds.Width - Width) / 2, bounds.Top + 10);
        }

        public void SetLevel(float lvl, bool isOutput)
        {
            if (InvokeRequired) { try { BeginInvoke((Action)(() => SetLevel(lvl, isOutput))); } catch { } return; }
            float clamped = Math.Max(0f, Math.Min(1f, lvl));
            if (clamped >= _level || isOutput == _isOutputLevel)
            {
                _level = clamped;
                _isOutputLevel = isOutput;
            }
        }

        public void SetCost(string costText)
        {
            if (InvokeRequired) { try { BeginInvoke((Action)(() => SetCost(costText))); } catch { } return; }
            _costText = costText ?? "";
            Invalidate();
        }

        public void SetStatus(string state, string text)
        {
            if (InvokeRequired) { try { BeginInvoke((Action)(() => SetStatus(state, text))); } catch { } return; }
            _state = state ?? _state;
            if (text != null) _text = text;
            string s = _state.ToLowerInvariant();
            if (s.Contains("listen")) _dotColor = Color.FromArgb(34, 211, 238);
            else if (s.Contains("speak")) _dotColor = Color.FromArgb(168, 85, 247);
            else if (s.Contains("act") || s.Contains("think") || s.Contains("plan") || s.Contains("confirm")) _dotColor = Color.FromArgb(251, 191, 36);
            else if (s.Contains("mute") || s.Contains("pause") || s.Contains("err")) _dotColor = Color.FromArgb(248, 113, 113);
            else _dotColor = Color.FromArgb(56, 189, 248);
            Invalidate();
        }

        private static Color VitalColor(int pct, bool invertLow)
        {
            if (invertLow) return pct <= 15 ? Color.FromArgb(248, 113, 113) : (pct <= 25 ? Color.FromArgb(251, 191, 36) : Color.FromArgb(52, 211, 153));
            return pct >= 88 ? Color.FromArgb(248, 113, 113) : (pct >= 72 ? Color.FromArgb(251, 191, 36) : Color.FromArgb(148, 163, 184));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Frosted obsidian glassmorphism background gradient
            using (var bg = new LinearGradientBrush(
                new Rectangle(0, 0, Width, Height),
                Color.FromArgb(230, 18, 26, 46),
                Color.FromArgb(238, 9, 13, 25),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(bg, 0, 0, Width, Height);
            }

            // Specular top glass highlight sheen
            using (var sheen = new LinearGradientBrush(
                new Rectangle(0, 0, Width, Math.Max(14, Height / 2)),
                Color.FromArgb(46, 255, 255, 255),
                Color.FromArgb(0, 255, 255, 255),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(sheen, 1, 1, Width - 2, Math.Max(14, Height / 2));
            }

            // Subtle state-tinted glass rim
            int diam = Math.Min(Height, 44);
            using (var pen = new Pen(Color.FromArgb(105, _dotColor), 1.3f))
            using (var gp = CreateRoundedRect(1, 1, Width - 3, Height - 3, diam - 2))
                g.DrawPath(pen, gp);

            // Glowing Jarvis status orb
            float pulse = 1f + Math.Min(0.45f, _level * 0.65f);
            float gs = 22f * pulse;
            using (var glow = new SolidBrush(Color.FromArgb(72, _dotColor)))
                g.FillEllipse(glow, 22 - gs / 2f, 22 - gs / 2f, gs, gs);
            using (var dot = new SolidBrush(_dotColor))
                g.FillEllipse(dot, 16, 16, 12, 12);

            bool expanded = Height >= 56;
            string timeStr = DateTime.Now.ToString("h:mm tt");

            using (var fTitle = new Font("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fVital = new Font("Segoe UI Semibold", 11f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var fSub = new Font("Segoe UI", 11.5f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var bWhite = new SolidBrush(Color.FromArgb(241, 245, 249)))
            using (var bMuted = new SolidBrush(Color.FromArgb(148, 163, 184)))
            {
                if (!expanded)
                {
                    // Compact Dynamic Island: State + Live Vitals (CPU · RAM · BAT · Time)
                    g.DrawString(_state, fTitle, bWhite, 38, 7);
                    string vStr = "CPU " + _cpuPct + "%  •  RAM " + _ramPct + "%"
                        + (_battPct >= 0 ? ("  •  " + (_charging ? "⚡" : "") + _battPct + "%") : "")
                        + "  •  " + timeStr;
                    Color vc = (_ramPct >= 88 || _cpuPct >= 90 || (_battPct >= 0 && _battPct <= 15 && !_charging))
                        ? Color.FromArgb(248, 113, 113)
                        : Color.FromArgb(165, 180, 200);
                    using (var bv = new SolidBrush(vc))
                        g.DrawString(vStr, fVital, bv, 38, 23);
                }
                else
                {
                    // Expanded Jarvis Island: Row 1 = Brand + State + Vitals + Cost; Row 2 = Live Transcript + Top RAM
                    string hdr = "PC Pilot  •  " + _state + (string.IsNullOrEmpty(_costText) ? "" : "  " + _costText);
                    g.DrawString(hdr, fTitle, bWhite, 38, 8);

                    string vitals = "CPU " + _cpuPct + "%  RAM " + _ramPct + "%"
                        + (_battPct >= 0 ? ("  " + (_charging ? "⚡" : "BAT ") + _battPct + "%") : "")
                        + "  " + timeStr;
                    using (var bCpu = new SolidBrush(VitalColor(Math.Max(_cpuPct, _ramPct), false)))
                        g.DrawString(vitals, fVital, bCpu, 38, 25);

                    // Divider line
                    using (var div = new Pen(Color.FromArgb(45, 148, 163, 184), 1f))
                        g.DrawLine(div, 16, 43, Width - 16, 43);

                    string line2 = _text;
                    if (!string.IsNullOrEmpty(_topRamText))
                        line2 = (_text.Length > 34 ? _text.Substring(0, 31) + "..." : _text) + "   |   Top RAM: " + _topRamText;
                    else if (line2.Length > 62)
                        line2 = line2.Substring(0, 59) + "...";
                    g.DrawString(line2, fSub, bMuted, 18, 49);
                }
            }

            // Dual-color live waveform (cyan mic, violet AI voice)
            Color barColor = _isOutputLevel ? Color.FromArgb(192, 132, 252) : Color.FromArgb(34, 211, 238);
            int barCount = expanded ? _bars.Length : 9;
            int wx = Width - 84 - barCount * 5;
            int wyCenter = 22;
            using (var barBrush = new SolidBrush(barColor))
            using (var idleBrush = new SolidBrush(Color.FromArgb(70, 148, 163, 184)))
            {
                int startIdx = _bars.Length - barCount;
                for (int i = 0; i < barCount; i++)
                {
                    float v = _bars[startIdx + i];
                    int bh = Math.Max(3, (int)Math.Round(3 + v * 22));
                    g.FillRectangle(v > 0.03f ? barBrush : idleBrush, wx + i * 5, wyCenter - bh / 2, 3, bh);
                }
            }

            // Mute button
            Rectangle mr = MuteRect;
            Color mBg = _muted ? Color.FromArgb(200, 239, 68, 68) : (_hoverBtn == 1 ? Color.FromArgb(95, 56, 189, 248) : Color.FromArgb(42, 148, 163, 184));
            using (var mb = new SolidBrush(mBg)) g.FillEllipse(mb, mr);
            using (var mp = new Pen(_muted ? Color.White : Color.FromArgb(226, 232, 240), 1.6f))
            {
                g.DrawRectangle(mp, mr.X + 10, mr.Y + 6, 6, 9);
                g.DrawArc(mp, mr.X + 8, mr.Y + 10, 10, 8, 0, 180);
                g.DrawLine(mp, mr.X + 13, mr.Y + 18, mr.X + 13, mr.Y + 21);
                if (_muted) g.DrawLine(mp, mr.X + 7, mr.Y + 20, mr.X + 19, mr.Y + 6);
            }

            // Stop button
            Rectangle sr = StopRect;
            Color sBg = _hoverBtn == 2 ? Color.FromArgb(190, 248, 113, 113) : Color.FromArgb(42, 148, 163, 184);
            using (var sb = new SolidBrush(sBg)) g.FillEllipse(sb, sr);
            using (var sq = new SolidBrush(Color.FromArgb(241, 245, 249)))
                g.FillRectangle(sq, sr.X + 9, sr.Y + 9, 8, 8);
        }
    }

    class VitalsMonitor
    {
        private ulong _prevIdle = 0, _prevKernel = 0, _prevUser = 0;
        private volatile bool _running = false;
        private Thread _thread;
        private readonly object _lock = new object();
        private Dictionary<string, object> _latest = new Dictionary<string, object>();

        private static ulong ToU64(Win32.FILETIME ft) { return ((ulong)ft.dwHighDateTime << 32) | ft.dwLowDateTime; }

        public int SampleCpuPercent()
        {
            Win32.FILETIME idleFt, kernFt, userFt;
            if (!Win32.GetSystemTimes(out idleFt, out kernFt, out userFt)) return 0;
            ulong idle = ToU64(idleFt), kern = ToU64(kernFt), user = ToU64(userFt);
            if (_prevKernel == 0 && _prevUser == 0)
            {
                _prevIdle = idle; _prevKernel = kern; _prevUser = user;
                return 0;
            }
            ulong dIdle = idle >= _prevIdle ? idle - _prevIdle : 0;
            ulong dTotal = (kern >= _prevKernel ? kern - _prevKernel : 0) + (user >= _prevUser ? user - _prevUser : 0);
            _prevIdle = idle; _prevKernel = kern; _prevUser = user;
            if (dTotal == 0) return 0;
            int pct = (int)Math.Round((1.0 - ((double)dIdle / dTotal)) * 100.0);
            return Math.Max(0, Math.Min(100, pct));
        }

        public Dictionary<string, object> CollectSnapshot(List<Dictionary<string, object>> openWindows)
        {
            int cpu = SampleCpuPercent();
            var mem = new Win32.MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf(typeof(Win32.MEMORYSTATUSEX)) };
            int ramPct = 0; double ramUsedGb = 0, ramTotalGb = 0;
            if (Win32.GlobalMemoryStatusEx(ref mem))
            {
                ramPct = (int)mem.dwMemoryLoad;
                ramTotalGb = Math.Round(mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0), 1);
                ramUsedGb = Math.Round((mem.ullTotalPhys - mem.ullAvailPhys) / (1024.0 * 1024.0 * 1024.0), 1);
            }

            var ps = SystemInformation.PowerStatus;
            int batt = (int)Math.Round(ps.BatteryLifePercent * 100);
            if (batt < 0 || batt > 100) batt = -1;
            bool charging = ps.PowerLineStatus == PowerLineStatus.Online;
            int minsLeft = ps.BatteryLifeRemaining > 0 ? (int)Math.Round(ps.BatteryLifeRemaining / 60.0) : -1;

            var byProc = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (var p in Process.GetProcesses())
                {
                    try
                    {
                        string n = p.ProcessName;
                        if (string.IsNullOrEmpty(n) || n == "Idle" || n == "System" || n == "Memory Compression") continue;
                        long ws = p.WorkingSet64;
                        if (byProc.ContainsKey(n)) { byProc[n] += ws; counts[n]++; }
                        else { byProc[n] = ws; counts[n] = 1; }
                    }
                    catch { }
                    finally { try { p.Dispose(); } catch { } }
                }
            }
            catch { }

            var topRam = byProc
                .OrderByDescending(kv => kv.Value)
                .Take(8)
                .Select(kv => new Dictionary<string, object> {
                    { "name", kv.Key },
                    { "mb", (int)Math.Round(kv.Value / (1024.0 * 1024.0)) },
                    { "procs", counts[kv.Key] }
                })
                .ToList();

            var openAppTitles = openWindows
                .Take(12)
                .Select(w => w["process"] + ": " + w["title"])
                .ToList();

            var snap = new Dictionary<string, object> {
                { "ok", true },
                { "localTime", DateTime.Now.ToString("dddd, MMM d yyyy h:mm tt") },
                { "clock", DateTime.Now.ToString("h:mm tt") },
                { "cpuPercent", cpu },
                { "ramPercent", ramPct },
                { "ramUsedGb", ramUsedGb },
                { "ramTotalGb", ramTotalGb },
                { "batteryPercent", batt >= 0 ? (object)batt : "N/A" },
                { "charging", charging },
                { "batteryMinsLeft", minsLeft },
                { "topRamApps", topRam },
                { "openWindowCount", openWindows.Count },
                { "openWindows", openAppTitles }
            };
            lock (_lock) { _latest = snap; }
            return snap;
        }

        public Dictionary<string, object> GetLatest()
        {
            lock (_lock) { return new Dictionary<string, object>(_latest); }
        }

        public void Start(HudPill hud, Func<List<Dictionary<string, object>>> getWindows)
        {
            if (_running) return;
            _running = true;
            SampleCpuPercent(); // seed CPU baseline
            _thread = new Thread(() =>
            {
                Thread.Sleep(600);
                while (_running)
                {
                    try
                    {
                        var snap = CollectSnapshot(getWindows());
                        int cpu = Convert.ToInt32(snap["cpuPercent"]);
                        int ram = Convert.ToInt32(snap["ramPercent"]);
                        int batt = snap["batteryPercent"] is int ? (int)snap["batteryPercent"] : -1;
                        bool chg = Convert.ToBoolean(snap["charging"]);
                        string topTxt = "";
                        var topList = snap["topRamApps"] as List<Dictionary<string, object>>;
                        if (topList != null && topList.Count > 0)
                        {
                            int mb = Convert.ToInt32(topList[0]["mb"]);
                            topTxt = topList[0]["name"] + " " + (mb >= 1024 ? Math.Round(mb / 1024.0, 1) + "GB" : mb + "MB");
                        }
                        hud.SetVitals(cpu, ram, batt, chg, topTxt);
                        var evt = new Dictionary<string, object>(snap);
                        evt["type"] = "vitals";
                        Out.Emit(evt);
                    }
                    catch { }
                    for (int i = 0; i < 30 && _running; i++) Thread.Sleep(100);
                }
            }) { IsBackground = true };
            _thread.Start();
        }

        public void Stop() { _running = false; }
    }

    class ConfirmCardForm : Form
    {
        public bool Approved { get; private set; }
        public string Reason { get; private set; }
        private int _secsLeft;
        private readonly Label _countdownLbl;
        private readonly System.Windows.Forms.Timer _timer;

        public ConfirmCardForm(string title, string detail, int timeoutSecs, Rectangle dockMonitor)
        {
            Approved = false;
            Reason = "cancelled";
            _secsLeft = Math.Max(5, Math.Min(60, timeoutSecs));

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new System.Drawing.Size(390, 148);
            int cx = dockMonitor.Left + dockMonitor.Width / 2 - Width / 2;
            int cy = dockMonitor.Top + 88;
            Location = new System.Drawing.Point(Math.Max(dockMonitor.Left + 12, Math.Min(dockMonitor.Right - Width - 12, cx)), cy);
            BackColor = Color.FromArgb(15, 23, 42);
            ForeColor = Color.FromArgb(241, 245, 249);
            DoubleBuffered = true;
            Opacity = 0.97;

            var hdr = new Label
            {
                Text = "Confirm Action  •  " + (string.IsNullOrEmpty(title) ? "Safety Gate" : title),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(251, 191, 36),
                Location = new System.Drawing.Point(16, 12),
                Size = new System.Drawing.Size(358, 22)
            };
            Controls.Add(hdr);

            var desc = new Label
            {
                Text = string.IsNullOrEmpty(detail) ? "Approve this action?" : detail,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = Color.FromArgb(203, 213, 225),
                Location = new System.Drawing.Point(16, 38),
                Size = new System.Drawing.Size(358, 42)
            };
            Controls.Add(desc);

            _countdownLbl = new Label
            {
                Text = "Auto-cancel in " + _secsLeft + "s (click only)",
                Font = new Font("Segoe UI", 8f, FontStyle.Regular),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new System.Drawing.Point(16, 82),
                Size = new System.Drawing.Size(358, 18)
            };
            Controls.Add(_countdownLbl);

            var btnConfirm = new Button
            {
                Text = "Confirm",
                Location = new System.Drawing.Point(16, 104),
                Size = new System.Drawing.Size(172, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnConfirm.FlatAppearance.BorderSize = 0;
            btnConfirm.Click += (s, e) => { Approved = true; Reason = "user_confirmed"; Close(); };
            Controls.Add(btnConfirm);

            var btnCancel = new Button
            {
                Text = "Cancel",
                Location = new System.Drawing.Point(202, 104),
                Size = new System.Drawing.Size(172, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(239, 68, 68),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderSize = 0;
            btnCancel.Click += (s, e) => { Approved = false; Reason = "user_cancelled"; Close(); };
            Controls.Add(btnCancel);

            _timer = new System.Windows.Forms.Timer { Interval = 1000 };
            _timer.Tick += (s, e) =>
            {
                _secsLeft--;
                if (_secsLeft <= 0)
                {
                    _timer.Stop();
                    Approved = false;
                    Reason = "timeout";
                    Close();
                }
                else
                {
                    _countdownLbl.Text = "Auto-cancel in " + _secsLeft + "s (click only)";
                }
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int ex = Win32.GetWindowLong(Handle, Win32.GWL_EXSTYLE);
            Win32.SetWindowLong(Handle, Win32.GWL_EXSTYLE, ex | Win32.WS_EX_TOPMOST | Win32.WS_EX_TOOLWINDOW);
            try { Win32.SetWindowDisplayAffinity(Handle, Win32.WDA_EXCLUDEFROMCAPTURE); } catch { }
            _timer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(Color.FromArgb(251, 191, 36), 1.5f))
                e.Graphics.DrawRectangle(pen, 1, 1, Width - 3, Height - 3);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop();
            base.OnFormClosed(e);
        }
    }

    class WarmOcrWorker
    {
        private Process _proc;
        private readonly object _lock = new object();

        public void Prewarm()
        {
            ThreadPool.QueueUserWorkItem(_ => { lock (_lock) { EnsureStarted(); } });
        }

        private bool EnsureStarted()
        {
            if (_proc != null && !_proc.HasExited) return true;
            Stop();
            try
            {
                string psScript =
                    "$ErrorActionPreference='Stop';" +
                    "Add-Type -AssemblyName System.Runtime.WindowsRuntime;" +
                    "[Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime]|Out-Null;" +
                    "[Windows.Graphics.Imaging.BitmapDecoder,Windows.Graphics.Imaging,ContentType=WindowsRuntime]|Out-Null;" +
                    "[Windows.Media.Ocr.OcrEngine,Windows.Foundation,ContentType=WindowsRuntime]|Out-Null;" +
                    "$asTask=([System.WindowsRuntimeSystemExtensions].GetMethods()|?{$_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'})[0];" +
                    "function Aw($op,$t){$task=$asTask.MakeGenericMethod($t).Invoke($null,@($op));$task.Wait();$task.Result}" +
                    "$eng=[Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages();" +
                    "[Console]::Out.WriteLine('READY');" +
                    "[Console]::Out.Flush();" +
                    "while($null -ne ($line=[Console]::In.ReadLine())){" +
                    "  $p=$line.Trim(); if($p -eq 'EXIT'){break}; if([string]::IsNullOrEmpty($p)){continue};" +
                    "  try{" +
                    "    if($null -eq $eng){throw 'OCR engine unavailable'};" +
                    "    $f=Aw ([Windows.Storage.StorageFile]::GetFileFromPathAsync($p)) ([Windows.Storage.StorageFile]);" +
                    "    $st=Aw ($f.OpenAsync([Windows.Storage.FileAccessMode]::Read)) ([Windows.Storage.Streams.IRandomAccessStream]);" +
                    "    try{" +
                    "      $dec=Aw ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($st)) ([Windows.Graphics.Imaging.BitmapDecoder]);" +
                    "      $bmp=Aw ($dec.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap]);" +
                    "      try{" +
                    "        $res=Aw ($eng.RecognizeAsync($bmp)) ([Windows.Media.Ocr.OcrResult]);" +
                    "        $lines=@();" +
                    "        foreach($l in $res.Lines){" +
                    "          $words=@();" +
                    "          foreach($w in $l.Words){$r=$w.BoundingRect;$words+=@{text=$w.Text;x=[int][Math]::Round($r.X);y=[int][Math]::Round($r.Y);w=[int][Math]::Round($r.Width);h=[int][Math]::Round($r.Height)}};" +
                    "          $lines+=@{text=$l.Text;words=@($words)}" +
                    "        };" +
                    "        [Console]::Out.WriteLine((@{ok=$true;text=$res.Text;lines=@($lines)}|ConvertTo-Json -Depth 6 -Compress));" +
                    "      }finally{if($bmp){$bmp.Dispose()}}" +
                    "    }finally{if($st){$st.Dispose()}}" +
                    "  }catch{" +
                    "    [Console]::Out.WriteLine((@{ok=$false;error=$_.Exception.Message}|ConvertTo-Json -Compress));" +
                    "  }" +
                    "  [Console]::Out.Flush();" +
                    "}";
                string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(psScript));
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8
                };
                _proc = Process.Start(psi);
                if (_proc == null) return false;
                _proc.BeginErrorReadLine();
                string ready = _proc.StandardOutput.ReadLine();
                return ready == "READY";
            }
            catch
            {
                Stop();
                return false;
            }
        }

        public string RecognizeJson(string pngPath)
        {
            lock (_lock)
            {
                if (!EnsureStarted()) return null;
                try
                {
                    _proc.StandardInput.WriteLine(pngPath);
                    _proc.StandardInput.Flush();
                    string line = _proc.StandardOutput.ReadLine();
                    if (line == null) { Stop(); return null; }
                    return line;
                }
                catch
                {
                    Stop();
                    return null;
                }
            }
        }

        public void Stop()
        {
            try
            {
                if (_proc != null && !_proc.HasExited)
                {
                    try { _proc.StandardInput.WriteLine("EXIT"); _proc.StandardInput.Flush(); } catch { }
                    if (!_proc.WaitForExit(500)) _proc.Kill();
                }
            }
            catch { }
            _proc = null;
        }
    }

    class RippleForm : Form
    {
        private Color _color;
        private int _alpha = 235;
        private System.Windows.Forms.Timer _timer;

        public RippleForm(int cx, int cy, Color color)
        {
            _color = color;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new System.Drawing.Size(84, 84);
            Location = new System.Drawing.Point(cx - 42, cy - 42);
            BackColor = Color.Black;
            TransparencyKey = Color.Black;
            DoubleBuffered = true;
            _timer = new System.Windows.Forms.Timer { Interval = 20 };
            _timer.Tick += (s, e) => {
                _alpha -= 22;
                if (_alpha <= 0) { _timer.Stop(); Close(); Dispose(); }
                else Invalidate();
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int ex = Win32.GetWindowLong(Handle, Win32.GWL_EXSTYLE);
            Win32.SetWindowLong(Handle, Win32.GWL_EXSTYLE, ex | Win32.WS_EX_LAYERED | Win32.WS_EX_TRANSPARENT | Win32.WS_EX_TOPMOST | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE);
            try { Win32.SetWindowDisplayAffinity(Handle, Win32.WDA_EXCLUDEFROMCAPTURE); } catch { }
            _timer.Start();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float prog = 1f - (_alpha / 235f);
            float rad = 9f + prog * 29f;
            using (var pen = new Pen(Color.FromArgb(Math.Max(0, _alpha), _color), 3f))
                e.Graphics.DrawEllipse(pen, 42 - rad, 42 - rad, rad * 2, rad * 2);
        }
    }

    class HighlightBox : Form
    {
        private Color _color;
        private int _alpha = 230;
        private System.Windows.Forms.Timer _timer;

        public HighlightBox(int x, int y, int w, int h, Color color)
        {
            _color = color;
            int pad = 4;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new System.Drawing.Size(Math.Max(18, w + pad * 2), Math.Max(18, h + pad * 2));
            Location = new System.Drawing.Point(x - pad, y - pad);
            BackColor = Color.Black;
            TransparencyKey = Color.Black;
            DoubleBuffered = true;
            _timer = new System.Windows.Forms.Timer { Interval = 35 };
            _timer.Tick += (s, e) => {
                _alpha -= 16;
                if (_alpha <= 0) { _timer.Stop(); Close(); Dispose(); }
                else Invalidate();
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int ex = Win32.GetWindowLong(Handle, Win32.GWL_EXSTYLE);
            Win32.SetWindowLong(Handle, Win32.GWL_EXSTYLE, ex | Win32.WS_EX_LAYERED | Win32.WS_EX_TRANSPARENT | Win32.WS_EX_TOPMOST | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE);
            try { Win32.SetWindowDisplayAffinity(Handle, Win32.WDA_EXCLUDEFROMCAPTURE); } catch { }
            _timer.Start();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(Color.FromArgb(Math.Max(0, _alpha), _color), 3f))
                e.Graphics.DrawRectangle(pen, 2, 2, Width - 5, Height - 5);
        }
    }

    class GhostCursorForm : Form
    {
        private readonly PointF _p0, _c1, _c2, _p3;
        private readonly int _ox, _oy, _w, _h;
        private readonly Color _color;
        private readonly string _label;
        private readonly int _glideTicks;
        private int _tick = 0;
        private int _lingerAlpha = 255;
        private readonly List<PointF> _trail = new List<PointF>();
        private PointF _head;
        private System.Windows.Forms.Timer _timer;
        private bool _handleReady = false;

        public GhostCursorForm(int sx, int sy, int tx, int ty, int durationMs, Color color, string label)
        {
            _color = color;
            _label = string.IsNullOrEmpty(label) ? "" : (label.Length > 26 ? label.Substring(0, 23) + "..." : label);
            float dx = tx - sx, dy = ty - sy;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            float nx = dist > 1f ? -dy / dist : 0f;
            float ny = dist > 1f ? dx / dist : -1f;
            float sign = (sx + sy) % 2 == 0 ? 1f : -1f;
            float arc = Math.Max(18f, Math.Min(110f, dist * 0.22f)) * sign;

            float g1x = sx + dx * 0.30f + nx * arc;
            float g1y = sy + dy * 0.30f + ny * arc;
            float g2x = sx + dx * 0.72f + nx * arc * 0.55f;
            float g2y = sy + dy * 0.72f + ny * arc * 0.55f;

            int minX = (int)Math.Floor(Math.Min(Math.Min(sx, tx), Math.Min(g1x, g2x))) - 60;
            int minY = (int)Math.Floor(Math.Min(Math.Min(sy, ty), Math.Min(g1y, g2y))) - 60;
            int maxX = (int)Math.Ceiling(Math.Max(Math.Max(sx, tx), Math.Max(g1x, g2x))) + (_label.Length > 0 ? 230 : 60);
            int maxY = (int)Math.Ceiling(Math.Max(Math.Max(sy, ty), Math.Max(g1y, g2y))) + 70;

            _ox = minX;
            _oy = minY;
            _w = Math.Max(80, maxX - minX);
            _h = Math.Max(80, maxY - minY);
            _p0 = new PointF(sx - _ox, sy - _oy);
            _c1 = new PointF(g1x - _ox, g1y - _oy);
            _c2 = new PointF(g2x - _ox, g2y - _oy);
            _p3 = new PointF(tx - _ox, ty - _oy);
            _head = _p0;
            _trail.Add(_p0);

            _glideTicks = Math.Max(10, durationMs / 16);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Location = new System.Drawing.Point(_ox, _oy);
            Size = new System.Drawing.Size(_w, _h);

            _timer = new System.Windows.Forms.Timer { Interval = 16 };
            _timer.Tick += OnTick;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Win32.WS_EX_LAYERED | Win32.WS_EX_TRANSPARENT | Win32.WS_EX_TOPMOST | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        private PointF EvalBezier(float t)
        {
            float u = 1f - t;
            float tt = t * t, uu = u * u;
            float uuu = uu * u, ttt = tt * t;
            float x = uuu * _p0.X + 3f * uu * t * _c1.X + 3f * u * tt * _c2.X + ttt * _p3.X;
            float y = uuu * _p0.Y + 3f * uu * t * _c1.Y + 3f * u * tt * _c2.Y + ttt * _p3.Y;
            return new PointF(x, y);
        }

        private void OnTick(object sender, EventArgs e)
        {
            _tick++;
            if (_tick <= _glideTicks)
            {
                float t = (float)_tick / _glideTicks;
                float ease = 1f - (float)Math.Pow(1f - t, 3);
                _head = EvalBezier(ease);
                _trail.Add(_head);
                if (_trail.Count > 26) _trail.RemoveAt(0);
                RenderLayered();
            }
            else
            {
                _lingerAlpha -= 15;
                if (_lingerAlpha <= 0)
                {
                    _timer.Stop();
                    Close();
                    Dispose();
                    return;
                }
                RenderLayered();
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _handleReady = true;
            try { Win32.SetWindowDisplayAffinity(Handle, Win32.WDA_EXCLUDEFROMCAPTURE); } catch { }
            RenderLayered();
            _timer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _timer != null) { _timer.Stop(); _timer.Dispose(); _timer = null; }
            base.Dispose(disposing);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        private void RenderLayered()
        {
            if (!_handleReady || IsDisposed || !IsHandleCreated) return;
            float fade = Math.Max(0f, Math.Min(1f, _lingerAlpha / 255f));
            using (var bmp = new Bitmap(_w, _h, PixelFormat.Format32bppPArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    g.Clear(Color.Transparent);

                    // Soft glowing Bezier ribbon trail (outer halo + crisp core)
                    if (_trail.Count > 1)
                    {
                        for (int i = 1; i < _trail.Count; i++)
                        {
                            float frac = (float)i / _trail.Count;
                            int glowA = (int)Math.Round(frac * frac * 90);
                            int coreA = (int)Math.Round(frac * 215);
                            using (var glowPen = new Pen(Color.FromArgb(glowA, _color), 3.0f + frac * 7.0f))
                            using (var corePen = new Pen(Color.FromArgb(coreA, _color), 1.2f + frac * 2.8f))
                            {
                                glowPen.StartCap = LineCap.Round; glowPen.EndCap = LineCap.Round;
                                corePen.StartCap = LineCap.Round; corePen.EndCap = LineCap.Round;
                                g.DrawLine(glowPen, _trail[i - 1], _trail[i]);
                                g.DrawLine(corePen, _trail[i - 1], _trail[i]);
                            }
                        }
                    }

                    // Layered soft radial halo at pointer tip (true alpha, zero black fringe!)
                    using (var h1 = new SolidBrush(Color.FromArgb(32, _color)))
                    using (var h2 = new SolidBrush(Color.FromArgb(68, _color)))
                    {
                        g.FillEllipse(h1, _head.X - 18, _head.Y - 18, 36, 36);
                        g.FillEllipse(h2, _head.X - 9, _head.Y - 9, 18, 18);
                    }

                    // Sleek vector AI pointer
                    var pts = new PointF[] {
                        new PointF(_head.X, _head.Y),
                        new PointF(_head.X + 2, _head.Y + 21),
                        new PointF(_head.X + 7, _head.Y + 15),
                        new PointF(_head.X + 12, _head.Y + 24),
                        new PointF(_head.X + 15, _head.Y + 22),
                        new PointF(_head.X + 10, _head.Y + 13),
                        new PointF(_head.X + 18, _head.Y + 12)
                    };
                    using (var fill = new SolidBrush(Color.FromArgb(245, 15, 23, 42)))
                    using (var border = new Pen(Color.FromArgb(255, _color), 2f))
                    {
                        g.FillPolygon(fill, pts);
                        g.DrawPolygon(border, pts);
                    }

                    // Crisp rounded pill action badge
                    if (_label.Length > 0)
                    {
                        using (var f = new Font("Segoe UI", 11.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                        {
                            SizeF sz = g.MeasureString(_label, f);
                            float lx = _head.X + 22, ly = _head.Y + 14;
                            float pw = sz.Width + 16, ph = 24f;
                            using (var gp = new GraphicsPath())
                            {
                                float r = ph;
                                gp.AddArc(lx, ly, r, r, 90, 180);
                                gp.AddArc(lx + pw - r, ly, r, r, 270, 180);
                                gp.CloseFigure();
                                using (var bg = new SolidBrush(Color.FromArgb(232, 15, 23, 42)))
                                using (var bp = new Pen(Color.FromArgb(220, _color), 1.5f))
                                using (var tb = new SolidBrush(Color.FromArgb(248, 241, 245, 249)))
                                {
                                    g.FillPath(bg, gp);
                                    g.DrawPath(bp, gp);
                                    g.DrawString(_label, f, tb, lx + 8, ly + (ph - sz.Height) / 2f);
                                }
                            }
                        }
                    }
                }

                IntPtr screenDc = Win32.GetDC(IntPtr.Zero);
                IntPtr memDc = Win32.CreateCompatibleDC(screenDc);
                IntPtr hBitmap = IntPtr.Zero;
                IntPtr oldBitmap = IntPtr.Zero;
                try
                {
                    hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                    oldBitmap = Win32.SelectObject(memDc, hBitmap);
                    var topPos = new Win32.POINT { X = _ox, Y = _oy };
                    var size = new Win32.SIZE { cx = _w, cy = _h };
                    var srcPos = new Win32.POINT { X = 0, Y = 0 };
                    var blend = new Win32.BLENDFUNCTION
                    {
                        BlendOp = Win32.AC_SRC_OVER,
                        BlendFlags = 0,
                        SourceConstantAlpha = (byte)Math.Round(255 * fade),
                        AlphaFormat = Win32.AC_SRC_ALPHA
                    };
                    Win32.UpdateLayeredWindow(Handle, screenDc, ref topPos, ref size, memDc, ref srcPos, 0, ref blend, Win32.ULW_ALPHA);
                }
                finally
                {
                    if (oldBitmap != IntPtr.Zero) Win32.SelectObject(memDc, oldBitmap);
                    if (hBitmap != IntPtr.Zero) Win32.DeleteObject(hBitmap);
                    Win32.DeleteDC(memDc);
                    Win32.ReleaseDC(IntPtr.Zero, screenDc);
                }
            }
        }
    }

    class AnnotationForm : Form
    {
        private readonly Rectangle _box;
        private readonly string _label;
        private readonly int _number;
        private readonly Color _color;
        private int _alpha = 245;
        private int _ticksLeft;
        private readonly int _ox, _oy;
        private readonly bool _hasArrow;
        private readonly string _shape;
        private readonly System.Drawing.Point _arrowFrom;
        private System.Windows.Forms.Timer _timer;

        public AnnotationForm(int x, int y, int w, int h, string label, int number, Color color, int ttlMs, bool hasArrow, int afx, int afy, string shape)
        {
            _color = color;
            _label = label ?? "";
            _number = number;
            _shape = (shape ?? "box").Trim().ToLowerInvariant();
            if (_shape == "arrow" && !hasArrow)
            {
                hasArrow = true;
                afx = x - 56;
                afy = y - 42;
            }
            _hasArrow = hasArrow;
            int padTop = 38;
            int padSide = 20;
            int padRight = Math.Max(padSide, _label.Length * 7 + 46);
            int padBottom = 24;

            int minX = x - padSide;
            int minY = y - padTop;
            int maxX = x + Math.Max(20, w) + padRight;
            int maxY = y + Math.Max(20, h) + padBottom;
            if (hasArrow)
            {
                minX = Math.Min(minX, afx - 16);
                minY = Math.Min(minY, afy - 16);
                maxX = Math.Max(maxX, afx + 16);
                maxY = Math.Max(maxY, afy + 16);
            }

            _ox = minX;
            _oy = minY;
            _box = new Rectangle(x - _ox, y - _oy, Math.Max(18, w), Math.Max(18, h));
            _arrowFrom = new System.Drawing.Point(afx - _ox, afy - _oy);
            _ticksLeft = Math.Max(10, ttlMs / 50);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Location = new System.Drawing.Point(_ox, _oy);
            Size = new System.Drawing.Size(Math.Max(60, maxX - minX), Math.Max(50, maxY - minY));
            BackColor = Color.Black;
            TransparencyKey = Color.Black;
            DoubleBuffered = true;

            _timer = new System.Windows.Forms.Timer { Interval = 50 };
            _timer.Tick += (s, e) => {
                _ticksLeft--;
                if (_ticksLeft <= 10)
                {
                    _alpha = Math.Max(0, _ticksLeft * 24);
                    Invalidate();
                }
                if (_ticksLeft <= 0)
                {
                    _timer.Stop();
                    Close();
                    Dispose();
                }
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int ex = Win32.GetWindowLong(Handle, Win32.GWL_EXSTYLE);
            Win32.SetWindowLong(Handle, Win32.GWL_EXSTYLE, ex | Win32.WS_EX_LAYERED | Win32.WS_EX_TRANSPARENT | Win32.WS_EX_TOPMOST | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE);
            try { Win32.SetWindowDisplayAffinity(Handle, Win32.WDA_EXCLUDEFROMCAPTURE); } catch { }
            _timer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _timer != null) { _timer.Stop(); _timer.Dispose(); _timer = null; }
            base.Dispose(disposing);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float fade = Math.Max(0f, Math.Min(1f, _alpha / 245f));

            using (var pen = new Pen(Color.FromArgb((int)Math.Round(235 * fade), _color), 2.8f))
            {
                if (_shape == "circle")
                {
                    pen.DashStyle = DashStyle.Dash;
                    Rectangle er = new Rectangle(_box.X - 6, _box.Y - 6, _box.Width + 12, _box.Height + 12);
                    g.DrawEllipse(pen, er);
                }
                else if (_shape != "arrow")
                {
                    pen.DashStyle = DashStyle.Dash;
                    g.DrawRectangle(pen, _box);
                }
            }

            if (_hasArrow)
            {
                System.Drawing.Point target = new System.Drawing.Point(_box.Left + _box.Width / 2, _box.Top + _box.Height / 2);
                using (var ap = new Pen(Color.FromArgb((int)Math.Round(240 * fade), _color), 3.2f))
                {
                    ap.StartCap = LineCap.Round;
                    ap.EndCap = LineCap.ArrowAnchor;
                    g.DrawLine(ap, _arrowFrom, target);
                }
            }

            int bx = _box.Left - 10;
            int by = _box.Top - 24;
            int badgeOffset = 0;
            if (_number > 0)
            {
                using (var bg = new SolidBrush(Color.FromArgb((int)Math.Round(245 * fade), _color)))
                using (var fg = new SolidBrush(Color.FromArgb((int)Math.Round(250 * fade), 15, 23, 42)))
                using (var f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                {
                    g.FillEllipse(bg, bx, by, 22, 22);
                    string ns = _number.ToString();
                    SizeF nsSz = g.MeasureString(ns, f);
                    g.DrawString(ns, f, fg, bx + (22 - nsSz.Width) / 2f, by + (22 - nsSz.Height) / 2f);
                }
                badgeOffset = 26;
            }

            if (!string.IsNullOrEmpty(_label))
            {
                using (var f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                {
                    SizeF sz = g.MeasureString(_label, f);
                    int lx = bx + badgeOffset;
                    int ly = by;
                    int pw = (int)Math.Ceiling(sz.Width + 12);
                    int ph = 22;
                    using (var bg = new SolidBrush(Color.FromArgb((int)Math.Round(238 * fade), 15, 23, 42)))
                    using (var bp = new Pen(Color.FromArgb((int)Math.Round(220 * fade), _color), 1.5f))
                    using (var tb = new SolidBrush(Color.FromArgb((int)Math.Round(248 * fade), 241, 245, 249)))
                    {
                        g.FillRectangle(bg, lx, ly, pw, ph);
                        g.DrawRectangle(bp, lx, ly, pw, ph);
                        g.DrawString(_label, f, tb, lx + 6, ly + 3);
                    }
                }
            }
        }
    }

    static class Program
    {
        private static HudPill _hud;
        private static AudioInput _mic = new AudioInput();
        private static AudioOutput _spk = new AudioOutput();
        private static IntPtr _hook = IntPtr.Zero;
        private static Win32.LowLevelKeyboardProc _hookProc;
        private static long _lastEscTicks = 0;
        private static long _lastDoubleEscFireTicks = 0;
        private static byte[] _lastThumbHash = null;
        private static byte[] _verifyThumbHash = null;
        private static string _verifyWindow = "";
        private static bool _ghostCursorEnabled = true;
        private static readonly List<Form> _annotations = new List<Form>();
        private static GhostCursorForm _activeGhost = null;
        private static readonly WarmOcrWorker _ocrWorker = new WarmOcrWorker();
        private static readonly VitalsMonitor _vitals = new VitalsMonitor();
        private static readonly HashSet<string> _protectedProcs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "1password", "bitwarden", "keepass", "keepassxc", "lastpass", "dashlane", "enpass", "roboform"
        };
        private static readonly JavaScriptSerializer _json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        private static readonly List<KeyValuePair<string, string>> _startApps = new List<KeyValuePair<string, string>>();
        private static int _selfPid = Process.GetCurrentProcess().Id;

        private static readonly Dictionary<string, ushort> KeyMap = new Dictionary<string, ushort>(StringComparer.OrdinalIgnoreCase)
        {
            {"enter", 0x0D}, {"return", 0x0D}, {"tab", 0x09}, {"esc", 0x1B}, {"escape", 0x1B},
            {"space", 0x20}, {"backspace", 0x08}, {"bs", 0x08}, {"delete", 0x2E}, {"del", 0x2E},
            {"up", 0x26}, {"down", 0x28}, {"left", 0x25}, {"right", 0x27},
            {"home", 0x24}, {"end", 0x23}, {"pageup", 0x21}, {"pgup", 0x21}, {"pagedown", 0x22}, {"pgdn", 0x22},
            {"win", 0x5B}, {"super", 0x5B}, {"meta", 0x5B}, {"ctrl", 0x11}, {"control", 0x11},
            {"alt", 0x12}, {"shift", 0x10},
            {"f1", 0x70}, {"f2", 0x71}, {"f3", 0x72}, {"f4", 0x73}, {"f5", 0x74}, {"f6", 0x75},
            {"f7", 0x76}, {"f8", 0x77}, {"f9", 0x78}, {"f10", 0x79}, {"f11", 0x7A}, {"f12", 0x7B}
        };

        private static readonly Dictionary<string, string> AppAliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            {"explorer", "explorer.exe"}, {"file explorer", "explorer.exe"}, {"windows explorer", "explorer.exe"}, {"files", "explorer.exe"},
            {"notepad", "notepad.exe"}, {"text editor", "notepad.exe"},
            {"calc", "calc.exe"}, {"calculator", "calc.exe"},
            {"settings", "ms-settings:"}, {"windows settings", "ms-settings:"},
            {"calendar", "outlookcal:"}, {"outlook calendar", "outlookcal:"},
            {"mail", "outlookmail:"},
            {"taskmgr", "taskmgr.exe"}, {"task manager", "taskmgr.exe"},
            {"terminal", "wt.exe"}, {"windows terminal", "wt.exe"}, {"wt", "wt.exe"},
            {"powershell", "powershell.exe"}, {"cmd", "cmd.exe"}, {"command prompt", "cmd.exe"},
            {"paint", "mspaint.exe"}, {"mspaint", "mspaint.exe"},
            {"everything", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Everything\Everything.exe")},
            {"vlc", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"VideoLAN\VLC\vlc.exe")},
            {"vlc media player", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"VideoLAN\VLC\vlc.exe")},
            {"code", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Microsoft VS Code\Code.exe")},
            {"vscode", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Microsoft VS Code\Code.exe")},
            {"vs code", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Microsoft VS Code\Code.exe")},
            {"visual studio code", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Microsoft VS Code\Code.exe")},
            {"ego", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows\Start Menu\Programs\ego (lite).lnk")},
            {"ego lite", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows\Start Menu\Programs\ego (lite).lnk")},
            {"ego light", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows\Start Menu\Programs\ego (lite).lnk")},
            {"opencode", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Start Menu\Programs\OpenCode.lnk")},
            {"chrome", "chrome.exe"}, {"google chrome", "chrome.exe"},
            {"edge", "msedge.exe"}, {"microsoft edge", "msedge.exe"},
        };

        [STAThread]
        static void Main()
        {
            Win32.EnablePerMonitorDpi();
            IndexStartMenuApps();
            System.Windows.Forms.Application.EnableVisualStyles();
            _hud = new HudPill();
            _hud.OnButtonClick = (btn) => {
                if (btn == "mute")
                {
                    _mic.Muted = !_mic.Muted;
                    _hud.SetMuted(_mic.Muted);
                    Out.Emit(new Dictionary<string, object> { { "type", "hotkey" }, { "name", "toggle_mute" }, { "muted", _mic.Muted } });
                    _hud.SetStatus(_mic.Muted ? "Muted" : "Listening", _mic.Muted ? "Mic muted (F9 or click)" : "Mic active");
                }
                else if (btn == "stop")
                {
                    _spk.Clear();
                    Out.Emit(new Dictionary<string, object> { { "type", "hotkey" }, { "name", "double_esc" } });
                    _hud.SetStatus("Paused", "Stopped — speak to continue");
                }
            };
            _hud.Show();

            _hookProc = HookCallback;
            _hook = Win32.SetWindowsHookEx(Win32.WH_KEYBOARD_LL, _hookProc, Win32.GetModuleHandle(null), 0);

            bool micOk = _mic.Start();
            bool spkOk = _spk.Start();
            var monInfo = GetMonitorList();
            Rectangle primary = ResolveMonitor("primary");

            Out.Emit(new Dictionary<string, object> {
                { "type", "ready" },
                { "version", "1.5.0" },
                { "mic", micOk }, { "spk", spkOk },
                { "width", primary.Width },
                { "height", primary.Height },
                { "monitors", monInfo["monitors"] },
                { "virtualBounds", monInfo["virtualBounds"] },
                { "indexedApps", _startApps.Count }
            });

            _ocrWorker.Prewarm();
            _vitals.Start(_hud, EnumTopWindows);
            new Thread(StdinLoop) { IsBackground = true }.Start();
            System.Windows.Forms.Application.Run(_hud);

            _vitals.Stop();
            _ocrWorker.Stop();
            _mic.Stop();
            _spk.Stop();
            if (_hook != IntPtr.Zero) Win32.UnhookWindowsHookEx(_hook);
        }

        private static void IndexStartMenuApps()
        {
            var roots = new[] {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Start Menu\Programs"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows\Start Menu\Programs")
            };
            foreach (var r in roots)
            {
                if (!Directory.Exists(r)) continue;
                try
                {
                    foreach (var f in Directory.GetFiles(r, "*.lnk", SearchOption.AllDirectories))
                        _startApps.Add(new KeyValuePair<string, string>(Path.GetFileNameWithoutExtension(f), f));
                }
                catch { }
            }
        }

        private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && (wParam == (IntPtr)Win32.WM_KEYDOWN || wParam == (IntPtr)Win32.WM_SYSKEYDOWN))
            {
                int vk = Marshal.ReadInt32(lParam);
                int flags = Marshal.ReadInt32(lParam, 8);
                bool isRepeat = (flags & 0x01) != 0 && false; // handled via cooldown below
                if (vk == Win32.VK_ESCAPE)
                {
                    long now = DateTime.UtcNow.Ticks;
                    // Cooldown prevents key-repeat spam from firing 8x in a row
                    if ((now - _lastDoubleEscFireTicks) > TimeSpan.FromMilliseconds(700).Ticks)
                    {
                        if (_lastEscTicks > 0 && (now - _lastEscTicks) < TimeSpan.FromMilliseconds(450).Ticks && (now - _lastEscTicks) > TimeSpan.FromMilliseconds(60).Ticks)
                        {
                            _lastEscTicks = 0;
                            _lastDoubleEscFireTicks = now;
                            _spk.Clear();
                            Out.Emit(new Dictionary<string, object> { { "type", "hotkey" }, { "name", "double_esc" } });
                        }
                        else if (_lastEscTicks == 0 || (now - _lastEscTicks) >= TimeSpan.FromMilliseconds(450).Ticks)
                        {
                            _lastEscTicks = now;
                        }
                    }
                }
                else if (vk == Win32.VK_F7)
                {
                    Out.Emit(new Dictionary<string, object> { { "type", "hotkey" }, { "name", "toggle_live_vision" } });
                }
                else if (vk == Win32.VK_F9)
                {
                    _mic.Muted = !_mic.Muted;
                    _hud.SetMuted(_mic.Muted);
                    Out.Emit(new Dictionary<string, object> { { "type", "hotkey" }, { "name", "toggle_mute" }, { "muted", _mic.Muted } });
                    _hud.SetStatus(_mic.Muted ? "Muted" : "Listening", _mic.Muted ? "Mic muted (F9 to unmute)" : "Mic active");
                }
                else if (vk == Win32.VK_F8)
                {
                    Out.Emit(new Dictionary<string, object> { { "type", "hotkey" }, { "name", "toggle_echo_guard" } });
                }
            }
            return Win32.CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        private static void StdinLoop()
        {
            try
            {
                string line;
                while ((line = Console.In.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    Dictionary<string, object> cmd;
                    try { cmd = _json.Deserialize<Dictionary<string, object>>(line); } catch { continue; }
                    HandleCommand(cmd);
                }
            }
            catch { }
            try { _hud.BeginInvoke((Action)(() => _hud.Close())); } catch { }
        }

        private static string GetStr(Dictionary<string, object> d, string k, string def = "") { object v; return d.TryGetValue(k, out v) && v != null ? v.ToString() : def; }
        private static double GetDbl(Dictionary<string, object> d, string k, double def = 0) { object v; if (!d.TryGetValue(k, out v) || v == null) return def; double r; return double.TryParse(v.ToString(), out r) ? r : def; }
        private static int GetInt(Dictionary<string, object> d, string k, int def = 0) { return (int)Math.Round(GetDbl(d, k, def)); }
        private static void Reply(string id, Dictionary<string, object> result) { Out.Emit(new Dictionary<string, object> { { "type", "reply" }, { "id", id }, { "result", result } }); }

        private static void HandleCommand(Dictionary<string, object> cmd)
        {
            string id = GetStr(cmd, "id"), op = GetStr(cmd, "op");
            try
            {
                switch (op)
                {
                    case "play": _spk.Write(Convert.FromBase64String(GetStr(cmd, "data"))); return;
                    case "clear_audio": _spk.Clear(); return;
                    case "hud": _hud.SetStatus(GetStr(cmd, "state", "Listening"), GetStr(cmd, "text", "")); return;
                    case "level": _hud.SetLevel((float)GetDbl(cmd, "value", 0), GetStr(cmd, "source", "mic") == "out"); return;
                    case "out_level": _hud.SetLevel((float)GetDbl(cmd, "value", 0), true); return;
                    case "ghost_config": _ghostCursorEnabled = !GetStr(cmd, "enabled", "true").Equals("false", StringComparison.OrdinalIgnoreCase); return;
                    case "mute":
                    {
                        bool m = GetStr(cmd, "muted").Equals("true", StringComparison.OrdinalIgnoreCase);
                        _mic.Muted = m;
                        _hud.SetMuted(m);
                        return;
                    }
                    case "quit": ClearAnnotations(); _vitals.Stop(); _ocrWorker.Stop(); _hud.BeginInvoke((Action)(() => _hud.Close())); return;
                    case "hud_cost": _hud.SetCost(GetStr(cmd, "text", "")); return;
                    case "confirm_action": Reply(id, ConfirmAction(GetStr(cmd, "title", "Confirm"), GetStr(cmd, "detail", ""), GetInt(cmd, "timeoutSecs", 15))); return;
                    case "pc_vitals": Reply(id, _vitals.CollectSnapshot(EnumTopWindows())); return;
                    case "kill_process": Reply(id, KillProcessSafe(GetStr(cmd, "name", ""))); return;
                    case "list_monitors": Reply(id, GetMonitorList()); return;
                    case "capture":
                    {
                        Rectangle m = ResolveMonitor(GetStr(cmd, "monitor", "active"));
                        _hud.MoveToMonitor(m);
                        Reply(id, CaptureRegion(m.X, m.Y, m.Width, m.Height, GetInt(cmd, "maxWidth", 1280), GetInt(cmd, "quality", 78), GetStr(cmd, "diffRef", "")));
                        return;
                    }
                    case "capture_if_changed": Reply(id, CaptureIfChanged(GetStr(cmd, "monitor", "active"), GetInt(cmd, "maxWidth", 1024), GetInt(cmd, "quality", 62), GetInt(cmd, "threshold", 7))); return;
                    case "snapshot_verify": Reply(id, SnapshotVerify(GetStr(cmd, "monitor", "active"), GetStr(cmd, "mode", "save"))); return;
                    case "crop_capture": Reply(id, CaptureRegion(GetInt(cmd, "x"), GetInt(cmd, "y"), GetInt(cmd, "w"), GetInt(cmd, "h"), GetInt(cmd, "maxWidth", 960), GetInt(cmd, "quality", 86), "")); return;
                    case "som_capture": Reply(id, SomCapture(GetStr(cmd, "monitor", "active"), GetInt(cmd, "limit", 45), GetInt(cmd, "maxWidth", 1280), GetInt(cmd, "quality", 80), GetStr(cmd, "flash", "false").Equals("true", StringComparison.OrdinalIgnoreCase))); return;
                    case "ocr": Reply(id, RunOfflineOcr(GetStr(cmd, "monitor", "active"), GetInt(cmd, "x", 0), GetInt(cmd, "y", 0), GetInt(cmd, "w", 0), GetInt(cmd, "h", 0), GetStr(cmd, "query", ""))); return;
                    case "active_window": Reply(id, GetActiveWindowInfo()); return;
                    case "list_windows": Reply(id, ListWindows()); return;
                    case "focus_window": Reply(id, FocusWindow(GetStr(cmd, "query"))); return;
                    case "close_window": Reply(id, WindowAction(GetStr(cmd, "query"), "close")); return;
                    case "minimize_window": Reply(id, WindowAction(GetStr(cmd, "query"), "minimize")); return;
                    case "maximize_window": Reply(id, WindowAction(GetStr(cmd, "query"), "maximize")); return;
                    case "open_app": Reply(id, OpenApp(GetStr(cmd, "app"))); return;
                    case "search_files": Reply(id, SearchFiles(GetStr(cmd, "query"))); return;
                    case "get_clipboard": Reply(id, GetClipboardText()); return;
                    case "set_clipboard": Reply(id, SetClipboardText(GetStr(cmd, "text"))); return;
                    case "paste_text": Reply(id, PasteText(GetStr(cmd, "text"), GetStr(cmd, "pressEnter").Equals("true", StringComparison.OrdinalIgnoreCase))); return;
                    case "system_control": Reply(id, SystemControl(GetStr(cmd, "action"))); return;
                    case "save_screenshot": Reply(id, SaveScreenshot(GetStr(cmd, "monitor", "active"))); return;
                    case "system_info": Reply(id, GetSystemInfo()); return;
                    case "pc_audit": Reply(id, RunPcAudit()); return;
                    case "focused_info": Reply(id, GetFocusedInputInfo()); return;
                    case "uia_find": Reply(id, UiaFind(GetStr(cmd, "query"))); return;
                    case "uia_list": Reply(id, UiaList(GetInt(cmd, "limit", 45))); return;
                    case "uia_invoke": Reply(id, UiaInvoke(GetStr(cmd, "query"))); return;
                    case "uia_set_value": Reply(id, UiaSetValue(GetStr(cmd, "query"), GetStr(cmd, "value", ""))); return;
                    case "highlight":
                        ShowHighlight(GetInt(cmd, "x"), GetInt(cmd, "y"), GetInt(cmd, "w"), GetInt(cmd, "h"), Color.FromArgb(34, 211, 238));
                        Reply(id, new Dictionary<string, object> { { "ok", true } });
                        return;
                    case "annotate":
                    {
                        Color col = ParseColor(GetStr(cmd, "color", "cyan"));
                        int ttl = Math.Max(600, Math.Min(30000, GetInt(cmd, "ttlMs", 4500)));
                        bool hasArrow = cmd.ContainsKey("arrowFromX") && cmd.ContainsKey("arrowFromY");
                        ShowAnnotation(
                            GetInt(cmd, "x"), GetInt(cmd, "y"), GetInt(cmd, "w", 60), GetInt(cmd, "h", 36),
                            GetStr(cmd, "label", ""), GetInt(cmd, "number", 0), col, ttl,
                            hasArrow, GetInt(cmd, "arrowFromX", 0), GetInt(cmd, "arrowFromY", 0),
                            GetStr(cmd, "shape", "box")
                        );
                        Reply(id, new Dictionary<string, object> { { "ok", true } });
                        return;
                    }
                    case "clear_annotations":
                        ClearAnnotations();
                        Reply(id, new Dictionary<string, object> { { "ok", true } });
                        return;
                    case "ghost_move":
                    {
                        var pt = ToScreen(GetDbl(cmd, "x"), GetDbl(cmd, "y"), GetStr(cmd, "coordSpace", "pixel"), GetStr(cmd, "monitor", "active"));
                        Win32.POINT cur; Win32.GetCursorPos(out cur);
                        int dur = Math.Max(140, Math.Min(900, GetInt(cmd, "durationMs", 320)));
                        ShowGhostGlide(cur.X, cur.Y, pt.X, pt.Y, dur, ParseColor(GetStr(cmd, "color", "cyan")), GetStr(cmd, "label", ""));
                        Reply(id, new Dictionary<string, object> { { "ok", true }, { "x", pt.X }, { "y", pt.Y } });
                        return;
                    }
                    case "move":
                    {
                        var pt = ToScreen(GetDbl(cmd, "x"), GetDbl(cmd, "y"), GetStr(cmd, "coordSpace", "norm1000"), GetStr(cmd, "monitor", "active"));
                        if (_ghostCursorEnabled && GetStr(cmd, "ghostOnly", "false").Equals("true", StringComparison.OrdinalIgnoreCase))
                        {
                            Win32.POINT cur; Win32.GetCursorPos(out cur);
                            ShowGhostGlide(cur.X, cur.Y, pt.X, pt.Y, 300, Color.FromArgb(34, 211, 238), GetStr(cmd, "label", ""));
                            Thread.Sleep(240);
                        }
                        else
                        {
                            SmoothMove(pt.X, pt.Y, 220, GetStr(cmd, "label", ""), Color.FromArgb(34, 211, 238));
                        }
                        Reply(id, new Dictionary<string, object> { { "ok", true }, { "x", pt.X }, { "y", pt.Y } });
                        return;
                    }
                    case "click":
                    {
                        var pt = ToScreen(GetDbl(cmd, "x"), GetDbl(cmd, "y"), GetStr(cmd, "coordSpace", "norm1000"), GetStr(cmd, "monitor", "active"));
                        string btn = GetStr(cmd, "button", "left").ToLowerInvariant();
                        int clicks = Math.Max(1, Math.Min(3, GetInt(cmd, "clicks", 1)));
                        Color rippleCol = btn == "right" ? Color.FromArgb(244, 114, 182) : Color.FromArgb(34, 211, 238);
                        if (_ghostCursorEnabled)
                        {
                            Win32.POINT cur; Win32.GetCursorPos(out cur);
                            ShowGhostGlide(cur.X, cur.Y, pt.X, pt.Y, 240, rippleCol, GetStr(cmd, "label", ""));
                            Thread.Sleep(210);
                            Win32.SetCursorPos(pt.X, pt.Y);
                        }
                        else
                        {
                            SmoothMove(pt.X, pt.Y, 220, "", rippleCol);
                        }
                        ShowRipple(pt.X, pt.Y, rippleCol);
                        Thread.Sleep(40);
                        uint down = btn == "right" ? Win32.MOUSEEVENTF_RIGHTDOWN : (btn == "middle" ? Win32.MOUSEEVENTF_MIDDLEDOWN : Win32.MOUSEEVENTF_LEFTDOWN);
                        uint up = btn == "right" ? Win32.MOUSEEVENTF_RIGHTUP : (btn == "middle" ? Win32.MOUSEEVENTF_MIDDLEUP : Win32.MOUSEEVENTF_LEFTUP);
                        for (int i = 0; i < clicks; i++)
                        {
                            Win32.mouse_event(down, 0, 0, 0, UIntPtr.Zero);
                            Thread.Sleep(26);
                            Win32.mouse_event(up, 0, 0, 0, UIntPtr.Zero);
                            if (i + 1 < clicks) Thread.Sleep(55);
                        }
                        Reply(id, new Dictionary<string, object> { { "ok", true }, { "x", pt.X }, { "y", pt.Y }, { "button", btn }, { "clicks", clicks } });
                        return;
                    }
                    case "drag":
                    {
                        string monSpec = GetStr(cmd, "monitor", "active");
                        var p1 = ToScreen(GetDbl(cmd, "x1"), GetDbl(cmd, "y1"), GetStr(cmd, "coordSpace", "norm1000"), monSpec);
                        var p2 = ToScreen(GetDbl(cmd, "x2"), GetDbl(cmd, "y2"), GetStr(cmd, "coordSpace", "norm1000"), monSpec);
                        SmoothMove(p1.X, p1.Y, 180, "", Color.FromArgb(34, 211, 238));
                        Win32.mouse_event(Win32.MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
                        Thread.Sleep(60);
                        SmoothMove(p2.X, p2.Y, 320, "", Color.FromArgb(168, 85, 247));
                        Thread.Sleep(40);
                        Win32.mouse_event(Win32.MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
                        Reply(id, new Dictionary<string, object> { { "ok", true }, { "x1", p1.X }, { "y1", p1.Y }, { "x2", p2.X }, { "y2", p2.Y } });
                        return;
                    }
                    case "scroll":
                    {
                        var pt = ToScreen(GetDbl(cmd, "x", 500), GetDbl(cmd, "y", 500), GetStr(cmd, "coordSpace", "norm1000"), GetStr(cmd, "monitor", "active"));
                        Win32.SetCursorPos(pt.X, pt.Y);
                        int amount = Math.Max(1, Math.Min(15, GetInt(cmd, "amount", 5)));
                        string dir = GetStr(cmd, "direction", "down").ToLowerInvariant();
                        Win32.mouse_event(Win32.MOUSEEVENTF_WHEEL, 0, 0, (dir == "up" ? 1 : -1) * amount * 120, UIntPtr.Zero);
                        Reply(id, new Dictionary<string, object> { { "ok", true }, { "amount", amount }, { "direction", dir } });
                        return;
                    }
                    case "type_text":
                    {
                        string text = GetStr(cmd, "text");
                        bool pressEnter = GetStr(cmd, "pressEnter").Equals("true", StringComparison.OrdinalIgnoreCase);
                        var finfo = GetFocusedInputInfo();
                        TypeUnicode(text);
                        if (pressEnter) { Thread.Sleep(40); PressCombo("Enter"); }
                        var res = new Dictionary<string, object> {
                            { "ok", true }, { "length", text.Length },
                            { "activeWindow", finfo["activeWindow"] },
                            { "activeProcess", finfo["activeProcess"] },
                            { "focusedControl", finfo["focusedControl"] },
                            { "focusedEditable", finfo["editable"] }
                        };
                        if (finfo.ContainsKey("warning")) res["warning"] = finfo["warning"];
                        Reply(id, res);
                        return;
                    }
                    case "press_key":
                        Reply(id, new Dictionary<string, object> { { "ok", PressCombo(GetStr(cmd, "keys")) }, { "keys", GetStr(cmd, "keys") } });
                        return;
                    case "wait":
                        Thread.Sleep(Math.Max(0, Math.Min(5000, GetInt(cmd, "ms", 500))));
                        Reply(id, new Dictionary<string, object> { { "ok", true } });
                        return;
                    default:
                        Reply(id, new Dictionary<string, object> { { "ok", false }, { "error", "Unknown op: " + op } });
                        return;
                }
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrEmpty(id)) Reply(id, new Dictionary<string, object> { { "ok", false }, { "error", ex.Message } });
            }
        }

        private static Color ParseColor(string name)
        {
            string c = (name ?? "").Trim().ToLowerInvariant();
            if (c == "purple" || c == "violet") return Color.FromArgb(192, 132, 252);
            if (c == "amber" || c == "yellow" || c == "orange") return Color.FromArgb(251, 191, 36);
            if (c == "green" || c == "emerald") return Color.FromArgb(52, 211, 153);
            if (c == "red" || c == "pink") return Color.FromArgb(244, 114, 182);
            return Color.FromArgb(34, 211, 238);
        }

        private static Rectangle GetVirtualBounds()
        {
            int x = Win32.GetSystemMetrics(Win32.SM_XVIRTUALSCREEN);
            int y = Win32.GetSystemMetrics(Win32.SM_YVIRTUALSCREEN);
            int w = Win32.GetSystemMetrics(Win32.SM_CXVIRTUALSCREEN);
            int h = Win32.GetSystemMetrics(Win32.SM_CYVIRTUALSCREEN);
            if (w <= 0 || h <= 0)
                return new Rectangle(0, 0, Win32.GetSystemMetrics(Win32.SM_CXSCREEN), Win32.GetSystemMetrics(Win32.SM_CYSCREEN));
            return new Rectangle(x, y, w, h);
        }

        private static Rectangle ResolveMonitor(string spec)
        {
            Screen[] all = Screen.AllScreens;
            if (all == null || all.Length == 0)
                return new Rectangle(0, 0, Win32.GetSystemMetrics(Win32.SM_CXSCREEN), Win32.GetSystemMetrics(Win32.SM_CYSCREEN));
            string s = (spec ?? "active").Trim().ToLowerInvariant();
            if (s == "all" || s == "virtual") return GetVirtualBounds();
            if (s == "primary")
            {
                Screen prim = Screen.PrimaryScreen;
                return prim != null ? prim.Bounds : all[0].Bounds;
            }
            int idx;
            if (int.TryParse(s, out idx) && idx >= 0 && idx < all.Length)
                return all[idx].Bounds;
            // Default "active": monitor containing foreground window center, falling back to cursor, then primary
            try
            {
                IntPtr fg = Win32.GetForegroundWindow();
                uint pid; Win32.GetWindowThreadProcessId(fg, out pid);
                if (fg != IntPtr.Zero && (int)pid != _selfPid)
                {
                    Win32.RECT wr;
                    if (Win32.GetWindowRect(fg, out wr) && wr.Right > wr.Left && wr.Bottom > wr.Top)
                    {
                        var pt = new System.Drawing.Point((wr.Left + wr.Right) / 2, (wr.Top + wr.Bottom) / 2);
                        return Screen.FromPoint(pt).Bounds;
                    }
                }
            }
            catch { }
            try
            {
                Win32.POINT cp;
                if (Win32.GetCursorPos(out cp))
                    return Screen.FromPoint(new System.Drawing.Point(cp.X, cp.Y)).Bounds;
            }
            catch { }
            return Screen.PrimaryScreen != null ? Screen.PrimaryScreen.Bounds : all[0].Bounds;
        }

        private static Dictionary<string, object> GetMonitorList()
        {
            var list = new List<Dictionary<string, object>>();
            Screen[] all = Screen.AllScreens;
            for (int i = 0; i < all.Length; i++)
            {
                Screen sc = all[i];
                uint dpi = Win32.GetMonitorDpi(sc.Bounds);
                list.Add(new Dictionary<string, object> {
                    { "index", i },
                    { "name", sc.DeviceName },
                    { "primary", sc.Primary },
                    { "x", sc.Bounds.X }, { "y", sc.Bounds.Y },
                    { "w", sc.Bounds.Width }, { "h", sc.Bounds.Height },
                    { "workX", sc.WorkingArea.X }, { "workY", sc.WorkingArea.Y },
                    { "workW", sc.WorkingArea.Width }, { "workH", sc.WorkingArea.Height },
                    { "dpi", dpi },
                    { "scale", Math.Round(dpi / 96.0, 2) }
                });
            }
            Rectangle vb = GetVirtualBounds();
            return new Dictionary<string, object> {
                { "ok", true },
                { "count", list.Count },
                { "monitors", list },
                { "virtualBounds", new Dictionary<string, object> { { "x", vb.X }, { "y", vb.Y }, { "w", vb.Width }, { "h", vb.Height } } }
            };
        }

        private static System.Drawing.Point ToScreen(double x, double y, string space, string monitorSpec)
        {
            if (space == "pixel")
            {
                Rectangle vb = GetVirtualBounds();
                int px = (int)Math.Round(x);
                int py = (int)Math.Round(y);
                return new System.Drawing.Point(
                    Math.Max(vb.Left, Math.Min(vb.Right - 1, px)),
                    Math.Max(vb.Top, Math.Min(vb.Bottom - 1, py))
                );
            }
            Rectangle m = ResolveMonitor(monitorSpec);
            int mx = m.Left + (int)Math.Round(x / 1000.0 * m.Width);
            int my = m.Top + (int)Math.Round(y / 1000.0 * m.Height);
            return new System.Drawing.Point(
                Math.Max(m.Left, Math.Min(m.Right - 1, mx)),
                Math.Max(m.Top, Math.Min(m.Bottom - 1, my))
            );
        }

        private static void SmoothMove(int tx, int ty, int durationMs, string label, Color color)
        {
            Win32.POINT cur; Win32.GetCursorPos(out cur);
            if (_ghostCursorEnabled) ShowGhostGlide(cur.X, cur.Y, tx, ty, durationMs, color, label);
            int steps = Math.Max(8, durationMs / 16);
            for (int i = 1; i <= steps; i++)
            {
                double t = (double)i / steps, ease = 1 - Math.Pow(1 - t, 3);
                Win32.SetCursorPos((int)Math.Round(cur.X + (tx - cur.X) * ease), (int)Math.Round(cur.Y + (ty - cur.Y) * ease));
                Thread.Sleep(11);
            }
            Win32.SetCursorPos(tx, ty);
        }

        private static void ShowGhostGlide(int sx, int sy, int tx, int ty, int durationMs, Color color, string label)
        {
            try
            {
                _hud.BeginInvoke((Action)(() => {
                    if (_activeGhost != null && !_activeGhost.IsDisposed)
                    {
                        try { _activeGhost.Close(); _activeGhost.Dispose(); } catch { }
                    }
                    var g = new GhostCursorForm(sx, sy, tx, ty, durationMs, color, label);
                    _activeGhost = g;
                    g.FormClosed += (s, e) => { if (_activeGhost == g) _activeGhost = null; };
                    g.Show();
                }));
            }
            catch { }
        }

        private static void ShowRipple(int x, int y, Color color)
        {
            try { _hud.BeginInvoke((Action)(() => { new RippleForm(x, y, color).Show(); })); } catch { }
        }

        private static void ShowHighlight(int x, int y, int w, int h, Color color)
        {
            try { _hud.BeginInvoke((Action)(() => { new HighlightBox(x, y, w, h, color).Show(); })); } catch { }
        }

        private static void ShowAnnotation(int x, int y, int w, int h, string label, int number, Color color, int ttlMs, bool hasArrow, int afx, int afy, string shape)
        {
            try
            {
                _hud.BeginInvoke((Action)(() => {
                    var form = new AnnotationForm(x, y, w, h, label, number, color, ttlMs, hasArrow, afx, afy, shape);
                    form.FormClosed += (s, e) => { _annotations.Remove(form); };
                    _annotations.Add(form);
                    form.Show();
                }));
            }
            catch { }
        }

        private static void ClearAnnotations()
        {
            try
            {
                _hud.BeginInvoke((Action)(() => {
                    var copy = _annotations.ToArray();
                    _annotations.Clear();
                    foreach (var f in copy) { try { f.Close(); f.Dispose(); } catch { } }
                }));
            }
            catch { }
        }

        private static byte[] ComputeThumb(Bitmap full)
        {
            const int tw = 32, th = 18;
            byte[] thumb = new byte[tw * th];
            using (var small = new Bitmap(tw, th, PixelFormat.Format24bppRgb))
            {
                using (var gs = Graphics.FromImage(small))
                {
                    gs.InterpolationMode = InterpolationMode.Bilinear;
                    gs.DrawImage(full, 0, 0, tw, th);
                }
                BitmapData bd = small.LockBits(new Rectangle(0, 0, tw, th), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                try
                {
                    int stride = Math.Abs(bd.Stride);
                    byte[] raw = new byte[stride * th];
                    Marshal.Copy(bd.Scan0, raw, 0, raw.Length);
                    int idx = 0;
                    for (int y = 0; y < th; y++)
                    {
                        int row = y * stride;
                        for (int x = 0; x < tw; x++)
                        {
                            int off = row + x * 3;
                            int b = raw[off], g = raw[off + 1], r = raw[off + 2];
                            thumb[idx++] = (byte)((r * 3 + g * 6 + b) / 10);
                        }
                    }
                }
                finally
                {
                    small.UnlockBits(bd);
                }
            }
            return thumb;
        }

        private static double DiffThumb(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length || a.Length == 0) return 999.0;
            long sum = 0;
            for (int i = 0; i < a.Length; i++) sum += Math.Abs(a[i] - b[i]);
            return (double)sum / a.Length;
        }

        private static Dictionary<string, object> SnapshotVerify(string monitorSpec, string mode)
        {
            Rectangle m = ResolveMonitor(monitorSpec);
            using (var full = new Bitmap(m.Width, m.Height, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(full))
                    g.CopyFromScreen(m.X, m.Y, 0, 0, new System.Drawing.Size(m.Width, m.Height), CopyPixelOperation.SourceCopy);
                var info = GetActiveWindowInfo();
                string winTitle = info["title"].ToString();
                byte[] thumb = ComputeThumb(full);
                if (mode == "compare")
                {
                    double diffVal = Math.Round(DiffThumb(_verifyThumbHash, thumb), 1);
                    bool windowChanged = !string.Equals(_verifyWindow, winTitle, StringComparison.Ordinal);
                    bool changed = diffVal >= 1.0 || windowChanged;
                    return new Dictionary<string, object> {
                        { "ok", true }, { "changed", changed }, { "diff", diffVal },
                        { "windowChanged", windowChanged }, { "activeWindow", winTitle }, { "prevWindow", _verifyWindow }
                    };
                }
                _verifyThumbHash = thumb;
                _verifyWindow = winTitle;
                return new Dictionary<string, object> { { "ok", true }, { "saved", true }, { "activeWindow", winTitle } };
            }
        }

        private static string CheckProtectedSurface()
        {
            try
            {
                var info = GetActiveWindowInfo();
                string proc = (info["process"] ?? "").ToString().Trim();
                if (_protectedProcs.Contains(proc)) return "Protected password manager active (" + proc + ")";
                var focused = AutomationElement.FocusedElement;
                if (focused != null && focused.Current.IsPassword) return "Password input field focused";
            }
            catch { }
            return null;
        }

        private static Dictionary<string, object> ConfirmAction(string title, string detail, int timeoutSecs)
        {
            bool approved = false;
            string reason = "cancelled";
            var done = new ManualResetEventSlim(false);
            Rectangle mon = ResolveMonitor("active");
            try
            {
                _hud.BeginInvoke((Action)(() =>
                {
                    try
                    {
                        using (var card = new ConfirmCardForm(title, detail, timeoutSecs, mon))
                        {
                            card.ShowDialog();
                            approved = card.Approved;
                            reason = card.Reason;
                        }
                    }
                    catch (Exception ex) { reason = "error:" + ex.Message; }
                    finally { done.Set(); }
                }));
                done.Wait(Math.Max(6, timeoutSecs + 3) * 1000);
            }
            catch (Exception ex) { reason = "error:" + ex.Message; }
            return new Dictionary<string, object> { { "ok", true }, { "approved", approved }, { "reason", reason } };
        }

        private static Dictionary<string, object> CaptureRegion(int rx, int ry, int rw, int rh, int maxWidth, int quality, string diffRef)
        {
            string prot = CheckProtectedSurface();
            if (prot != null)
                return new Dictionary<string, object> { { "ok", false }, { "blocked", "protected_surface" }, { "error", prot } };

            Rectangle vb = GetVirtualBounds();
            if (rw <= 0 || rh <= 0)
            {
                Rectangle m = ResolveMonitor("active");
                rx = m.X; ry = m.Y; rw = m.Width; rh = m.Height;
            }
            rx = Math.Max(vb.Left, Math.Min(vb.Right - 10, rx));
            ry = Math.Max(vb.Top, Math.Min(vb.Bottom - 10, ry));
            rw = Math.Max(10, Math.Min(vb.Right - rx, rw));
            rh = Math.Max(10, Math.Min(vb.Bottom - ry, rh));
            double scale = rw > maxWidth ? (double)maxWidth / rw : 1.0;
            int tw = (int)Math.Round(rw * scale), th = (int)Math.Round(rh * scale);

            using (var full = new Bitmap(rw, rh, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(full))
                    g.CopyFromScreen(rx, ry, 0, 0, new System.Drawing.Size(rw, rh), CopyPixelOperation.SourceCopy);

                var info = GetActiveWindowInfo();
                string winTitle = info["title"].ToString();
                double diffVal = -1;
                bool changed = true;
                bool windowChanged = false;
                if (diffRef == "save")
                {
                    _verifyThumbHash = ComputeThumb(full);
                    _verifyWindow = winTitle;
                }
                else if (diffRef == "compare")
                {
                    byte[] curThumb = ComputeThumb(full);
                    diffVal = Math.Round(DiffThumb(_verifyThumbHash, curThumb), 1);
                    windowChanged = !string.Equals(_verifyWindow, winTitle, StringComparison.Ordinal);
                    changed = diffVal >= 1.2 || windowChanged;
                }

                Bitmap target = full;
                if (tw != rw || th != rh)
                {
                    target = new Bitmap(tw, th, PixelFormat.Format24bppRgb);
                    using (var g2 = Graphics.FromImage(target))
                    {
                        g2.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g2.DrawImage(full, 0, 0, tw, th);
                    }
                }
                try
                {
                    ImageCodecInfo jpg = ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/jpeg");
                    var ep = new EncoderParameters(1);
                    ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)quality);
                    using (var ms = new MemoryStream())
                    {
                        target.Save(ms, jpg, ep);
                        Screen scr = Screen.FromPoint(new System.Drawing.Point(rx + rw / 2, ry + rh / 2));
                        Rectangle wa = scr.WorkingArea;
                        var res = new Dictionary<string, object> {
                            { "ok", true }, { "data", Convert.ToBase64String(ms.ToArray()) },
                            { "width", tw }, { "height", th },
                            { "regionX", rx }, { "regionY", ry }, { "regionW", rw }, { "regionH", rh },
                            { "workX", wa.X }, { "workY", wa.Y }, { "workW", wa.Width }, { "workH", wa.Height },
                            { "screenWidth", rw }, { "screenHeight", rh },
                            { "activeWindow", winTitle }, { "activeProcess", info["process"] }
                        };
                        if (diffRef == "compare")
                        {
                            res["diff"] = diffVal;
                            res["changed"] = changed;
                            res["windowChanged"] = windowChanged;
                            res["prevWindow"] = _verifyWindow;
                        }
                        return res;
                    }
                }
                finally { if (target != full) target.Dispose(); }
            }
        }

        private static Dictionary<string, object> SomCapture(string monitorSpec, int limit, int maxWidth, int quality, bool flash)
        {
            Rectangle m = ResolveMonitor(monitorSpec);
            _hud.MoveToMonitor(m);
            var uiaRes = UiaList(Math.Max(5, Math.Min(60, limit)));
            var rawEls = uiaRes.ContainsKey("elements") ? (uiaRes["elements"] as List<Dictionary<string, object>>) : new List<Dictionary<string, object>>();
            var marks = new List<Dictionary<string, object>>();
            var placedPts = new List<System.Drawing.Point>();

            using (var full = new Bitmap(m.Width, m.Height, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(full))
                {
                    g.CopyFromScreen(m.X, m.Y, 0, 0, new System.Drawing.Size(m.Width, m.Height), CopyPixelOperation.SourceCopy);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    int nextId = 1;
                    using (var f = new Font("Segoe UI", 10f, FontStyle.Bold))
                    using (var bgBrush = new SolidBrush(Color.FromArgb(228, 14, 165, 233)))
                    using (var fgBrush = new SolidBrush(Color.White))
                    using (var boxPen = new Pen(Color.FromArgb(200, 34, 211, 238), 2f))
                    {
                        foreach (var el in rawEls)
                        {
                            int rx = Convert.ToInt32(el["rx"]);
                            int ry = Convert.ToInt32(el["ry"]);
                            int rw = Convert.ToInt32(el["w"]);
                            int rh = Convert.ToInt32(el["h"]);
                            int cx = Convert.ToInt32(el["x"]);
                            int cy = Convert.ToInt32(el["y"]);
                            if (cx < m.Left || cx >= m.Right || cy < m.Top || cy >= m.Bottom) continue;

                            int lx = Math.Max(0, Math.Min(m.Width - 28, rx - m.Left));
                            int ly = Math.Max(0, Math.Min(m.Height - 22, ry - m.Top));

                            bool overlaps = false;
                            foreach (var p in placedPts)
                            {
                                if (Math.Abs(p.X - lx) < 26 && Math.Abs(p.Y - ly) < 18) { overlaps = true; break; }
                            }
                            if (overlaps) continue;
                            placedPts.Add(new System.Drawing.Point(lx, ly));

                            int idNum = nextId++;
                            string idStr = idNum.ToString();
                            g.DrawRectangle(boxPen, Math.Max(0, rx - m.Left), Math.Max(0, ry - m.Top), Math.Min(m.Width, rw), Math.Min(m.Height, rh));
                            SizeF sz = g.MeasureString(idStr, f);
                            int pw = Math.Max(22, (int)Math.Ceiling(sz.Width + 8));
                            int ph = 18;
                            g.FillRectangle(bgBrush, lx, ly, pw, ph);
                            g.DrawString(idStr, f, fgBrush, lx + (pw - sz.Width) / 2f, ly + (ph - sz.Height) / 2f);

                            marks.Add(new Dictionary<string, object> {
                                { "id", idNum },
                                { "name", el["name"] },
                                { "type", el["type"] },
                                { "rx", rx }, { "ry", ry }, { "w", rw }, { "h", rh },
                                { "cx", cx }, { "cy", cy }
                            });

                            if (flash && idNum <= 25)
                                ShowAnnotation(rx, ry, rw, rh, "", idNum, Color.FromArgb(34, 211, 238), 1600, false, 0, 0, "box");
                        }
                    }
                }

                double scale = m.Width > maxWidth ? (double)maxWidth / m.Width : 1.0;
                int tw = (int)Math.Round(m.Width * scale), th = (int)Math.Round(m.Height * scale);
                Bitmap target = full;
                if (tw != m.Width || th != m.Height)
                {
                    target = new Bitmap(tw, th, PixelFormat.Format24bppRgb);
                    using (var g2 = Graphics.FromImage(target))
                    {
                        g2.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g2.DrawImage(full, 0, 0, tw, th);
                    }
                }
                try
                {
                    ImageCodecInfo jpg = ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/jpeg");
                    var ep = new EncoderParameters(1);
                    ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)quality);
                    using (var ms = new MemoryStream())
                    {
                        target.Save(ms, jpg, ep);
                        var info = GetActiveWindowInfo();
                        return new Dictionary<string, object> {
                            { "ok", true }, { "data", Convert.ToBase64String(ms.ToArray()) },
                            { "marks", marks }, { "count", marks.Count },
                            { "regionX", m.X }, { "regionY", m.Y }, { "regionW", m.Width }, { "regionH", m.Height },
                            { "activeWindow", info["title"] }, { "activeProcess", info["process"] }
                        };
                    }
                }
                finally { if (target != full) target.Dispose(); }
            }
        }

        private static Dictionary<string, object> RunOfflineOcr(string monitorSpec, int rx, int ry, int rw, int rh, string query)
        {
            Rectangle vb = GetVirtualBounds();
            if (rw <= 0 || rh <= 0)
            {
                Rectangle m = ResolveMonitor(monitorSpec);
                rx = m.X; ry = m.Y; rw = m.Width; rh = m.Height;
            }
            rx = Math.Max(vb.Left, Math.Min(vb.Right - 10, rx));
            ry = Math.Max(vb.Top, Math.Min(vb.Bottom - 10, ry));
            rw = Math.Max(10, Math.Min(vb.Right - rx, rw));
            rh = Math.Max(10, Math.Min(vb.Bottom - ry, rh));

            string tmpPng = Path.Combine(Path.GetTempPath(), "pcpilot_ocr_" + Guid.NewGuid().ToString("N") + ".png");
            try
            {
                string prot = CheckProtectedSurface();
                if (prot != null)
                    return new Dictionary<string, object> { { "ok", false }, { "blocked", "protected_surface" }, { "error", prot } };

                double ocrScale = 1.0;
                using (var bmp = new Bitmap(rw, rh, PixelFormat.Format24bppRgb))
                {
                    using (var g = Graphics.FromImage(bmp))
                        g.CopyFromScreen(rx, ry, 0, 0, new System.Drawing.Size(rw, rh), CopyPixelOperation.SourceCopy);

                    // Downscale full-screen OCR to 1280px wide (~2.2x faster under high RAM load!) while keeping small crops 1:1
                    if (rw > 1280 && rh > 200)
                    {
                        ocrScale = 1280.0 / rw;
                        int sw = (int)Math.Round(rw * ocrScale);
                        int sh = (int)Math.Round(rh * ocrScale);
                        using (var scaled = new Bitmap(sw, sh, PixelFormat.Format24bppRgb))
                        {
                            using (var g2 = Graphics.FromImage(scaled))
                            {
                                g2.InterpolationMode = InterpolationMode.HighQualityBilinear;
                                g2.DrawImage(bmp, 0, 0, sw, sh);
                            }
                            scaled.Save(tmpPng, ImageFormat.Png);
                        }
                    }
                    else
                    {
                        bmp.Save(tmpPng, ImageFormat.Png);
                    }
                }

                string stdout = _ocrWorker.RecognizeJson(tmpPng);
                if (string.IsNullOrWhiteSpace(stdout))
                    return new Dictionary<string, object> { { "ok", false }, { "error", "Warm OCR worker returned empty output" } };

                var parsed = _json.Deserialize<Dictionary<string, object>>(stdout.Trim());
                if (parsed.ContainsKey("ok") && !Convert.ToBoolean(parsed["ok"]))
                    return new Dictionary<string, object> { { "ok", false }, { "error", parsed.ContainsKey("error") ? parsed["error"] : "OCR failed" } };

                string qLow = (query ?? "").Trim().ToLowerInvariant();
                string[] qTokens = qLow.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                var matches = new List<Dictionary<string, object>>();
                var fuzzyMatches = new List<Dictionary<string, object>>();
                var linesObj = parsed.ContainsKey("lines") ? parsed["lines"] as System.Collections.ArrayList : null;
                if (linesObj != null)
                {
                    double invScale = 1.0 / ocrScale;
                    foreach (var lObj in linesObj)
                    {
                        var lineDict = lObj as Dictionary<string, object>;
                        if (lineDict == null) continue;
                        string lineText = lineDict.ContainsKey("text") && lineDict["text"] != null ? lineDict["text"].ToString() : "";
                        var wordsObj = lineDict.ContainsKey("words") ? lineDict["words"] as System.Collections.ArrayList : null;
                        if (wordsObj == null) continue;
                        var wordList = new List<Dictionary<string, object>>();
                        int lx1 = int.MaxValue, ly1 = int.MaxValue, lx2 = int.MinValue, ly2 = int.MinValue;
                        foreach (var wObj in wordsObj)
                        {
                            var wd = wObj as Dictionary<string, object>;
                            if (wd == null) continue;
                            int wx = (int)Math.Round(Convert.ToInt32(wd["x"]) * invScale) + rx;
                            int wy = (int)Math.Round(Convert.ToInt32(wd["y"]) * invScale) + ry;
                            int ww = Math.Max(4, (int)Math.Round(Convert.ToInt32(wd["w"]) * invScale));
                            int wh = Math.Max(4, (int)Math.Round(Convert.ToInt32(wd["h"]) * invScale));
                            wd["x"] = wx; wd["y"] = wy; wd["w"] = ww; wd["h"] = wh;
                            wd["cx"] = wx + ww / 2; wd["cy"] = wy + wh / 2;
                            wordList.Add(wd);
                            if (wx < lx1) lx1 = wx; if (wy < ly1) ly1 = wy;
                            if (wx + ww > lx2) lx2 = wx + ww; if (wy + wh > ly2) ly2 = wy + wh;
                            if (qTokens.Length == 1 && wd["text"].ToString().ToLowerInvariant().Contains(qLow))
                                matches.Add(new Dictionary<string, object> {
                                    { "text", wd["text"] }, { "x", wx }, { "y", wy }, { "w", ww }, { "h", wh },
                                    { "cx", wx + ww / 2 }, { "cy", wy + wh / 2 }, { "line", lineText }, { "exact", wd["text"].ToString().Equals(qLow, StringComparison.OrdinalIgnoreCase) }
                                });
                        }
                        // Tight multi-word phrase span matching (e.g. "Ask anything" -> exact 2-word bbox, not whole row!)
                        if (qTokens.Length > 1 && wordList.Count >= qTokens.Length)
                        {
                            for (int i = 0; i <= wordList.Count - qTokens.Length; i++)
                            {
                                bool allMatch = true;
                                for (int k = 0; k < qTokens.Length; k++)
                                {
                                    string wt = wordList[i + k]["text"].ToString().ToLowerInvariant();
                                    if (!wt.Contains(qTokens[k])) { allMatch = false; break; }
                                }
                                if (allMatch)
                                {
                                    int px1 = int.MaxValue, py1 = int.MaxValue, px2 = int.MinValue, py2 = int.MinValue;
                                    var spanText = new List<string>();
                                    for (int k = 0; k < qTokens.Length; k++)
                                    {
                                        var swd = wordList[i + k];
                                        int sx = Convert.ToInt32(swd["x"]), sy = Convert.ToInt32(swd["y"]);
                                        int sw2 = Convert.ToInt32(swd["w"]), sh2 = Convert.ToInt32(swd["h"]);
                                        if (sx < px1) px1 = sx; if (sy < py1) py1 = sy;
                                        if (sx + sw2 > px2) px2 = sx + sw2; if (sy + sh2 > py2) py2 = sy + sh2;
                                        spanText.Add(swd["text"].ToString());
                                    }
                                    matches.Add(new Dictionary<string, object> {
                                        { "text", string.Join(" ", spanText) },
                                        { "x", px1 }, { "y", py1 }, { "w", px2 - px1 }, { "h", py2 - py1 },
                                        { "cx", (px1 + px2) / 2 }, { "cy", (py1 + py2) / 2 },
                                        { "line", lineText }, { "isSpan", true }
                                    });
                                }
                            }
                        }
                        // Fuzzy prefix/overlap fallback for long multi-word labels (e.g. "damisile (You) subtitle...")
                        if (qTokens.Length > 1 && matches.Count == 0 && wordList.Count > 0)
                        {
                            int hitCount = 0;
                            int fx1 = int.MaxValue, fy1 = int.MaxValue, fx2 = int.MinValue, fy2 = int.MinValue;
                            var hitWords = new List<string>();
                            foreach (var wd in wordList)
                            {
                                string wt = wd["text"].ToString().ToLowerInvariant();
                                bool matchedTok = false;
                                foreach (var qt in qTokens)
                                {
                                    if (qt.Length >= 3 && wt.Contains(qt)) { matchedTok = true; break; }
                                }
                                if (matchedTok)
                                {
                                    hitCount++;
                                    int sx = Convert.ToInt32(wd["x"]), sy = Convert.ToInt32(wd["y"]);
                                    int sw2 = Convert.ToInt32(wd["w"]), sh2 = Convert.ToInt32(wd["h"]);
                                    if (sx < fx1) fx1 = sx; if (sy < fy1) fy1 = sy;
                                    if (sx + sw2 > fx2) fx2 = sx + sw2; if (sy + sh2 > fy2) fy2 = sy + sh2;
                                    hitWords.Add(wd["text"].ToString());
                                }
                            }
                            if (hitCount >= Math.Min(2, qTokens.Length) && fx2 > fx1 && fy2 > fy1)
                            {
                                fuzzyMatches.Add(new Dictionary<string, object> {
                                    { "text", string.Join(" ", hitWords) },
                                    { "x", fx1 }, { "y", fy1 }, { "w", fx2 - fx1 }, { "h", fy2 - fy1 },
                                    { "cx", (fx1 + fx2) / 2 }, { "cy", (fy1 + fy2) / 2 },
                                    { "line", lineText }, { "isSpan", true }, { "fuzzyScore", hitCount }
                                });
                            }
                        }
                        else if (qLow.Length > 0 && matches.Count == 0 && lineText.ToLowerInvariant().Contains(qLow) && lx2 > lx1 && ly2 > ly1)
                        {
                            matches.Add(new Dictionary<string, object> {
                                { "text", lineText }, { "x", lx1 }, { "y", ly1 }, { "w", lx2 - lx1 }, { "h", ly2 - ly1 },
                                { "cx", (lx1 + lx2) / 2 }, { "cy", (ly1 + ly2) / 2 }, { "isLine", true }
                            });
                        }
                    }
                }
                if (matches.Count == 0 && fuzzyMatches.Count > 0)
                {
                    fuzzyMatches.Sort((a, b) => Convert.ToInt32(b["fuzzyScore"]).CompareTo(Convert.ToInt32(a["fuzzyScore"])));
                    matches.Add(fuzzyMatches[0]);
                }
                string fullText = parsed.ContainsKey("text") && parsed["text"] != null ? parsed["text"].ToString() : "";
                return new Dictionary<string, object> {
                    { "ok", true },
                    { "text", fullText.Length > 4000 ? fullText.Substring(0, 4000) : fullText },
                    { "lineCount", linesObj != null ? linesObj.Count : 0 },
                    { "matches", matches },
                    { "regionX", rx }, { "regionY", ry }, { "regionW", rw }, { "regionH", rh }
                };
            }
            catch (Exception ex)
            {
                return new Dictionary<string, object> { { "ok", false }, { "error", ex.Message } };
            }
            finally
            {
                try { if (File.Exists(tmpPng)) File.Delete(tmpPng); } catch { }
            }
        }

        private static Dictionary<string, object> GetActiveWindowInfo()
        {
            IntPtr h = Win32.GetForegroundWindow();
            uint pid; Win32.GetWindowThreadProcessId(h, out pid);
            if ((int)pid == _selfPid)
            {
                var wins = EnumTopWindows();
                if (wins.Count > 0) return wins[0];
            }
            var sb = new StringBuilder(512);
            Win32.GetWindowText(h, sb, 512);
            string proc = "";
            try { proc = Process.GetProcessById((int)pid).ProcessName; } catch { }
            return new Dictionary<string, object> { { "ok", true }, { "title", sb.ToString() }, { "process", proc }, { "pid", pid } };
        }

        private static List<Dictionary<string, object>> EnumTopWindows()
        {
            var list = new List<Dictionary<string, object>>();
            Win32.EnumWindows((h, _) => {
                if (!Win32.IsWindowVisible(h)) return true;
                int len = Win32.GetWindowTextLength(h);
                if (len <= 0) return true;
                uint pid; Win32.GetWindowThreadProcessId(h, out pid);
                if ((int)pid == _selfPid) return true;
                var sb = new StringBuilder(len + 1);
                Win32.GetWindowText(h, sb, sb.Capacity);
                string title = sb.ToString().Trim();
                if (string.IsNullOrEmpty(title) || title == "Program Manager") return true;
                string proc = "";
                try { proc = Process.GetProcessById((int)pid).ProcessName; } catch { }
                list.Add(new Dictionary<string, object> {
                    { "hwnd", h.ToInt64() }, { "title", title }, { "process", proc }, { "pid", pid },
                    { "minimized", Win32.IsIconic(h) }
                });
                return true;
            }, IntPtr.Zero);
            return list;
        }

        private static Dictionary<string, object> ListWindows()
        {
            return new Dictionary<string, object> { { "ok", true }, { "windows", EnumTopWindows() } };
        }

        private static Dictionary<string, object> CaptureIfChanged(string monitorSpec, int maxWidth, int quality, int threshold)
        {
            string prot = CheckProtectedSurface();
            if (prot != null)
                return new Dictionary<string, object> { { "ok", true }, { "changed", false }, { "blocked", "protected_surface" } };

            Rectangle m = ResolveMonitor(monitorSpec);
            _hud.MoveToMonitor(m);
            using (var full = new Bitmap(m.Width, m.Height, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(full))
                    g.CopyFromScreen(m.X, m.Y, 0, 0, new System.Drawing.Size(m.Width, m.Height), CopyPixelOperation.SourceCopy);

                byte[] thumb = ComputeThumb(full);
                double avgDiff = DiffThumb(_lastThumbHash, thumb);
                if (avgDiff < threshold)
                    return new Dictionary<string, object> { { "ok", true }, { "changed", false }, { "diff", Math.Round(avgDiff, 1) } };

                _lastThumbHash = thumb;
                double scale = m.Width > maxWidth ? (double)maxWidth / m.Width : 1.0;
                int rw = (int)Math.Round(m.Width * scale), rh = (int)Math.Round(m.Height * scale);
                using (var target = new Bitmap(rw, rh, PixelFormat.Format24bppRgb))
                {
                    using (var g2 = Graphics.FromImage(target))
                    {
                        g2.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g2.DrawImage(full, 0, 0, rw, rh);
                    }
                    ImageCodecInfo jpg = ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/jpeg");
                    var ep = new EncoderParameters(1);
                    ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)quality);
                    using (var ms = new MemoryStream())
                    {
                        target.Save(ms, jpg, ep);
                        var info = GetActiveWindowInfo();
                        return new Dictionary<string, object> {
                            { "ok", true }, { "changed", true }, { "diff", Math.Round(avgDiff, 1) },
                            { "data", Convert.ToBase64String(ms.ToArray()) },
                            { "regionX", m.X }, { "regionY", m.Y }, { "regionW", m.Width }, { "regionH", m.Height },
                            { "activeWindow", info["title"] }, { "activeProcess", info["process"] }
                        };
                    }
                }
            }
        }

        private static Dictionary<string, object> WindowAction(string query, string action)
        {
            if (string.IsNullOrWhiteSpace(query))
                return new Dictionary<string, object> { { "ok", false }, { "error", "You must specify which window/app to " + action } };
            string q = query.Trim().ToLowerInvariant();
            if (q == "self" || q == "pc pilot" || q == "pcpilot" || q == "yourself" || q == "pc pilot live voice")
                return new Dictionary<string, object> { { "ok", false }, { "error", "To close PC Pilot itself, call quit_self instead of close_window." } };

            var wins = EnumTopWindows();
            var matches = wins.Where(w =>
                w["title"].ToString().ToLowerInvariant().Contains(q) ||
                w["process"].ToString().ToLowerInvariant().Contains(q)).ToList();

            // Never accidentally close Antigravity or PC Pilot terminal unless explicitly named!
            if (matches.Count == 0)
                return new Dictionary<string, object> { { "ok", false }, { "error", "No open window matching: " + query }, { "openWindows", wins.Take(8).Select(w => w["process"] + ": " + w["title"]).ToList() } };

            if (matches.Count > 1 && action == "close")
            {
                // Prefer exact process name match first
                var exactProc = matches.Where(w => w["process"].ToString().ToLowerInvariant() == q).ToList();
                if (exactProc.Count == 1) matches = exactProc;
                else
                {
                    return new Dictionary<string, object> {
                        { "ok", false },
                        { "error", "Multiple windows matched '" + query + "'. Specify a more exact title." },
                        { "matches", matches.Select(w => w["process"] + ": " + w["title"]).ToList() }
                    };
                }
            }

            var target = matches[0];
            IntPtr h = new IntPtr(Convert.ToInt64(target["hwnd"]));
            if (action == "close")
            {
                Win32.PostMessage(h, Win32.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                Thread.Sleep(350);
                bool stillOpen = Win32.IsWindow(h) && Win32.IsWindowVisible(h);
                if (stillOpen)
                {
                    return new Dictionary<string, object> {
                        { "ok", false }, { "action", action }, { "stillOpen", true },
                        { "title", target["title"] }, { "process", target["process"] },
                        { "error", "Window '" + target["title"] + "' did not close (may have unsaved changes or run as Administrator)." }
                    };
                }
            }
            else if (action == "minimize")
            {
                Win32.ShowWindow(h, Win32.SW_MINIMIZE);
                Thread.Sleep(220);
                if (!Win32.IsIconic(h))
                {
                    return new Dictionary<string, object> {
                        { "ok", false }, { "action", action }, { "elevated", true },
                        { "title", target["title"] }, { "process", target["process"] },
                        { "error", "Could not minimize '" + target["title"] + "' (likely running as Administrator — Windows UIPI blocks non-admin control)." }
                    };
                }
            }
            else if (action == "maximize")
            {
                if (Win32.IsIconic(h)) Win32.ShowWindow(h, Win32.SW_RESTORE);
                Win32.ShowWindow(h, Win32.SW_MAXIMIZE);
                Thread.Sleep(220);
                if (!Win32.IsZoomed(h))
                {
                    // Retry after bringing to top
                    Win32.BringWindowToTop(h);
                    Win32.ShowWindow(h, Win32.SW_MAXIMIZE);
                    Thread.Sleep(180);
                }
                if (!Win32.IsZoomed(h))
                {
                    return new Dictionary<string, object> {
                        { "ok", false }, { "action", action }, { "elevated", true },
                        { "title", target["title"] }, { "process", target["process"] },
                        { "error", "Could not maximize '" + target["title"] + "' (it is running as Administrator — Windows UIPI blocks non-admin apps from resizing elevated windows like Task Manager). Tell the user honestly." }
                    };
                }
            }
            return new Dictionary<string, object> {
                { "ok", true }, { "action", action },
                { "title", target["title"] }, { "process", target["process"] }
            };
        }

        private static Dictionary<string, object> GetClipboardText()
        {
            string txt = "";
            var t = new Thread(() => { try { if (System.Windows.Forms.Clipboard.ContainsText()) txt = System.Windows.Forms.Clipboard.GetText(); } catch { } });
            t.SetApartmentState(ApartmentState.STA);
            t.Start(); t.Join(1500);
            return new Dictionary<string, object> { { "ok", true }, { "text", txt.Length > 4000 ? txt.Substring(0, 4000) : txt }, { "length", txt.Length } };
        }

        private static Dictionary<string, object> SetClipboardText(string text)
        {
            bool ok = false;
            var t = new Thread(() => { try { System.Windows.Forms.Clipboard.SetText(text ?? ""); ok = true; } catch { } });
            t.SetApartmentState(ApartmentState.STA);
            t.Start(); t.Join(1500);
            return new Dictionary<string, object> { { "ok", ok }, { "length", (text ?? "").Length } };
        }

        private static Dictionary<string, object> GetFocusedInputInfo()
        {
            var win = GetActiveWindowInfo();
            string ctrlDesc = "unknown";
            bool editable = true;
            string warn = null;
            try
            {
                var el = AutomationElement.FocusedElement;
                if (el != null)
                {
                    var cur = el.Current;
                    string ct = cur.ControlType != null ? cur.ControlType.ProgrammaticName.Replace("ControlType.", "") : "Unknown";
                    string nm = (cur.Name ?? "").Trim();
                    if (nm.Length > 40) nm = nm.Substring(0, 37) + "...";
                    ctrlDesc = string.IsNullOrEmpty(nm) ? ct : (ct + " \"" + nm + "\"");
                    object pat;
                    bool hasVal = el.TryGetCurrentPattern(ValuePattern.Pattern, out pat) && !((ValuePattern)pat).Current.IsReadOnly;
                    bool hasTxt = el.TryGetCurrentPattern(TextPattern.Pattern, out pat);
                    bool isEditType = ct == "Edit" || ct == "Document" || ct == "ComboBox";
                    bool isNonEditChrome = ct == "Button" || ct == "TabItem" || ct == "MenuItem" || ct == "CheckBox" || ct == "RadioButton" || ct == "Hyperlink" || ct == "TitleBar" || ct == "Window";
                    editable = isEditType || hasVal || hasTxt || !isNonEditChrome;
                    if (!editable)
                        warn = "Focused element is " + ctrlDesc + " in '" + win["title"] + "' (NOT a text box). Click the text input field first!";
                }
            }
            catch { }
            var res = new Dictionary<string, object> {
                { "ok", true },
                { "activeWindow", win["title"] },
                { "activeProcess", win["process"] },
                { "focusedControl", ctrlDesc },
                { "editable", editable }
            };
            if (!string.IsNullOrEmpty(warn)) res["warning"] = warn;
            return res;
        }

        private static Dictionary<string, object> PasteText(string text, bool pressEnter)
        {
            var finfo = GetFocusedInputInfo();
            var r = SetClipboardText(text);
            if (!Convert.ToBoolean(r["ok"])) return r;
            Thread.Sleep(55);
            PressCombo("Ctrl+V");
            if (pressEnter) { Thread.Sleep(55); PressCombo("Enter"); }
            var res = new Dictionary<string, object> {
                { "ok", true }, { "length", (text ?? "").Length }, { "method", "clipboard_paste" },
                { "activeWindow", finfo["activeWindow"] },
                { "activeProcess", finfo["activeProcess"] },
                { "focusedControl", finfo["focusedControl"] },
                { "focusedEditable", finfo["editable"] }
            };
            if (finfo.ContainsKey("warning")) res["warning"] = finfo["warning"];
            return res;
        }

        private static void TapVk(ushort vk)
        {
            int sz = Marshal.SizeOf(typeof(Win32.INPUT));
            var inputs = new Win32.INPUT[2];
            inputs[0] = new Win32.INPUT { type = Win32.INPUT_KEYBOARD, U = new Win32.InputUnion { ki = new Win32.KEYBDINPUT { wVk = vk } } };
            inputs[1] = new Win32.INPUT { type = Win32.INPUT_KEYBOARD, U = new Win32.InputUnion { ki = new Win32.KEYBDINPUT { wVk = vk, dwFlags = Win32.KEYEVENTF_KEYUP } } };
            Win32.SendInput(2, inputs, sz);
        }

        private static Dictionary<string, object> SystemControl(string action)
        {
            string a = (action ?? "").Trim().ToLowerInvariant();
            switch (a)
            {
                case "volume_up": for (int i = 0; i < 4; i++) TapVk(Win32.VK_VOLUME_UP); break;
                case "volume_down": for (int i = 0; i < 4; i++) TapVk(Win32.VK_VOLUME_DOWN); break;
                case "mute_audio": TapVk(Win32.VK_VOLUME_MUTE); break;
                case "play_pause": TapVk(Win32.VK_MEDIA_PLAY_PAUSE); break;
                case "next_track": TapVk(Win32.VK_MEDIA_NEXT_TRACK); break;
                case "prev_track": TapVk(Win32.VK_MEDIA_PREV_TRACK); break;
                case "show_desktop": PressCombo("Win+D"); break;
                case "lock_pc": Win32.LockWorkStation(); break;
                default: return new Dictionary<string, object> { { "ok", false }, { "error", "Unknown system_control action: " + action } };
            }
            return new Dictionary<string, object> { { "ok", true }, { "action", a } };
        }

        private static Dictionary<string, object> SaveScreenshot(string monitorSpec)
        {
            string picDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "PC Pilot");
            Directory.CreateDirectory(picDir);
            string file = Path.Combine(picDir, "capture-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png");
            Rectangle m = ResolveMonitor(monitorSpec);
            using (var bmp = new Bitmap(m.Width, m.Height, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(m.X, m.Y, 0, 0, new System.Drawing.Size(m.Width, m.Height), CopyPixelOperation.SourceCopy);
                bmp.Save(file, ImageFormat.Png);
            }
            return new Dictionary<string, object> { { "ok", true }, { "path", file }, { "width", m.Width }, { "height", m.Height } };
        }

        private static Dictionary<string, object> GetNetworkSummary()
        {
            var net = new Dictionary<string, object>();
            try
            {
                var active = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                                n.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                                n.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                    .OrderByDescending(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 || n.NetworkInterfaceType == NetworkInterfaceType.Ethernet ? 1 : 0)
                    .FirstOrDefault();
                if (active != null)
                {
                    var stats = active.GetIPv4Statistics();
                    net["adapter"] = active.Name;
                    net["type"] = active.NetworkInterfaceType.ToString();
                    net["speedMbps"] = active.Speed > 0 ? Math.Round(active.Speed / 1e6, 0) : 0;
                    net["sentMb"] = Math.Round(stats.BytesSent / (1024.0 * 1024.0), 1);
                    net["receivedMb"] = Math.Round(stats.BytesReceived / (1024.0 * 1024.0), 1);
                }
            }
            catch { }
            try
            {
                var psi = new ProcessStartInfo {
                    FileName = "netsh.exe", Arguments = "wlan show interfaces",
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true
                };
                using (var p = Process.Start(psi))
                {
                    if (p != null)
                    {
                        string outText = p.StandardOutput.ReadToEnd();
                        p.WaitForExit(1200);
                        foreach (var rawLine in outText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            int idx = rawLine.IndexOf(':');
                            if (idx <= 0) continue;
                            string k = rawLine.Substring(0, idx).Trim().ToLowerInvariant();
                            string v = rawLine.Substring(idx + 1).Trim();
                            if (k == "ssid") net["wifiSsid"] = v;
                            else if (k == "signal") net["wifiSignal"] = v;
                            else if (k == "radio type") net["wifiRadio"] = v;
                            else if (k == "receive rate (mbps)") net["wifiRxMbps"] = v;
                            else if (k == "transmit rate (mbps)") net["wifiTxMbps"] = v;
                            else if (k == "state") net["wifiState"] = v;
                        }
                    }
                }
            }
            catch { }
            return net;
        }

        private static Dictionary<string, object> GetSystemInfo()
        {
            var snap = _vitals.CollectSnapshot(EnumTopWindows());
            Rectangle vb = GetVirtualBounds();
            snap["screen"] = Win32.GetSystemMetrics(Win32.SM_CXSCREEN) + "x" + Win32.GetSystemMetrics(Win32.SM_CYSCREEN);
            snap["virtualScreen"] = vb.Width + "x" + vb.Height;
            snap["monitorCount"] = Screen.AllScreens != null ? Screen.AllScreens.Length : 1;
            snap["network"] = GetNetworkSummary();
            return snap;
        }

        private static Dictionary<string, object> RunPcAudit()
        {
            var snap = GetSystemInfo();
            // 1. Real disk drives & free space
            var drives = new List<Dictionary<string, object>>();
            try
            {
                foreach (var d in DriveInfo.GetDrives())
                {
                    if (!d.IsReady || d.TotalSize <= 0) continue;
                    double totalGb = Math.Round(d.TotalSize / (1024.0 * 1024.0 * 1024.0), 1);
                    double freeGb = Math.Round(d.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0), 1);
                    double usedGb = Math.Round(totalGb - freeGb, 1);
                    int usedPct = (int)Math.Round((usedGb / totalGb) * 100.0);
                    drives.Add(new Dictionary<string, object> {
                        { "name", d.Name }, { "label", d.VolumeLabel }, { "type", d.DriveType.ToString() },
                        { "freeGb", freeGb }, { "usedGb", usedGb }, { "totalGb", totalGb }, { "usedPercent", usedPct }
                    });
                }
            }
            catch { }

            // 2. Real installed software (Registry Uninstall + Start Menu, deduped)
            var apps = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            var regRoots = new[] {
                new KeyValuePair<RegistryKey, string>(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
                new KeyValuePair<RegistryKey, string>(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"),
                new KeyValuePair<RegistryKey, string>(Registry.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")
            };
            foreach (var pair in regRoots)
            {
                try
                {
                    using (var key = pair.Key.OpenSubKey(pair.Value))
                    {
                        if (key == null) continue;
                        foreach (var subName in key.GetSubKeyNames())
                        {
                            try
                            {
                                using (var sub = key.OpenSubKey(subName))
                                {
                                    if (sub == null) continue;
                                    object sysComp = sub.GetValue("SystemComponent");
                                    if (sysComp != null && sysComp.ToString() == "1") continue;
                                    string dn = (sub.GetValue("DisplayName") ?? "").ToString().Trim();
                                    if (string.IsNullOrEmpty(dn)) continue;
                                    string dl = dn.ToLowerInvariant();
                                    if (dl.Contains("redistributable") || dl.Contains("update for ") || dl.Contains("security update") || dl.Contains("windows sdk") || dl.Contains("hotfix"))
                                        continue;
                                    apps.Add(dn);
                                }
                            }
                            catch { }
                        }
                    }
                }
                catch { }
            }
            foreach (var kv in _startApps)
            {
                string n = (kv.Key ?? "").Trim();
                if (n.Length >= 2 && !n.ToLowerInvariant().Contains("uninstall") && !n.ToLowerInvariant().Contains("readme"))
                    apps.Add(n);
            }

            // 3. User folders overview + recent files
            var folders = new List<Dictionary<string, object>>();
            var recentFiles = new List<KeyValuePair<DateTime, Dictionary<string, object>>>();
            var userDirs = new[] {
                new KeyValuePair<string, string>("Desktop", Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)),
                new KeyValuePair<string, string>("Documents", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)),
                new KeyValuePair<string, string>("Downloads", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")),
                new KeyValuePair<string, string>("Pictures", Environment.GetFolderPath(Environment.SpecialFolder.MyPictures))
            };
            foreach (var ud in userDirs)
            {
                if (string.IsNullOrEmpty(ud.Value) || !Directory.Exists(ud.Value)) continue;
                try
                {
                    var di = new DirectoryInfo(ud.Value);
                    var topFiles = di.GetFiles();
                    var topDirs = di.GetDirectories();
                    long bytes = 0;
                    foreach (var fi in topFiles)
                    {
                        bytes += fi.Length;
                        recentFiles.Add(new KeyValuePair<DateTime, Dictionary<string, object>>(fi.LastWriteTime, new Dictionary<string, object> {
                            { "folder", ud.Key }, { "name", fi.Name },
                            { "kb", (int)Math.Round(fi.Length / 1024.0) },
                            { "modified", fi.LastWriteTime.ToString("MMM d h:mm tt") }
                        }));
                    }
                    folders.Add(new Dictionary<string, object> {
                        { "name", ud.Key },
                        { "topFiles", topFiles.Length },
                        { "subfolders", topDirs.Length },
                        { "topFilesMb", Math.Round(bytes / (1024.0 * 1024.0), 1) }
                    });
                }
                catch { }
            }
            recentFiles.Sort((a, b) => b.Key.CompareTo(a.Key));

            // 4. Hardware / OS specs
            string cpuName = "";
            try
            {
                using (var ck = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                    if (ck != null) cpuName = (ck.GetValue("ProcessorNameString") ?? "").ToString().Trim();
            }
            catch { }
            double uptimeHours = Math.Round(Win32.GetTickCount64() / 3600000.0, 1);

            snap["drives"] = drives;
            snap["cpuName"] = cpuName;
            snap["cpuCores"] = Environment.ProcessorCount;
            snap["osVersion"] = Environment.OSVersion.VersionString;
            snap["uptimeHours"] = uptimeHours;
            snap["installedAppsCount"] = apps.Count;
            snap["installedApps"] = apps.Take(85).ToList();
            snap["userFolders"] = folders;
            snap["recentFiles"] = recentFiles.Take(12).Select(x => x.Value).ToList();
            return snap;
        }

        private static Dictionary<string, object> KillProcessSafe(string name)
        {
            string clean = (name ?? "").Trim().Replace(".exe", "");
            if (string.IsNullOrEmpty(clean))
                return new Dictionary<string, object> { { "ok", false }, { "error", "Process name required." } };
            var blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
                "system", "idle", "csrss", "lsass", "wininit", "winlogon", "services", "smss", "dwm", "explorer", "svchost", "pc_pilot_host", "node"
            };
            if (blocked.Contains(clean))
                return new Dictionary<string, object> { { "ok", false }, { "error", "Refused to kill critical system process: " + clean } };
            int killed = 0;
            long freedBytes = 0;
            foreach (var p in Process.GetProcessesByName(clean))
            {
                try
                {
                    freedBytes += p.WorkingSet64;
                    p.Kill();
                    killed++;
                }
                catch { }
                finally { try { p.Dispose(); } catch { } }
            }
            return killed > 0
                ? new Dictionary<string, object> { { "ok", true }, { "process", clean }, { "killed", killed }, { "freedMb", (int)Math.Round(freedBytes / (1024.0 * 1024.0)) } }
                : new Dictionary<string, object> { { "ok", false }, { "error", "No running process named: " + clean } };
        }

        private static Dictionary<string, object> FocusWindow(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return new Dictionary<string, object> { { "ok", false }, { "error", "Empty query" } };
            string q = query.Trim().ToLowerInvariant();
            var wins = EnumTopWindows();
            var match = wins.FirstOrDefault(w => w["title"].ToString().ToLowerInvariant().Contains(q) || w["process"].ToString().ToLowerInvariant().Contains(q));
            if (match == null) return new Dictionary<string, object> { { "ok", false }, { "error", "No window matching: " + query } };
            IntPtr h = new IntPtr(Convert.ToInt64(match["hwnd"]));
            if (Win32.IsIconic(h)) Win32.ShowWindow(h, Win32.SW_RESTORE);
            uint dummyPid;
            uint targetThread = Win32.GetWindowThreadProcessId(h, out dummyPid);
            uint myThread = Win32.GetCurrentThreadId();
            Win32.AttachThreadInput(myThread, targetThread, true);
            Win32.BringWindowToTop(h);
            Win32.SetForegroundWindow(h);
            Win32.AttachThreadInput(myThread, targetThread, false);
            Thread.Sleep(250);
            return new Dictionary<string, object> { { "ok", true }, { "title", match["title"] }, { "process", match["process"] } };
        }

        private static Dictionary<string, object> OpenApp(string app)
        {
            if (string.IsNullOrWhiteSpace(app)) return new Dictionary<string, object> { { "ok", false }, { "error", "Empty app name" } };
            string raw = app.Trim(), lower = raw.ToLowerInvariant();
            string target = null;

            if (raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                // Honor optional PC_PILOT_BROWSER preference; otherwise open with Windows default browser
                string pref = (Environment.GetEnvironmentVariable("PC_PILOT_BROWSER") ?? "").Trim().ToLowerInvariant();
                if (!string.IsNullOrEmpty(pref) && pref != "default")
                {
                    var match = _startApps.FirstOrDefault(kv => kv.Key.ToLowerInvariant().Contains(pref));
                    if (!string.IsNullOrEmpty(match.Value))
                    {
                        Process.Start(new ProcessStartInfo { FileName = "cmd.exe", Arguments = "/c start \"\" \"" + match.Value + "\" \"" + raw + "\"", CreateNoWindow = true, UseShellExecute = false });
                        Thread.Sleep(600);
                        var wu = GetActiveWindowInfo();
                        return new Dictionary<string, object> { { "ok", true }, { "launched", raw }, { "browser", match.Key }, { "activeWindow", wu["title"] }, { "activeProcess", wu["process"] } };
                    }
                }
                target = raw;
            }
            else if (AppAliases.ContainsKey(lower) && (AppAliases[lower].Contains(":") ? (AppAliases[lower].EndsWith(":") || File.Exists(AppAliases[lower])) : true))
            {
                target = AppAliases[lower];
            }
            else
            {
                // Fuzzy match installed Start Menu shortcuts!
                var exact = _startApps.FirstOrDefault(kv => kv.Key.Equals(raw, StringComparison.OrdinalIgnoreCase));
                var partial = _startApps.FirstOrDefault(kv => kv.Key.ToLowerInvariant().Contains(lower));
                if (!string.IsNullOrEmpty(exact.Value)) target = exact.Value;
                else if (!string.IsNullOrEmpty(partial.Value)) target = partial.Value;
                else target = raw;
            }

            // Record foreground HWND before launch so we can detect when the new app actually takes focus!
            IntPtr prevHwnd = Win32.GetForegroundWindow();

            // Launch silently detached (zero console spam from VS Code / Electron / etc.)
            bool isUri = target.Contains("://") || (target.EndsWith(":") && !target.Contains("\\"));
            if (!isUri && File.Exists(target) && target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                var psi = new ProcessStartInfo {
                    FileName = target,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                var p = Process.Start(psi);
                if (p != null)
                {
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                }
            }
            else
            {
                Process.Start(new ProcessStartInfo { FileName = target, UseShellExecute = true });
            }

            // Poll up to 2.4s waiting for a NEW foreground window (or actively focus the launched app!)
            string hint = Path.GetFileNameWithoutExtension(target).ToLowerInvariant();
            if (isUri || string.IsNullOrEmpty(hint)) hint = lower;
            bool focused = false;
            Dictionary<string, object> win = GetActiveWindowInfo();
            for (int i = 0; i < 14; i++)
            {
                Thread.Sleep(160);
                IntPtr fg = Win32.GetForegroundWindow();
                uint fgPid; Win32.GetWindowThreadProcessId(fg, out fgPid);
                win = GetActiveWindowInfo();
                string wp = (win["process"] ?? "").ToString().ToLowerInvariant();
                string wt = (win["title"] ?? "").ToString().ToLowerInvariant();
                if (fg != IntPtr.Zero && fg != prevHwnd && (int)fgPid != _selfPid && !string.IsNullOrEmpty(wt))
                {
                    focused = true;
                    break;
                }
                if (i == 6 && !isUri && hint.Length >= 3)
                {
                    // App may have opened in background (e.g. modern Notepad or existing instance) — bring it to front!
                    var fRes = FocusWindow(hint);
                    if (fRes.ContainsKey("ok") && Convert.ToBoolean(fRes["ok"]))
                    {
                        win = GetActiveWindowInfo();
                        focused = true;
                        break;
                    }
                }
            }
            return new Dictionary<string, object> {
                { "ok", true }, { "launched", target }, { "focused", focused },
                { "activeWindow", win["title"] }, { "activeProcess", win["process"] },
                { "note", focused ? "App is open and focused." : "App launched, but foreground window is still '" + win["title"] + "'. Call window_control(focus) before typing!" }
            };
        }

        private static Dictionary<string, object> SearchFiles(string query)
        {
            string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Everything\Everything.exe");
            if (!File.Exists(exe)) return new Dictionary<string, object> { { "ok", false }, { "error", "Everything.exe not found" } };
            Process.Start(new ProcessStartInfo { FileName = exe, Arguments = "-s \"" + query.Replace("\"", "") + "\"", UseShellExecute = false, CreateNoWindow = true });
            Thread.Sleep(600);
            var win = GetActiveWindowInfo();
            return new Dictionary<string, object> { { "ok", true }, { "query", query }, { "activeWindow", win["title"] } };
        }

        private static bool IsInteractive(ControlType ct)
        {
            return ct == ControlType.Button || ct == ControlType.MenuItem || ct == ControlType.ComboBox ||
                   ct == ControlType.ListItem || ct == ControlType.TabItem || ct == ControlType.Hyperlink ||
                   ct == ControlType.Edit || ct == ControlType.CheckBox || ct == ControlType.RadioButton ||
                   ct == ControlType.SplitButton || ct == ControlType.TreeItem;
        }

        private static IntPtr GetTargetWindowHandle()
        {
            IntPtr h = Win32.GetForegroundWindow();
            uint pid; Win32.GetWindowThreadProcessId(h, out pid);
            if (h == IntPtr.Zero || (int)pid == _selfPid)
            {
                var wins = EnumTopWindows();
                if (wins.Count > 0) return new IntPtr(Convert.ToInt64(wins[0]["hwnd"]));
            }
            return h;
        }

        private static Dictionary<string, object> UiaList(int limit)
        {
            var items = new List<Dictionary<string, object>>();
            try
            {
                IntPtr h = GetTargetWindowHandle();
                var root = AutomationElement.FromHandle(h);
                if (root == null) return new Dictionary<string, object> { { "ok", false }, { "error", "No UIA root" } };
                Rectangle vb = GetVirtualBounds();
                var walker = TreeWalker.ControlViewWalker;
                var q = new Queue<AutomationElement>();
                q.Enqueue(root);
                int visited = 0;
                while (q.Count > 0 && items.Count < limit && visited < 350)
                {
                    var el = q.Dequeue();
                    visited++;
                    try
                    {
                        var cur = el.Current;
                        if (!cur.IsOffscreen && IsInteractive(cur.ControlType) && !string.IsNullOrWhiteSpace(cur.Name))
                        {
                            Rect r = cur.BoundingRectangle;
                            if (!r.IsEmpty && r.Width >= 8 && r.Height >= 8 && r.Right > vb.Left && r.Bottom > vb.Top && r.Left < vb.Right && r.Top < vb.Bottom)
                            {
                                items.Add(new Dictionary<string, object> {
                                    { "name", cur.Name.Length > 60 ? cur.Name.Substring(0, 60) : cur.Name },
                                    { "type", cur.ControlType.ProgrammaticName.Replace("ControlType.", "") },
                                    { "rx", (int)Math.Round(r.Left) },
                                    { "ry", (int)Math.Round(r.Top) },
                                    { "x", (int)Math.Round(r.Left + r.Width / 2) },
                                    { "y", (int)Math.Round(r.Top + r.Height / 2) },
                                    { "w", (int)Math.Round(r.Width) },
                                    { "h", (int)Math.Round(r.Height) }
                                });
                            }
                        }
                        var child = walker.GetFirstChild(el);
                        while (child != null && q.Count < 400)
                        {
                            q.Enqueue(child);
                            child = walker.GetNextSibling(child);
                        }
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                return new Dictionary<string, object> { { "ok", false }, { "error", ex.Message } };
            }
            return new Dictionary<string, object> { { "ok", true }, { "elements", items } };
        }

        private static AutomationElement UiaFindElement(string query, out int bestScore, out Rect bestRect, out string bestName, out string bestType)
        {
            bestScore = 0;
            bestRect = Rect.Empty;
            bestName = "";
            bestType = "";
            if (string.IsNullOrWhiteSpace(query)) return null;
            string qLow = query.Trim().ToLowerInvariant();
            try
            {
                Rectangle vb = GetVirtualBounds();
                var root = AutomationElement.FromHandle(GetTargetWindowHandle());
                if (root == null) return null;

                AutomationElement best = null;
                var walker = TreeWalker.ControlViewWalker;
                var queue = new Queue<AutomationElement>();
                queue.Enqueue(root);
                int visited = 0;
                while (queue.Count > 0 && visited < 400)
                {
                    var el = queue.Dequeue();
                    visited++;
                    try
                    {
                        var cur = el.Current;
                        if (!cur.IsOffscreen && IsInteractive(cur.ControlType) && !string.IsNullOrWhiteSpace(cur.Name))
                        {
                            string n = cur.Name.Trim().ToLowerInvariant();
                            int score = 0;
                            if (n == qLow) score = 100;
                            else if (n.StartsWith(qLow) || qLow.StartsWith(n)) score = n.Length >= 3 ? 85 : 0;
                            else if (qLow.Length >= 4 && n.Contains(qLow)) score = 70;
                            if (score > bestScore)
                            {
                                Rect r = cur.BoundingRectangle;
                                if (!r.IsEmpty && r.Width >= 8 && r.Height >= 8 && r.Right > vb.Left && r.Bottom > vb.Top && r.Left < vb.Right && r.Top < vb.Bottom)
                                {
                                    bestScore = score;
                                    best = el;
                                    bestRect = r;
                                    bestName = cur.Name.Trim();
                                    bestType = cur.ControlType.ProgrammaticName.Replace("ControlType.", "");
                                }
                            }
                        }
                        var child = walker.GetFirstChild(el);
                        while (child != null && queue.Count < 450)
                        {
                            queue.Enqueue(child);
                            child = walker.GetNextSibling(child);
                        }
                    }
                    catch { }
                }
                return bestScore >= 70 ? best : null;
            }
            catch { return null; }
        }

        private static Dictionary<string, object> UiaFind(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return new Dictionary<string, object> { { "ok", false }, { "found", false } };
            int bestScore; Rect bestRect; string bestName; string bestType;
            AutomationElement best = UiaFindElement(query, out bestScore, out bestRect, out bestName, out bestType);
            if (best != null)
            {
                return new Dictionary<string, object> {
                    { "ok", true }, { "found", true },
                    { "name", bestName }, { "type", bestType }, { "score", bestScore },
                    { "x", (int)Math.Round(bestRect.Left) }, { "y", (int)Math.Round(bestRect.Top) },
                    { "w", (int)Math.Round(bestRect.Width) }, { "h", (int)Math.Round(bestRect.Height) },
                    { "cx", (int)Math.Round(bestRect.Left + bestRect.Width / 2) },
                    { "cy", (int)Math.Round(bestRect.Top + bestRect.Height / 2) }
                };
            }
            return new Dictionary<string, object> { { "ok", true }, { "found", false } };
        }

        private static Dictionary<string, object> UiaInvoke(string query)
        {
            int bestScore; Rect bestRect; string bestName; string bestType;
            AutomationElement el = UiaFindElement(query, out bestScore, out bestRect, out bestName, out bestType);
            if (el == null) return new Dictionary<string, object> { { "ok", false }, { "error", "UIA element not found: " + query } };
            try
            {
                object pat;
                if (el.TryGetCurrentPattern(InvokePattern.Pattern, out pat))
                {
                    ((InvokePattern)pat).Invoke();
                    return new Dictionary<string, object> { { "ok", true }, { "pattern", "InvokePattern" }, { "name", bestName }, { "type", bestType }, { "cursorStolen", false } };
                }
                if (el.TryGetCurrentPattern(TogglePattern.Pattern, out pat))
                {
                    ((TogglePattern)pat).Toggle();
                    return new Dictionary<string, object> { { "ok", true }, { "pattern", "TogglePattern" }, { "name", bestName }, { "type", bestType }, { "cursorStolen", false } };
                }
                if (el.TryGetCurrentPattern(SelectionItemPattern.Pattern, out pat))
                {
                    ((SelectionItemPattern)pat).Select();
                    return new Dictionary<string, object> { { "ok", true }, { "pattern", "SelectionItemPattern" }, { "name", bestName }, { "type", bestType }, { "cursorStolen", false } };
                }
                if (el.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out pat))
                {
                    var ec = (ExpandCollapsePattern)pat;
                    if (ec.Current.ExpandCollapseState == ExpandCollapseState.Expanded) ec.Collapse();
                    else ec.Expand();
                    return new Dictionary<string, object> { { "ok", true }, { "pattern", "ExpandCollapsePattern" }, { "name", bestName }, { "type", bestType }, { "cursorStolen", false } };
                }
                return new Dictionary<string, object> { { "ok", false }, { "error", "Control '" + bestName + "' does not support Invoke/Toggle/Select/Expand pattern." }, { "name", bestName }, { "type", bestType } };
            }
            catch (Exception ex)
            {
                return new Dictionary<string, object> { { "ok", false }, { "error", ex.Message }, { "name", bestName } };
            }
        }

        private static Dictionary<string, object> UiaSetValue(string query, string value)
        {
            int bestScore; Rect bestRect; string bestName; string bestType;
            AutomationElement el = UiaFindElement(query, out bestScore, out bestRect, out bestName, out bestType);
            if (el == null) return new Dictionary<string, object> { { "ok", false }, { "error", "UIA input not found: " + query } };
            try
            {
                object pat;
                if (el.TryGetCurrentPattern(ValuePattern.Pattern, out pat))
                {
                    var vp = (ValuePattern)pat;
                    if (vp.Current.IsReadOnly)
                        return new Dictionary<string, object> { { "ok", false }, { "error", "Control '" + bestName + "' is read-only." } };
                    vp.SetValue(value ?? "");
                    return new Dictionary<string, object> { { "ok", true }, { "pattern", "ValuePattern" }, { "name", bestName }, { "type", bestType }, { "cursorStolen", false } };
                }
                return new Dictionary<string, object> { { "ok", false }, { "error", "Control '" + bestName + "' does not support ValuePattern." }, { "name", bestName }, { "type", bestType } };
            }
            catch (Exception ex)
            {
                return new Dictionary<string, object> { { "ok", false }, { "error", ex.Message }, { "name", bestName } };
            }
        }

        private static void TypeUnicode(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            int sz = Marshal.SizeOf(typeof(Win32.INPUT));
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch == '\r') continue;
                if (ch == '\n') { PressCombo("Enter"); Thread.Sleep(25); continue; }
                var inputs = new Win32.INPUT[2];
                inputs[0].type = Win32.INPUT_KEYBOARD;
                inputs[0].U.ki.wScan = ch;
                inputs[0].U.ki.dwFlags = Win32.KEYEVENTF_UNICODE;
                inputs[1].type = Win32.INPUT_KEYBOARD;
                inputs[1].U.ki.wScan = ch;
                inputs[1].U.ki.dwFlags = Win32.KEYEVENTF_UNICODE | Win32.KEYEVENTF_KEYUP;
                Win32.SendInput(2, inputs, sz);
                if (text.Length < 120) Thread.Sleep(7);
            }
        }

        private static bool PressCombo(string combo)
        {
            if (string.IsNullOrWhiteSpace(combo)) return false;
            string[] parts = combo.Split(new[] { '+', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var vks = new List<ushort>();
            foreach (var p in parts)
            {
                ushort vk;
                if (KeyMap.TryGetValue(p.Trim(), out vk)) vks.Add(vk);
                else if (p.Length == 1)
                {
                    char c = char.ToUpperInvariant(p[0]);
                    if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) vks.Add((ushort)c);
                }
            }
            if (vks.Count == 0) return false;
            int sz = Marshal.SizeOf(typeof(Win32.INPUT));
            var list = new List<Win32.INPUT>();
            foreach (var vk in vks) list.Add(new Win32.INPUT { type = Win32.INPUT_KEYBOARD, U = new Win32.InputUnion { ki = new Win32.KEYBDINPUT { wVk = vk } } });
            for (int i = vks.Count - 1; i >= 0; i--) list.Add(new Win32.INPUT { type = Win32.INPUT_KEYBOARD, U = new Win32.InputUnion { ki = new Win32.KEYBDINPUT { wVk = vks[i], dwFlags = Win32.KEYEVENTF_KEYUP } } });
            Win32.SendInput((uint)list.Count, list.ToArray(), sz);
            return true;
        }
    }
}
