using System.Linq;
using FluentAssertions;
using PKHeX.Core;
using PKHeX.Core.AutoMod;
using Xunit;
using static PKHeX.Core.GameVersion;

namespace AutoModTests;

public static class GenderVariantTests
{
    static GenderVariantTests() => TestUtil.InitializePKHeXEnvironment();

    [Fact]
    public static void LivingDexConfigBitFlags()
    {
        for (byte i = 0; i < 16; i++)
        {
            var cfg = new LivingDexConfig(i);
            cfg.IncludeForms.Should().Be((i & 1) != 0);
            cfg.SetShiny.Should().Be((i & 2) != 0);
            cfg.SetAlpha.Should().Be((i & 4) != 0);
            cfg.IncludeGenderVariants.Should().Be((i & 8) != 0);
            cfg.ToString().Should().Contain($"IncludeGenderVariants: {cfg.IncludeGenderVariants}");
        }
    }

    [Fact]
    public static void NonFormGenderVariantsListAndFormRules()
    {
        var variants = Aesthetics.NonFormGenderVariants;
        variants.Count.Should().Be(98);
        ReferenceEquals(variants, Aesthetics.NonFormGenderVariants).Should().BeTrue();

        Species[] expectedIncluded =
        [
            Species.Venusaur,
            Species.Pikachu,
            Species.Eevee,
            Species.Murkrow,
            Species.Wobbuffet,
            Species.Sneasel,
            Species.Hippopotas,
            Species.Croagunk,
            Species.Unfezant,
            Species.Pyroar,
        ];
        foreach (var species in expectedIncluded)
            Aesthetics.NonFormGenderVariant(species).Should().BeTrue($"{species} has a non-form gender variant");

        Species[] expectedExcluded =
        [
            Species.Meowstic,
            Species.Indeedee,
            Species.Basculegion,
            Species.Oinkologne,
            Species.Bulbasaur,
            Species.Charizard,
            Species.Ditto,
        ];
        foreach (var species in expectedExcluded)
            Aesthetics.NonFormGenderVariant(species).Should().BeFalse($"{species} should not be a non-form gender variant");

        Species[] baseFormOnly =
        [
            Species.Rattata,
            Species.Raticate,
            Species.Raichu,
            Species.Wooper,
            Species.Pikachu,
            Species.Eevee,
        ];
        foreach (var species in baseFormOnly)
        {
            Aesthetics.NonFormGenderVariant(species, 0).Should().BeTrue($"{species} form 0 has a gender variant");
            Aesthetics.NonFormGenderVariant(species, 1).Should().BeFalse($"{species} form 1 should not be a gender variant");
        }

        for (byte f = 1; f <= 15; f++)
            Aesthetics.NonFormGenderVariant(Species.Pikachu, f).Should().BeFalse($"Pikachu form {f} should not be a gender variant");

        Aesthetics.NonFormGenderVariant(Species.Sneasel, 0).Should().BeTrue("Johtonian Sneasel has a gender variant");
        Aesthetics.NonFormGenderVariant(Species.Sneasel, 1).Should().BeTrue("Hisuian Sneasel has a gender variant");
        Aesthetics.NonFormGenderVariant(Species.Sneasel, 2).Should().BeFalse("Sneasel form 2 does not exist");
    }

