using CustomControl;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO.Ports;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;

namespace ModbusControl
{
    [ToolboxItem(true)]
    public partial class ModbusRTUMasterControl : UserControl
    {
        public ModbusRTUMasterControl()
        {
            InitializeComponent();
            BackColor = Color.Transparent;

            //Control.CheckForIllegalCrossThreadCalls = false;
            this.Load += ModbusRTUControl_Load;
        }

        [Browsable(false)]
        public ModbusRTUMaster Master { get; private set; }

        [Description("是否使用简洁显示"), Browsable(true), Category("自定义外观")]
        public bool UseConciseDisplay
        {
            get => useConciseDisplay;
            set
            {
                useConciseDisplay = value;

                if (UseConciseDisplay)
                {
                    label2.Visible = false;
                    numericUpDown1.Visible = false;
                    label3.Visible = false;
                    comboBox2.Visible = false;
                }
                else
                {
                    label2.Visible = true;
                    numericUpDown1.Visible = true;
                    label3.Visible = true;
                    comboBox2.Visible = true;
                }
            }
        }
        private bool useConciseDisplay = false;

        [Description("最小发送间隔"), Browsable(true), Category("自定义通信参数")]
        public int SendInterval { get; set; } = 78;

        [Description("接收空闲时间"), Browsable(true), Category("自定义通信参数")]
        public int IdleTime { get; set; } = 28;

        [Description("接收超时时间"), Browsable(true), Category("自定义通信参数")]
        public int WaitResponseTimeOut { get; set; } = 320;


        [Description("是否采用0x10功能码发送大于1个字的数据类型"), Browsable(true), Category("自定义通信参数")]
        public bool Use0x10ForMultiWord { get; set; } = false;

        //[Description("Modbus寄存器地址范围"), Browsable(true), Category("自定义Modbus参数")]
        //public ushort ModbusDataSize { get; set; } = 10000;
        //[Description("通信间隔"), Browsable(true), Category("自定义通信参数")]
        //public ushort CommunicationInterval { get; set; } = 100;

        [Description("寄存器最大轮询长度"), Browsable(true), Category("自动轮询参数")]
        public int MaxPollingCount_UShort { get; set; } = 64;
        [Description("线圈最大轮询长度"), Browsable(true), Category("自动轮询参数")]
        public int MaxPollingCount_Bool { get; set; } = 1024;
        [Description("寄存器最大轮询间隔"), Browsable(true), Category("自动轮询参数")]
        public int MaxIntervalWhileOverCount_UShort { get; set; } = 8;
        [Description("线圈最大轮询间隔"), Browsable(true), Category("自动轮询参数")]
        public int MaxIntervalWhileOverCount_Bool { get; set; } = 128;

        [Browsable(false)]
        public bool Online => _online;
        bool _online;
        Timer timer;
        Action InitSaveValue = null;
        List<ModbusElements> elements;

        private void ModbusRTUControl_Load(object sender, EventArgs e)
        {
            this.Load -= ModbusRTUControl_Load;

            if (EnvironmentCheck.IsDesignMode)
                return;

            lamp_normal1.Width = lamp_normal1.Height;

            Master = new ModbusRTUMaster();

            comboBox1_DropDown(null, null);

            UniversalToolsM.UniversalTimer.Tick += (o, e) =>
            {
                lamp_normal1.IsLampON = _online;
            };


            timer = new Timer();
            timer.Interval = 3000;
            timer.Tick += (o, args) =>
            {
                if (!_online && Master.GetOnlineStatusBySlaveID(Slave))
                {
                    if (IsInitWhenOnline)
                        InitSaveValue?.Invoke();
                }
                _online = Master.GetOnlineStatusBySlaveID(Slave);
            };
            timer.Start();

            Action_Load();
        }


