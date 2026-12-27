namespace RefLab.TestSupport;

/// <summary>
/// A sequence of identifiers that the tests share.
/// </summary>
/// <remarks>
/// <para>
/// A test that needs a fresh identifier takes one from this sequence. The
/// sequence hands out the same values in the same order on every run, so a
/// test that failed yesterday fails today in the same way, and two tests
/// that run against the same database never collide with each other.
/// </para>
/// <para>
/// The random generator of the runtime is not used anywhere in the suite.
/// It is not reproducible, and a collision between two tests that draw an
/// identifier at random turns a green suite into a red one every few
/// hundred runs, with no way of telling whether the product or the test is
/// at fault.
/// </para>
/// </remarks>
public sealed class DeterministicSequence
{
    private int _next;

    /// <summary>Initialises a new sequence.</summary>
    /// <param name="start">The first value of the sequence.</param>
    public DeterministicSequence(int start = 1)
    {
        _next = start;
    }

    /// <summary>The next value of the sequence.</summary>
    /// <returns>The value.</returns>
    public int Next() => _next++;

    /// <summary>The next value of the sequence, as a string.</summary>
    /// <param name="prefix">The prefix of the value.</param>
    /// <returns>The value.</returns>
    public string Next(string prefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);

        return prefix + Next().ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>The next value of the sequence, as an identifier.</summary>
    /// <returns>The value.</returns>
    public Guid NextGuid()
    {
        var bytes = new byte[16];

        // The bytes come from the counter of the sequence, so the value is
        // reproducible: the same test run always produces the same
        // identifiers.
        var value = (ulong)(uint)_next++;

        for (var index = 0; index < 8; index++)
        {
            bytes[index] = (byte)(value >> (index * 8));
        }

        return new Guid(bytes);
    }
}
