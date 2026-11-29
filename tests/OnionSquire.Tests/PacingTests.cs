using System.Threading;
using OnionSquire.Services;
using Xunit;

namespace OnionSquire.Tests;

public class PacingTests
{
    [Fact]
    public void Pacing_CanExecuteTransfer_ReturnsTrueInitially()
    {
        Pacing.Reset();
        Pacing.Enabled = true;

        bool allowedFirst = Pacing.CanExecuteTransfer();
        Assert.True(allowedFirst);

        // Immediate subsequent call should be throttled
        bool allowedImmediate = Pacing.CanExecuteTransfer();
        Assert.False(allowedImmediate);
    }

    [Fact]
    public void Pacing_WhenDisabled_AlwaysReturnsTrue()
    {
        Pacing.Enabled = false;

        Assert.True(Pacing.CanExecuteTransfer());
        Assert.True(Pacing.CanExecuteTransfer());

        Pacing.Enabled = true;
    }
}
