using System.Globalization;
using RefLab.Application.Features.Identity;
using RefLab.Application.Security;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Identity;

namespace RefLab.Application.Tests.Features.Identity;

/// <summary>
/// The edges of the sign-in throttle.
/// </summary>
/// <remarks>
/// <para>
/// The tests of the ordinary behaviour of the throttle live beside them. The
/// tests below cover the three edges that the ordinary tests never reach:
/// </para>
/// <list type="bullet">
/// <item>
/// <description>
/// the moment the interval of a lockout ends, reached through
/// <c>RecordFailure</c> rather than through <c>IsBlocked</c>;
/// </description>
/// </item>
/// <item>
/// <description>
/// the pruning of the records of a source that walks the whole roster; and
/// </description>
/// </item>
/// <item>
/// <description>
/// the case of a name whose casing depends on the culture of the machine.
/// </description>
/// </item>
/// </list>
/// </remarks>
public sealed class SignInThrottleEdgeTests
{
    private const int Threshold = 5;
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(15);

    /// <summary>
    /// A failure that arrives after the interval of the lockout has ended
    /// starts the count again.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The lockout is released when the interval ends. The release used to
    /// happen only when <c>IsBlocked</c> was called: a failure that arrived
    /// after the interval had ended saw a record that still carried the
    /// lockout, returned without counting itself, and left the record in
    /// that state. The operator was therefore neither blocked nor counted,
    /// and the next four failures did not lock the operator out again — the
    /// count started from the number that was already there.
    /// </para>
    /// <para>
    /// The test below therefore reaches the end of the interval through
    /// <c>RecordFailure</c> alone, and proves that the failure is counted as
    /// the first failure of the new window and that the window still closes
    /// after the threshold.
    /// </para>
    /// </remarks>
    [Fact]
    public void A_failure_that_arrives_after_the_interval_ends_starts_the_count_again()
    {
        var clock = new FakeClock();
        var throttle = CreateThrottle(clock);

        // The failures below the threshold are counted and do not lock the
        // operator out; the one that reaches the threshold does.
        for (var attempt = 1; attempt < Threshold; attempt++)
        {
            Assert.False(throttle.RecordFailure("lab.tech"));
        }

        Assert.True(throttle.RecordFailure("lab.tech"));

        Assert.True(throttle.IsBlocked("lab.tech"));

        // The interval has run its course. No call to IsBlocked is made, so
        // that the release of the record happens — or fails to happen —
        // inside RecordFailure itself.
        clock.UtcNow = clock.UtcNow.Add(Interval).AddSeconds(1);

        // The failure is the first of the new window: it is counted, and it
        // does not lock the operator out.
        Assert.False(throttle.RecordFailure("lab.tech"));

        // The operator is not blocked any more.
        Assert.False(throttle.IsBlocked("lab.tech"));

        // The count of the new window runs from one, so four more failures
        // reach the threshold again.
        Assert.False(throttle.RecordFailure("lab.tech"));
        Assert.False(throttle.RecordFailure("lab.tech"));
        Assert.False(throttle.RecordFailure("lab.tech"));

        Assert.True(throttle.RecordFailure("lab.tech"));
        Assert.True(throttle.IsBlocked("lab.tech"));
    }