    [Theory]
    [InlineData(SL, Species.Chansey, 0, 2, 1)]
    [InlineData(SL, Species.Magnemite, 0, 2, 2)]
    [InlineData(SL, Species.Venusaur, 0, 0, 0)]
    [InlineData(SL, Species.Venusaur, 0, 1, 1)]
    [InlineData(SL, Species.Murkrow, 0, 0, 0)]
    [InlineData(SL, Species.Murkrow, 0, 1, 1)]
    [InlineData(SL, Species.Croagunk, 0, 0, 0)]
    [InlineData(SL, Species.Croagunk, 0, 1, 1)]
    [InlineData(SL, Species.Pikachu, 0, 0, 0)]
    [InlineData(SL, Species.Pikachu, 0, 1, 1)]
    [InlineData(SW, Species.Wobbuffet, 0, 0, 0)]
    [InlineData(SW, Species.Wobbuffet, 0, 1, 1)]
    [InlineData(OR, Species.Pikachu, 1, 2, 1)]
    [InlineData(SW, Species.Pikachu, 1, 2, 0)]
    [InlineData(C, Species.Murkrow, 0, 0, 0)]
    [InlineData(C, Species.Murkrow, 0, 1, 1)]
    [InlineData(C, Species.Wobbuffet, 0, 0, 0)]
    [InlineData(C, Species.Wobbuffet, 0, 1, 1)]
    [InlineData(C, Species.Venusaur, 0, 0, 0)]
    [InlineData(C, Species.Venusaur, 0, 1, 1)]
    [InlineData(E, Species.Golbat, 0, 0, 0)]
    [InlineData(E, Species.Golbat, 0, 1, 1)]
    [InlineData(E, Species.Scizor, 0, 0, 0)]
    [InlineData(E, Species.Scizor, 0, 1, 1)]
    [InlineData(E, Species.Murkrow, 0, 0, 0)]
    [InlineData(E, Species.Murkrow, 0, 1, 1)]
    public static void GetRandomEncounterGenderBehavior(GameVersion game, Species species, byte form, byte requestedGender, byte expectedGender)
    {
        var dev = APILegality.EnableDevMode;
        var easterEggs = Legalizer.EnableEasterEggs;
        var ribbons = APILegality.SetAllLegalRibbons;
        APILegality.EnableDevMode = true;
        Legalizer.EnableEasterEggs = false;
        APILegality.SetAllLegalRibbons = false;

        try
        {
            var trainer = new SimpleTrainerInfo(game) { OT = "ALMUT" };
            RecentTrainerCache.SetRecentTrainer(trainer);

            var valid = trainer.GetRandomEncounter((ushort)species, form, requestedGender, false, false, out var pk);
            valid.Should().BeTrue();
            pk.Should().NotBeNull();
            pk!.Form.Should().Be(form);
            pk.Gender.Should().Be(expectedGender);
        }
        finally
        {
            APILegality.EnableDevMode = dev;
            Legalizer.EnableEasterEggs = easterEggs;
            APILegality.SetAllLegalRibbons = ribbons;
        }
    }

