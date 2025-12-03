using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using CustomControl;

namespace ModbusServerDemo
{
    public partial class RegisterControl : UserControl
    {
        public RegisterControl()
        {
            InitializeComponent();
            comboBox1.SelectedIndex = 3;
        }

        public event Action<ModbusRegisterType, ushort, ushort> Write;
        public ModbusRegisterType RegisterType
        {
            get
            {
                switch (comboBox1.SelectedItem.ToString())
                {
                    case "0x": return ModbusRegisterType._0x;
                    case "1x": return ModbusRegisterType._1x;
                    case "3x": return ModbusRegisterType._3x;
                    case "4x": default: return ModbusRegisterType._4x;
                }
            }
            set
            {
                switch (value)
                {
                    case ModbusRegisterType._0x: comboBox1.SelectedItem = "0x"; break;
                    case ModbusRegisterType._1x: comboBox1.SelectedItem = "1x"; break;
                    case ModbusRegisterType._3x: comboBox1.SelectedItem = "3x"; break;
                    case ModbusRegisterType._4x: comboBox1.SelectedItem = "4x"; break;
                    default: break;
                }
            }
        }
        public ushort Address { get => (ushort)numericUpDown4.Value; set => numericUpDown4.Value = value; }
        public ushort ReadValue
        {
            get => ushort.Parse(textBox1.Text); 
            set
            {
                if (RegisterType == ModbusRegisterType._3x || RegisterType == ModbusRegisterType._4x)
                {
                    textBox1.Text = value.ToString();
                }
                else
                {
                    if (value == 0)
                    {
                        textBox1.Text = "0";
                    }
                    else
                    {
                        textBox1.Text = "1";
                    }
                }
            }
        }
        public ushort WriteValue { get => (ushort)numericUpDown3.Value; set => numericUpDown3.Value = value; }
        public int NO { get => Numeric.IntParse(label2.Text, 0); set => label2.Text = value.ToString(); }

        private void button2_Click(object sender, EventArgs e)
        {
            Write?.Invoke(RegisterType, Address, WriteValue);
        }
    }
}
