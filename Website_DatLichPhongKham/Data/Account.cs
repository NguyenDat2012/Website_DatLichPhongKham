using System;
using System.Collections.Generic;

namespace Website_DatLichPhongKham.Data;

public partial class Account
{
    public int Id { get; set; }

    public string Email { get; set; } = null!;

    public string SoDienThoai { get; set; } = null!;

    public string MatKhau { get; set; } = null!;

    public bool TrangThai { get; set; }

    public DateTime NgayTao { get; set; }

    public int Role { get; set; }

    public virtual BacSi? BacSi { get; set; }

    public virtual BenhNhan? BenhNhan { get; set; }
}