        private void Action_Load()
        {
            Master.ClearAction();
            var modBusControls = CheckModBusControls(ParentForm);
            if (modBusControls is null)
                return;

            elements = new();

            foreach (IModbusAcquire control in modBusControls)
            {
                //valueProvide预设输入参数类型为Bool、UInt16或Int32
                Func<object, bool> coilValueProvide = null;
                Func<object, decimal> registerValueProvide = null;
                //向从站发送值
                Action<bool> setCoilValue = null;
                Action<decimal> setRegisterValue = null;

                if (control.RegisterType == ModbusRegisterType._0x || control.RegisterType == ModbusRegisterType._1x)
                {
                    coilValueProvide = o => (bool)o;
                    setCoilValue = b => Master.SetBit(Slave, control.ModbusAddress, b);
                }
                else if (control.RegisterType == ModbusRegisterType._3x || control.RegisterType == ModbusRegisterType._4x)
                {
                    if (control is IModbusCoilAcquire coilControl)
                    {
                        int bitIndex = (int)(coilControl.BitIndex ?? 0);
                        coilValueProvide = o => Convert.ToUInt16(o).GetBit(bitIndex);
                        setCoilValue = b =>
                        {
                            ushort ushortTemp = Master.Get(Slave, coilControl.RegisterType, coilControl.ModbusAddress);
                            ushortTemp.SetBit(bitIndex, b);
                            Master.SetWord(Slave, coilControl.ModbusAddress, ushortTemp);
                        };
                    }
                    else if (control is IModbusRegisterAcquire registerControl)
                    {
                        if (control.DataType == ModbusDataType.UInt16)
                        {
                            registerValueProvide = o => (decimal)((ushort)o / Math.Pow(10, registerControl.DecimalPlaces));
                            setRegisterValue = d => Master.SetWord(Slave, registerControl.ModbusAddress, (ushort)(long)(d * (decimal)Math.Pow(10, registerControl.DecimalPlaces)));
                        }
                        else if (registerControl.DataType == ModbusDataType.Int16)
                        {
                            registerValueProvide = o => (decimal)((short)(ushort)o / Math.Pow(10, registerControl.DecimalPlaces));
                            setRegisterValue = d => Master.SetWord(Slave, registerControl.ModbusAddress, (ushort)(long)(d * (decimal)Math.Pow(10, registerControl.DecimalPlaces)));
                        }
                        else if (registerControl.DataType == ModbusDataType.UInt32)
                        {
                            registerValueProvide = o => (decimal)((uint)(int)o / Math.Pow(10, registerControl.DecimalPlaces));
                            setRegisterValue = d =>
                            {
                                long _value = (long)(d * (decimal)Math.Pow(10, registerControl.DecimalPlaces));
                                if (Use0x10ForMultiWord)
                                {
                                    Master.Write(Slave, registerControl.RegisterType, registerControl.ModbusAddress, 2, [(byte)(_value >> 24), (byte)(_value >> 16), (byte)(_value >> 8), (byte)_value]);
                                }
                                else
                                {
                                    Master.SetWord(Slave, registerControl.ModbusAddress, (ushort)(_value >> 16));
                                    Master.SetWord(Slave, (ushort)(registerControl.ModbusAddress + 1), (ushort)_value);
                                }
                            };
                        }
                        else if (registerControl.DataType == ModbusDataType.Int32)
                        {
                            registerValueProvide = o => (decimal)((int)o / Math.Pow(10, registerControl.DecimalPlaces));
                            setRegisterValue = d =>
                            {
                                long _value = (long)(d * (decimal)Math.Pow(10, registerControl.DecimalPlaces));
                                if (Use0x10ForMultiWord)
                                {
                                    Master.Write(Slave, registerControl.RegisterType, registerControl.ModbusAddress, 2, [(byte)(_value >> 24), (byte)(_value >> 16), (byte)(_value >> 8), (byte)_value]);
                                }
                                else
                                {
                                    Master.SetWord(Slave, registerControl.ModbusAddress, (ushort)(_value >> 16));
                                    Master.SetWord(Slave, (ushort)(registerControl.ModbusAddress + 1), (ushort)_value);
                                }
                            };
                        }
                        else if (registerControl.DataType == ModbusDataType.Float)
                        {
                            registerValueProvide = o => (decimal)(float)o;
                            setRegisterValue = d =>
                            {
                                float _value = (float)d;
                                byte[] bytes = BitConverter.GetBytes(_value);
                                if (Use0x10ForMultiWord)
                                {
                                    Master.Write(Slave, registerControl.RegisterType, registerControl.ModbusAddress, 2, bytes);
                                }
                                else
                                {
                                    Master.SetWord(Slave, registerControl.ModbusAddress, (ushort)((bytes[0] << 8) + bytes[1]));
                                    Master.SetWord(Slave, (ushort)(registerControl.ModbusAddress + 1), (ushort)((bytes[2] << 8) + bytes[3]));
                                }
                            };
                        }
                    }
                }

                //useValueAction预设输入参数类型为Bool、UInt16或Int32
                Action<object> useValueAction = null;
                if (coilValueProvide is not null)
                {
                    if (control is LampM lamp)
                    {
                        useValueAction = (o) => { lamp.IsLampON = coilValueProvide(o); };
                    }
                    else if (control is ButtonM button)
                    {
                        if (button.IsSameRead)
                        {
                            useValueAction = (o) => { button.IsPress = coilValueProvide(o); };
                        }

                        if (button.IsReturnType)
                        {
                            button.MouseDown += (o, args) =>
                            {
                                if (args.Button == MouseButtons.Left)
                                {
                                    setCoilValue(true);
                                    button.BackColor = button.Status1_BackColor;
                                    button.Text = button.Status1_Text;
                                }
                            };
                            button.MouseUp += (o, args) =>
                            {
                                //if (args.Button == MouseButtons.Left)
                                //{
                                //取消左键检测，防止鼠标移出控件后其它键进行点击，后续不触发Reset
                                setCoilValue(false);
                                button.BackColor = button.Status0_BackColor;
                                button.Text = button.Status0_Text;
                                //}
                            };
                        }
                        else
                        {
                            button.Click += (o, args) => { setCoilValue(!button.IsPress); };
                        }
                    }
                    else if (control is SwitchM switchM)
                    {
                        if (switchM.IsSameRead)
                        {
                            useValueAction = (o) => { switchM.IsSwitch = coilValueProvide(o); };
                        }

                        switchM.Click += (o, args) => { setCoilValue(!switchM.IsSwitch); };
                    }
                }
                else if (registerValueProvide is not null)
                {
                    if (control is TextBoxM textBox)
                    {
                        useValueAction = (o) => { textBox.Text = registerValueProvide(o).ToString($"F{textBox.DecimalPlaces}"); };
                    }
                    else if (control is LabelM label)
                    {
                        useValueAction = (o) => { label.Text = registerValueProvide(o).ToString($"F{label.DecimalPlaces}"); };
                    }
                    else if (control is NumericUpDownM_Delay numericUpDownDelay)
                    {
                        if (numericUpDownDelay.IsSameRead)
                        {
                            useValueAction = (o) =>
                            {
                                if (numericUpDownDelay.Is_Edit_Delayed)
                                {
                                    //numericUpDownDelay.Text = registerValueProvide(o).ToString($"F{numericUpDownDelay.DecimalPlaces}");
                                    numericUpDownDelay.SetValueAndTemp(registerValueProvide(o));
                                }
                            };
                        }

                        numericUpDownDelay.SetValue += (d) => setRegisterValue(d);

                        if (numericUpDownDelay.IsAutoSaveValue)
                        {
                            InitSaveValue += () => { setRegisterValue(numericUpDownDelay.Value); };
                        }
                    }
                    else if (control is NumericUpDownM numericUpDown)
                    {
                        if (numericUpDown.IsSameRead)
                        {
                            useValueAction = (o) =>
                            {
                                if (!numericUpDown.IsEditing)
                                {
                                    //numericUpDown.Text = registerValueProvide(o).ToString($"F{numericUpDown.DecimalPlaces}");
                                    numericUpDown.SetValueAndTemp(registerValueProvide(o));
                                }
                            };
                        }

                        numericUpDown.SetValue += (d) => setRegisterValue(d);

                        if (numericUpDown.IsAutoSaveValue)
                        {
                            InitSaveValue += () => { setRegisterValue(numericUpDown.Value); };
                        }
                    }
                }

                if (useValueAction != null)
                {
                    elements.Add(new()
                    {
                        Id = Slave,
                        RegisterType = control.RegisterType,
                        Address = control.ModbusAddress,
                        DataType = control.DataType,
                        SetValueAction = o => this.BeginInvoke(useValueAction, o)
                    });
                }
            }
        }

