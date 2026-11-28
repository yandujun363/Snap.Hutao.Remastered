// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using Snap.Hutao.Remastered.Core.ExceptionService;
using System.Net.Http;

namespace Snap.Hutao.Remastered.Web.Request.Builder;

[Serializable]
public sealed class HttpContentSerializationException : Exception
{
    public HttpContentSerializationException(string? message, Exception? innerException)
        : base(message ?? GetDefaultMessage(), innerException)
    {
    }

    private HttpContentSerializationException(Exception? innerException)
        : base(GetDefaultMessage(), innerException)
    {
    }

    public static ValueTask<HttpContentSerializationException> CreateAsync(HttpContent? content, Exception? innerException)
    {
        // Telemetry removal: the response body used to be attached here and uploaded with the
        // crash report. Only the exception is kept; the body never leaves the process.
        return ValueTask.FromResult(new HttpContentSerializationException(innerException));
    }

    private static string GetDefaultMessage()
    {
        return """
            The (de-)serialization failed because of an arbitrary error. This most likely happened, 
            because an inner serializer failed to (de-)serialize the given data. 
            See the inner exception for details (if available).
            """;
    }
}