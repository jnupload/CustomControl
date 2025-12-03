using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace CustomControl
{
    public class ServerSocketAsync
    {
        int m_maxConnectNum;    //最大连接数  
        int m_revBufferSize;    //最大接收字节数  
        BufferManager m_bufferManager;
        const int opsToAlloc = 2;
        Socket listenSocket;            //监听Socket  
        SocketAsyncEventArgsPool m_pool;
        int m_clientCount;              //连接的客户端数量  
        Semaphore m_maxNumberAcceptedClients;

        List<ServerUserToken> m_clients; //客户端列表  

        System.Timers.Timer CheckOnlineTimer;

        #region 定义委托  

        /// <summary>  
        /// 客户端连接数量变化时触发  
        /// </summary>  
        /// <param name="num">当前增加客户的个数(用户退出时为负数,增加时为正数,一般为1)</param>  
        /// <param name="token">增加用户的信息</param>  
        public delegate void OnClientNumberChange(int num, ServerUserToken token);

        /// <summary>  
        /// 接收到客户端的数据  
        /// </summary>  
        /// <param name="token">客户端</param>  
        /// <param name="buff">客户端数据</param>  
        public delegate void OnReceiveData(ServerUserToken token, List<byte> bufferList);

        #endregion

        #region 定义事件  
        /// <summary>  
        /// 客户端连接数量变化事件  
        /// </summary>  
        public event OnClientNumberChange ClientNumberChange;

        /// <summary>  
        /// 接收到客户端的数据事件  
        /// </summary>  
        public event OnReceiveData ReceiveClientData;

        #endregion

        #region 定义属性  

        /// <summary>  
        /// 获取客户端列表  
        /// </summary>  
        public List<ServerUserToken> ClientList { get { return m_clients; } }

        #endregion

        /// <summary>  
        /// 构造函数  
        /// </summary>  
        /// <param name="numConnections">最大连接数</param>  
        /// <param name="receiveBufferSize">缓存区大小</param>  
        public ServerSocketAsync(IPEndPoint ipe, int numConnections, int receiveBufferSize)
        {
            m_clientCount = 0;
            m_maxConnectNum = numConnections;
            m_revBufferSize = receiveBufferSize;
            // 分配缓冲区，以便最大数量的套接字可以同时向套接字发送一个未完成的读写操作   
            m_bufferManager = new BufferManager(receiveBufferSize * numConnections * opsToAlloc, receiveBufferSize);

            m_pool = new SocketAsyncEventArgsPool(numConnections);
            m_maxNumberAcceptedClients = new Semaphore(numConnections, numConnections);

            Init();
            Start(ipe);

            CheckOnlineTimer = new System.Timers.Timer();
            CheckOnlineTimer.Interval = 4000;
            CheckOnlineTimer.Elapsed += CheckOnline;
            CheckOnlineTimer.Start();
        }

        /// <summary>
        /// 在线检测
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void CheckOnline(object sender, System.Timers.ElapsedEventArgs e)
        {
            if (m_clients.Count <= 0) return;

            foreach (ServerUserToken token in m_clients)
            {
                token.Online = token._Online;
                token._Online = false;
            }
        }

        /// <summary>  
        /// 初始化  
        /// </summary>  
        public void Init()
        {
            // 分配一个大字节缓冲区，所有I/O操作都使用一个缓冲区.  这有助于防止记忆碎片
            m_bufferManager.InitBuffer();
            m_clients = new List<ServerUserToken>();
            // 预先分配SocketAsyncEventArgs对象池
            SocketAsyncEventArgs readWriteEventArg;

            for (int i = 0; i < m_maxConnectNum; i++)
            {
                //预先分配一组可重用的SocketAsyncEventArgs
                readWriteEventArg = new SocketAsyncEventArgs();
                readWriteEventArg.Completed += new EventHandler<SocketAsyncEventArgs>(IO_Completed);
                readWriteEventArg.UserToken = new ServerUserToken();

                // 将缓冲池中的字节缓冲区分配给SocketAsyncEventArg对象
                m_bufferManager.SetBuffer(readWriteEventArg);
                // 将SocketAsyncEventArg添加到池中
                m_pool.Push(readWriteEventArg);
            }
        }

        /// <summary>  
        /// 启动服务  
        /// </summary>  
        /// <param name="localEndPoint">服务器将在其上侦听连接请求的终结点</param>  
        public bool Start(IPEndPoint localEndPoint)
        {
            try
            {
                m_clients.Clear();
                //创建侦听传入连接的套接字
                listenSocket = new Socket(localEndPoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                listenSocket.Bind(localEndPoint);
                //100个连接启动服务器
                listenSocket.Listen(m_maxConnectNum);
                //监听插座上的post接收
                StartAccept(null);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 开始接受来自客户端的连接请求的操作
        /// </summary>
        /// <param name="acceptArgs">在服务器的侦听套接字上发出接受操作时要使用的上下文对象</param>
        public void StartAccept(SocketAsyncEventArgs acceptArgs)
        {
            if (acceptArgs == null)
            {
                acceptArgs = new SocketAsyncEventArgs();
                acceptArgs.Completed += new EventHandler<SocketAsyncEventArgs>(acceptArgs_Completed);
            }
            else
            {
                //必须清除套接字，因为正在重用上下文对象
                acceptArgs.AcceptSocket = null;
            }

            m_maxNumberAcceptedClients.WaitOne();
            if (!listenSocket.AcceptAsync(acceptArgs))
            {
                ProcessAccept(acceptArgs);
            }
        }

        /// <summary>  
        /// 停止服务  
        /// </summary>  
        public void Stop()
        {
            CheckOnlineTimer.Stop();

            foreach (ServerUserToken token in m_clients)
            {
                try
                {
                    token.CurrentSocket.Shutdown(SocketShutdown.Both);
                }
                catch (Exception) { }
            }
            try
            {
                listenSocket.Shutdown(SocketShutdown.Both);
            }
            catch (Exception) { }

            listenSocket.Close();
            int c_count = m_clients.Count;
            lock (m_clients) { m_clients.Clear(); }

            ClientNumberChange?.Invoke(-c_count, null);

        }

        /// <summary>
        /// 此方法是与关联的回调方法套接字.sync操作，并在接受操作完成时调用
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void acceptArgs_Completed(object sender, SocketAsyncEventArgs e)
        {
            ProcessAccept(e);
        }

        private void ProcessAccept(SocketAsyncEventArgs e)
        {
            //获取接受的客户端连接的套接字，并将其放入ReadEventArg对象用户令牌中 
            SocketAsyncEventArgs ReceiveArgs = m_pool.Pop();
            ServerUserToken userToken = ReceiveArgs.UserToken as ServerUserToken;
            userToken.ConnectTime = DateTime.Now;
            userToken.CurrentSocket = e.AcceptSocket;
            userToken.Remote = (IPEndPoint)e.AcceptSocket.RemoteEndPoint;
            userToken.CurrentSocketAsyncEventArgs = ReceiveArgs;

            //接收套接字关联发送套接字
            userToken.AssociatedSocketAsyncEventArgs = new SocketAsyncEventArgs();
            //发送套接字与接收套接字相互关联
            userToken.AssociatedSocketAsyncEventArgs.UserToken = new ServerUserToken() { AssociatedSocketAsyncEventArgs = ReceiveArgs };
            userToken.AssociatedSocketAsyncEventArgs.Completed += IO_Completed;

            foreach (ServerUserToken receiveToken in m_clients)
            {
                //如果客户端列表里有相同IPEndPoint，则为已断开的连接，关闭并释放资源
                if (receiveToken.Remote.Equals(userToken.Remote))
                {
                    CloseClientSocket(receiveToken.CurrentSocketAsyncEventArgs);
                    break;
                }
            }

            Interlocked.Increment(ref m_clientCount);
            lock (m_clients) { m_clients.Add(userToken); }

            ClientNumberChange?.Invoke(1, userToken);

            try
            {
                if (!e.AcceptSocket.ReceiveAsync(ReceiveArgs))
                {
                    ProcessReceive(ReceiveArgs);
                }
            }
            catch (Exception) { }

            // 接受下一个连接请求
            if (e.SocketError == SocketError.OperationAborted) return;
            StartAccept(e);
        }

        /// <summary>
        /// 每当套接字上的接收或发送操作完成时，就会调用此方法
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e">与已完成的接收操作关联的SocketAsyncEventArg</param>
        private void IO_Completed(object sender, SocketAsyncEventArgs e)
        {
            // 确定刚刚完成的操作类型并调用关联的处理程序
            switch (e.LastOperation)
            {
                case SocketAsyncOperation.Receive:
                    ProcessReceive(e);
                    break;
                case SocketAsyncOperation.Send:
                    ProcessSend(e);
                    break;
                default:
                    throw new ArgumentException("The last operation completed on the socket was not a receive or send");
            }
        }

        /// <summary>
        /// 此方法在异步接收操作完成时调用
        /// 如果远程主机关闭了连接，则套接字将关闭。
        /// 如果接收到数据，则将数据回显到客户端。
        /// </summary>
        /// <param name="e"></param>
        private void ProcessReceive(SocketAsyncEventArgs e)
        {
            ServerUserToken token = (ServerUserToken)e.UserToken;

            // 检查远程主机是否关闭了连接
            if (e.BytesTransferred > 0 && e.SocketError == SocketError.Success)
            {
                token._Online = true;

                //读取数据  
                byte[] data = new byte[e.BytesTransferred];
                Array.Copy(e.Buffer, e.Offset, data, 0, e.BytesTransferred);
                token.Buffer.AddRange(data);

                ReceiveClientData?.Invoke(token, token.Buffer);

                try
                {
                    //继续接收
                    if (!token.CurrentSocket.ReceiveAsync(e))
                        this.ProcessReceive(e);
                }
                catch (Exception) { }
            }
            else
            {
                CloseClientSocket(e);
            }
        }

        /// <summary>
        /// 此方法在异步发送操作完成时调用
        /// </summary>
        private void ProcessSend(SocketAsyncEventArgs e)
        {
            ServerUserToken token = e.UserToken as ServerUserToken;
            token.IsUsing = false;

            if (e.SocketError == SocketError.Success) { }
            else
            {
                CloseClientSocket(token.AssociatedSocketAsyncEventArgs);
            }
        }

        /// <summary>
        /// 关闭连接
        /// </summary>
        /// <param name="e"></param>
        private void CloseClientSocket(SocketAsyncEventArgs e)
        {
            ServerUserToken token = e.UserToken as ServerUserToken;

            lock (m_clients) { m_clients.Remove(token); }
            //如果有事件,则调用事件,发送客户端数量变化通知  
            if (ClientNumberChange != null)
                ClientNumberChange(-1, token);
            // close the socket associated with the client  
            try
            {
                token.CurrentSocket.Shutdown(SocketShutdown.Send);
            }
            catch (Exception) { }
            token.CurrentSocket.Close();
            token.CurrentSocket.Dispose();
            // decrement the counter keeping track of the total number of clients connected to the server  
            Interlocked.Decrement(ref m_clientCount);
            m_maxNumberAcceptedClients.Release();
            // Free the SocketAsyncEventArg so they can be reused by another client  
            e.UserToken = new ServerUserToken();
            m_pool.Push(e);
        }

        /// <summary>  
        /// 对数据进行打包,然后再发送  
        /// </summary>  
        /// <param name="token"></param>  
        /// <param name="message"></param>  
        /// <returns></returns>  
        public void SendMessage(ServerUserToken token, byte[] message)
        {
            if (token == null || token.CurrentSocket == null || !token.CurrentSocket.Connected)
                return;

            ServerUserToken sendToken = token.AssociatedSocketAsyncEventArgs.UserToken as ServerUserToken;

            if (sendToken.IsUsing == true) return;

            token.AssociatedSocketAsyncEventArgs.SetBuffer(message, 0, message.Length);  //将数据放置进去.  
            sendToken.IsUsing = true;
            try
            {
                bool willRaiseEvent = token.CurrentSocket.SendAsync(token.AssociatedSocketAsyncEventArgs);
                if (!willRaiseEvent)
                {
                    ProcessSend(token.AssociatedSocketAsyncEventArgs);
                }
            }
            catch (Exception) { }

        }
    }
}
