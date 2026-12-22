using System;
using System.Threading;
using System.Threading.Tasks;
using LiveChartsCore.Kernel;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.CoreObjectsTests;

[TestClass]
public class ActionThrottlerTester
{
    [TestMethod]
    public async Task SameThread()
    {
        var runs = 0;

        Func<Task> action =
            () => Task.Run(() =>
            {
                runs++;
            });

        var throttler = new ActionThrottler(action, TimeSpan.FromMilliseconds(50));

        throttler.Call();
        throttler.Call();
        throttler.Call();
        throttler.Call();
        throttler.Call();
        throttler.Call();

        await Task.Delay(TimeSpan.FromSeconds(0.5));

        Assert.IsTrue(runs == 1 && throttler.Calls == 6);
    }

    [TestMethod]
    public async Task MultipleThreads()
    {
        var runs = 0;

        Func<Task> action =
            () => Task.Run(() =>
            {
                runs++;
            });

        var throttler = new ActionThrottler(action, TimeSpan.FromMilliseconds(50));

        new Thread(() => throttler.Call()).Start();
        new Thread(() => throttler.Call()).Start();
        new Thread(() => throttler.Call()).Start();

        await Task.WhenAll(
            Task.Factory.StartNew(() => throttler.Call()),
            Task.Factory.StartNew(() => throttler.Call()),
            Task.Factory.StartNew(() => throttler.Call()),
            Task.Run(() => throttler.Call()),
            Task.Run(() => throttler.Call()),
            Task.Run(() => throttler.Call()));

        await Task.Delay(TimeSpan.FromSeconds(0.5));

        var calls = throttler.Calls;
        Assert.IsTrue(runs == 1 && throttler.Calls == 9);
    }

    [TestMethod]
    public async Task WaitsTheDelayBeforeRunning()
    {
        var runs = 0;
        var throttler = new ActionThrottler(() => { _ = Interlocked.Increment(ref runs); return Task.CompletedTask; },
            TimeSpan.FromMilliseconds(200));

        throttler.Call();
        Assert.AreEqual(0, runs, "the action waits for the delay");

        await Task.Delay(TimeSpan.FromSeconds(1));
        Assert.AreEqual(1, runs);
    }

    [TestMethod]
    public void ZeroDelay_RunsAtOnceOnTheCallersThread()
    {
        var thread = -1;
        var throttler = new ActionThrottler(() => { thread = Environment.CurrentManagedThreadId; return Task.CompletedTask; },
            TimeSpan.Zero);

        throttler.Call();

        Assert.AreEqual(Environment.CurrentManagedThreadId, thread);
    }

    [TestMethod]
    public async Task NegativeDelay_RunsAtOnce()
    {
        // Timeout.InfiniteTimeSpan is -1 ms: a wait on it never ended, so the action never ran
        var runs = 0;
        var throttler = new ActionThrottler(() => { _ = Interlocked.Increment(ref runs); return Task.CompletedTask; },
            Timeout.InfiniteTimeSpan);

        throttler.Call();
        await Task.Delay(TimeSpan.FromMilliseconds(500));

        Assert.AreEqual(1, runs);
    }

    [TestMethod]
    public async Task TheActionCanScheduleTheNextCall()
    {
        var runs = 0;
        ActionThrottler? throttler = null;
        throttler = new ActionThrottler(() =>
        {
            if (Interlocked.Increment(ref runs) < 3) throttler!.Call();
            return Task.CompletedTask;
        }, TimeSpan.FromMilliseconds(20));

        throttler.Call();
        await Task.Delay(TimeSpan.FromSeconds(1));

        Assert.AreEqual(3, runs, "the throttler unlocks before it runs the action");
    }
}
