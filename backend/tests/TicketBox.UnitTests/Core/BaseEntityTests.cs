using TicketBox.Core.Common;
using Xunit;

namespace TicketBox.UnitTests.Core;

public class BaseEntityTests
{
    // Simple entity used to exercise the abstract base behavior.
    private sealed class SampleEntity : BaseEntity;

    [Fact]
    public void NewEntity_GeneratesNonEmptyId()
    {
        var entity = new SampleEntity();

        Assert.NotEqual(Guid.Empty, entity.Id);
    }

    [Fact]
    public void TwoEntities_HaveDistinctIds()
    {
        var first = new SampleEntity();
        var second = new SampleEntity();

        Assert.NotEqual(first.Id, second.Id);
    }
}
