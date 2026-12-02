using FindYourSim.Models;

namespace FindYourSim.Services;

/// <summary>
/// Transparent, deterministic economic & quality scoring engine (v2.0).
/// Evaluates all 4 core categories:
///   1. sim_only    (Bester Vertrag nur SIM)
///   2. sim_phone   (Bester Vertrag SIM + Handy)
///   3. prepaid     (Bestes Prepaid-Angebot)
///   4. travel_esim (Beste Reise-eSIM)
/// Supports dynamic personal weight profiles (Ausgewogen, Sparfuchs, Netz/5G, Vielsurfer, Reise & Flex, Custom).
/// </summary>
public static class ScoringEngine
{
    public static void EvaluateRegion(RegionPack region, string profile = "balanced", ScoreWeights? custom = null)
    {
        foreach (var plan in region.Plans)
        {
            ComputeEconomics(plan);
        }

        EvaluateCategory(region.Plans.Where(p => p.Category == "sim_only").ToList(), region.CurrencySymbol, profile, custom);
        EvaluateCategory(region.Plans.Where(p => p.Category == "sim_phone").ToList(), region.CurrencySymbol, profile, custom);
        EvaluateCategory(region.Plans.Where(p => p.Category == "prepaid").ToList(), region.CurrencySymbol, profile, custom);
        EvaluateCategory(region.Plans.Where(p => p.Category == "travel_esim").ToList(), region.CurrencySymbol, profile, custom);
    }

    public static void ComputeEconomics(TariffPlan p)
    {
        decimal normalizedMonthly = p.MonthlyPrice;
        if (p.Category == "travel_esim")
        {
            // Travel eSIM: show exact package price as both MonthlyPrice & EffectiveMonthlyCost (typically 15–30 day pack)
            p.TotalTermCost = Math.Round(p.MonthlyPrice + p.SetupFee - p.CashbackBonus, 2);
            p.EffectiveMonthlyCost = Math.Round(p.TotalTermCost, 2);
        }
        else
        {
            if (p.BillingCycleDays == 28 && p.RawCyclePrice.HasValue)
            {
                normalizedMonthly = Math.Round(p.RawCyclePrice.Value * (30.4375m / 28.0m), 2);
            }
            else if (p.BillingCycleDays == 365 && p.RawCyclePrice.HasValue)
            {
                normalizedMonthly = Math.Round(p.RawCyclePrice.Value / 12.0m, 2);
            }

            if (p.Category == "sim_phone")
            {
                int term = p.BundleTermMonths > 0 ? p.BundleTermMonths : 24;
                decimal grossTotal = (normalizedMonthly * term) + p.UpfrontDevicePrice + p.SetupFee - p.CashbackBonus;
                p.TotalTermCost = Math.Round(grossTotal, 2);
                decimal netTariffTotal = grossTotal - p.PhoneRetailValue;
                p.EffectiveMonthlyCost = Math.Round(netTariffTotal / term, 2);
            }
            else if (p.Category == "prepaid")
            {
                int horizon = 12;
                decimal gross = (normalizedMonthly * horizon) + p.SetupFee - p.CashbackBonus;
                p.TotalTermCost = Math.Round(gross, 2);
                p.EffectiveMonthlyCost = Math.Round(gross / horizon, 2);
            }
            else
            {
                int horizon = p.ContractMonths >= 24 ? p.ContractMonths : 12;
                decimal gross = (normalizedMonthly * horizon) + p.SetupFee - p.CashbackBonus;
                p.TotalTermCost = Math.Round(gross, 2);
                p.EffectiveMonthlyCost = Math.Round(gross / horizon, 2);
            }
        }

        double effectiveGb = p.IsUnlimited
            ? (p.DataGb > 0 ? Math.Max(p.DataGb, p.Category == "travel_esim" ? 45.0 : 120.0) : (p.Category == "travel_esim" ? 50.0 : 150.0))
            : Math.Max(p.DataGb, 1.0);

        decimal basisPrice = p.Category == "sim_phone"
            ? Math.Max(0m, p.EffectiveMonthlyCost)
            : Math.Max(0.01m, p.EffectiveMonthlyCost);

        p.PricePerGb = Math.Round(basisPrice / (decimal)effectiveGb, 2);
    }

    private static (double wPrice, double wData, double wNet, double wFlex) ResolveWeights(string category, string profile, ScoreWeights? custom)
    {
        if (profile == "custom" && custom != null)
        {
            double sum = Math.Max(1.0, custom.Price + custom.Data + custom.Network + custom.Flex);
            return (custom.Price / sum, custom.Data / sum, custom.Network / sum, custom.Flex / sum);
        }

        return profile switch
        {
            "budget"  => (0.62, 0.18, 0.10, 0.10),
            "network" => (0.22, 0.16, 0.52, 0.10),
            "data"    => (0.28, 0.50, 0.14, 0.08),
            "travel"  => (0.25, 0.17, 0.15, 0.43),
            _ => category switch
            {
                "sim_phone"   => (0.48, 0.22, 0.20, 0.10),
                "prepaid"     => (0.38, 0.27, 0.20, 0.15),
                "travel_esim" => (0.42, 0.28, 0.16, 0.14),
                _             => (0.40, 0.24, 0.20, 0.16)
            }
        };
    }

