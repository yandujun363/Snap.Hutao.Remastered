// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using Snap.Hutao.Remastered.ViewModel.User;

namespace Snap.Hutao.Remastered.Service.Game.Launching;

public sealed class GameIdentity
{
    public UserAndUid? UserAndUid { get; init; }

    public static GameIdentity Create(UserAndUid? userAndUid)
    {
        return new()
        {
            UserAndUid = userAndUid,
        };
    }

    public static GameIdentity Create()
    {
        return new();
    }
}