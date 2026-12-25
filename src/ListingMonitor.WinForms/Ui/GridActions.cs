using DevExpress.Data;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;

namespace ListingMonitor.WinForms.Ui;

/// <summary>Grid satırlarına eski uygulamadaki gibi satır başına işlem düğmeleri (✏️ 🔄 🗑️ ...) ekler.</summary>
public static class GridActions
{
    private const string RepoName = "rowActionsRepo";

    public record RowAction(string Icon, string Tooltip, Action<object> Run);

    public static void Add(GridControl grid, GridView view, params RowAction[] actions)
    {
        // Sayfa her yenilendiğinde eski düğme tanımı birikmesin.
        foreach (var old in grid.RepositoryItems.Cast<RepositoryItem>().Where(r => r.Name == RepoName).ToList())
            grid.RepositoryItems.Remove(old);

        var repo = new RepositoryItemButtonEdit
        {
            Name = RepoName,
            TextEditStyle = TextEditStyles.HideTextEditor,
            AutoHeight = false
        };
        repo.Buttons.Clear();
        for (var i = 0; i < actions.Length; i++)
        {
            repo.Buttons.Add(new EditorButton(ButtonPredefines.Glyph)
            {
                Caption = actions[i].Icon,
                ToolTip = actions[i].Tooltip,
                Tag = i,
                Width = 34,
                Appearance = { Font = new Font("Segoe UI Emoji", 11f) }
            });
        }

        repo.ButtonClick += (_, e) =>
        {
            if (view.GetFocusedRow() is { } row && e.Button.Tag is int index)
                actions[index].Run(row);
        };
        grid.RepositoryItems.Add(repo);

        var column = view.Columns.AddVisible("İşlemler");
        column.UnboundType = UnboundColumnType.String;
        column.ColumnEdit = repo;
        column.ShowButtonMode = ShowButtonModeEnum.ShowAlways;
        column.OptionsColumn.AllowEdit = true;
        column.OptionsColumn.AllowSort = DevExpress.Utils.DefaultBoolean.False;
        column.OptionsFilter.AllowFilter = false;
        column.Width = 36 * actions.Length + 24;
        column.VisibleIndex = view.VisibleColumns.Count;
        view.OptionsBehavior.Editable = true;

        // Diğer sütunlar salt-okunur kalır; yalnızca işlem sütunu düğmelere izin verir.
        foreach (GridColumn other in view.Columns)
            if (other != column) other.OptionsColumn.AllowEdit = false;

        view.CustomUnboundColumnData += (_, e) =>
        {
            if (e.Column == column && e.IsGetData) e.Value = string.Empty;
        };
    }
}
