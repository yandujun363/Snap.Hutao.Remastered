// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using Snap.Hutao.Remastered.Core.LifeCycle;
using Snap.Hutao.Remastered.Core.LifeCycle.InterProcess.Model;
using System.Collections.Immutable;

namespace Snap.Hutao.Remastered.Core.Text.Json;

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(HutaoActivationArguments))]
[JsonSerializable(typeof(ToastNotificationRequest))]
[JsonSerializable(typeof(ElevationStatusResponse))]
[JsonSerializable(typeof(Void))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(long))]
[JsonSerializable(typeof(JsonElement))]
internal sealed partial class InterProcessJsonContext : JsonSerializerContext;
