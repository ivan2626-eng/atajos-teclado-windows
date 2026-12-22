using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AtajosTeclado;

public sealed class MainForm : Form
{
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint WM_HOTKEY = 0x0312;

    private readonly AppSettings _settings;
    private readonly BindingList<ShortcutSetting> _rows;
    private readonly DataGridView _grid;
    private readonly NotifyIcon _trayIcon;
    private readonly HashSet<int> _registeredIds = [];

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(nint hWnd, int id);

    public MainForm()
    {
        _settings = SettingsStore.Load();
        _rows = new BindingList<ShortcutSetting>(NormalizeSettings(_settings));

        Text = "Atajos de teclado";
        Width = 720;
        Height = 600;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(620, 420);

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false
        };

        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Atajo",
            DataPropertyName = "Letter",
            ReadOnly = true,
            Width = 90
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Aplicacion",
            DataPropertyName = "ApplicationPath",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        });
        _grid.DataSource = _rows;

        var browseButton = new Button { Text = "Agregar aplicacion", Width = 150 };
        browseButton.Click += BrowseApplication;

        var clearButton = new Button { Text = "Eliminar seleccion", Width = 150 };
        clearButton.Click += ClearApplication;

        var saveButton = new Button { Text = "Guardar y activar", Width = 150 };
        saveButton.Click += SaveAndRegister;

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 52,
            Padding = new Padding(10),
            FlowDirection = FlowDirection.LeftToRight
        };
        toolbar.Controls.AddRange([browseButton, clearButton, saveButton]);

        Controls.Add(_grid);
        Controls.Add(toolbar);

        _trayIcon = new NotifyIcon
        {
            Text = "Atajos de teclado",
            Icon = SystemIcons.Application,
            Visible = true,
            ContextMenuStrip = new ContextMenuStrip()
        };
        _trayIcon.ContextMenuStrip.Items.Add("Abrir", null, (_, _) => ShowWindow());
        _trayIcon.ContextMenuStrip.Items.Add("Salir", null, (_, _) => ExitApplication());
        _trayIcon.DoubleClick += (_, _) => ShowWindow();

        FormClosing += (_, args) =>
        {
            if (args.CloseReason == CloseReason.UserClosing)
            {
                args.Cancel = true;
                Hide();
            }
        };

        Load += (_, _) => RegisterShortcuts();
    }

    private static List<ShortcutSetting> NormalizeSettings(AppSettings settings)
    {
        var configured = settings.Shortcuts
            .Where(item => char.IsLetter(item.Letter))
            .ToDictionary(item => char.ToUpper(item.Letter), item => item.ApplicationPath);

        var rows = new List<ShortcutSetting>();
        for (char letter = 'A'; letter <= 'Z'; letter++)
        {
            rows.Add(new ShortcutSetting
            {
                Letter = letter,
                ApplicationPath = configured.GetValueOrDefault(letter, "")
            });
        }
        return rows;
    }

    private void BrowseApplication(object? sender, EventArgs args)
    {
        if (_grid.SelectedRows.Count == 0)
        {
            MessageBox.Show("Selecciona una letra primero.", "Atajos de teclado",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new OpenFileDialog
        {
            Title = "Selecciona una aplicacion",
            Filter = "Aplicaciones (*.exe)|*.exe|Todos los archivos (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            _rows[_grid.SelectedRows[0].Index].ApplicationPath = dialog.FileName;
    }

    private void ClearApplication(object? sender, EventArgs args)
    {
        foreach (DataGridViewRow row in _grid.SelectedRows)
            _rows[row.Index].ApplicationPath = "";
    }

    private void SaveAndRegister(object? sender, EventArgs args)
    {
        _settings.Shortcuts = _rows.ToList();
        SettingsStore.Save(_settings);
        RegisterShortcuts();
    }

    private void RegisterShortcuts()
    {
        foreach (var id in _registeredIds)
            UnregisterHotKey(Handle, id);
        _registeredIds.Clear();

        var conflicts = new List<string>();
        foreach (var row in _rows)
        {
            if (string.IsNullOrWhiteSpace(row.ApplicationPath))
                continue;

            int id = 1000 + row.Letter - 'A';
            if (RegisterHotKey(Handle, id, MOD_CONTROL | MOD_ALT, char.ToUpper(row.Letter)))
                _registeredIds.Add(id);
            else
                conflicts.Add($"Ctrl+Alt+{row.Letter}");
        }

        if (conflicts.Count > 0)
        {
            _trayIcon.BalloonTipTitle = "Atajos en conflicto";
            _trayIcon.BalloonTipText = $"No se pudieron registrar: {string.Join(", ", conflicts)}";
            _trayIcon.ShowBalloonTip(4000);
        }
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == WM_HOTKEY)
        {
            int id = message.WParam.ToInt32();
            int index = id - 1000;
            if (index >= 0 && index < _rows.Count)
                LaunchApplication(_rows[index].ApplicationPath);
        }
        base.WndProc(ref message);
    }

    private static void LaunchApplication(string applicationPath)
    {
        if (string.IsNullOrWhiteSpace(applicationPath))
            return;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = applicationPath,
                UseShellExecute = true
            });
        }
        catch (Exception exception)
        {
            MessageBox.Show($"No se pudo abrir la aplicacion:\n{exception.Message}",
                "Atajos de teclado", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ShowWindow()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        foreach (var id in _registeredIds)
            UnregisterHotKey(Handle, id);
        _registeredIds.Clear();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        Application.Exit();
    }
}
