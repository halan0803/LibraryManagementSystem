using System.ComponentModel;

namespace LibraryManagementSystem.WinForms;

internal sealed partial class ThuVien
{
    private sealed record TrangDaXem(TacVu? Task, string? Source, Dictionary<string,string> Filter,
        string Description, string Keyword, bool Available, string? Tab, string? SortColumn,
        SortOrder SortOrder, Dictionary<string,string> Keys, int Row, int Column, int Top, int Left,
        Dictionary<string,object>? Conditions, object? Receipt, Point Scroll);

    private readonly Button back = AppTheme.Button("Quay lại",AppTheme.Side);
    private readonly Stack<TrangDaXem> history = new();
    private bool restoring;
    private bool changingTabs;
    private Dictionary<string,object>? conditions;
    private object? receipt;

    private void Remember()
    {
        if (restoring || changingTabs || IsDisposed || Disposing || title.Text.Length == 0) return;
        var grid = Grid;
        var keys = new Dictionary<string,string>();
        if (grid?.CurrentRow is { } row)
        {
            foreach (DataGridViewCell cell in row.Cells)
            {
                string name = cell.OwningColumn!.Name;
                if (name.StartsWith("Ma") || name is "Khu" or "Tang" or "Day")
                    keys[name] = cell.Value?.ToString() ?? "";
            }
        }
        history.Push(new TrangDaXem(active,source,new(filter),description.Text,keyword.Text,available.Checked,
            result.SelectedTab?.Name,grid?.SortedColumn?.Name,grid?.SortOrder ?? SortOrder.None,keys,
            grid?.CurrentCell?.RowIndex ?? -1,grid?.CurrentCell?.ColumnIndex ?? 0,
            grid?.FirstDisplayedScrollingRowIndex ?? -1,grid?.HorizontalScrollingOffset ?? 0,
            conditions,receipt,dashboard?.AutoScrollPosition ?? Point.Empty));
        back.Enabled = true;
    }

    private void GoBack()
    {
        if (restoring || !history.TryPop(out var state)) return;
        restoring = true;
        try
        {
            var node = state.Task == null ? home : nodes.GetValueOrDefault(state.Task.Ten) ?? home;
            nav.SelectedNode = node;
            node.EnsureVisible();
            if (state.Task == null)
            {
                TongQuan();
                if (dashboard != null) dashboard.AutoScrollPosition = new Point(-state.Scroll.X,-state.Scroll.Y);
                return;
            }
            SelectTask(state.Task,state.Source,state.Filter,state);
            if (state.Tab != null && result.TabPages.ContainsKey(state.Tab))
                result.SelectedTab = result.TabPages[state.Tab];
            if (Grid is { RowCount: > 0 } grid) RestoreGrid(grid,state);
            UpdateCount();
        }
        finally
        {
            restoring = false;
            back.Enabled = history.Count > 0;
        }
    }

    private static void RestoreGrid(DataGridView grid,TrangDaXem state)
    {
        if (state.SortColumn != null && grid.Columns[state.SortColumn] is { } sort)
            grid.Sort(sort,state.SortOrder == SortOrder.Descending ? ListSortDirection.Descending : ListSortDirection.Ascending);
        var selected = state.Keys.Count == 0 ? null : grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r =>
            state.Keys.All(k => grid.Columns.Contains(k.Key) && r.Cells[k.Key].Value?.ToString() == k.Value));
        selected ??= grid.Rows[Math.Clamp(state.Row,0,grid.RowCount-1)];
        grid.CurrentCell = selected.Cells[Math.Min(state.Column,grid.ColumnCount-1)];
        if (state.Top >= 0) grid.FirstDisplayedScrollingRowIndex = Math.Min(state.Top,grid.RowCount-1);
        grid.HorizontalScrollingOffset = state.Left;
    }

    private object? ReadAgain(TacVu task,Dictionary<string,object> values)
    {
        if (task.Ghi) throw new InvalidOperationException("Chỉ được tải lại tác vụ đọc.");
        var inputs = new Dictionary<string,Control>();
        try
        {
            foreach (var (name,value) in values)
            {
                var control = DuLieuNhap.TaoO(name,session,chon: false);
                inputs.Add(name,control);
                if (control is DateTimePicker date) date.Value = (DateTime)value;
                else if (control is CheckBox check) check.Checked = (bool)value;
                else control.Text = (string)value;
            }
            return task.Chay(new DuLieuNhap(inputs,Guid.NewGuid().ToString()));
        }
        finally { foreach (var input in inputs.Values) input.Dispose(); }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData != (Keys.Alt | Keys.Left) && keyData != Keys.BrowserBack)
            return base.ProcessCmdKey(ref msg,keyData);
        GoBack();
        return true;
    }
}
