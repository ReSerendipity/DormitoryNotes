using System;
using System.Collections.Generic;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 全局事件总线。各系统通过事件通信，不直接互相引用。
    /// 事件使用 readonly struct（值类型）以避免 GC 分配。
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, Delegate> _handlers = new();

        /// <summary>
        /// 订阅事件。
        /// </summary>
        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            Type type = typeof(T);
            if (_handlers.TryGetValue(type, out Delegate? existing))
                _handlers[type] = Delegate.Combine(existing, handler)!;
            else
                _handlers[type] = handler;
        }

        /// <summary>
        /// 取消订阅事件。
        /// </summary>
        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            if (_handlers.TryGetValue(typeof(T), out Delegate? existing))
            {
                Delegate? result = Delegate.Remove(existing, handler);
                if (result == null)
                    _handlers.Remove(typeof(T));
                else
                    _handlers[typeof(T)] = result;
            }
        }

        /// <summary>
        /// 发布事件。所有订阅者会被同步调用。
        /// </summary>
        public static void Publish<T>(T eventData) where T : struct
        {
            if (_handlers.TryGetValue(typeof(T), out Delegate? existing))
                (existing as Action<T>)?.Invoke(eventData);
        }

        /// <summary>
        /// 清除所有订阅。仅用于场景切换或测试重置。
        /// </summary>
        public static void ClearAll()
        {
            _handlers.Clear();
        }
    }
}
