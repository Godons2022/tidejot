using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Zhaoxi
{
    internal static class LunarDates
    {
        private static readonly ChineseLunisolarCalendar Calendar=new ChineseLunisolarCalendar();
        private static readonly string[] Months={"正","二","三","四","五","六","七","八","九","十","冬","腊"};
        private static readonly string[] Days=Enumerable.Range(1,30).Select(DayName).ToArray();
        private const string Digits="一二三四五六七八九十";
        private const string YearDigits="〇一二三四五六七八九";
        internal static readonly DateTime Min=Calendar.MinSupportedDateTime.Date, Max=Calendar.MaxSupportedDateTime.Date;
        internal static readonly int FirstYear=Calendar.GetYear(Min), LastYear=Calendar.GetYear(Max);
        internal static bool Supports(DateTime date){return date.Date>=Min && date.Date<=Max;}

        // .NET numbers months by their position in this year, including an inserted leap month.
        private static int NamedMonth(int slot,int leap){return leap!=0 && slot>=leap ? slot-1 : slot;}
        private static int MonthSlot(int month,int leap,bool intercalary)
        {
            if(intercalary && leap==month+1) return leap;
            return leap!=0 && month>=leap ? month+1 : month;
        }
        internal static string MonthName(DateTime day)
        {
            int slot=Calendar.GetMonth(day),leap=Calendar.GetLeapMonth(Calendar.GetYear(day));
            return (slot==leap ? "闰" : "")+Months[NamedMonth(slot,leap)-1]+"月";
        }
        private static string DayName(int day)
        {
            if(day<=10)return "初"+Digits[day-1];
            if(day==20)return "二十";
            if(day==30)return "三十";
            return (day<20 ? "十" : "廿")+Digits[(day%10)-1];
        }
        internal static string Caption(DateTime date)
        {return Supports(date) ? "农历"+MonthName(date)+DayName(Calendar.GetDayOfMonth(date)) : "";}
        internal static string Cell(DateTime date,bool includeMonth)
        {
            if(!Supports(date))return "";
            int day=Calendar.GetDayOfMonth(date);
            return day==1 && includeMonth ? MonthName(date) : DayName(day);
        }
        private static string YearName(DateTime date)
        {
            var digits=Calendar.GetYear(date).ToString("D4",CultureInfo.InvariantCulture).ToCharArray();
            return new string(Array.ConvertAll(digits,c=>YearDigits[c-'0']));
        }
        internal static string MonthTitle(DateTime date){return YearName(date)+"年 "+MonthName(date);}
        internal static DateTime MonthStart(DateTime date){return date.AddDays(1-Calendar.GetDayOfMonth(date));}
        internal static int MonthLength(DateTime date){return Calendar.GetDaysInMonth(Calendar.GetYear(date),Calendar.GetMonth(date));}
        internal static string InputDate(DateTime date)
        {
            return YearName(date)+"年"+MonthName(date)+DayName(Calendar.GetDayOfMonth(date));
        }
        internal static bool TryRead(string text,out DateTime date)
        {
            date=default(DateTime);
            text=(text ?? "").Trim();
            var m=text.Contains("年")
                ? Regex.Match(text,@"^([0-9]{4}|[〇零一二三四五六七八九]{4})年\s*(闰?)([^年月日\s]{1,2})月\s*([^年月日\s]{1,3})日?$")
                : Regex.Match(text,@"^([0-9]{4})[-/.](闰?)([0-9]{1,2})[-/.]([0-9]{1,2})$");
            if(!m.Success)return false;
            string yearText=m.Groups[1].Value;
            int year,month,day;
            if(!int.TryParse(yearText,NumberStyles.None,CultureInfo.InvariantCulture,out year))
            {
                year=0;
                foreach(char digit in yearText)year=year*10+YearDigits.IndexOf(digit=='零' ? '〇' : digit);
            }
            string monthText=m.Groups[3].Value,dayText=m.Groups[4].Value;
            if(!int.TryParse(monthText,NumberStyles.None,CultureInfo.InvariantCulture,out month))
            {
                if(monthText=="一")monthText="正";
                if(monthText=="十一")monthText="冬";
                if(monthText=="十二")monthText="腊";
                month=Array.IndexOf(Months,monthText)+1;
            }
            if(!int.TryParse(dayText,NumberStyles.None,CultureInfo.InvariantCulture,out day))
            {
                if(dayText.Length==3 && dayText.StartsWith("二十",StringComparison.Ordinal))dayText="廿"+dayText[2];
                day=Array.IndexOf(Days,dayText)+1;
            }
            if(year<FirstYear || year>LastYear || month<1 || month>12 || day<1)return false;
            int leap=Calendar.GetLeapMonth(year);
            bool special=m.Groups[2].Length!=0;
            if(special && leap!=month+1)return false;
            int slot=MonthSlot(month,leap,special);
            if(day>Calendar.GetDaysInMonth(year,slot))return false;
            date=Calendar.ToDateTime(year,slot,day,0,0,0,0);return true;
        }
        internal static DateTime Anniversary(DateTime first,DateTime today)
        {
            if(!Supports(first) || today>Max)return DateTime.MaxValue.Date;
            if(first>=today)return first;
            int sourceYear=Calendar.GetYear(first),originalSlot=Calendar.GetMonth(first),leap=Calendar.GetLeapMonth(sourceYear);
            int month=NamedMonth(originalSlot,leap),day=Calendar.GetDayOfMonth(first);
            int startYear=Calendar.GetYear(today);
            DateTime result=first;
            for(int year=startYear;year<=LastYear;year++)
            {
                int slot=MonthSlot(month,Calendar.GetLeapMonth(year),originalSlot==leap);
                result=Calendar.ToDateTime(year,slot,Math.Min(day,Calendar.GetDaysInMonth(year,slot)),0,0,0,0);
                if(result>=today)return result;
            }
            return DateTime.MaxValue.Date;
        }
    }
}
