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
    public enum Lamp : int
    {
        GrayLamp = 0,
        GreenLamp = 1,
        RedLamp = 2,
        YellowLamp = 3
    }

    [ToolboxItem(true)]
    public class LampM : PictureBox, IModbusCoilAcquire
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

        private static Timer timer;
        static LampM()
        {
            if (!EnvironmentCheck.IsDesignMode)
            {
                timer = new() { Interval = 500 };
                timer.Start();
            }
        }

        public LampM()
        {
            SizeMode = PictureBoxSizeMode.StretchImage;
            Size = new Size(30, 30);
            Image = GrayLamp;
            BackColor = Color.Transparent;
            UpdateImage();
            AddInit();
        }

        internal DateTime InitTime;

        private void InitByTime(object sender, EventArgs args)
        {
            if (DateTime.Now.Subtract(InitTime).TotalMilliseconds >= 2200)
            {
                Init_Delay(null, null);
            }
        }

        private void AddInit()
        {
            // 依赖事件触发初始化，定时器作为保底，RemoveInit放在初始化方法体中
            //
            // 本控件Visible == false
            // 不在容器中时
            // 1. 先触发一次VisibleChanged，能拿到其它属性，拿不到Parent，Visible为false；
            // 2. 再触发一次ParentChanged，能拿到Parent(未初始化)和其它属性，Visible为false，Parent的Visible为false；
            // 3. 延迟初始化可以拿到全部属性。
            // 在容器中时，预设容器 Visible = true
            // 1. 先触发一次ParentChanged，能拿到Parent(未初始化)，拿不到Parent`s Parent，拿不到其它属性(为初始值)，Visible为true，Parent的Visible为true；
            // 2. 再触发一次VisibleChanged，能拿到Parent和其它属性，拿不到Parent`s Parent，Visible为false，Parent的Visible为true；
            // 3. 延迟初始化可以拿到全部属性。
            //
            // 本控件Visible == true
            // 不在容器中时
            // 1. 先触发一次ParentChanged，能拿到Parent(未初始化)和其它属性，Visible为false，Parent的Visible为false；
            // 2. 再触发一次VisibleChanged，能拿到Parent(未初始化)和其它属性，Visible为false，Parent的Visible为false；
            // 3. 再触发一次VisibleChanged，能拿到全部属性，Visible全为true；
            // 4. 再触发一次Invalidated，能拿到全部属性，Visible全为true；
            // 5. 再触发一次Invalidated，能拿到全部属性，Visible全为true；
            // 6. 最后触发Paint，能拿到全部属性。
            // 在容器中时，预设容器 Visible = true
            // 1. 先触发一次ParentChanged，能拿到Parent(未初始化)，拿不到Parent`s Parent，拿不到其它属性(为初始值)，Visible为true，Parent的Visible为true；
            // 2. 再触发一次VisibleChanged，能拿到全部属性，Visible全为true；
            // 3. 再触发一次Invalidated，能拿到全部属性，Visible全为true；
            // 4. 再触发一次Invalidated，能拿到全部属性，Visible全为true；
            // 5. 最后触发Paint，能拿到全部属性。

            // 容器Visible = true时，VisibleChanged 在所有情况下都能拿到其它属性，但是Visible属性未必为真值(先期值跟随容器)，Parent、Parent`s Parent 未必能拿到；
            // 容器Visible = false时，不会触发VisibleChanged，只会触发一次ParentChanged，能拿到Parent(未初始化)，拿不到Parent`s Parent，拿不到其它属性(为初始值)，Visible为true，Parent的Visible为true。

            this.ParentChanged += Init_Delay;
            this.VisibleChanged += Init_Delay;
            this.Invalidated += Init_Delay;
            this.Paint += Init_Delay;

            InitTime = DateTime.Now;
            UniversalToolsM.UniversalTimer.Tick += InitByTime;
        }

        private void RemoveInit()
        {
            this.ParentChanged -= Init_Delay;
            this.VisibleChanged -= Init_Delay;
            this.Invalidated -= Init_Delay;
            this.Paint -= Init_Delay;

            UniversalToolsM.UniversalTimer.Tick -= InitByTime;
        }

        /// <summary>
        /// 延时初始化
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Init_Delay(object sender, EventArgs e)
        {
            //确保容器已加载，再调整宽度
            if (Parent is null || string.IsNullOrEmpty(Parent.Text))
            {
                return;
            }

            RemoveInit();

            this.Width = this.Height;
        }

        [Description("指示灯当前状态"), Browsable(true), Category("自定义数据显示")]
        public bool IsLampON
        {
            get => _isLampON;
            set
            {
                if (_isLampON == value)
                    return;
                _isLampON = value;
                FlushStatus();
            }
        }
        private bool _isLampON;


        /// <summary>
        /// 状态0默认显示
        /// </summary>
        [Description("状态0显示颜色"), Browsable(true), Category("自定义数据显示")]
        public Lamp Status0_Lamp { get => _status0_Lamp; set { _status0_Lamp = value; UpdateImage(); } }
        private Lamp _status0_Lamp = Lamp.GrayLamp;

        /// <summary>
        /// 状态1默认显示
        /// </summary>
        [Description("状态1显示颜色"), Browsable(true), Category("自定义数据显示")]
        public Lamp Status1_Lamp { get => _status1_Lamp; set { _status1_Lamp = value; UpdateImage(); } }
        private Lamp _status1_Lamp { get; set; } = Lamp.GreenLamp;

        /// <summary>
        /// 状态0图片
        /// </summary>
        [Description("状态0显示图片，会覆盖显示颜色"), Browsable(true), Category("自定义数据显示")]
        public Image Status0_Image { get => _status0_Image; set { _status0_Image = value; UpdateImage(); } }
        private Image _status0_Image;

        /// <summary>
        /// 状态1图片
        /// </summary>
        [Description("状态1显示图片，会覆盖显示颜色"), Browsable(true), Category("自定义数据显示")]
        public Image Status1_Image { get => _status1_Image; set { _status1_Image = value; UpdateImage(); } }
        private Image _status1_Image;

        private Image image0;
        private Image image1;

        /// <summary>
        /// 指示灯闪烁标志
        /// </summary>
        [Description("闪烁状态"), Browsable(true), Category("自定义显示控制")]
        public bool Blink
        {
            get => _Blink;
            set
            {
                if (_Blink == value)
                    return;
                _Blink = value;

                if (!EnvironmentCheck.IsDesignMode)
                {
                    if (_Blink)
                    {
                        timer.Tick += BlinkAct;
                    }
                    else
                    {
                        timer.Tick -= BlinkAct;
                        FlushStatus();
                    }
                }
            }
        }
        private bool _Blink = false;

        private void UpdateImage()
        {
            if (Status0_Image != null || Status1_Image != null)
            {
                image0 = Status0_Image;
                image1 = Status1_Image;
                //image0 = Status0_Image is null ? null : Status0_Image.ToBitmap();
                //image1 = Status1_Image is null ? null : Status1_Image.ToBitmap();
            }
            else
            {
                image0 = LampImage[Status0_Lamp];
                image1 = LampImage[Status1_Lamp];
            }

            FlushStatus();
        }

        private void FlushStatus()
        {
            Image = _isLampON ? image1 : image0;
        }

        private void BlinkAct(object sender, EventArgs e)
        {
            if (_isLampON)
            {
                Image = (Image == image1) ? image0 : image1;
            }
        }

        [Description("Modbus寄存器类型"), Browsable(true), Category("自定义Modbus参数")]
        public ModbusRegisterType RegisterType
        {
            get => _RegisterType;
            set
            {
                _RegisterType = value;
                if (EnvironmentCheck.IsDesignMode)
                {
                    if (value == ModbusRegisterType._0x || value == ModbusRegisterType._1x)
                    {
                        BitIndex = null;
                    }
                    else
                    {
                        if (BitIndex == null)
                            BitIndex = BitIndexEnum.Bit0;
                    }
                }
            }
        }
        private ModbusRegisterType _RegisterType = ModbusRegisterType._0x;

        [Description("Modbus地址"), Browsable(true), Category("自定义Modbus参数")]
        public ushort ModbusAddress { get; set; }

        [Description("Modbus数据类型"), Browsable(false), Category("自定义Modbus参数")]
        public ModbusDataType DataType { get => _DataType; set { } }
        private ModbusDataType _DataType = ModbusDataType.Bool;

        [Description("Modbus字类型bit下标，线圈类型时此参数无效"), Browsable(true), Category("自定义Modbus参数")]
        public BitIndexEnum? BitIndex
        {
            get => _BitIndex;
            set
            {
                if (EnvironmentCheck.IsDesignMode)
                {
                    if (RegisterType == ModbusRegisterType._0x || RegisterType == ModbusRegisterType._1x)
                    {
                        _BitIndex = null;
                    }
                    else
                    {
                        if (value != null)
                            _BitIndex = value;
                    }
                }
                else
                {
                    _BitIndex = value;
                }
            }
        }
        private BitIndexEnum? _BitIndex = null;
    }
}
