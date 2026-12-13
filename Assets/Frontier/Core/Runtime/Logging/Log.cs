using System;
using UnityEngine;

namespace Frontier.Core
{
    /// <summary>
    /// Thin logging wrapper so every line carries its module: <c>Log.Info("Weather", "front arrived")</c> prints
    /// "[Weather] front arrived". Use this instead of Debug.Log in module code. Errors fail the play-mode smoke test.
    /// </summary>
    public static class Log
    {
        /// <summary>When false, Info lines are dropped (warnings and errors always print).</summary>
        public static bool VerboseEnabled = true;

        public static void Info(string channel, string message)
        {
            if (VerboseEnabled) Debug.Log(Format(channel, message));
        }

        public static void Warn(string channel, string message) => Debug.LogWarning(Format(channel, message));

        public static void Error(string channel, string message) => Debug.LogError(Format(channel, message));

        public static void Exception(Exception e) => Debug.LogException(e);

        private static string Format(string channel, string message) => string.IsNullOrEmpty(channel) ? message : $"[{channel}] {message}";
    }
}
