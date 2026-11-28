// Copyright (c) Snap Hutao RP. All rights reserved.
// Licensed under the MIT license.

using Microsoft.Extensions.Logging;
using System.Text;

namespace Snap.Hutao.Remastered.Core.Logging;

/// <summary>
/// <see cref="ILoggerProvider"/> that appends everything to a single local file sink.
/// </summary>
[ProviderAlias("File")]
public sealed class FileLoggerProvider : ILoggerProvider, ISupportExternalScope
{
    private readonly FileLogSink sink;

    public FileLoggerProvider(FileLogSink sink)
    {
        this.sink = sink;
    }

    public IExternalScopeProvider? ScopeProvider { get; private set; }

    public ILogger CreateLogger(string categoryName)
    {
        return new FileLogger(sink, this, categoryName);
    }

    public void SetScopeProvider(IExternalScopeProvider scopeProvider)
    {
        ScopeProvider = scopeProvider;
    }

    public void Dispose()
    {
        // The sink lives for the process lifetime; nothing to release here.
    }

    private sealed class FileLogger : ILogger
    {
        private readonly FileLogSink sink;
        private readonly FileLoggerProvider provider;
        private readonly string category;

        public FileLogger(FileLogSink sink, FileLoggerProvider provider, string category)
        {
            this.sink = sink;
            this.provider = provider;
            this.category = category;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return provider.ScopeProvider?.Push(state);
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel is not LogLevel.None;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            string message = formatter(state, exception);
            string? scopes = CollectScopes();
            if (scopes is not null)
            {
                message = $"{scopes} {message}";
            }

            sink.Write(logLevel, category, message, exception);
        }

        private string? CollectScopes()
        {
            IExternalScopeProvider? scopeProvider = provider.ScopeProvider;
            if (scopeProvider is null)
            {
                return null;
            }

            StringBuilder builder = new();
            scopeProvider.ForEachScope(static (scope, state) =>
            {
                if (scope is null)
                {
                    return;
                }

                if (state.Length > 0)
                {
                    state.Append(", ");
                }

                state.Append(scope);
            }, builder);

            return builder.Length is 0 ? null : $"[{builder}]";
        }
    }
}
