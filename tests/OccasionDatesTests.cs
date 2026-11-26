using System;
using System.Linq;

namespace Zhaoxi
{
    public static class OccasionDatesTests
    {
        private static void Check(bool condition,string message)
        {
            if(!condition)throw new InvalidOperationException(message);
        }

        public static void Run()
        {
            DateTime parsed;
            for(var day=LunarDates.Min;day<=LunarDates.Max;day=day.AddDays(1))
            {
                string label=LunarDates.InputDate(day);
                Check(LunarDates.TryRead(label,out parsed) && parsed==day,label);
            }

            var newYear=new DateTime(2027,1,1);
            Check(LunarDates.InputDate(newYear)=="二〇二六年冬月廿四","Lunar year at Gregorian New Year");
            Check(LunarDates.TryRead("2026-11-24",out parsed) && parsed==newYear,"Numeric lunar input");
            Check(!LunarDates.TryRead("二〇二六年闰六月初一",out parsed),"Nonexistent leap month");
            var birthday=new Occasion {Title="生日",Day="2024-09-17",Lunar=true,Annual=true};
            var due=new DateTime(2026,9,25);
            Check(OccasionDates.NextDate(birthday,due)==due,"Annual lunar birthday");
            Check(OccasionDates.NextDate(birthday,LunarDates.Max.AddDays(1))==DateTime.MaxValue.Date,"Calendar boundary");

            var leapDay=new Occasion {Day="2024-02-29",Annual=true};
            Check(OccasionDates.NextDate(leapDay,new DateTime(2025,1,1))==new DateTime(2025,2,28),"Short February");
            var future=new Occasion {Title="交稿",Day="2026-09-30"};
            var past=new Occasion {Title="出发",Day="2026-09-24"};
            var invalid=new Occasion {Title="无效日期",Day="2026-02-30"};
            var dates=OccasionDates.InDisplayOrder(new[]{past,invalid,future,null,birthday},due);
            Check(dates.SequenceEqual(new[]{birthday,future,past}),"Upcoming dates before past dates");
        }
    }
}
