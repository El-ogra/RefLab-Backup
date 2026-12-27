using System.Net.Sockets;
using Microsoft.Data.SqlClient;

namespace RefLab.Infrastructure.Persistence;

/// <summary>
/// Recognises the failures of SQL Server that are worth trying again.
/// </summary>
/// <remarks>
/// <para>
/// The laboratory of an air-gapped network is reached over a local area
/// network, and the failures of that network are of a handful of kinds: the
/// connection is refused while the engine is starting, the connection is
/// reset in the middle of a transaction, a request times out because the
/// network is busy, or the engine is in the middle of a failover.
/// </para>
/// <para>
/// The list below is the list of the failures Microsoft documents as
/// transient for the SQL Server client. A failure that is not on the list is
/// a failure of the laboratory itself — a constraint that was violated, a
/// statement that does not parse, a permission that was refused — and it is
/// never tried again, because trying it again would only produce the same
/// refusal a second time and would hide the real cause from the operator.
/// </para>
/// <para>
/// The classification is deliberately conservative. A write that may have
/// reached the server is <em>not</em> retried by the machinery of this
/// class: the caller decides, and the decision of a write that may have been
/// committed is the operator's, not the program's.
/// </para>
/// </remarks>
public static class TransientSqlError
{
    /// <summary>
    /// The numbers of the failures of SQL Server that are transient.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item><description>
    /// <c>-2</c> — the command timed out.
    /// </description></item>
    /// <item><description>
    /// <c>20</c> — the instance does not accept the transport the client
    /// asked for.
    /// </description></item>
    /// <item><description>
    /// <c>64</c> — the connection was established and then failed.
    /// </description></item>
    /// <item><description>
    /// <c>233</c> — the server is not listening on the port.
    /// </description></item>
    /// <item><description>
    /// <c>4060</c> — the database is not available.
    /// </description></item>
    /// <item><description>
    /// <c>40613</c> — the database is not currently available.
    /// </description></item>
    /// <item><description>
    /// <c>40197</c> — the command failed because of an error during the
    /// execution of the request.
    /// </description></item>
    /// <item><description>
    /// <c>40501</c> — the service is busy.
    /// </description></item>
    /// <item><description>
    /// <c>40540</c> — the service has reached its resource limit.
    /// </description></item>
    /// <item><description>
    /// <c>4221</c> — the login to read the transaction log failed because
    /// the resource was reached.
    /// </description></item>
    /// <item><description>
    /// <c>10928</c> and <c>10929</c> — the resource limit of the instance
    /// was reached.
    /// </description></item>
    /// <item><description>
    /// <c>11001</c> — the host of the named instance could not be reached.
    /// </description></item>
    /// </list>
    /// </remarks>
    private static readonly HashSet<int> TransientNumbers = new()
    {
        -2, 20, 64, 233, 4060, 40613, 40197, 40501, 40540, 4221, 10928, 10929, 11001,
    };

    /// <summary>
    /// Whether the failure is one that may be tried again.
    /// </summary>
    /// <param name="exception">The failure.</param>
    /// <returns>
    /// <see langword="true"/> when the failure is transient; otherwise
    /// <see langword="false"/>.
    /// </returns>
    public static bool IsTransient(Exception? exception)
    {
        if (exception is null)
        {
            return false;
        }

        // A failure of the network itself: the connection was refused or
        // reset.
        if (exception is SocketException)
        {
            return true;
        }

        if (exception is TimeoutException)
        {
            return true;
        }

        if (exception is SqlException sqlException)
        {
            foreach (SqlError error in sqlException.Errors)
            {
                if (IsTransient(error.Number))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Whether the number of a failure of SQL Server is one that may be
    /// tried again.
    /// </summary>
    /// <param name="errorNumber">The number of the failure.</param>
    /// <returns>
    /// <see langword="true"/> when the failure is transient; otherwise
    /// <see langword="false"/>.
    /// </returns>
    public static bool IsTransient(int errorNumber) => TransientNumbers.Contains(errorNumber);

    /// <summary>
    /// Whether the failure is one that leaves the outcome of the write
    /// unknown.
    /// </summary>
    /// <param name="exception">The failure.</param>
    /// <returns>
    /// <see langword="true"/> when the outcome of the write is unknown.
    /// </returns>
    /// <remarks>
    /// <para>
    /// A write whose outcome is unknown is a write that may have reached the
    /// server and may have been committed, with the answer lost on the way
    /// back. Such a write is never tried again: the laboratory would then
    /// have two receipts for one payment. The operator is told that the
    /// record must be looked for before the operation is tried again.
    /// </para>
    /// </remarks>
    public static bool IsAmbiguous(Exception? exception)
    {
        if (exception is null)
        {
            return false;
        }

        // A timeout of the command, a reset of the connection and a
        // connection that was closed while the write was in flight all leave
        // the outcome of the write unknown.
        if (exception is SocketException or TimeoutException)
        {
            return true;
        }

        if (exception is SqlException sqlException)
        {
            foreach (SqlError error in sqlException.Errors)
            {
                if (IsAmbiguous(error.Number))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Whether the number of a failure of SQL Server leaves the outcome of
    /// the write unknown.
    /// </summary>
    /// <param name="errorNumber">The number of the failure.</param>
    /// <returns>
    /// <see langword="true"/> when the outcome of the write is unknown.
    /// </returns>
    public static bool IsAmbiguous(int errorNumber) =>
        errorNumber is -2 or 64 or 233 or 10053 or 10054 or 10060;
}
