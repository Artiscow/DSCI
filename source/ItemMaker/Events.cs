using System;
using System.Collections.Generic;

namespace ItemMaker
{
    /// Days on which an item sells better than usual: the days after its release, and a sale that can come back.
    public class SaleEvents
    {
        public static readonly string[,] Rushes = { { "", "None" }, { "small", "Some want it" }, { "big", "Many want it" }, { "huge", "Everyone wants it" } };
        public string Rush = ""; public int? RushDays;
        public int? SaleDay, SaleDays, SaleEvery, SaleOff;

        /// Only what customers take from a shelf can have them.
        public static bool For(Format f) => f.Decor == null && f.Id != Sets.Gacha;
        public bool Any => Rush.Length > 0 || SaleDay != null;

        public int Long => Math.Max(1, Math.Min(60, RushDays ?? 7));
        public int Days => Math.Max(1, Math.Min(60, SaleDays ?? 7));
        public int Off => Math.Max(5, Math.Min(70, SaleOff ?? 20));
        /// From one sale to the next, 0 when there is only one.
        public int Every => SaleEvery == null ? 0 : Math.Max(Days + 1, SaleEvery.Value);

        /// The day the sale that runs on this day began, or the next one begins; 0 when there is none any more.
        public int Sale(int day)
        {
            if (SaleDay == null) return 0; int first = Math.Max(1, SaleDay.Value);
            if (day < first + Days) return first; if (Every == 0) return 0;
            int n = (day - first) / Every, start = first + n * Every; return day < start + Days ? start : start + Every;
        }
        public bool OnSale(int day) { int s = Sale(day); return s > 0 && s <= day; }
        /// First: the day it came into the shop's catalogue.
        public bool Rushing(int day, int first) => Rush.Length > 0 && first > 0 && day >= first && day < first + Long;
        /// How many times as much customers want it.
        public double Factor(int day, int first) => (Rushing(day, first) ? Rush == "huge" ? 2.5 : Rush == "big" ? 1.8 : 1.4 : 1) * (OnSale(day) ? 1 + Off * .02 : 1);

        /// One line about both for the makers.
        public string Words
        {
            get
            {
                string a = Rush.Length == 0 ? "" : "It is wanted more for its first " + (Long == 1 ? "day" : Long + " days") + " in the store.";
                if (SaleDay != null)
                {
                    int s = Math.Max(1, SaleDay.Value); if (a.Length > 0) a += " ";
                    a += "On sale " + (Days == 1 ? "on day " + s : "from day " + s + " to " + (s + Days - 1)) + (Every > 0 ? ", then again every " + Every + " days" : "") + ". It costs you " + Off + "% less to order then, and more customers want it.";
                }
                return a;
            }
        }

        public static SaleEvents Read(Func<string, object> get)
        {
            int? N(string k) { object v = get(k); return Json.Number(v) && Convert.ToDouble(v) >= 1 ? (int?)Math.Min(9999, Convert.ToDouble(v)) : null; }
            var e = new SaleEvents { Rush = get("rush") as string ?? "", RushDays = N("rush_days"), SaleDay = N("sale_day"), SaleDays = N("sale_days"), SaleEvery = N("sale_every"), SaleOff = N("sale_off") };
            if (e.Rush != "small" && e.Rush != "big" && e.Rush != "huge") e.Rush = ""; return e;
        }
        public void Write(Dictionary<string, object> o)
        {
            if (Rush.Length > 0) { o["rush"] = Rush; o["rush_days"] = Long; }
            if (SaleDay != null) { o["sale_day"] = SaleDay; o["sale_days"] = Days; o["sale_off"] = Off; if (Every > 0) o["sale_every"] = Every; }
        }
    }
}
