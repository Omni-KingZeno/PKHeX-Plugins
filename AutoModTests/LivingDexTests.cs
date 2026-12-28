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

public static class LivingDexTests
{
    static LivingDexTests() => TestUtil.InitializePKHeXEnvironment();

    private static readonly GameVersion[] GetGameVersionsToTest =
    [
        SL,
        BD,
        PLA,
        SW,
        US,
        SN,
        OR,
        X,
        B2,
        B,
        Pt,
        E,
        C,
        RD,
    ];

    private static GenerateResult SingleSaveTest(this GameVersion s, LivingDexConfig cfg)
    {
        var trainer = new SimpleTrainerInfo(s) { OT = "ALMUT" };
        var personal = GameData.GetPersonal(s);
        RecentTrainerCache.SetRecentTrainer(trainer);

        var expected = trainer.GetExpectedDexCount(personal, cfg);
        expected.Should().NotBe(0);

        var pkms = trainer.GenerateLivingDex(personal, cfg).ToArray();
        AssertGenderVariantInvariants(pkms, trainer.Generation, cfg);
        var genned = pkms.Length;
        return new GenerateResult(genned == expected, expected, genned);
    }

    private static void AssertGenderVariantInvariants(PKM[] pkms, byte generation, LivingDexConfig cfg)
    {
        var groups = pkms
            .Where(pk => pk.Species != (ushort)Species.Alcremie)
            .GroupBy(pk => (pk.Species, pk.Form));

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

    public static TheoryData<GameVersion, bool, bool, bool, bool> GetLivingDexTestData()
    {
        var data = new TheoryData<GameVersion, bool, bool, bool, bool>();
        foreach (var ver in GetGameVersionsToTest)
        {
            var supportsAlpha = EntityBlank.GetBlank(new SimpleTrainerInfo(ver)) is IAlphaReadOnly && ver >= PLA;
            for (byte i = 0; i < 16; i++)
            {
                var cf = new LivingDexConfig(i);
                if (cf.SetAlpha && !supportsAlpha)
                    continue;
                if (cf.IncludeGenderVariants && ver.Generation == 1)
                    continue;
                data.Add(ver, cf.IncludeForms, cf.IncludeGenderVariants, cf.SetShiny, cf.SetAlpha);
            }
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(GetLivingDexTestData))]
    public static void VerifyDex(GameVersion game, bool includeForms, bool includeGenderVariants, bool setShiny, bool setAlpha)
        => VerifyDexConfig(game, new LivingDexConfig
        {
            IncludeForms = includeForms,
            IncludeGenderVariants = includeGenderVariants,
            SetShiny = setShiny,
            SetAlpha = setAlpha,
        });

    internal static void VerifyDexConfig(GameVersion game, LivingDexConfig cfg)
    {
        var dev = APILegality.EnableDevMode;
        APILegality.Timeout = 99999;
        Legalizer.EnableEasterEggs = false;
        APILegality.SetAllLegalRibbons = false;
        APILegality.EnableDevMode = true;

        try
        {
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
    private static int GetExpectedDexCount(this SimpleTrainerInfo sav, IPersonalTable personal, LivingDexConfig cfg)
    {
        var totalCount = 0;
        var context = sav.Context;
        var generation = sav.Generation;
        var str = GameInfo.Strings;
        Parallel.For(1, personal.MaxSpeciesID + 1, id =>
        {
            var s = (ushort)id;
            if (!personal.IsSpeciesInGame(s))
                return;

            List<(byte Form, byte Gender, uint FormArg)> formGenderPairs = [];
            var formCount = personal[s].FormCount;
            if (formCount == 1 && cfg.IncludeForms) // Validate through form lists
                formCount = (byte)FormConverter.GetFormList(s, str.types, str.forms, GameInfo.GenderSymbolUnicode, context).Length;
            if (s == (ushort)Species.Alcremie)
                formCount = (byte)(formCount * 6);
            uint formarg = 0;
            byte acform = 0;
            for (byte f = 0; f < formCount; f++)
            {
                byte form = cfg.IncludeForms ? f : ModLogic.GetBaseForm((Species)s, f, sav);
                if (s == (ushort)Species.Alcremie)
                {
                    form = acform;
                    if (f % 6 == 0)
                    {
                        acform++;
                        formarg = 0;
                    }
                    else
                    {
                        formarg++;
                    }
                }
                if (!personal.IsPresentInGame(s, form) || FormInfo.IsFusedForm(s, form, generation) || FormInfo.IsBattleOnlyForm(s, form, generation) || (FormInfo.IsTotemForm(s, form) && context is not EntityContext.Gen7) || FormInfo.IsLordForm(s, form, context))
                    continue;

                var isGenderVariant = cfg.IncludeGenderVariants && Aesthetics.NonFormGenderVariant((Species)s, form) && generation != 1;
                byte[] gendersToCheck = isGenderVariant ? [0, 1] : [2];

                foreach (var gender in gendersToCheck)
                {
                    var pk = TryGetEncounter(sav, s, form, gender, cfg.SetShiny, cfg.SetAlpha);
                    if (pk is null)
                        continue;

                    var pkForm = pk.Form;
                    if (pkForm == form || (generation == 2 && s == (ushort)Species.Unown && cfg.SetShiny))
                    {
                        var pkGender = isGenderVariant ? pk.Gender : (byte)0;
                        var pkFormArg = s == (ushort)Species.Alcremie ? formarg : 0u;
                        var pair = (pkForm, pkGender, pkFormArg);
                        if (!formGenderPairs.Contains(pair))
                            formGenderPairs.Add(pair);
                    }
                }

                if (!cfg.IncludeForms)
                    break;
            }

            if (formGenderPairs.Count > 0)
                Interlocked.Add(ref totalCount, formGenderPairs.Count);
        });

        return totalCount;
    }

    private static PKM? TryGetEncounter(SimpleTrainerInfo sav, ushort species, byte form, byte gender, bool shiny, bool alpha)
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
