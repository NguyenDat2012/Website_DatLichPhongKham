using System;
using System.Collections.Generic;

namespace Website_DatLichPhongKham.Data;

public partial class DichVu
{
    public int Id { get; set; }

    public string TenDichVu { get; set; } = null!;

    public string MoTa { get; set; } = null!;

    public decimal GiaKham { get; set; }

    public bool TrangThai { get; set; }

    public string Loai { get; set; } = null!;

    public virtual ICollection<BacSiDichVu> BacSiDichVus { get; set; } = new List<BacSiDichVu>();
}
