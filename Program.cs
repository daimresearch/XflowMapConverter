//using System.Diagnostics;

//namespace XflowMapConverter;

//internal static class Program {
//    [STAThread]
//    static void Main() {
//        ApplicationConfiguration.Initialize();
//        Application.Run(new MainForm());
//    }
//}

//internal sealed class MainForm : Form {
//    private readonly TextBox _path = new() { Dock = DockStyle.Top, ReadOnly = true, TabStop = false, PlaceholderText = "XMS JSON 파일을 여기에 끌어 놓거나 파일 선택을 누르세요." };
//    private readonly TextBox _mapName = new() { Width = 220, PlaceholderText = "맵 이름" };
//    private readonly Label _status = new() { Dock = DockStyle.Bottom, Height = 40, TextAlign = ContentAlignment.MiddleLeft };
//    private string? _inputPath;

//    private readonly ConverterSettings _converterSettings;
//    private readonly TextBox _machineId = new();
//    private readonly TextBox _machineModel = new();
//    private readonly TextBox _machineKind = new();
//    private readonly TextBox _machineAlias = new();
//    private readonly TextBox _controllerName = new();
//    private readonly TextBox _vendor = new();
//    private readonly TextBox _driverType = new();

//    private readonly CheckBox _disabled = new()
//    {
//        Text = "Disabled"
//    };

//    private readonly CheckBox _inactive = new()
//    {
//        Text = "Inactive"
//    };

//    private readonly CheckBox _syncRequired = new()
//    {
//        Text = "SyncRequired"
//    };

//    public MainForm() {
//        _converterSettings = SettingsStore.Load();

//        Text = "Xflow Map Converter"; 
//        Width = 760; 
//        Height = 520; 
//        AllowDrop = true;

//        InitializeMachineControls();

//        var choose = new Button { Text = "XMS JSON 파일 선택", Width = 130, Height = 36 };
//        var convert = new Button { Text = "변환 및 저장", Width = 130, Height = 36, Enabled = false };
//        var nameLabel = new Label { Text = "맵 이름:", AutoSize = true, Padding = new Padding(0, 9, 0, 0) };
//        var panel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 60, Padding = new Padding(12) };

//        //panel.Controls.Add(choose); panel.Controls.Add(convert);
//        panel.Controls.Add(nameLabel); 
//        panel.Controls.Add(_mapName); 
//        panel.Controls.Add(choose); 
//        panel.Controls.Add(convert);

//        Controls.Add(_status);
//        Controls.Add(CreateMachineGroup());
//        Controls.Add(panel);
//        Controls.Add(_path);

//        choose.Click += (_, _) => { using var dialog = new OpenFileDialog { Filter = "JSON files (*.json)|*.json" }; if (dialog.ShowDialog() == DialogResult.OK) SetInput(dialog.FileName, convert); };
//        DragEnter += (_, e) => e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true ? DragDropEffects.Copy : DragDropEffects.None;
//        DragDrop += (_, e) => { var file = ((string[])e.Data!.GetData(DataFormats.FileDrop)!)[0]; SetInput(file, convert); };
//        convert.Click += (_, _) => Convert(convert);

//    }

//    private void SetInput(string file, Button convert)
//    {
//        _inputPath = file;
//        _path.Text = file;
//        _mapName.Text = Path.GetFileNameWithoutExtension(file).Split('.')[0];
//        convert.Enabled = true;
//        _status.Text = "변환할 준비가 되었습니다.";
//    }

//    private void Convert(Button button) {
//        //try {
//        //    if (string.IsNullOrWhiteSpace(_mapName.Text)) throw new InvalidOperationException("맵 이름을 입력하세요.");
//        //    button.Enabled = false; _status.Text = "변환 중..."; Application.DoEvents();
//        //    var output = Path.Combine(Path.GetDirectoryName(_inputPath!)!, _mapName.Text + ".map.xflow.json");
//        //    MapConverter.Convert(_inputPath!, output, _mapName.Text.Trim());
//        //    _status.Text = $"완료: {output}"; Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{output}\"") { UseShellExecute = true });
//        //} catch (Exception ex) { _status.Text = ex.Message; MessageBox.Show(ex.Message, "변환 실패", MessageBoxButtons.OK, MessageBoxIcon.Error); }
//        //finally { button.Enabled = true; }
//        try
//        {
//            if (string.IsNullOrWhiteSpace(_inputPath))
//                throw new InvalidOperationException("입력 파일을 선택하세요.");

//            if (string.IsNullOrWhiteSpace(_mapName.Text))
//                throw new InvalidOperationException("맵 이름을 입력하세요.");

