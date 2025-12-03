using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Reflection;
using System.Timers;

namespace CustomControl
{
    public class ModbusRTUSlave
    {
        public ModbusRTUSlave(byte slaveID)
        {
            this.SlaveID = slaveID;
            slavePort = new CustomSerialPort();
            slavePort.SendInterval = 0;
            slavePort.Timeout = 0;
            slavePort.ReceiveMessageSync += RevData;
            CheckOnlineTimer.Interval = 4000;
            CheckOnlineTimer.Elapsed += CheckOnline;
        }

        public ModbusRTUSlave(byte slaveID, object[] dataAcquire, ushort modbusDataSize = 1000)
            : this(slaveID)
        {
            ModbusDataSize = modbusDataSize;
            DataAcquire = dataAcquire;
        }

        /// <summary>
        /// 端口状态
        /// </summary>
        public bool IsOpen
        {
            get => slavePort == null ? false : slavePort.IsOpen;
        }

        /// <summary>
        /// 端口名
        /// </summary>
        public string PortName
        {
            get => slavePort == null ? null : slavePort.PortName;
        }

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
        /// Modbus数据
        /// </summary>
        public ModbusData Data;

        public ushort ModbusDataSize { get; set; } = 1000;

        /// <summary>
        /// 在线状态
        /// </summary>
        public bool Online;

        /// <summary>
        /// 在线检测辅助字段
        /// </summary>
        bool _Online;

        /// <summary>
        /// 从站ID
        /// </summary>
        public byte SlaveID { get; set; }

        /// <summary>
        /// 本Modbus连接关联的串口连接管理对象
        /// </summary>
        CustomSerialPort slavePort;

        /// <summary>
        /// 在线检测定时器
        /// </summary>
        Timer CheckOnlineTimer = new Timer();

        public event Action<byte[]> RevMsg;
        public event Action<byte[]> SendMsg;

        public bool Open(string portName,
            int baudRate = 9600,
            Parity parity = Parity.None,
            int dataBits = 8,
            StopBits stopBits = StopBits.One,
            bool rtsEnable = true, bool dtrEnable = true)
        {
            if (portName == null)
                return false;

            if (slavePort.PortName == portName
                && slavePort.BaudRate == baudRate
                && slavePort.Parity == parity
                && slavePort.DataBits == dataBits
                && slavePort.StopBits == stopBits
                && slavePort.IsOpen)
                return true;


            if (Data is null)
            {
                Data = new ModbusData(ModbusDataSize);
            }
            else if (Data.Size != ModbusDataSize)
            {
                Data.Resize(ModbusDataSize);
            }


            slavePort.Close();
            CheckOnlineTimer.Stop();
            System.Threading.Thread.Sleep(300);

            slavePort.PortName = portName;
            slavePort.BaudRate = baudRate;
            slavePort.Parity = parity;
            slavePort.DataBits = dataBits;
            slavePort.StopBits = stopBits;
            slavePort.DtrEnable = dtrEnable;
            slavePort.RtsEnable = rtsEnable;

            try
            {
                slavePort.Open();
            }
            catch (Exception)
            {
                return false;
            }

            CheckOnlineTimer.Start();
            return true;
        }

        /// <summary>
        /// 关闭端口连接
        /// </summary>
        public void ClosePort()
        {
            CheckOnlineTimer.Stop();
            slavePort.Close();
        }

        /// <summary>
        /// 清理发送缓存
        /// </summary>
        public void Clear()
        {
            slavePort.ClearAll();
        }

        /// <summary>
        /// 接收数据
        /// </summary>
        /// <param name="serialPort">事件发送的串口</param>
        /// <param name="receiveMessage">接收的信息</param>
        private void RevData(CustomSerialPort serialPort, ReceiveMessageEventArgs receiveMessage)
        {
            byte[] buffer = receiveMessage.ReceiveBytes;
            CheckData(buffer);
        }

        /// <summary>
        /// 校验接收字节
        /// </summary>
        void CheckData(byte[] buffer)
        {
            //从站接收最短的消息长度为8
            if (buffer.Length < 8)
                return;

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
                return;
            }

            //长度不足
            if (buffer.Length < count)
                return;

            byte[] readBuffer = new byte[count];
            Array.Copy(buffer, readBuffer, count);

            byte[] _buffer = new byte[buffer.Length - count];
            Array.Copy(buffer, count, _buffer, 0, buffer.Length - count);

            byte[] crc = Checksum.CRC16_Modbus(readBuffer, 0, count - 2);
            if (crc[0] == readBuffer[count - 2] && crc[1] == readBuffer[count - 1])
            {
                //校验通过
                AnalysisData(readBuffer);
                CheckData(_buffer);
            }
            else
            {
                //校验错误
                return;
            }
        }

        /// <summary>
        /// 分析接收的数据
        /// </summary>
        /// <param name="rev">接收的byte[]集合</param>
        void AnalysisData(byte[] rev)
        {
            if (rev[0] != SlaveID) return;//从站地址不符合则跳过此条消息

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

                    UpdateValue(ModbusRegisterType._0x, (ushort)address);
                }
                else
                {
                    if (address >= Data._4x.Length) return;
                    Data._4x[address] = (ushort)value;

                    UpdateValue(ModbusRegisterType._4x, (ushort)address);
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
                        slavePort.Send(response);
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

                        UpdateValue(ModbusRegisterType._0x, (ushort)address);
                    }

                }
                else
                {
                    if (dataNum != count * 2)
                    {
                        //接收到的命令错误
                        slavePort.Send(response);
                        return;
                    }

                    for (int i = 0; i < count; i++)
                    {
                        if (address + i >= Data._4x.Length) break;
                        Data._4x[address + i] = (ushort)((rev[i * 2 + 7] << 8) + rev[i * 2 + 8]);

                        UpdateValue(ModbusRegisterType._4x, (ushort)address);
                    }
                }

            }

            slavePort.Send(response);
            SendMsg?.Invoke(response);
        }

        /// <summary>
        /// 在线检测
        /// </summary>
        private void CheckOnline(object sender, EventArgs e)
        {
            Online = _Online;
            _Online = false;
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
