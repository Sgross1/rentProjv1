namespace RentabilityScore.API.Services;

public static class RentabilityScoreCalculator
{
    // מקדמי "תספורת" (Haircut)
    private const double KidExpenseFactor = 400.0;
    private const double MarriedExpenseFactor = 300.0;
    
    // מדד יחס חוב-הכנסה (DTI)
    private const double RentToIncomeRatio = 0.35; // 35%

    /// <summary>
    /// מחשב את ציון הביניים (TempScore) - ההכנסה המותאמת סיכון
    /// </summary>
    public static double CalculateTempScore(
        double netIncome,
        int numChildren,
        bool isMarried,
        double yearsSeniority,
        double pensionPercentage)
    {
        double tempScore = netIncome;
        
        // התאמות סיכון
        tempScore -= numChildren * KidExpenseFactor;
        
        if (isMarried)
        {
            tempScore -= MarriedExpenseFactor;
        }
        
        // תוספות איכות
        tempScore += CalculateSeniorityBonus(yearsSeniority);
        tempScore += CalculatePensionBonus(pensionPercentage);
        
        return Math.Max(0, tempScore);
    }

    /// <summary>
    /// מחשב את הציון הסופי (0-100) על בסיס TempScore ושכר דירה מבוקש
    /// </summary>
    public static int CalculateFinalScore(
        double tempScore,
        double requestedRent)
    {
        if (requestedRent <= 0) return 100;

        // חישוב תקרת שכר דירה מומלצת (35%)
        double maxAffordableRent = tempScore * RentToIncomeRatio;

        // יחס יכולת למחיר
        double riskRatio = maxAffordableRent / requestedRent;

        // המרה לציון
        double finalScore = riskRatio * 100;

        return (int)Math.Min(Math.Max(finalScore, 0), 100);
    }

    private static double CalculateSeniorityBonus(double yearsSeniority)
    {
        if (yearsSeniority >= 9) return yearsSeniority * 35;
        else if (yearsSeniority >= 4) return yearsSeniority * 25;
        else return yearsSeniority * 15;
    }

    private static double CalculatePensionBonus(double pensionPercentage)
    {
        if (pensionPercentage >= 7.0) return 50.0;
        else if (pensionPercentage >= 6.5) return 20.0;
        else return 0.0;
    }
}
