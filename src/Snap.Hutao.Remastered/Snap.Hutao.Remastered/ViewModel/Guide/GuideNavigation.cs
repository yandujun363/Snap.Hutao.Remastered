// Copyright (c) Snap Hutao RP. All rights reserved.
// Licensed under the MIT license.

namespace Snap.Hutao.Remastered.ViewModel.Guide;

public static class GuideNavigation
{
    /// <summary>
    /// The interactive step order. The enum values are persisted in the settings database, so the newly
    /// added resource step keeps its own value and the order is expressed here instead of by the number.
    /// </summary>
    private static readonly uint[] Sequence =
    [
        (uint)GuideState.Language,
        (uint)GuideState.Document,
        (uint)GuideState.Environment,
        (uint)GuideState.DataFolder,
        (uint)GuideState.CommonSetting,
        (uint)GuideState.Material,
    ];

    public static uint Normalize(uint state) => state == (uint)GuideState.Completed ? state : IndexOf(state) < 0 ? (uint)GuideState.Material : state;

    public static uint VisibleState(uint state) => state == (uint)GuideState.Completed ? (uint)GuideState.Material : Normalize(state);

    public static uint Next(uint state)
    {
        int index = IndexOf(Normalize(state));
        return index >= 0 && index < Sequence.Length - 1 ? Sequence[index + 1] : (uint)GuideState.Completed;
    }

    public static int StepIndex(uint state) => Math.Max(IndexOf(VisibleState(state)), 0);

    public static bool IsFinalStep(uint state) => VisibleState(state) == (uint)GuideState.Material;

    private static int IndexOf(uint state) => Array.IndexOf(Sequence, state);
}
