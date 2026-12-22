using System;
using Pharmacy.Application.Abstractions;

namespace Pharmacy.Application.Services
{
    /// <summary>
    /// Converts canonical Gregorian dates to Ethiopian Calendar (Ge'ez) for presentation only.
    /// Underlying stored timestamps and dates remain canonical UTC/Gregorian.
    /// </summary>
    public sealed class EthiopianCalendarService : IEthiopianCalendarService
    {
        private const int EthiopicEpochJdn = 1723856;

        private static readonly string[] EthiopianMonths =
        {
            "Meskerem", "Tikimt", "Hidar", "Tahsas", "Tir", "Yekatit",
            "Megabit", "Miazia", "Ginbot", "Sene", "Hamle", "Nehase", "Pagume"
        };

        public (int Year, int Month, int Day) ToEthiopianDate(DateTime gregorianDate)
        {
            var jdn = GregorianToJdn(gregorianDate.Year, gregorianDate.Month, gregorianDate.Day);
            var r = (jdn - EthiopicEpochJdn) % 1461;
            if (r < 0) r += 1461;

            var n = (r % 365) + 365 * (r / 1460);
            var year = 4 * ((jdn - EthiopicEpochJdn) / 1461) + (r / 365) - (r / 1460);
            var month = (n / 30) + 1;
            var day = (n % 30) + 1;

            return (year, month, day);
        }

        public string ToEthiopianDateString(DateTime gregorianDate)
        {
            var (year, month, day) = ToEthiopianDate(gregorianDate);
            var monthName = month >= 1 && month <= 13 ? EthiopianMonths[month - 1] : month.ToString();
            return $"{monthName} {day:D2}, {year} E.C.";
        }

        public string FormatDate(DateTime gregorianDate, string calendarMode)
        {
            var gc = gregorianDate.ToString("MMM dd, yyyy");
            if (string.Equals(calendarMode, "EC", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(calendarMode, "Ethiopian", StringComparison.OrdinalIgnoreCase))
            {
                return ToEthiopianDateString(gregorianDate);
            }

            if (string.Equals(calendarMode, "Dual", StringComparison.OrdinalIgnoreCase))
            {
                return $"{gc} / {ToEthiopianDateString(gregorianDate)}";
            }

            return gc;
        }

        private static int GregorianToJdn(int year, int month, int day)
        {
            var a = (14 - month) / 12;
            var y = year + 4800 - a;
            var m = month + (12 * a) - 3;
            return day + ((153 * m + 2) / 5) + (365 * y) + (y / 4) - (y / 100) + (y / 400) - 32045;
        }
    }
}
