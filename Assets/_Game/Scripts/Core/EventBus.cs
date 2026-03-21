using System;
using System.Collections.Generic;
using UnityEngine;

public static class EventBus
{
    // Maps event Type → combined delegate
    private static readonly Dictionary<Type, Delegate> _handlers = new();

    public static void Subscribe<T>(Action<T> handler)
    {
        var type = typeof(T);
        if (_handlers.ContainsKey(type))
            _handlers[type] = Delegate.Combine(_handlers[type], handler);
        else
            _handlers[type] = handler;
    }

    public static void Unsubscribe<T>(Action<T> handler)
    {
        var type = typeof(T);
        if (!_handlers.ContainsKey(type)) return;

        _handlers[type] = Delegate.Remove(_handlers[type], handler);
        if (_handlers[type] == null) _handlers.Remove(type);
    }

    public static void Publish<T>(T eventData)
    {
        var type = typeof(T);
        if (_handlers.TryGetValue(type, out var del))
        {
            (del as Action<T>)?.Invoke(eventData);
        }
    }

    // Safety: Call this when loading a new scene to clear stale listeners.
    public static void ClearAll()
    {
        _handlers.Clear();
        Debug.Log("[EventBus] All subscriptions cleared.");
    }
}