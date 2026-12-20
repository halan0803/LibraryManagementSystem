namespace LibraryManagementSystem.Application.Events;

public sealed class ThuVienEventPublisher
{
    private readonly ITransactionManager tx; private readonly List<IThuVienObserver> observers = [];
    public string? LoiLuuTrangThai
    {
        get; private set;
    }
    public ThuVienEventPublisher(ITransactionManager tx)
    {
        this.tx = tx;
    }
    public void DangKy(IThuVienObserver observer)
    {
        if (observers.All(x => x.Ten != observer.Ten))
            observers.Add(observer);
    }
    public void HuyDangKy(IThuVienObserver observer) => observers.RemoveAll(x => x.Ten == observer.Ten);
    public void Phat(SuKienThuVien suKien) => Phat(suKien, observers.ToArray());

    private void Phat(SuKienThuVien suKien, IReadOnlyList<IThuVienObserver> canXuLy)
    {
        if (tx.DangGiaoDich)
            throw new InvalidOperationException("Chỉ phát sự kiện sau khi giao dịch đã commit.");
        foreach (var o in canXuLy)
        {
            try
            {
                tx.BatDau();
                var e = BatBuoc(tx.Kho<SuKienThuVien>().LayTheoMa(suKien.MaSuKien), "sự kiện đã commit");
                var id = e.MaSuKien + ":" + o.Ten;
                var repo = tx.Kho<XuLySuKien>();
                var status = repo.LayTheoMa(id);
                if (status?.ThanhCong == true)
                {
                    tx.Rollback();
                    continue;
                }
                if (status == null)
                {
                    status = new()
                    {
                        MaXuLy = id,
                        MaSuKien = e.MaSuKien,
                        TenObserver = o.Ten
                    };
                    repo.Luu(status);
                }
                status.SoLan++;
                try
                {
                    o.CapNhat(e);
                    status.ThanhCong = true;
                    status.Loi = null;
                }
                catch (Exception ex) { status.ThanhCong = false; status.Loi = ex.GetType().Name + ": " + ex.Message; }
                repo.CapNhat(status);
                tx.Commit();
            }
            catch (Exception ex) { tx.Rollback(); LoiLuuTrangThai = ex.Message; }
        }
    }
    public void XuLyTonDong()
    {
        if (tx.DangGiaoDich)
            throw new InvalidOperationException("Chỉ xử lý sự kiện sau khi giao dịch đã commit.");
        // Đọc một lần danh sách sự kiện và trạng thái xử lý, chỉ phát lại các cặp
        // (sự kiện, observer) chưa thành công. Trước đây mỗi sự kiện cũ đều mở lại
        // giao dịch (đọc lại cả tệp JSON), nên mỗi lệnh ghi chậm dần theo lịch sử.
        List<(SuKienThuVien SuKien, IThuVienObserver[] Observer)> tonDong;
        try
        {
            tx.BatDau();
            var daXong = tx.Kho<XuLySuKien>().LayTatCa()
                .Where(x => x.ThanhCong).Select(x => x.MaXuLy).ToHashSet();
            tonDong = tx.Kho<SuKienThuVien>().LayTatCa().OrderBy(x => x.ThoiDiem)
                .Select(e => (e, observers.Where(o => !daXong.Contains(e.MaSuKien + ":" + o.Ten)).ToArray()))
                .Where(x => x.Item2.Length > 0)
                .ToList();
            tx.Rollback();
        }
        catch (Exception e) { tx.Rollback(); LoiLuuTrangThai = e.Message; return; }
        foreach (var (suKien, canXuLy) in tonDong)
            Phat(suKien, canXuLy);
    }
}
