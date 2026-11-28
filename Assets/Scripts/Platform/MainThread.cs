using System;
using System.Collections;
using System.Collections.Concurrent;
using UnityEngine;

/// <summary>
/// Runs SDK callbacks (which may come from Java threads) on Unity's main thread, and delays actions.
/// </summary>
public class MainThread : MonoBehaviour
{
    private static MainThread instance;
    private static readonly ConcurrentQueue<Action> Queue = new ConcurrentQueue<Action>();

    /// <summary>Call once from the main thread before any Post (Services.Init does).</summary>
    public static void Ensure()
    {
        if (instance != null)
            return;
        var go = new GameObject("MainThread");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MainThread>();
    }

    /// <summary>Safe from any thread.</summary>
    public static void Post(Action action)
    {
        if (action != null)
            Queue.Enqueue(action);
    }

    /// <summary>Main thread only.</summary>
    public static void Delay(float seconds, Action action)
    {
        Ensure();
        instance.StartCoroutine(DelayRoutine(seconds, action));
    }

    private static IEnumerator DelayRoutine(float seconds, Action action)
    {
        yield return new WaitForSecondsRealtime(seconds);
        action?.Invoke();
    }

    private void Update()
    {
        while (Queue.TryDequeue(out var action))
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }
}
