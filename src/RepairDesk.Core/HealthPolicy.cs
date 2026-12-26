namespace Tesselware.RepairDesk.Core;

public static class HealthPolicy
{
    public static HealthState GetDriveState(double freeRatio) => freeRatio switch
    {
        < 0.10 => HealthState.Attention,
        _ => HealthState.Good
    };

    public static HealthState GetMemoryState(double availableRatio) => availableRatio switch
    {
        < 0.10 => HealthState.Attention,
        _ => HealthState.Good
    };

    public static HealthState GetOverallState(IEnumerable<HealthCheckItem> checks)
    {
        var states = checks.Select(check => check.State).ToArray();
        if (states.Contains(HealthState.Attention))
        {
            return HealthState.Attention;
        }

        return states.Length == 0 ? HealthState.Info : HealthState.Good;
    }
}
