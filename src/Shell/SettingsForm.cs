using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using Birds3D.Cameos.Plane;
using Birds3D.Scenes;

namespace Birds3D.Shell;

/// <summary>
/// What opens from the "Settings..." button in Windows.
/// <para>
/// The form is in three files. SettingsForm.Designer.cs creates the controls and belongs to the designer in Visual
/// Studio. SettingsForm.resx has what it looks like: texts, sizes, places. This file has what it does, and fills in
/// what the designer cannot know: the scenes there are, and what the user chose last time.
/// </para>
/// </summary>
public sealed partial class SettingsForm : Form
{
    readonly Settings _settings;

    public SettingsForm(Settings settings)
    {
        _settings = settings;
        InitializeComponent();
        ListScenes();
        ShowSettings();
        ShowProgramInfo();
    }

    /// <param name="owner">
    /// The window of the screensaver settings in Windows, or 0. It cannot cover a dialog that it owns.
    /// </param>
    public static void Run(Settings settings, nint owner)
    {
        using var form = new SettingsForm(settings);
        if (Native.IsWindow(owner))
            form.ShowDialog(new ForeignWindow(owner));
        else
            form.ShowDialog();
    }

    /// <summary>Lets Windows Forms work with a window that another program has made.</summary>
    sealed record ForeignWindow(nint Handle) : IWin32Window;

    // The order of Scene.All is also the order of the lines, so a line and its scene share an index.
    void ListScenes()
    {
        foreach (var scene in Scene.All)
            ScenesCheckedListBox.Items.Add(scene.Name, !_settings.DisabledScenes.Contains(scene.Id));
    }

    void ShowSettings()
    {
        MinutesNumericUpDown.Minimum = (decimal)Settings.ShortestScene;
        MinutesNumericUpDown.Maximum = (decimal)Settings.LongestScene;
        MinutesNumericUpDown.Value = (decimal)_settings.MinutesPerScene;
        Select(FlockSizeComboBox, _settings.FlockSize);
        Select(VisitorsComboBox, _settings.Surprises);
        RealSizesCheckBox.Checked = _settings.RealSizes;
        AllMonitorsCheckBox.Checked = _settings.AllMonitors;
        AirplaneCheckBox.Checked = _settings.Airplane;
        foreach (string message in _settings.BannerMessages)
            MessagesListView.Items.Add(message);
        UpdateAirplanePage();
    }

    void ShowProgramInfo()
    {
        ProductLabel.Text = ProgramInfo.Name;
        CopyrightLabel.Text = ProgramInfo.Copyright;
        IconPictureBox.Image = LoadIcon();
        VersionLabel.Text = "Version " + ProgramInfo.Version;
        WebsiteLinkLabel.Text = ProgramInfo.Name + " website";
        WebsiteLinkLabel.Visible = ProgramInfo.Website != null;
    }

    /// <summary>The icon of the program itself, in the size that the screen needs.</summary>
    Bitmap? LoadIcon()
    {
        if (Environment.ProcessPath is not { } program) return null;
        using var icon = Icon.ExtractIcon(program, id: 0, IconPictureBox.Width);
        return icon?.ToBitmap();
    }

    /// <summary>The registry can be edited by hand, so the number may be one that is not in the list.</summary>
    static void Select(ComboBox box, int index) => box.SelectedIndex = Math.Clamp(index, 0, box.Items.Count - 1);

    void OkButton_Click(object? sender, EventArgs e)
    {
        if (ScenesCheckedListBox.CheckedItems.Count == 0)
        {
            StayOpen("Please keep at least one scene switched on.", MessageBoxIcon.Information);
            return;
        }

        _settings.MinutesPerScene = (float)MinutesNumericUpDown.Value;
        _settings.FlockSize = FlockSizeComboBox.SelectedIndex;
        _settings.Surprises = VisitorsComboBox.SelectedIndex;
        _settings.Airplane = AirplaneCheckBox.Checked;
        _settings.BannerMessages =
            BannerMessages.Clean(MessagesListView.Items.Cast<ListViewItem>().Select(item => item.Text));
        _settings.RealSizes = RealSizesCheckBox.Checked;
        _settings.AllMonitors = AllMonitorsCheckBox.Checked;
        _settings.DisabledScenes = [.. Scene.All.Where(IsSwitchedOff).Select(scene => scene.Id)];
        try
        {
            _settings.Save();
        }
        catch (Exception problem) when (Settings.IsRegistryProblem(problem))
        {
            StayOpen("The settings could not be saved.\n\n" + problem.Message, MessageBoxIcon.Warning);
        }
    }

