using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace CustomControl
{
    public class ClientSocketAsync : PropertyNotify
    {
        /// <summary>
        /// 重连时是否清除待发送缓存
        /// </summary>
        public bool IsClearCacheDuringReconnection { get; set; } = true;

        /// <summary>
        /// 目标服务器地址
        /// </summary>
        public IPEndPoint TargetServerIPE
        {
            get => targetServerIPE;
            private set
            {
                if (value != null)
                {
                    targetServerIPE = value;
                    connectArgs.RemoteEndPoint = targetServerIPE;
                }
            }
        }
        private IPEndPoint targetServerIPE;

        /// <summary>
        /// 维护的客户端Socket
        /// </summary>
        private Socket socket;

        /// <summary>
        /// Socket异步连接关键字
        /// </summary>
        private SocketAsyncEventArgs connectArgs = new SocketAsyncEventArgs();

        /// <summary>
        /// Socket异步发送关键字
        /// </summary>
        private SocketAsyncEventArgs sendArgs = new SocketAsyncEventArgs();

        /// <summary>
        /// Socket异步接收关键字
        /// </summary>
        private SocketAsyncEventArgs recieveArgs = new SocketAsyncEventArgs();

        /// <summary>
        /// 接收缓存
        /// </summary>
        private byte[] recieveBuffer = new byte[2048];

        /// <summary>
        /// 待发送消息队列
        /// </summary>
        private Queue<byte[]> TobeSent = new Queue<byte[]>();

        /// <summary>
        /// 待发送消息队列最大长度
        /// </summary>
        public int TobeSentMaxCache { get; set; } = 256;

        /// <summary>
        /// 轮询消息列表
        /// </summary>
        private CircularList<byte[]> PollingList = new CircularList<byte[]>();

        /// <summary>
        /// 发送队列切换标志
        /// </summary>
        private bool Switch = false;

        /// <summary>
        /// 消息发送定时器
        /// </summary>
        private System.Timers.Timer SendDelayed;

        /// <summary>
        /// 消息发送间隔
        /// </summary>
        public double SendIntervalTime
        {
            get => sendIntervalTime;
            set
            {
                if (value > 0 && value <= int.MaxValue)
                {
                    sendIntervalTime = value;
                    SendDelayed.Interval = sendIntervalTime;
                }
            }
        }
        private double sendIntervalTime = 100;

        /// <summary>
        /// 消息发送超时时间，未使用
        /// </summary>
        public double SendOverTime { get; set; } = 1000;

        /// <summary>
        /// 在线状态
        /// </summary>
        public bool Online { get => GetProp<bool>(); private set => SetProp(value); }
        private bool _online;

        /// <summary>
        /// 在线状态检测定时器
        /// </summary>
        private System.Threading.Timer OnlineCheckTimer;

        /// <summary>
        /// 在线检测间隔ms
        /// </summary>
        public int OnlineCheckInterval { get; set; } = 4000;

        /// <summary>
        /// 空闲计时器
        /// </summary>
        private System.Threading.Timer IdleTimer;

        /// <summary>
        /// 接收空闲时间ms(对于易中断设备)
        /// </summary>
        public int IdleTime { get; set; } = 10;

        /// <summary>
        /// 在线测试消息
        /// </summary>
        private byte[] connectedTestBytes = new byte[] { 0 };

        /// <summary>
        /// 网络连接信息
        /// </summary>
        private IPGlobalProperties IpProperties = IPGlobalProperties.GetIPGlobalProperties();


        /// <summary>
        /// 连接已建立事件
        /// </summary>
        public event Action<DateTime> ConnectionEstablished;
        /// <summary>
        /// 已在线
        /// </summary>
        public event Action<DateTime> OnlineAlready;
        /// <summary>
        /// 已离线
        /// </summary>
        public event Action<DateTime> OfflineAlready;

        /// <summary>
        /// 消息已接收事件
        /// </summary>
        public event Action<byte[]> RevMsg;

        /// <summary>
        /// 数据已接收事件
        /// </summary>
        public event Action<byte[]> DataReceived;
        /// <summary>
        /// 数据已接收事件，同步调用
        /// </summary>
        public event Action<byte[]> DataReceivedSync;

        /// <summary>
        /// 数据已发送事件
        /// </summary>
        public event Action<byte[]> AfterSend;

        public ClientSocketAsync()
        {
            connectArgs.Completed += ConnectComplete;
            connectArgs.UserToken = new ClientUserToken();

            sendArgs.Completed += IOComplete;
            sendArgs.UserToken = new ClientUserToken();

            recieveArgs.Completed += IOComplete;
            recieveArgs.UserToken = new ClientUserToken();
            recieveArgs.SetBuffer(recieveBuffer, 0, recieveBuffer.Length);

            //发送间隔
            SendDelayed = new System.Timers.Timer();
            SendDelayed.Elapsed += SendDelayed_Elapsed;
            SendDelayed.Interval = SendIntervalTime;

            //接收空闲计时
            IdleTimer = new System.Threading.Timer(HandleMsg);

            //在线状态检测间隔
            OnlineCheckTimer = new System.Threading.Timer(OnlineCheckTimer_Elapsed);
        }

        /// <summary>
        /// 客户端初始化
        /// </summary>
        /// <param name="ipe">ip地址与端口</param>
        /// <param name="sendIntervalTime">消息最小发送间隔</param>
        /// <param name="sendOverTime">消息发送超时间隔</param>
        public ClientSocketAsync(IPEndPoint ipe, int sendIntervalTime = 100, int sendOverTime = 1000) : this()
        {
            //初始化套接字
            TargetServerIPE = ipe;
            SendIntervalTime = sendIntervalTime;
            SendOverTime = sendOverTime;
            StartConnect();
        }

        public void StartConnect()
        {
            if (TargetServerIPE is null)
                return;

            OnlineCheckTimer.Change(1000, OnlineCheckInterval);
        }

        public void StartConnect(string ip, int port)
        {
            if (IPAddress.TryParse(ip, out IPAddress iPAddress))
            {
                TargetServerIPE = new IPEndPoint(iPAddress, port);
                OnlineCheckTimer.Change(1000, OnlineCheckInterval);
            }
        }

        public void StartConnect(IPEndPoint IPEnd)
        {
            if (IPEnd is null)
                return;

            TargetServerIPE = IPEnd;
            OnlineCheckTimer.Change(1000, OnlineCheckInterval);
        }

        /// <summary>
        /// 修改目标IP和端口并重连
        /// </summary>
        public void ChangeIPPortAndReconnect(string ip, int port)
        {
            if (IPAddress.TryParse(ip, out IPAddress iPAddress))
            {
                Disconnect();
                socket = null;
                TargetServerIPE = new IPEndPoint(iPAddress, port);
                OnlineCheckTimer.Change(1000, OnlineCheckInterval);
            }
        }

        /// <summary>
        /// 修改IPEndPoint并重连
        /// </summary>
        public void ChangeIPEndPointAndReconnect(IPEndPoint IPEnd)
        {
            if (IPEnd != null)
            {
                Disconnect();
                socket = null;
                TargetServerIPE = IPEnd;
                OnlineCheckTimer.Change(1000, OnlineCheckInterval);
            }
        }

        /// <summary>
        /// 重连
        /// </summary>
        public void Reconnect()
        {
            Disconnect();
            socket = null;
            StartConnect();
        }

        /// <summary>
        /// 发送数据
        /// </summary>
        public void Send(byte[] b)
        {
            TobeSent.Enqueue(b);
        }

        /// <summary>
        /// 直接发送数据
        /// </summary>
        public void SendDirectly(byte[] b)
        {
            if (socket?.Connected == true && Online)
                socket?.Send(b);
        }

        /// <summary>
        /// 设置轮询数据
        /// </summary>
        /// <param name="index"></param>
        /// <param name="data"></param>
        /// <returns></returns>
        public bool Polling(byte[] message)
        {
            if (PollingList.IsFull)
                return false;
            if (PollingList.Contains(message))
                return false;

            PollingList.Add(message);
            return true;
        }

        /// <summary>
        /// 发送缓存里是否包含某条待发送消息
        /// </summary>
        /// <param name="message"></param>
        /// <returns></returns>
        public bool ContainsTobeSentMessage(byte[] message)
        {
            return message == null ? false : TobeSent.Contains(message);
        }

        /// <summary>
        /// 移除轮询
        /// </summary>
        public bool RemovePolling(byte[] message)
        {
            if (PollingList.Contains(message))
            {
                PollingList.Remove(message);
                return true;
            }
            return false;
        }

        /// <summary>
        /// 移除发送
        /// </summary>
        public bool RemoveSend(byte[] message)
        {
            if (TobeSent.Contains(message))
            {
                TobeSent = new Queue<byte[]>(TobeSent.Where(msg => msg != message));
                return true;
            }
            return false;
        }

        /// <summary>
        /// 清除发送数据
        /// </summary>
        public void ClearSend()
        {
            TobeSent.Clear();
        }

        /// <summary>
        /// 清理轮询
        /// </summary>
        public void ClearPolling()
        {
            PollingList.Clear();
        }

        /// <summary>
        /// 清除全部发送数据，包括轮询数据
        /// </summary>
        public void ClearAll()
        {
            TobeSent.Clear();
            PollingList.Clear();
        }

        /// <summary>
        /// 关闭Socket
        /// </summary>
        public void Close()
        {
            ClearAll();
            CloseSocket();
        }

        public void Dispose()
        {
            Close();
            IdleTimer.Dispose();
            OnlineCheckTimer.Dispose();
            SendDelayed.Dispose();
            connectArgs.Dispose();
            sendArgs.Dispose();
            recieveArgs.Dispose();
            socket?.Dispose();
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public void Disconnect()
        {
            ClearSend();
            CloseSocket();
        }

        /// <summary>
        /// 关闭Socket
        /// </summary>
        private void CloseSocket()
        {
            IdleTimer.Change(-1, -1);
            OnlineCheckTimer.Change(System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);
            SendDelayed.Stop();
            try
            {
                socket?.Shutdown(SocketShutdown.Both);
            }
            catch { }

            socket?.Close();
            Online = false;
        }

        /// <summary>
        /// 在线状态检测定时器
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void OnlineCheckTimer_Elapsed(object state)
        {
            OnlineCheck();
        }

        public bool IsClientConnected()
        {
            if (socket?.Connected == true)
            {
                foreach (TcpConnectionInformation c in IpProperties.GetActiveTcpConnections())
                {
                    if (socket.Connected
                     && c.LocalEndPoint.Equals(socket.LocalEndPoint)
                     && c.RemoteEndPoint.Equals(socket.RemoteEndPoint))
                    {
                        return c.State == TcpState.Established;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// 在线检测
        /// </summary>
        private void OnlineCheck()
        {
            Online = IsClientConnected();

            if (!Online)
            {
                Connect();
            }

            if (Online && !_online)
            {
                OnlineAlready?.Invoke(DateTime.Now);
            }
            else if (!Online && _online)
            {
                OfflineAlready?.Invoke(DateTime.Now);
            }
            _online = Online;
        }

        /// <summary>
        /// 在线检测
        /// </summary>
        //private void OnlineCheck()
        //{
        //    if (socket != null)
        //    {
        //        if (TobeSent.Count <= 0 && PollingList.Count <= 0
        //            && !(connectArgs.UserToken as ClientUserToken).IsUsing
        //            && !(sendArgs.UserToken as ClientUserToken).IsUsing)
        //        {
        //            //当发送池为空时，在线检测程序发送检测字节
        //            Online = this.IsConnected();
        //        }
        //        else
        //        {
        //            Online = socket.Connected; //当发送池不为空时，发送的字节本身具备检测性质
        //        }
        //    }
        //    else
        //    {
        //        Online = false;
        //    }

        //    if (!Online)
        //    {
        //        Connect();
        //    }
        //}

        /// <summary>
        /// 判断连接状态
        /// </summary>
        /// <returns></returns>
        //private bool IsConnected()
        //{
        //    int sendByteNum = 0;
        //    // This is how you can determine whether a socket is still connected.
        //    bool blockingState = socket.Blocking;
        //    try
        //    {
        //        socket.Blocking = false;
        //        sendByteNum = socket.Send(connectedTestBytes);
        //    }
        //    catch (SocketException e)
        //    {
        //        // 10035 == WSAEWOULDBLOCK
        //        if (e.NativeErrorCode.Equals(10035))
        //        {
        //            //Console.WriteLine("Still Connected, but the Send would block");
        //            return true;
        //        }
        //        else
        //        {
        //            //Console.WriteLine("Disconnected: error code {0}!", e.NativeErrorCode);
        //            return false;
        //        }
        //    }
        //    catch (Exception) { }
        //    finally
        //    {
        //        if (socket != null)
        //            socket.Blocking = blockingState;
        //    }

        //    if (sendByteNum > 0) return true;
        //    else return false;
        //}

        /// <summary>
        /// 建立连接
        /// </summary>
        private void Connect()
        {
            SendDelayed.Stop();

            ClientUserToken connectToken = connectArgs.UserToken as ClientUserToken;
            if (connectToken.IsUsing)
                return;

            if (!(sendArgs.UserToken as ClientUserToken).IsUsing)
            {
                Socket temp = socket;
                socket = new Socket(TargetServerIPE.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                //temp?.Shutdown(SocketShutdown.Both);
                temp?.Close();

                connectToken.IsUsing = true;
                bool willRaiseEvent = socket.ConnectAsync(connectArgs);
                if (!willRaiseEvent)
                {
                    ProcessConnect(connectArgs);
                }
            }
            else
            {
                try { socket?.Shutdown(SocketShutdown.Both); } catch { }
            }
        }

        /// <summary>
        /// 连接完成
        /// </summary>
        private void ConnectComplete(Object sender, SocketAsyncEventArgs e)
        {
            ProcessConnect(e);
        }

        /// <summary>
        /// 处理连接
        /// </summary>
        private void ProcessConnect(SocketAsyncEventArgs e)
        {
            (e.UserToken as ClientUserToken).IsUsing = false;

            if (e.SocketError == SocketError.IsConnected || e.SocketError == SocketError.Success)
            {
                if (IsClearCacheDuringReconnection)
                {
                    TobeSent.Clear();
                }

                DateTime _now = DateTime.Now;
                ConnectionEstablished?.Invoke(_now);
                (sendArgs.UserToken as ClientUserToken).ConnectTime = _now;

                //设置Keep-Alive参数
                //socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
                socket.IOControl(IOControlCode.KeepAliveValues, GetKeepAliveParam(1, 3900, 390), null);

                bool willRaiseEvent = socket.ReceiveAsync(recieveArgs);
                if (!willRaiseEvent)
                {
                    ProcessReceive(recieveArgs);
                }

                SendDelayed.Start();
                Online = socket.Connected;
            }
            else
            {
                Online = false;
            }
        }

        /// <summary>
        /// 生成KeepAlive参数
        /// </summary>
        /// <param name="onOff">是否开启KeepAlive</param>
        /// <param name="keepAliveTime">在这个时间间隔内没有数据交互，则发探测包 毫秒</param>
        /// <param name="keepAliveInterval">发探测包时间间隔 毫秒</param>
        /// <returns></returns>
        private byte[] GetKeepAliveParam(uint onOff, uint keepAliveTime, uint keepAliveInterval)
        {
            uint dummy = 0;
            byte[] inOptionValues = new byte[Marshal.SizeOf(dummy) * 3];
            BitConverter.GetBytes(onOff).CopyTo(inOptionValues, 0);
            BitConverter.GetBytes(keepAliveTime).CopyTo(inOptionValues, Marshal.SizeOf(dummy));
            BitConverter.GetBytes(keepAliveInterval).CopyTo(inOptionValues, Marshal.SizeOf(dummy) * 2);
            return inOptionValues;

            //byte[] buffer = new byte[12];
            //BitConverter.GetBytes(onOff).CopyTo(buffer, 0);
            //BitConverter.GetBytes(keepAliveTime).CopyTo(buffer, 4);
            //BitConverter.GetBytes(keepAliveInterval).CopyTo(buffer, 8);
            //return buffer;
        }

        /// <summary>
        /// 收发完成
        /// </summary>
        private void IOComplete(object sender, SocketAsyncEventArgs e)
        {
            switch (e.LastOperation)
            {
                case SocketAsyncOperation.Receive:
                    ProcessReceive(e);
                    break;
                case SocketAsyncOperation.Send:
                    ProcessSend(e);
                    break;
                default:
                    break;
            }
        }

        /// <summary>
        /// 处理接收
        /// </summary>
        private void ProcessReceive(SocketAsyncEventArgs e)
        {
            if (e.BytesTransferred > 0 && e.SocketError == SocketError.Success)
            {
                IdleTimer.Change(-1, -1);
                byte[] data = new byte[e.BytesTransferred];
                Array.Copy(e.Buffer, e.Offset, data, 0, e.BytesTransferred);
                DataReceived?.BeginInvoke(data, null, null);

                ClientUserToken _clientUserToken = recieveArgs.UserToken as ClientUserToken;
                lock (_clientUserToken.Buffer)
                {
                    _clientUserToken.Buffer.AddRange(data);
                }
                IdleTimer.Change(IdleTime, -1);

                DataReceivedSync?.Invoke(data);

                try
                {
                    bool willRaiseEvent = socket.ReceiveAsync(recieveArgs);
                    if (!willRaiseEvent)
                    {
                        ProcessReceive(recieveArgs);
                    }
                }
                catch (Exception) { }
            }
        }

        private void HandleMsg(object state)
        {
            ClientUserToken _clientUserToken = recieveArgs.UserToken as ClientUserToken;
            RevMsg?.BeginInvoke(_clientUserToken.Buffer.ToArray(), null, null);
            lock (_clientUserToken.Buffer)
            {
                _clientUserToken.Buffer.Clear();
            }
        }

        /// <summary>
        /// 数据发送
        /// </summary>
        private void SendDelayed_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            if (!Online) return;
            if (socket == null) return;
            if (sendArgs == null) return;
            if (TobeSent.Count <= 0 && PollingList.Count <= 0) return;

            if (TobeSent.Count <= 0) Switch = false;
            else if (PollingList.Count <= 0) Switch = true;

            ClientUserToken sendToken = sendArgs.UserToken as ClientUserToken;

            if (!sendToken.IsUsing)
            {
                SendDelayed.Stop();

                byte[] b = null;
                if (Switch)
                {
                    b = TobeSent.Peek();
                    Switch = false;
                }
                else
                {
                    b = PollingList.Next();
                    Switch = true;
                }

                //复用sendArgs
                sendArgs.SetBuffer(b, 0, b.Length);
                sendToken.IsUsing = true;
                bool willRaiseEvent = socket.SendAsync(sendArgs);
                if (!willRaiseEvent)
                {
                    ProcessSend(sendArgs);
                }

                AfterSend?.Invoke(b);
            }
        }

        /// <summary>
        /// 处理发送
        /// </summary>
        private void ProcessSend(SocketAsyncEventArgs e)
        {
            ClientUserToken token = (ClientUserToken)e.UserToken;
            token.IsUsing = false;
            //发送成功
            if (e.SocketError == SocketError.Success && e.BytesTransferred > 0)
            {
                if (!Switch)
                {
                    TobeSent.Dequeue();
                }
                SendDelayed.Start();
            }
            else
            {
                //重连
                //Reconnect();
            }
        }
    }

    public class ClientUserToken
    {
        /// <summary>
        /// 远程地址
        /// </summary>
        public IPEndPoint Remote { get; set; }
        /// <summary>
        /// 通信SOKET
        /// </summary>
        public Socket CurrentSocket { get; set; }
        /// <summary>
        /// 连接时间
        /// </summary>
        public DateTime ConnectTime { get; set; }
        /// <summary>
        /// 数据缓存区
        /// </summary>
        public List<byte> Buffer { get; set; } = new List<byte>();
        /// <summary>
        /// 异步套接字是否在使用
        /// </summary>
        public bool IsUsing { get; set; }
    }
}
