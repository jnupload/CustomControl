using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices.ComTypes;
using System.Timers;

namespace CustomControl
{
    public class ModbusTCPClient : VariableLock
    {
        public ModbusTCPClient()
        {
            ClientSocket = new ClientSocketAsync();
            ClientSocket.ConnectionEstablished += AlreadyConnected;
            ClientSocket.AfterSend += AlreadySent;
            ClientSocket.RevMsg += RecieveData;

            VerifySendHistoryTimer.Elapsed += VerifySendHistory;
            VerifySendHistoryTimer.Interval = 300;
            OnlineCheckTimer.Elapsed += OnlineRiseEdge_Elapsed;
            OnlineCheckTimer.Interval = 3600;
        }

        public ModbusTCPClient(string targetServerIP, byte targetServerUnitID = 1, int sendInterval = 100, int idleTime = 10, int retry = 0)
            : this()
        {
            TargetServerUnitID = targetServerUnitID;
            SendInterval = sendInterval;
            IdleTime = idleTime;
            Retry = retry;
            Connect(targetServerIP);
        }

        public ModbusTCPClient(string targetServerIP, object[] dataAcquire, bool isAutoCreatePolling = true, byte targetServerUnitID = 1, int sendInterval = 100, int idleTime = 10, int retry = 0)
            : this(targetServerIP, targetServerUnitID, sendInterval, idleTime, retry)
        {
            AutoCreatePolling = isAutoCreatePolling;
            DataAcquire = dataAcquire;
        }

        public void Connect(string targetServerIP)
        {
            if (!IPAddress.TryParse(targetServerIP, out IPAddress iPAddress))
                return;

            TargetServerIPE = new IPEndPoint(iPAddress, 502);
            ClientSocket.StartConnect(TargetServerIPE);
            ClientSocket.SendIntervalTime = SendInterval;
            ClientSocket.IdleTime = IdleTime;

            VerifySendHistoryTimer.Start();
            OnlineCheckTimer.Start();
        }

        public void Disconnect()
        {
            VerifySendHistoryTimer.Stop();
            OnlineCheckTimer.Stop();
            ClientSocket?.Disconnect();
        }

        /// <summary>
        /// 默认modbus数据容量
        /// </summary>
        public ushort DefaultModbusDataSize { get; set; } = 1000;

        /// <summary>
        /// 接收空闲时间ms
        /// </summary>
        public int IdleTime { get; set; } = 10;

        /// <summary>
        /// 最小发送间隔ms
        /// </summary>
        public int SendInterval { get; set; } = 100;

        /// <summary>
        /// 等待回复超时时间ms
        /// </summary>
        public int Timeout { get; set; } = 1000;

        /// <summary>
        /// 未收到回复，自动重试次数
        /// </summary>
        public int Retry { get; set; } = 0;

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

