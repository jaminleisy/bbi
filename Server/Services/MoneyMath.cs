namespace BenBotInventory.Server.Services;

/// <summary>Currency helpers — always work in cents with AwayFromZero rounding.</summary>
public static class MoneyMath
{
    public const decimal TaxInclusiveDivisor = 1.0925m;

    public static decimal Round2(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    /// <summary>Tax portion of a tax-inclusive total: amount − amount / 1.0925.</summary>
    public static decimal? TaxFromInclusiveAmount(decimal? amount)
    {
        if (amount is null) return null;
        var n = amount.Value;
        return Round2(n - n / TaxInclusiveDivisor);
    }

    /// <summary>
    /// Sales tax included in a tax-inclusive price for one single article sold in
    /// Knoxville, Tennessee. Tennessee state tax is 7% of the full selling price.
    /// Knoxville local tax is 2.25% and applies only to the first $1,600. The state
    /// single-article tax is 2.75% of the selling price above $1,600 up to $3,200.
    /// Anything above $3,200 is state tax only.
    /// </summary>
    public static decimal KnoxvilleTaxFromInclusiveAmount(decimal inclusiveAmount)
    {
        if (inclusiveAmount == 0) return 0m;

        var negative = inclusiveAmount < 0;
        var inclusive = Math.Abs(inclusiveAmount);

        const decimal stateRate = 0.07m;
        const decimal localRate = 0.0225m;
        const decimal singleArticleRate = 0.0275m;
        const decimal localCap = 1600m;
        const decimal singleArticleCap = 3200m;

        // Local tax stops at $1,600. Single-article tax covers $1,600 through $3,200.
        var localTaxAtCap = localCap * localRate;
        var singleArticleSpan = singleArticleCap - localCap;
        var fixedTaxAboveSingleCap = localTaxAtCap + singleArticleSpan * singleArticleRate;

        // Tax-inclusive total when the selling price is exactly $1,600 (state + local).
        var lowInclusiveMax = localCap * (1m + stateRate + localRate);

        // Between the caps the marginal rate is state + single-article (9.75%), and the
        // local-vs-single-article difference on the first $1,600 is a fixed adjustment.
        // inclusive = (1 + state + single-article) * P + localCap * (local - single-article)
        var midRate = stateRate + singleArticleRate;
        var midAdjustment = localCap * (localRate - singleArticleRate);
        var midInclusiveMax = singleArticleCap * (1m + midRate) + midAdjustment;

        decimal tax;
        if (inclusive <= lowInclusiveMax)
        {
            tax = inclusive - inclusive / (1m + stateRate + localRate);
        }
        else if (inclusive <= midInclusiveMax)
        {
            var pretax = (inclusive - midAdjustment) / (1m + midRate);
            tax = inclusive - pretax;
        }
        else
        {
            var pretax = (inclusive - fixedTaxAboveSingleCap) / (1m + stateRate);
            tax = inclusive - pretax;
        }

        tax = Round2(tax);
        return negative ? -tax : tax;
    }
}
