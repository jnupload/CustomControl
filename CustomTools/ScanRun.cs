using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CustomControl
{
    /// <summary>
    /// 周期扫描运行
    /// </summary>
    public class ScanRun
    {
        private CancellationTokenSource CTS;
        private Task task;

        /// <summary>
        /// 默认扫描间隔
        /// </summary>
        public int Inteval { get; set; } = 15;

        /// <summary>
        /// 顺序执行的扫描事件
        /// </summary>
        public event Action SequentialScanning;

        private void Scanning()
        {
            while (true)
            {
                Thread.Sleep(Inteval);

                if (CTS.IsCancellationRequested)
                    break;

                SequentialScanning();
            }
        }

        /// <summary>
        /// 扫描状态
        /// </summary>
        public bool IsEnable
        {
            get
            {
                if (task == null)
                    return false;

                return !task.IsCompleted;
            }
        }

        /// <summary>
        /// 启动扫描
        /// </summary>
        public void Start()
        {
            if (IsEnable)
                return;

            if (SequentialScanning == null)
                return;

            CTS = new CancellationTokenSource();
            task = Task.Factory.StartNew(Scanning, CTS.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }

        /// <summary>
        /// 停止扫描
        /// </summary>
        public void Stop()
        {
            CTS?.Cancel();
            CTS?.Dispose();
        }

        /// <summary>
        /// 定时器历史缓存
        /// </summary>
        Dictionary<string, DateTime> TimerHistory = new Dictionary<string, DateTime>();

        /// <summary>
        /// 沿历史缓存
        /// </summary>
        Dictionary<string, bool> EdgeHistory = new Dictionary<string, bool>();

        /// <summary>
        /// 接通延时定时器
        /// </summary>
        /// <param name="input">输入</param>
        /// <param name="pt">预设时间</param>
        /// <param name="name">定时器名称</param>
        /// <returns>是否接通</returns>
        public bool TimerON(bool input, double pt, string name)
        {
            if (!TimerHistory.ContainsKey(name))
            {
                TimerHistory.Add(name, DateTime.Now);
            }

            if (input)
            {
                if (DateTime.Now.Subtract(TimerHistory[name]).TotalMilliseconds >= pt)
                {
                    return true;
                }
            }
            else
            {
                TimerHistory[name] = DateTime.Now;
            }

            return false;
        }

        /// <summary>
        /// 接通延时定时器
        /// </summary>
        /// <param name="input">输入</param>
        /// <param name="pt">预设时间</param>
        /// <param name="name">定时器名称</param>
        /// <returns>是否接通</returns>
        public bool TimerON(bool input, TimeSpan pt, string name)
        {
            if (!TimerHistory.ContainsKey(name))
            {
                TimerHistory.Add(name, DateTime.Now);
            }

            if (input)
            {
                if (DateTime.Now.Subtract(TimerHistory[name]) >= pt)
                {
                    return true;
                }
            }
            else
            {
                TimerHistory[name] = DateTime.Now;
            }

            return false;
        }

        /// <summary>
        /// 接通延时定时器
        /// </summary>
        /// <param name="input">输入</param>
        /// <param name="pt">预设时间</param>
        /// <param name="name">定时器名称</param>
        /// <returns>是否接通</returns>
        public bool TimerON(bool input, double pt, out double et, string name)
        {
            if (!TimerHistory.ContainsKey(name))
            {
                TimerHistory.Add(name, DateTime.Now);
            }

            if (input)
            {
                var timeCount = DateTime.Now.Subtract(TimerHistory[name]).TotalMilliseconds;
                if (timeCount >= pt)
                {
                    et = pt;
                    return true;
                }
                et = timeCount;
            }
            else
            {
                et = 0;
                TimerHistory[name] = DateTime.Now;
            }

            return false;
        }

        /// <summary>
        /// 接通延时定时器
        /// </summary>
        /// <param name="input">输入</param>
        /// <param name="pt">预设时间</param>
        /// <param name="name">定时器名称</param>
        /// <returns>是否接通</returns>
        public bool TimerON(bool input, TimeSpan pt, out TimeSpan et, string name)
        {
            if (!TimerHistory.ContainsKey(name))
            {
                TimerHistory.Add(name, DateTime.Now);
            }

            if (input)
            {
                var timeCount = DateTime.Now.Subtract(TimerHistory[name]);
                if (timeCount >= pt)
                {
                    et = pt;
                    return true;
                }
                et = timeCount;
            }
            else
            {
                et = TimeSpan.Zero;
                TimerHistory[name] = DateTime.Now;
            }

            return false;
        }

        /// <summary>
        /// 循环接通延时定时器
        /// </summary>
        /// <param name="input">输入</param>
        /// <param name="pt">预设时间</param>
        /// <param name="name">定时器名称</param>
        /// <returns>是否接通</returns>
        public bool TimerONCycle(bool input, double pt, string name)
        {
            string _name = $"ONCycle_{name}";

            if (!TimerHistory.ContainsKey(_name))
            {
                TimerHistory.Add(_name, DateTime.Now);
            }

            if (input)
            {
                if (DateTime.Now.Subtract(TimerHistory[_name]).TotalMilliseconds >= pt)
                {
                    TimerHistory[_name] = DateTime.Now;
                    return true;
                }
            }
            else
            {
                TimerHistory[_name] = DateTime.Now;
            }

            return false;
        }

        /// <summary>
        /// 循环接通延时定时器
        /// </summary>
        /// <param name="input">输入</param>
        /// <param name="pt">预设时间</param>
        /// <param name="name">定时器名称</param>
        /// <returns>是否接通</returns>
        public bool TimerONCycle(bool input, TimeSpan pt, string name)
        {
            string _name = $"ONCycle_{name}";

            if (!TimerHistory.ContainsKey(_name))
            {
                TimerHistory.Add(_name, DateTime.Now);
            }

            if (input)
            {
                if (DateTime.Now.Subtract(TimerHistory[_name]) >= pt)
                {
                    TimerHistory[_name] = DateTime.Now;
                    return true;
                }
            }
            else
            {
                TimerHistory[_name] = DateTime.Now;
            }

            return false;
        }

        /// <summary>
        /// 首次接通，循环接通延时定时器
        /// </summary>
        /// <param name="input">输入</param>
        /// <param name="pt">预设时间</param>
        /// <param name="name">定时器名称</param>
        /// <returns>是否接通</returns>
        public bool TimerONCycle_FirstON(bool input, double pt, string name)
        {
            string _name = $"ONCycle_FirstON_{name}";

            if (!TimerHistory.ContainsKey(_name))
            {
                TimerHistory.Add(_name, DateTime.Now);
            }

            if (RisingEdge(input, _name))
            {
                TimerHistory[_name] = DateTime.Now;
                return true;
            }

            if (input)
            {
                if (DateTime.Now.Subtract(TimerHistory[_name]).TotalMilliseconds >= pt)
                {
                    TimerHistory[_name] = DateTime.Now;
                    return true;
                }
            }
            else
            {
                TimerHistory[_name] = DateTime.Now;
            }

            return false;
        }

        /// <summary>
        /// 首次接通，循环接通延时定时器
        /// </summary>
        /// <param name="input">输入</param>
        /// <param name="pt">预设时间</param>
        /// <param name="name">定时器名称</param>
        /// <returns>是否接通</returns>
        public bool TimerONCycle_FirstON(bool input, TimeSpan pt, string name)
        {
            string _name = $"ONCycle_FirstON_{name}";

            if (!TimerHistory.ContainsKey(_name))
            {
                TimerHistory.Add(_name, DateTime.Now);
            }

            if (RisingEdge(input, _name))
            {
                TimerHistory[_name] = DateTime.Now;
                return true;
            }

            if (input)
            {
                if (DateTime.Now.Subtract(TimerHistory[_name]) >= pt)
                {
                    TimerHistory[_name] = DateTime.Now;
                    return true;
                }
            }
            else
            {
                TimerHistory[_name] = DateTime.Now;
            }

            return false;
        }

        /// <summary>
        /// 上升沿
        /// </summary>
        /// <param name="input">输入</param>
        /// <param name="name">上升沿名称</param>
        /// <returns>沿判断结果</returns>
        public bool RisingEdge(bool input, string name)
        {
            if (!EdgeHistory.ContainsKey(name))
            {
                EdgeHistory.Add(name, false);
            }

            bool _history = EdgeHistory[name];
            EdgeHistory[name] = input;

            if (input && !_history)
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// 下降沿
        /// </summary>
        /// <param name="input">输入</param>
        /// <param name="name">下降沿名称</param>
        /// <returns>沿判断结果</returns>
        public bool FallingEdge(bool input, string name)
        {
            if (!EdgeHistory.ContainsKey(name))
            {
                EdgeHistory.Add(name, false);
            }

            bool _history = EdgeHistory[name];
            EdgeHistory[name] = input;

            if (!input && _history)
            {
                return true;
            }

            return false;
        }
    }
}
