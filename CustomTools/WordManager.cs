using System;

namespace CustomControl
{
    /// <summary>
    /// 用于读写Word中的Bit
    /// </summary>
    public class WordManager
    {
        public WordManager()
        {
            Word = 0;
        }

        public ushort Word
        {
            get { return BitArrayToWord(Bit); }
            set
            {
                Bit = WordToBitArray(value);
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
        /// 字转换成位数组
        /// </summary>
        private bool[] WordToBitArray(ushort word)
        {
            bool[] arrayTemp = new bool[16];
            for (int i = 0; i <= 15; i++)
            {
                if (((word >> i) & 0x01) == 0x01)
                {
                    arrayTemp[i] = true;
                }
                else
                {
                    arrayTemp[i] = false;
                }
            }
            return arrayTemp;
        }

        /// <summary>
        /// 位数组转换成字
        /// </summary>
        private ushort BitArrayToWord(bool[] bitArray)
        {
            ushort wordTemp = 0;
            for (int i = 0; i <= 15; i++)
            {
                if (bitArray[i] == true)
                {
                    wordTemp += (ushort)Math.Pow(2, i);
                }
            }
            return wordTemp;
        }

    }
}
