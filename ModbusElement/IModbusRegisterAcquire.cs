using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModbusControl
{
    public interface IModbusRegisterAcquire : IModbusAcquire
    {
        byte DecimalPlaces { get; set; }
    }
}
