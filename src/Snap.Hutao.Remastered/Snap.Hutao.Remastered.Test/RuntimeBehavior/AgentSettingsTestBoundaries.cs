// Replace only app-specific paths, Windows credentials, and telemetry.
// File access, JSON, observation, retries, and file watching use production code.
namespace Snap.Hutao.Remastered.Core.AI.IO
{
    internal static class WellKnownLocations { public static string Settings { get; set; } = string.Empty; }
}
namespace Snap.Hutao.Remastered.Service.AI.Settings
{
    internal static class AgentCredentialStore
    {
        public static int SaveCalls;
        public static Action? BeforeLoad;
        public static Action? BeforeSave;
        public static void Load(AgentSettings settings) { BeforeLoad?.Invoke(); }
        public static void Save(AgentSettings settings)
        {
            Interlocked.Increment(ref SaveCalls);
            BeforeSave?.Invoke();
        }
    }
}
