using System.Net.Sockets;
using RefLab.Infrastructure.Persistence;

namespace RefLab.Infrastructure.Tests.Persistence;

/// <summary>
/// The classification of the failures of SQL Server.
/// </summary>
/// <remarks>
/// <para>
/// The laboratory of an air-gapped network is reached over a local area
/// network, and the failures of that network are transient: the engine is
/// starting, the connection is reset, the network is busy. Such a failure
/// may be tried again. A failure of the laboratory itself — a violated
/// constraint, a refused permission — must never be tried again, because
/// trying it again hides the real cause from the operator.
/// </para>
/// <para>
/// The classification therefore has two questions to answer, and the tests
/// below pin down both of them.
/// </para>
/// </remarks>
public sealed class TransientSqlErrorTests
{
    /// <summary>
    /// A failure of the network is transient.
    /// </summary>
    [Fact]
    public void A_failure_of_the_network_is_transient()
    {
        Assert.True(TransientSqlError.IsTransient(new SocketException(10054)));
        Assert.True(TransientSqlError.IsTransient(new TimeoutException()));
    }

    /// <summary>
    /// A failure of the laboratory itself is not transient.
    /// </summary>
    /// <remarks>
    /// A violated constraint, a statement that does not parse and a refused
    /// permission are the failures of the laboratory, and they are never
    /// tried again.
    /// </remarks>
    [Theory]
    [InlineData(2627)]
    [InlineData(2714)]
    [InlineData(229)]
    [InlineData(208)]
    [InlineData(102)]
    public void A_failure_of_the_laboratory_is_not_transient(int errorNumber)
    {
        Assert.False(TransientSqlError.IsTransient(errorNumber));
    }

    /// <summary>
    /// The documented transient numbers of SQL Server are transient.
    /// </summary>
    [Theory]
    [InlineData(-2)]
    [InlineData(20)]
    [InlineData(64)]
    [InlineData(233)]
    [InlineData(4060)]
    [InlineData(40613)]
    [InlineData(40197)]
    [InlineData(40501)]
    [InlineData(40540)]
    [InlineData(4221)]
    [InlineData(10928)]
    [InlineData(10929)]
    [InlineData(11001)]
    public void The_documented_transient_numbers_are_transient(int errorNumber)
    {
        Assert.True(TransientSqlError.IsTransient(errorNumber));
    }

    /// <summary>
    /// A write whose outcome is unknown is told apart from one that is not.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A write that may have been committed, with the answer lost on the way
    /// back, must never be tried again: the laboratory would then carry two
    /// receipts for one payment. The classification tells such a write apart
    /// from a failure that is certainly not committed.
    /// </para>
    /// </remarks>
    [Fact]
    public void A_write_whose_outcome_is_unknown_is_told_apart()
    {
        // A reset of the connection in the middle of a transaction leaves the
        // outcome of the write unknown.
        Assert.True(TransientSqlError.IsAmbiguous(new SocketException(10054)));
        Assert.True(TransientSqlError.IsAmbiguous(new TimeoutException()));

        // The numbers of the failures that leave the outcome unknown.
        foreach (var errorNumber in new[] { -2, 64, 233, 10053, 10054, 10060 })
        {
            Assert.True(TransientSqlError.IsAmbiguous(errorNumber));
        }

        // A violated constraint is not ambiguous: the write certainly did not
        // happen, and it certainly must not be tried again.
        Assert.False(TransientSqlError.IsAmbiguous(2627));

        Assert.False(TransientSqlError.IsAmbiguous(null));
    }

    /// <summary>
    /// Nothing is transient when there is nothing to classify.
    /// </summary>
    [Fact]
    public void Nothing_is_transient_when_there_is_nothing_to_classify()
    {
        Assert.False(TransientSqlError.IsTransient(null));
        Assert.False(TransientSqlError.IsAmbiguous(null));
    }
}
