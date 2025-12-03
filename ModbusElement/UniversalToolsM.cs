using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ModbusControl
{
    public static class UniversalToolsM
    {
        static UniversalToolsM()
        {
            if (!CustomControl.EnvironmentCheck.IsDesignMode)
            {
                UniversalTimer = new Timer();
                UniversalTimer.Interval = 64;
                UniversalTimer.Start();
            }
        }

        public static Timer UniversalTimer;

        public static BindingFlags BindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    }
}
