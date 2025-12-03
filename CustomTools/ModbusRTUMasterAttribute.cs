//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;

//namespace CustomControl
//{
//    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
//    public class ModbusRTUMasterAttribute : Attribute
//    {
//        /// <summary>
//        /// 获取modbus数据
//        /// </summary>
//        /// <param name="modbusAddress">modbus寄存器地址，0~65535</param>
//        public ModbusRTUMasterAttribute(byte salveId, ModbusRegisterType registerType, ushort modbusAddress)
//        {
//            SlaveID = salveId;
//            RegisterType = registerType;
//            ModbusAddress = modbusAddress;
//        }

//        /// <summary>
//        /// 获取modbus寄存器中的位数据
//        /// </summary>
//        /// <param name="modbusAddress">modbus寄存器地址，0~65535</param>
//        /// <param name="bitIndex">位索引</param>
//        public ModbusRTUMasterAttribute(byte salveId, ModbusRegisterType registerType, ushort modbusAddress, BitIndexEnum bitIndex)
//        {
//            SlaveID = salveId;
//            RegisterType = registerType;
//            ModbusAddress = modbusAddress;
//            BitIndex = bitIndex;
//        }

//        /// <summary>
//        /// 获取modbus寄存器数据
//        /// </summary>
//        /// <param name="modbusAddress">modbus寄存器地址，0~65535</param>
//        /// <param name="signed">有无符号标志</param>
//        /// <param name="decimalPlaces">小数位数</param>
//        public ModbusRTUMasterAttribute(byte salveId, ModbusRegisterType registerType, ushort modbusAddress, int decimalPlaces = 0, bool signed = false)
//        {
//            SlaveID = salveId;
//            RegisterType = registerType;
//            ModbusAddress = modbusAddress;
//            DecimalPlaces = decimalPlaces;
//            Signed = signed;
//        }

//        /// <summary>
//        /// 从站地址
//        /// </summary>
//        public byte SlaveID { get; set; }

//        /// <summary>
//        /// 寄存器类型
//        /// </summary>
//        public ModbusRegisterType RegisterType { get; set; }

//        /// <summary>
//        /// modbus寄存器地址
//        /// </summary>
//        public ushort ModbusAddress { get; set; }

//        /// <summary>
//        /// 寄存器数据的小数位数
//        /// </summary>
//        public int DecimalPlaces { get; set; } = 0;

//        /// <summary>
//        /// 寄存器数据是否有符号
//        /// </summary>
//        public bool Signed { get; set; } = false;

//        /// <summary>
//        /// 寄存器的位索引
//        /// </summary>
//        public BitIndexEnum BitIndex { get; set; } = BitIndexEnum.Null;

//    }


//}

