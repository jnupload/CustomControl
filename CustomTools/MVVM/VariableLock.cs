using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace CustomControl
{
    public class VariableLock
    {
        private Dictionary<string, BlockInfo> Locks = new Dictionary<string, BlockInfo>();
        private Dictionary<int, BlockInfo> Locks_IntKey = new Dictionary<int, BlockInfo>();
        //private Dictionary<string, List<string>> Batches = new Dictionary<string, List<string>>();

        public VariableLock()
        {
            //AddBatches();
        }

        //private void AddBatches()
        //{
        //    BindingFlags bindingFlags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        //    MemberInfo[] members = this.GetType().GetMembers(bindingFlags);

        //    foreach (MemberInfo member in members)
        //    {
        //        if (member.MemberType != MemberTypes.Field && member.MemberType != MemberTypes.Property)
        //            continue;

        //        LockBatchAttribute attribute = Attribute.GetCustomAttribute(member, typeof(LockBatchAttribute)) as LockBatchAttribute;
        //        if (attribute is null)
        //            continue;
        //        if (string.IsNullOrWhiteSpace(attribute.Tag))
        //            continue;

        //        if (!Batches.ContainsKey(attribute.Tag))
        //        {
        //            Batches.Add(attribute.Tag, new());
        //        }
        //        Batches[attribute.Tag].Add(member.Name);

        //        if (!Locks.ContainsKey(member.Name))
        //        {
        //            Locks.Add(member.Name, new());
        //        }
        //    }
        //}

#if NET6_0_OR_GREATER
        /// <summary>
        /// 变量是否阻塞
        /// </summary>
        /// <param name="variable">变量</param>
        /// <param name="variableName">自动变量名</param>
        /// <returns></returns>
        public bool IsLocked(object variable, [CallerArgumentExpression(nameof(variable))] string variableName = "")
        {
            return IsLocked(variableName);
        }
#endif

        /// <summary>
        /// 变量是否阻塞
        /// </summary>
        /// <param name="variableName">变量名</param>
        public bool IsLocked(string variableName)
        {
            if (string.IsNullOrWhiteSpace(variableName))
                return false;
            if (!Locks.ContainsKey(variableName))
                return false;

            return Locks[variableName].IsLocked;
        }

        /// <summary>
        /// 变量是否阻塞
        /// </summary>
        /// <param name="key">key</param>
        public bool IsLocked(int key)
        {
            if (!Locks_IntKey.ContainsKey(key))
                return false;

            return Locks_IntKey[key].IsLocked;
        }

#if NET6_0_OR_GREATER
        /// <summary>
        /// 变量是否可用
        /// </summary>
        /// <param name="variable">变量</param>
        /// <param name="variableName">自动变量名</param>
        /// <returns></returns>
        public bool IsUnlocked(object variable, [CallerArgumentExpression(nameof(variable))] string variableName = "")
        {
            return IsUnlocked(variableName);
        }
#endif

        /// <summary>
        /// 变量是否可用
        /// </summary>
        /// <param name="variableName">变量名</param>
        public bool IsUnlocked(string variableName)
        {
            if (string.IsNullOrWhiteSpace(variableName))
                return true;
            if (!Locks.ContainsKey(variableName))
                return true;

            return !Locks[variableName].IsLocked;
        }

        /// <summary>
        /// 变量是否可用
        /// </summary>
        /// <param name="key">key</param>
        public bool IsUnlocked(int key)
        {
            if (!Locks_IntKey.ContainsKey(key))
                return true;

            return !Locks_IntKey[key].IsLocked;
        }


#if NET6_0_OR_GREATER
        /// <summary>
        /// 解除对变量更新的阻塞
        /// </summary>
        /// <param name="variable">变量</param>
        /// <param name="token">解锁的令牌标志</param>
        /// <param name="variableName">变量名</param>
        public void UnBlock(object variable, object token, [CallerArgumentExpression(nameof(variable))] string variableName = "")
        {
            UnBlock(variableName, token);
        }
#endif

        /// <summary>
        /// 解除对变量更新的阻塞
        /// </summary>
        /// <param name="variableName">变量名</param>
        /// <param name="token">解锁的令牌标志</param>
        public void UnBlock(string variableName, object token)
        {
            if (string.IsNullOrWhiteSpace(variableName))
                return;
            if (!Locks.ContainsKey(variableName))
                return;

            if (Locks[variableName].Token == token)
                Locks[variableName].IsLocked = false;
        }

        /// <summary>
        /// 解除对key更新的阻塞
        /// </summary>
        /// <param name="key">key</param>
        /// <param name="token">解锁的令牌标志</param>
        public void UnBlock(int key, object token)
        {
            if (!Locks_IntKey.ContainsKey(key))
                return;

            if (Locks_IntKey[key].Token == token)
                Locks_IntKey[key].IsLocked = false;
        }

#if NET6_0_OR_GREATER
        /// <summary>
        /// 解除对变量更新的阻塞，无需令牌
        /// </summary>
        /// <param name="variable">变量</param>
        /// <param name="token">解锁的令牌标志</param>
        /// <param name="variableName">变量名</param>
        public void UnBlockNoReason(object variable, [CallerArgumentExpression(nameof(variable))] string variableName = "")
        {
            UnBlockNoReason(variableName);
        }
#endif

        /// <summary>
        /// 解除对变量更新的阻塞，无需令牌
        /// </summary>
        /// <param name="variableName">变量名</param>
        /// <param name="token">解锁的令牌标志</param>
        public void UnBlockNoReason(string variableName)
        {
            if (string.IsNullOrWhiteSpace(variableName))
                return;
            if (!Locks.ContainsKey(variableName))
                return;

            Locks[variableName].IsLocked = false;
        }

        /// <summary>
        /// 解除对key更新的阻塞，无需令牌
        /// </summary>
        /// <param name="key">key</param>
        /// <param name="token">解锁的令牌标志</param>
        public void UnBlockNoReason(int key)
        {
            if (!Locks_IntKey.ContainsKey(key))
                return;

            Locks_IntKey[key].IsLocked = false;
        }

        /// <summary>
        /// 解除对某批变量更新的阻塞
        /// </summary>
        /// <param name="batchTag">批次标签</param>
        /// <param name="token">解锁的令牌标志</param>
        //public void UnBlockByBatch(string batchTag, object token)
        //{
        //    if (string.IsNullOrWhiteSpace(batchTag))
        //        return;
        //    if (!Batches.ContainsKey(batchTag))
        //        return;

        //    foreach (string variableName in Batches[batchTag])
        //    {
        //        if (Locks[variableName].Token == token)
        //            Locks[variableName].IsLocked = false;
        //    }
        //}

        /// <summary>
        /// 解除对全部变量更新的阻塞
        /// </summary>
        /// <param name="token">解锁的令牌标志</param>
        public void UnBlockAll(object token)
        {
            foreach (var blockInfo in Locks)
            {
                if (blockInfo.Value.Token == token)
                    blockInfo.Value.IsLocked = false;
            }

            foreach (var blockInfo in Locks_IntKey)
            {
                if (blockInfo.Value.Token == token)
                    blockInfo.Value.IsLocked = false;
            }
        }

        /// <summary>
        /// 解除对全部变量更新的阻塞，无需令牌
        /// </summary>
        public void UnBlockAllNoReason()
        {
            foreach (var blockInfo in Locks)
            {
                blockInfo.Value.IsLocked = false;
            }

            foreach (var blockInfo in Locks_IntKey)
            {
                blockInfo.Value.IsLocked = false;
            }
        }


#if NET6_0_OR_GREATER
        /// <summary>
        /// 阻塞变量的更新
        /// </summary>
        /// <param name="variable">变量</param>
        /// <param name="variableName">变量名</param>
        /// <param name="token">锁定的令牌标志</param>
        public void Block(object variable, object token, [CallerArgumentExpression(nameof(variable))] string variableName = "")
        {
            Block(variableName, token);
        }
#endif

        /// <summary>
        /// 阻塞变量的更新
        /// </summary>
        /// <param name="variableName">变量名</param>
        /// <param name="token">锁定的令牌标志</param>
        public void Block(string variableName, object token)
        {
            if (string.IsNullOrWhiteSpace(variableName))
                return;
            if (!Locks.ContainsKey(variableName))
            {
                Locks.Add(variableName, new());
            }

            Locks[variableName].IsLocked = true;
            Locks[variableName].Token = token;
        }

        /// <summary>
        /// 阻塞key的更新
        /// </summary>
        /// <param name="key">key</param>
        /// <param name="token">锁定的令牌标志</param>
        public void Block(int key, object token)
        {
            if (!Locks_IntKey.ContainsKey(key))
            {
                Locks_IntKey.Add(key, new());
            }

            Locks_IntKey[key].IsLocked = true;
            Locks_IntKey[key].Token = token;
        }

        /// <summary>
        /// 根据批次阻塞变量的更新
        /// </summary>
        /// <param name="batchTag">批次标签</param>
        /// <param name="token">锁定的令牌标志</param>
        //public void BlockByBatch(string batchTag, object token)
        //{
        //    if (string.IsNullOrWhiteSpace(batchTag))
        //        return;
        //    if (!Batches.ContainsKey(batchTag))
        //        return;

        //    foreach (string variableName in Batches[batchTag])
        //    {
        //        Locks[variableName].IsLocked = true;
        //        Locks[variableName].Token = token;
        //    }
        //}

        /// <summary>
        /// 阻塞全部变量更新
        /// </summary>
        /// <param name="token">锁定的令牌标志</param>
        public void BlockAll(object token)
        {
            foreach (var blockInfo in Locks)
            {
                blockInfo.Value.IsLocked = true;
                blockInfo.Value.Token = token;
            }

            foreach (var blockInfo in Locks_IntKey)
            {
                blockInfo.Value.IsLocked = true;
                blockInfo.Value.Token = token;
            }
        }

        class BlockInfo
        {
            public bool IsLocked { get; set; }
            public object Token { get; set; }
        }
    }
}
