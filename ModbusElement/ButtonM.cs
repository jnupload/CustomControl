using CustomControl;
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

namespace ModbusControl
{
    [ToolboxItem(true)]
    public class ButtonM : Button, IModbusCoilAcquire
    {
        public ButtonM()
        {
            this.BackColor = Status0_BackColor;
            this.ForeColor = Status0_ForeColor;
            this.Text = Status0_Text;
        }

        private void FlushStatus()
        {
            if (_IsPress)
            {
                Text = Status1_Text;
                BackColor = Status1_BackColor;
                ForeColor = Status1_ForeColor;
            }
            else
            {
                Text = Status0_Text;
                BackColor = Status0_BackColor;
                ForeColor = Status0_ForeColor;
            }
        }

        /// <summary>
        /// 按钮状态0文本
        /// </summary>
        [Description("状态0显示文本"), Browsable(true), Category("自定义数据显示")]
        public string Status0_Text
        {
            get => _Status0_Text;
            set
            {
                _Status0_Text = value;
                FlushStatus();
            }
        }

        private string _Status0_Text = "Button";

        /// <summary>
        /// 按钮状态1文本
        /// </summary>
        [Description("状态1显示文本"), Browsable(true), Category("自定义数据显示")]
        public string Status1_Text
        {
            get => _Status1_Text;
            set
            {
                _Status1_Text = value;
                FlushStatus();
            }
        }
        private string _Status1_Text = "Button";

        /// <summary>
        /// 按钮状态0背景颜色
        /// </summary>
        [Description("状态0背景颜色"), Browsable(true), Category("自定义数据显示")]
        public Color Status0_BackColor
        {
            get => _Status0_BackColor;
            set
            {
                _Status0_BackColor = value;
                FlushStatus();
            }
        }

        private Color _Status0_BackColor = Color.Transparent;

        /// <summary>
        /// 按钮状态1背景颜色
        /// </summary>
        [Description("状态1背景颜色"), Browsable(true), Category("自定义数据显示")]
        public Color Status1_BackColor
        {
            get => _Status1_BackColor;
            set
            {
                _Status1_BackColor = value;
                FlushStatus();
            }
        }
        private Color _Status1_BackColor = Color.Lime;


        /// <summary>
        /// 按钮状态0前景颜色
        /// </summary>
        [Description("状态0前景颜色"), Browsable(true), Category("自定义数据显示")]
        public Color Status0_ForeColor
        {
            get => _Status0_ForeColor;
            set
            {
                _Status0_ForeColor = value;
                FlushStatus();
            }
        }

        private Color _Status0_ForeColor = Color.Black;

        /// <summary>
        /// 按钮状态1前景颜色
        /// </summary>
        [Description("状态1前景颜色"), Browsable(true), Category("自定义数据显示")]
        public Color Status1_ForeColor
        {
            get => _Status1_ForeColor;
            set
            {
                _Status1_ForeColor = value;
                FlushStatus();
            }
        }
        private Color _Status1_ForeColor = Color.Black;

        [Description("按钮按下状态，是否已按下"), Browsable(true), Category("自定义数据显示")]
        public bool IsPress
        {
            get => _IsPress;
            set
            {
                if (_IsPress == value)
                    return;
                _IsPress = value;

                FlushStatus();
            }
        }
        private bool _IsPress;

        [Description("读取与写入是否使用同一个地址"), Browsable(true), Category("自定义显示控制")]
        public bool IsSameRead { get; set; } = true;

        [Description("是否复归"), Browsable(true), Category("自定义显示控制")]
        public bool IsReturnType { get; set; } = false;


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
