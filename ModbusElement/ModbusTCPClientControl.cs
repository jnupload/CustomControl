using CustomControl;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.AxHost;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace ModbusControl
{
    [ToolboxItem(true)]
    public partial class ModbusTCPClientControl : UserControl
    {
        private Dictionary<ModbusRegisterType, List<ushort>> Polling_Dictionary = new Dictionary<ModbusRegisterType, List<ushort>>()
        {
            { ModbusRegisterType._0x, new List<ushort>()},
            { ModbusRegisterType._1x, new List<ushort>()},
            { ModbusRegisterType._3x, new List<ushort>()},
            { ModbusRegisterType._4x, new List<ushort>()}
        };

        public ModbusTCPClientControl()
        {
            InitializeComponent();
            BackColor = Color.Transparent;
            this.Load += ModbusTCPClientControl_Load;
        }

        [Browsable(false)]
        public ModbusTCPClient Client { get; private set; }

        [Description("IP地址"), Browsable(true), Category("自定义网络参数")]
        public string IP
        {
            get => ip;
            set
            {
                ip = value;
                if (EnvironmentCheck.IsDesignMode)
                {
                    textBox1.Text = ip;
                }
            }
        }
        private string ip = "192.168.1.100";
        [Description("目标从站地址"), Browsable(true), Category("自定义Modbus参数")]
        public byte ID { get; set; } = 1;
        [Description("Modbus寄存器地址范围"), Browsable(true), Category("自定义Modbus参数")]
        public ushort ModbusDataSize { get; set; } = 10000;
        [Description("接收空闲时间"), Browsable(true), Category("自定义通信参数")]
        public int IdleTime { get; set; } = 28;
        [Description("最小发送周期"), Browsable(true), Category("自定义通信参数")]
        public ushort SendCycle { get; set; } = 93;
        [Description("失败重新次数"), Browsable(true), Category("自定义通信参数")]
        public int Retry { get; set; } = 0;

        [Description("是否采用0x10功能码发送大于1个字的数据类型"), Browsable(true), Category("自定义通信参数")]
        public bool Use0x10ForMultiWord { get; set; } = false;

        [Description("寄存器最大轮询长度"), Browsable(true), Category("自动轮询参数")]
        public int MaxPollingCount_UShort { get; set; } = 64;
        [Description("线圈最大轮询长度"), Browsable(true), Category("自动轮询参数")]
        public int MaxPollingCount_Bool { get; set; } = 1024;
        [Description("寄存器最大轮询间隔"), Browsable(true), Category("自动轮询参数")]
        public int MaxIntervalWhileOverCount_UShort { get; set; } = 8;
        [Description("线圈最大轮询间隔"), Browsable(true), Category("自动轮询参数")]
        public int MaxIntervalWhileOverCount_Bool { get; set; } = 128;

        /// <summary>
        /// 通信在线时主动初始化参数
        /// </summary>
        [Description("主动初始化"), Browsable(true), Category("自定义通信参数")]
        public bool IsInitWhenOnline { get; set; } = false;


        [Browsable(false)]
        public bool Online
        {
            get
            {
                if (Client is null)
                    return false;
                else
                    return
                        Client.Online;

            }
        }

        Action InitSaveValue = null;

        private void ModbusTCPClientControl_Load(object sender, EventArgs e)
        {
            this.Load -= ModbusTCPClientControl_Load;

            if (EnvironmentCheck.IsDesignMode)
            {
                textBox1.Text = IP;
                return;
            }

            lamp_normal1.Width = lamp_normal1.Height;

            ReadStoredValue();
            textBox1.Text = IP;

            UniversalToolsM.UniversalTimer.Tick += (o, e) => { lamp_normal1.IsLampON = Online; };

            Client = new ModbusTCPClient(IP, ID, SendCycle, IdleTime, Retry);
            Client.OnlineRiseEdge += () =>
            {
                if (IsInitWhenOnline)
                    InitSaveValue?.Invoke();
            };

            Action_Load();
        }

        private void Action_Load()
        {
            Client.ClearAction();
            var modBusControls = CheckModBusControls(ParentForm);
            if (modBusControls is null)
                return;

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
                    setCoilValue = b => Client.SetBit(control.ModbusAddress, b);
                }
                else if (control.RegisterType == ModbusRegisterType._3x || control.RegisterType == ModbusRegisterType._4x)
                {
                    if (control is IModbusCoilAcquire coilControl)
                    {
                        int bitIndex = (int)(coilControl.BitIndex ?? 0);
                        coilValueProvide = o => Convert.ToUInt16(o).GetBit(bitIndex);
                        setCoilValue = b =>
                        {
                            ushort ushortTemp = Client.Get(coilControl.RegisterType, coilControl.ModbusAddress);
                            ushortTemp.SetBit(bitIndex, b);
                            Client.SetWord(coilControl.ModbusAddress, ushortTemp);
                        };
                    }
                    else if (control is IModbusRegisterAcquire registerControl)
                    {
                        if (control.DataType == ModbusDataType.UInt16)
                        {
                            registerValueProvide = o => (decimal)((ushort)o / Math.Pow(10, registerControl.DecimalPlaces));
                            setRegisterValue = d => Client.SetWord(registerControl.ModbusAddress, (ushort)(long)(d * (decimal)Math.Pow(10, registerControl.DecimalPlaces)));
                        }
                        else if (registerControl.DataType == ModbusDataType.Int16)
                        {
                            registerValueProvide = o => (decimal)((short)(ushort)o / Math.Pow(10, registerControl.DecimalPlaces));
                            setRegisterValue = d => Client.SetWord(registerControl.ModbusAddress, (ushort)(long)(d * (decimal)Math.Pow(10, registerControl.DecimalPlaces)));
                        }
                        else if (registerControl.DataType == ModbusDataType.UInt32)
                        {
                            registerValueProvide = o => (decimal)((uint)(int)o / Math.Pow(10, registerControl.DecimalPlaces));
                            setRegisterValue = d =>
                            {
                                long _value = (long)(d * (decimal)Math.Pow(10, registerControl.DecimalPlaces));
                                if (Use0x10ForMultiWord)
                                {
                                    Client.Write(registerControl.RegisterType, registerControl.ModbusAddress, 2, [(byte)(_value >> 24), (byte)(_value >> 16), (byte)(_value >> 8), (byte)_value]);
                                }
                                else
                                {
                                    Client.SetWord(registerControl.ModbusAddress, (ushort)(_value >> 16));
                                    Client.SetWord((ushort)(registerControl.ModbusAddress + 1), (ushort)_value);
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
                                    Client.Write(registerControl.RegisterType, registerControl.ModbusAddress, 2, [(byte)(_value >> 24), (byte)(_value >> 16), (byte)(_value >> 8), (byte)_value]);
                                }
                                else
                                {
                                    Client.SetWord(registerControl.ModbusAddress, (ushort)(_value >> 16));
                                    Client.SetWord((ushort)(registerControl.ModbusAddress + 1), (ushort)_value);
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
                                    Client.Write(registerControl.RegisterType, registerControl.ModbusAddress, 2, bytes);
                                }
                                else
                                {
                                    Client.SetWord(registerControl.ModbusAddress, (ushort)((bytes[0] << 8) + bytes[1]));
                                    Client.SetWord((ushort)(registerControl.ModbusAddress + 1), (ushort)((bytes[2] << 8) + bytes[3]));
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
                    Client.RegisterAction(
                           control.RegisterType,
                           control.ModbusAddress,
                           control.DataType,
                           o => this.BeginInvoke(useValueAction, o)
                    );
                }
            }

            Client.CreatePollingByRegisters();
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
                    textBox1.Visible = false;
                    button1.Visible = false;
                }
                else
                {
                    label2.Visible = true;
                    textBox1.Visible = true;
                    button1.Visible = true;
                }
            }
        }
        private bool useConciseDisplay = false;

        private void ReadStoredValue()
        {
            if (!UseConciseDisplay)
            {
                string storagePath = $"{Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)}/{Application.ProductName}/StoredValue";
                MyJson json = new MyJson($"{storagePath}/ip.json");
                string _ip = json.ReadValue(nameof(IP));
                if (IPAddress.TryParse(_ip, out _))
                {
                    IP = _ip;
                }
                json.Close();
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (IPAddress.TryParse(textBox1.Text, out _))
            {
                Client.TargetServerUnitID = ID;
                Client.CreatePollingByRegisters();
                IP = textBox1.Text;
                Client.ChangeIPPortAndReconnect(IP);
                string storagePath = $"{Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)}/{Application.ProductName}/StoredValue";
                MyJson json = new MyJson($"{storagePath}/ip.json");
                json.InsertValue(nameof(IP), IP);
                json.Close();
            }
            else
            {
                MessageBox.Show("IP地址格式错误", "提示");
                textBox1.Text = IP;
            }
        }
    }
}
