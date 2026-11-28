// Copyright (c) Snap Hutao RP. All rights reserved.
// Licensed under the MIT license.

using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace Snap.Hutao.Remastered.Core.Logging;

/// <summary>
/// Forwards <see cref="Trace"/> output into <see cref="FileLogSink"/> so that the diagnostic calls that
/// used to report to the removed telemetry SDK end up in the same local file as the structured loggers.
/// </summary>
public sealed class TraceLogListener : TraceListener
{
    private readonly FileLogSink sink;

    private TraceLogListener(FileLogSink sink)
        : base("SnapHutaoRemasteredFile")
    {
        this.sink = sink;
    }

    public static void Install(FileLogSink? sink = null)
    {
        foreach (TraceListener listener in Trace.Listeners)
        {
            if (listener is TraceLogListener)
            {
                return;
            }
        }

        Trace.Listeners.Add(new TraceLogListener(sink ?? FileLogSink.Default));
        Trace.AutoFlush = true;
    }

    public override void Write(string? message)
    {
        if (!string.IsNullOrEmpty(message))
        {
            sink.Write(LogLevel.Debug, "Trace", message, null);
        }
    }

    public override void WriteLine(string? message)
    {
        if (!string.IsNullOrEmpty(message))
        {
            sink.Write(LogLevel.Debug, "Trace", message, null);
        }
    }

    public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? message)
    {
        sink.Write(MapLevel(eventType), string.IsNullOrEmpty(source) ? "Trace" : source, message, null);
    }

    public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? format, params object?[]? args)
    {
        string? message = format is null ? null : args is null ? format : string.Format(format, args);
        TraceEvent(eventCache, source, eventType, id, message);
    }

    private static LogLevel MapLevel(TraceEventType eventType)
    {
        return eventType switch
        {
            TraceEventType.Critical or TraceEventType.Error => LogLevel.Error,
            TraceEventType.Warning => LogLevel.Warning,
            TraceEventType.Information => LogLevel.Information,
            _ => LogLevel.Debug,
        };
    }
}
