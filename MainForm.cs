using System.Diagnostics;

namespace XflowMapConverter;

internal sealed class MainForm : Form
{
    private readonly TextBox _path = new()
    {
        Dock = DockStyle.Top,
        ReadOnly = true,
        TabStop = false,
        PlaceholderText =
            "XMS JSON 파일을 여기에 끌어 놓거나 파일 선택을 누르세요."
    };

    private readonly TextBox _mapName = new()
    {
        Width = 220,
        PlaceholderText = "맵 이름"
    };

    private readonly Label _status = new()
    {
        Dock = DockStyle.Bottom,
        Height = 40,
        TextAlign = ContentAlignment.MiddleLeft
    };

    private string? _inputPath;

    private string? _baseMapPath;
    private readonly Label _baseMapLabel = new() { Dock = DockStyle.Top, Height = 24 };

    // Machine
    private readonly TextBox _machineId = new();
    private readonly TextBox _machineModel = new();
    private readonly TextBox _machineKind = new();
    private readonly TextBox _machineAlias = new();
    private readonly TextBox _controllerName = new();
    private readonly TextBox _vendor = new();
    private readonly TextBox _driverType = new();

    private readonly CheckBox _disabled = new()
    {
        Text = "Disabled"
    };

    private readonly CheckBox _inactive = new()
    {
        Text = "Inactive"
    };

    private readonly CheckBox _syncRequired = new()
    {
        Text = "SyncRequired"
    };

    // Pool
    private readonly DataGridView _pools = new()
    {
        Dock = DockStyle.Fill,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };

    private readonly DataGridView _domains = new()
    {
        Dock = DockStyle.Fill,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };

    public MainForm()
    {
        Text = "Xflow Map Converter";
        Width = 900;
        Height = 840;
        AutoScroll = true;
        AllowDrop = true;

        var choose = new Button
        {
            Text = "XMS JSON 파일 선택",
            Width = 130,
            Height = 36
        };

        var convert = new Button
        {
            Text = "변환 및 저장",
            Width = 130,
            Height = 36,
            Enabled = false
        };

        var nameLabel = new Label
        {
            Text = "맵 이름:",
            AutoSize = true,
            Padding = new Padding(0, 9, 0, 0)
        };

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 60,
            Padding = new Padding(12)
        };

        panel.Controls.Add(nameLabel);
        panel.Controls.Add(_mapName);
        panel.Controls.Add(choose);
        panel.Controls.Add(convert);
        var chooseBaseMap = new Button { Text = "기존 맵 선택", Width = 110, Height = 36 };
        var clearBaseMap = new Button { Text = "해제", Width = 55, Height = 36 };
        panel.Controls.Add(chooseBaseMap);
        panel.Controls.Add(clearBaseMap);

