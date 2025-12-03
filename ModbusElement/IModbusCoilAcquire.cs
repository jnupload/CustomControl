using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CustomControl;

namespace ModbusControl
{
    public interface IModbusCoilAcquire : IModbusAcquire
    {
        BitIndexEnum? BitIndex { get; set; }
    }
}
