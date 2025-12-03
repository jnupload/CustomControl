using System;

namespace CustomControl
{
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    public class ModbusAttribute : Attribute
    {
        /// <summary>
        /// 获取modbus数据
        /// </summary>
        /// <param name="modbusAddress">modbus寄存器地址，0~65535</param>
        public ModbusAttribute(ModbusRegisterType registerType, ushort modbusAddress)
        {
            RegisterType = registerType;
            ModbusAddress = modbusAddress;
            DataType = (registerType == ModbusRegisterType._0x || registerType == ModbusRegisterType._1x) ?
                 ModbusDataType.Bool : ModbusDataType.UInt16;
        }

        /// <summary>
        /// 获取modbus寄存器中的位数据
        /// </summary>
        /// <param name="modbusAddress">modbus寄存器地址，0~65535</param>
        /// <param name="bitIndex">位索引</param>
        public ModbusAttribute(ModbusRegisterType registerType, ushort modbusAddress, BitIndexEnum bitIndex)
        {
            RegisterType = registerType;
            ModbusAddress = modbusAddress;
            BitIndex = bitIndex;
            DataType = ModbusDataType.Bool;
        }

        /// <summary>
        /// 获取modbus寄存器数据
        /// </summary>
        /// <param name="modbusAddress">modbus寄存器地址，0~65535</param>
        /// <param name="decimalPlaces">小数位数</param>
        /// <param name="dataType">请求的数据类型</param>
        public ModbusAttribute(ModbusRegisterType registerType, ushort modbusAddress, int decimalPlaces = 0, ModbusDataType dataType = ModbusDataType.UInt16)
        {
            RegisterType = registerType;
            ModbusAddress = modbusAddress;
            DecimalPlaces = decimalPlaces;
            DataType = (registerType == ModbusRegisterType._0x || registerType == ModbusRegisterType._1x) ?
                 ModbusDataType.Bool : dataType;
        }

        /// <summary>
        /// 获取modbus寄存器数据
        /// </summary>
        /// <param name="modbusAddress">modbus寄存器地址，0~65535</param>
        /// <param name="dataType">请求的数据类型</param>
        /// <param name="decimalPlaces">小数位数</param>
        public ModbusAttribute(ModbusRegisterType registerType, ushort modbusAddress, ModbusDataType dataType = ModbusDataType.UInt16, int decimalPlaces = 0)
        {
            RegisterType = registerType;
            ModbusAddress = modbusAddress;
            DataType = (registerType == ModbusRegisterType._0x || registerType == ModbusRegisterType._1x) ?
                 ModbusDataType.Bool : dataType;
            DecimalPlaces = decimalPlaces;
        }

        /// <summary>
        /// 寄存器类型
        /// </summary>
        public ModbusRegisterType RegisterType { get; set; }

        /// <summary>
        /// modbus寄存器地址
        /// </summary>
        public ushort ModbusAddress { get; set; }

        /// <summary>
        /// 寄存器数据的小数位数
        /// </summary>
        public int DecimalPlaces { get; set; }

        /// <summary>
        /// 数据类型
        /// </summary>
        public ModbusDataType DataType { get; set; }

        /// <summary>
        /// 寄存器的位索引
        /// </summary>
        public BitIndexEnum BitIndex { get; set; }

    }
}
