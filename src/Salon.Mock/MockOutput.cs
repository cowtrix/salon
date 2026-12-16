using Salon.Core;

namespace Salon.Mock;

/// <summary>
/// What a made-up check wrote, in the form <c>dotnet build</c> and <c>dotnet test</c> write it, so that the readers
/// of <see cref="CommandReaders"/> parse it as they would a real run's.
/// </summary>
internal static class MockOutput
{
    /// <summary>The configuration a made-up world is shown with: the two checks and the reader of each, and what each model weighs.</summary>
    public static readonly SalonConfig Config = new()
    {
        Models = new Dictionary<string, string> { ["strong"] = "model-strong", ["verifier"] = "model-verifier", ["cheap"] = "model-cheap" },
        Weights = new Dictionary<string, double> { ["verifier"] = 0.5, ["cheap"] = 0.2 },
        Checks = new Dictionary<string, string> { ["build"] = "dotnet build", ["test"] = "dotnet test" },
        CheckReaders = new Dictionary<string, string?> { ["build"] = "dotnet-build", ["test"] = "dotnet-test" },
    };

    /// <summary>A failed test with its message and trace, and one with a message alone.</summary>
    public const string TestFailed = """
        Test run for /repo/tests/Billing.Tests/bin/Debug/net10.0/Billing.Tests.dll (.NETCoreApp,Version=v10.0)
        VSTest version 17.14.1 (x64)

        Starting test execution, please wait...
        A total of 1 test files matched the specified pattern.
          Failed Billing.Tests.ChargeTests.A_retried_charge_keeps_its_first_id [12 ms]
          Error Message:
           Assert.Equal() Failure: Values differ
        Expected: "ch_1"
        Actual:   "ch_2"
          Stack Trace:
             at Xunit.Assert.Equal[T](T expected, T actual)
             at Billing.Tests.ChargeTests.A_retried_charge_keeps_its_first_id() in /repo/tests/Billing.Tests/ChargeTests.cs:line 41
             at System.RuntimeMethodHandle.InvokeMethod(Object target, Void** arguments, Signature sig, Boolean isConstructor)
          Failed Billing.Tests.ChargeTests.A_charge_with_no_amount_is_refused [3 ms]
          Error Message:
           Expected an ArgumentException, but nothing was thrown.

        Failed!  - Failed:     2, Passed:   211, Skipped:     1, Total:   214, Duration: 4 s - Billing.Tests.dll (net10.0)
        """;

    /// <summary>
    /// Tests whose names are hard to read: one method in two classes, a long one and one with parameters.
    /// </summary>
    public static readonly string[] RerunTests =
    [
        "Demo.Tests.QueueTests.A_waiting_claim_is_granted_in_turn",
        "Demo.Tests.LeaseTests.A_waiting_claim_is_granted_in_turn",
        "Demo.Tests.ExportTests.A_broken_export_is_taken_up_from_the_last_row_it_wrote_even_where_the_file_was_left_half_written",
        "Demo.Tests.ImportTests.A_date_is_read(text: \"1.2.2026, at noon (local)\", form: \"d.M.yyyy\")",
    ];

    /// <summary>A test run in which each of <see cref="RerunTests"/> failed.</summary>
    public static readonly string RerunFailed =
        string.Concat(RerunTests.Select(name => $"  Failed {name} [3 ms]\n  Error Message:\n   Assert.True() Failure\n"))
        + "\nFailed!  - Failed:     4, Passed:   211, Skipped:     0, Total:   215, Duration: 4 s - Demo.Tests.dll (net10.0)";

    /// <summary>A build with two errors and two warnings, each printed twice as MSBuild does.</summary>
    public const string BuildFailed = """
        MSBuild version 17.14.0 for .NET
          Determining projects to restore...
        /repo/src/Billing/Charge.cs(31,20): warning CS8618: Non-nullable property 'Id' must contain a non-null value when exiting constructor. [/repo/src/Billing/Billing.csproj]
        /repo/src/Billing/Retry.cs(8,13): warning CS0168: The variable 'e' is declared but never used [/repo/src/Billing/Billing.csproj]
        /repo/src/Billing/Charge.cs(54,17): error CS0103: The name 'attempt' does not exist in the current context [/repo/src/Billing/Billing.csproj]
        /repo/src/Billing/Retry.cs(22,9): error CS1002: ; expected [/repo/src/Billing/Billing.csproj]

        Build FAILED.

        /repo/src/Billing/Charge.cs(31,20): warning CS8618: Non-nullable property 'Id' must contain a non-null value when exiting constructor. [/repo/src/Billing/Billing.csproj]
        /repo/src/Billing/Retry.cs(8,13): warning CS0168: The variable 'e' is declared but never used [/repo/src/Billing/Billing.csproj]
        /repo/src/Billing/Charge.cs(54,17): error CS0103: The name 'attempt' does not exist in the current context [/repo/src/Billing/Billing.csproj]
        /repo/src/Billing/Retry.cs(22,9): error CS1002: ; expected [/repo/src/Billing/Billing.csproj]
            2 Warning(s)
            2 Error(s)

        Time Elapsed 00:00:03.87
        """;

    /// <summary>A test run whose host crashed while a test was running.</summary>
    public const string TestBrokenOff = """
        Test run for /repo/tests/Billing.Tests/bin/Debug/net10.0/Billing.Tests.dll (.NETCoreApp,Version=v10.0)
        Starting test execution, please wait...
        [xUnit.net 00:00:09.12]     Billing.Tests.LedgerTests.Totals_a_deep_ledger [FAIL]
        The active test run was aborted. Reason: Test host process crashed : Stack overflow.
        Repeat 261 times:
        --------------------------------
           at Billing.Ledger.Total(Entry entry)
        --------------------------------
        The test running when the crash occurred:
        Billing.Tests.LedgerTests.Totals_a_deep_ledger

        Test Run Aborted.
        """;

    /// <summary>The output of a failing check of that name, when the scene says nothing of its own.</summary>
    public static string FailureOf(string check) => check == "build" ? BuildFailed : TestFailed;
}
