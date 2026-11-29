using System.Text;
using UnityEngine;

/// <summary>Simple gameplay analytics (spec §13). No personal data.</summary>
public interface IAnalytics
{
    void Log(string eventName, params (string key, object value)[] parameters);
}

/// <summary>Writes events to the console in development builds (editor, desktop; also mirrors Firebase on Android).</summary>
public class LogAnalytics : IAnalytics
{
    public void Log(string eventName, params (string key, object value)[] parameters)
    {
        if (!Debug.isDebugBuild)
            return;
        var sb = new StringBuilder("[analytics] ").Append(eventName);
        foreach (var (key, value) in parameters)
            sb.Append(' ').Append(key).Append('=').Append(value);
        Debug.Log(sb.ToString());
    }
}
