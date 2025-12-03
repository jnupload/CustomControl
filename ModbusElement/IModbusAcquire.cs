using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CustomControl;

namespace ModbusControl
{
    public interface IModbusAcquire
    {
        ModbusRegisterType RegisterType { get; set; }

        ModbusDataType DataType { get; set; }

        ushort ModbusAddress { get; set; }
    }

}
