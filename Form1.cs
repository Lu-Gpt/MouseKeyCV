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
    /// <summary>
    /// 主視窗類別：實作全域滑鼠勾子以攔截並重定向滑鼠按鍵功能。
    /// 執行邏輯：
    /// 1. 在表單載入時呼叫 SetHook 安裝低階滑鼠勾子 (WH_MOUSE_LL)。
    /// 2. 透過 HookCallback 監控系統所有滑鼠事件。
    /// 3. 當偵測到中鍵或側鍵 (XButton1/2) 時，執行自定義動作（複製、貼上、倒退）並回傳 1 以攔截訊息，防止系統執行預設動作。
    /// 4. 表單關閉時呼叫 UnhookWindowsHookEx 釋放資源。
    /// </summary>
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
        private const int CooldownMs = 500; // 避免連點的冷卻時間

        /// <summary>
        /// 初始化 Form1 類別的新執行個體。
        /// </summary>
        public Form1()
        {
            InitializeComponent();
            _proc = HookCallback;
        }

        /// <summary>
        /// 當表單載入時執行。
        /// </summary>
        private void Form1_Load(object sender, EventArgs e)
        {
            // 預設不自動啟動，由使用者勾選
        }

        /// <summary>
        /// 當勾選狀態改變時，啟動或關閉滑鼠勾子。
        /// </summary>
        private void chkEnable_CheckedChanged(object sender, EventArgs e)
        {
            if (chkEnable.Checked)
            {
                if (_hookID == IntPtr.Zero)
                {
                    _hookID = SetHook(_proc);
                }
            }
            else
            {
                if (_hookID != IntPtr.Zero)
                {
                    UnhookWindowsHookEx(_hookID);
                    _hookID = IntPtr.Zero;
                }
            }
        }

        /// <summary>
        /// 當表單關閉時執行，確保卸載勾子。
        /// </summary>
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_hookID != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookID);
            }
        }

        /// <summary>
        /// 安裝低階滑鼠勾子。
        /// </summary>
        /// <param name="proc">勾子回呼函式委派。</param>
        /// <returns>勾子的識別碼控制項。</returns>
        private IntPtr SetHook(LowLevelMouseProc proc)
        {
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                return SetWindowsHookEx(WH_MOUSE_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        /// <summary>
        /// 滑鼠勾子的回呼函式，負責過濾與攔截特定滑鼠訊息。
        /// </summary>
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

                    // 回傳 1 表示已處理該訊息，系統將不再傳遞此訊息給其他程式或執行預設動作
                    return (IntPtr)1;
                }
            }
            return CallNextHookEx(_hookID, nCode, wParam, lParam);
        }

        /// <summary>
        /// 處理自定義的滑鼠動作邏輯（複製、貼上、倒退），並觸發 UI 回饋。
        /// </summary>
        /// <param name="msg">滑鼠訊息代碼。</param>
        /// <param name="mouseData">包含 XButton 資訊的資料。</param>
        private void HandleMouseAction(int msg, uint mouseData)
        {
            if ((DateTime.Now - _lastActionTime).TotalMilliseconds < CooldownMs)
                return;

            byte ctrlKey = 0x11;
            
            if (msg == WM_XBUTTONDOWN)
            {
                int xbutton = (int)((mouseData >> 16) & 0xFFFF);
                if (xbutton == XBUTTON1)
                {
                    // Copy (Ctrl + C)
                    keybd_event(ctrlKey, 0, 0, 0);
                    keybd_event((byte)Keys.C, 0, 0, 0);
                    keybd_event((byte)Keys.C, 0, 0x0002, 0);
                    keybd_event(ctrlKey, 0, 0x0002, 0);
                    _lastActionTime = DateTime.Now;
                    ShowFeedback(pictureBox1, pictureBox3); // Ctrl + C 發亮
                }
                else if (xbutton == XBUTTON2)
                {
                    // Paste (Ctrl + V)
                    keybd_event(ctrlKey, 0, 0, 0);
                    keybd_event((byte)Keys.V, 0, 0, 0);
                    keybd_event((byte)Keys.V, 0, 0x0002, 0);
                    keybd_event(ctrlKey, 0, 0x0002, 0);
                    _lastActionTime = DateTime.Now;
                    ShowFeedback(pictureBox1, pictureBox4); // Ctrl + V 發亮
                }
            }
            else if (msg == WM_MBUTTONDOWN)
            {
                // Backspace
                keybd_event((byte)Keys.Back, 0, 0, 0);
                keybd_event((byte)Keys.Back, 0, 0x0002, 0);
                _lastActionTime = DateTime.Now;
                ShowFeedback(pictureBox2); // Backspace 發亮
            }
        }

        /// <summary>
        /// 讓指定的 PictureBox 產生暫時發亮的視覺回饋。
        /// </summary>
        /// <param name="pbs">要發亮的 PictureBox 陣列。</param>
        private async void ShowFeedback(params PictureBox[] pbs)
        {
            try
            {
                // 由於 Hook 可能在不同的執行緒環境，確保 UI 更新在主執行緒
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() => ShowFeedback(pbs)));
                    return;
                }

                Color glowColor = Color.FromArgb(60, 60, 60); // 深灰色發光感，在黑色背景下很明顯
                
                foreach (var pb in pbs)
                {
                    pb.BackColor = glowColor;
                }

                await Task.Delay(200); // 發亮持續 200 毫秒

                foreach (var pb in pbs)
                {
                    pb.BackColor = Color.Transparent;
                }
            }
            catch { /* 忽略可能的 UI 處置異常 */ }
        }

        /// <summary>
        /// 低階滑鼠勾子資訊結構。
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        /// <summary>
        /// 座標點結構。
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int x;
            public int y;
        }
    }
}
