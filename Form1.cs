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
using static System.Net.Mime.MediaTypeNames;

namespace MouseKeyCV
{
    public partial class Form1 : Form
    {
        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")]
        public static extern void keybd_event(byte bVk, byte bScan, int dwFlags, int dwExtraInfo);
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        private object obj = new object();

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            timer1.Interval = 100;
            timer1.Enabled = true;
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            //請查詢Virtual-Key表 Keys枚舉內大於0xFF的一率不要用!
            short keyState3 = GetAsyncKeyState((int)MouseKey.VK_XBUTTON3);
            bool isXButton3Down = (keyState3 & 0x8000) != 0;
            short keyState4 = GetAsyncKeyState((int)MouseKey.VK_XBUTTON4);
            bool isXButton4Down = (keyState4 & 0x8000) != 0;
            short keyState5 = GetAsyncKeyState((int)MouseKey.VK_MBUTTON5);
            bool isXButton5Down = (keyState5 & 0x8000) != 0;
            byte ctrl = Convert.ToByte("0X11", 16);
            lock (obj)
            {
                if (isXButton3Down)
                {
                    keybd_event(ctrl, 0, 0, 0);
                    keybd_event((byte)Keys.C, 0, 0, 0);
                    keybd_event((byte)Keys.C, 0, 0x0002, 0);
                    keybd_event(ctrl, 0, 0x0002, 0);
                    Thread.Sleep(3000);
                }
                else if (isXButton4Down)
                {
                    keybd_event(ctrl, 0, 0, 0);
                    keybd_event((byte)Keys.V, 0, 0, 0);
                    keybd_event((byte)Keys.V, 0, 0x0002, 0);
                    keybd_event(ctrl, 0, 0x0002, 0);
                    Thread.Sleep(3000);
                }
                else if (isXButton5Down)
                {
                    keybd_event((byte)Keys.Back, 0, 0, 0);
                    keybd_event((byte)Keys.Back, 0, 0x0002, 0);
                    Thread.Sleep(3000);
                }
            }
        }

        public enum MouseKey : int
        {
            VK_LBUTTON1 = 0x01,//左鍵
            VK_XBUTTON2 = 0x02,//右鍵
            VK_XBUTTON3 = 0x05,//XButton1
            VK_XBUTTON4 = 0x06,//XButton2
            VK_MBUTTON5 = 0x04,//中鍵
        }
    }
}
