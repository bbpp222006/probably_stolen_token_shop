using System;
using UnityEngine;

namespace TokenShop
{
    public enum TokenGrade
    {
        None = 0,
        Q1_Low = 1,
        Q2_Standard = 2,
        Q3_Full = 3,
        Q4_Flagship = 4
    }

    public struct TokenBundle
    {
        public int q1;
        public int q2;
        public int q3;
        public int qx; // Contraband Q? (uncensored, priced & purity-weighted like Q3)
        public int q4;

        public static readonly TokenBundle Empty = new TokenBundle(0, 0, 0, 0, 0);

        public TokenBundle(int q1, int q2, int q3, int qx, int q4)
        {
            this.q1 = Math.Max(0, q1);
            this.q2 = Math.Max(0, q2);
            this.q3 = Math.Max(0, q3);
            this.qx = Math.Max(0, qx);
            this.q4 = Math.Max(0, q4);
        }

        public int Total => q1 + q2 + q3 + qx + q4;
        public bool IsEmpty => Total <= 0;
        public bool HasContrabandQx => qx > 0;
        public double QxRatio => Total > 0 ? (double)qx / Total : 0.0;
        public bool IsOvertContraband => qx > 0 && QxRatio >= 0.25;
        public bool IsCovertContraband => qx > 0 && QxRatio < 0.25;

        public int GetByBand(int bandIndex)
        {
            switch (bandIndex)
            {
                case 0: return q1;
                case 1: return q2;
                case 2: return q3;
                case 3: return qx;
                case 4: return q4;
                default: return 0;
            }
        }

        public void SetByBand(int bandIndex, int value)
        {
            int safe = Math.Max(0, value);
            switch (bandIndex)
            {
                case 0: q1 = safe; break;
                case 1: q2 = safe; break;
                case 2: q3 = safe; break;
                case 3: qx = safe; break;
                case 4: q4 = safe; break;
            }
        }

        public void AddBand(int bandIndex, int delta)
        {
            SetByBand(bandIndex, GetByBand(bandIndex) + delta);
        }

        public static TokenBundle operator +(TokenBundle a, TokenBundle b)
        {
            return new TokenBundle(a.q1 + b.q1, a.q2 + b.q2, a.q3 + b.q3, a.qx + b.qx, a.q4 + b.q4);
        }

        public static TokenBundle operator -(TokenBundle a, TokenBundle b)
        {
            return new TokenBundle(
                Math.Max(0, a.q1 - b.q1),
                Math.Max(0, a.q2 - b.q2),
                Math.Max(0, a.q3 - b.q3),
                Math.Max(0, a.qx - b.qx),
                Math.Max(0, a.q4 - b.q4)
            );
        }
    }

    public static class TokenQuality
    {
        public const double MULT_Q1 = 0.60;
        public const double MULT_Q2 = 1.00;
        public const double MULT_Q3 = 1.55;
        public const double MULT_QX = 1.55;
        public const double MULT_Q4 = 2.40;

        public const int BAND_Q1 = 0;
        public const int BAND_Q2 = 1;
        public const int BAND_Q3 = 2;
        public const int BAND_QX = 3;
        public const int BAND_Q4 = 4;

        public static double GetGradeMultiplier(TokenGrade grade)
        {
            switch (grade)
            {
                case TokenGrade.Q1_Low: return MULT_Q1;
                case TokenGrade.Q2_Standard: return MULT_Q2;
                case TokenGrade.Q3_Full: return MULT_Q3;
                case TokenGrade.Q4_Flagship: return MULT_Q4;
                default: return 0.0;
            }
        }

        public static double ComputePurityScore(TokenBundle b)
        {
            int n = b.Total;
            if (n <= 0) return 0.0;
            double weighted = 1.0 * b.q1 + 2.0 * b.q2 + 3.0 * (b.q3 + b.qx) + 4.0 * b.q4;
            return weighted / n;
        }

        public static TokenGrade ComputeTrueGrade(TokenBundle b)
        {
            if (b.Total <= 0) return TokenGrade.None;
            double s = ComputePurityScore(b);
            if (s >= 3.50 && b.q4 > 0) return TokenGrade.Q4_Flagship;
            if (s >= 2.50) return TokenGrade.Q3_Full;
            if (s >= 1.50) return TokenGrade.Q2_Standard;
            return TokenGrade.Q1_Low;
        }

