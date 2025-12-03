
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ModbusControl.Properties;
using CustomControl;

namespace ModbusControl
{
    [ToolboxItem(true)]
    public class Lamp_normal : PictureBox
    {
        public static Image GrayLamp = Resources.GrayLamp;
        public static Image GreenLamp = Resources.GreenLamp;
        public static Image RedLamp = Resources.RedLamp;
        public static Image YellowLamp = Resources.YellowLamp;
        public static readonly Dictionary<Lamp, Image> LampImage = new Dictionary<Lamp, Image>(4)
        {
            { Lamp.GrayLamp, GrayLamp },
            { Lamp.GreenLamp, GreenLamp },
            { Lamp.RedLamp, RedLamp },
            { Lamp.YellowLamp, YellowLamp }
        };

        private static Timer timer = new Timer();
        static Lamp_normal()
        {
            timer.Interval = 500;
            timer.Start();
        }

        public Lamp_normal()
        {
            SizeMode = PictureBoxSizeMode.StretchImage;
            Size = new Size(30, 30);
            Image = GrayLamp;
            BackColor = Color.Transparent;
        }

        public bool IsLampON
        {
            get => _IsLampON;
            set
            {
                if (_IsLampON == value)
                    return;
                _IsLampON = value;
                if (_IsLampON)
                {
                    Image = LampImage[Status1_Image];
                }
                else
                {
                    Image = LampImage[Status0_Image];
                }
            }
        }
        private bool _IsLampON;


        /// <summary>
        /// 状态0
        /// </summary>
        public Lamp Status0_Image { get; set; } = Lamp.GrayLamp;

        /// <summary>
        /// 状态1
        /// </summary>
        public Lamp Status1_Image { get; set; } = Lamp.GreenLamp;

        /// <summary>
        /// 指示灯闪烁标志
        /// </summary>
        public bool Blink
        {
            get => _Blink;
            set
            {
                if (_Blink == value)
                    return;
                _Blink = value;
                if (_Blink)
                {
                    timer.Tick += BlinkAct;
                }
                else
                {
                    timer.Tick -= BlinkAct;
                    Image = IsLampON ?
                        LampImage[Status1_Image] : LampImage[Status0_Image];
                }
            }
        }
        private bool _Blink = false;

        private void BlinkAct(object sender, EventArgs e)
        {
            if (IsLampON)
            {
                Image = Image == LampImage[Status1_Image] ?
                    LampImage[Status0_Image] : LampImage[Status1_Image];
            }
        }

    }
}
