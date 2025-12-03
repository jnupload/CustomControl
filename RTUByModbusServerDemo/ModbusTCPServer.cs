using System;
using System.Collections.Generic;
using System.Net;
using System.Reflection;
using System.Timers;
using CustomControl;

namespace ModbusServerDemo
{
    /// <summary>
    /// Modbus服务端类，允许多客户端访问
    /// </summary>
    public class ModbusTCPServer
    {
        /// <summary>
        /// 构造Modbus服务端类
        /// </summary>
        /// <param name="unitID">单元标识符</param>
        public ModbusTCPServer(byte unitID = 1, ushort modbusDataSize = 1000)
        {
            UnitID = unitID;
            Data = new ModbusData(modbusDataSize);
            ServerSocket = new ServerSocketAsync(IpeServer, 32, 2048);
            ServerSocket.ReceiveClientData += CheckData;
            CheckOnlineTimer.Interval = 4000;
            CheckOnlineTimer.Elapsed += CheckOnline;
            CheckOnlineTimer.Start();
        }

        /// <summary>
        /// 服务端公用的IP端口对象
        /// </summary>
        IPEndPoint IpeServer = new IPEndPoint(IPAddress.Any, 502);

        /// <summary>
        /// 服务端公用的ServerSocket
        /// </summary>
        ServerSocketAsync ServerSocket;

        /// <summary>
        /// 此服务端的Modbus ID
        /// </summary>
        public byte UnitID { get; set; } = 1;


        /// <summary>
        /// 此服务端的数据
        /// </summary>
        public ModbusData Data;

        /// <summary>
        /// 监听的客户端的在线状态
        /// </summary>
        public bool Online;

        /// <summary>
        /// 在线检测辅助位
        /// </summary>
        bool _Online;

        /// <summary>
        /// 在线检测定时器
        /// </summary>
        Timer CheckOnlineTimer = new Timer();

        public event Action<byte[]> RevMsg;
        public event Action<byte[]> SendMsg;

        /// <summary>
        /// 在线检测
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        void CheckOnline(object sender, ElapsedEventArgs e)
        {
            Online = _Online;
            _Online = false;
        }

        /// <summary>
        /// 校验接收的字节
        /// </summary>
        /// <param name="token">SocketSever连接信息标识</param>
        /// <param name="buffer">接收缓存</param>
        void CheckData(ServerUserToken token, List<byte> buffer)
        {
            while (buffer.Count >= 8)
            {
                //单条消息字节数
                int count = 0;

                if (buffer[1] == 0x01 || buffer[1] == 0x02
                         || buffer[1] == 0x03 || buffer[1] == 0x04
                         || buffer[1] == 0x05 || buffer[1] == 0x06)
                {
                    count = 8;
                }
                else if (buffer[1] == 0x0F || buffer[1] == 0x10)
                {
                    count = buffer[6] + 9;
                }
                else
                {
                    //校验错误
                    buffer.Clear();
                    return;
                }

                //长度不足
                if (buffer.Count < count)
                {
                    //buffer.Clear();
                    break;
                }

                byte[] crc = Checksum.CRC16_Modbus(buffer, 0, count - 2);
                if (crc[0] == buffer[count - 2] && crc[1] == buffer[count - 1])
                {
                    //校验通过
                    AnalysisData(token, buffer.GetRange(0, count).ToArray());
                    buffer.RemoveRange(0, count);
                }
                else
                {
                    //校验错误
                    buffer.Clear();
                    return;
                }
            }
        }

