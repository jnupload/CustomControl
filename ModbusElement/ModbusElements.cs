using CustomControl;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModbusControl
{
    internal class ModbusElements
    {
        internal byte Id;
        internal ModbusRegisterType RegisterType;
        internal ushort Address;
        internal ModbusDataType DataType;
        internal Action<object> SetValueAction;
    }
}
