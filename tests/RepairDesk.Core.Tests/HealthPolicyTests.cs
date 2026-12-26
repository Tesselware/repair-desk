using Xunit;
using Tesselware.RepairDesk.Core;

namespace Tesselware.RepairDesk.Core.Tests;

public sealed class HealthPolicyTests
{
    [Fact]
    public void Low_disk_space_requires_attention()
    {
        Assert.Equal(HealthState.Attention, HealthPolicy.GetDriveState(0.09));
    }

    [Fact]
    public void Healthy_disk_space_is_good()
    {
        Assert.Equal(HealthState.Good, HealthPolicy.GetDriveState(0.25));
    }

    [Fact]
    public void Low_memory_requires_attention()
    {
        Assert.Equal(HealthState.Attention, HealthPolicy.GetMemoryState(0.05));
    }

    [Fact]
    public void Overall_state_is_attention_when_any_check_needs_attention()
    {
        var checks = new[]
        {
            new HealthCheckItem("os", "Windows", "", HealthState.Good, "11"),
            new HealthCheckItem("disk", "Диск", "", HealthState.Attention, "9%")
        };

        Assert.Equal(HealthState.Attention, HealthPolicy.GetOverallState(checks));
    }

    [Fact]
    public void Empty_checks_have_info_state()
    {
        Assert.Equal(HealthState.Info, HealthPolicy.GetOverallState(Array.Empty<HealthCheckItem>()));
    }
}

