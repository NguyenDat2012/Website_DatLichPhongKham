namespace Website_DatLichPhongKham.Models
{
    /// Tên các Claim tuỳ chỉnh mà Header đọc để hiển thị thông tin bệnh nhân.
    ///   - ClaimTypes.Name        : họ tên bệnh nhân (BenhNhan.HoTen)
    ///   - ClinicClaimTypes.PatientCode : mã bệnh nhân đã định dạng, ví dụ "BN-00012"
    public static class ClinicClaimTypes
    {
        public const string PatientCode = "PatientCode";
    }
}
