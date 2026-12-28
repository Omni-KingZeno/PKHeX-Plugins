using System;
using System.Threading;
using System.Windows.Forms;

namespace AutoModPlugins.GUI;

public partial class ALMStatusBar : Form
{
    private int _count;
    private int _maxTasks;
    private readonly CancellationTokenSource? _cts;
    public bool closedbyuser = true;
    public int Count
    {
        get => _count;
        set
        {
            if (IsDisposed)
                return;
            _count = value;
            pb_status.Value = Math.Clamp(_count, pb_status.Minimum, pb_status.Maximum);
            L_status.Text = $"{_count}/{_maxTasks} completed";
        }
    }

    public ALMStatusBar(string title, int amountOftasks, CancellationTokenSource? cts = null)
    {
        InitializeComponent();
        this.Text = title;
        this.FormClosing += ALMStatusBar_FormClosing;
        _maxTasks = Math.Max(1, amountOftasks);
        _cts = cts;
        pb_status.Maximum = _maxTasks;
        Count = 0;
    }

    public void Complete()
    {
        closedbyuser = false;
        if (IsDisposed)
            return;
        try
        {
            if (InvokeRequired)
                Invoke(Close);
            else
                Close();
        }
        catch (ObjectDisposedException) { }
        catch (InvalidOperationException) { }
    }

    private void ALMStatusBar_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!closedbyuser || e.CloseReason != CloseReason.UserClosing)
            return;

        var prompt = WinFormsUtil.Prompt(MessageBoxButtons.YesNo, "Are you sure you want to cancel the Living Dex generation?");
        if (prompt != DialogResult.Yes)
        {
            e.Cancel = true;
            return;
        }
        (_cts ?? LivingDex.cts)?.Cancel();
    }
}