using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CustomControl
{
    public static class UniversalToolsA
    {
        static UniversalToolsA()
        {
            if (!IsDesignMode)
            {
                UniversalTimer = new Timer();
                UniversalTimer.Interval = 64;
                UniversalTimer.Start();
            }
        }

        public static Timer UniversalTimer;

        public static BindingFlags BindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        public static bool IsDesignMode
        {
            get
            {
                bool returnFlag = false;

                //#if DEBUG
                if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                {
                    returnFlag = true;
                }
                else if (Process.GetCurrentProcess().ProcessName == "devenv")
                {
                    returnFlag = true;
                }
                //#endif

                return returnFlag;
            }
        }
    }
}
