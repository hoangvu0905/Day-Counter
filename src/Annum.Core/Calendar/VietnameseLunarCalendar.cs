namespace Annum.Core.Calendar;

/// <summary>
/// Vietnamese lunar calendar math based on the astronomical algorithm by Hồ Ngọc Đức
/// (a C# port of the well-known "amlich" algorithm). All conversions are performed for a
/// caller-supplied time zone; Vietnam uses UTC+7 (see <see cref="LunarCalendarConverter"/>).
///
/// The code is intentionally pure and deterministic — no dependency on the system clock —
/// so it is fully unit-testable and safe to reuse client-side (Blazor WASM / MAUI).
/// </summary>
public static class VietnameseLunarCalendar
{
    /// <summary>Floor to the nearest integer (matches the reference algorithm's INT()).</summary>
    private static int Int(double d) => (int)Math.Floor(d);

    /// <summary>Convert a Gregorian date to the Julian day number.</summary>
    public static int JdFromDate(int dd, int mm, int yy)
    {
        int a = Int((14 - mm) / 12.0);
        int y = yy + 4800 - a;
        int m = mm + 12 * a - 3;
        int jd = dd + Int((153 * m + 2) / 5.0) + 365 * y + Int(y / 4.0) - Int(y / 100.0) + Int(y / 400.0) - 32045;
        if (jd < 2299161)
        {
            jd = dd + Int((153 * m + 2) / 5.0) + 365 * y + Int(y / 4.0) - 32083;
        }
        return jd;
    }

    /// <summary>Convert a Julian day number back to a Gregorian date (day, month, year).</summary>
    public static (int day, int month, int year) JdToDate(int jd)
    {
        int a, b, c;
        if (jd > 2299160)
        {
            // After 1582-10-15 (Gregorian calendar)
            a = jd + 32044;
            b = Int((4 * a + 3) / 146097.0);
            c = a - Int(b * 146097 / 4.0);
        }
        else
        {
            b = 0;
            c = jd + 32082;
        }

        int d = Int((4 * c + 3) / 1461.0);
        int e = c - Int(1461 * d / 4.0);
        int m = Int((5 * e + 2) / 153.0);
        int day = e - Int((153 * m + 2) / 5.0) + 1;
        int month = m + 3 - 12 * Int(m / 10.0);
        int year = b * 100 + d - 4800 + Int(m / 10.0);
        return (day, month, year);
    }

    /// <summary>
    /// Julian day (UT) of the k-th new moon since 1900-01-06, per Meeus/Astronomical Algorithms 1998.
    /// </summary>
    private static double NewMoon(int k)
    {
        double T = k / 1236.85; // Julian centuries since 1900-01-00.5
        double T2 = T * T;
        double T3 = T2 * T;
        double dr = Math.PI / 180.0;

        double jd1 = 2415020.75933 + 29.53058868 * k + 0.0001178 * T2 - 0.000000155 * T3;
        jd1 += 0.00033 * Math.Sin((166.56 + 132.87 * T - 0.009173 * T2) * dr); // mean new moon

        double m = 359.2242 + 29.10535608 * k - 0.0000333 * T2 - 0.00000347 * T3;   // Sun's mean anomaly
        double mpr = 306.0253 + 385.81691806 * k + 0.0107306 * T2 + 0.00001236 * T3; // Moon's mean anomaly
        double f = 21.2964 + 390.67050646 * k - 0.0016528 * T2 - 0.00000239 * T3;     // Moon's argument of latitude

        double c1 = (0.1734 - 0.000393 * T) * Math.Sin(m * dr) + 0.0021 * Math.Sin(2 * dr * m);
        c1 = c1 - 0.4068 * Math.Sin(mpr * dr) + 0.0161 * Math.Sin(dr * 2 * mpr);
        c1 = c1 - 0.0004 * Math.Sin(dr * 3 * mpr);
        c1 = c1 + 0.0104 * Math.Sin(dr * 2 * f) - 0.0051 * Math.Sin(dr * (m + mpr));
        c1 = c1 - 0.0074 * Math.Sin(dr * (m - mpr)) + 0.0004 * Math.Sin(dr * (2 * f + m));
        c1 = c1 - 0.0004 * Math.Sin(dr * (2 * f - m)) - 0.0006 * Math.Sin(dr * (2 * f + mpr));
        c1 = c1 + 0.0010 * Math.Sin(dr * (2 * f - mpr)) + 0.0005 * Math.Sin(dr * (2 * mpr + m));

        double deltat;
        if (T < -11)
        {
            deltat = 0.001 + 0.000839 * T + 0.0002261 * T2 - 0.00000845 * T3 - 0.000000081 * T * T3;
        }
        else
        {
            deltat = -0.000278 + 0.000265 * T + 0.000262 * T2;
        }

        return jd1 + c1 - deltat;
    }

    /// <summary>Sun's ecliptic longitude (radians, 0..2π) at the given Julian day (UT).</summary>
    private static double SunLongitude(double jdn)
    {
        double T = (jdn - 2451545.0) / 36525.0; // Julian centuries since 2000-01-01 12:00
        double T2 = T * T;
        double dr = Math.PI / 180.0;

        double m = 357.52910 + 35999.05030 * T - 0.0001559 * T2 - 0.00000048 * T * T2; // mean anomaly
        double l0 = 280.46645 + 36000.76983 * T + 0.0003032 * T2;                       // mean longitude
        double dl = (1.914600 - 0.004817 * T - 0.000014 * T2) * Math.Sin(dr * m);
        dl += (0.019993 - 0.000101 * T) * Math.Sin(dr * 2 * m) + 0.000290 * Math.Sin(dr * 3 * m);

        double l = l0 + dl; // true longitude, degrees
        l *= dr;
        l -= Math.PI * 2 * Int(l / (Math.PI * 2)); // normalize to (0, 2π)
        return l;
    }

