using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace CustomControl
{
    public class ServerUserToken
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
        /// 当前异步套接字
        /// </summary>
        public SocketAsyncEventArgs CurrentSocketAsyncEventArgs { get; set; }

        /// <summary>
        /// 关联的异步套接字
        /// </summary>
        public SocketAsyncEventArgs AssociatedSocketAsyncEventArgs { get; set; }

        /// <summary>
        /// 此异步套接字是否正在进行传输
        /// </summary>
        public bool IsUsing { get; set; }

        /// <summary>
        /// 在线状态
        /// </summary>
        public bool Online;

        /// <summary>
        /// 在线检测辅助位
        /// </summary>
        internal bool _Online;

    }
}
