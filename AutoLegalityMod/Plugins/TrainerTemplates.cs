using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AutoModPlugins.Properties;
using PKHeX.Core;
using PKHeX.Core.AutoMod;
namespace AutoModPlugins;

public class TrainerTemplates : AutoModPlugin
{
    public override string Name => "Generate Trainer Templates";
    public override int Priority => 2;
    private static readonly string ProcessPath = Environment.ProcessPath ?? string.Empty;
    private static readonly string TrainerPath = Path.Combine(Path.GetDirectoryName(ProcessPath) ?? string.Empty, "trainers");

    protected override void AddPluginControl(ToolStripDropDownItem modmenu)
    {
        var ctrl = new ToolStripMenuItem(Name) { Image = WinFormsUtil.GetIconForTheme(Resources.settings, Application.IsDarkModeEnabled) };
        ctrl.Click += CreateTrainerTemplates;
        ctrl.Name = "Menu_TrainerTemplates";
        modmenu.DropDownItems.Add(ctrl);
    }
    private void CreateTrainerTemplates(object? sender, EventArgs e)
    {
        if (!Directory.Exists(TrainerPath))
            Directory.CreateDirectory(TrainerPath);

        var preservesettings = ParseSettings.Settings.Handler.CheckActiveHandler;
        var preserveEasterEggs = Legalizer.EnableEasterEggs;
        var preserveUseTrainerData = APILegality.UseTrainerData;
        var preservePriority = APILegality.GameVersionPriority;
        ParseSettings.Settings.Handler.CheckActiveHandler = false;
        Legalizer.EnableEasterEggs = false;
        APILegality.UseTrainerData = false;
        APILegality.GameVersionPriority = GameVersionPriorityType.NativeOnly;
        try
        {
            var versions = Enum.GetValues<GameVersion>()
                .Where(v => v.IsValidSavedVersion() && v.Context != EntityContext.None
                    && v is not (GameVersion.GO or GameVersion.BATREV or GameVersion.CP or GameVersion.WI or GameVersion.WA or GameVersion.FRX or GameVersion.LGX));

            foreach (var gv in versions)
            {
                var temp = BlankSaveFile.Get(gv, TrainerSettings.DefaultOT);
                var gen = temp.Generation;
                var tid = (ushort)Random.Shared.Next(ushort.MaxValue);
                var sid = (ushort)Random.Shared.Next(ushort.MaxValue);
                while (TrainerIDVerifier.IsOTIDSuspicious(tid, sid))
                {
                    tid = (ushort)Random.Shared.Next(ushort.MaxValue);
                    sid = (ushort)Random.Shared.Next(ushort.MaxValue);
                }

                var species = gv == GameVersion.CXD ? "Eevee" : "Magikarp";
                var text = gen <= 2
                    ? species
                    : $"{species}\n~=Version={gv}\n.Version={gv}";

                RecentTrainerCache.SetRecentTrainer(temp);
                var set = new RegenTemplate(new ShowdownSet(text), gen);
                var result = temp.GetLegalFromSet(set);
                var pk = result.Created;
                pk.TID16 = tid;
                if (gen >= 3)
                {
                    pk.SID16 = sid;
                    if (pk.IsShiny)
                        pk.SID16 ^= 8;
                }
                var boxData = new byte[pk.SIZE_STORED];
                pk.WriteDecryptedDataStored(boxData);
                File.WriteAllBytes(Path.Combine(TrainerPath, $"{gv} - {pk.FileName}"), boxData);
            }
        }
        finally
        {
            ParseSettings.Settings.Handler.CheckActiveHandler = preservesettings;
            Legalizer.EnableEasterEggs = preserveEasterEggs;
            APILegality.UseTrainerData = preserveUseTrainerData;
            APILegality.GameVersionPriority = preservePriority;
        }

        var page = new TaskDialogPage
        {
            Text = $"The randomized templates were created in {TrainerPath}, edit them to match your preferences."
        };
        var ok = new TaskDialogButton("OK");
        var gotofolder = new TaskDialogButton("Open Folder");
        page.AllowCancel = true;
        page.Buttons.Add(ok);
        page.Buttons.Add(gotofolder);
        gotofolder.Click += (_, _) =>
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = TrainerPath,
                UseShellExecute = true
            });
        };
        TaskDialog.ShowDialog(page);
    }

}