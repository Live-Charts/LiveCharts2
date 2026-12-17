using System.Collections.Concurrent;
using System.Diagnostics.Tracing;

// The runtime's GCAllocationTick events (one about every 100 KB allocated, with the type that crossed the mark),
// summed by type: where the bytes of a benchmark go. Sampled, so only the large shares are reliable.
internal sealed class AllocTypes : EventListener
{
    public readonly ConcurrentDictionary<string, long> Bytes = new();
    public volatile bool On;

    protected override void OnEventSourceCreated(EventSource source)
    {
        if (source.Name == "Microsoft-Windows-DotNETRuntime")
            EnableEvents(source, EventLevel.Verbose, (EventKeywords)0x1); // GC keyword
    }

    protected override void OnEventWritten(EventWrittenEventArgs e)
    {
        if (!On || !e.EventName!.StartsWith("GCAllocationTick")) return;
        var type = e.Payload![e.PayloadNames!.IndexOf("TypeName")] as string ?? "?";
        // the listener's own allocations
        if (type is "MoreEventInfo" || type.StartsWith("System.Diagnostics.Tracing.")) return;
        var amount = Convert.ToInt64(e.Payload[e.PayloadNames.IndexOf("AllocationAmount64")]);
        Bytes.AddOrUpdate(type, amount, (_, v) => v + amount);
    }
}
