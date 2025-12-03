using System;

namespace CustomControl
{
    /// <summary>
    /// Modbus数据类，索引从0开始
    /// </summary>
    public class ModbusData
    {
        public ModbusData() : this(65536)
        {
        }

        public ModbusData(int size)
        {
            if (size > 65536)
            {
                size = 65536;
            }
            else if (size < 0)
            {
                size = 0;
            }

            _0x = new bool[size];
            _1x = new bool[size];
            _3x = new ushort[size];
            _4x = new ushort[size];
            Size = size;
        }

        public void Resize(int newSize)
        {
            if (newSize > 65536)
            {
                newSize = 65536;
            }
            else if (newSize < 0)
            {
                newSize = 0;
            }

            if (newSize == Size)
            {
                return;
            }

            int limit = newSize > Size ? Size : newSize;
            var old0x = _0x;
            var old1x = _1x;
            var old3x = _3x;
            var old4x = _4x;
            _0x = new bool[newSize];
            _1x = new bool[newSize];
            _3x = new ushort[newSize];
            _4x = new ushort[newSize];
            Array.Copy(old0x, _0x, limit);
            Array.Copy(old1x, _1x, limit);
            Array.Copy(old3x, _3x, limit);
            Array.Copy(old4x, _4x, limit);

            Size = newSize;
        }

        public Array this[ModbusRegisterType registerType]
        {
            get
            {
                switch (registerType)
                {
                    case ModbusRegisterType._0x: return _0x;
                    case ModbusRegisterType._1x: return _1x;
                    case ModbusRegisterType._3x: return _3x;
                    case ModbusRegisterType._4x: return _4x;
                    default: return null;
                }
            }
        }

        public int Size { get; private set; }

        /// <summary>
        /// 索引从0开始
        /// </summary>
        public bool[] _0x;

        /// <summary>
        /// 索引从0开始
        /// </summary>
        public bool[] _1x;

        /// <summary>
        /// 索引从0开始
        /// </summary>
        public ushort[] _3x;

        /// <summary>
        /// 索引从0开始
        /// </summary>
        public ushort[] _4x;

    }

    /// <summary>
    /// Modbus功能码枚举
    /// </summary>
    public enum ModbusFunctionCode
    {
        _01,
        _02,
        _03,
        _04,
        _05,
        _06,
        _0F,
        _10
    }

    /// <summary>
    /// Modbus寄存器类型枚举
    /// </summary>
    public enum ModbusRegisterType
    {
        _0x = 1, _1x = 2, _3x = 4, _4x = 3
    }

    /// <summary>
    /// Modbus数据类型枚举
    /// </summary>
    public enum ModbusDataType
    {
        UInt16,
        Int16,
        UInt32,
        Int32,
        Float,
        Bool
    }
}
