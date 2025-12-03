using System.Collections.Generic;
using System.Threading;

namespace CustomControl
{
    public static class Delayed
    {
        private static Dictionary<object, DelayedInfo> DelayedInfos = new Dictionary<object, DelayedInfo>();

        public static void SetOFF(object obj)
        {
            if (!DelayedInfos.ContainsKey(obj))
            {
                Add(obj);
                return;
            }

            DelayedInfos[obj].DelayTimer.Change(Timeout.Infinite, Timeout.Infinite);
            DelayedInfos[obj].Result = false;
        }

        public static void SetON(object obj, int delayTime = 4000)
        {
            SetOFF(obj);
            DelayedInfos[obj].DelayTimer.Change(delayTime, Timeout.Infinite);
        }

        public static bool IsON(object obj)
        {
            if (!DelayedInfos.ContainsKey(obj))
                return true;

            return DelayedInfos[obj].Result;
        }


        private static void Add(object obj)
        {
            DelayedInfos.Add(obj, new DelayedInfo
            {
                DelayTimer = new Timer((o) => { DelayedInfos[obj].Result = true; }),
                Result = false
            });
        }

        class DelayedInfo
        {
            public Timer DelayTimer;
            public bool Result;
        }
    }
}
