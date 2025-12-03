namespace CustomControl
{
    public static class Numeric
    {
        public static decimal DecimalParse(string str, decimal defaultValue = 0)
        {
            if (decimal.TryParse(str, out decimal temp))
            {
                return temp;
            }
            else
            {
                return defaultValue;
            }
        }
        public static int IntParse(string str, int defaultValue = 0)
        {
            if (int.TryParse(str, out int temp))
            {
                return temp;
            }
            else
            {
                return defaultValue;
            }
        }
        public static double DoubleParse(string str, double defaultValue = 0)
        {
            if (double.TryParse(str, out double temp))
            {
                return temp;
            }
            else
            {
                return defaultValue;
            }
        }
        public static ushort UshortParse(string str, ushort defaultValue = 0)
        {
            if (ushort.TryParse(str, out ushort temp))
            {
                return temp;
            }
            else
            {
                return defaultValue;
            }
        }
        public static bool BoolParse(string str, bool defaultValue = false)
        {
            if (bool.TryParse(str, out bool temp))
            {
                return temp;
            }
            else
            {
                return defaultValue;
            }
        }
    }
}
