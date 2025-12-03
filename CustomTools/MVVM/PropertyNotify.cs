using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CustomControl
{
    public abstract class PropertyNotify : VariableLock, INotifyPropertyChanged
    {
        private Dictionary<string, object> PropValues = new Dictionary<string, object>();

        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>
        /// 写入属性值
        /// </summary>
        /// <param name="newValue">写入的新值</param>
        /// <param name="isForce">是否强制写入</param>
        /// <param name="propName">属性名</param>
        public virtual void SetProp(object newValue, [CallerMemberName] string propName = "")
        {
            if (PropValues.ContainsKey(propName))
            {
                if (object.Equals(PropValues[propName], newValue))
                {
                    return;
                }
                PropValues[propName] = newValue;
            }
            else
            {
                lock (propName)//利用字符串暂留
                {
                    if (!PropValues.ContainsKey(propName))
                    {
                        PropValues.Add(propName, newValue);
                    }
                }
            }

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }

        /// <summary>
        /// 写入属性值
        /// </summary>
        /// <param name="newValue">写入的新值</param>
        /// <param name="isForce">是否强制写入</param>
        /// <param name="propName">属性名</param>
        /// <returns>写入值与旧值是否相同</returns>
        public virtual bool SetProp(object newValue, bool isForce, [CallerMemberName] string propName = "")
        {
            bool isSame = false;
            if (PropValues.ContainsKey(propName))
            {
                isSame = object.Equals(PropValues[propName], newValue);
                if (isForce || !isSame)
                {
                    PropValues[propName] = newValue;
                }
                else
                {
                    return true;
                }
            }
            else
            {
                lock (propName)//利用字符串暂留
                {
                    if (!PropValues.ContainsKey(propName))
                    {
                        PropValues.Add(propName, newValue);
                    }
                }
            }

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
            return isSame;
        }

        /// <summary>
        /// 获取属性值
        /// </summary>
        /// <typeparam name="T">属性类型</typeparam>
        /// <param name="propName">属性名</param>
        /// <returns>属性值</returns>
        public virtual T GetProp<T>([CallerMemberName] string propName = "")
        {
            if (!PropValues.ContainsKey(propName))
            {
                lock (propName)//利用字符串暂留
                {
                    if (!PropValues.ContainsKey(propName))
                    {
                        PropValues.Add(propName, default(T));
                    }
                }
            }

            return (T)PropValues[propName];
        }

    }
}
