using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace CustomControl
{
    public class UdpClientHelp
    {
        UdpClient udpClient;
        IPEndPoint localIPEnd;
        IPEndPoint defaultRemoteIPEnd;
        CancellationTokenSource cancellationTokenSource;
        Dictionary<IPEndPoint, UdpBuffer> revBuffers;
        CircularList<List<UdpMsg>> pollingList;
        Queue<List<UdpMsg>> sendQueue;
        bool alternate;
        /// <summary>
        /// 消息接收事件，参数1数据，参数2远程主机
        /// </summary>
        public event Action<byte[], IPEndPoint> RevMsg;
        public int SendDelay { get; set; } = 100;
        public int IdleTime { get; set; } = 10;
        public UdpClientHelp()
        {
            udpClient = new UdpClient();
            InitClient(false);
        }

        public UdpClientHelp(IPEndPoint localIPEnd)
        {
            this.localIPEnd = localIPEnd;
            udpClient = new UdpClient(localIPEnd);
            InitClient();
        }
        public UdpClientHelp(IPEndPoint localIPEnd, IPEndPoint defaultRemoteIPEnd)
        {
            this.localIPEnd = localIPEnd;
            this.defaultRemoteIPEnd = defaultRemoteIPEnd;
            udpClient = new UdpClient(localIPEnd);
            udpClient.Connect(defaultRemoteIPEnd);
            InitClient();
        }

        public bool Bind(IPEndPoint ipe)
        {
            try
            {
                udpClient.Client.Bind(ipe);
                if (cancellationTokenSource == null || cancellationTokenSource.IsCancellationRequested)
                {
                    cancellationTokenSource = new CancellationTokenSource();
                    StartReceive();
                    StartSend();
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public bool Connect(IPEndPoint ipe)
        {
            try
            {
                defaultRemoteIPEnd = ipe;
                udpClient.Connect(ipe);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void InitClient(bool start = true)
        {
            //解决"ICMP port unreachable"的问题，即：若向一个没有相应UDP监听端口的本机地址（比如127.0.0.1）发送UDP数据包，会回复ICMP port unreachable包，而这个包会被C#的UDP Socket ReceiveFrom函数得到，并报错为“远程主机强迫关闭了一个现有连接”！
            uint IOC_IN = 0x80000000;
            uint IOC_VENDOR = 0x18000000;
            uint SIO_UDP_CONNRESET = IOC_IN | IOC_VENDOR | 12;
            udpClient.Client.IOControl((int)SIO_UDP_CONNRESET, new byte[] { Convert.ToByte(false) }, null);

            revBuffers = new Dictionary<IPEndPoint, UdpBuffer>();
            pollingList = new CircularList<List<UdpMsg>>();
            sendQueue = new Queue<List<UdpMsg>>();

            if (start)
            {
                cancellationTokenSource = new CancellationTokenSource();
                StartReceive();
                StartSend();
            }
        }

        public void CloseClient()
        {
            cancellationTokenSource?.Cancel();
            cancellationTokenSource?.Dispose();
            udpClient.Close();
        }

        private async void StartSend()
        {
            await Task.Factory.StartNew(() =>
            {
                while (true)
                {
                    Thread.Sleep(SendDelay);

                    if (cancellationTokenSource.IsCancellationRequested)
                        break;

                    List<UdpMsg> toBeSendMsgs = GetToBeSendBytes();
                    if (toBeSendMsgs != null)
                    {
                        foreach (var toBeSend in toBeSendMsgs)
                        {
                            udpClient.SendAsync(toBeSend.Msg, toBeSend.Msg.Length, toBeSend.RemoteIPEndPoint);
                        }
                    }
                }
            }, cancellationTokenSource.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }

        private List<UdpMsg> GetToBeSendBytes()
        {
            if (pollingList.Count == 0 && sendQueue.Count == 0)
                return null;

            if (pollingList.Count == 0)
            {
                alternate = true;
            }
            else if (sendQueue.Count == 0)
            {
                alternate = false;
            }

            List<UdpMsg> msg;
            if (alternate)
            {
                msg = sendQueue.Dequeue();
            }
            else
            {
                msg = pollingList.Next();
            }

            alternate = !alternate;
            return msg;
        }

        public void SendDirectly(byte[] msg, IPEndPoint remoteIPEnd)
        {
            if (msg != null && remoteIPEnd != null)
                udpClient.SendAsync(msg, msg.Length, remoteIPEnd);
        }

        public void SendDirectly(byte[] msg)
        {
            if (msg != null)
                udpClient.SendAsync(msg, msg.Length);
        }

        public void SendDirectlySync(byte[] msg)
        {
            if (msg != null)
                udpClient.Send(msg, msg.Length);
        }

        public void Send(byte[] msg, IPEndPoint remoteIPEnd)
        {
            Send(new List<UdpMsg> { new UdpMsg(msg, remoteIPEnd) });
        }

        public void Send(List<UdpMsg> msgs)
        {
            if (msgs != null && msgs.Count > 0)
                sendQueue.Enqueue(msgs);
        }

        public void Send(byte[] msg)
        {
            if (defaultRemoteIPEnd != null)
                Send(msg, defaultRemoteIPEnd);
        }

        public void Polling(byte[] msg, IPEndPoint remoteIPEnd)
        {
            Polling(new List<UdpMsg> { new UdpMsg(msg, remoteIPEnd) });
        }

        public void Polling(List<UdpMsg> msgs)
        {
            if (msgs != null && msgs.Count > 0)
                pollingList.Add(msgs);
        }

        public void Polling(byte[] msg)
        {
            if (defaultRemoteIPEnd != null)
                Polling(msg, defaultRemoteIPEnd);
        }


        private async void StartReceive()
        {
            StartHandleMsg();
            while (true)
            {
                if (cancellationTokenSource.IsCancellationRequested)
                    break;

                UdpReceiveResult receiveResult = await ReceiveAsync(udpClient, cancellationTokenSource);
                if (receiveResult.RemoteEndPoint != null)
                {
                    if (!revBuffers.ContainsKey(receiveResult.RemoteEndPoint))
                    {
                        revBuffers.Add(receiveResult.RemoteEndPoint, new UdpBuffer());
                    }
                    List<byte> _buffer = revBuffers[receiveResult.RemoteEndPoint].Buffer;
                    lock (_buffer)
                    {
                        _buffer.AddRange(receiveResult.Buffer);
                    }
                }
            }
        }

        private void StartHandleMsg()
        {
            Task.Factory.StartNew(() =>
            {
                while (true)
                {
                    if (cancellationTokenSource.IsCancellationRequested)
                        break;

                    foreach (var rev in revBuffers)
                    {
                        UdpBuffer revBuffer = rev.Value;
                        if (revBuffer.CountCache != revBuffer.Buffer.Count)
                        {
                            revBuffer.CountCache = revBuffer.Buffer.Count;
                            revBuffer.IdleWatch.Restart();
                        }
                        else
                        {
                            if (revBuffer.Buffer.Count > 0)
                            {
                                if (revBuffer.IdleWatch.ElapsedMilliseconds >= IdleTime)
                                {
                                    RevMsg.BeginInvoke(revBuffer.Buffer.ToArray(), rev.Key, null, null);
                                    lock (revBuffer.Buffer)
                                    {
                                        revBuffer.Buffer.Clear();
                                    }
                                    revBuffer.CountCache = 0;
                                }
                            }
                        }
                    }
                    Thread.Sleep(IdleTime);
                }
            }, cancellationTokenSource.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }

        public Task<UdpReceiveResult> ReceiveAsync(UdpClient client, CancellationTokenSource breakTokenSource)
        {
            return breakTokenSource.IsCancellationRequested
            ? Task<UdpReceiveResult>.Run(() => new UdpReceiveResult())
            : Task<UdpReceiveResult>.Factory.FromAsync(
              (callback, state) => client.BeginReceive(callback, state),
              (ar) =>
              {
                  ///<exception cref="ObjectDisposedException"/>
                  if (breakTokenSource.IsCancellationRequested)
                      return new UdpReceiveResult();

                  IPEndPoint remoteEP = null;
                  var buffer = client.EndReceive(ar, ref remoteEP);
                  return new UdpReceiveResult(buffer, remoteEP);
              },
              null);
        }

        private class UdpBuffer
        {
            public List<byte> Buffer { get; set; } = new List<byte>(256);
            public int CountCache { get; set; } = 0;
            public Stopwatch IdleWatch { get; set; } = new Stopwatch();
        }
    }

    public class UdpMsg
    {
        public UdpMsg(byte[] msg, IPEndPoint remoteIPEndPoint)
        {
            RemoteIPEndPoint = remoteIPEndPoint;
            Msg = msg;
        }

        public UdpMsg(byte[] msg, string ip, int port)
        {
            if (!string.IsNullOrWhiteSpace(ip) && IPAddress.TryParse(ip, out IPAddress iPAddress))
            {
                IPEndPoint remoteIPEndPoint = new IPEndPoint(iPAddress, port);
                RemoteIPEndPoint = remoteIPEndPoint;
                Msg = msg;
            }
        }

        public byte[] Msg { get; set; }
        public IPEndPoint RemoteIPEndPoint { get; set; }
    }

}
