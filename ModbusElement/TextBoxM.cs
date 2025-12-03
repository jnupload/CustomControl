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
    public class TextBoxM : TextBox, IModbusRegisterAcquire
    {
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
        // 4. 再触发一次Invalidated，能拿到全部属性，Visible全为true。
        // 在容器中时，预设容器 Visible = true
        // 1. 先触发一次ParentChanged，能拿到Parent(未初始化)，拿不到Parent`s Parent，拿不到其它属性(为初始值)，Visible为true，Parent的Visible为true；
        // 2. 再触发一次VisibleChanged，能拿到全部属性，Visible全为true；
        // 3. 再触发一次Invalidated，能拿到全部属性，Visible全为true。

        // 容器Visible = true时，VisibleChanged 在所有情况下都能拿到其它属性，但是Visible属性未必为真值(先期值跟随容器)，Parent、Parent`s Parent 未必能拿到；
        // 容器Visible = false时，不会触发VisibleChanged，只会触发一次ParentChanged，能拿到Parent(未初始化)，拿不到Parent`s Parent，拿不到其它属性(为初始值)，Visible为true，Parent的Visible为true。

        public TextBoxM()
        {
            ReadOnly = true;
            BackColor = Color.Gainsboro;
            ForeColor = Color.Purple;

            //初始化事件测试
            //this.ParentChanged += (o, e) =>
            //{
            //    var _parent = this.Parent;
            //    var _parent_s_parent = _parent?.Parent;

            //    var _visible = this.Visible;
            //    var _visible_parent = _parent?.Visible;
            //    var _visible_parent_s_parent = _parent_s_parent?.Visible;

            //    var _addr = this.ModbusAddress;
            //};
            //this.VisibleChanged += (o, e) =>
            //{
            //    var _parent = this.Parent;
            //    var _parent_s_parent = _parent?.Parent;

            //    var _visible = this.Visible;
            //    var _visible_parent = _parent?.Visible;
            //    var _visible_parent_s_parent = _parent_s_parent?.Visible;

            //    var _addr = this.ModbusAddress;
            //};
            //this.Invalidated += (o, e) =>
            //{
            //    var _parent = this.Parent;
            //    var _parent_s_parent = _parent?.Parent;

            //    var _visible = this.Visible;
            //    var _visible_parent = _parent?.Visible;
            //    var _visible_parent_s_parent = _parent_s_parent?.Visible;

            //    var _addr = this.ModbusAddress;
            //};
            //this.Paint += (o, e) =>
            //{
            //    var _parent = this.Parent;
            //    var _parent_s_parent = _parent?.Parent;

            //    var _visible = this.Visible;
            //    var _visible_parent = _parent?.Visible;
            //    var _visible_parent_s_parent = _parent_s_parent?.Visible;

            //    var _addr = this.ModbusAddress;
            //};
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