        private List<IModbusAcquire> CheckModBusControls(Control control)
        {
            List<IModbusAcquire> modBusControls = null;
            if (control is IModbusAcquire)
            {
                modBusControls = [control as IModbusAcquire];
            }

            if (control.Controls.Count > 0)
            {
                foreach (Control child in control.Controls)
                {
                    var _controls = CheckModBusControls(child);
                    if (_controls?.Count > 0)
                    {
                        (modBusControls ??= new()).AddRange(_controls);
                    }
                }
            }

            return modBusControls;
        }

        /// <summary>
        /// 目标从站地址
        /// </summary>
        [Description("目标从站地址"), Browsable(true), Category("自定义Modbus参数")]
        public byte Slave
        {
            get => _Slave;
            set
            {
                _Slave = value;
                if (numericUpDown1.Value != value)
                {
                    numericUpDown1.Value = value;
                }
            }
        }
        private byte _Slave = 1;

        /// <summary>
        /// 端口名
        /// </summary>
        private string PortName;

        /// <summary>
        /// 波特率
        /// </summary>
        [Description("波特率"), Browsable(true), Category("自定义串口参数")]
        public int BaudRate
        {
            get => _BaudRate;
            set
            {
                _BaudRate = value;
                if (Convert.ToInt32(comboBox2.SelectedItem) != value)
                {
                    comboBox2.SelectedItem = value.ToString();
                }
            }
        }
        private int _BaudRate = 9600;

