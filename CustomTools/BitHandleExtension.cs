using System;

namespace CustomControl
{
    //需C#7.2以上版本，扩展方法使用了ref参数
    public static class BitHandleExtension
    {
        public static bool GetBit(this byte num, int bitIndex)
        {
            return ((num >> bitIndex) & 0x01) == 0x01;
        }

        public static bool GetBit(this short num, int bitIndex)
        {
            return ((num >> bitIndex) & 0x01) == 0x01;
        }

        public static bool GetBit(this ushort num, int bitIndex)
        {
            return ((num >> bitIndex) & 0x01) == 0x01;
        }

        public static bool GetBit(this int num, int bitIndex)
        {
            return ((num >> bitIndex) & 0x01) == 0x01;
        }

        public static bool GetBit(this uint num, int bitIndex)
        {
            return ((num >> bitIndex) & 0x01) == 0x01;
        }

        public static bool GetBit(this long num, int bitIndex)
        {
            return ((num >> bitIndex) & 0x01) == 0x01;
        }

        public static bool GetBit(this ulong num, int bitIndex)
        {
            return ((num >> bitIndex) & 0x01) == 0x01;
        }

        public static bool[] GetBits<T>(this T num, int startBitIndex, int count)
            where T : struct
        {
            int len = 0;
            Type t = typeof(T);
            if (t == typeof(byte)) { len = 8; }
            else if (t == typeof(short)) { len = 16; }
            else if (t == typeof(ushort)) { len = 16; }
            else if (t == typeof(int)) { len = 32; }
            else if (t == typeof(uint)) { len = 32; }
            else if (t == typeof(long)) { len = 64; }
            else if (t == typeof(ulong)) { len = 64; }
            else
            {
                return null;
            }

            if (len < startBitIndex + count - 1)
            {
                return null;
            }

            ulong u = (ulong)(object)num;
            bool[] b = new bool[count];
            for (int i = 0; i < count; i++)
            {
                b[i] = ((u >> (startBitIndex + i)) & 0x01) == 0x01;
            }
            return b;
        }

        public static T GetNum<T>(this bool[] b)
            where T : struct
        {
            int len = 0;
            Type t = typeof(T);
            if (t == typeof(byte)) { len = 8; }
            else if (t == typeof(short)) { len = 16; }
            else if (t == typeof(ushort)) { len = 16; }
            else if (t == typeof(int)) { len = 32; }
            else if (t == typeof(uint)) { len = 32; }
            else if (t == typeof(long)) { len = 64; }
            else if (t == typeof(ulong)) { len = 64; }
            else if (t == typeof(float)) { len = 64; }
            else if (t == typeof(double)) { len = 64; }
            else if (t == typeof(decimal)) { len = 64; }
            else
            {
                return default(T);
            }
            if (len > b.Length) return default(T);

            ulong u = 0;
            for (int i = 0; i < len; i++)
            {
                if (b[i])
                {
                    u += (ulong)Math.Pow(2, len - 1 - i);
                }
            }

            return (T)(object)u;
        }


        public static void SetBit(this ref byte num, int bitIndex, bool state)
        {
            if (state)
            {
                int tmp = 1 << bitIndex;
                num = (byte)(num | tmp);
            }
            else
            {
                int tmp = -2;
                for (int i = 0; i < bitIndex; i++)
                {
                    tmp = tmp << 1;
                    tmp += 1;
                }

                num = (byte)(num & tmp);
            }
        }

        public static void SetBit(this ref short num, int bitIndex, bool state)
        {
            if (state)
            {
                int tmp = 1 << bitIndex;
                num = (short)(num | tmp);
            }
            else
            {
                int tmp = -2;
                for (int i = 0; i < bitIndex; i++)
                {
                    tmp = tmp << 1;
                    tmp += 1;
                }

                num = (short)(num & tmp);
            }
        }

        public static void SetBit(this ref ushort num, int bitIndex, bool state)
        {
            if (state)
            {
                int tmp = 1 << bitIndex;
                num = (ushort)(num | tmp);
            }
            else
            {
                int tmp = -2;
                for (int i = 0; i < bitIndex; i++)
                {
                    tmp = tmp << 1;
                    tmp += 1;
                }

                num = (ushort)(num & tmp);
            }
        }

        public static void SetBit(this ref int num, int bitIndex, bool state)
        {
            if (state)
            {
                int tmp = 1 << bitIndex;
                num = num | tmp;
            }
            else
            {
                int tmp = -2;
                for (int i = 0; i < bitIndex; i++)
                {
                    tmp = tmp << 1;
                    tmp += 1;
                }

                num = num & tmp;
            }
        }

        public static void SetBit(this ref uint num, int bitIndex, bool state)
        {
            if (state)
            {
                uint tmp = 1u << bitIndex;
                num = num | tmp;
            }
            else
            {
                uint tmp = 0xFFFFFFFE;
                for (int i = 0; i < bitIndex; i++)
                {
                    tmp = tmp << 1;
                    tmp += 1;
                }

                num = num & tmp;
            }
        }

        public static void SetBit(this ref long num, int bitIndex, bool state)
        {
            if (state)
            {
                long tmp = 1 << bitIndex;
                num = num | tmp;
            }
            else
            {
                long tmp = -2;
                for (int i = 0; i < bitIndex; i++)
                {
                    tmp = tmp << 1;
                    tmp += 1;
                }

                num = num & tmp;
            }
        }

        public static void SetBit(this ref ulong num, int bitIndex, bool state)
        {
            if (state)
            {
                ulong tmp = 1UL << bitIndex;
                num = num | tmp;
            }
            else
            {
                long l = -2;
                ulong tmp = (ulong)l;
                for (int i = 0; i < bitIndex; i++)
                {
                    tmp = tmp << 1;
                    tmp += 1;
                }

                num = num & tmp;
            }
        }
    }
}
