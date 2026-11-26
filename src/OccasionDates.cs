using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Zhaoxi
{
    internal static class OccasionDates
    {
        internal static string Key(DateTime date) {return date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);}
        internal static bool TryRead(string text,out DateTime date)
        {
            return DateTime.TryParseExact((text ?? "").Trim(),new[]{"yyyy-M-d","yyyy/M/d","yyyy.M.d"},
                CultureInfo.InvariantCulture,DateTimeStyles.None,out date);
        }
        internal static DateTime NextDate(Occasion occasion,DateTime today)
        {
            DateTime first;
            if (!TryRead(occasion.Day,out first)) return DateTime.MaxValue.Date;
            if (!occasion.Annual || first>=today) return first;
            if (occasion.Lunar) return LunarDates.Anniversary(first,today);
            int year=today.Year;
            var next=new DateTime(year,first.Month,Math.Min(first.Day,DateTime.DaysInMonth(year,first.Month)));
            if (next<today && year<9999)
                next=new DateTime(year+1,first.Month,Math.Min(first.Day,DateTime.DaysInMonth(year+1,first.Month)));
            return next;
        }
        internal static List<Occasion> InDisplayOrder(IEnumerable<Occasion> occasions,DateTime today)
        {
            return occasions.Where(o=>o!=null && !String.IsNullOrWhiteSpace(o.Title))
                .Select(o=>new {Entry=o,Date=NextDate(o,today)})
                .Where(item=>item.Date!=DateTime.MaxValue.Date)
                .OrderBy(item=>item.Date<today)
                .ThenBy(item=>Math.Abs((item.Date-today).Days))
                .Select(item=>item.Entry).ToList();
        }
    }
}
