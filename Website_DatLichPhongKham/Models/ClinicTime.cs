namespace Website_DatLichPhongKham.Models;

// Giờ Việt Nam (UTC+7, không có giờ mùa hè). Cùng cách tính với LichHenController.
public static class ClinicTime
{
    public static DateTime NowVn() => DateTime.UtcNow.AddHours(7);

    public static DateOnly TodayVn() => DateOnly.FromDateTime(NowVn());
}