using System;

namespace CustomControl
{
    /// <summary>
    /// modbus请求记录结构，保存请求的地址和数量
    /// </summary>
    public class ModbusRequest
    {
        /// <summary>
        /// 从站ID
        /// </summary>
        public byte SlaveID;

        /// <summary>
        /// 功能码
        /// </summary>
        public byte FunctionCode;

        /// <summary>
        /// 对应的寄存器类型
        /// </summary>
        public ModbusRegisterType RegisterType;

        /// <summary>
        /// 寄存器或线圈通信发送地址字，0~65535
        /// </summary>
        public ushort Address;

        /// <summary>
        /// 寄存器或线圈数量
        /// </summary>
        public int Count;

        /// <summary>
        /// 此请求已经被发送的次数
        /// </summary>
        internal int AlreadySentTimes { get; private set; }

        /// <summary>
        /// 是否为轮询消息
        /// </summary>
        internal bool IsPolling;

        /// <summary>
        /// ModBusTCP请求标识符，位于前两个字节
        /// </summary>
        internal int MessageID;

        /// <summary>
        /// 收到回复，完成标志
        /// </summary>
        internal bool Complete;

        /// <summary>
        /// 消息上次发送的时间戳
        /// </summary>
        internal DateTime TimeStampOfSend { get; private set; }

        /// <summary>
        /// 已发送时间间隔
        /// </summary>
        internal double PassedInterval => DateTime.Now.Subtract(TimeStampOfSend).TotalMilliseconds;

        /// <summary>
        /// 待发送字节
        /// </summary>
        internal byte[] SendBytes
        {
            get
            {
                AlreadySentTimes += 1;
                TimeStampOfSend = DateTime.Now;
                return sendBytes;
            }

            set => sendBytes = value;
        }
        private byte[] sendBytes;

        internal byte[] GetSendBytesWithoutCount() => sendBytes;
    }
}
