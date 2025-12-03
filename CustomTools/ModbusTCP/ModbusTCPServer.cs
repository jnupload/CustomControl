using System;
using System.Collections.Generic;
using System.Net;
using System.Reflection;
using System.Timers;

namespace CustomControl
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

        public ModbusTCPServer(object[] dataAcquire, byte unitID = 1, ushort modbusDataSize = 1000)
            : this(unitID, modbusDataSize)
        {
            DataAcquire = dataAcquire;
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
        /// MODBUS特性标注解析
        /// </summary>
        public object[] DataAcquire
        {
            get => dataAcquire;
            set
            {
                if (value is null)
                    return;
                dataAcquire = value;

                MemberAddressAcquire(dataAcquire);
            }
        }
        private object[] dataAcquire;

        public void MemberAddressAcquire(object[] objects)
        {
            ClearAction();

            foreach (var obj in objects)
            {
                //私有反射标记
                BindingFlags bindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                //获取所有成员
                MemberInfo[] memberInfos = obj.GetType().GetMembers(bindingFlags);

                //遍历每一个成员
                foreach (MemberInfo memberInfo in memberInfos)
                {
                    var attribute = Attribute.GetCustomAttribute(memberInfo, typeof(ModbusAttribute)) as ModbusAttribute;
                    if (attribute is null)
                        continue;

                    Type variableType;
                    Action<object, object> setValue;
                    if (memberInfo.MemberType == MemberTypes.Field)
                    {
                        FieldInfo fieldInfo = (FieldInfo)memberInfo;
                        variableType = fieldInfo.FieldType;
                        setValue = fieldInfo.SetValue;
                    }
                    else if (memberInfo.MemberType == MemberTypes.Property)
                    {
                        PropertyInfo propertyInfo = (PropertyInfo)memberInfo;
                        variableType = propertyInfo.PropertyType;
                        setValue = propertyInfo.SetValue;
                    }
                    else
                    {
                        continue;
                    }

                    //valueProvide预设输入参数类型为Bool、UInt16或Int32
                    Func<object, object> valueProvide = null;

                    if (attribute.RegisterType == ModbusRegisterType._0x || attribute.RegisterType == ModbusRegisterType._1x)
                    {
                        if (variableType == typeof(bool))
                        {
                            valueProvide = o => o;
                        }
                        else if (variableType == typeof(byte)
                              || variableType == typeof(ushort)
                              || variableType == typeof(uint)
                              || variableType == typeof(ulong))
                        {
                            valueProvide = o => Convert.ToByte(o);
                        }
                        else if (variableType == typeof(sbyte)
                              || variableType == typeof(short)
                              || variableType == typeof(int)
                              || variableType == typeof(long)
                              || variableType == typeof(float)
                              || variableType == typeof(double))
                        {
                            valueProvide = o => Convert.ToSByte(o);
                        }
                        else if (variableType == typeof(decimal))
                        {
                            valueProvide = o => Convert.ToDecimal(o);
                        }
                    }
                    else if (attribute.RegisterType == ModbusRegisterType._3x || attribute.RegisterType == ModbusRegisterType._4x)
                    {
                        if (attribute.DataType == ModbusDataType.Bool)
                        {
                            int bitIndex = (int)attribute.BitIndex;

                            if (variableType == typeof(bool))
                            {
                                valueProvide = o => Convert.ToUInt16(o).GetBit(bitIndex);
                            }
                            else if (variableType == typeof(byte)
                                  || variableType == typeof(ushort)
                                  || variableType == typeof(uint)
                                  || variableType == typeof(ulong))
                            {
                                valueProvide = o => Convert.ToByte(Convert.ToUInt16(o).GetBit(bitIndex));
                            }
                            else if (variableType == typeof(sbyte)
                                  || variableType == typeof(short)
                                  || variableType == typeof(int)
                                  || variableType == typeof(long)
                                  || variableType == typeof(float)
                                  || variableType == typeof(double))
                            {
                                valueProvide = o => Convert.ToSByte(Convert.ToUInt16(o).GetBit(bitIndex));
                            }
                            else if (variableType == typeof(decimal))
                            {
                                valueProvide = o => Convert.ToDecimal(Convert.ToUInt16(o).GetBit(bitIndex));
                            }
                        }
                        else if (attribute.DataType == ModbusDataType.UInt16)
                        {
                            if (variableType == typeof(ushort)
                             || variableType == typeof(uint)
                             || variableType == typeof(int)
                             || variableType == typeof(ulong)
                             || variableType == typeof(long))
                            {
                                valueProvide = o => o;
                            }
                            else if (variableType == typeof(decimal))
                            {
                                valueProvide = o => (decimal)((ushort)o / Math.Pow(10, attribute.DecimalPlaces));
                            }
                            else if (variableType == typeof(float))
                            {
                                valueProvide = o => (float)((ushort)o / Math.Pow(10, attribute.DecimalPlaces));
                            }
                            else if (variableType == typeof(double))
                            {
                                valueProvide = o => (ushort)o / Math.Pow(10, attribute.DecimalPlaces);
                            }
                        }
                        else if (attribute.DataType == ModbusDataType.Int16)
                        {
                            if (variableType == typeof(short)
                             || variableType == typeof(int)
                             || variableType == typeof(long))
                            {
                                valueProvide = o => (short)(ushort)o;
                            }
                            else if (variableType == typeof(decimal))
                            {
                                valueProvide = o => (decimal)((short)(ushort)o / Math.Pow(10, attribute.DecimalPlaces));
                            }
                            else if (variableType == typeof(float))
                            {
                                valueProvide = o => (float)((short)(ushort)o / Math.Pow(10, attribute.DecimalPlaces));
                            }
                            else if (variableType == typeof(double))
                            {
                                valueProvide = o => (short)(ushort)o / Math.Pow(10, attribute.DecimalPlaces);
                            }
                        }
                        else if (attribute.DataType == ModbusDataType.UInt32)
                        {
                            if (variableType == typeof(uint)
                             || variableType == typeof(ulong)
                             || variableType == typeof(long))
                            {
                                valueProvide = o => (uint)(int)o;
                            }
                            else if (variableType == typeof(decimal))
                            {
                                valueProvide = o => (decimal)((uint)(int)o / Math.Pow(10, attribute.DecimalPlaces));
                            }
                            else if (variableType == typeof(float))
                            {
                                valueProvide = o => (float)((uint)(int)o / Math.Pow(10, attribute.DecimalPlaces));
                            }
                            else if (variableType == typeof(double))
                            {
                                valueProvide = o => (uint)(int)o / Math.Pow(10, attribute.DecimalPlaces);
                            }
                        }
                        else if (attribute.DataType == ModbusDataType.Int32)
                        {
                            if (variableType == typeof(int)
                             || variableType == typeof(long))
                            {
                                valueProvide = o => o;
                            }
                            else if (variableType == typeof(decimal))
                            {
                                valueProvide = o => (decimal)((int)o / Math.Pow(10, attribute.DecimalPlaces));
                            }
                            else if (variableType == typeof(float))
                            {
                                valueProvide = o => (float)((int)o / Math.Pow(10, attribute.DecimalPlaces));
                            }
                            else if (variableType == typeof(double))
                            {
                                valueProvide = o => (int)o / Math.Pow(10, attribute.DecimalPlaces);
                            }
                        }
                        else if (attribute.DataType == ModbusDataType.Float)
                        {
                            if (variableType == typeof(float)
                             || variableType == typeof(double))
                            {
                                valueProvide = o => (float)o;
                            }
                            else if (variableType == typeof(decimal))
                            {
                                valueProvide = o => (decimal)(float)o;
                            }
                        }
                    }

                    if (valueProvide is not null)
                    {
                        //action预设输入参数类型为Bool、UInt16或Int32
                        Action<object> action = (o) =>
                        {
                            setValue(obj, valueProvide(o));
                        };
                        RegisterAction(attribute.RegisterType, attribute.ModbusAddress, attribute.DataType, action);
                    }
                }
            }
        }

        /// <summary>
        /// 注册地址映射
        /// </summary>
        private Dictionary<ModbusRegisterType, Dictionary<ushort, Dictionary<ModbusDataType, Action<object>>>> Registers = new()
        {
            {ModbusRegisterType._0x,new() },
            {ModbusRegisterType._1x,new() },
            {ModbusRegisterType._3x,new() },
            {ModbusRegisterType._4x,new() }
        };

        public void RegisterAction(ModbusRegisterType registerType, ushort address, ModbusDataType dataType, Action<object> setValueAction)
        {
            if (dataType == ModbusDataType.UInt32 || dataType == ModbusDataType.Int32 || dataType == ModbusDataType.Float)
            {
                address += 1;
            }

            if (address >= Data[registerType].Length)
                return;

            if (Registers[registerType].ContainsKey(address))
            {
                if (Registers[registerType][address].ContainsKey(dataType))
                {
                    Registers[registerType][address][dataType] += setValueAction;
                }
                else
                {
                    Registers[registerType][address].Add(dataType, setValueAction);
                }
            }
            else
            {
                Registers[registerType].Add(address, new() { { dataType, setValueAction } });
            }
        }

        public void ClearAction()
        {
            foreach (var v in Registers)
            {
                foreach (var _v2 in v.Value)
                {
                    _v2.Value.Clear();
                }
                v.Value.Clear();
            }
        }

        private void UpdateValue(ModbusRegisterType registerType, ushort address)
        {
            if (Registers[registerType].ContainsKey(address))
            {
                foreach (var dataType in Registers[registerType][address])
                {
                    if (dataType.Key == ModbusDataType.UInt16 || dataType.Key == ModbusDataType.Int16 || dataType.Key == ModbusDataType.Bool)
                    {
                        Registers[registerType][address][dataType.Key](Data[registerType].GetValue(address));
                    }
                    else if (dataType.Key == ModbusDataType.UInt32 || dataType.Key == ModbusDataType.Int32)
                    {
                        Registers[registerType][address][dataType.Key]((((ushort)Data[registerType].GetValue(address - 1)) << 16) + (ushort)Data[registerType].GetValue(address));
                    }
                    else if (dataType.Key == ModbusDataType.Float)
                    {
                        ushort highWord = (ushort)Data[registerType].GetValue(address - 1);
                        ushort lowWord = (ushort)Data[registerType].GetValue(address);
                        byte[] byteTemp = { (byte)(highWord >> 8), (byte)highWord, (byte)(lowWord >> 8), (byte)lowWord };
                        Registers[registerType][address][dataType.Key](BitConverter.ToSingle(byteTemp, 0));
                    }
                }
            }
        }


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
            while (buffer.Count >= 12)
            {
                //通信类型描述字节错误
                if (buffer[2] != 0 || buffer[3] != 0)
                {
                    buffer.Clear();
                    break;
                }

                //站地址错误
                if (buffer[6] == 0 || buffer[6] > 127)
                {
                    buffer.Clear();
                    break;
                }

                //功能码错误
                if (buffer[7] != 0x01 && buffer[7] != 0x02
                    && buffer[7] != 0x03 && buffer[7] != 0x04
                    && buffer[7] != 0x05 && buffer[7] != 0x06
                    && buffer[7] != 0x0F && buffer[7] != 0x10)
                {
                    buffer.Clear();
                    break;
                }

                //通信字节长度
                int len = (buffer[4] << 8) + buffer[5];
                //单条报文总长度
                int total = len + 6;

                //通信字节最小长度错误
                if (len < 6)
                {
                    buffer.Clear();
                    break;
                }

                //总长度不足
                if (buffer.Count < total)
                {
                    //如果采用长度不足继续接收，错误消息将会影响到后面的消息，故不使用
                    buffer.Clear();
                    break;
                }

                if (buffer[7] == 0x0F || buffer[7] == 0x10)
                {
                    //批量写入功能，区别于单个写入，如果总长度不够，校验不通过
                    if (buffer.Count < 14)
                    {
                        buffer.Clear();
                        break;
                    }

                    //批量写入功能，数据字节数为0时，校验不通过
                    if (buffer[12] == 0)
                    {
                        buffer.Clear();
                        break;
                    }

                    //批量写入功能，数据字节加上7个字节(站地址，功能码，起始地址，寄存器数量，数据字节数描述字节)
                    //与通信字节数不等时，校验不通过
                    if (len != buffer[12] + 7)
                    {
                        buffer.Clear();
                        break;
                    }
                }

                byte[] recv = buffer.GetRange(0, total).ToArray();
                AnalysisData(token, recv);

                //移除处理过的元素
                buffer.RemoveRange(0, total);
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
            if (rev[6] != UnitID) return;

            RevMsg?.Invoke(rev);

            _Online = true;

            //返回数据
            byte[] response = null;
            //返回数据的长度
            int len = 0;

            if (rev[7] == 0x01 || rev[7] == 0x02)//读单个或多个线圈0x或1x
            {
                int address = (rev[8] << 8) + rev[9];
                int count = (rev[10] << 8) + rev[11];
                bool[] temp = new bool[count];

                if (rev[7] == 0x01)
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
                len = dataNum + 9;
                int byteNum = len - 6;//返回的除MBA头之外的通信字节数

                response = new byte[len];
                Array.Copy(rev, 0, response, 0, 8);

                response[4] = (byte)(byteNum >> 8);
                response[5] = (byte)byteNum;

                response[8] = (byte)dataNum;

                ByteManager[] byteManager = new ByteManager[dataNum];
                for (int i = 0; i < byteManager.Length; i++)
                {
                    byteManager[i] = new ByteManager();
                    for (int j = 0; j < 8; j++)
                    {
                        if (i * 8 + j >= count) break;
                        byteManager[i].Bit[j] = temp[i * 8 + j];
                    }

                    response[9 + i] = byteManager[i].Byte;
                }

            }
            else if (rev[7] == 0x03 || rev[7] == 0x04)
            {
                int address = (rev[8] << 8) + rev[9];
                int count = (rev[10] << 8) + rev[11];
                ushort[] temp = new ushort[count];

                if (rev[7] == 0x03)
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
                len = dataNum + 9;
                int byteNum = len - 6;//返回的除MBA头之外的通信字节数

                response = new byte[len];
                Array.Copy(rev, 0, response, 0, 8);

                response[4] = (byte)(byteNum >> 8);
                response[5] = (byte)byteNum;

                response[8] = (byte)dataNum;

                for (int i = 0; i < count; i++)
                {
                    response[i * 2 + 9] = (byte)(temp[i] >> 8);
                    response[i * 2 + 10] = (byte)temp[i];
                }

            }
            else if (rev[7] == 0x05 || rev[7] == 0x06)
            {
                int address = (rev[8] << 8) + rev[9];
                int value = (rev[10] << 8) + rev[11];

                if (rev[7] == 0x05)
                {
                    if (address >= Data._0x.Length) return;
                    if (value == 0) Data._0x[address] = false;
                    else if (value == 0xFF00) Data._0x[address] = true;

                    UpdateValue(ModbusRegisterType._0x, (ushort)address);
                }
                else
                {
                    if (address >= Data._4x.Length) return;
                    Data._4x[address] = (ushort)value;

                    UpdateValue(ModbusRegisterType._4x, (ushort)address);
                }

                response = new byte[12];
                Array.Copy(rev, 0, response, 0, 12);
            }
            else if (rev[7] == 0x0F || rev[7] == 0x10)
            {
                int startAddress = (rev[8] << 8) + rev[9];
                int count = (rev[10] << 8) + rev[11];
                int dataNum = rev[12];

                response = new byte[12];
                Array.Copy(rev, 0, response, 0, 12);
                response[4] = 0;
                response[5] = 6;

                if (rev[7] == 0x0F)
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
                        byteManager[i].Byte = rev[13 + i];
                    }

                    for (int i = 0; i < count; i++)
                    {
                        int address = startAddress + i;
                        if (address >= Data._0x.Length)
                            break;

                        Data._0x[address] = byteManager[i / 8].Bit[i % 8];

                        UpdateValue(ModbusRegisterType._0x, (ushort)address);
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
                        int address = startAddress + i;
                        if (address >= Data._4x.Length)
                            break;

                        Data._4x[address] = (ushort)((rev[i * 2 + 13] << 8) + rev[i * 2 + 14]);

                        UpdateValue(ModbusRegisterType._4x, (ushort)address);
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