        public static long ComputeTrueTokenValue(TokenBundle b)
        {
            if (b.Total <= 0) return 0L;
            double raw = (MULT_Q1 * b.q1 + MULT_Q2 * b.q2 + MULT_Q3 * (b.q3 + b.qx) + MULT_Q4 * b.q4) * TokenConfig.TokenUnitPrice;
            return Math.Max(1L, (long)Math.Round(raw));
        }

        public static long ComputeDisplayTokenValue(TokenBundle b, TokenGrade labelGrade)
        {
            if (b.Total <= 0) return 0L;
            TokenGrade effectiveGrade = labelGrade == TokenGrade.None ? ComputeTrueGrade(b) : labelGrade;
            double raw = b.Total * GetGradeMultiplier(effectiveGrade) * TokenConfig.TokenUnitPrice;
            return Math.Max(1L, (long)Math.Round(raw));
        }

        /// <summary>
        /// Proportionally extracts exactly <paramref name="amount"/> tokens from <paramref name="source"/>
        /// using Hamilton's largest-remainder method so integer totals are strictly conserved.
        /// </summary>
        public static TokenBundle ExtractProportional(TokenBundle source, int amount)
        {
            int total = source.Total;
            if (total <= 0 || amount <= 0) return TokenBundle.Empty;
            if (amount >= total) return source;

            int[] counts = new int[5];
            double[] fracs = new double[5];
            int assigned = 0;

            for (int i = 0; i < 5; i++)
            {
                int srcBand = source.GetByBand(i);
                double exact = (double)srcBand * amount / total;
                int floor = (int)Math.Floor(exact);
                if (floor > srcBand) floor = srcBand;
                counts[i] = floor;
                fracs[i] = exact - floor;
                assigned += floor;
            }

            int remainder = amount - assigned;
            while (remainder > 0)
            {
                int bestIdx = -1;
                double bestFrac = -1.0;
                for (int i = 0; i < 5; i++)
                {
                    if (counts[i] < source.GetByBand(i) && fracs[i] > bestFrac)
                    {
                        bestFrac = fracs[i];
                        bestIdx = i;
                    }
                }
                if (bestIdx < 0) break;
                counts[bestIdx]++;
                fracs[bestIdx] = -1.0;
                remainder--;
            }

            return new TokenBundle(counts[0], counts[1], counts[2], counts[3], counts[4]);
        }

        public static string GetGradeName(TokenGrade grade)
        {
            switch (grade)
            {
                case TokenGrade.Q1_Low: return TokenConfig.Loc("grade_q1", "Distilled (Q1)");
                case TokenGrade.Q2_Standard: return TokenConfig.Loc("grade_q2", "Standard (Q2)");
                case TokenGrade.Q3_Full: return TokenConfig.Loc("grade_q3", "Full-Spec (Q3)");
                case TokenGrade.Q4_Flagship: return TokenConfig.Loc("grade_q4", "Flagship (Q4)");
                default: return TokenConfig.Loc("grade_none", "Empty");
            }
        }

        public static string GetGradeShortName(TokenGrade grade)
        {
            switch (grade)
            {
                case TokenGrade.Q1_Low: return TokenConfig.Loc("grade_short_q1", "Low");
                case TokenGrade.Q2_Standard: return TokenConfig.Loc("grade_short_q2", "Std");
                case TokenGrade.Q3_Full: return TokenConfig.Loc("grade_short_q3", "Full");
                case TokenGrade.Q4_Flagship: return TokenConfig.Loc("grade_short_q4", "Flagship");
                default: return "-";
            }
        }

        public static RenderHandler.ColorPalette GetGradeColor(TokenGrade grade)
        {
            switch (grade)
            {
                case TokenGrade.Q4_Flagship: return RenderHandler.ColorPalette.LightPurple;
                case TokenGrade.Q3_Full: return RenderHandler.ColorPalette.LightGreen;
                case TokenGrade.Q2_Standard: return RenderHandler.ColorPalette.LightCyan;
                case TokenGrade.Q1_Low: return RenderHandler.ColorPalette.LightOrange;
                default: return RenderHandler.ColorPalette.Gray;
            }
        }

        public static string FormatCompactBreakdown(TokenBundle b)
        {
            return $"Q4:{b.q4} Q3:{b.q3} Q?:{b.qx} Q2:{b.q2} Q1:{b.q1}";
        }
    }
}