//            button.Enabled = false;
//            _status.Text = "변환 중...";
//            Application.DoEvents();

//            var machineSettings = ReadMachineSettingsFromForm();

//            if (string.IsNullOrWhiteSpace(machineSettings.Id))
//                throw new InvalidOperationException("Machine Id를 입력하세요.");

//            // 화면의 현재 값을 설정파일에 저장
//            SettingsStore.Save(new ConverterSettings
//            {
//                Machine = machineSettings
//            });

//            var output = Path.Combine(
//                Path.GetDirectoryName(_inputPath)!,
//                _mapName.Text.Trim() + ".map.xflow.json");

//            MapConverter.Convert(
//                _inputPath,
//                output,
//                _mapName.Text.Trim(),
//                machineSettings);

//            _status.Text = $"완료: {output}";

//            Process.Start(
//                new ProcessStartInfo(
//                    "explorer.exe",
//                    $"/select,\"{output}\"")
//                {
//                    UseShellExecute = true
//                });
//        }
//        catch (Exception ex)
//        {
//            _status.Text = ex.Message;

//            MessageBox.Show(
//                ex.Message,
//                "변환 실패",
//                MessageBoxButtons.OK,
//                MessageBoxIcon.Error);
//        }
//        finally
//        {
//            button.Enabled = true;
//        }
//    }

//    private void InitializeMachineControls()
//    {
//        _machineId.Text = _machineSettings.Id;
//        _machineModel.Text = _machineSettings.Model;
//        _machineKind.Text = _machineSettings.Kind;
//        _machineAlias.Text = _machineSettings.Alias;
//        _controllerName.Text = _machineSettings.ControllerName;
//        _vendor.Text = _machineSettings.Vendor;
//        _driverType.Text = _machineSettings.DriverType;

//        _disabled.Checked = _machineSettings.Disabled;
//        _inactive.Checked = _machineSettings.Inactive;
//        _syncRequired.Checked = _machineSettings.SyncRequired;
//    }

//    private Control CreateMachineGroup()
//    {
//        var group = new GroupBox
//        {
//            Text = "Machine 설정",
//            Dock = DockStyle.Top,
//            Height = 270,
//            Padding = new Padding(10)
//        };

//        var table = new TableLayoutPanel
//        {
//            Dock = DockStyle.Fill,
//            ColumnCount = 2,
//            RowCount = 10,
//            AutoSize = true
//        };

//        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
//        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

//        AddTextRow(table, 0, "Id", _machineId);
//        AddTextRow(table, 1, "Model", _machineModel);
//        AddTextRow(table, 2, "Kind", _machineKind);
//        AddTextRow(table, 3, "Alias", _machineAlias);
//        AddTextRow(table, 4, "ControllerName", _controllerName);
//        AddTextRow(table, 5, "Vendor", _vendor);
//        AddTextRow(table, 6, "DriverType", _driverType);

//        table.Controls.Add(_disabled, 0, 7);
//        table.Controls.Add(_inactive, 1, 7);
//        table.Controls.Add(_syncRequired, 0, 8);

//        group.Controls.Add(table);

//        return group;
//    }

//    private static void AddTextRow(
//        TableLayoutPanel table,
//        int row,
//        string labelText,
//        TextBox textBox)
//    {
//        var label = new Label
//        {
//            Text = labelText,
//            AutoSize = true,
//            Anchor = AnchorStyles.Left,
//            Padding = new Padding(0, 6, 0, 0)
//        };

//        textBox.Dock = DockStyle.Fill;

//        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
//        table.Controls.Add(label, 0, row);
//        table.Controls.Add(textBox, 1, row);
//    }

//    private MachineSettings ReadMachineSettingsFromForm()
//    {
//        return new MachineSettings
//        {
//            Id = _machineId.Text.Trim(),
//            Model = _machineModel.Text.Trim(),
//            Kind = _machineKind.Text.Trim(),
//            Alias = _machineAlias.Text.Trim(),
//            ControllerName = _controllerName.Text.Trim(),
//            Vendor = _vendor.Text.Trim(),
//            DriverType = _driverType.Text.Trim(),
//            Disabled = _disabled.Checked,
//            Inactive = _inactive.Checked,
//            SyncRequired = _syncRequired.Checked
//        };
//    }
//}

using System.Diagnostics;

