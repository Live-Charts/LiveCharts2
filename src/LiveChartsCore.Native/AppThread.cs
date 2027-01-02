// The MIT License(MIT)
//
// Copyright(c) 2021 Alberto Rodriguez Orozco & LiveCharts Contributors
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using System.Collections.Concurrent;
using LiveChartsCore.Exports;

namespace LiveChartsCore.Native;

/// <summary>
/// The thread of the app that uses the library, the one of its user interface. The timers of LiveCharts run in other threads, what
/// they need from the app waits here until the app calls <see cref="RunPending"/>.
/// </summary>
internal static class AppThread
{
    private static readonly ConcurrentQueue<Action> s_pending = [];
    private static readonly object s_sync = new();
    private static bool s_isRunning;
    private static int s_id;

    /// <summary>The app starts, the current thread is the one that it uses.</summary>
    public static void Start()
    {
        lock (s_sync)
        {
            s_id = Environment.CurrentManagedThreadId;
            s_isRunning = true;
        }
    }

    /// <summary>The functions of the app will not exist, when this returns no thread is using them. It is called from any thread.</summary>
    public static void Stop()
    {
        lock (s_sync)
        {
            s_id = 0;
            s_isRunning = false;
            s_pending.Clear();
        }
    }

    /// <summary>Runs an action in the thread of the app, now when it is the current one.</summary>
    public static void Run(Action action)
    {
        if (Environment.CurrentManagedThreadId == s_id)
        {
            action();
            return;
        }

        lock (s_sync)
        {
            if (!s_isRunning) return;

            s_pending.Enqueue(action);
            Host.Wake();
        }
    }

    /// <summary>Runs what is waiting. What an action adds waits for the next call, so the app always continues.</summary>
    public static void RunPending()
    {
        for (var count = s_pending.Count; count > 0 && s_pending.TryDequeue(out var action); count--) action();
    }
}
