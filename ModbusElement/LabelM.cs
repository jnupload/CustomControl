using CustomControl;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ModbusControl
{
    [ToolboxItem(true)]
    public class LabelM : Label, IModbusRegisterAcquire
    {
        public LabelM()
        {
            BackColor = System.Drawing.Color.Transparent;
        }

        /// <summary>
        /// 小数位数
        /// </summary>
        [Description("固定小数位数"), Browsable(true), Category("自定义数据转换")]
        public byte DecimalPlaces
        {
            get => _DecimalPlaces;
            set
            {
                _DecimalPlaces = value;

                if (EnvironmentCheck.IsDesignMode)
                    this.Text = 0.ToString($"F{_DecimalPlaces}");
            }
        }
        private byte _DecimalPlaces = 0;

        [Description("Modbus寄存器类型"), Browsable(true), Category("自定义Modbus参数")]
        public ModbusRegisterType RegisterType
        {
            get => _RegisterType;
            set
            {
                if (value == ModbusRegisterType._3x || value == ModbusRegisterType._4x)
                {
                    _RegisterType = value;
                }
            }
        }
        private ModbusRegisterType _RegisterType = ModbusRegisterType._4x;

        [Description("Modbus数据类型"), Browsable(true), Category("自定义Modbus参数")]
        public ModbusDataType DataType
        {
            get => _DataType;
            set
            {
                if (value != ModbusDataType.Bool)
                {
                    _DataType = value;
                }
            }
        }
        private ModbusDataType _DataType = ModbusDataType.UInt16;

        [Description("Modbus地址"), Browsable(true), Category("自定义Modbus参数")]
        public ushort ModbusAddress { get; set; }

    }
}
