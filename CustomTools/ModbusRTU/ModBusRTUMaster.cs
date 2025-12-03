using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Reflection;

namespace CustomControl
{
    public class ModbusRTUMaster : VariableLock
    {
        //CancellationTokenSource CTS;

        public ModbusRTUMaster()
        {
            masterPort = new CustomSerialPort();
            masterPort.AfterSend += AlreadySent;
            masterPort.ReceiveMessage += RevData;
            CheckOnlineTimer.Elapsed += CheckOnline;
        }

        public ModbusRTUMaster(Dictionary<byte, object[]> dataAcquires, bool isAutoCreatePolling = true)
            : this()
        {
            AutoCreatePolling = isAutoCreatePolling;
            DataAcquires = dataAcquires;
        }

        /// <summary>
        /// 是否自动创建轮询
        /// </summary>
        public bool AutoCreatePolling
        {
            get => _AutoCreatePolling;
            set
            {
                _AutoCreatePolling = value;
                if (!_AutoCreatePolling)
                {
                    this.ClearAll();
                }
            }
        }
        private bool _AutoCreatePolling = true;

        public int MaxPollingCount_UShort
        {
            get => maxPollingCount_UShort;
            set
            {
                if (value >= 1 && value <= 65535)
                {
                    maxPollingCount_UShort = value;
                }
            }
        }
        private int maxPollingCount_UShort = 64;

        public int MaxPollingCount_Bool
        {
            get => maxPollingCount_Bool;
            set
            {
                if (value >= 1 && value <= 65535)
                {
                    maxPollingCount_Bool = value;
                }
            }
        }
        private int maxPollingCount_Bool = 1024;

        public int MaxIntervalWhileOverCount_UShort
        {
            get => maxIntervalWhileOverCount_UShort;
            set
            {
                if (value >= 1 && value <= 65535)
                {
                    maxIntervalWhileOverCount_UShort = value;
                }
            }
        }
        private int maxIntervalWhileOverCount_UShort = 8;

        public int MaxIntervalWhileOverCount_Bool
        {
            get => maxIntervalWhileOverCount_Bool;
            set
            {
                if (value >= 1 && value <= 65535)
                {
                    maxIntervalWhileOverCount_Bool = value;
                }
            }
        }
        private int maxIntervalWhileOverCount_Bool = 128;

        /// <summary>
        /// MODBUS特性标注解析
        /// </summary>
        public Dictionary<byte, object[]> DataAcquires
        {
            get => dataAcquires;
            set
            {
                if (value is null)
                    return;
                dataAcquires = value;

                MemberAddressAcquire(dataAcquires);

                if (!AutoCreatePolling)
                    return;
                CreatePollingByRegisters();
            }
        }
        private Dictionary<byte, object[]> dataAcquires;