        chooseBaseMap.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog { Filter = "JSON files (*.json)|*.json" };
            if (dialog.ShowDialog() == DialogResult.OK)
                SetBaseMap(dialog.FileName);
        };
        clearBaseMap.Click += (_, _) => SetBaseMap(null);

        Controls.Add(_status);
        Controls.Add(CreateTransportDomainGroup());
        Controls.Add(CreatePoolGroup());
        Controls.Add(CreateMachineGroup());
        Controls.Add(_baseMapLabel);
        Controls.Add(panel);
        Controls.Add(_path);
        InitializeControls(SettingsStore.Load());
        SetBaseMap(null);

        choose.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "JSON files (*.json)|*.json"
            };

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                SetInput(dialog.FileName, convert);
            }
        };

        DragEnter += (_, e) =>
        {
            e.Effect =
                e.Data?.GetDataPresent(DataFormats.FileDrop) == true
                    ? DragDropEffects.Copy
                    : DragDropEffects.None;
        };

        DragDrop += (_, e) =>
        {
            var file =
                ((string[])e.Data!.GetData(DataFormats.FileDrop)!)[0];

            SetInput(file, convert);
        };

        convert.Click += (_, _) => Convert(convert);
    }

    private void InitializeControls(ConverterSettings settings)
    {
        // Machine
        _machineId.Text = settings.Machine.Id;
        _machineModel.Text = settings.Machine.Model;
        _machineKind.Text = settings.Machine.Kind;
        _machineAlias.Text = settings.Machine.Alias;
        _controllerName.Text =
            settings.Machine.ControllerName;
        _vendor.Text = settings.Machine.Vendor;
        _driverType.Text = settings.Machine.DriverType;

        _disabled.Checked =
            settings.Machine.Disabled;
        _inactive.Checked =
            settings.Machine.Inactive;
        _syncRequired.Checked =
            settings.Machine.SyncRequired;

        // Pool
        foreach (var pool in settings.Pools)
            _pools.Rows.Add(pool.Id, pool.Name, pool.MachineKind, string.Join(", ", pool.UnitIds));

        foreach (var domain in settings.TransportDomains)
        {
            _domains.Rows.Add(domain.Id, domain.Name, domain.MachineKind,
                string.Join(", ", domain.AllowedCarrierTypes), string.Join(", ", domain.UnitIds));
        }
    }

    private void SetBaseMap(string? path)
    {
        _baseMapPath = path;
        _baseMapLabel.Text = path ?? "기존 맵을 선택하면 해당 맵을 바탕으로 새 파일을 저장합니다.";
    }

    private void SetInput(string file, Button convert)
    {
        _inputPath = file;
        _path.Text = file;

        _mapName.Text =
            Path.GetFileNameWithoutExtension(file)
                .Split('.')[0];

        convert.Enabled = true;
        _status.Text = "변환할 준비가 되었습니다.";
    }

    private void Convert(Button button)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_inputPath))
            {
                throw new InvalidOperationException(
                    "입력 파일을 선택하세요.");
            }

            if (string.IsNullOrWhiteSpace(_mapName.Text))
            {
                throw new InvalidOperationException(
                    "맵 이름을 입력하세요.");
            }

            button.Enabled = false;
            _status.Text = "변환 중...";

            var settings = ReadSettingsFromForm();

            var mapName = _mapName.Text.Trim();
            if (mapName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new InvalidOperationException("맵 이름에 파일 이름으로 사용할 수 없는 문자가 있습니다.");

            var output = Path.Combine(Path.GetDirectoryName(_inputPath)!, mapName + ".map.xflow.json");
            if (_baseMapPath != null &&
                string.Equals(Path.GetFullPath(output), Path.GetFullPath(_baseMapPath), StringComparison.OrdinalIgnoreCase))
            {
                using var dialog = new SaveFileDialog
                {
                    Filter = "JSON files (*.json)|*.json",
                    InitialDirectory = Path.GetDirectoryName(output),
                    FileName = mapName + ".converted.map.xflow.json"
                };
                if (dialog.ShowDialog() != DialogResult.OK)
                {
                    _status.Text = "저장을 취소했습니다.";
                    return;
                }
                output = dialog.FileName;
            }

            MapConverter.Convert(_inputPath, output, mapName, settings, _baseMapPath);
            SettingsStore.Save(settings);
            _status.Text = $"완료: {output}";

            Process.Start(
                new ProcessStartInfo(
                    "explorer.exe",
                    $"/select,\"{output}\"")
                {
                    UseShellExecute = true
                });
        }
        catch (Exception ex)
        {
            _status.Text = ex.Message;

            MessageBox.Show(
                ex.Message,
                "변환 실패",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            button.Enabled = true;
        }
    }

    private ConverterSettings ReadSettingsFromForm()
    {
        _pools.EndEdit();
        var pools = new List<PoolSettings>();
        foreach (DataGridViewRow row in _pools.Rows)
        {
            if (row.IsNewRow)
                continue;

            if (!int.TryParse(CellText(row, 0), out var poolId))
                throw new InvalidOperationException($"Pool 설정 {row.Index + 1}행의 Id는 숫자여야 합니다.");

            var machineKind = CellText(row, 2);
            pools.Add(new PoolSettings
            {
                Id = poolId,
                Name = CellText(row, 1),
                MachineKind = machineKind.Length == 0 ? PoolSettings.DefaultMachineKind : machineKind,
                UnitIds = SplitList(CellText(row, 3))
            });
        }

        _domains.EndEdit();
        var domains = new List<TransportDomainSettings>();
        foreach (DataGridViewRow row in _domains.Rows)
        {
            if (row.IsNewRow)
                continue;

            if (!int.TryParse(CellText(row, 0), out var domainId))
                throw new InvalidOperationException($"Transport Domain 설정 {row.Index + 1}행의 Id는 숫자여야 합니다.");

            var machineKind = CellText(row, 2);
            domains.Add(new TransportDomainSettings
            {
                Id = domainId,
                Name = CellText(row, 1),
                MachineKind = machineKind.Length == 0 ? TransportDomainSettings.DefaultMachineKind : machineKind,
                AllowedCarrierTypes = SplitList(CellText(row, 3)),
                UnitIds = SplitList(CellText(row, 4))
            });
        }

        return new ConverterSettings
        {
            Machine = new MachineSettings
            {
                Id = _machineId.Text.Trim(),
                Model = _machineModel.Text.Trim(),
                Kind = _machineKind.Text.Trim(),
                Alias = _machineAlias.Text.Trim(),
                ControllerName = _controllerName.Text.Trim(),
                Vendor = _vendor.Text.Trim(),
                DriverType = _driverType.Text.Trim(),
                Disabled = _disabled.Checked,
                Inactive = _inactive.Checked,
                SyncRequired = _syncRequired.Checked
            },

            Pools = pools,

            TransportDomains = domains
        };
    }

    private Control CreateMachineGroup()
    {
        var group = new GroupBox
        {
            Text = "Machine 설정",
            Dock = DockStyle.Top,
            Height = 270,
            Padding = new Padding(10)
        };

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 9
        };

        table.ColumnStyles.Add(
            new ColumnStyle(SizeType.Absolute, 150));

        table.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        AddTextRow(table, 0, "Id", _machineId);
        AddTextRow(table, 1, "Model", _machineModel);
        AddTextRow(table, 2, "Kind", _machineKind);
        AddTextRow(table, 3, "Alias", _machineAlias);
        AddTextRow(
            table,
            4,
            "ControllerName",
            _controllerName);
        AddTextRow(table, 5, "Vendor", _vendor);
        AddTextRow(table, 6, "DriverType", _driverType);

        table.Controls.Add(_disabled, 0, 7);
        table.Controls.Add(_inactive, 1, 7);
        table.Controls.Add(_syncRequired, 0, 8);

        group.Controls.Add(table);

        return group;
    }

    private static string CellText(DataGridViewRow row, int column) =>
        row.Cells[column].Value?.ToString()?.Trim() ?? string.Empty;

    private static List<string> SplitList(string text) =>
        text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();

    private Control CreatePoolGroup()
    {
        _pools.Columns.Add("PoolId", "Id");
        _pools.Columns.Add("PoolName", "Name");
        _pools.Columns.Add("PoolMachineKind", "Machine Kind");
        _pools.Columns.Add("UnitIds", "Unit ID 목록 (쉼표 구분)");
        _pools.Columns["UnitIds"]!.FillWeight = 200;

        var group = new GroupBox
        {
            Text = "Pool 설정 (Unit ID가 비어 있으면 모든 변환 포트 연결)",
            Dock = DockStyle.Top,
            Height = 180,
            Padding = new Padding(10)
        };
        group.Controls.Add(_pools);
        return group;
    }

    private Control CreateTransportDomainGroup()
    {
        _domains.Columns.Add("DomainId", "Id");
        _domains.Columns.Add("DomainName", "Name");
        _domains.Columns.Add("DomainMachineKind", "Machine Kind");
        _domains.Columns.Add("AllowedCarrierTypes", "Allowed Carrier Types");
        _domains.Columns.Add("UnitIds", "Unit ID 목록 (쉼표 구분)");
        _domains.Columns["UnitIds"]!.FillWeight = 200;

        var group = new GroupBox
        {
            Text = "Transport Domain 설정 (Unit ID가 비어 있으면 모든 변환 포트 연결)",
            Dock = DockStyle.Top,
            Height = 180,
            Padding = new Padding(10)
        };
        group.Controls.Add(_domains);
        return group;
    }

    private static void AddTextRow(
        TableLayoutPanel table,
        int row,
        string labelText,
        TextBox textBox)
    {
        var label = new Label
        {
            Text = labelText,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Padding = new Padding(0, 6, 0, 0)
        };

        textBox.Dock = DockStyle.Fill;

        table.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 28));

        table.Controls.Add(label, 0, row);
        table.Controls.Add(textBox, 1, row);
    }
}
