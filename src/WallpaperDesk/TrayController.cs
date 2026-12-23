using System.Windows;
using System.Windows.Media;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace WallpaperDesk;

internal sealed class TrayController : IDisposable
{
    private readonly MainWindow window;
    private readonly Forms.NotifyIcon icon;
    private readonly Forms.ContextMenuStrip menu = new();
    private readonly Forms.ToolStripMenuItem open = new();
    private readonly Forms.ToolStripMenuItem next = new();
    private readonly Forms.ToolStripMenuItem previous = new();
    private readonly Forms.ToolStripMenuItem pause = new();
    private readonly Forms.ToolStripMenuItem widgets = new();
    private readonly Forms.ToolStripMenuItem exit = new();
    private readonly Forms.ToolStripProfessionalRenderer darkRenderer = new(new DarkMenuColors());
    private readonly Drawing.Icon trayIcon;
    private bool disposed;

    internal TrayController(MainWindow window, Action quit)
    {
        this.window = window;
        try
        {
            using (var iconStream = Application.GetResourceStream(
                new Uri("pack://application:,,,/WallpaperDesk;component/Assets/WallpaperDesk.ico"))!.Stream)
            using (var loadedIcon = new Drawing.Icon(iconStream, Forms.SystemInformation.SmallIconSize))
                trayIcon = (Drawing.Icon)loadedIcon.Clone();
            menu.Items.AddRange([open, new Forms.ToolStripSeparator(), next, previous, pause, widgets, new Forms.ToolStripSeparator(), exit]);
            menu.Opening += (_, _) => RefreshMenu();
            open.Click += (_, _) => OnUi(window.OpenSettings);
            next.Click += (_, _) => OnUi(async () => await window.ChangePhotoAsync(previous: false));
            previous.Click += (_, _) => OnUi(async () => await window.ChangePhotoAsync(previous: true));
            pause.Click += (_, _) => OnUi(window.TogglePause);
            widgets.Click += (_, _) => OnUi(window.ToggleWidgets);
            exit.Click += (_, _) => OnUi(quit);
            icon = new Forms.NotifyIcon { Icon = trayIcon, Text = "WallpaperDesk", ContextMenuStrip = menu };
            icon.BalloonTipClicked += (_, _) => OnUi(window.OpenUpdatePage);
            icon.MouseDoubleClick += (_, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left)
                    OnUi(window.OpenSettings);
            };
            try { icon.Visible = true; }
            catch
            {
                icon.Dispose();
                throw;
            }
            window.UpdateAvailable += ShowUpdate;
        }
        catch
        {
            trayIcon?.Dispose();
            menu.Dispose();
            throw;
        }
    }

    private void OnUi(Action command)
    {
        window.Dispatcher.BeginInvoke(() =>
        {
            if (!disposed)
                command();
        });
    }

    private void RefreshMenu()
    {
        var ui = window.Ui;
        open.Text = ui["OpenSettings"];
        next.Text = ui["TrayNext"];
        previous.Text = ui["TrayPrevious"];
        pause.Text = ui[window.RotationPaused ? "Resume" : "Pause"];
        widgets.Text = ui[window.WidgetsHidden ? "ShowWidgets" : "HideWidgets"];
        exit.Text = ui["Exit"];
        next.Enabled = window.CanGoNext;
        previous.Enabled = window.CanGoBack;
        widgets.Enabled = window.HasEnabledWidgets;

        var dark = !SystemParameters.HighContrast &&
            window.TryFindResource("ApplicationBackgroundBrush") is SolidColorBrush brush && brush.Color.R < 100;
        if (dark)
            menu.Renderer = darkRenderer;
        else
            menu.RenderMode = Forms.ToolStripRenderMode.System;
        foreach (Forms.ToolStripItem item in menu.Items)
            item.ForeColor = dark ? Drawing.Color.WhiteSmoke : Drawing.SystemColors.MenuText;
    }

    private void ShowUpdate(Version version)
    {
        var ui = window.Ui;
        icon.ShowBalloonTip(5000, ui.Format("UpdateAvailable", version), ui["UpdateNotificationHint"], Forms.ToolTipIcon.Info);
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        window.UpdateAvailable -= ShowUpdate;
        icon.Visible = false;
        icon.Dispose();
        menu.Dispose();
        trayIcon.Dispose();
    }

    private sealed class DarkMenuColors : Forms.ProfessionalColorTable
    {
        public override Drawing.Color ToolStripDropDownBackground => Drawing.Color.FromArgb(35, 35, 35);
        public override Drawing.Color ImageMarginGradientBegin => ToolStripDropDownBackground;
        public override Drawing.Color ImageMarginGradientMiddle => ToolStripDropDownBackground;
        public override Drawing.Color ImageMarginGradientEnd => ToolStripDropDownBackground;
        public override Drawing.Color MenuItemSelected => Drawing.Color.FromArgb(66, 66, 66);
        public override Drawing.Color MenuItemBorder => MenuItemSelected;
        public override Drawing.Color MenuBorder => Drawing.Color.DimGray;
        public override Drawing.Color SeparatorDark => MenuBorder;
        public override Drawing.Color SeparatorLight => ToolStripDropDownBackground;
    }
}
