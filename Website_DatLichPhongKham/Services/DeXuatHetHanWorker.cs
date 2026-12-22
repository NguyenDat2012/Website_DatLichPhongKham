namespace Website_DatLichPhongKham.Services;

// Chạy nền: định kỳ chuyển đề xuất đổi lịch quá hạn sang HetHan và hủy lịch chưa được bệnh nhân phản hồi.
public class DeXuatHetHanWorker : BackgroundService
{
    private static readonly TimeSpan ChuKy = TimeSpan.FromMinutes(5);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DeXuatHetHanWorker> _logger;

    public DeXuatHetHanWorker(IServiceScopeFactory scopeFactory, ILogger<DeXuatHetHanWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(ChuKy);

        try
        {
            do
            {
                try
                {
                    // DbContext là scoped nên mỗi lượt chạy tạo một scope riêng.
                    using IServiceScope scope = _scopeFactory.CreateScope();
                    var doiLich = scope.ServiceProvider.GetRequiredService<DoiLichService>();

                    int soLichHuy = await doiLich.XuLyHetHanAsync();
                    if (soLichHuy > 0)
                    {
                        _logger.LogInformation("Đã hủy {So} lịch hẹn do quá hạn phản hồi đề xuất đổi lịch.", soLichHuy);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Lỗi một lượt (mất kết nối DB...) không được làm dừng job, lượt sau sẽ thử lại.
                    _logger.LogError(ex, "Lỗi khi xử lý đề xuất đổi lịch hết hạn.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Ứng dụng đang tắt.
        }
    }
}