namespace XflowMapConverter;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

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

    private readonly ConverterSettings _converterSettings;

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
    private readonly TextBox _poolId = new();
    private readonly TextBox _poolName = new();

    // TransportDomain
    private readonly TextBox _domainId = new();
    private readonly TextBox _domainName = new();
    private readonly TextBox _domainMachineKind = new();
    private readonly TextBox _allowedCarrierTypes = new();

    public MainForm()
    {
        _converterSettings = SettingsStore.Load();

        Text = "Xflow Map Converter";
        Width = 760;
        Height = 720;
        AutoScroll = true;
        AllowDrop = true;

        InitializeControls();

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

        Controls.Add(_status);
        Controls.Add(CreateTransportDomainGroup());
        Controls.Add(CreatePoolGroup());
        Controls.Add(CreateMachineGroup());
        Controls.Add(panel);
        Controls.Add(_path);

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

    private void InitializeControls()
    {
        // Machine
        _machineId.Text = _converterSettings.Machine.Id;
        _machineModel.Text = _converterSettings.Machine.Model;
        _machineKind.Text = _converterSettings.Machine.Kind;
        _machineAlias.Text = _converterSettings.Machine.Alias;
        _controllerName.Text =
            _converterSettings.Machine.ControllerName;
        _vendor.Text = _converterSettings.Machine.Vendor;
        _driverType.Text = _converterSettings.Machine.DriverType;

        _disabled.Checked =
            _converterSettings.Machine.Disabled;
        _inactive.Checked =
            _converterSettings.Machine.Inactive;
        _syncRequired.Checked =
            _converterSettings.Machine.SyncRequired;

        // Pool
        _poolId.Text = _converterSettings.Pool.Id.ToString();
        _poolName.Text = _converterSettings.Pool.Name;

        // TransportDomain
        _domainId.Text =
            _converterSettings.TransportDomain.Id.ToString();
        _domainName.Text =
            _converterSettings.TransportDomain.Name;
        _domainMachineKind.Text =
            _converterSettings.TransportDomain.MachineKind;
        _allowedCarrierTypes.Text = string.Join(
            ",",
            _converterSettings.TransportDomain.AllowedCarrierTypes);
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
            Application.DoEvents();

            var settings = ReadSettingsFromForm();

            if (string.IsNullOrWhiteSpace(settings.Machine.Id))
            {
                throw new InvalidOperationException(
                    "Machine Id를 입력하세요.");
            }

            // 화면의 모든 값을 설정파일에 저장
            SettingsStore.Save(settings);

            var output = Path.Combine(
                Path.GetDirectoryName(_inputPath)!,
                _mapName.Text.Trim() + ".map.xflow.json");

            MapConverter.Convert(
                _inputPath,
                output,
                _mapName.Text.Trim(),
                settings);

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
        if (!int.TryParse(_poolId.Text.Trim(), out var poolId))
        {
            throw new InvalidOperationException(
                "Pool Id는 숫자여야 합니다.");
        }

        if (!int.TryParse(_domainId.Text.Trim(), out var domainId))
        {
            throw new InvalidOperationException(
                "Transport Domain Id는 숫자여야 합니다.");
        }

        var allowedCarrierTypes = _allowedCarrierTypes.Text
            .Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries)
            .Select(value => value.Trim())
            .Where(value => value.Length > 0)
            .ToList();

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

            Pool = new PoolSettings
            {
                Id = poolId,
                Name = _poolName.Text.Trim()
            },

            TransportDomain = new TransportDomainSettings
            {
                Id = domainId,
                Name = _domainName.Text.Trim(),
                MachineKind = _domainMachineKind.Text.Trim(),
                AllowedCarrierTypes = allowedCarrierTypes
            }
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

    private Control CreatePoolGroup()
    {
        var group = new GroupBox
        {
            Text = "Pool 설정",
            Dock = DockStyle.Top,
            Height = 90,
            Padding = new Padding(10)
        };

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2
        };

        table.ColumnStyles.Add(
            new ColumnStyle(SizeType.Absolute, 150));

        table.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        AddTextRow(table, 0, "Pool Id", _poolId);
        AddTextRow(table, 1, "Pool Name", _poolName);

        group.Controls.Add(table);

        return group;
    }

    private Control CreateTransportDomainGroup()
    {
        var group = new GroupBox
        {
            Text = "Transport Domain 설정",
            Dock = DockStyle.Top,
            Height = 145,
            Padding = new Padding(10)
        };

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4
        };

        table.ColumnStyles.Add(
            new ColumnStyle(SizeType.Absolute, 150));

        table.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        AddTextRow(table, 0, "Domain Id", _domainId);
        AddTextRow(table, 1, "Domain Name", _domainName);
        AddTextRow(
            table,
            2,
            "Machine Kind",
            _domainMachineKind);

        AddTextRow(
            table,
            3,
            "Allowed Carrier Types",
            _allowedCarrierTypes);

        group.Controls.Add(table);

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
