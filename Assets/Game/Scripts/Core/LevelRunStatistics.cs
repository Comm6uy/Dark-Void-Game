using System;
using System.Globalization;

/// <summary>Статистика одной попытки в памяти. Не кошелёк и не данные сохранения.</summary>
public sealed class LevelRunStatistics
{
    public double ActiveSeconds { get; private set; }
    public int SuccessfulEnemyActions { get; private set; }
    public int BankedCoins { get; private set; }

    public void Advance(double seconds, bool gameplayActive)
    {
        if (gameplayActive && seconds > 0d && !double.IsInfinity(seconds) && !double.IsNaN(seconds))
            ActiveSeconds += seconds;
    }

    public void RecordEnemyAction() => SuccessfulEnemyActions++;

    public void RecordBankedCoins(int amount)
    {
        if (amount > 0) BankedCoins += amount;
    }

    public static string FormatTime(double seconds)
    {
        long wholeSeconds = (long)Math.Floor(Math.Max(0d, seconds));
        return (wholeSeconds / 60).ToString("00", CultureInfo.InvariantCulture) + ":" +
               (wholeSeconds % 60).ToString("00", CultureInfo.InvariantCulture);
    }
}
