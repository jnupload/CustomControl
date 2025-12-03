using System.Collections.Generic;

namespace CustomControl
{
    public class Checksum
    {
        public static byte[] CRC16_Modbus(byte[] array, int index, int length)
        {
            ushort CrcReg = 0xFFFF;

            for (int i = index; i < length; i++)
            {
                CrcReg = (ushort)(CrcReg ^ (ushort)array[i]);
                for (int j = 0; j < 8; j++)
                {
                    if ((CrcReg & (ushort)0x0001) == 0x01)
                    {
                        CrcReg = (ushort)(CrcReg >> 1);
                        CrcReg = (ushort)(CrcReg ^ 0xA001);
                    }
                    else
                    {
                        CrcReg = (ushort)(CrcReg >> 1);
                    }
                }
            }
            byte[] CRC = new byte[2];
            CRC[0] = (byte)CrcReg;
            CRC[1] = (byte)(CrcReg >> 8);
            return CRC;
        }

        public static byte[] CRC16_Modbus(List<byte> array, int index, int length)
        {
            ushort CrcReg = 0xFFFF;

            for (int i = index; i < length; i++)
            {
                CrcReg = (ushort)(CrcReg ^ (ushort)array[i]);
                for (int j = 0; j < 8; j++)
                {
                    if ((CrcReg & (ushort)0x0001) == 0x01)
                    {
                        CrcReg = (ushort)(CrcReg >> 1);
                        CrcReg = (ushort)(CrcReg ^ 0xA001);
                    }
                    else
                    {
                        CrcReg = (ushort)(CrcReg >> 1);
                    }
                }
            }
            byte[] CRC = new byte[2];
            CRC[0] = (byte)CrcReg;
            CRC[1] = (byte)(CrcReg >> 8);
            return CRC;
        }
    }
}
