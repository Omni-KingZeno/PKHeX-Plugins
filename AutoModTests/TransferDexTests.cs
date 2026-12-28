using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using PKHeX.Core;
using PKHeX.Core.AutoMod;
using Xunit;
using static PKHeX.Core.GameVersion;

namespace AutoModTests;

public static class TransferDexTests
{
    static TransferDexTests() => TestUtil.InitializePKHeXEnvironment();

    private static readonly GameVersion[] GetGameVersionsToTest =
    [
        RD,
        C,
        E,
        Pt,
        B,
        B2,
        X,
        OR,
        SN,
        US,
        SW,
        PLA,
        BD,
        SL,
    ];

    private static GenerateResult SingleSaveTest(this GameVersion s, LivingDexConfig cfg)
    {
        var sav = BlankSaveFile.Get(s, "ALMUT");
        RecentTrainerCache.SetRecentTrainer(sav);

        var expected = sav.GetExpectedDexCount(cfg);
        expected.Should().NotBe(0);

        var pkms = sav.GenerateTransferLivingDex(cfg).ToArray();
        AssertGenderVariantInvariants(pkms, sav.Generation, cfg);
        var genned = pkms.Length;
        var val = new GenerateResult(genned == expected, expected, genned);
        return val;
    }

    private static void AssertGenderVariantInvariants(PKM[] pkms, byte generation, LivingDexConfig cfg)
    {
        var groups = pkms.GroupBy(pk => (pk.Species, pk.Form));

        foreach (var g in groups)
        {
            var isGenderVariant = cfg.IncludeGenderVariants && generation != 1 && Aesthetics.NonFormGenderVariant((Species)g.Key.Species, g.Key.Form);
            if (isGenderVariant)
            {
                g.Count().Should().BeLessThanOrEqualTo(2, $"Species {(Species)g.Key.Species} Form {g.Key.Form} should have at most 2 gender variants");
                var genders = g.Select(x => x.Gender).Distinct().ToArray();
                genders.Length.Should().Be(g.Count(), $"Species {(Species)g.Key.Species} Form {g.Key.Form} should have distinct genders");
                if (genders.Length == 2)
                    genders.Should().BeEquivalentTo([0, 1], $"Species {(Species)g.Key.Species} Form {g.Key.Form} should contain Male and Female");
            }
            else
            {
                g.Count().Should().Be(1, $"Species {(Species)g.Key.Species} Form {g.Key.Form} should not have duplicate entries");
            }
        }
    }

    public static TheoryData<GameVersion, GameVersion, bool, bool, bool, bool> GetLivingDexTestData()
    {
        var data = new TheoryData<GameVersion, GameVersion, bool, bool, bool, bool>();
        foreach (var ver in GetGameVersionsToTest)
        {
            var supportsAlpha = EntityBlank.GetBlank(new SimpleTrainerInfo(ver)) is IAlphaReadOnly && ver >= PLA;
            for (int i = Array.IndexOf(GetGameVersionsToTest, ver) + 1; i < GetGameVersionsToTest.Length; i++)
            {
                var dest = GetGameVersionsToTest[i];
                for (byte b = 0; b < 16; b++)
                {
                    var cf = new LivingDexConfig(b);
                    if (cf.SetAlpha && !supportsAlpha)
                        continue;
                    if (cf.IncludeGenderVariants && ver.Generation == 1)
                        continue;
                    data.Add(ver, dest, cf.IncludeForms, cf.IncludeGenderVariants, cf.SetShiny, cf.SetAlpha);
                }
            }
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(GetLivingDexTestData))]
    public static void VerifyDex(GameVersion game, GameVersion dest, bool includeForms, bool includeGenderVariants, bool setShiny, bool setAlpha)
        => VerifyDexConfig(game, new LivingDexConfig
        {
            IncludeForms = includeForms,
            IncludeGenderVariants = includeGenderVariants,
            SetShiny = setShiny,
            SetAlpha = setAlpha,
        }, dest);

