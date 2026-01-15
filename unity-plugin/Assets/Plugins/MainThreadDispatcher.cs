using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Simple main-thread dispatcher. Attach once to a persistent GameObject (e.g., RemoteApiBootstrap).
/// </summary>
public class MainThreadDispatcher : MonoBehaviour
{
    static readonly Queue<Action> _queue = new Queue<Action>();
    public static MainThreadDispatcher Instance { get; private set; }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        // Execute queued actions
        while (true)
        {
            Action a = null;
            lock (_queue)
            {
                if (_queue.Count > 0) a = _queue.Dequeue();
            }
            if (a == null) break;
            try { a(); } catch (Exception ex) { Debug.LogException(ex); }
        }
    }

    public void Enqueue(Action action)
    {
        if (action == null) return;
        lock (_queue) _queue.Enqueue(action);
    }
}