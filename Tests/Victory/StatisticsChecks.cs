using System;

internal static class StatisticsChecks
{
    private static int checks;

    private static void Equal<T>(T actual, T expected, string message)
    {
        if (!Equals(actual, expected))
            throw new Exception(message + ": expected " + expected + ", got " + actual);
        checks++;
    }

    private static void Main()
    {
        var run = new LevelRunStatistics();
        Equal(run.ActiveSeconds, 0d, "New run time");
        Equal(run.SuccessfulEnemyActions, 0, "New run actions");
        Equal(run.BankedCoins, 0, "New run coins");

        run.Advance(10d, true);
        run.Advance(40d, false); // manual pause
        run.Advance(20d, false); // platform pause / advertisement
        run.Advance(30d, false); // death screen
        Equal(run.ActiveSeconds, 10d, "Inactive periods excluded");
        run.Advance(5d, true); // revived: same attempt
        run.Advance(7d, true); // Last Hope: still active gameplay
        Equal(run.ActiveSeconds, 22d, "Revive and Last Hope retain active time");
        run.Advance(-3d, true);
        run.Advance(double.NaN, true);
        run.Advance(double.PositiveInfinity, true);
        Equal(run.ActiveSeconds, 22d, "Invalid deltas ignored");

        run.RecordEnemyAction();
        run.RecordEnemyAction(); // another successful repel of the same creature
        run.RecordEnemyAction(); // kill
        Equal(run.SuccessfulEnemyActions, 3, "Counts actions, not unique creatures");
        run.RecordBankedCoins(27); // existing bank on death
        run.RecordBankedCoins(13); // remaining coins banked at victory
        run.RecordBankedCoins(0);
        run.RecordBankedCoins(-1);
        Equal(run.BankedCoins, 40, "Only actual positive deposits");
        Equal(run.SuccessfulEnemyActions, 3, "Banking does not change actions");

        var next = new LevelRunStatistics();
        Equal(next.ActiveSeconds, 0d, "Restart resets time");
        Equal(next.SuccessfulEnemyActions, 0, "Restart resets actions");
        Equal(next.BankedCoins, 0, "Restart resets reward");
        Equal(run.BankedCoins, 40, "Old result remains frozen without further writes");

        Equal(LevelRunStatistics.FormatTime(0d), "00:00", "Zero time");
        Equal(LevelRunStatistics.FormatTime(59.99d), "00:59", "Partial seconds");
        Equal(LevelRunStatistics.FormatTime(60d), "01:00", "Minute rollover");
        Equal(LevelRunStatistics.FormatTime(900d), "15:00", "Figma example format");
        Equal(LevelRunStatistics.FormatTime(6000d), "100:00", "Minutes do not wrap hourly");

        int legacyRepels = 0, legacyKills = 0, successes = 0;
        Action repel = () => legacyRepels++;
        Action kill = () => legacyKills++;
        Action success = () => successes++;
        GameEvents.OnEnemyRepelled += repel;
        GameEvents.OnEnemyKilled += kill;
        GameEvents.OnEnemyOvercome += success;
        // The Hand keeps both legacy notifications, but its Die path reports one action.
        GameEvents.EnemyRepelled();
        GameEvents.EnemyKilled();
        GameEvents.EnemyOvercome();
        Equal(legacyRepels, 1, "Legacy repel preserved");
        Equal(legacyKills, 1, "Legacy kill preserved");
        Equal(successes, 1, "Hand action not double-counted");
        GameEvents.OnEnemyRepelled -= repel;
        GameEvents.OnEnemyKilled -= kill;
        GameEvents.OnEnemyOvercome -= success;
        GameEvents.EnemyOvercome();
        Equal(successes, 1, "Listener cleanup");

        Console.WriteLine("PASS: " + checks + " isolated statistics/event checks (no Unity runtime).");
    }
}