        public void MemberAddressAcquire(Dictionary<byte, object[]> slaveObjects)
        {
            ClearAction();

            foreach (var slaveObj in slaveObjects)
            {
                byte id = slaveObj.Key;
                object[] objects = slaveObj.Value;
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
                            RegisterAction(id, attribute.RegisterType, attribute.ModbusAddress, attribute.DataType, action);
                        }
                    }
                }
            }
        }

        public bool CreatePollingByRegisters()
        {
            //清除所有轮询及待发送消息
            ClearAll();

            bool result = false;

            //对地址排序，并创建轮询
            foreach (var slaveReg in Registers)
            {
                byte id = slaveReg.Key;
                var regs = slaveReg.Value;
                foreach (var reg in regs)
                {
                    if (reg.Value.Count <= 0)
                        continue;

                    result = true;

                    var list = reg.Value.Keys.ToList().OrderBy(x => x).ToList();
                    List<ushort> addressList = new();
                    Dictionary<ushort, int> addressLen = new();
                    foreach (var addr in list)
                    {
                        if (reg.Value[addr].ContainsKey(ModbusDataType.UInt32)
                         || reg.Value[addr].ContainsKey(ModbusDataType.Int32)
                         || reg.Value[addr].ContainsKey(ModbusDataType.Float))
                        {
                            if (!addressList.Contains((ushort)(addr - 1)))
                            {
                                addressList.Add((ushort)(addr - 1));
                            }
                            if (!addressLen.ContainsKey((ushort)(addr - 1)))
                            {
                                addressLen.Add((ushort)(addr - 1), 2);
                            }
                            else
                            {
                                addressLen[(ushort)(addr - 1)] = 2;
                            }
                        }
                        if (!addressList.Contains(addr))
                        {
                            addressList.Add(addr);
                        }
                        if (!addressLen.ContainsKey(addr))
                        {
                            addressLen.Add(addr, 1);
                        }
                    }

                    int maxCountTemp;
                    int maxIntervalTemp;
                    //轮询长度
                    if (reg.Key == ModbusRegisterType._0x || reg.Key == ModbusRegisterType._1x)
                    {
                        maxCountTemp = MaxPollingCount_Bool;
                        maxIntervalTemp = MaxIntervalWhileOverCount_Bool;
                    }
                    else
                    {
                        maxCountTemp = MaxPollingCount_UShort;
                        maxIntervalTemp = MaxIntervalWhileOverCount_UShort;
                    }

                    //添加轮询
                    if (addressList.Last() - addressList.First() < maxCountTemp || addressList.Count == 1)
                    {
                        this.Polling(id, reg.Key, addressList.First(), addressList.Last() - addressList.First() + 1);
                    }
                    else
                    {
                        for (int startIndex = 0, cursor = startIndex + 1; cursor < addressList.Count; cursor++)
                        {
                            ushort _startRegister = addressList[startIndex];
                            int _startRegisterLen = addressLen[_startRegister];
                            ushort _cursorRegister = addressList[cursor];
                            int _cursorRegisterLen = addressLen[_cursorRegister];
                            ushort _previousRegister = addressList[cursor - 1];
                            int _previousRegisterLen = addressLen[_previousRegister];

                            if (maxCountTemp <= _startRegisterLen)
                            {
                                this.Polling(id, reg.Key, _startRegister, _startRegisterLen);
                                startIndex += _startRegisterLen;
                                cursor = startIndex;
                            }
                            else if (_cursorRegister - _previousRegister > maxIntervalTemp
                                  || _cursorRegister + (_cursorRegisterLen - 1) - _startRegister >= maxCountTemp)
                            {
                                this.Polling(id, reg.Key, _startRegister, _previousRegister - _startRegister + 1);
                                startIndex = cursor;
                            }

                            if (cursor == addressList.Count - 1)
                            {
                                this.Polling(id, reg.Key, addressList[startIndex], addressList[cursor] - addressList[startIndex] + 1);
                            }
                        }
                    }
                }
            }
            return result;
        }

        /// <summary>
        /// 从站注册地址映射
        /// </summary>
        private Dictionary<byte, Dictionary<ModbusRegisterType, Dictionary<ushort, Dictionary<ModbusDataType, Action<object>>>>> Registers = new();

        public void RegisterAction(byte id, ModbusRegisterType registerType, ushort address, ModbusDataType dataType, Action<object> setValueAction)
        {
            if (!Registers.ContainsKey(id))
                Registers.Add(id, new());

            if (!Registers[id].ContainsKey(registerType))
                Registers[id].Add(registerType, new());

            if (dataType == ModbusDataType.UInt32 || dataType == ModbusDataType.Int32 || dataType == ModbusDataType.Float)
            {
                address += 1;
            }

            if (!Registers[id][registerType].ContainsKey(address))
            {
                Registers[id][registerType].Add(address, new() { { dataType, setValueAction } });
                return;
            }

            if (!Registers[id][registerType][address].ContainsKey(dataType))
            {
                Registers[id][registerType][address].Add(dataType, setValueAction);
            }
            else
            {
                Registers[id][registerType][address][dataType] += setValueAction;
            }
        }

        public void ClearAction()
        {
            foreach (var v in Registers)
            {
                foreach (var _v2 in v.Value)
                {
                    foreach (var _v3 in _v2.Value)
                    {
                        _v3.Value.Clear();
                    }
                    _v2.Value.Clear();
                }
                v.Value.Clear();
            }
            Registers.Clear();
        }

        private void UpdateValue(byte slaveID, ModbusRegisterType registerType, ushort address)
        {
            if (!Registers.ContainsKey(slaveID))
                return;

            if (!Registers[slaveID].ContainsKey(registerType))
                return;

            if (!Registers[slaveID][registerType].ContainsKey(address))
                return;

            var _modbusRegArray = SlaveData[slaveID].ModbusData[registerType];
            foreach (var dataType in Registers[slaveID][registerType][address])
            {
                if (dataType.Key == ModbusDataType.UInt16 || dataType.Key == ModbusDataType.Int16 || dataType.Key == ModbusDataType.Bool)
                {
                    Registers[slaveID][registerType][address][dataType.Key](_modbusRegArray.GetValue(address));
                }
                else if (dataType.Key == ModbusDataType.UInt32 || dataType.Key == ModbusDataType.Int32)
                {
                    Registers[slaveID][registerType][address][dataType.Key]((((ushort)_modbusRegArray.GetValue(address - 1)) << 16) + (ushort)_modbusRegArray.GetValue(address));
                }
                else if (dataType.Key == ModbusDataType.Float)
                {
                    ushort highWord = (ushort)_modbusRegArray.GetValue(address - 1);
                    ushort lowWord = (ushort)_modbusRegArray.GetValue(address);
                    byte[] byteTemp = { (byte)(highWord >> 8), (byte)highWord, (byte)(lowWord >> 8), (byte)lowWord };
                    Registers[slaveID][registerType][address][dataType.Key](BitConverter.ToSingle(byteTemp, 0));
                }
            }
        }

        /// <summary>
        /// 串口连接
        /// </summary>
        private CustomSerialPort masterPort;

        /// <summary>
        /// 端口状态
        /// </summary>
        public bool IsOpen { get => masterPort.IsOpen; }

        /// <summary>
        /// 端口名
        /// </summary>
        public string PortName { get => masterPort.PortName; }

        /// <summary>
        /// 波特率
        /// </summary>
        public int BaudRate { get => masterPort.BaudRate; }

        /// <summary>
        /// 数据位
        /// </summary>
        public int DataBits { get => masterPort.DataBits; }

        /// <summary>
        /// 校验位
        /// </summary>
        public Parity Parity { get => masterPort.Parity; }

        /// <summary>
        /// 停止位
        /// </summary>
        public StopBits StopBits { get => masterPort.StopBits; }

        /// <summary>
        /// 从站数据映射
        /// </summary>
        private Dictionary<byte, SlaveInfo> SlaveData = new();

        /// <summary>
        /// 默认modbus数据容量
        /// </summary>
        public ushort DefaultModbusDataSize { get; set; } = 1000;

        /// <summary>
        /// 当前已发送请求
        /// </summary>
        ModbusRequest CurrentRequest = new ModbusRequest();

        /// <summary>
        /// 在线检测定时器
        /// </summary>
        System.Timers.Timer CheckOnlineTimer = new System.Timers.Timer();

        /// <summary>
        /// 收到消息，参数是从站ID
        /// </summary>
        public event Action<ModbusRequest> ReceiveMessage;

        /// <summary>
        /// 等待回复超时
        /// </summary>
        public int WaitResponseTimeOut { get => masterPort.Timeout; set => masterPort.Timeout = value; }

        /// <summary>
        /// 接收空闲时间
        /// </summary>
        public int IdleTime
        {
            get => masterPort.IdleTime;
            set
            {
                if (value >= 0)
                {
                    masterPort.IdleTime = value;
                }
            }
        }

        /// <summary>
        /// 重发次数
        /// </summary>
        public int RetryTimes
        {
            get => masterPort.RetryTimes;
            set
            {
                if (value >= 0)
                    masterPort.RetryTimes = value;
            }
        }

        /// <summary>
        /// 发送延迟
        /// </summary>
        public int SendInterval
        {
            get => masterPort.SendInterval;
            set { masterPort.SendInterval = value; }
        }

        /// <summary>
        /// 打开连接
        /// </summary>
        /// <returns></returns>
        public bool Open(string portName,
                         int baudRate = 9600,
                         Parity parity = Parity.None,
                         int dataBits = 8,
                         StopBits stopBits = StopBits.One,
                         bool dtrEnable = true,
                         bool rtsEnable = true)
        {
            if (string.IsNullOrWhiteSpace(portName))
                return false;

            if (masterPort.IsOpen)
            {
                if (masterPort.PortName == portName
                 && masterPort.BaudRate == baudRate
                 && masterPort.Parity == parity
                 && masterPort.DataBits == dataBits
                 && masterPort.StopBits == stopBits)
                {
                    return true;
                }
                else
                {
                    masterPort.Close();
                    CheckOnlineTimer.Stop();
                    System.Threading.Thread.Sleep(100);
                }
            }

            masterPort.PortName = portName;
            masterPort.BaudRate = baudRate;
            masterPort.Parity = parity;
            masterPort.DataBits = dataBits;
            masterPort.StopBits = stopBits;
            masterPort.DtrEnable = dtrEnable;
            masterPort.RtsEnable = rtsEnable;

            try
            {
                masterPort.Open();
            }
            catch (Exception)
            {
                return false;
            }

            // 在线检测周期
            CheckOnlineTimer.Interval = (SendInterval + IdleTime + 16 + WaitResponseTimeOut) * (3 + RetryTimes);
            CheckOnlineTimer.Start();

            UnBlockAllNoReason();
            return true;
        }

        /// <summary>
        /// 关闭连接
        /// </summary>
        public void Close()
        {
            //CTS.Cancel();
            CheckOnlineTimer.Stop();
            masterPort?.Close();
        }

        public void Dispose()
        {
            Close();
            masterPort?.Dispose();
        }

        /// <summary>
        /// 清理全部发送缓存
        /// </summary>
        public void ClearAll()
        {
            UnBlockAllNoReason();
            masterPort?.ClearAll();
        }

        /// <summary>
        /// 清理待发送缓存
        /// </summary>
        public void ClearSend()
        {
            UnBlockAllNoReason();
            masterPort?.ClearSend();
        }

        /// <summary>
        /// 在线检测
        /// </summary>
        private void CheckOnline(object sender, EventArgs e)
        {
            foreach (KeyValuePair<byte, SlaveInfo> keyValue in SlaveData)
            {
                keyValue.Value.Online = keyValue.Value.online;
                keyValue.Value.online = false;
            }
        }

        /// <summary>
        /// 获得从站在线状态
        /// </summary>
        public bool GetOnlineStatusBySlaveID(byte slaveID)
        {
            if (!IsOpen)
                return false;
            if (!SlaveData.ContainsKey(slaveID))
                return false;
            return SlaveData[slaveID].Online;
        }

        private void AlreadySent(byte[] sent)
        {
            UnBlockAll(sent);
        }

        /// <summary>
        /// 接收数据
        /// </summary>
        /// <param name="serialPort">事件发送的串口</param>
        /// <param name="receiveMessage">接收的信息</param>
        private void RevData(CustomSerialPort serialPort, ReceiveMessageEventArgs receiveMessage)
        {
            byte[] buffer = receiveMessage.ReceiveBytes;
            byte[] sendHistory = receiveMessage.SentBytes;
            CheckData(buffer, sendHistory);
        }

        /// <summary>
        /// 校验接收的字节
        /// </summary>
        private void CheckData(byte[] buffer, byte[] sendHistory)
        {
            //最短的错误码长度为5
            if (buffer.Length < 5)
                return;

            //单条消息字节数
            int count = 0;

            if (buffer[1] == 0x81 || buffer[1] == 0x82 || buffer[1] == 0x83
                || buffer[1] == 0x85 || buffer[1] == 0x86
                || buffer[1] == 0x8F || buffer[1] == 0x90)
            {
                //接收到错误提示代码
                count = 5;
            }
            else if (buffer[1] == 0x01 || buffer[1] == 0x02
                     || buffer[1] == 0x03 || buffer[1] == 0x04)
            {
                count = buffer[2] + 5;
            }
            else if (buffer[1] == 0x05 || buffer[1] == 0x06
                     || buffer[1] == 0x0F || buffer[1] == 0x10)
            {
                count = 8;
            }
            else
            {
                //校验错误
                return;
            }

            //长度不足
            if (buffer.Length < count)
                return;

            //未发送请求
            if (sendHistory is null)
                return;

            GetCurrentSendMessage(sendHistory);

            byte[] readBuffer = new byte[count];
            Array.Copy(buffer, readBuffer, count);

            byte[] _buffer = new byte[buffer.Length - count];
            Array.Copy(buffer, count, _buffer, 0, buffer.Length - count);

            byte[] crc = Checksum.CRC16_Modbus(readBuffer, 0, count - 2);
            if (crc[0] == readBuffer[count - 2] && crc[1] == readBuffer[count - 1])
            {
                //校验通过
                AnalysisData(readBuffer);
                CheckData(_buffer, sendHistory);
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
        private void AnalysisData(byte[] data)
        {
            if (!SlaveData.ContainsKey(data[0])) return;//从站地址未使用过，则跳过此条消息
            if (CurrentRequest.SlaveID != data[0]) return;//未向此从站发送请求则跳过此条消息
            if (CurrentRequest.FunctionCode != data[1]) return;//未向此从站请求此功能则跳过此条消息

            SlaveData[data[0]].online = true;

            Func<int, object> valueProvide = null;
            if (data[1] == 0x01 || data[1] == 0x02)//读单个或多个线圈0x或1x
            {
                //返回数量小于请求数量则退出
                if (data[2] * 8 < CurrentRequest.Count)
                    return;
                valueProvide = i => data[3 + (i / 8)].GetBit(i % 8);
            }
            else if (data[1] == 0x03 || data[1] == 0x04) //读单个或多个寄存器4x或3x
            {
                //如果请求的寄存器数量不等于接收的寄存器数，则退出
                if (data[2] / 2 != CurrentRequest.Count)
                    return;
                valueProvide = i => (ushort)((data[3 + (i * 2)] << 8) + data[4 + (i * 2)]);
            }
            else
            {
                //写线圈或寄存器响应
            }

            if (valueProvide != null)
            {
                var _modbusRegArray = SlaveData[CurrentRequest.SlaveID].ModbusData[CurrentRequest.RegisterType];
                for (int i = 0; i < CurrentRequest.Count; i++)
                {
                    int address = CurrentRequest.Address + i;
                    if (IsLocked($"{CurrentRequest.SlaveID}{CurrentRequest.RegisterType}{address}"))
                        continue;

                    _modbusRegArray.SetValue(valueProvide(i), address);
                    UpdateValue(CurrentRequest.SlaveID, CurrentRequest.RegisterType, (ushort)address);
                }
            }

            ReceiveMessage?.Invoke(CurrentRequest);
        }

        /// <summary>
        /// 通过串口事件获取当前已发送请求的信息
        /// </summary>
        private void GetCurrentSendMessage(byte[] message)
        {
            CurrentRequest.SlaveID = message[0];
            CurrentRequest.FunctionCode = message[1];
            CurrentRequest.Address = (ushort)((message[2] << 8) + message[3]);
            CurrentRequest.Count = (message[1] <= 0x04 || message[1] >= 0x0F) ? ((message[4] << 8) + message[5]) : 1;

            if (CurrentRequest.FunctionCode == 0x01 ||
                CurrentRequest.FunctionCode == 0x05 ||
                CurrentRequest.FunctionCode == 0x0F)
            {
                CurrentRequest.RegisterType = ModbusRegisterType._0x;
            }
            else if (CurrentRequest.FunctionCode == 0x03 ||
                     CurrentRequest.FunctionCode == 0x06 ||
                     CurrentRequest.FunctionCode == 0x10)
            {
                CurrentRequest.RegisterType = ModbusRegisterType._4x;
            }
            else if (CurrentRequest.FunctionCode == 0x02)
            {
                CurrentRequest.RegisterType = ModbusRegisterType._1x;
            }
            else if (CurrentRequest.FunctionCode == 0x04)
            {
                CurrentRequest.RegisterType = ModbusRegisterType._3x;
            }
        }

        /// <summary>
        /// 写入数据，地址从0开始
        /// </summary>
        public bool Write(byte slaveID, ModbusRegisterType registerType, ushort modbusAddress, ushort count, byte[] writeBytes)
        {
            //写入数据不符合通信协议
            if (slaveID == 0)
                return false;
            if (count < 1)
                return false;
            if (writeBytes == null)
                return false;
            if (registerType != ModbusRegisterType._0x && registerType != ModbusRegisterType._4x)
                return false;

            //地址下标越界
            if (modbusAddress + count - 1 > ushort.MaxValue)
                return false;

            CreateSlaveInfo(slaveID, modbusAddress + count);//Size=下标+1

            byte[] sendBytes = null;
            byte functionCode;
            Func<int, object> valueProvide = null;
            if (count == 1)
            {
                //写入数据不符合通信协议
                if (writeBytes.Length != 2)
                    return false;

                if (registerType == ModbusRegisterType._0x)
                {
                    functionCode = 0x05;
                    if ((writeBytes[0] != 0xFF && writeBytes[0] != 0)
                      || writeBytes[1] != 0)
                    {
                        //写入数据不符合通信协议
                        return false;
                    }
                    valueProvide = i => writeBytes[0] == 0 ? false : true;
                }
                else
                {
                    functionCode = 0x06;
                    valueProvide = i => (ushort)((writeBytes[0] << 8) + writeBytes[1]);
                }

                sendBytes = new byte[8];
                sendBytes[0] = slaveID;
                sendBytes[1] = functionCode;
                sendBytes[2] = (byte)(modbusAddress >> 8);
                sendBytes[3] = (byte)modbusAddress;
                sendBytes[4] = writeBytes[0];
                sendBytes[5] = writeBytes[1];

                byte[] crc = Checksum.CRC16_Modbus(sendBytes, 0, 6);
                sendBytes[6] = crc[0];
                sendBytes[7] = crc[1];
            }
            else
            {
                int len;
                if (registerType == ModbusRegisterType._0x)
                {
                    functionCode = 0x0F;
                    //写入寄存器的字节长度
                    len = count / 8;
                    if (count % 8 > 0)
                        len += 1;
                    valueProvide = i => writeBytes[i / 8].GetBit(i % 8);
                }
                else
                {
                    functionCode = 0x10;
                    //写入寄存器的字节长度
                    len = count * 2;
                    valueProvide = i => (ushort)((writeBytes[i * 2] << 8) + writeBytes[i * 2 + 1]);
                }

                //写入数据不符合通信协议
                if (writeBytes.Length != len)
                    return false;

                sendBytes = new byte[len + 9];
                sendBytes[0] = slaveID;
                sendBytes[1] = functionCode;
                sendBytes[2] = (byte)(modbusAddress >> 8);
                sendBytes[3] = (byte)modbusAddress;
                sendBytes[4] = (byte)(count >> 8);
                sendBytes[5] = (byte)count;
                sendBytes[6] = (byte)len;

                for (int i = 0; i < writeBytes.Length; i++)
                {
                    sendBytes[7 + i] = writeBytes[i];
                }

                byte[] crc = Checksum.CRC16_Modbus(sendBytes, 0, len - 2);
                sendBytes[len - 2] = crc[0];
                sendBytes[len - 1] = crc[1];
            }

            var _modbusRegArray = SlaveData[slaveID].ModbusData[registerType];
            for (int i = 0; i < count; i++)
            {
                Block($"{slaveID}{registerType}{modbusAddress + i}", sendBytes);
                _modbusRegArray.SetValue(valueProvide(i), modbusAddress + i);
                //UpdateValue(slaveID, registerType, (ushort)(modbusAddress + i));//启用后，如果通信采用属性Set触发，可能导致死锁
            }

            masterPort.Send(sendBytes);

            return true;
        }

        /// <summary>
        /// 读取数据，地址从0开始
        /// </summary>
        public bool Read(byte slaveID, ModbusRegisterType registerType, ushort modbusAddress, ushort count)
        {
            byte[] message = Request(slaveID, registerType, modbusAddress, count);

            if (message is null)
                return false;

            masterPort.Send(message);
            return true;
        }

        /// <summary>
        /// 轮询数据，地址从1开始
        /// </summary>
        public bool Polling(byte slaveID, ModbusRegisterType registerType, ushort modbusAddress, int count)
        {
            byte[] message = Request(slaveID, registerType, modbusAddress, count);

            if (message is null)
                return false;

            return masterPort.Polling(message);
        }

        /// <summary>
        /// 生成读取请求的通信消息
        /// </summary>
        private byte[] Request(byte slaveID, ModbusRegisterType registerType, ushort modbusAddress, int count)
        {
            if (slaveID == 0)
                return null;
            if (count == 0)
                return null;

            //地址下标越界
            if (modbusAddress + count - 1 > ushort.MaxValue)
                return null;

            CreateSlaveInfo(slaveID, modbusAddress + count);//Size=下标+1

            byte[] sendBytes = new byte[8];
            byte functionCode;

            if (registerType == ModbusRegisterType._0x)
            {
                functionCode = 0x01;
            }
            else if (registerType == ModbusRegisterType._1x)
            {
                functionCode = 0x02;
            }
            else if (registerType == ModbusRegisterType._3x)
            {
                functionCode = 0x04;
            }
            else if (registerType == ModbusRegisterType._4x)
            {
                functionCode = 0x03;
            }
            else
            {
                return null;
            }

            sendBytes[0] = slaveID;
            sendBytes[1] = functionCode;
            sendBytes[2] = (byte)(modbusAddress >> 8);
            sendBytes[3] = (byte)modbusAddress;
            sendBytes[4] = (byte)(count >> 8);
            sendBytes[5] = (byte)count;

            byte[] crc = Checksum.CRC16_Modbus(sendBytes, 0, 6);
            sendBytes[6] = crc[0];
            sendBytes[7] = crc[1];

            return sendBytes;
        }

        /// <summary>
        /// 获取字或状态的值
        /// </summary>
        /// <param name="modbusAdress"></param>
        /// <returns></returns>
        public ushort Get(byte slaveID, ModbusRegisterType registerType, ushort modbusAddress)
        {
            if (!SlaveData.ContainsKey(slaveID))
                return 0;
            if (SlaveData[slaveID].ModbusData is null)
                return 0;

            if (modbusAddress >= SlaveData[slaveID].ModbusData[registerType].Length)
                return 0;

            if (registerType == ModbusRegisterType._0x || registerType == ModbusRegisterType._1x)
            {
                if ((bool)SlaveData[slaveID].ModbusData[registerType].GetValue(modbusAddress))
                {
                    return 0xFF00;
                }
            }
            else if (registerType == ModbusRegisterType._3x || registerType == ModbusRegisterType._4x)
            {
                return (ushort)SlaveData[slaveID].ModbusData[registerType].GetValue(modbusAddress);
            }

            return 0;
        }

        /// <summary>
        /// 获取已读取的0x寄存器的bool值
        /// </summary>
        public bool Get0x(byte slaveID, ushort modbusAddress)
        {
            if (!SlaveData.ContainsKey(slaveID))
                return false;
            if (SlaveData[slaveID].ModbusData is null)
                return false;

            if (modbusAddress >= SlaveData[slaveID].ModbusData._0x.Length)
                return false;

            return SlaveData[slaveID].ModbusData._0x[modbusAddress];
        }

        /// <summary>
        /// 获取已读取的1x寄存器的bool值
        /// </summary>
        public bool Get1x(byte slaveID, ushort modbusAddress)
        {
            if (!SlaveData.ContainsKey(slaveID))
                return false;
            if (SlaveData[slaveID].ModbusData is null)
                return false;
            if (modbusAddress >= SlaveData[slaveID].ModbusData._1x.Length)
                return false;

            return SlaveData[slaveID].ModbusData._1x[modbusAddress];
        }

        public ushort Get4xWord(byte slaveID, ushort modbusAddress)
        {
            if (!SlaveData.ContainsKey(slaveID))
                return 0;
            if (SlaveData[slaveID].ModbusData is null)
                return 0;
            if (modbusAddress >= SlaveData[slaveID].ModbusData._4x.Length)
                return 0;

            return SlaveData[slaveID].ModbusData._4x[modbusAddress];
        }

        public int Get4xDword(byte slaveID, ushort modbusAddress)
        {
            if (!SlaveData.ContainsKey(slaveID))
                return 0;
            if (SlaveData[slaveID].ModbusData is null)
                return 0;
            if (modbusAddress + 1 >= SlaveData[slaveID].ModbusData._4x.Length)
                return 0;

            ushort word1 = SlaveData[slaveID].ModbusData._4x[modbusAddress];
            ushort word2 = SlaveData[slaveID].ModbusData._4x[(ushort)(modbusAddress + 1)];
            return (word1 << 16) + word2;
        }

        public ushort Get3xWord(byte slaveID, ushort modbusAddress)
        {
            if (!SlaveData.ContainsKey(slaveID))
                return 0;
            if (SlaveData[slaveID].ModbusData is null)
                return 0;
            if (modbusAddress >= SlaveData[slaveID].ModbusData._3x.Length)
                return 0;

            return SlaveData[slaveID].ModbusData._3x[modbusAddress];
        }

        public int Get3xDword(byte slaveID, ushort modbusAddress)
        {
            if (!SlaveData.ContainsKey(slaveID))
                return 0;
            if (SlaveData[slaveID].ModbusData is null)
                return 0;
            if (modbusAddress + 1 >= SlaveData[slaveID].ModbusData._3x.Length)
                return 0;

            ushort word1 = SlaveData[slaveID].ModbusData._3x[modbusAddress];
            ushort word2 = SlaveData[slaveID].ModbusData._3x[(ushort)(modbusAddress + 1)];
            return (word1 << 16) + word2;
        }

        /// <summary>
        /// 获取已读取的4x寄存器的bool值
        /// </summary>
        public bool Get4xBit(byte slaveID, ushort modbusAddress, int bitIndex)
        {
            if (!SlaveData.ContainsKey(slaveID))
                return false;
            if (SlaveData[slaveID].ModbusData is null)
                return false;
            if (bitIndex < 0 || bitIndex > 15)
                return false;
            if (modbusAddress >= SlaveData[slaveID].ModbusData._4x.Length)
                return false;

            return SlaveData[slaveID].ModbusData._4x[modbusAddress].GetBit(bitIndex);
        }

        /// <summary>
        /// 获取已读取的3x寄存器的bool值
        /// </summary>
        public bool Get3xBit(byte slaveID, ushort modbusAddress, int bitIndex)
        {
            if (!SlaveData.ContainsKey(slaveID))
                return false;
            if (SlaveData[slaveID].ModbusData is null)
                return false;
            if (bitIndex < 0 || bitIndex > 15)
                return false;
            if (modbusAddress >= SlaveData[slaveID].ModbusData._3x.Length)
                return false;

            return SlaveData[slaveID].ModbusData._3x[modbusAddress].GetBit(bitIndex);
        }

        /// <summary>
        /// 设置0x寄存器状态
        /// </summary>
        /// <returns></returns>
        public bool SetBit(byte slaveID, ushort modbusAddress, bool value)
        {
            byte[] bytes = value ? [0xFF, 0x00] : [0x00, 0x00];
            return Write(slaveID, ModbusRegisterType._0x, modbusAddress, 1, bytes);
        }

        public bool Set4xBit(byte slaveID, ushort modbusAddress, int bitIndex, bool value)
        {
            if (bitIndex < 0 || bitIndex > 15)
                return false;

            ushort word = Get4xWord(slaveID, modbusAddress);
            word.SetBit(bitIndex, value);
            return SetWord(slaveID, modbusAddress, word);
        }

        /// <summary>
        /// 设置4x寄存器值
        /// </summary>
        /// <returns></returns>
        public bool SetWord(byte slaveID, ushort modbusAddress, ushort value)
        {
            byte[] bytes = [(byte)(value >> 8), (byte)value];
            return Write(slaveID, ModbusRegisterType._4x, modbusAddress, 1, bytes);
        }

        public bool SetDword_0x10(byte slaveID, ushort modbusAddress, int value)
        {
            byte[] bytes = BitConverter.GetBytes(value);
            Array.Reverse(bytes);
            return Write(slaveID, ModbusRegisterType._4x, modbusAddress, 2, bytes);
        }

        public bool SetDword_0x06(byte slaveID, ushort modbusAddress, int value)
        {
            return SetWord(slaveID, modbusAddress, (ushort)(value >> 16)) &
                   SetWord(slaveID, (ushort)(modbusAddress + 1), (ushort)value);
        }

        public void SendDirectly(byte[] bytes) => masterPort.Send(bytes);

        private void CreateSlaveInfo(byte slaveID, int slaveModbusDataSize)
        {
            if (!SlaveData.ContainsKey(slaveID))
            {
                SlaveData.Add(slaveID, new SlaveInfo(slaveID, DefaultModbusDataSize > slaveModbusDataSize ? DefaultModbusDataSize : slaveModbusDataSize));
            }
            else if (SlaveData[slaveID].ModbusData.Size < slaveModbusDataSize)
            {
                SlaveData[slaveID].ModbusData.Resize(slaveModbusDataSize);
            }
        }

        /// <summary>
        /// 从站状态类，包含在线状态和寄存器数据
        /// </summary>
        class SlaveInfo
        {
            public SlaveInfo(byte slaveID, int slaveModbusDataSize)
            {
                SlaveID = slaveID;
                ModbusData = new ModbusData(slaveModbusDataSize);
            }

            public byte SlaveID;
            public ModbusData ModbusData;
            public bool Online;
            internal bool online;
        }
    }
}