    // ---- The page about the airplane ----------------------------------------------------------------------

    /// <summary>Only what makes sense at the moment can be clicked.</summary>
    void UpdateAirplanePage()
    {
        bool isOn = AirplaneCheckBox.Checked;
        bool canChange = isOn && MessagesListView.SelectedItems.Count > 0;
        MessagesLabel.Enabled = isOn;
        MessagesListView.Enabled = isOn;
        AddMessageButton.Enabled = isOn;
        EditMessageButton.Enabled = canChange;
        RemoveMessageButton.Enabled = canChange;
    }

    ListViewItem? SelectedMessage => MessagesListView.SelectedItems.Cast<ListViewItem>().FirstOrDefault();

    void AirplaneCheckBox_CheckedChanged(object? sender, EventArgs e) => UpdateAirplanePage();

    void MessagesListView_SelectedIndexChanged(object? sender, EventArgs e) => UpdateAirplanePage();

    /// <summary>A new message is an empty line in which one can type at once.</summary>
    void AddMessageButton_Click(object? sender, EventArgs e)
    {
        var item = MessagesListView.Items.Add("");
        item.Selected = true;
        item.EnsureVisible();
        MessagesListView.Focus();
        item.BeginEdit();
    }

    void EditMessageButton_Click(object? sender, EventArgs e)
    {
        MessagesListView.Focus();
        SelectedMessage?.BeginEdit();
    }

    void RemoveMessageButton_Click(object? sender, EventArgs e)
    {
        if (SelectedMessage is not { } item) return;
        int index = item.Index;
        item.Remove();
        // Select the one that moved up, so that several can be removed in a row.
        if (index < MessagesListView.Items.Count) MessagesListView.Items[index].Selected = true;
        UpdateAirplanePage();
    }

    void MessagesListView_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F2) EditMessageButton_Click(sender, e);
        else if (e.KeyCode == Keys.Delete) RemoveMessageButton_Click(sender, e);
        else return;
        e.Handled = true;
    }

    void MessagesListView_AfterLabelEdit(object? sender, LabelEditEventArgs e)
    {
        var item = MessagesListView.Items[e.Item];
        string typed = e.Label ?? "";       // null if nothing was changed
        // We write the tidied text ourselves, so the list must not write what was typed.
        e.CancelEdit = true;
        if (BannerMessages.Clean([typed]) is [var message]) item.Text = message;
        // The list is still busy with this line. What changes the list or opens a window has to wait.
        BeginInvoke(() =>
        {
            if (item.Text.Length == 0) item.Remove();
            else if (BannerMessages.IsTooLong(typed)) ExplainLength(item.Text);
            UpdateAirplanePage();
        });
    }

    void ExplainLength(string message) =>
        MessageBox.Show(this, $"A message can have at most {BannerMessages.Longest} characters, so the end is missing:"
            + $"\n\n{message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);

    // ---- The link to the website --------------------------------------------------------------------------

    void WebsiteLinkLabel_LinkClicked(object? sender, LinkLabelLinkClickedEventArgs e)
    {
        if (ProgramInfo.Website is not { } website) return;
        try
        {
            // Windows knows which browser the user likes.
            using var browser = Process.Start(new ProcessStartInfo(website) { UseShellExecute = true });
        }
        catch (Win32Exception problem)
        {
            MessageBox.Show(this, website + "\n\n" + problem.Message, Text, MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }

    bool IsSwitchedOff(Scene scene, int index) => !ScenesCheckedListBox.GetItemChecked(index);

    /// <summary>Explains the problem; DialogResult.None stops Windows Forms from closing the dialog.</summary>
    void StayOpen(string message, MessageBoxIcon icon)
    {
        MessageBox.Show(this, message, Text, MessageBoxButtons.OK, icon);
        DialogResult = DialogResult.None;
    }
}