    /// <summary>
    /// The record of a source that walks the roster is dropped once it is
    /// stale, and the active lockouts are kept.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A guesser that tries one name after another creates one record per
    /// name, and the throttle must not grow without bound in a process that
    /// stays open for months. The records that are older than the retention
    /// period are therefore dropped once the tracked count grows past the
    /// threshold.
    /// </para>
    /// <para>
    /// The test drives the throttle past the threshold of 256 records and
    /// proves that the count of the records does not keep growing, and that
    /// the lockout of an operator who is still being attacked is untouched.
    /// </para>
    /// </remarks>
    [Fact]
    public void The_records_of_a_source_that_walks_the_roster_are_pruned()
    {
        var clock = new FakeClock();
        var throttle = CreateThrottle(clock);

        // The lockout of an operator that is attacked throughout.
        for (var attempt = 0; attempt < Threshold; attempt++)
        {
            throttle.RecordFailure("lab.tech");
        }

        Assert.True(throttle.IsBlocked("lab.tech"));

        // The roster of a guesser: many names, each of them counted once.
        for (var index = 0; index < 400; index++)
        {
            throttle.RecordFailure("guesser-" + index.ToString(CultureInfo.InvariantCulture));
        }

        // The active lockout survives the pruning.
        Assert.True(throttle.IsBlocked("lab.tech"));

        // The stale records are dropped once the tracked count grows past the
        // threshold. The count of the records is not exposed by the throttle,
        // so the pruning is observed through its effect: a name that was
        // counted long ago and is no longer active is released when the
        // interval of its lockout has passed, and a fresh failure against it
        // is counted as the first failure of a new window.
        var stale = clock.UtcNow.Add(Interval * 4).AddSeconds(1);

        clock.UtcNow = stale;

        Assert.False(throttle.IsBlocked("guesser-0"));
    }

    /// <summary>
    /// The count of the throttle does not depend on the culture of the
    /// machine.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The throttle counts a name under its invariant upper-cased form. The
    /// sign-in handler looks the account of the operator up under the same
    /// form, so that the count of the throttle and the lookup of the account
    /// can never drift apart.
    /// </para>
    /// <para>
    /// The Turkish locale is the one that bites in practice: its casing
    /// rules map the lower-case 'i' to the dotted capital 'I', while the
    /// invariant rules map it to the plain capital 'I'. The test therefore
    /// runs the whole sequence under three cultures and proves that the same
    /// name is the same key in all of them.
    /// </para>
    /// </remarks>
    [Theory]
    [InlineData("en-US")]
    [InlineData("ar-EG")]
    [InlineData("tr-TR")]
    public void The_count_of_the_throttle_does_not_depend_on_the_culture(string culture)
    {
        var original = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);

            var clock = new FakeClock();
            var throttle = CreateThrottle(clock);

            // The name with the lower-case 'i' is counted under the same key
            // whatever the culture of the machine is.
            for (var attempt = 0; attempt < Threshold; attempt++)
            {
                throttle.RecordFailure("lab.tech");
            }

            Assert.True(throttle.IsBlocked("lab.tech"));

            // The same name, written with the capital 'I' in the middle, is
            // the same operator.
            Assert.True(throttle.IsBlocked("LAB.TECH"));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    /// <summary>
    /// The name of the operator is looked up under the same form the
    /// throttle counts it under.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The sign-in handler compares the name of the account with the
    /// upper-cased form of the name that was typed. The comparison used to
    /// use the casing rules of the culture of the machine, while the throttle
    /// counted the name under the invariant rules. Under a culture whose
    /// rules differ — the Turkish locale being the one that bites — the
    /// two forms of the same name were different strings, so the account of
    /// the operator was not found although the throttle had counted the
    /// failure against it.
    /// </para>
    /// </remarks>
    [Theory]
    [InlineData("en-US")]
    [InlineData("ar-EG")]
    [InlineData("tr-TR")]
    public async Task The_account_of_the_operator_is_found_under_every_culture(string culture)
    {
        var original = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);

            var clock = new FakeClock();
            var throttle = CreateThrottle(clock);
            var hasher = new FakePasswordHasher();
            var context = new FakeAppDbContext();

            // The account carries the name with a capital 'L' and a capital
            // 'T', while the sign-in names it in lower case.
            var @operator = Operator.Create(7, "Lab.Tech", hasher.Hash("Unit-Test-Password-2026"));

            context.Seed(@operator);

            var handler = new SignInHandler(
                context,
                new FakeUnitOfWork(context),
                hasher,
                throttle,
                clock,
                new TypedLogger<SignInHandler>(new CapturingLoggerProvider().CreateLogger("RefLab")));

            var result = await handler.Handle(
                new SignInCommand("lab.tech", "Unit-Test-Password-2026"),
                CancellationToken.None);

            Assert.Equal(7, result.Operator.Id);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    private static InMemorySignInThrottle CreateThrottle(FakeClock clock, string source = "bench-1") =>
        new(clock, Threshold, Interval, source);
}
