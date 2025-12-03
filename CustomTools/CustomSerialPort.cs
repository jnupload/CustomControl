using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.Ports;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CustomControl
{
    public class CustomSerialPort : SerialPort
    {
        private bool isFullDuplex;
        const int maxRevBufferSize = 2560;
        private List<byte> revBuffer = new List<byte>(maxRevBufferSize);
        private CancellationTokenSource CancellationTokenSource;
        private Stopwatch stopWatch = new Stopwatch();

        public CustomSerialPort()
        {
            Init();
        }

        public CustomSerialPort(bool isFullDuplex)
        {
            this.isFullDuplex = isFullDuplex;
            Init();
        }

        private void Init()
        {
            DataReceived += Receive;
        }

        /// <summary>
        /// 待发送消息
        /// </summary>
        Queue<byte[]> Message = new Queue<byte[]>();

        /// <summary>
        /// 轮询消息
        /// </summary>
        CircularList<byte[]> PollingMessage = new CircularList<byte[]>();

        /// <summary>
        /// 当前已发送命令
        /// </summary>
        private byte[] currentSentBytes;

        /// <summary>
        /// 即时消息和轮询消息的切换
        /// </summary>
        private int sendingIndex;

        /// <summary>
        /// 是否优先执行写入
        /// </summary>
        public bool IsWriteFirst { get; set; }

        /// <summary>
        /// 失败重试次数
        /// </summary>
        public int RetryTimes { get; set; }

        /// <summary>
        /// 已重试次数
        /// </summary>
        private int AlreadyRetryTimes;

        /// <summary>
        /// 接收空闲时间
        /// </summary>
        public int IdleTime { get; set; } = 10;

        /// <summary>
        /// 发送操作的时间戳
        /// </summary>
        public DateTime SentTimeStamp { get; set; }

        /// <summary>
        /// 接收操作的时间戳
        /// </summary>
        public DateTime ReceivedTimeStamp { get; set; }

        /// <summary>
        /// 超时时间
        /// </summary>
        public int Timeout { get; set; } = 1000;

        /// <summary>
        /// 最小发送间隔
        /// </summary>
        public int SendInterval { get; set; } = 100;

        /// <summary>
        /// 发送操作前，通知外部当前待发送的消息
        /// </summary>
        public event Action<byte[]> BeforeSend;

        /// <summary>
        /// 发送操作后，通知外部当前已发送的消息
        /// </summary>
        public event Action<byte[]> AfterSend;

        /// <summary>
        /// 消息接收完成后，触发的接收事件
        /// 泛型参数1：发送者
        /// 泛型参数2：接收的数据信息
        /// </summary>
        public event Action<CustomSerialPort, ReceiveMessageEventArgs> ReceiveMessage;
        public event Action<CustomSerialPort, ReceiveMessageEventArgs> ReceiveMessageSync;

        /// <summary>
        /// 发送
        /// </summary>
        public void Send(byte[] message)
        {
            Message.Enqueue(message);
        }

        /// <summary>
        /// 轮询
        /// </summary>
        public bool Polling(byte[] message)
        {
            if (PollingMessage.IsFull)
                return false;
            if (PollingMessage.Contains(message))
                return false;

            PollingMessage.Add(message);
            return true;
        }

        /// <summary>
        /// 清理发送缓存
        /// </summary>
        public void ClearAll()
        {
            Message.Clear();
            PollingMessage.Clear();
        }

        /// <summary>
        /// 清理轮询
        /// </summary>
        public void ClearPolling()
        {
            PollingMessage.Clear();
        }

        /// <summary>
        /// 清理发送
        /// </summary>
        public void ClearSend()
        {
            Message.Clear();
        }

        /// <summary>
        /// 移除轮询
        /// </summary>
        public bool RemovePolling(byte[] message)
        {
            if (PollingMessage.Contains(message))
            {
                PollingMessage.Remove(message);
                return true;
            }
            return false;
        }

        /// <summary>
        /// 移除发送
        /// </summary>
        public bool RemoveSend(byte[] message)
        {
            if (Message.Contains(message))
            {
                Message = new Queue<byte[]>(Message.Where(msg => msg != message));
                return true;
            }
            return false;
        }

        /// <summary>
        /// 打开串口
        /// </summary>
        public new void Open()
        {
            ClearSend();
            base.Open();

            var temp = CancellationTokenSource;
            CancellationTokenSource = new CancellationTokenSource();
            temp?.Dispose();

            SentTimeStamp = DateTime.Now;
            ReceivedTimeStamp = DateTime.Now;

            if (!isFullDuplex)
            {
                StartCommunicate();
            }
            else
            {
                StartReceive();
                StartSend();
            }
        }

        /// <summary>
        /// 关闭串口
        /// </summary>
        public new void Close()
        {
            CancellationTokenSource?.Cancel();
        }

        public new void Dispose()
        {
            Close();
            while (stopWatch.IsRunning)
            {
                Thread.Sleep(1);
            }
            base.Dispose();
        }

        /// <summary>
        /// 从两个列表有序获取待发送消息
        /// </summary>
        private byte[] GetToBeSentMessage()
        {
            if (Message.Count <= 0 && PollingMessage.Count <= 0)
                return null;

            if (Message.Count <= 0)
            {
                sendingIndex = 0;
            }
            else if (PollingMessage.Count <= 0)
            {
                sendingIndex = 1;
            }

            byte[] temp = null;

            if (sendingIndex == 0)
            {
                temp = PollingMessage.Next();
            }
            else
            {
                temp = Message.Dequeue();
            }

            sendingIndex += 1;

            if (IsWriteFirst)
            {
                if (sendingIndex >= 3)
                    sendingIndex = 0;
            }
            else if (sendingIndex >= 2)
            {
                sendingIndex = 0;
            }

            return temp;
        }

        //秒表空闲时间
        private void Receive(object sender, SerialDataReceivedEventArgs e)
        {
            if (revBuffer.Count + BytesToRead > maxRevBufferSize)
                return;

            stopWatch.Stop();
            stopWatch.Reset();
            byte[] _data = new byte[BytesToRead];
            Read(_data, 0, _data.Length);
            lock (revBuffer)
            {
                revBuffer.AddRange(_data);
            }
            stopWatch.Restart();
        }

        private void StartCommunicate()
        {
            stopWatch.Restart();
            Task.Factory.StartNew(() =>
            {
                while (true)
                {
                    if (CancellationTokenSource.IsCancellationRequested)
                        break;

                    long waitIdleTime = stopWatch.ElapsedMilliseconds;
                    if (waitIdleTime >= IdleTime)
                    {
                        if (revBuffer.Count > 0)
                        {
                            ReceiveMessageEventArgs receiveMessageEventArgs = new ReceiveMessageEventArgs(revBuffer.ToArray(), currentSentBytes, SentTimeStamp);

#if NET8_0_OR_GREATER
                            //为了AOT兼容
                            if (ReceiveMessage != null)
                                Task.Run(() => ReceiveMessage(this, receiveMessageEventArgs));
#else
                            ReceiveMessage?.BeginInvoke(this, receiveMessageEventArgs, null, null);
#endif

                            ReceiveMessageSync?.Invoke(this, receiveMessageEventArgs);
                            lock (revBuffer)
                            {
                                revBuffer.Clear();
                            }
                            currentSentBytes = null;
                        }
                        else if (currentSentBytes != null)
                        {
                            if (waitIdleTime >= Timeout)
                            {
                                if (AlreadyRetryTimes < RetryTimes)
                                {
                                    SendMessage();
                                    stopWatch.Restart();
                                    AlreadyRetryTimes += 1;
                                    continue;
                                }
                            }
                            else
                            {
                                Thread.Sleep(IdleTime);
                                continue;
                            }
                        }

                        //if (waitIdleTime >= SendInterval)//收完到发送的间隔
                        if (DateTime.Now.Subtract(SentTimeStamp).TotalMilliseconds >= SendInterval)//两次发送的间隔
                        {
                            AlreadyRetryTimes = 0;
                            currentSentBytes = GetToBeSentMessage();
                            SendMessage();
                            stopWatch.Restart();
                        }
                        else
                        {
                            Thread.Sleep(IdleTime);
                        }
                    }
                    else if (waitIdleTime >= IdleTime * 0.82)
                    {
                        Thread.Yield();
                    }
                    else
                    {
                        Thread.Sleep(IdleTime);
                    }
                }
                base.Close();
                stopWatch.Stop();
            }, CancellationTokenSource.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }


        /* 时间戳空闲时间
        private void Receive(object sender, SerialDataReceivedEventArgs e)
        {
            if (revBuffer.Count + BytesToRead > maxRevBufferSize)
                return;

            ReceivedTimeStamp = DateTime.Now;

            byte[] _data = new byte[BytesToRead];
            Read(_data, 0, _data.Length);
            lock (revBuffer)
            {
                revBuffer.AddRange(_data);
            }
        }

        private void StartCommunicate()
        {
            Task.Factory.StartNew(() =>
            {
                while (true)
                {
                    if (CancellationTokenSource.IsCancellationRequested)
                        break;

                    double waitIdleTime = DateTime.Now.Subtract(ReceivedTimeStamp).TotalMilliseconds;
                    if (waitIdleTime >= IdleTime)
                    {
                        if (revBuffer.Count > 0)
                        {
                            ReceiveMessageEventArgs receiveMessageEventArgs = new ReceiveMessageEventArgs(revBuffer.ToArray(), currentSentBytes, SentTimeStamp);

#if NET8_0_OR_GREATER
                            //为了AOT兼容
                            if (ReceiveMessage != null)
                                Task.Run(() => ReceiveMessage(this, receiveMessageEventArgs));
#else
                            ReceiveMessage?.BeginInvoke(this, receiveMessageEventArgs, null, null);
#endif

                            ReceiveMessageSync?.Invoke(this, receiveMessageEventArgs);
                            lock (revBuffer)
                            {
                                revBuffer.Clear();
                            }
                            currentSentBytes = null;
                        }
                        else if (currentSentBytes != null)
                        {
                            if (waitIdleTime >= Timeout)
                            {
                                if (AlreadyRetryTimes < RetryTimes)
                                {
                                    SendMessage();
                                    ReceivedTimeStamp = DateTime.Now;
                                    AlreadyRetryTimes += 1;
                                    continue;
                                }
                            }
                            else
                            {
                                Thread.Sleep(IdleTime);
                                continue;
                            }
                        }

                        //if (waitIdleTime >= SendInterval)//接收完成到发送的间隔
                        if (DateTime.Now.Subtract(SentTimeStamp).TotalMilliseconds >= SendInterval)//两次发送的间隔
                        {
                            AlreadyRetryTimes = 0;
                            currentSentBytes = GetToBeSentMessage();
                            SendMessage();
                            ReceivedTimeStamp = DateTime.Now;
                        }
                        else
                        {
                            Thread.Sleep(IdleTime);
                        }
                    }
                    else if (waitIdleTime >= IdleTime * 0.82)
                    {
                        Thread.Yield();
                    }
                    else
                    {
                        Thread.Sleep(IdleTime);
                    }
                }
                base.Close();
            }, CancellationTokenSource.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }
        */

        private void SendMessage()
        {
            if (currentSentBytes != null)
            {
                BeforeSend?.Invoke(currentSentBytes);//同步操作，影响性能
                Write(currentSentBytes, 0, currentSentBytes.Length);
                SentTimeStamp = DateTime.Now;

#if NET8_0_OR_GREATER
                //为了AOT兼容
                if (AfterSend != null)
                    Task.Run(() => AfterSend(currentSentBytes));
#else
                AfterSend?.BeginInvoke(currentSentBytes, null, null);
#endif
            }
        }

        /// <summary>
        /// 全双工发送
        /// </summary>
        private void StartSend()
        {
            Task.Factory.StartNew(() =>
            {
                while (true)
                {
                    Thread.Sleep(IdleTime);

                    if (CancellationTokenSource.IsCancellationRequested)
                        break;

                    if (DateTime.Now.Subtract(SentTimeStamp).TotalMilliseconds >= SendInterval)
                    {
                        currentSentBytes = GetToBeSentMessage();
                        SendMessage();
                    }
                }
                base.Close();
            }, CancellationTokenSource.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }

        /// <summary>
        /// 全双工接收
        /// </summary>
        private void StartReceive()
        {
            stopWatch.Restart();
            Task.Factory.StartNew(() =>
            {
                while (true)
                {
                    if (CancellationTokenSource.IsCancellationRequested)
                        break;

                    long waitIdleTime = stopWatch.ElapsedMilliseconds;
                    if (waitIdleTime >= IdleTime)
                    {
                        if (revBuffer.Count > 0)
                        {
                            ReceiveMessageEventArgs receiveMessageEventArgs = new ReceiveMessageEventArgs(revBuffer.ToArray(), currentSentBytes, SentTimeStamp);
                            
#if NET8_0_OR_GREATER
                            //为了AOT兼容
                            if (ReceiveMessage != null)
                                Task.Run(() => ReceiveMessage(this, receiveMessageEventArgs));
#else
                            ReceiveMessage?.BeginInvoke(this, receiveMessageEventArgs, null, null);
#endif

                            ReceiveMessageSync?.Invoke(this, receiveMessageEventArgs);
                            lock (revBuffer)
                            {
                                revBuffer.Clear();
                            }
                        }
                        else
                        {
                            Thread.Sleep(IdleTime);
                        }
                    }
                    else if (waitIdleTime >= IdleTime * 0.82)
                    {
                        Thread.Yield();
                    }
                    else
                    {
                        Thread.Sleep(IdleTime);
                    }
                }
                stopWatch.Stop();
            }, CancellationTokenSource.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }
    }

    public class ReceiveMessageEventArgs : EventArgs
    {
        public ReceiveMessageEventArgs(byte[] receiveBytes, byte[] sentBytes, DateTime timestampOfSent)
        {
            ReceiveBytes = receiveBytes;
            SentBytes = sentBytes;
            TimestampOfSent = timestampOfSent;
        }
        public byte[] ReceiveBytes { get; private set; }
        public byte[] SentBytes { get; private set; }
        public DateTime TimestampOfSent { get; private set; }
    }
}
