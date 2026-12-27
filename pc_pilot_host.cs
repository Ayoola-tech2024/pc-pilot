using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Forms;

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

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        public delegate void WaveProc(IntPtr hWave, uint uMsg, IntPtr dwInstance, IntPtr dwParam1, IntPtr dwParam2);
        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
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
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
        [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto)] public static extern IntPtr GetModuleHandle(string lpModuleName);

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X; public int Y; }
        [StructLayout(LayoutKind.Sequential)] public struct INPUT { public uint type; public InputUnion U; }
        [StructLayout(LayoutKind.Explicit)] public struct InputUnion { [FieldOffset(0)] public KEYBDINPUT ki; [FieldOffset(0)] public MOUSEINPUT mi; }
        [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public UIntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public UIntPtr dwExtraInfo; }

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
        private string _state = "Connecting", _text = "Starting PC Pilot...";
        private Color _dotColor = Color.FromArgb(56, 189, 248);
        private float _level = 0f;

        public HudPill()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new System.Drawing.Size(370, 50);
            BackColor = Color.FromArgb(15, 23, 42);
            DoubleBuffered = true;
            Opacity = 0.94;
            int sx = Win32.GetSystemMetrics(Win32.SM_CXSCREEN);
            Location = new System.Drawing.Point(sx - Width - 22, 18);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int ex = Win32.GetWindowLong(Handle, Win32.GWL_EXSTYLE);
            Win32.SetWindowLong(Handle, Win32.GWL_EXSTYLE, ex | Win32.WS_EX_LAYERED | Win32.WS_EX_TRANSPARENT | Win32.WS_EX_TOPMOST | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE);
            try { Win32.SetWindowDisplayAffinity(Handle, Win32.WDA_EXCLUDEFROMCAPTURE); } catch { }
            using (var gp = new GraphicsPath())
            {
                int r = Height;
                gp.AddArc(0, 0, r, r, 90, 180);
                gp.AddArc(Width - r, 0, r, r, 270, 180);
                gp.CloseFigure();
                Region = new Region(gp);
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        public void SetLevel(float lvl)
        {
            if (InvokeRequired) { try { BeginInvoke((Action)(() => SetLevel(lvl))); } catch { } return; }
            if (Math.Abs(lvl - _level) > 0.05f) { _level = lvl; Invalidate(); }
        }

        public void SetStatus(string state, string text)
        {
            if (InvokeRequired) { try { BeginInvoke((Action)(() => SetStatus(state, text))); } catch { } return; }
            _state = state ?? _state;
            if (text != null) _text = text;
            string s = _state.ToLowerInvariant();
            if (s.Contains("listen")) _dotColor = Color.FromArgb(34, 211, 238);
            else if (s.Contains("speak")) _dotColor = Color.FromArgb(168, 85, 247);
            else if (s.Contains("act") || s.Contains("think") || s.Contains("plan")) _dotColor = Color.FromArgb(251, 191, 36);
            else if (s.Contains("mute") || s.Contains("pause") || s.Contains("err")) _dotColor = Color.FromArgb(248, 113, 113);
            else _dotColor = Color.FromArgb(56, 189, 248);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(15, 23, 42));
            using (var pen = new Pen(Color.FromArgb(75, 148, 163, 184), 1.5f))
            using (var gp = new GraphicsPath())
            {
                int r = Height - 2;
                gp.AddArc(1, 1, r, r, 90, 180);
                gp.AddArc(Width - r - 1, 1, r, r, 270, 180);
                gp.CloseFigure();
                g.DrawPath(pen, gp);
            }
            float pulse = 1f + Math.Min(0.45f, _level * 0.6f);
            float gs = 26f * pulse;
            using (var glow = new SolidBrush(Color.FromArgb(70, _dotColor)))
                g.FillEllipse(glow, 24 - gs / 2f, 25 - gs / 2f, gs, gs);
            using (var dot = new SolidBrush(_dotColor))
                g.FillEllipse(dot, 17, 18, 14, 14);
            using (var fState = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (var fText = new Font("Segoe UI", 8.5f, FontStyle.Regular))
            using (var bState = new SolidBrush(Color.FromArgb(226, 232, 240)))
            using (var bText = new SolidBrush(Color.FromArgb(148, 163, 184)))
            {
                g.DrawString("PC Pilot v1.1  •  " + _state, fState, bState, 44, 7);
                string disp = _text.Length > 45 ? _text.Substring(0, 42) + "..." : _text;
                g.DrawString(disp, fText, bText, 44, 25);
            }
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
            Size = new System.Drawing.Size(80, 80);
            Location = new System.Drawing.Point(cx - 40, cy - 40);
            BackColor = Color.Black;
            TransparencyKey = Color.Black;
            DoubleBuffered = true;
            _timer = new System.Windows.Forms.Timer { Interval = 22 };
            _timer.Tick += (s, e) => {
                _alpha -= 24;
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
            float rad = 9f + prog * 27f;
            using (var pen = new Pen(Color.FromArgb(Math.Max(0, _alpha), _color), 3f))
                e.Graphics.DrawEllipse(pen, 40 - rad, 40 - rad, rad * 2, rad * 2);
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
                _alpha -= 18;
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
            Win32.SetProcessDPIAware();
            IndexStartMenuApps();
            System.Windows.Forms.Application.EnableVisualStyles();
            _hud = new HudPill();
            _hud.Show();

            _hookProc = HookCallback;
            _hook = Win32.SetWindowsHookEx(Win32.WH_KEYBOARD_LL, _hookProc, Win32.GetModuleHandle(null), 0);

            bool micOk = _mic.Start();
            bool spkOk = _spk.Start();

            Out.Emit(new Dictionary<string, object> {
                { "type", "ready" },
                { "mic", micOk }, { "spk", spkOk },
                { "width", Win32.GetSystemMetrics(Win32.SM_CXSCREEN) },
                { "height", Win32.GetSystemMetrics(Win32.SM_CYSCREEN) },
                { "indexedApps", _startApps.Count }
            });

            new Thread(StdinLoop) { IsBackground = true }.Start();
            System.Windows.Forms.Application.Run(_hud);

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
                    case "level": _hud.SetLevel((float)GetDbl(cmd, "value", 0)); return;
                    case "mute": _mic.Muted = GetStr(cmd, "muted").Equals("true", StringComparison.OrdinalIgnoreCase); return;
                    case "quit": _hud.BeginInvoke((Action)(() => _hud.Close())); return;
                    case "capture": Reply(id, CaptureRegion(0, 0, 0, 0, GetInt(cmd, "maxWidth", 1280), GetInt(cmd, "quality", 78))); return;
                    case "capture_if_changed": Reply(id, CaptureIfChanged(GetInt(cmd, "maxWidth", 1024), GetInt(cmd, "quality", 62), GetInt(cmd, "threshold", 7))); return;
                    case "crop_capture": Reply(id, CaptureRegion(GetInt(cmd, "x"), GetInt(cmd, "y"), GetInt(cmd, "w"), GetInt(cmd, "h"), GetInt(cmd, "maxWidth", 960), GetInt(cmd, "quality", 86))); return;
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
                    case "save_screenshot": Reply(id, SaveScreenshot()); return;
                    case "system_info": Reply(id, GetSystemInfo()); return;
                    case "uia_find": Reply(id, UiaFind(GetStr(cmd, "query"))); return;
                    case "uia_list": Reply(id, UiaList(GetInt(cmd, "limit", 45))); return;
                    case "highlight":
                        ShowHighlight(GetInt(cmd, "x"), GetInt(cmd, "y"), GetInt(cmd, "w"), GetInt(cmd, "h"), Color.FromArgb(34, 211, 238));
                        Reply(id, new Dictionary<string, object> { { "ok", true } });
                        return;
                    case "move":
                    {
                        var pt = ToScreen(GetDbl(cmd, "x"), GetDbl(cmd, "y"), GetStr(cmd, "coordSpace", "norm1000"));
                        SmoothMove(pt.X, pt.Y, 220);
                        Reply(id, new Dictionary<string, object> { { "ok", true }, { "x", pt.X }, { "y", pt.Y } });
                        return;
                    }
                    case "click":
                    {
                        var pt = ToScreen(GetDbl(cmd, "x"), GetDbl(cmd, "y"), GetStr(cmd, "coordSpace", "norm1000"));
                        string btn = GetStr(cmd, "button", "left").ToLowerInvariant();
                        int clicks = Math.Max(1, Math.Min(3, GetInt(cmd, "clicks", 1)));
                        SmoothMove(pt.X, pt.Y, 220);
                        ShowRipple(pt.X, pt.Y, btn == "right" ? Color.FromArgb(244, 114, 182) : Color.FromArgb(34, 211, 238));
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
                        var p1 = ToScreen(GetDbl(cmd, "x1"), GetDbl(cmd, "y1"), GetStr(cmd, "coordSpace", "norm1000"));
                        var p2 = ToScreen(GetDbl(cmd, "x2"), GetDbl(cmd, "y2"), GetStr(cmd, "coordSpace", "norm1000"));
                        SmoothMove(p1.X, p1.Y, 180);
                        Win32.mouse_event(Win32.MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
                        Thread.Sleep(60);
                        SmoothMove(p2.X, p2.Y, 320);
                        Thread.Sleep(40);
                        Win32.mouse_event(Win32.MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
                        Reply(id, new Dictionary<string, object> { { "ok", true } });
                        return;
                    }
                    case "scroll":
                    {
                        var pt = ToScreen(GetDbl(cmd, "x", 500), GetDbl(cmd, "y", 500), GetStr(cmd, "coordSpace", "norm1000"));
                        SmoothMove(pt.X, pt.Y, 120);
                        int amount = GetInt(cmd, "amount", 5);
                        string dir = GetStr(cmd, "direction", "down").ToLowerInvariant();
                        Win32.mouse_event(Win32.MOUSEEVENTF_WHEEL, 0, 0, (dir == "up" ? 1 : -1) * amount * 120, UIntPtr.Zero);
                        Reply(id, new Dictionary<string, object> { { "ok", true } });
                        return;
                    }
                    case "type_text":
                    {
                        string text = GetStr(cmd, "text");
                        bool pressEnter = GetStr(cmd, "pressEnter").Equals("true", StringComparison.OrdinalIgnoreCase);
                        TypeUnicode(text);
                        if (pressEnter) { Thread.Sleep(40); PressCombo("Enter"); }
                        Reply(id, new Dictionary<string, object> { { "ok", true }, { "length", text.Length } });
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

        private static System.Drawing.Point ToScreen(double x, double y, string space)
        {
            int sw = Win32.GetSystemMetrics(Win32.SM_CXSCREEN), sh = Win32.GetSystemMetrics(Win32.SM_CYSCREEN);
            int px = space == "pixel" ? (int)Math.Round(x) : (int)Math.Round(x / 1000.0 * sw);
            int py = space == "pixel" ? (int)Math.Round(y) : (int)Math.Round(y / 1000.0 * sh);
            return new System.Drawing.Point(Math.Max(0, Math.Min(sw - 1, px)), Math.Max(0, Math.Min(sh - 1, py)));
        }

        private static void SmoothMove(int tx, int ty, int durationMs)
        {
            Win32.POINT cur; Win32.GetCursorPos(out cur);
            int steps = Math.Max(8, durationMs / 16);
            for (int i = 1; i <= steps; i++)
            {
                double t = (double)i / steps, ease = 1 - Math.Pow(1 - t, 3);
                Win32.SetCursorPos((int)Math.Round(cur.X + (tx - cur.X) * ease), (int)Math.Round(cur.Y + (ty - cur.Y) * ease));
                Thread.Sleep(11);
            }
            Win32.SetCursorPos(tx, ty);
        }

        private static void ShowRipple(int x, int y, Color color)
        {
            try { _hud.BeginInvoke((Action)(() => { new RippleForm(x, y, color).Show(); })); } catch { }
        }

        private static void ShowHighlight(int x, int y, int w, int h, Color color)
        {
            try { _hud.BeginInvoke((Action)(() => { new HighlightBox(x, y, w, h, color).Show(); })); } catch { }
        }

        private static Dictionary<string, object> CaptureRegion(int rx, int ry, int rw, int rh, int maxWidth, int quality)
        {
            int sw = Win32.GetSystemMetrics(Win32.SM_CXSCREEN), sh = Win32.GetSystemMetrics(Win32.SM_CYSCREEN);
            if (rw <= 0 || rh <= 0) { rx = 0; ry = 0; rw = sw; rh = sh; }
            rx = Math.Max(0, Math.Min(sw - 10, rx));
            ry = Math.Max(0, Math.Min(sh - 10, ry));
            rw = Math.Max(10, Math.Min(sw - rx, rw));
            rh = Math.Max(10, Math.Min(sh - ry, rh));
            double scale = rw > maxWidth ? (double)maxWidth / rw : 1.0;
            int tw = (int)Math.Round(rw * scale), th = (int)Math.Round(rh * scale);

            using (var full = new Bitmap(rw, rh, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(full)) g.CopyFromScreen(rx, ry, 0, 0, new System.Drawing.Size(rw, rh), CopyPixelOperation.SourceCopy);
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
                        var info = GetActiveWindowInfo();
                        return new Dictionary<string, object> {
                            { "ok", true }, { "data", Convert.ToBase64String(ms.ToArray()) },
                            { "width", tw }, { "height", th },
                            { "regionX", rx }, { "regionY", ry }, { "regionW", rw }, { "regionH", rh },
                            { "screenWidth", sw }, { "screenHeight", sh },
                            { "activeWindow", info["title"] }, { "activeProcess", info["process"] }
                        };
                    }
                }
                finally { if (target != full) target.Dispose(); }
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

        private static Dictionary<string, object> CaptureIfChanged(int maxWidth, int quality, int threshold)
        {
            int sw = Win32.GetSystemMetrics(Win32.SM_CXSCREEN), sh = Win32.GetSystemMetrics(Win32.SM_CYSCREEN);
            using (var full = new Bitmap(sw, sh, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(full))
                    g.CopyFromScreen(0, 0, 0, 0, new System.Drawing.Size(sw, sh), CopyPixelOperation.SourceCopy);

                // Compute 32x18 luminance fingerprint to detect real screen changes cheaply
                const int tw = 32, th = 18;
                byte[] thumb = new byte[tw * th];
                using (var small = new Bitmap(tw, th, PixelFormat.Format24bppRgb))
                {
                    using (var gs = Graphics.FromImage(small))
                    {
                        gs.InterpolationMode = InterpolationMode.Bilinear;
                        gs.DrawImage(full, 0, 0, tw, th);
                    }
                    int idx = 0;
                    for (int y = 0; y < th; y++)
                        for (int x = 0; x < tw; x++)
                        {
                            Color c = small.GetPixel(x, y);
                            thumb[idx++] = (byte)((c.R * 3 + c.G * 6 + c.B) / 10);
                        }
                }

                double avgDiff = 999.0;
                if (_lastThumbHash != null && _lastThumbHash.Length == thumb.Length)
                {
                    long sum = 0;
                    for (int i = 0; i < thumb.Length; i++) sum += Math.Abs(thumb[i] - _lastThumbHash[i]);
                    avgDiff = (double)sum / thumb.Length;
                }
                if (avgDiff < threshold)
                    return new Dictionary<string, object> { { "ok", true }, { "changed", false }, { "diff", Math.Round(avgDiff, 1) } };

                _lastThumbHash = thumb;
                double scale = sw > maxWidth ? (double)maxWidth / sw : 1.0;
                int rw = (int)Math.Round(sw * scale), rh = (int)Math.Round(sh * scale);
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
            if (action == "close") Win32.PostMessage(h, Win32.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            else if (action == "minimize") Win32.ShowWindow(h, Win32.SW_MINIMIZE);
            else if (action == "maximize") Win32.ShowWindow(h, Win32.SW_MAXIMIZE);
            Thread.Sleep(250);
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

        private static Dictionary<string, object> PasteText(string text, bool pressEnter)
        {
            var r = SetClipboardText(text);
            if (!Convert.ToBoolean(r["ok"])) return r;
            Thread.Sleep(50);
            PressCombo("Ctrl+V");
            if (pressEnter) { Thread.Sleep(50); PressCombo("Enter"); }
            return new Dictionary<string, object> { { "ok", true }, { "length", (text ?? "").Length }, { "method", "clipboard_paste" } };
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

        private static Dictionary<string, object> SaveScreenshot()
        {
            string picDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "PC Pilot");
            Directory.CreateDirectory(picDir);
            string file = Path.Combine(picDir, "capture-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png");
            int sw = Win32.GetSystemMetrics(Win32.SM_CXSCREEN), sh = Win32.GetSystemMetrics(Win32.SM_CYSCREEN);
            using (var bmp = new Bitmap(sw, sh, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(0, 0, 0, 0, new System.Drawing.Size(sw, sh), CopyPixelOperation.SourceCopy);
                bmp.Save(file, ImageFormat.Png);
            }
            return new Dictionary<string, object> { { "ok", true }, { "path", file } };
        }

        private static Dictionary<string, object> GetSystemInfo()
        {
            var ps = SystemInformation.PowerStatus;
            int batt = (int)Math.Round(ps.BatteryLifePercent * 100);
            bool charging = ps.PowerLineStatus == PowerLineStatus.Online;
            return new Dictionary<string, object> {
                { "ok", true },
                { "localTime", DateTime.Now.ToString("dddd, MMM d yyyy h:mm tt") },
                { "batteryPercent", batt >= 0 && batt <= 100 ? (object)batt : "N/A" },
                { "charging", charging },
                { "screen", Win32.GetSystemMetrics(Win32.SM_CXSCREEN) + "x" + Win32.GetSystemMetrics(Win32.SM_CYSCREEN) }
            };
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

            // Poll briefly for the new window to come to front
            Dictionary<string, object> win = GetActiveWindowInfo();
            for (int i = 0; i < 6; i++)
            {
                Thread.Sleep(220);
                win = GetActiveWindowInfo();
                if (!string.IsNullOrEmpty(win["title"].ToString()) && win["process"].ToString().ToLowerInvariant() != "pc_pilot_host")
                    break;
            }
            return new Dictionary<string, object> {
                { "ok", true }, { "launched", target },
                { "activeWindow", win["title"] }, { "activeProcess", win["process"] }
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

        private static Dictionary<string, object> UiaList(int limit)
        {
            var items = new List<Dictionary<string, object>>();
            try
            {
                IntPtr h = Win32.GetForegroundWindow();
                var root = AutomationElement.FromHandle(h);
                if (root == null) return new Dictionary<string, object> { { "ok", false }, { "error", "No UIA root" } };
                int sw = Win32.GetSystemMetrics(Win32.SM_CXSCREEN), sh = Win32.GetSystemMetrics(Win32.SM_CYSCREEN);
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
                            if (!r.IsEmpty && r.Width >= 8 && r.Height >= 8 && r.Right > 0 && r.Bottom > 0 && r.Left < sw && r.Top < sh)
                            {
                                items.Add(new Dictionary<string, object> {
                                    { "name", cur.Name.Length > 60 ? cur.Name.Substring(0, 60) : cur.Name },
                                    { "type", cur.ControlType.ProgrammaticName.Replace("ControlType.", "") },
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

        private static Dictionary<string, object> UiaFind(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return new Dictionary<string, object> { { "ok", false }, { "found", false } };
            string qLow = query.Trim().ToLowerInvariant();
            try
            {
                int sw = Win32.GetSystemMetrics(Win32.SM_CXSCREEN), sh = Win32.GetSystemMetrics(Win32.SM_CYSCREEN);
                var root = AutomationElement.FromHandle(Win32.GetForegroundWindow());
                if (root == null) return new Dictionary<string, object> { { "ok", true }, { "found", false } };

                AutomationElement best = null;
                int bestScore = 0;
                Rect bestRect = Rect.Empty;
                string bestName = "", bestType = "";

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
                                if (!r.IsEmpty && r.Width >= 8 && r.Height >= 8 && r.Right > 0 && r.Bottom > 0 && r.Left < sw && r.Top < sh)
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
                if (best != null && bestScore >= 70)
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
            }
            catch { }
            return new Dictionary<string, object> { { "ok", true }, { "found", false } };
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
