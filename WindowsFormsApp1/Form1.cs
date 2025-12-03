using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using CustomControl;

namespace WindowsFormsApp1
{
    public partial class Form1 : Form
    {
        ModbusTCPClient client;
        ModbusRTUMaster master;
        public Form1()
        {
            InitializeComponent();
            MyJson myJson = new MyJson("save.json");
            myJson.Close();
            myJson.Close();
            myJson = new MyJson("save.json");
            myJson.Close();


            //client = new ModbusTCPClient("127.0.0.1", [this]);
            //master = new ModbusRTUMaster(new() { { 1, [this] } });
            //master.Open("COM1", 9600);
        }

        [Modbus(ModbusRegisterType._4x, 1, ModbusDataType.UInt32)]
        public decimal r4xd0;

        [Modbus(ModbusRegisterType._4x, 2, ModbusDataType.UInt32)]
        public decimal r4xd2;
        [Modbus(ModbusRegisterType._4x, 2, ModbusDataType.UInt16)]
        public decimal r4d2;
        [Modbus(ModbusRegisterType._4x, 3, ModbusDataType.UInt16)]
        public decimal r4d3;

        [Modbus(ModbusRegisterType._4x, 4, ModbusDataType.UInt32)]
        public decimal r4xd4;
        [Modbus(ModbusRegisterType._4x, 12, ModbusDataType.UInt16)]
        public decimal r4xd12;
        [Modbus(ModbusRegisterType._4x, 13, ModbusDataType.UInt32)]
        public decimal r4xd13;
        [Modbus(ModbusRegisterType._4x, 14, ModbusDataType.UInt16)]
        public decimal r4xd15;
        [Modbus(ModbusRegisterType._4x, 22, ModbusDataType.UInt16)]
        public decimal r4xd22;
        [Modbus(ModbusRegisterType._4x, 30, ModbusDataType.UInt32)]
        public decimal r4xd30;
        [Modbus(ModbusRegisterType._4x, 39, ModbusDataType.UInt32)]
        public decimal r4xd39;
        [Modbus(ModbusRegisterType._4x, 48, ModbusDataType.UInt32)]
        public decimal r4xd48;
        [Modbus(ModbusRegisterType._4x, 57, ModbusDataType.UInt32)]
        public decimal r4xd57;
        [Modbus(ModbusRegisterType._4x, 62, ModbusDataType.UInt32)]
        public decimal r4xd62;
        [Modbus(ModbusRegisterType._4x, 63, ModbusDataType.UInt16)]
        public decimal r4xd63;
        [Modbus(ModbusRegisterType._4x, 62, ModbusDataType.UInt16)]
        public decimal r4xd6201;
        [Modbus(ModbusRegisterType._4x, 64, ModbusDataType.UInt32)]
        public decimal r4xd64;

        [Modbus(ModbusRegisterType._4x, 100, ModbusDataType.Float)]
        public float r4xd100;
        [Modbus(ModbusRegisterType._4x, 102, ModbusDataType.Float)]
        public double r4xd102;
        [Modbus(ModbusRegisterType._4x, 104, BitIndexEnum.Bit1)]
        public decimal r4xd104;


        [Modbus(ModbusRegisterType._0x, 1024, ModbusDataType.Float)]
        public long r0xd100;
        [Modbus(ModbusRegisterType._0x, 1025, ModbusDataType.Float)]
        public ushort r0xd102;
        [Modbus(ModbusRegisterType._0x, 1026)]
        public decimal r0xd104;

        [Modbus(ModbusRegisterType._0x, 1)]
        public bool b1;
        [Modbus(ModbusRegisterType._0x, 2)]
        public bool b2;
        [Modbus(ModbusRegisterType._0x, 3)]
        public bool b3;
    }
}
