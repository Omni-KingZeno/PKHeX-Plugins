using System;
using System.IO;
using System.Windows.Forms;
using AutoModPlugins.Properties;
using PKHeX.Core;
using PKHeX.Core.AutoMod;
using System.Collections.Generic;
using Microsoft.VisualBasic.Devices;
using System.Threading.Tasks;
using System.Threading;
using AutoModPlugins.GUI;
using System.Threading;

namespace AutoModPlugins;

public class LivingDex : AutoModPlugin
{
    public override string Name => "Generate Living Dex";
    public override int Priority => 1;

    public static CancellationTokenSource? cts;

    protected override void AddPluginControl(ToolStripDropDownItem modmenu)
    {
        var ctrl = new ToolStripMenuItem(Name)
        {
            Image = WinFormsUtil.GetIconForTheme(Resources.livingdex, Application.IsDarkModeEnabled),
            ShortcutKeys = Keys.Alt | Keys.E,
        };
        ctrl.Click += GenLivingDex;
        ctrl.Name = "Menu_LivingDex";
        modmenu.DropDownItems.Add(ctrl);
    }

    private async void GenLivingDex(object? sender, EventArgs e)
    {
        var prompt = WinFormsUtil.Prompt(MessageBoxButtons.YesNo, $"Generate a Living Dex?");
        if (prompt != DialogResult.Yes)
            return;
        var sav = SaveFileEditor.SAV;
        var t = new ALMStatusBar("Living Dex", sav.MaxSpeciesID);
        t.Show();

        cts = new CancellationTokenSource();

        // Wait for the ALM status bar handle to be created
        await Task.Run(() =>
        {
            while (!t.IsHandleCreated)
                Thread.Sleep(10);
        });

        // After showing the status bar, then start the polling loop
        var pollingTask = Task.Run(() => PollingLoop(t));

        IEnumerable<PKM> dex;
        try
        {
            dex = await Task.Run(() => sav.GenerateLivingDex(sav.Personal), cts.Token);
        }
        catch (OperationCanceledException)
        {
            dex = null!;
        }

        List<PKM> extra = [];

        // Now we can safely close the status bar
        if (t.InvokeRequired)
        {
            t.Invoke(new Action(() => t.Close()));
        }
        else
        {
            t.Close();
        }
        // waiting for the task to finish
        await pollingTask;

        if (cts.IsCancellationRequested || dex is null)
            return;

        cts.Cancel();
        prompt = WinFormsUtil.Prompt(MessageBoxButtons.YesNo, "Overwrite any existing Pokémon in your boxes?");
        int generated = IngestToBoxes(sav, dex, extra, prompt == DialogResult.Yes);
        System.Diagnostics.Debug.WriteLine($"Generated Living Dex with {generated} entries.");
        SaveFileEditor.ReloadSlots();
        if (extra.Count == 0)
            return;

        prompt = WinFormsUtil.Prompt(MessageBoxButtons.YesNo, "This Living Dex does not fit in all boxes. Save the extra to a folder?");
        if (prompt != DialogResult.Yes)
            return;

        using var ofd = new FolderBrowserDialog();
        if (ofd.ShowDialog() != DialogResult.OK)
            return;
        Span<byte> PokeData = stackalloc byte[sav.SIZE_PARTY];
        foreach (var f in extra)
        {
            f.WriteDecryptedDataParty(PokeData);
            File.WriteAllBytes($"{ofd.SelectedPath}/{f.FileName}", PokeData);
        }
    }

    private static void PollingLoop(ALMStatusBar t)
    {
        int lastCount = -1;
        while (!t.IsDisposed && t.IsHandleCreated)
        {
            if (ModLogic.TrackingCount != lastCount)
            {
                lastCount = ModLogic.TrackingCount;
                if (t.InvokeRequired)
                {
                    try
                    {
                        t.Invoke(new Action(() => t.Count = lastCount));
                    }
                    catch (ObjectDisposedException)
                    {
                        break;
                    }
                }
                else
                {
                    t.Count = lastCount;
                }
            }
            Thread.Sleep(50);
        }
    }

    private static int IngestToBoxes(SaveFile sav, IEnumerable<PKM> list, IList<PKM> extra, bool overwrite, int slot = 0)
    {
        int generated = 0;
        foreach (var pk in list)
        {
            generated++;
            if (TryAdd(sav, extra, pk, overwrite, ref slot))
                continue;
            do
            {
                slot++;
            }
            while (!TryAdd(sav, extra, pk, overwrite, ref slot));
        }
        return generated;
    }

    private static bool TryAdd(SaveFile sav, IList<PKM> extra, PKM pk, bool overwrite, ref int slot)
    {
        if (slot >= sav.SlotCount)
        {
            extra.Add(pk);
            return true;
        }
        if (!overwrite && sav.NextOpenBoxSlot(slot - 1) != slot)
            return false;
        if (!sav.IsBoxSlotOverwriteProtected(slot))
        {
            sav.SetBoxSlotAtIndex(pk, slot++);
            return true;
        }
        return false;
    }
}