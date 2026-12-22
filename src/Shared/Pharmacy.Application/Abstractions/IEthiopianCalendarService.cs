using System;

namespace Pharmacy.Application.Abstractions
{
    public interface IEthiopianCalendarService
    {
        (int Year, int Month, int Day) ToEthiopianDate(DateTime gregorianDate);
        string ToEthiopianDateString(DateTime gregorianDate);
        string FormatDate(DateTime gregorianDate, string calendarMode);
    }
}
