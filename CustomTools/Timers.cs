using System;
using System.Collections.Generic;

namespace CustomControl
{
    public static class Timers
    {
        /// <summary>
        /// 计时器动作集合
        /// </summary>
        private static Dictionary<string, System.Timers.Timer> timers = new Dictionary<string, System.Timers.Timer>();
        private static Dictionary<Action, System.Timers.Timer> actimers = new Dictionary<Action, System.Timers.Timer>();

        /// <summary>
        /// 关闭所有计时器
        /// </summary>
        public static void CloseAll()
        {
            foreach (var k in timers)
            {
                k.Value.Stop();
            }

            foreach (var k in actimers)
            {
                k.Value.Stop();
            }
        }

        public static void Timer(string timerName, double interval, Action act)
        {
            if (!timers.ContainsKey(timerName))
            {
                timers.Add(timerName, new System.Timers.Timer());
                timers[timerName].Elapsed += (o, e) => { act.Invoke(); };
            }
            timers[timerName].AutoReset = false;
            timers[timerName].Interval = interval;
            timers[timerName].Start();
        }

        public static void Timer(double interval, Action act)
        {
            if (!actimers.ContainsKey(act))
            {
                actimers.Add(act, new System.Timers.Timer());
                actimers[act].Elapsed += (o, e) => { act.Invoke(); };
            }
            actimers[act].AutoReset = false;
            actimers[act].Interval = interval;
            actimers[act].Start();
        }
    }
}