    [Fact]
    public static void LivingDexGenderVariantsEndToEnd()
    {
        var dev = APILegality.EnableDevMode;
        var easterEggs = Legalizer.EnableEasterEggs;
        var ribbons = APILegality.SetAllLegalRibbons;
        APILegality.EnableDevMode = true;
        Legalizer.EnableEasterEggs = false;
        APILegality.SetAllLegalRibbons = false;

        try
        {
            // Gen 1 has no genders: IncludeGenderVariants should not add duplicates.
            var rdTrainer = new SimpleTrainerInfo(RD) { OT = "ALMUT" };
            var rdPersonal = GameData.GetPersonal(RD);
            RecentTrainerCache.SetRecentTrainer(rdTrainer);
            var rdBase = rdTrainer.GenerateLivingDex(rdPersonal, new LivingDexConfig { IncludeForms = false, IncludeGenderVariants = false }, token: TestContext.Current.CancellationToken).ToArray();
            var rdVar = rdTrainer.GenerateLivingDex(rdPersonal, new LivingDexConfig { IncludeForms = false, IncludeGenderVariants = true }, token: TestContext.Current.CancellationToken).ToArray();
            rdVar.Length.Should().Be(rdBase.Length);
            rdVar.Select(x => x.Species).Distinct().Count().Should().Be(rdVar.Length);

            // PLA: IncludeForms = false with vs without IncludeGenderVariants
            var plaTrainer = new SimpleTrainerInfo(PLA) { OT = "ALMUT" };
            var plaPersonal = GameData.GetPersonal(PLA);
            RecentTrainerCache.SetRecentTrainer(plaTrainer);
            var plaBaseCfg = new LivingDexConfig { IncludeForms = false, IncludeGenderVariants = false };
            var plaVarCfg = new LivingDexConfig { IncludeForms = false, IncludeGenderVariants = true };
            var plaBase = plaTrainer.GenerateLivingDex(plaPersonal, plaBaseCfg, token: TestContext.Current.CancellationToken).ToArray();
            var plaVar = plaTrainer.GenerateLivingDex(plaPersonal, plaVarCfg, token: TestContext.Current.CancellationToken).ToArray();
            plaVar.Length.Should().BeGreaterThan(plaBase.Length);

            foreach (var (species, form) in new[]
                     {
                         (Species.Pikachu, (byte)0),
                         (Species.Murkrow, (byte)0),
                         (Species.Croagunk, (byte)0),
                         (Species.Sneasel, (byte)1),
                         (Species.Hippopotas, (byte)0),
                     })
            {
                plaVar.Where(x => x.Species == (ushort)species && x.Form == form)
                    .Select(x => x.Gender)
                    .Should().BeEquivalentTo([0, 1], $"{species} form {form} should have Male and Female entries");
            }

            plaVar.Count(x => x.Species == (ushort)Species.Rowlet).Should().Be(1);
            plaVar.Count(x => x.Species == (ushort)Species.Basculegion).Should().Be(1);

            // PLA: IncludeForms = true, IncludeGenderVariants = true -> both Johtonian (0) and Hisuian (1) Sneasel have M & F
            var plaFormsVarCfg = new LivingDexConfig { IncludeForms = true, IncludeGenderVariants = true };
            var plaFormsVar = plaTrainer.GenerateLivingDex(plaPersonal, plaFormsVarCfg, token: TestContext.Current.CancellationToken).ToArray();
            for (byte f = 0; f <= 1; f++)
            {
                plaFormsVar.Where(x => x.Species == (ushort)Species.Sneasel && x.Form == f)
                    .Select(x => x.Gender)
                    .Should().BeEquivalentTo([0, 1], $"Sneasel form {f} should have Male and Female entries");
            }

            // TransferLivingDex: RD -> C (Gen 1 source) should not duplicate
            var rdSav = BlankSaveFile.Get(RD, "ALMUT");
            RecentTrainerCache.SetRecentTrainer(rdSav);
            var rdToCBase = rdSav.GenerateTransferLivingDex(new LivingDexConfig { TransferVersion = C, IncludeForms = false, IncludeGenderVariants = false }, token: TestContext.Current.CancellationToken).ToArray();
            var rdToCVar = rdSav.GenerateTransferLivingDex(new LivingDexConfig { TransferVersion = C, IncludeForms = false, IncludeGenderVariants = true }, token: TestContext.Current.CancellationToken).ToArray();
            rdToCVar.Length.Should().Be(rdToCBase.Length);

            // TransferLivingDex: PLA -> SL
            var plaSav = BlankSaveFile.Get(PLA, "ALMUT");
            RecentTrainerCache.SetRecentTrainer(plaSav);
            var plaToSlBase = plaSav.GenerateTransferLivingDex(new LivingDexConfig { TransferVersion = SL, IncludeForms = true, IncludeGenderVariants = false }, token: TestContext.Current.CancellationToken).ToArray();
            var plaToSlVar = plaSav.GenerateTransferLivingDex(new LivingDexConfig { TransferVersion = SL, IncludeForms = true, IncludeGenderVariants = true }, token: TestContext.Current.CancellationToken).ToArray();
            plaToSlVar.Length.Should().BeGreaterThan(plaToSlBase.Length);

            foreach (var (species, form) in new[]
                     {
                         (Species.Pikachu, (byte)0),
                         (Species.Murkrow, (byte)0),
                         (Species.Croagunk, (byte)0),
                         (Species.Sneasel, (byte)0),
                         (Species.Sneasel, (byte)1),
                         (Species.Hippopotas, (byte)0),
                     })
            {
                plaToSlVar.Where(x => x.Species == (ushort)species && x.Form == form)
                    .Select(x => x.Gender)
                    .Should().BeEquivalentTo([0, 1], $"{species} form {form} should transfer with Male and Female entries");
            }

            plaToSlVar.Count(x => x.Species == (ushort)Species.Rowlet && x.Form == 0).Should().Be(1);
            plaToSlVar.Count(x => x.Species == (ushort)Species.Basculegion && x.Form == 0).Should().Be(1);
            plaToSlVar.Count(x => x.Species == (ushort)Species.Basculegion && x.Form == 1).Should().Be(1);
        }
        finally
        {
            APILegality.EnableDevMode = dev;
            Legalizer.EnableEasterEggs = easterEggs;
            APILegality.SetAllLegalRibbons = ribbons;
        }
    }

