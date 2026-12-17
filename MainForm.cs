using System.Globalization;
using DevTeamPerformanceTracker.Data;
using DevTeamPerformanceTracker.Models;

namespace DevTeamPerformanceTracker;

/// <summary>
/// Developer Team Performance Tracker - main window.
/// Layout follows Figure 3: developer data inputs, performance data inputs,
/// INSERT / UPDATE / DELETE buttons, and a grid that shows the computed
/// SCORE and TOTAL SALARY (never stored in the database).
/// </summary>
public sealed class MainForm : Form
{
    private readonly DeveloperRepository _repo;

    // Input controls
    private readonly TextBox _txtName = new();
    private readonly ComboBox _cmbProject = new();
    private readonly ComboBox _cmbStatus = new();
    private readonly NumericUpDown _numFeatures = new();
    private readonly NumericUpDown _numBugs = new();

    private readonly Button _btnInsert = new();
    private readonly Button _btnUpdate = new();
    private readonly Button _btnDelete = new();
    private readonly Button _btnClear = new();

    private readonly DataGridView _grid = new();
    private readonly Label _lblStatus = new();

    // The developer currently selected in the grid (for Update/Delete).
    private int? _selectedDevId;

    private static readonly CultureInfo Id = CultureInfo.GetCultureInfo("id-ID");

    public MainForm(DeveloperRepository repo)
    {
        _repo = repo;
        BuildUi();
        LoadProjects();
        LoadStatuses();
        RefreshGrid();
    }

