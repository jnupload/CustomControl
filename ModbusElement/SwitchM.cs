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
    public class SwitchM : PictureBox, IModbusCoilAcquire
    {
        private static Image switch_gray = Resources.switch_gray_small;
        private static Image switch_green = Resources.switch_green_small;
        public SwitchM()
        {
            SizeMode = PictureBoxSizeMode.StretchImage;
            Size = new Size(74, 35);
            Image = switch_gray;
            BackColor = Color.Transparent;
        }

        [Description("切换开关状态"), Browsable(true), Category("自定义数据显示")]
        public bool IsSwitch
        {
            get => _IsSwitch;
            set
            {
                if (_IsSwitch == value)
                    return;
                _IsSwitch = value;
                if (_IsSwitch)
                {
                    Image = switch_green;
                }
                else
                {
                    Image = switch_gray;
                }
            }
        }
        private bool _IsSwitch;

        [Description("读取与写入是否使用同一个地址"), Browsable(true), Category("自定义显示控制")]
        public bool IsSameRead { get; set; } = true;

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
