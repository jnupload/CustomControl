using System;

namespace CustomControl
{
    public class ByteManager
    {
        public ByteManager()
        {
            Byte = 0;
        }

        public byte Byte
        {
            get { return BitArrayToByte(Bit); }
            set
            {
                Bit = ByteToBitArray(value);
            }
        }
        public bool[] Bit;

        /// <summary>
        /// 自定义索引器
        /// </summary>
        /// <param name="bitIndex">bit索引</param>
        /// <returns></returns>
        public bool this[int bitIndex]
        {
            get
            {
                return Bit[bitIndex];
            }
            set
            {
                Bit[bitIndex] = value;
            }
        }

        /// <summary>
        /// 字节转换成位数组
        /// </summary>
        private bool[] ByteToBitArray(byte Byte)
        {
            bool[] arrayTemp = new bool[8];
            for (int i = 0; i <= 7; i++)
            {
                arrayTemp[i] = ((Byte >> i) & 0x01) == 0x01;
            }
            return arrayTemp;
        }

        /// <summary>
        /// 位数组转换成字节
        /// </summary>
        private byte BitArrayToByte(bool[] bitArray)
        {
            byte byteTemp = 0;
            for (int i = 0; i <= 7; i++)
            {
                if (bitArray[i] == true)
                {
                    byteTemp += (byte)Math.Pow(2, i);
                }
            }
            return byteTemp;
        }
    }
}
