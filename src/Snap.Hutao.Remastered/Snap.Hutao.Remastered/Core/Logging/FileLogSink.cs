// Copyright (c) Snap Hutao RP. All rights reserved.
// Licensed under the MIT license.

using Microsoft.Extensions.Logging;
using System.IO;
using System.Text;

namespace Snap.Hutao.Remastered.Core.Logging;

/// <summary>
/// Append-only local log sink shared by the logging provider and the <see cref="System.Diagnostics.Trace"/>
/// forwarder.
/// </summary>
/// <remarks>
/// The previous build reported diagnostics to a third party. This fork keeps every line on the machine:
/// files are written to <c>{data directory}/logs</c>, one file per day with a size cap, and files older
/// than <see cref="RetainedFileDays"/> are deleted on the next write. IO failures are swallowed on purpose —
/// logging must never be able to take the application down.
/// </remarks>
public sealed class FileLogSink
{
    private const long MaximumFileBytes = 8L * 1024 * 1024;
    private const int RetainedFileDays = 7;
    private const string FileNamePrefix = "SnapHutaoRemastered-";
    private const string FileNameExtension = ".log";

    private static readonly Lazy<FileLogSink> LazyDefault = new(Create);

    private readonly object gate = new();
    private readonly string folderPath;

    private StreamWriter? writer;
    private string? currentFilePath;
    private long currentFileBytes;

    private FileLogSink(string folderPath)
    {
        this.folderPath = folderPath;
    }

    public static FileLogSink Default => LazyDefault.Value;

    public string FolderPath => folderPath;

    public string? CurrentFilePath
    {
        get
        {
            lock (gate)
            {
                return currentFilePath;
            }
        }
    }

    public void Write(LogLevel level, string category, string? message, Exception? exception)
    {
        string line = FormatLine(level, category, message, exception);

        lock (gate)
        {
            try
            {
                EnsureWriter();
                writer?.Write(line);
                currentFileBytes += Encoding.UTF8.GetByteCount(line);
                writer?.Flush();
            }
            catch
            {
                // A log write must never surface as an application failure. Drop the line instead.
                CloseWriter();
            }
        }
    }

    private static FileLogSink Create()
    {
        string folderPath;
        try
        {
            folderPath = Path.Combine(HutaoRuntime.DataDirectory, "logs");
        }
        catch
        {
            folderPath = Path.Combine(Path.GetTempPath(), "SnapHutaoRemastered", "logs");
        }

        return new(folderPath);
    }

    private static string FormatLine(LogLevel level, string category, string? message, Exception? exception)
    {
        StringBuilder builder = new((message?.Length ?? 0) + 96);
        builder.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
            .Append(" [")
            .Append(LevelText(level))
            .Append("] ")
            .Append(string.IsNullOrEmpty(category) ? "App" : category)
            .Append(": ")
            .Append(message ?? string.Empty)
            .AppendLine();

        if (exception is not null)
        {
            builder.AppendLine(exception.ToString());
        }

        return builder.ToString();
    }

    private static string LevelText(LogLevel level)
    {
        return level switch
        {
            LogLevel.Trace => "TRACE",
            LogLevel.Debug => "DEBUG",
            LogLevel.Information => "INFO ",
            LogLevel.Warning => "WARN ",
            LogLevel.Error => "ERROR",
            LogLevel.Critical => "FATAL",
            _ => "     ",
        };
    }

    private void EnsureWriter()
    {
        if (writer is not null && currentFileBytes < MaximumFileBytes)
        {
            return;
        }

        CloseWriter();
        Directory.CreateDirectory(folderPath);
        TrimStaleFiles();

        currentFilePath = AllocateFilePath();
        FileStream stream = new(currentFilePath, FileMode.Append, FileAccess.Write, FileShare.Read, 4096);
        currentFileBytes = stream.Length;
        writer = new StreamWriter(stream, new UTF8Encoding(false));
    }

    private string AllocateFilePath()
    {
        string stamp = DateTime.Now.ToString("yyyyMMdd");
        for (int index = 0; index < 1000; index++)
        {
            string candidate = Path.Combine(folderPath, $"{FileNamePrefix}{stamp}-{index:D3}{FileNameExtension}");
            FileInfo info = new(candidate);
            if (!info.Exists || info.Length < MaximumFileBytes)
            {
                return candidate;
            }
        }

        return Path.Combine(folderPath, $"{FileNamePrefix}{stamp}-{DateTime.Now:HHmmss}{FileNameExtension}");
    }

    private void TrimStaleFiles()
    {
        try
        {
            DateTime threshold = DateTime.Now.AddDays(-RetainedFileDays);
            foreach (string file in Directory.EnumerateFiles(folderPath, $"{FileNamePrefix}*{FileNameExtension}"))
            {
                try
                {
                    if (File.GetLastWriteTime(file) < threshold)
                    {
                        File.Delete(file);
                    }
                }
                catch
                {
                    // A locked or already removed file is not worth reporting.
                }
            }
        }
        catch
        {
            // Enumeration of a folder that is being changed by another instance is harmless.
        }
    }

    private void CloseWriter()
    {
        try
        {
            writer?.Dispose();
        }
        catch
        {
            // Nothing useful can be done when the underlying stream is already broken.
        }
        finally
        {
            writer = null;
            currentFilePath = null;
            currentFileBytes = 0;
        }
    }
}
