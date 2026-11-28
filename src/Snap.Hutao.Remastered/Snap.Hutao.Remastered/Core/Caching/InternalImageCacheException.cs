// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using Snap.Hutao.Remastered.Core.ExceptionService;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Snap.Hutao.Remastered.Core.Caching;

internal sealed class InternalImageCacheException : Exception, IInternalException
{
    private InternalImageCacheException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    private InternalImageCacheException(string message, bool isResourceUnavailable = false)
        : base(message)
    {
        IsResourceUnavailable = isResourceUnavailable;
    }

    /// <summary>
    /// Gets whether the static-resource host answered that it does not provide the file (404/410).
    /// Public mirrors serve a subset of the assets, so this is not a download failure.
    /// </summary>
    public bool IsResourceUnavailable { get; }

    [StackTraceHidden]
    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static InternalImageCacheException Throw(string message, Exception innerException)
    {
        throw new InternalImageCacheException(message, innerException);
    }

    [StackTraceHidden]
    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static InternalImageCacheException Throw(string message)
    {
        throw new InternalImageCacheException(message);
    }

    [StackTraceHidden]
    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static InternalImageCacheException ThrowResourceUnavailable(Uri uri)
    {
        throw new InternalImageCacheException($"'{uri.OriginalString}': the static resource host does not provide this file.", isResourceUnavailable: true);
    }
}