        public object[] DataAcquire
        {
            get => dataAcquire;
            set
            {
                if (value is null)
                    return;
                dataAcquire = value;

                MemberAddressAcquire(dataAcquire);

                if (!AutoCreatePolling)
                    return;
                CreatePollingByRegisters();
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

        public bool CreatePollingByRegisters()
        {
            //清除所有轮询及待发送消息
            ClearAll();

            bool result = false;

            //对地址排序，并创建轮询
            foreach (var reg in Registers)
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
                    this.Polling(reg.Key, addressList.First(), addressList.Last() - addressList.First() + 1);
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
                            this.Polling(reg.Key, _startRegister, _startRegisterLen);
                            startIndex += _startRegisterLen;
                            cursor = startIndex;
                        }
                        else if (_cursorRegister - _previousRegister > maxIntervalTemp
                              || _cursorRegister + (_cursorRegisterLen - 1) - _startRegister >= maxCountTemp)
                        {
                            this.Polling(reg.Key, _startRegister, _previousRegister - _startRegister + 1);
                            startIndex = cursor;
                        }

                        if (cursor == addressList.Count - 1)
                        {
                            this.Polling(reg.Key, addressList[startIndex], addressList[cursor] - addressList[startIndex] + 1);
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 服务端注册地址映射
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
        /// 提供通信标识符
        /// </summary>
        private ushort IdentificationCode
        {
            get
            {
                int i = 0;
                while (SendHistory.ContainsKey(_IdentificationCode))
                {
                    _IdentificationCode += 1;
                    i++;
                    if (i >= SendHistory.Count) break;
                }

                ushort temp = _IdentificationCode;
                _IdentificationCode += 1;
                return temp;
            }
        }
        private ushort _IdentificationCode = 0;

        /// <summary>
        /// 在线状态
        /// </summary>
        public bool Online { get => _Online; }

        /// <summary>
        /// 服务端ID，更改后自动清除轮询，需重建轮询命令
        /// </summary>
        public byte TargetServerUnitID { get; set; } = 1;

        private Timer VerifySendHistoryTimer = new Timer();

        private Timer OnlineCheckTimer = new Timer();

        public IPEndPoint TargetServerIPE { get; private set; }
        private ClientSocketAsync ClientSocket;

        /// <summary>
        /// modbus消息发送缓存,key为命令标识符,value为发送数组
        /// </summary>
        private Dictionary<int, ModbusRequest> SendHistory = new Dictionary<int, ModbusRequest>();

        /// <summary>
        /// Modbus数据
        /// </summary>
        private ModbusData Data;

        /// <summary>
        /// 待删除消息
        /// </summary>
        private List<int> MsgDel = new List<int>();

        /// <summary>
        /// 收到消息
        /// </summary>
        public event Action<ModbusRequest> ReceiveMessage;

        /// <summary>
        /// 通信在线上升沿
        /// </summary>
        public event Action OnlineRiseEdge;

        private bool _Online = false;


        /// <summary>
        /// 修改目标IP
        /// </summary>
        public void ChangeIPPortAndReconnect(string ip)
        {
            if (IPAddress.TryParse(ip, out IPAddress iPAddress))
            {
                TargetServerIPE = new IPEndPoint(iPAddress, 502);
                ClientSocket.ChangeIPPortAndReconnect(ip, 502);
            }
        }


        private void OnlineRiseEdge_Elapsed(object sender, ElapsedEventArgs e)
        {
            if (ClientSocket.Online && !_Online)
            {
                OnlineRiseEdge?.Invoke();
            }

            _Online = ClientSocket.Online;
        }

        /// <summary>
        /// 通信回复检测，未收到回复的消息最多重试两次，轮询消息不检测
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void VerifySendHistory(object sender, ElapsedEventArgs e)
        {
            MsgDel.Clear();
            foreach (int msgIDtemp in SendHistory.Keys.ToArray())
            {
                if (SendHistory[msgIDtemp].IsPolling) continue;//轮询消息不处理
                if (SendHistory[msgIDtemp].Complete) { MsgDel.Add(msgIDtemp); continue; }//清理已完成消息
                if (ClientSocket.ContainsTobeSentMessage(SendHistory[msgIDtemp].GetSendBytesWithoutCount())) continue;//在缓存区待发的消息不处理

                //重试未完成消息，收到回复视为完成
                if (SendHistory[msgIDtemp].AlreadySentTimes < Retry + 1)
                {
                    if (!Online)
                    {
                        MsgDel.Add(msgIDtemp);
                        continue;
                    }

                    if (SendHistory[msgIDtemp].PassedInterval >= Timeout)
                        ClientSocket.Send(SendHistory[msgIDtemp].SendBytes);
                }
                else
                {
                    MsgDel.Add(msgIDtemp);
                }
            }

            foreach (int i in MsgDel)
            {
                SendHistory.Remove(i);
            }

        }

        /// <summary>
        /// 清除全部发送队列
        /// </summary>
        public void ClearAll()
        {
            UnBlockAllNoReason();
            lock (SendHistory)
            {
                SendHistory.Clear();
            }

            ClientSocket?.ClearAll();
            _IdentificationCode = 0;
        }

        private void AlreadyConnected(DateTime connectTime)
        {
            UnBlockAllNoReason();
        }

        private void AlreadySent(byte[] sent)
        {
            UnBlockAll(sent);
        }

        /// <summary>
        /// 接收数据
        /// </summary>
        /// <param name="UserToken"></param>
        /// <param name="Buffer"></param>
        private void RecieveData(byte[] rev)
        {
            if (rev.Length >= 10)
            {
                //通信类型描述字节错误
                if (rev[2] != 0 || rev[3] != 0)
                {
                    return;
                }

                //站地址错误
                if (rev[6] == 0 || rev[6] > 127)
                {
                    return;
                }

                //功能码错误
                if (rev[7] != 0x01 && rev[7] != 0x02
                    && rev[7] != 0x03 && rev[7] != 0x04
                    && rev[7] != 0x05 && rev[7] != 0x06
                    && rev[7] != 0x0F && rev[7] != 0x10)
                {
                    return;
                }

                //通信字节长度
                int len = (rev[4] << 8) + rev[5];
                //单条报文总长度
                int total = len + 6;

                //通信字节最小长度错误
                if (len < 4)
                {
                    return;
                }

                //总长度不足
                if (rev.Length < total)
                {
                    return;
                }

                if (rev[7] <= 0x04)
                {
                    //查询功能，数据字节数为0时，校验不通过
                    if (rev[8] == 0)
                    {
                        return;
                    }

                    //查询功能，数据字节加上3个字节(站地址，功能码，数据字节数描述字节)
                    //与通信字节数不等时，校验不通过
                    if (len != rev[8] + 3)
                    {
                        return;
                    }
                }


                byte[] recv = new byte[total];
                Array.Copy(rev, recv, total);

                byte[] _rev = new byte[rev.Length - total];
                Array.Copy(rev, total, _rev, 0, rev.Length - total);

                AnalysisData(recv);
                RecieveData(_rev);
            }
        }

        /// <summary>
        /// 处理接收到的数据
        /// </summary>
        /// <param name="data"></param>
        private void AnalysisData(byte[] data)
        {
            int head = (data[0] << 8) + data[1];

            //发送历史未找到此条命令
            if (!SendHistory.ContainsKey(head))
                return;

            ModbusRequest request = SendHistory[head];
            if (!request.IsPolling)
            {
                request.Complete = true;
            }

            if (data[7] != request.FunctionCode)
                return;

            Func<int, object> valueProvide = null;
            if (data[7] == 0x01 || data[7] == 0x02)//读单个或多个线圈0x或1x
            {
                //返回数量小于请求数量则退出
                if (data[8] * 8 < request.Count)
                    return;
                valueProvide = i => data[9 + (i / 8)].GetBit(i % 8);
            }
            else if (data[7] == 0x03 || data[7] == 0x04) //读单个或多个寄存器4x或3x
            {
                //如果请求的寄存器数量不等于接收的寄存器数，则退出
                if (data[8] / 2 != request.Count)
                    return;
                valueProvide = i => (ushort)((data[9 + (i * 2)] << 8) + data[10 + (i * 2)]);
            }
            else
            {
                //写线圈或寄存器响应
            }

            if (valueProvide != null)
            {
                for (int i = 0; i < request.Count; i++)
                {
                    int address = request.Address + i;
                    if (IsLocked($"{request.RegisterType}{address}"))
                        continue;

                    Data[request.RegisterType].SetValue(valueProvide(i), address);
                    UpdateValue(request.RegisterType, (ushort)address);
                }
            }

            ReceiveMessage?.Invoke(request);
        }

        /// <summary>
        /// 写入数据，地址0~65535
        /// </summary>
        public bool Write(ModbusRegisterType registerType, ushort modbusAddress, int count, byte[] writeBytes)
        {
            //写入数据不符合通信协议
            if (writeBytes == null)
                return false;
            if (count <= 0)
                return false;
            if (registerType != ModbusRegisterType._0x && registerType != ModbusRegisterType._4x)
                return false;

            //地址下标越界
            if (modbusAddress + count - 1 > ushort.MaxValue)
                return false;

            CreateServerInfo(modbusAddress + count);//Size=下标+1

            //待发送字节数组
            byte[] sendBytes = null;

            //记录通信请求详情
            ModbusRequest request = new ModbusRequest();
            request.MessageID = IdentificationCode;
            request.SlaveID = TargetServerUnitID;
            request.Address = modbusAddress;
            request.Count = count;
            request.RegisterType = registerType;

            Func<int, object> valueProvide = null;
            if (count == 1)
            {
                //写入数据不符合通信协议
                if (writeBytes.Length != 2)
                    return false;

                if (registerType == ModbusRegisterType._0x)
                {
                    request.FunctionCode = 0x05;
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
                    request.FunctionCode = 0x06;
                    valueProvide = i => (ushort)((writeBytes[0] << 8) + writeBytes[1]);
                }

                sendBytes = new byte[12];
                sendBytes[0] = (byte)(request.MessageID >> 8);
                sendBytes[1] = (byte)request.MessageID;
                sendBytes[2] = 0;
                sendBytes[3] = 0;
                sendBytes[4] = 0;
                sendBytes[5] = 6;
                sendBytes[6] = request.SlaveID;
                sendBytes[7] = request.FunctionCode;
                sendBytes[8] = (byte)(request.Address >> 8);
                sendBytes[9] = (byte)request.Address;
                sendBytes[10] = writeBytes[0];
                sendBytes[11] = writeBytes[1];
            }
            else
            {
                int len;
                if (registerType == ModbusRegisterType._0x)
                {
                    request.FunctionCode = 0x0F;
                    //写入寄存器的字节长度
                    len = count / 8;
                    if (count % 8 > 0)
                        len += 1;
                    valueProvide = i => writeBytes[i / 8].GetBit(i % 8);
                }
                else
                {
                    request.FunctionCode = 0x10;
                    //写入寄存器的字节长度
                    len = count * 2;
                    valueProvide = i => (ushort)((writeBytes[i * 2] << 8) + writeBytes[i * 2 + 1]);
                }

                //写入数据不符合通信协议
                if (writeBytes.Length != len)
                    return false;

                //报文头之后的字节长度
                int bytsNum = len + 7;

                sendBytes = new byte[len + 13];

                sendBytes[0] = (byte)(request.MessageID >> 8);
                sendBytes[1] = (byte)request.MessageID;
                sendBytes[2] = 0;
                sendBytes[3] = 0;
                sendBytes[4] = (byte)(bytsNum >> 8);
                sendBytes[5] = (byte)bytsNum;
                sendBytes[6] = request.SlaveID;
                sendBytes[7] = request.FunctionCode;
                sendBytes[8] = (byte)(request.Address >> 8);
                sendBytes[9] = (byte)request.Address;
                sendBytes[10] = (byte)(request.Count >> 8);
                sendBytes[11] = (byte)request.Count;
                sendBytes[12] = (byte)len;

                for (int i = 0; i < writeBytes.Length; i++)
                {
                    sendBytes[13 + i] = writeBytes[i];
                }
            }

            for (int i = 0; i < count; i++)
            {
                Block($"{registerType}{modbusAddress + i}", sendBytes);
                Data[registerType].SetValue(valueProvide(i), modbusAddress + i);
                //UpdateValue(registerType, (ushort)(modbusAddress + i));//启用后，如果通信采用属性Set触发，可能导致死锁
            }

            request.SendBytes = sendBytes;
            ClientSocket.Send(request.SendBytes);
            SendHistory.Add(request.MessageID, request);

            return true;
        }

        /// <summary>
        /// 发送读取数据命令，地址0~65535
        /// </summary>
        /// <param name="modbusAddress">寄存器地址0~65535</param>
        /// <param name="count">寄存器个数</param>
        /// <param name="IsPolling">是否轮询</param>
        /// <returns></returns>
        private bool ReadData(ModbusRegisterType registerType, ushort modbusAddress, int count, bool isPolling)
        {
            if (count <= 0)
                return false;

            //地址下标越界
            if (modbusAddress + count - 1 > ushort.MaxValue)
                return false;

            CreateServerInfo(modbusAddress + count);//Size=下标+1

            byte[] sendBytes = new byte[12];

            ModbusRequest request = new ModbusRequest();
            request.MessageID = IdentificationCode;
            request.SlaveID = TargetServerUnitID;
            request.Address = modbusAddress;
            request.Count = count;
            request.IsPolling = isPolling;
            request.RegisterType = registerType;

            if (registerType == ModbusRegisterType._0x)
            {
                request.FunctionCode = 0x01;
            }
            else if (registerType == ModbusRegisterType._1x)
            {
                request.FunctionCode = 0x02;
            }
            else if (registerType == ModbusRegisterType._3x)
            {
                request.FunctionCode = 0x04;
            }
            else if (registerType == ModbusRegisterType._4x)
            {
                request.FunctionCode = 0x03;
            }
            else
            {
                return false;
            }

            sendBytes[0] = (byte)(request.MessageID >> 8);
            sendBytes[1] = (byte)request.MessageID;
            sendBytes[2] = 0;
            sendBytes[3] = 0;
            sendBytes[4] = 0;
            sendBytes[5] = 6;
            sendBytes[6] = request.SlaveID;
            sendBytes[7] = request.FunctionCode;
            sendBytes[8] = (byte)(request.Address >> 8);
            sendBytes[9] = (byte)request.Address;
            sendBytes[10] = (byte)(request.Count >> 8);
            sendBytes[11] = (byte)request.Count;

            request.SendBytes = sendBytes;

            if (isPolling)
            {
                bool result = ClientSocket.Polling(request.SendBytes);
                if (!result)
                    return false;
            }
            else
            {
                ClientSocket.Send(request.SendBytes);
            }

            SendHistory.Add(request.MessageID, request);
            return true;
        }

        /// <summary>
        /// 发送读取数据命令，地址0~65535
        /// </summary>
        public bool Read(ModbusRegisterType registerType, ushort modbusAddress, int count)
        {
            return ReadData(registerType, modbusAddress, count, false);
        }

        /// <summary>
        /// 发送轮询数据命令，地址0~65535
        /// </summary>
        public bool Polling(ModbusRegisterType registerType, ushort modbusAddress, int count)
        {
            return ReadData(registerType, modbusAddress, count, true);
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

        /// <summary>
        /// 获取已读取的0x寄存器的bool值
        /// </summary>
        public bool Get0x(ushort modbusAddress)
        {
            if (Data is null)
                return false;
            if (modbusAddress >= Data._0x.Length)
                return false;

            return Data._0x[modbusAddress];
        }

        /// <summary>
        /// 获取已读取的1x寄存器的bool值
        /// </summary>
        public bool Get1x(ushort modbusAddress)
        {
            if (Data is null)
                return false;
            if (modbusAddress >= Data._1x.Length)
                return false;

            return Data._1x[modbusAddress];
        }

        public ushort Get4xWord(ushort modbusAddress)
        {
            if (Data is null)
                return 0;
            if (modbusAddress >= Data._4x.Length)
                return 0;

            return Data._4x[modbusAddress];
        }

        public int Get4xDword(ushort modbusAddress)
        {
            if (Data is null)
                return 0;
            if (modbusAddress + 1 >= Data._4x.Length)
                return 0;

            ushort word1 = Data._4x[modbusAddress];
            ushort word2 = Data._4x[(ushort)(modbusAddress + 1)];
            return (word1 << 16) + word2;
        }

        public ushort Get3xWord(ushort modbusAddress)
        {
            if (Data is null)
                return 0;
            if (modbusAddress >= Data._3x.Length)
                return 0;

            return Data._3x[modbusAddress];
        }

        public int Get3xDword(ushort modbusAddress)
        {
            if (Data is null)
                return 0;
            if (modbusAddress + 1 >= Data._3x.Length)
                return 0;

            ushort word1 = Data._3x[modbusAddress];
            ushort word2 = Data._3x[(ushort)(modbusAddress + 1)];
            return (word1 << 16) + word2;
        }

        /// <summary>
        /// 获取已读取的4x寄存器的bool值
        /// </summary>
        public bool Get4xBit(ushort modbusAddress, int bitIndex)
        {
            if (Data is null)
                return false;
            if (bitIndex < 0 || bitIndex > 15)
                return false;
            if (modbusAddress >= Data._4x.Length)
                return false;

            return Data._4x[modbusAddress].GetBit(bitIndex);
        }

        /// <summary>
        /// 获取已读取的3x寄存器的bool值
        /// </summary>
        public bool Get3xBit(ushort modbusAddress, int bitIndex)
        {
            if (Data is null)
                return false;
            if (bitIndex < 0 || bitIndex > 15)
                return false;
            if (modbusAddress >= Data._3x.Length)
                return false;

            return Data._3x[modbusAddress].GetBit(bitIndex);
        }

        /// <summary>
        /// 设置0x寄存器状态
        /// </summary>
        /// <returns></returns>
        public bool SetBit(ushort modbusAddress, bool value)
        {
            byte[] bytes = value ? [0xFF, 0x00] : [0x00, 0x00];
            return Write(ModbusRegisterType._0x, modbusAddress, 1, bytes);
        }

        public bool Set4xBit(ushort modbusAddress, int bitIndex, bool value)
        {
            if (bitIndex < 0 || bitIndex > 15)
                return false;

            ushort word = Get4xWord(modbusAddress);
            word.SetBit(bitIndex, value);
            return SetWord(modbusAddress, word);
        }

        /// <summary>
        /// 设置4x寄存器值
        /// </summary>
        /// <returns></returns>
        public bool SetWord(ushort modbusAddress, ushort value)
        {
            byte[] bytes = [(byte)(value >> 8), (byte)value];
            return Write(ModbusRegisterType._4x, modbusAddress, 1, bytes);
        }

        public bool SetDword_0x10(ushort modbusAddress, int value)
        {
            byte[] bytes = BitConverter.GetBytes(value);
            Array.Reverse(bytes);
            return Write(ModbusRegisterType._4x, modbusAddress, 2, bytes);
        }

        public bool SetDword_0x06(ushort modbusAddress, int value)
        {
            return SetWord(modbusAddress, (ushort)(value >> 16)) &
                   SetWord((ushort)(modbusAddress + 1), (ushort)value);
        }

        public void SendDirectly(byte[] bytes) => ClientSocket.Send(bytes);

        private void CreateServerInfo(int slaveModbusDataSize)
        {
            if (Data is null)
            {
                Data = new ModbusData(DefaultModbusDataSize > slaveModbusDataSize ? DefaultModbusDataSize : slaveModbusDataSize);
            }
            else if (Data.Size < slaveModbusDataSize)
            {
                Data.Resize(slaveModbusDataSize);
            }
        }

        public void Dispose()
        {
            Disconnect();
            ClientSocket?.Dispose();
        }
    }
}
