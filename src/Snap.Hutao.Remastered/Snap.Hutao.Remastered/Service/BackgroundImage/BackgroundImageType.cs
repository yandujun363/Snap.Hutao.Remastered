// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

namespace Snap.Hutao.Remastered.Service.BackgroundImage;

[ExtendedEnum]
public enum BackgroundImageType
{
    [LocalizationKey(nameof(SH.ServiceBackgroundImageTypeNone))]
    None,

    [LocalizationKey(nameof(SH.ServiceBackgroundImageTypeLocalFolder))]
    LocalFolder,

}