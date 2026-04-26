using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MouseKeyCV
{
    public partial class Form1 : Form
    {
        // Win32 API Constants
        private const int WH_MOUSE_LL = 14;
        private const int WM_MBUTTONDOWN = 0x0207;
        private const int WM_MBUTTONUP = 0x0208;
        private const int WM_XBUTTONDOWN = 0x020B;
        private const int WM_XBUTTONUP = 0x020C;
        private const int XBUTTON1 = 0x0001;
        private const int XBUTTON2 = 0x0002;

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        public static extern void keybd_event(byte bVk, byte bScan, int dwFlags, int dwExtraInfo);

        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        private LowLevelMouseProc _proc;
        private IntPtr _hookID = IntPtr.Zero;

        private DateTime _lastActionTime = DateTime.MinValue;
        private const int CooldownMs = 500; // 避免連點的冷卻時間，原程式是3000ms但那會造成UI凍結

        public Form1()
        {
            InitializeComponent();
            _proc = HookCallback;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            _hookID = SetHook(_proc);
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            UnhookWindowsHookEx(_hookID);
        }

        private IntPtr SetHook(LowLevelMouseProc proc)
        {
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                return SetWindowsHookEx(WH_MOUSE_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = (int)wParam;
                if (msg == WM_MBUTTONDOWN || msg == WM_MBUTTONUP || msg == WM_XBUTTONDOWN || msg == WM_XBUTTONUP)
                {
                    MSLLHOOKSTRUCT hookStruct = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
                    
                    if (msg == WM_MBUTTONDOWN || msg == WM_XBUTTONDOWN)
                    {
                        HandleMouseAction(msg, hookStruct.mouseData);
                    }

                    // 回傳非零值以「註銷」或是說攔截掉這個訊息，防止系統執行預設動作
                    return (IntPtr)1;
                }
            }
            return CallNextHookEx(_hookID, nCode, wParam, lParam);
        }

        private void HandleMouseAction(int msg, uint mouseData)
        {
            if ((DateTime.Now - _lastActionTime).TotalMilliseconds < CooldownMs)
                return;

            byte ctrl = 0x11;
            
            if (msg == WM_XBUTTONDOWN)
            {
                int xbutton = (int)((mouseData >> 16) & 0xFFFF);
                if (xbutton == XBUTTON1)
                {
                    // Copy (Ctrl + C)
                    keybd_event(ctrl, 0, 0, 0);
                    keybd_event((byte)Keys.C, 0, 0, 0);
                    keybd_event((byte)Keys.C, 0, 0x0002, 0);
                    keybd_event(ctrl, 0, 0x0002, 0);
                    _lastActionTime = DateTime.Now;
                }
                else if (xbutton == XBUTTON2)
                {
                    // Paste (Ctrl + V)
                    keybd_event(ctrl, 0, 0, 0);
                    keybd_event((byte)Keys.V, 0, 0, 0);
                    keybd_event((byte)Keys.V, 0, 0x0002, 0);
                    keybd_event(ctrl, 0, 0x0002, 0);
                    _lastActionTime = DateTime.Now;
                }
            }
            else if (msg == WM_MBUTTONDOWN)
            {
                // Backspace
                keybd_event((byte)Keys.Back, 0, 0, 0);
                keybd_event((byte)Keys.Back, 0, 0x0002, 0);
                _lastActionTime = DateTime.Now;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int x;
            public int y;
        }
    }
}