    internal static void VerifyDexConfig(GameVersion game, LivingDexConfig cfg, GameVersion dest)
    {
        var dev = APILegality.EnableDevMode;
        APILegality.Timeout = 99999;
        Legalizer.EnableEasterEggs = false;
        APILegality.SetAllLegalRibbons = false;
        APILegality.EnableDevMode = true;
        try
        {
            cfg = cfg with { TransferVersion = dest };
            var res = game.SingleSaveTest(cfg);
            res.Success.Should().BeTrue($"GameVersion: {game}\n{cfg}\nExpected: {res.Expected}\nGenerated: {res.Generated}");
        }
        finally
        {
            APILegality.EnableDevMode = dev;
        }
    }

    private readonly record struct GenerateResult(bool Success, int Expected, int Generated);

    // Ideally should use purely PKHeX's methods or known total counts so that we're not verifying against ourselves.
    private static int GetExpectedDexCount(this SaveFile sav, LivingDexConfig cfg)
    {
        var totalCount = 0;
        var personal = sav.Personal;
        var destPersonal = GameData.GetPersonal(cfg.TransferVersion);
        var str = GameInfo.Strings;
        Parallel.For(1, sav.MaxSpeciesID + 1, id =>
        {
            var s = (ushort)id;
            if (!personal.IsSpeciesInGame(s) || !destPersonal.IsSpeciesInGame(s))
                return;

            List<(byte Form, byte Gender)> formGenderPairs = [];
            var formCount = personal[s].FormCount;
            if (formCount == 1 && cfg.IncludeForms) // Validate through form lists
                formCount = (byte)FormConverter.GetFormList(s, str.types, str.forms, GameInfo.GenderSymbolUnicode, sav.Context).Length;

            for (byte f = 0; f < formCount; f++)
            {
                var form = cfg.IncludeForms ? f : ModLogic.GetBaseForm((Species)s, f, sav);
                if (!destPersonal.IsPresentInGame(s, form) || !personal.IsPresentInGame(s, form))
                    continue;

                if (FormInfo.IsFusedForm(s, form, sav.Generation) || FormInfo.IsBattleOnlyForm(s, form, sav.Generation) || (FormInfo.IsTotemForm(s, form) && sav.Context is not EntityContext.Gen7) || FormInfo.IsLordForm(s, form, sav.Context))
                    continue;

                var isGenderVariant = cfg.IncludeGenderVariants && Aesthetics.NonFormGenderVariant((Species)s, form) && sav.Generation != 1;
                byte[] gendersToCheck = isGenderVariant ? [0, 1] : [2];

                foreach (var gender in gendersToCheck)
                {
                    var pk = TryGetEncounter(sav, s, form, gender, cfg.SetShiny, cfg.SetAlpha);
                    if (pk is null)
                        continue;

                    var pkForm = pk.Form;
                    if (pkForm != form && !(sav.Generation == 2 && s == (ushort)Species.Unown && cfg.SetShiny))
                        continue;

                    if (!destPersonal.IsPresentInGame(pk.Species, pk.Form))
                        continue;

                    var pkGender = isGenderVariant ? pk.Gender : (byte)0;
                    var pair = (pkForm, pkGender);
                    if (!formGenderPairs.Contains(pair))
                        formGenderPairs.Add(pair);
                }

                if (!cfg.IncludeForms)
                    break;
            }

            if (formGenderPairs.Count > 0)
                Interlocked.Add(ref totalCount, formGenderPairs.Count);
        });

        return totalCount;
    }

    private static PKM? TryGetEncounter(SaveFile sav, ushort species, byte form, byte gender, bool shiny, bool alpha)
    {
        if (sav.GetRandomEncounter(species, form, gender, shiny, alpha, out var pk) && pk is { Species: not 0 })
            return pk;

        if (sav.Generation != 2)
            return null;

        var tr = new SimpleTrainerInfo(YW) { Language = sav.Language, OT = sav.OT, TID16 = sav.TID16 };
        if (tr.GetRandomEncounter(species, form, gender, shiny, alpha, out var pkm) && pkm is PK1 pk1)
            return pk1.ConvertToPK2();
        return null;
    }
}