    [Fact]
    public static void LivingEggDexGenderVariants()
    {
        var dev = APILegality.EnableDevMode;
        var easterEggs = Legalizer.EnableEasterEggs;
        var ribbons = APILegality.SetAllLegalRibbons;
        APILegality.EnableDevMode = true;
        Legalizer.EnableEasterEggs = false;
        APILegality.SetAllLegalRibbons = false;

        try
        {
            var trainer = new SimpleTrainerInfo(C) { OT = "ALMUT" };
            var personal = GameData.GetPersonal(C);
            RecentTrainerCache.SetRecentTrainer(trainer);

            var baseEggs = trainer.GenerateLivingEggDex(personal, new LivingDexConfig { IncludeForms = false, IncludeGenderVariants = false }, token: TestContext.Current.CancellationToken).ToArray();
            var varEggs = trainer.GenerateLivingEggDex(personal, new LivingDexConfig { IncludeForms = false, IncludeGenderVariants = true }, token: TestContext.Current.CancellationToken).ToArray();

            varEggs.Length.Should().BeGreaterThan(baseEggs.Length);
            varEggs.Where(x => x.Species == (ushort)Species.Murkrow)
                .Select(x => x.Gender)
                .Should().Contain([0, 1]);
            varEggs.Where(x => x.Species == (ushort)Species.Wobbuffet)
                .Select(x => x.Gender)
                .Should().Contain([0, 1]);
        }
        finally
        {
            APILegality.EnableDevMode = dev;
            Legalizer.EnableEasterEggs = easterEggs;
            APILegality.SetAllLegalRibbons = ribbons;
        }
    }

    [Theory]
    [InlineData(RD, 0)]
    [InlineData(RD, 8)]
    [InlineData(C, 0)]
    [InlineData(C, 2)]
    [InlineData(C, 8)]
    [InlineData(C, 10)]
    [InlineData(E, 8)]
    [InlineData(E, 10)]
    [InlineData(Pt, 10)]
    [InlineData(PLA, 0)]
    [InlineData(PLA, 1)]
    [InlineData(PLA, 8)]
    [InlineData(PLA, 9)]
    public static void VerifyLivingDexMatchesExpected(GameVersion game, byte cfgBits)
    {
        LivingDexTests.VerifyDexConfig(game, new LivingDexConfig(cfgBits));
    }

    [Theory]
    [InlineData(RD, 0, C)]
    [InlineData(RD, 8, C)]
    [InlineData(PLA, 0, SL)]
    [InlineData(PLA, 1, SL)]
    [InlineData(PLA, 8, SL)]
    [InlineData(PLA, 9, SL)]
    public static void VerifyTransferDexMatchesExpected(GameVersion game, byte cfgBits, GameVersion dest)
    {
        TransferDexTests.VerifyDexConfig(game, new LivingDexConfig(cfgBits), dest);
    }
}