        /// <summary>
        /// 解析数据，并向每个服务端对象分发数据
        /// </summary>
        /// <param name="token"></param>
        /// <param name="rev"></param>
        void AnalysisData(ServerUserToken token, byte[] rev)
        {
            //判断通信消息中的目标服务端ID
            if (rev[0] != UnitID) return;

            RevMsg?.Invoke(rev);

            _Online = true;

            int address = (rev[2] << 8) + rev[3];//寄存器地址
            int count;//寄存器数量
            byte[] response = null;//返回数组
            int len;//返回数组长度

            if (rev[1] == 0x01 || rev[1] == 0x02)
            {
                //读单个或多个0x或1x线圈

                count = (rev[4] << 8) + rev[5];

                bool[] temp = new bool[count];

                if (rev[1] == 0x01)
                {
                    if (address + count - 1 >= Data._0x.Length) return;
                    Array.Copy(Data._0x, address, temp, 0, count);
                }
                else
                {
                    if (address + count - 1 >= Data._1x.Length) return;
                    Array.Copy(Data._1x, address, temp, 0, count);
                }

                int dataNum = count / 8;//返回的数据字节数
                if (count % 8 > 0) dataNum += 1;
                len = dataNum + 5;

                response = new byte[len];
                Array.Copy(rev, 0, response, 0, 2);
                response[2] = (byte)dataNum;

                ByteManager[] byteManager = new ByteManager[dataNum];
                for (int i = 0; i < byteManager.Length; i++)
                {
                    byteManager[i] = new ByteManager();
                    for (int j = 0; j < 8; j++)
                    {
                        if (i * 8 + j >= count) break;
                        byteManager[i].Bit[j] = temp[i * 8 + j];
                    }

                    response[3 + i] = byteManager[i].Byte;
                }

                byte[] crc = Checksum.CRC16_Modbus(response, 0, len - 2);
                response[len - 2] = crc[0];
                response[len - 1] = crc[1];

            }
            else if (rev[1] == 0x03 || rev[1] == 0x04)
            {
                //读单个或多个3x或4x寄存器

                count = (rev[4] << 8) + rev[5];

                ushort[] temp = new ushort[count];

                if (rev[1] == 0x03)
                {
                    if (address + count - 1 >= Data._4x.Length) return;
                    Array.Copy(Data._4x, address, temp, 0, count);
                }
                else
                {
                    if (address + count - 1 >= Data._3x.Length) return;
                    Array.Copy(Data._3x, address, temp, 0, count);
                }

                int dataNum = count * 2;//返回的数据字节数
                len = dataNum + 5;

                response = new byte[len];
                Array.Copy(rev, 0, response, 0, 2);
                response[2] = (byte)dataNum;

                for (int i = 0; i < count; i++)
                {
                    response[i * 2 + 3] = (byte)(temp[i] >> 8);
                    response[i * 2 + 4] = (byte)temp[i];
                }

                byte[] crc = Checksum.CRC16_Modbus(response, 0, len - 2);
                response[len - 2] = crc[0];
                response[len - 1] = crc[1];
            }
            else if (rev[1] == 0x05 || rev[1] == 0x06)
            {
                //写单个0x或4x寄存器响应
                int value = (rev[4] << 8) + rev[5];

                if (rev[1] == 0x05)
                {
                    if (address >= Data._0x.Length) return;
                    if (value == 0) Data._0x[address] = false;
                    else if (value == 0xFF00) Data._0x[address] = true;
                }
                else
                {
                    if (address >= Data._4x.Length) return;
                    Data._4x[address] = (ushort)value;
                }

                response = new byte[8];
                Array.Copy(rev, 0, response, 0, 8);
            }
            else if (rev[1] == 0x0F || rev[1] == 0x10)
            {
                //写多个0x或4x寄存器响应

                count = (rev[4] << 8) + rev[5];
                int dataNum = rev[6];

                response = new byte[8];
                Array.Copy(rev, 0, response, 0, 6);
                byte[] crc = Checksum.CRC16_Modbus(response, 0, 6);
                response[6] = crc[0];
                response[7] = crc[1];

                if (rev[1] == 0x0F)
                {
                    if (dataNum * 8 < count)
                    {
                        //接收到的命令错误
                        ServerSocket.SendMessage(token, response);
                        return;
                    }

                    ByteManager[] byteManager = new ByteManager[dataNum];
                    for (int i = 0; i < dataNum; i++)
                    {
                        byteManager[i] = new ByteManager();
                        byteManager[i].Byte = rev[7 + i];
                    }

                    for (int i = 0; i < count; i++)
                    {
                        if (address + i >= Data._0x.Length) break;
                        Data._0x[address + i] = byteManager[i / 8].Bit[i % 8];
                    }

                }
                else
                {
                    if (dataNum != count * 2)
                    {
                        //接收到的命令错误
                        ServerSocket.SendMessage(token, response);
                        return;
                    }

                    for (int i = 0; i < count; i++)
                    {
                        if (address + i >= Data._4x.Length) break;
                        Data._4x[address + i] = (ushort)((rev[i * 2 + 7] << 8) + rev[i * 2 + 8]);
                    }
                }

            }

            //返回数据
            ServerSocket.SendMessage(token, response);
            SendMsg?.Invoke(response);
        }


        /// <summary>
        /// 获取已读取的字或状态的值
        /// </summary>
        /// <param name="modbusAddress"></param>
        /// <returns></returns>
        public ushort Get(ModbusRegisterType registerType, ushort modbusAddress)
        {
            if (Data is null)
                return 0;

            if (modbusAddress >= Data[registerType].Length)
                return 0;

            if (registerType == ModbusRegisterType._0x || registerType == ModbusRegisterType._1x)
            {
                if ((bool)Data[registerType].GetValue(modbusAddress))
                {
                    return 0xFF00;
                }
            }
            else if (registerType == ModbusRegisterType._3x || registerType == ModbusRegisterType._4x)
            {
                return (ushort)Data[registerType].GetValue(modbusAddress);
            }

            return 0;
        }

        public void Set(ModbusRegisterType registerType, ushort modbusAddress, ushort value)
        {
            if (Data is null)
                return;

            if (modbusAddress >= Data[registerType].Length)
                return;

            if (registerType == ModbusRegisterType._0x || registerType == ModbusRegisterType._1x)
            {
                Data[registerType].SetValue(value == 0 ? false : true, modbusAddress);
            }
            else if (registerType == ModbusRegisterType._3x || registerType == ModbusRegisterType._4x)
            {
                Data[registerType].SetValue(value, modbusAddress);
            }
        }
    }
}