    /// <summary>Sun longitude "sign" (0..11) at local midnight of the given Julian day number.</summary>
    private static int GetSunLongitude(int dayNumber, double timeZone)
        => Int(SunLongitude(dayNumber - 0.5 - timeZone / 24.0) / Math.PI * 6);

    /// <summary>Julian day number of the day that starts the lunar month containing the k-th new moon.</summary>
    private static int GetNewMoonDay(int k, double timeZone)
        => Int(NewMoon(k) + 0.5 + timeZone / 24.0);

    /// <summary>Julian day number of the day starting lunar month 11 of the given solar year.</summary>
    private static int GetLunarMonth11(int yy, double timeZone)
    {
        double off = JdFromDate(31, 12, yy) - 2415021.076998695;
        int k = Int(off / 29.530588853);
        int nm = GetNewMoonDay(k, timeZone);
        int sunLong = GetSunLongitude(nm, timeZone);
        if (sunLong >= 9)
        {
            nm = GetNewMoonDay(k - 1, timeZone);
        }
        return nm;
    }

    /// <summary>Index of the leap month after lunar month 11 of the year that starts on <paramref name="a11"/>.</summary>
    private static int GetLeapMonthOffset(int a11, double timeZone)
    {
        int k = Int((a11 - 2415021.076998695) / 29.530588853 + 0.5);
        int last;
        int i = 1; // start with the month following lunar month 11
        int arc = GetSunLongitude(GetNewMoonDay(k + i, timeZone), timeZone);
        do
        {
            last = arc;
            i++;
            arc = GetSunLongitude(GetNewMoonDay(k + i, timeZone), timeZone);
        }
        while (arc != last && i < 14);
        return i - 1;
    }

    /// <summary>Convert a Gregorian date to a Vietnamese lunar date.</summary>
    public static (int day, int month, int year, bool leap) ConvertSolar2Lunar(int dd, int mm, int yy, double timeZone)
    {
        int dayNumber = JdFromDate(dd, mm, yy);
        int k = Int((dayNumber - 2415021.076998695) / 29.530588853);
        int monthStart = GetNewMoonDay(k + 1, timeZone);
        if (monthStart > dayNumber)
        {
            monthStart = GetNewMoonDay(k, timeZone);
        }

        int a11 = GetLunarMonth11(yy, timeZone);
        int b11 = a11;
        int lunarYear;
        if (a11 >= monthStart)
        {
            lunarYear = yy;
            a11 = GetLunarMonth11(yy - 1, timeZone);
        }
        else
        {
            lunarYear = yy + 1;
            b11 = GetLunarMonth11(yy + 1, timeZone);
        }

        int lunarDay = dayNumber - monthStart + 1;
        int diff = Int((monthStart - a11) / 29.0);
        bool lunarLeap = false;
        int lunarMonth = diff + 11;
        if (b11 - a11 > 365)
        {
            int leapMonthDiff = GetLeapMonthOffset(a11, timeZone);
            if (diff >= leapMonthDiff)
            {
                lunarMonth = diff + 10;
                if (diff == leapMonthDiff)
                {
                    lunarLeap = true;
                }
            }
        }

        if (lunarMonth > 12)
        {
            lunarMonth -= 12;
        }
        if (lunarMonth >= 11 && diff < 4)
        {
            lunarYear -= 1;
        }

        return (lunarDay, lunarMonth, lunarYear, lunarLeap);
    }

    /// <summary>
    /// Convert a Vietnamese lunar date to a Gregorian date. Returns (0,0,0) when the leap
    /// flag is inconsistent with the requested month (an impossible lunar date).
    /// </summary>
    public static (int day, int month, int year) ConvertLunar2Solar(int lunarDay, int lunarMonth, int lunarYear, bool lunarLeap, double timeZone)
    {
        int a11, b11;
        if (lunarMonth < 11)
        {
            a11 = GetLunarMonth11(lunarYear - 1, timeZone);
            b11 = GetLunarMonth11(lunarYear, timeZone);
        }
        else
        {
            a11 = GetLunarMonth11(lunarYear, timeZone);
            b11 = GetLunarMonth11(lunarYear + 1, timeZone);
        }

        int k = Int(0.5 + (a11 - 2415021.076998695) / 29.530588853);
        int off = lunarMonth - 11;
        if (off < 0)
        {
            off += 12;
        }

        if (b11 - a11 > 365)
        {
            int leapOff = GetLeapMonthOffset(a11, timeZone);
            int leapMonth = leapOff - 2;
            if (leapMonth < 0)
            {
                leapMonth += 12;
            }

            if (lunarLeap && lunarMonth != leapMonth)
            {
                return (0, 0, 0); // impossible: this month has no leap variant
            }

            if (lunarLeap || off >= leapOff)
            {
                off += 1;
            }
        }

        int monthStart = GetNewMoonDay(k + off, timeZone);
        return JdToDate(monthStart + lunarDay - 1);
    }
}