    private static void EvaluateCategory(List<TariffPlan> plans, string currency, string profile, ScoreWeights? custom)
    {
        if (plans.Count == 0) return;

        decimal minEff = plans.Min(p => p.EffectiveMonthlyCost);
        decimal maxEff = plans.Max(p => p.EffectiveMonthlyCost);
        decimal effSpan = Math.Max(1.0m, maxEff - minEff);

        var (wPrice, wData, wNet, wFlex) = ResolveWeights(plans[0].Category, profile, custom);

        foreach (var p in plans)
        {
            p.IsStarWinner = false;
            p.WinnerReason = null;

            double priceRatio = (double)((maxEff - p.EffectiveMonthlyCost) / effSpan);
            double priceScore = Math.Clamp(20.0 + priceRatio * 80.0, 10.0, 100.0);
            if (p.Category == "sim_phone" && p.EffectiveMonthlyCost <= 2.0m)
                priceScore = Math.Min(100.0, priceScore + 8.0);
            if (!p.TaxesIncluded)
                priceScore = Math.Max(10.0, priceScore - 6.0);

            double dataVolScore;
            if (p.Category == "travel_esim")
            {
                dataVolScore = p.IsUnlimited ? 98.0 : p.DataGb switch
                {
                    >= 20 => 92.0,
                    >= 10 => 84.0,
                    >= 5 => 68.0,
                    _ => 48.0
                };
            }
            else
            {
                dataVolScore = p.IsUnlimited
                    ? (p.DataGb >= 100 || p.DataGb < 0 ? 100.0 : (p.DataGb >= 50 ? 94.0 : 86.0))
                    : p.DataGb switch
                    {
                        >= 150 => 96.0,
                        >= 100 => 90.0,
                        >= 50 => 84.0,
                        >= 25 => 76.0,
                        >= 15 => 64.0,
                        >= 10 => 54.0,
                        >= 5 => 40.0,
                        _ => 24.0
                    };
            }

            double gbValueBonus = p.Category == "travel_esim"
                ? (double)p.PricePerGb switch
                {
                    <= 1.20 => 100.0,
                    <= 1.80 => 90.0,
                    <= 2.50 => 78.0,
                    <= 3.50 => 64.0,
                    _ => 45.0
                }
                : (double)p.PricePerGb switch
                {
                    <= 0.15 => 100.0,
                    <= 0.30 => 92.0,
                    <= 0.45 => 84.0,
                    <= 0.70 => 72.0,
                    <= 1.20 => 58.0,
                    <= 2.00 => 42.0,
                    _ => 25.0
                };

            double dataScore = Math.Clamp(dataVolScore * 0.55 + gbValueBonus * 0.45, 10.0, 100.0);

            double speedScore = p.MaxSpeedMbps switch
            {
                >= 300 => 100.0,
                >= 150 => 92.0,
                >= 100 => 85.0,
                >= 50 => 76.0,
                >= 25 => 62.0,
                _ => 48.0
            };
            double networkScore = Math.Clamp(p.NetworkQuality * 0.65 + speedScore * 0.35 + (p.Has5G ? 3.0 : -15.0), 15.0, 100.0);

            double flexBase = p.ContractMonths switch
            {
                0 => 96.0,
                1 => 95.0,
                12 => 72.0,
                24 => 62.0,
                36 => 48.0,
                _ => 65.0
            };
            if (p.HasESim) flexBase += 4.0;
            if (p.HasAllnetFlat) flexBase += 4.0;
            if (p.TaxesIncluded) flexBase += 4.0;
            if (p.SetupFee == 0m) flexBase += 4.0;
            if (!string.IsNullOrEmpty(p.RoamingInfo) && (p.RoamingInfo.Contains("Schweiz", StringComparison.OrdinalIgnoreCase)
                || p.RoamingInfo.Contains("Global", StringComparison.OrdinalIgnoreCase)
                || p.RoamingInfo.Contains("USA", StringComparison.OrdinalIgnoreCase)
                || p.RoamingInfo.Contains("Europa", StringComparison.OrdinalIgnoreCase)))
            {
                flexBase += 6.0;
            }
            if (p.Caveats.Any(c => c.Contains("Internet-Kunden", StringComparison.OrdinalIgnoreCase)
                                || c.Contains("Internet customers", StringComparison.OrdinalIgnoreCase)))
            {
                flexBase -= 16.0;
            }
            double flexScore = Math.Clamp(flexBase, 15.0, 100.0);

            double composite = priceScore * wPrice + dataScore * wData + networkScore * wNet + flexScore * wFlex;

            p.ScorePrice = Math.Round(priceScore, 1);
            p.ScoreData = Math.Round(dataScore, 1);
            p.ScoreNetwork = Math.Round(networkScore, 1);
            p.ScoreFlex = Math.Round(flexScore, 1);
            p.Score = Math.Round(composite, 1);
        }

        var winner = plans
            .OrderByDescending(p => p.Score)
            .ThenBy(p => p.EffectiveMonthlyCost)
            .First();

        winner.IsStarWinner = true;
        winner.WinnerReason = winner.Category switch
        {
            "sim_phone"   => $"Stärkster Effektivpreis ({winner.EffectiveMonthlyCost:0.00} {currency}/Mon. nach Gerätewert) inkl. {winner.PhoneModel} & {winner.DataLabel}",
            "prepaid"     => $"Bestes Prepaid-Gesamtpaket: {winner.DataLabel} im {winner.NetworkName}-Netz für eff. {winner.EffectiveMonthlyCost:0.00} {currency}/Mon.",
            "travel_esim" => $"Beste Reise-eSIM ({winner.TravelDestination}): {winner.DataLabel} für {winner.EffectiveMonthlyCost:0.00} {currency} ({winner.PricePerGb:0.00} {currency}/GB)",
            _             => $"Bestes SIM-Only Preis-Leistungs-Verhältnis: {winner.DataLabel} im {winner.NetworkName}-Netz für eff. {winner.EffectiveMonthlyCost:0.00} {currency}/Mon."
        };
    }
}
