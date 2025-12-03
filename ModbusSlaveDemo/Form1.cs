using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using CustomControl;

namespace ModbusSlaveDemo
{
    public partial class Form1 : Form
    {
        ModbusRTUSlave Slave;
        List<RegisterControl> RegisterControls1;
        List<RegisterControl> RegisterControls2;
        StringBuilder stringBuilder;

        public Form1()
        {
            InitializeComponent();
            stringBuilder = new StringBuilder();
            Slave = new ModbusRTUSlave(1);
            Slave.RevMsg += rev =>
            {
                if (checkBox1.Checked)
                    this.Invoke(RevMsg, rev);
            };
            Slave.SendMsg += rev =>
            {
                if (checkBox1.Checked)
                    this.Invoke(SendMsg, rev);
            };

            InitRegisterControls();

            comboBox1_DropDown(null, null);
            if (comboBox1.Items.Contains("COM2"))
                comboBox1.SelectedItem = "COM2";
        }

        private Timer timer;
        private void InitRegisterControls()
        {
            RegisterControls1 = new List<RegisterControl>();
            RegisterControls2 = new List<RegisterControl>();

            for (int i = 0; i < 22; i++)
            {
                RegisterControl _registerControl1 = new RegisterControl();
                _registerControl1.Write += WriteValue;
                _registerControl1.NO = i + 1;
                _registerControl1.RegisterType = ModbusRegisterType._0x;
                _registerControl1.Address = (ushort)i;
                RegisterControls1.Add(_registerControl1);
                flowLayoutPanel1.Controls.Add(_registerControl1);

                RegisterControl _registerControl2 = new RegisterControl();
                _registerControl2.Write += WriteValue;
                _registerControl2.NO = i + 1;
                _registerControl2.Address = (ushort)i;
                RegisterControls2.Add(_registerControl2);
                flowLayoutPanel2.Controls.Add(_registerControl2);
            }

            timer = new Timer();
            timer.Interval = 96;
            timer.Tick += (o, e) =>
            {
                foreach (var v in RegisterControls1)
                {
                    v.ReadValue = Slave.Get(v.RegisterType, v.Address);
                }
                foreach (var v in RegisterControls2)
                {
                    v.ReadValue = Slave.Get(v.RegisterType, v.Address);
                }
            };
            timer.Start();
        }

        private void WriteValue(ModbusRegisterType registerType, ushort address, ushort value)
        {
            Slave.Set(registerType, address, value);
        }

        private Action<byte[]> RevMsg => rev =>
        {
            stringBuilder.Append($"已接收：{DateTime.Now.ToString("HH:mm:ss.fff")}\n");
            stringBuilder.Append("==>");
            foreach (byte b in rev)
            {
                stringBuilder.Append($"{b:X2} ");
            }
            stringBuilder.Append("\n");

            richTextBox1.Text = stringBuilder.ToString();
        };

        private Action<byte[]> SendMsg => rev =>
        {
            stringBuilder.Append($"已发送：{DateTime.Now.ToString("HH:mm:ss.fff")}\n");
            foreach (byte b in rev)
            {
                stringBuilder.Append($"{b:X2} ");
            }
            stringBuilder.Append("\n\n");

            richTextBox1.Text = stringBuilder.ToString();
        };

        private void comboBox1_DropDown(object sender, EventArgs e)
        {
            object item = comboBox1.SelectedItem;
            comboBox1.Items.Clear();
            foreach (string port in SerialPort.GetPortNames())
            {
                if (!string.IsNullOrWhiteSpace(port))
                    comboBox1.Items.Add(port);
            }

            if (item != null && comboBox1.Items.Contains(item))
            {
                comboBox1.SelectedItem = item;
            }
            else if (comboBox1.Items.Count > 0)
            {
                comboBox1.SelectedIndex = 0;
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (button3.Text == "连接")
            {
                if (comboBox1.SelectedItem == null)
                    return;

                Slave.Open(comboBox1.SelectedItem.ToString(), (int)numericUpDown1.Value);
                if (Slave.IsOpen)
                {
                    button3.Text = "断开";
                    button3.BackColor = Color.Lime;
                }
            }
            else
            {
                Slave.ClosePort();
                button3.Text = "连接";
                button3.BackColor = Color.Transparent;
            }
        }

        private void button36_Click(object sender, EventArgs e)
        {
            stringBuilder.Clear();
            richTextBox1.Text = stringBuilder.ToString();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            for (int i = 1; i < RegisterControls1.Count; i++)
            {
                RegisterControls1[i].RegisterType = RegisterControls1[0].RegisterType;
                RegisterControls1[i].Address = (ushort)(RegisterControls1[0].Address + i);
            }
        }

        private void button34_Click(object sender, EventArgs e)
        {
            for (int i = 1; i < RegisterControls2.Count; i++)
            {
                RegisterControls2[i].RegisterType = RegisterControls2[0].RegisterType;
                RegisterControls2[i].Address = (ushort)(RegisterControls2[0].Address + i);
            }
        }
    }
}