    // ================================================================
    //  UI construction
    // ================================================================
    private void BuildUi()
    {
        // Single-column layout matching the Figure 2/3 wireframe.
        Text = "App Title";
        ClientSize = new Size(560, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f);
        BackColor = Color.WhiteSmoke;

        const int margin = 16;
        const int innerWidth = 528;   // developer form width
        const int labelX = 16;
        const int colonX = 110;
        const int fieldX = 130;
        const int fieldW = 230;

        // ---------- LOGO box (top-left) ----------
        var logo = new Label
        {
            Text = "LOGO",
            TextAlign = ContentAlignment.MiddleCenter,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White
        };
        logo.SetBounds(margin, margin, 90, 48);
        Controls.Add(logo);

        // ---------- Title block ----------
        var lblAppTitle = new Label
        {
            Text = "App Title",
            Font = new Font("Segoe UI", 15f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(190, margin + 2)
        };
        Controls.Add(lblAppTitle);

        var lblSubtitle = new Label
        {
            Text = "Developer Team Performance Tracker",
            Font = new Font("Segoe UI", 9f),
            AutoSize = true,
            Location = new Point(192, margin + 32)
        };
        Controls.Add(lblSubtitle);

        // ---------- DEVELOPER DATA ----------
        var grpDev = new GroupBox
        {
            Text = "DEVELOPER DATA",
            Location = new Point(margin, 78),
            Size = new Size(innerWidth, 118)
        };

        grpDev.Controls.Add(MakeLabel("Developer Name", labelX, 26));
        grpDev.Controls.Add(MakeLabel(":", colonX, 26));
        _txtName.SetBounds(fieldX, 23, fieldW, 24);
        grpDev.Controls.Add(_txtName);

        grpDev.Controls.Add(MakeLabel("Select Project", labelX, 58));
        grpDev.Controls.Add(MakeLabel(":", colonX, 58));
        _cmbProject.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbProject.SetBounds(fieldX, 55, fieldW, 24);
        grpDev.Controls.Add(_cmbProject);

        grpDev.Controls.Add(MakeLabel("Contract Status", labelX, 90));
        grpDev.Controls.Add(MakeLabel(":", colonX, 90));
        _cmbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbStatus.SetBounds(fieldX, 87, fieldW, 24);
        grpDev.Controls.Add(_cmbStatus);
        Controls.Add(grpDev);

        // ---------- PERFORMANCE DATA ----------
        var grpPerf = new GroupBox
        {
            Text = "PERFORMANCE DATA",
            Location = new Point(margin, 204),
            Size = new Size(innerWidth, 86)
        };

        grpPerf.Controls.Add(MakeLabel("Features Done", labelX, 26));
        grpPerf.Controls.Add(MakeLabel(":", colonX, 26));
        _numFeatures.SetBounds(fieldX, 23, 70, 24);
        _numFeatures.Maximum = 100000;
        grpPerf.Controls.Add(_numFeatures);
        grpPerf.Controls.Add(MakeHint("(number of features completed)", fieldX + 80, 26));

        grpPerf.Controls.Add(MakeLabel("Bug Count", labelX, 54));
        grpPerf.Controls.Add(MakeLabel(":", colonX, 54));
        _numBugs.SetBounds(fieldX, 51, 70, 24);
        _numBugs.Maximum = 100000;
        grpPerf.Controls.Add(_numBugs);
        grpPerf.Controls.Add(MakeHint("(number of bugs found)", fieldX + 80, 54));
        Controls.Add(grpPerf);

        // ---------- Buttons (INSERT / UPDATE / DELETE row) ----------
        const int btnY = 300;
        const int btnW = 150;
        const int gap = 14;
        _btnInsert.Text = "INSERT";
        _btnInsert.SetBounds(margin, btnY, btnW, 32);
        _btnInsert.Click += (_, _) => OnInsert();
        Controls.Add(_btnInsert);

        _btnUpdate.Text = "UPDATE";
        _btnUpdate.SetBounds(margin + btnW + gap, btnY, btnW, 32);
        _btnUpdate.Click += (_, _) => OnUpdate();
        Controls.Add(_btnUpdate);

        _btnDelete.Text = "DELETE";
        _btnDelete.SetBounds(margin + (btnW + gap) * 2, btnY, btnW, 32);
        _btnDelete.Click += (_, _) => OnDelete();
        Controls.Add(_btnDelete);

        // CLEAR kept as a small helper under the row (not in the wireframe,
        // but handy); comment out if you want a pixel-exact match.
        _btnClear.Text = "Clear";
        _btnClear.SetBounds(margin, btnY + 36, 80, 24);
        _btnClear.Click += (_, _) => ClearInputs();
        Controls.Add(_btnClear);

        // ---------- TEAM PERFORMANCE LIST ----------
        var lblList = new Label
        {
            Text = "TEAM PERFORMANCE LIST",
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(margin, btnY + 68)
        };
        Controls.Add(lblList);

        int gridY = btnY + 90;
        _grid.SetBounds(margin, gridY, innerWidth, ClientSize.Height - gridY - 34);
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.RowHeadersVisible = false;
        _grid.BackgroundColor = Color.Silver;
        _grid.SelectionChanged += (_, _) => OnGridSelectionChanged();
        _grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        Controls.Add(_grid);

        _lblStatus.SetBounds(margin, ClientSize.Height - 28, innerWidth, 20);
        _lblStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _lblStatus.ForeColor = Color.DarkBlue;
        Controls.Add(_lblStatus);
    }

    private static Label MakeLabel(string text, int x, int y)
        => new() { Text = text, AutoSize = true, Location = new Point(x, y) };

    private static Label MakeHint(string text, int x, int y)
        => new()
        {
            Text = text,
            AutoSize = true,
            ForeColor = Color.Gray,
            Location = new Point(x, y)
        };

    // ================================================================
    //  Loading dropdowns / grid
    // ================================================================
    private void LoadProjects()
    {
        _cmbProject.Items.Clear();
        foreach (var p in _repo.GetProjects())
            _cmbProject.Items.Add(p);
        if (_cmbProject.Items.Count > 0)
            _cmbProject.SelectedIndex = 0;
    }

    private void LoadStatuses()
    {
        _cmbStatus.Items.Clear();
        _cmbStatus.Items.Add("fulltime");
        _cmbStatus.Items.Add("freelance");
        _cmbStatus.SelectedIndex = 0;
    }

    private void RefreshGrid()
    {
        // Build display rows. Score and TotalSalary are COMPUTED here
        // (polymorphic calls), not read from the database.
        var rows = _repo.GetDevelopers()
            .Select(d => new
            {
                d.Id,
                Name = d.Name,
                Project = d.Project.Name,
                Status = d.ContractStatus,
                Features = d.FeaturesCompleted,
                Bug = d.BugCount,
                Score = Math.Round(d.Score, 2),
                TotalSalary = d.TotalSalary
            })
            .ToList();

        _grid.DataSource = rows;

        if (_grid.Columns.Count > 0)
        {
            _grid.Columns["Id"]!.Visible = false;
            _grid.Columns["Name"]!.HeaderText = "Name";
            _grid.Columns["Project"]!.HeaderText = "Project";
            _grid.Columns["Status"]!.HeaderText = "Status";
            _grid.Columns["Features"]!.HeaderText = "Features";
            _grid.Columns["Bug"]!.HeaderText = "Bug";
            _grid.Columns["Score"]!.HeaderText = "SCORE";
            _grid.Columns["TotalSalary"]!.HeaderText = "TOTAL SALARY";
            _grid.Columns["TotalSalary"]!.DefaultCellStyle.Format = "N0";
            _grid.Columns["TotalSalary"]!.DefaultCellStyle.FormatProvider = Id;
        }

        _selectedDevId = null;
        _grid.ClearSelection();
        ShowStatus($"{rows.Count} developer(s) loaded.");
    }

    // ================================================================
    //  Grid selection -> fill the input boxes
    // ================================================================
    private void OnGridSelectionChanged()
    {
        if (_grid.CurrentRow?.DataBoundItem is null) return;

        dynamic row = _grid.CurrentRow.DataBoundItem;
        _selectedDevId = (int)row.Id;
        _txtName.Text = (string)row.Name;
        SelectProjectByName((string)row.Project);
        _cmbStatus.SelectedItem = (string)row.Status;
        _numFeatures.Value = (int)row.Features;
        _numBugs.Value = (int)row.Bug;
    }

    private void SelectProjectByName(string name)
    {
        for (int i = 0; i < _cmbProject.Items.Count; i++)
        {
            if (_cmbProject.Items[i] is Project p && p.Name == name)
            {
                _cmbProject.SelectedIndex = i;
                return;
            }
        }
    }

    // ================================================================
    //  Input gathering / validation
    // ================================================================
    private bool TryReadInputs(out string name, out Project project,
                               out string status, out int features, out int bugs)
    {
        name = _txtName.Text.Trim();
        project = (_cmbProject.SelectedItem as Project)!;
        status = (_cmbStatus.SelectedItem as string) ?? "fulltime";
        features = (int)_numFeatures.Value;
        bugs = (int)_numBugs.Value;

        if (string.IsNullOrWhiteSpace(name))
        {
            Warn("Developer name is required.");
            return false;
        }
        if (project is null)
        {
            Warn("Please select a project.");
            return false;
        }
        return true;
    }

    /// <summary>
    /// Build a throwaway Developer to compute the salary this row would add,
    /// then check the project budget via the DB function (excluding the row
    /// being edited). Returns true if it fits.
    /// </summary>
    private bool BudgetAllows(Project project, string status, int features, int bugs, int? excludeDevId)
    {
        Developer candidate = Developer.Create(0, "temp", project, status, features, bugs);
        decimal candidateSalary = candidate.TotalSalary;
        decimal committed = _repo.GetCommittedSalary(project.Id, excludeDevId);
        decimal total = committed + candidateSalary;

        if (total > project.Budget)
        {
            Warn($"Budget shortfall on \"{project.Name}\".\n\n" +
                 $"Budget:            Rp {project.Budget.ToString("N0", Id)}\n" +
                 $"Already committed: Rp {committed.ToString("N0", Id)}\n" +
                 $"This developer:    Rp {candidateSalary.ToString("N0", Id)}\n" +
                 $"Would total:       Rp {total.ToString("N0", Id)}\n\n" +
                 "Operation cancelled so the project does not exceed its budget.");
            return false;
        }
        return true;
    }

    // ================================================================
    //  CRUD handlers
    // ================================================================
    private void OnInsert()
    {
        if (!TryReadInputs(out var name, out var project, out var status, out var features, out var bugs))
            return;

        if (!BudgetAllows(project, status, features, bugs, excludeDevId: null))
            return;

        try
        {
            _repo.Insert(name, project.Id, status, features, bugs);
            RefreshGrid();
            ClearInputs();
            ShowStatus($"Inserted developer \"{name}\".");
        }
        catch (Exception ex) { Error(ex); }
    }

    private void OnUpdate()
    {
        if (_selectedDevId is null)
        {
            Warn("Select a developer in the list first.");
            return;
        }
        if (!TryReadInputs(out var name, out var project, out var status, out var features, out var bugs))
            return;

        if (!BudgetAllows(project, status, features, bugs, excludeDevId: _selectedDevId))
            return;

        try
        {
            _repo.Update(_selectedDevId.Value, name, project.Id, status, features, bugs);
            RefreshGrid();
            ClearInputs();
            ShowStatus($"Updated developer \"{name}\".");
        }
        catch (Exception ex) { Error(ex); }
    }

    private void OnDelete()
    {
        if (_selectedDevId is null)
        {
            Warn("Select a developer in the list first.");
            return;
        }

        var confirm = MessageBox.Show(
            $"Delete developer \"{_txtName.Text}\"?",
            "Confirm delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return;

        try
        {
            _repo.Delete(_selectedDevId.Value);
            RefreshGrid();
            ClearInputs();
            ShowStatus("Developer deleted.");
        }
        catch (Exception ex) { Error(ex); }
    }

    // ================================================================
    //  Helpers
    // ================================================================
    private void ClearInputs()
    {
        _selectedDevId = null;
        _txtName.Clear();
        if (_cmbProject.Items.Count > 0) _cmbProject.SelectedIndex = 0;
        if (_cmbStatus.Items.Count > 0) _cmbStatus.SelectedIndex = 0;
        _numFeatures.Value = 0;
        _numBugs.Value = 0;
        _grid.ClearSelection();
    }

    private void ShowStatus(string msg) => _lblStatus.Text = msg;
    private static void Warn(string msg)
        => MessageBox.Show(msg, "Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    private static void Error(Exception ex)
        => MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