        /// <summary>
        /// 校验位
        /// </summary>
        [Description("校验位"), Browsable(true), Category("自定义串口参数")]
        public Parity Parity { get; set; } = Parity.None;

        /// <summary>
        /// 数据位
        /// </summary>
        [Description("数据位"), Browsable(true), Category("自定义串口参数")]
        public int DataBits
        {
            get => _DataBits;
            set
            {
                if (value > 8)
                    _DataBits = 8;
                else if (value < 5)
                    _DataBits = 5;
                else
                    _DataBits = value;
            }
        }
        private int _DataBits = 8;

        /// <summary>
        /// 停止位
        /// </summary>
        [Description("停止位"), Browsable(true), Category("自定义串口参数")]
        public StopBits StopBits { get; set; } = StopBits.One;

        /// <summary>
        /// 重试次数
        /// </summary>
        [Description("失败重新次数"), Browsable(true), Category("自定义通信参数")]
        public int RetryTimes
        {
            get => _RetryTimes;
            set
            {
                if (value >= 0 && value <= 8)
                    _RetryTimes = value;
            }
        }
        private int _RetryTimes { get; set; } = 0;

        /// <summary>
        /// 通信在线时主动初始化参数
        /// </summary>
        [Description("主动初始化"), Browsable(true), Category("自定义通信参数")]
        public bool IsInitWhenOnline { get; set; } = false;

        private void button1_Click(object sender, EventArgs e)
        {
            if (PortName is null)
                return;

            if (!Master.IsOpen)
            {
                Master.RetryTimes = RetryTimes;
                Master.IdleTime = IdleTime;
                Master.SendInterval = SendInterval;
                Master.WaitResponseTimeOut = WaitResponseTimeOut;

                Master.ClearAction();
                foreach (var v in elements)
                {
                    v.Id = Slave;
                    Master.RegisterAction(
                           v.Id,
                           v.RegisterType,
                           v.Address,
                           v.DataType,
                           v.SetValueAction
                    );
                }
                //对地址排序并生成轮询
                Master.CreatePollingByRegisters();

                if (Master.Open(PortName, BaudRate, Parity, DataBits, StopBits, true, true))
                {
                    button1.BackColor = Color.Lime;
                    button1.Text = "关闭";
                    comboBox1.Enabled = false;
                    comboBox2.Enabled = false;
                    numericUpDown1.Enabled = false;
                }
            }
            else
            {
                Master.Close();

                button1.BackColor = Color.Transparent;
                button1.Text = "打开";
                comboBox1.Enabled = true;
                comboBox2.Enabled = true;
                numericUpDown1.Enabled = true;
            }
        }


        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            PortName = comboBox1.SelectedItem.ToString();
        }

        private void comboBox2_SelectedIndexChanged(object sender, EventArgs e)
        {
            BaudRate = Convert.ToInt32(comboBox2.SelectedItem);
        }

        private void comboBox1_DropDown(object sender, EventArgs e)
        {
            var v = comboBox1.SelectedItem;
            comboBox1.Items.Clear();
            comboBox1.Items.AddRange(SerialPort.GetPortNames());
            if (v != null)
            {
                if (comboBox1.Items.Contains(v))
                    comboBox1.SelectedItem = v;
                else
                    comboBox1.SelectedIndex = 0;
            }
            else
            {
                if (comboBox1.Items.Count > 0)
                    comboBox1.SelectedIndex = 0;
            }
        }

        private void numericUpDown1_ValueChanged(object sender, EventArgs e)
        {
            Slave = (byte)numericUpDown1.Value;
        }
    }
}
