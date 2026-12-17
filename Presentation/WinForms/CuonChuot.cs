using System.Runtime.InteropServices;

namespace LibraryManagementSystem.WinForms;

// Lăn chuột cho toàn ứng dụng:
// - lăn dọc: cuộn vùng đang nằm dưới con trỏ (không cần bấm vào trước);
// - giữ Shift + lăn, hoặc nghiêng bánh xe (chuột/touchpad có cuộn ngang): cuộn ngang bảng hoặc vùng có thanh cuộn ngang.
internal sealed class CuonChuot : IMessageFilter
{
    private const int WM_MOUSEWHEEL = 0x020A, WM_MOUSEHWHEEL = 0x020E;

    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    public bool PreFilterMessage(ref Message m)
    {
        if (m.Msg != WM_MOUSEWHEEL && m.Msg != WM_MOUSEHWHEEL) return false;
        var hwnd = WindowFromPoint(Cursor.Position);
        var target = Control.FromChildHandle(hwnd);
        if (target == null) return false;
        int delta = unchecked((short)((long)m.WParam >> 16));
        bool ngang = m.Msg == WM_MOUSEHWHEEL || (Control.ModifierKeys & Keys.Shift) != 0;
        if (ngang)
            // Nghiêng phải (+) và lăn xuống khi giữ Shift (-) đều là sang phải.
            return CuonNgang(target, m.Msg == WM_MOUSEHWHEEL ? delta : -delta);
        // Cuộn dọc: chuyển cho cửa sổ dưới con trỏ nếu khác cửa sổ đang giữ focus.
        if (hwnd != m.HWnd && hwnd != IntPtr.Zero)
        {
            SendMessage(hwnd, m.Msg, m.WParam, m.LParam);
            return true;
        }
        return false;
    }

    private static bool CuonNgang(Control control, int delta)
    {
        for (var c = control; c != null; c = c.Parent)
        {
            if (c is DataGridView grid)
            {
                var bar = grid.Controls.OfType<HScrollBar>().FirstOrDefault();
                if (bar is not { Visible: true }) continue;
                int max = Math.Max(0, bar.Maximum - bar.LargeChange + 1);
                int step = grid.LogicalToDeviceUnits(80) * delta / 120;
                grid.HorizontalScrollingOffset = Math.Clamp(grid.HorizontalScrollingOffset + step, 0, max);
                return true;
            }
            if (c is ScrollableControl panel && panel.HorizontalScroll.Visible)
            {
                var pos = panel.AutoScrollPosition;
                int step = panel.LogicalToDeviceUnits(80) * delta / 120;
                panel.AutoScrollPosition = new Point(Math.Max(0, -pos.X + step), -pos.Y);
                return true;
            }
        }
        return false;
    }
}
