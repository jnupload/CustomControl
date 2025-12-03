using System.ComponentModel;
using System.Diagnostics;

namespace CustomControl
{
    public class EnvironmentCheck
    {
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
                else if (Process.GetCurrentProcess().ProcessName == "WpfSurface")
                {
                    returnFlag = true;
                }
                //#endif

                return returnFlag;
            }
        }
    }
}
