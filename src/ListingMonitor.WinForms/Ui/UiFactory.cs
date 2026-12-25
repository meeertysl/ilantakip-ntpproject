using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace ListingMonitor.WinForms.Ui;

public enum ButtonKind { Primary, Success, Warning, Danger, Ghost }

/// <summary>Eski uygulamadaki kart/başlık/düğme görünümünü üreten yardımcılar.</summary>
public static class UiFactory
{
    private static readonly string FontName = "Segoe UI";

    public static Label Text(string text, float size = 11f, bool bold = false, Role role = Role.Text)
    {
        var label = new Label
        {
            Text = text,
            AutoSize = true,
            BackColor = Color.Transparent,
            Font = new Font(FontName, size, bold ? FontStyle.Bold : FontStyle.Regular)
        };
        Theme.Bind(label, role, foreground: true);
        return label;
    }

    /// <summary>Yuvarlak köşe yerine düz, dolgulu kart paneli (zemin renginden ayrışır).</summary>
    public static Panel Card(int padding = 20)
    {
        var panel = new Panel { Padding = new Padding(padding), Margin = new Padding(0, 0, 0, 14) };
        Theme.Bind(panel, Role.Card);
        return panel;
    }

    public static Panel Surface()
    {
        var panel = new Panel { Dock = DockStyle.Fill };
        Theme.Bind(panel, Role.Background);
        return panel;
    }

    /// <summary>Sayfa başlığı satırı: solda başlık, sağda düğmeler.</summary>
    public static Panel PageHeader(string title, params Control[] rightButtons)
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 64, Padding = new Padding(0, 12, 0, 12) };
        Theme.Bind(header, Role.Background);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent
        };
        buttons.Controls.AddRange(rightButtons);

        var heading = Text(title, 18f, bold: true);
        heading.Dock = DockStyle.Left;
        heading.TextAlign = ContentAlignment.MiddleLeft;

        header.Controls.Add(buttons);
        header.Controls.Add(heading);
        return header;
    }

    public static SimpleButton Button(string text, ButtonKind kind, EventHandler? onClick = null, int width = 0)
    {
        var (back, hover) = kind switch
        {
            ButtonKind.Success => (Theme.Success, Theme.Hex("#34D399")),
            ButtonKind.Warning => (Theme.Warning, Theme.Hex("#FBBF24")),
            ButtonKind.Danger => (Theme.Danger, Theme.Hex("#F87171")),
            ButtonKind.Ghost => (Color.Empty, Color.Empty),
            _ => (Theme.Accent, Theme.Hex("#60A5FA"))
        };

        var button = new SimpleButton
        {
            Text = text,
            Height = 38,
            Width = width > 0 ? width : Math.Max(120, text.Length * 9 + 36),
            Margin = new Padding(8, 0, 0, 0),
            Cursor = Cursors.Hand
        };
        button.Appearance.Font = new Font(FontName, 10f, FontStyle.Bold);
        button.LookAndFeel.UseDefaultLookAndFeel = false;
        button.LookAndFeel.SetStyle(DevExpress.LookAndFeel.LookAndFeelStyle.Flat, false, false);
        button.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;

        if (kind != ButtonKind.Ghost)
        {
            button.Appearance.BackColor = back;
            button.Appearance.ForeColor = Color.White;
            button.AppearanceHovered.BackColor = hover;
            button.AppearanceHovered.ForeColor = Color.White;
            button.AppearancePressed.BackColor = back;
            button.AppearancePressed.ForeColor = Color.White;
        }
        else
        {
            void Apply()
            {
                button.Appearance.BackColor = Theme.IsDark ? Theme.Hex("#334155") : Theme.Hex("#E2E8F0");
                button.Appearance.ForeColor = Theme.Text;
                button.AppearanceHovered.BackColor = Theme.IsDark ? Theme.Hex("#475569") : Theme.Hex("#CBD5E1");
                button.AppearanceHovered.ForeColor = Theme.Text;
                button.AppearancePressed.BackColor = button.Appearance.BackColor;
                button.AppearancePressed.ForeColor = Theme.Text;
            }
            Apply();
            Theme.Changed += Apply;
            button.Disposed += (_, _) => Theme.Changed -= Apply;
        }

        if (onClick != null) button.Click += onClick;
        return button;
    }

    /// <summary>Tek tip görünümlü, salt-okunur (satır işlem düğmeleri hariç) GridControl.</summary>
    public static GridControl Grid(out GridView view)
    {
        var grid = new GridControl { Dock = DockStyle.Fill };
        view = new GridView(grid);
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowAutoFilterRow = true;
        view.OptionsView.ColumnAutoWidth = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.RowAutoHeight = false;
        view.RowHeight = 34;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.BestFitMaxRowCount = 200;
        grid.MainView = view;
        return grid;
    }

    public static void Bind<T>(GridControl grid, List<T> rows, bool bestFit = true)
    {
        var view = (GridView)grid.MainView;
        grid.DataSource = rows;
        view.PopulateColumns();
        if (bestFit) view.BestFitColumns();
    }
}
