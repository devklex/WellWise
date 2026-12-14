using System;
using System.Collections.Generic;
using System.IO;
using WellWise;

var tests = new (string Name, Action Body)[]
{
    ("missing item context returns unknown", MissingItemContextReturnsUnknown),
    ("body armour flat evasion does not match percent evasion", BodyArmourFlatEvasion),
    ("body armour percent evasion resolves percent tier", BodyArmourPercentEvasion),
    ("body armour hybrid evasion and life resolves hybrid rule", BodyArmourHybridEvasionLife),
    ("belt charm mana-as-armour desecrated mod resolves", BeltManaAsArmour),
    ("jewel skill effect duration resolves", JewelSkillEffectDuration),
    ("jewel cold penetration resolves", JewelColdPenetration),
    ("staff block chance uses current self-extracted range", StaffBlockChanceUsesCurrentRange),
    ("staff block chance legacy range remains recognized", StaffBlockChanceLegacyRange),
    ("staff Puppet Master stacks resolves", StaffPuppetMasterStacksResolves),
    ("staff Puppet Master stacks stays class-specific", StaffPuppetMasterStacksStaysClassSpecific),
    ("staff Puppet Master mod key resolves", StaffPuppetMasterModKeyResolves),
    ("staff Puppet Master mod key stays class-specific", StaffPuppetMasterModKeyStaysClassSpecific),
    ("staff Kulemak Unholy Might resolves", StaffKulemakUnholyMightResolves),
    ("staff Kulemak spell physical and pin buildup resolves", StaffKulemakSpellPhysicalPinResolves),
    ("staff Kulemak spirit and reservation efficiency resolves", StaffKulemakSpiritAndEfficiencyResolves),
    ("staff Kulemak chaos damage and curse resolves", StaffKulemakCurseChaosResolves),
    ("staff Kulemak rules stay class-specific", StaffKulemakRulesStayClassSpecific),
    ("typed mod key requires item context", TypedModKeyRequiresItemContext),
    ("unknown typed mod key stays unknown", UnknownTypedModKeyStaysUnknown),
    ("otherworldly ring mana before life resolves", OtherworldlyRingDamageTakenFromManaBeforeLife),
    ("otherworldly amulet scaled critical chance uses display range", OtherworldlyAmuletFireSpellCriticalChance),
    ("otherworldly belt no-number stat resolves without fake range", OtherworldlyBeltMeleeSplash),
    ("otherworldly accessory rules stay class-specific", OtherworldlyAccessoryRulesStayClassSpecific),
    ("body armour life uses current ranges", BodyArmourLifeUsesCurrentRanges),
    ("tower shield resolves a shield desecrated mod", TowerShieldManaOnBlockResolves),
    ("crest shield and targe resolve a shield desecrated mod", CrestShieldAndTargeManaOnBlockResolve),
    ("removed Shield class stays unknown", RemovedShieldClassStaysUnknown),
    ("wand more spell damage resolves", WandMoreSpellDamageResolves),
    ("bow increased critical hit chance resolves", BowIncreasedCriticalHitChanceResolves),
    ("sword Buried Blade mod key resolves", SwordBuriedBladeModKeyResolves),
    ("sword Buried Blade mod key stays class-specific", SwordBuriedBladeModKeyStaysClassSpecific),
    ("trap limit mod key resolves", TrapLimitModKeyResolves),
    ("mace aftershock chance uses current range", MaceAftershockChanceUsesCurrentRange),
    ("one-hand and two-hand mace variants resolve by text to their own rule", MaceVariantsResolveByTextToTheirOwnRule),
    ("one-hand and two-hand mace mod keys stay on their own class", MaceVariantModKeysStayOnTheirOwnClass),
    ("boots top tier is the boots tier, not body armour's", BootsTopTierIsNotBodyArmours),
    ("staff damage as extra chaos resolves to its own rule", StaffDamageAsExtraChaosResolves),
    ("belt flask and charm desecrated mods resolve", BeltFlaskAndCharmDesecratedModsResolve),
    ("a retired desecrated mod gives way to its successor", RetiredDesecratedModGivesWayToItsSuccessor),
    ("Heart mods without a spawn weight stay unknown", HeartModsWithoutSpawnWeightStayUnknown),
    ("a jewel mod is not a dagger rule", JewelModIsNotADaggerRule),
    ("the jewel rule for that mod keeps its current range", JewelDaggerRuleKeepsCurrentRange),
    ("Offering Duration is a jewel mod, not a ring mod", OfferingDurationIsNotARingMod),
    ("crest shield recharge rate has its rollable tiers only", CrestShieldRechargeRateHasRollableTiersOnly),
    ("a ladder merged from two mod families is gone", MergedShieldRechargeDelayLadderIsGone),
    ("tower shields do not get energy shield mods", TowerShieldsDoNotGetEnergyShieldMods),
    ("a retired jewel record stays unknown", RetiredJewelRecordStaysUnknown),
    ("a transformed glove mod keeps its own rule", TransformedGloveModKeepsItsOwnRule)
};

int failures = 0;
foreach (var test in tests)
{
    try
    {
        test.Body();
        Console.WriteLine($"PASS {test.Name}");
    }
    catch (Exception ex)
    {
        failures++;
        Console.WriteLine($"FAIL {test.Name}");
        Console.WriteLine("  " + ex.Message);
    }
}

if (failures > 0)
    throw new InvalidOperationException($"{failures} WellWise regression test(s) failed.");

Console.WriteLine($"{tests.Length} WellWise regression tests passed.");

static WellOfSoulsTierResolver CreateResolver()
{
    string root = FindWellWiseRoot();
    var resolver = new WellOfSoulsTierResolver();
    resolver.Load(root);
    AssertContains(resolver.LoadStatus, "loaded", "resolver data should load");
    return resolver;
}

static string FindWellWiseRoot()
{
    var directory = new DirectoryInfo(AppContext.BaseDirectory);
    while (directory != null)
    {
        string dataPath = Path.Combine(directory.FullName, "data", "well_of_souls_tiers.json");
        if (File.Exists(dataPath))
            return directory.FullName;

        directory = directory.Parent;
    }

    throw new DirectoryNotFoundException("Could not find data/well_of_souls_tiers.json from test output path.");
}

static ItemSnapshot Item(string className, int itemLevel = 80, string baseName = "Test Item")
    => new()
    {
        Source = "test",
        BaseName = baseName,
        ClassName = className,
        ItemLevel = itemLevel
    };

static void MissingItemContextReturnsUnknown()
{
    var result = CreateResolver().Resolve(null, "+46 to Evasion Rating");
    AssertFalse(result.Known, "missing item context should not guess between item classes");
    AssertContains(result.Detail, "missing Well item class context", "unknown reason");
}

static void BodyArmourFlatEvasion()
{
    var result = CreateResolver().Resolve(Item("Body Armour", 80), "+46 to Evasion Rating");
    AssertKnown(result);
    AssertEqual(10, result.CurrentTier?.Tier, "flat evasion tier");
    AssertEqualIgnoreCase("prefix", result.AffixType, "flat evasion affix type");
    AssertContains(result.Label, "to Evasion Rating", "flat evasion label");
    AssertFalse(result.Label.Contains("increased Evasion Rating", StringComparison.OrdinalIgnoreCase), "flat evasion should not resolve to percent evasion");
}

static void BodyArmourPercentEvasion()
{
    var result = CreateResolver().Resolve(Item("Body Armour", 80), "90% increased Evasion Rating");
    AssertKnown(result);
    AssertEqual(3, result.CurrentTier?.Tier, "percent evasion tier");
    AssertEqualIgnoreCase("prefix", result.AffixType, "percent evasion affix type");
    AssertContains(result.Label, "increased Evasion Rating", "percent evasion label");
}

static void BodyArmourHybridEvasionLife()
{
    var result = CreateResolver().Resolve(Item("Body Armour", 80), "41% increased Evasion Rating +46 to maximum Life");
    AssertKnown(result);
    AssertEqual(1, result.CurrentTier?.Tier, "hybrid evasion/life tier");
    AssertEqualIgnoreCase("prefix", result.AffixType, "hybrid evasion/life affix type");
    AssertContains(result.Label, "maximum Life", "hybrid evasion/life label");
}

static void BeltManaAsArmour()
{
    var result = CreateResolver().Resolve(Item("Belt", 78), "Gain 10% of Maximum Mana as Armour");
    AssertKnown(result);
    AssertEqual(1, result.CurrentTier?.Tier, "belt mana-as-armour tier");
    AssertEqualIgnoreCase("prefix", result.AffixType, "belt mana-as-armour affix type");
    AssertContains(result.Label, "maximum Mana as Armour", "belt mana-as-armour label");
}

static void JewelSkillEffectDuration()
{
    var result = CreateResolver().Resolve(Item("Jewel", 80), "15% increased Skill Effect Duration");
    AssertKnown(result);
    AssertEqual(1, result.CurrentTier?.Tier, "jewel skill effect duration tier");
    AssertEqualIgnoreCase("prefix", result.AffixType, "jewel skill effect duration affix type");
    AssertContains(result.Label, "Skill Effect Duration", "jewel skill effect duration label");
}

static void JewelColdPenetration()
{
    var result = CreateResolver().Resolve(Item("Jewel", 80), "Damage Penetrates 6% Cold Resistance");
    AssertKnown(result);
    AssertEqualIgnoreCase("prefix", result.AffixType, "jewel cold penetration affix type");
    AssertContains(result.Label, "Cold Resistance", "jewel cold penetration label");
}

static void StaffBlockChanceUsesCurrentRange()
{
    var result = CreateResolver().Resolve(Item("Staff", 80), "+24% to Block chance");
    AssertKnown(result);
    AssertEqual(1, result.CurrentTier?.Tier, "staff block chance tier");
    AssertFalse(result.CurrentTier?.Legacy == true, "current staff block chance should not be marked legacy");
    AssertContains(result.Summary, "+20-25%", "current staff block chance range");
}

static void StaffBlockChanceLegacyRange()
{
    var result = CreateResolver().Resolve(Item("Staff", 80), "+14% to Block chance");
    AssertKnown(result);
    AssertEqual(1, result.CurrentTier?.Tier, "legacy staff block chance tier");
    AssertEqual(true, result.CurrentTier?.Legacy, "legacy staff block chance marker");
    AssertContains(result.Summary, "Legacy T1 +12-16%", "legacy staff block chance range");
    AssertContains(result.Summary, "item max T1 +20-25%", "legacy staff block chance current item max");
}

static void StaffPuppetMasterStacksResolves()
{
    var result = CreateResolver().Resolve(Item("Staff", 80), "+3 maximum stacks of Puppet Master");
    AssertKnown(result);
    AssertContains(result.RuleId, "AbyssModStaffKurgalSuffixPuppetMasterStacks", "staff Puppet Master stacks rule id");
    AssertEqual(1, result.CurrentTier?.Tier, "staff Puppet Master stacks tier");
    AssertEqualIgnoreCase("suffix", result.AffixType, "staff Puppet Master stacks affix type");
    AssertEqual(3d, result.CurrentTier?.Min, "staff Puppet Master stacks minimum");
    AssertEqual(4d, result.CurrentTier?.Max, "staff Puppet Master stacks maximum");
}

static void StaffPuppetMasterStacksStaysClassSpecific()
{
    var result = CreateResolver().Resolve(Item("Ring", 80), "+3 maximum stacks of Puppet Master");
    AssertFalse(result.Known, "Staff-only Puppet Master stacks rule should not resolve for a ring");
}

static void StaffPuppetMasterModKeyResolves()
{
    var result = CreateResolver().ResolveByModKey(Item("Staff", 80), "AbyssModStaffKurgalSuffixPuppetMasterStacks");
    AssertKnownWithoutTier(result);
    AssertEqual("repoe_desecrated_AbyssModStaffKurgalSuffixPuppetMasterStacks", result.RuleId, "staff Puppet Master typed mod key rule id");
    AssertEqualIgnoreCase("suffix", result.AffixType, "staff Puppet Master typed mod key affix type");
    AssertEqual(1, result.BestTier?.Tier, "staff Puppet Master typed mod key best tier");
    AssertEqual(3d, result.BestTier?.Min, "staff Puppet Master typed mod key minimum");
    AssertEqual(4d, result.BestTier?.Max, "staff Puppet Master typed mod key maximum");
}

static void StaffPuppetMasterModKeyStaysClassSpecific()
{
    var result = CreateResolver().ResolveByModKey(Item("Ring", 80), "AbyssModStaffKurgalSuffixPuppetMasterStacks");
    AssertFalse(result.Known, "Staff-only typed mod key should not resolve for a ring");
}

static void StaffKulemakUnholyMightResolves()
{
    var result = CreateResolver().Resolve(Item("Staff", 86), "55% increased Magnitude of Unholy Might buffs you grant You have Unholy Might");
    AssertKnown(result);
    AssertEqual("repoe_desecrated_UniqueKulemakUnholyMightAndMagnitude_1", result.RuleId, "staff Kulemak Unholy Might rule id");
    AssertEqualIgnoreCase("prefix", result.AffixType, "staff Kulemak Unholy Might affix type");
    AssertEqual(1, result.CurrentTier?.Tier, "staff Kulemak Unholy Might tier");
    AssertEqual(28d, result.CurrentTier?.Min, "staff Kulemak Unholy Might minimum");
    AssertEqual(56d, result.CurrentTier?.Max, "staff Kulemak Unholy Might maximum");
    AssertContains(result.Summary, "28-56%", "staff Kulemak Unholy Might display range");
}

// Unborn Lich reveals (2026-10-09): without their own rules these matched the plain Staff spell ladder (T5) and a 35-50 Spirit rule.
// The second line is Pin Buildup since 1.0; it was a chance to inflict Bleeding on Hit.
static void StaffKulemakSpellPhysicalPinResolves()
{
    var result = CreateResolver().Resolve(Item("Staff", 86), "114% increased Spell Physical Damage 44% increased Pin Buildup");
    AssertKnown(result);
    AssertEqual("repoe_desecrated_UniqueKulemakSpellPhysicalDamageBleedChance_1", result.RuleId, "staff Kulemak spell physical rule id");
    AssertEqualIgnoreCase("prefix", result.AffixType, "staff Kulemak spell physical affix type");
    AssertEqual(1, result.CurrentTier?.Tier, "staff Kulemak spell physical tier");
    AssertEqual(100d, result.CurrentTier?.Min, "staff Kulemak spell physical minimum");
    AssertEqual(160d, result.CurrentTier?.Max, "staff Kulemak spell physical maximum");
    AssertContains(result.Summary, "100-160%", "staff Kulemak spell physical display range");
}

static void StaffKulemakSpiritAndEfficiencyResolves()
{
    var result = CreateResolver().Resolve(Item("Staff", 86), "+51 to Spirit 6% increased Spirit Reservation Efficiency of Skills");
    AssertKnown(result);
    AssertEqual("repoe_desecrated_UniqueKulemakSpiritAndSpiritReservationEfficiency_1", result.RuleId, "staff Kulemak spirit rule id");
    AssertEqual(1, result.CurrentTier?.Tier, "staff Kulemak spirit tier");
    AssertEqual(40d, result.CurrentTier?.Min, "staff Kulemak spirit minimum");
    AssertEqual(60d, result.CurrentTier?.Max, "staff Kulemak spirit maximum");
    AssertContains(result.Summary, "+40-60", "staff Kulemak spirit display range");
}

static void StaffKulemakCurseChaosResolves()
{
    var result = CreateResolver().Resolve(Item("Staff", 86), "120% increased Chaos Damage Enemies you Curse have -6% to Chaos Resistance");
    AssertKnown(result);
    AssertEqual("repoe_desecrated_UniqueKulemakChaosDamageCurseLowersChaosRes_1", result.RuleId, "staff Kulemak curse chaos rule id");
    AssertEqual(1, result.CurrentTier?.Tier, "staff Kulemak curse chaos tier");
    AssertContains(result.Summary, "-(5-8)%", "staff Kulemak curse chaos negative range display");
}

static void StaffKulemakRulesStayClassSpecific()
{
    var result = CreateResolver().Resolve(Item("Wand", 86), "114% increased Spell Physical Damage 44% increased Pin Buildup");
    if (result.RuleId.Contains("UniqueKulemak", StringComparison.Ordinal))
        throw new Exception($"wand matched a Staff-only Kulemak rule: {result.RuleId}");
}

static void TypedModKeyRequiresItemContext()
{
    var result = CreateResolver().ResolveByModKey(null, "AbyssModStaffKurgalSuffixPuppetMasterStacks");
    AssertFalse(result.Known, "typed mod key should not resolve without item context");
}

static void UnknownTypedModKeyStaysUnknown()
{
    var result = CreateResolver().ResolveByModKey(Item("Staff", 80), "UniqueKulemakHisWinnowingFlame_1");
    AssertFalse(result.Known, "unknown typed mod key should fail closed");
}

static void OtherworldlyRingDamageTakenFromManaBeforeLife()
{
    var result = CreateResolver().Resolve(Item("Ring", 80), "8% of Damage is taken from Mana before Life");
    AssertKnown(result);
    AssertEqual(1, result.CurrentTier?.Tier, "otherworldly ring damage taken from mana before life tier");
    AssertEqualIgnoreCase("prefix", result.AffixType, "otherworldly ring damage taken from mana before life affix type");
    AssertContains(result.RuleId, "GenesisTreeRingDamageTakenFromManaBeforeLife", "otherworldly ring rule id");
    AssertContains(result.Summary, "8-12%", "otherworldly ring display range");
}

static void OtherworldlyAmuletFireSpellCriticalChance()
{
    var result = CreateResolver().Resolve(Item("Amulet", 80), "+4% to Fire Spell Critical Hit Chance");
    AssertKnown(result);
    AssertEqual(1, result.CurrentTier?.Tier, "otherworldly amulet fire spell crit tier");
    AssertEqualIgnoreCase("suffix", result.AffixType, "otherworldly amulet fire spell crit affix type");
    AssertContains(result.RuleId, "GenesisTreeFireSpellBaseCriticalChance", "otherworldly amulet rule id");
    AssertContains(result.Summary, "+4-5%", "otherworldly amulet crit display range should not use raw 400-500 values");
}

static void OtherworldlyBeltMeleeSplash()
{
    var result = CreateResolver().Resolve(Item("Belt", 80), "Minions' Strikes have Melee Splash");
    AssertKnownWithoutTier(result);
    AssertEqualIgnoreCase("suffix", result.AffixType, "otherworldly belt melee splash affix type");
    AssertContains(result.RuleId, "GenesisTreeBeltMinionMeleeSplash", "otherworldly belt melee splash rule id");
    AssertEqual("known stat", result.Summary, "otherworldly no-number stat summary");
}

static void OtherworldlyAccessoryRulesStayClassSpecific()
{
    var result = CreateResolver().Resolve(Item("Belt", 80), "8% of Damage is taken from Mana before Life");
    AssertFalse(result.Known, "ring-only Otherworldly rule should not resolve for a belt");
}

// Path of Exile 2 1.0 (game data of 2026-12-14).

static void BodyArmourLifeUsesCurrentRanges()
{
    // +210 was T1 (200-214) before 1.0; the 1.0 ladder is T1 225-250, T2 200-224.
    var result = CreateResolver().Resolve(Item("Body Armour", 82), "+210 to maximum Life");
    AssertKnown(result);
    AssertEqualIgnoreCase("prefix", result.AffixType, "body armour life affix type");
    AssertEqual(2, result.CurrentTier?.Tier, "body armour life tier");
    AssertEqual(200d, result.CurrentTier?.Min, "body armour life tier minimum");
    AssertEqual(224d, result.CurrentTier?.Max, "body armour life tier maximum");
    AssertEqual(250d, result.BestTier?.Max, "body armour life best tier maximum");
}

// 1.0 replaced the Shield item class with TowerShield, CrestShield and Targe.
static void TowerShieldManaOnBlockResolves()
{
    var result = CreateResolver().Resolve(Item("TowerShield", 80), "8 Mana gained when you Block");
    AssertKnown(result);
    AssertEqual("repoe_desecrated_AbyssModShieldKurgalSuffixFlatManaGainedOnBlock", result.RuleId, "tower shield mana on block rule id");
    AssertEqualIgnoreCase("suffix", result.AffixType, "tower shield mana on block affix type");
    AssertEqual(6d, result.CurrentTier?.Min, "tower shield mana on block minimum");
    AssertEqual(12d, result.CurrentTier?.Max, "tower shield mana on block maximum");
}

static void CrestShieldAndTargeManaOnBlockResolve()
{
    foreach (string className in new[] { "CrestShield", "Targe" })
    {
        var result = CreateResolver().Resolve(Item(className, 80), "8 Mana gained when you Block");
        AssertKnown(result);
        AssertEqual("repoe_desecrated_AbyssModShieldKurgalSuffixFlatManaGainedOnBlock", result.RuleId, className + " mana on block rule id");
    }
}

static void RemovedShieldClassStaysUnknown()
{
    var result = CreateResolver().Resolve(Item("Shield", 80), "8 Mana gained when you Block");
    AssertFalse(result.Known, "no item has the Shield class since 1.0; it should not resolve");
}

static void WandMoreSpellDamageResolves()
{
    // Wands roll "more Spell Damage" since 1.0 (T1 52-57%); "increased Spell Damage" (T1 105-119%) is gone.
    var result = CreateResolver().Resolve(Item("Wand", 82), "55% more Spell Damage");
    AssertKnown(result);
    AssertEqualIgnoreCase("prefix", result.AffixType, "wand more spell damage affix type");
    AssertContains(result.Label, "more Spell Damage", "wand more spell damage label");
    AssertEqual(1, result.CurrentTier?.Tier, "wand more spell damage tier");
    AssertEqual(52d, result.CurrentTier?.Min, "wand more spell damage minimum");
    AssertEqual(57d, result.CurrentTier?.Max, "wand more spell damage maximum");
}

static void BowIncreasedCriticalHitChanceResolves()
{
    // Weapons roll "% increased Critical Hit Chance" since 1.0; the flat "+% to Critical Hit Chance" suffix is gone.
    var result = CreateResolver().Resolve(Item("Bow", 80), "60% increased Critical Hit Chance");
    AssertKnown(result);
    AssertEqualIgnoreCase("suffix", result.AffixType, "bow critical hit chance affix type");
    AssertEqual(1, result.CurrentTier?.Tier, "bow critical hit chance tier");
    AssertEqual(57d, result.CurrentTier?.Min, "bow critical hit chance minimum");
    AssertEqual(66d, result.CurrentTier?.Max, "bow critical hit chance maximum");
}

static void SwordBuriedBladeModKeyResolves()
{
    var result = CreateResolver().ResolveByModKey(Item("One Hand Sword", 80), "AbyssMod1HSwordKurgalSuffixBuriedBladeLimit");
    AssertKnownWithoutTier(result);
    AssertEqual("repoe_desecrated_AbyssMod1HSwordKurgalSuffixBuriedBladeLimit", result.RuleId, "sword Buried Blade rule id");
    AssertEqualIgnoreCase("suffix", result.AffixType, "sword Buried Blade affix type");
    AssertEqual(1d, result.BestTier?.Min, "sword Buried Blade minimum");
    AssertEqual(3d, result.BestTier?.Max, "sword Buried Blade maximum");
}

static void SwordBuriedBladeModKeyStaysClassSpecific()
{
    var result = CreateResolver().ResolveByModKey(Item("One Hand Mace", 80), "AbyssMod1HSwordKurgalSuffixBuriedBladeLimit");
    AssertFalse(result.Known, "sword-only typed mod key should not resolve for a mace");
}

static void TrapLimitModKeyResolves()
{
    var result = CreateResolver().ResolveByModKey(Item("TrapTool", 80), "AbyssModTrapUlamanSuffixTrapLimit");
    AssertKnownWithoutTier(result);
    AssertEqual("repoe_desecrated_AbyssModTrapUlamanSuffixTrapLimit", result.RuleId, "trap limit rule id");
    AssertEqualIgnoreCase("suffix", result.AffixType, "trap limit affix type");
}

static void MaceAftershockChanceUsesCurrentRange()
{
    // (10-16)% before 1.0, (14-20)% Surpassing chance since.
    var result = CreateResolver().ResolveByModKey(
        Item("One Hand Mace", 80),
        "AbyssMod1HMaceAmanamuSuffixChanceSlamSkillsCauseAftershocks",
        "18% Surpassing chance for Mace Slam Skills you use yourself to cause an Aftershock");
    AssertKnown(result);
    AssertEqual(14d, result.CurrentTier?.Min, "mace aftershock chance minimum");
    AssertEqual(20d, result.CurrentTier?.Max, "mace aftershock chance maximum");
}

// A mod's spawn weights are read in order and the first tag the item has decides: [two_hand_weapon 0, mace 1] is a
// one-hand mace mod. Both variants share their text, and 20% is in both ranges.
static void MaceVariantsResolveByTextToTheirOwnRule()
{
    const string text = "20% Surpassing chance for Mace Slam Skills you use yourself to cause an Aftershock";
    var oneHand = CreateResolver().Resolve(Item("One Hand Mace", 80), text);
    AssertKnown(oneHand);
    AssertEqual("repoe_desecrated_AbyssMod1HMaceAmanamuSuffixChanceSlamSkillsCauseAftershocks", oneHand.RuleId, "one-hand mace aftershock rule id");
    AssertEqual(14d, oneHand.CurrentTier?.Min, "one-hand mace aftershock minimum");

    var twoHand = CreateResolver().Resolve(Item("Two Hand Mace", 80), text);
    AssertKnown(twoHand);
    AssertEqual("repoe_desecrated_AbyssMod2HMaceAmanamuSuffixChanceSlamSkillsCauseAftershocks", twoHand.RuleId, "two-hand mace aftershock rule id");
    AssertEqual(27d, twoHand.CurrentTier?.Max, "two-hand mace aftershock maximum");
}

static void MaceVariantModKeysStayOnTheirOwnClass()
{
    var oneHandKeyOnTwoHand = CreateResolver().ResolveByModKey(Item("Two Hand Mace", 80), "AbyssMod1HMaceAmanamuSuffixChanceSlamSkillsCauseAftershocks");
    AssertFalse(oneHandKeyOnTwoHand.Known, "a one-hand mace mod key should not resolve for a two-hand mace");
    var twoHandKeyOnOneHand = CreateResolver().ResolveByModKey(Item("One Hand Mace", 80), "AbyssMod2HMaceAmanamuSuffixChanceSlamSkillsCauseAftershocks");
    AssertFalse(twoHandKeyOnOneHand.Known, "a two-hand mace mod key should not resolve for a one-hand mace");
}

static void BootsTopTierIsNotBodyArmours()
{
    // The 44-50% tier lists gloves and boots with weight 0 before the armour tags: only body armour rolls it.
    const string text = "+40% of Armour also applies to Elemental Damage";
    var boots = CreateResolver().Resolve(Item("Boots", 82), text);
    AssertKnown(boots);
    AssertEqual(1, boots.CurrentTier?.Tier, "boots armour-applies tier");
    AssertEqual(43d, boots.BestTier?.Max, "boots armour-applies best tier maximum");

    var body = CreateResolver().Resolve(Item("Body Armour", 82), text);
    AssertKnown(body);
    AssertEqual(2, body.CurrentTier?.Tier, "body armour armour-applies tier");
    AssertEqual(50d, body.BestTier?.Max, "body armour armour-applies best tier maximum");
}

static void StaffDamageAsExtraChaosResolves()
{
    var result = CreateResolver().Resolve(Item("Staff", 80), "Gain 45% of Damage as Extra Chaos Damage");
    AssertKnown(result);
    AssertEqual("repoe_desecrated_AbyssModStaffAmanamuPrefixDamageAsChaos", result.RuleId, "staff damage as extra chaos rule id");
    AssertEqualIgnoreCase("prefix", result.AffixType, "staff damage as extra chaos affix type");
    AssertEqual(40d, result.CurrentTier?.Min, "staff damage as extra chaos minimum");
    AssertEqual(50d, result.CurrentTier?.Max, "staff damage as extra chaos maximum");
}

static void BeltFlaskAndCharmDesecratedModsResolve()
{
    var flask = CreateResolver().Resolve(Item("Belt", 80), "25% increased Life Regeneration rate during Effect of any Life Flask");
    AssertKnown(flask);
    AssertEqual("repoe_desecrated_AbyssModBeltUlamanPrefixLifeRegenRateDuringLifeFlaskEffect", flask.RuleId, "belt flask rule id");
    AssertEqual(20d, flask.CurrentTier?.Min, "belt flask minimum");
    AssertEqual(30d, flask.CurrentTier?.Max, "belt flask maximum");

    var charm = CreateResolver().Resolve(Item("Belt", 80), "20% reduced Slowing Potency of Debuffs on You if you've used a Charm Recently");
    AssertKnown(charm);
    AssertEqual("repoe_desecrated_AbyssModBeltUlamanSuffixReducedSlowPotencySelfIfCharmedRecently", charm.RuleId, "belt charm rule id");
    AssertEqual(17d, charm.CurrentTier?.Min, "belt charm minimum");
    AssertEqual(25d, charm.CurrentTier?.Max, "belt charm maximum");
}

// A mod with no spawn weight cannot be offered. 1.0 retired the Focus suffix this way and added a prefix with the
// same text, so a rule for the retired one would label the wrong side.
static void RetiredDesecratedModGivesWayToItsSuccessor()
{
    var byText = CreateResolver().Resolve(Item("Focus", 80), "+1 to Level of all Minion Skills");
    AssertKnown(byText);
    AssertEqual("repoe_desecrated_AbyssModFocusAmanamuPrefixGlobalMinionSkillLevels", byText.RuleId, "focus minion skills rule id");
    AssertEqualIgnoreCase("prefix", byText.AffixType, "focus minion skills affix type");

    var retired = CreateResolver().ResolveByModKey(Item("Focus", 80), "AbyssModFocusAmanamuSuffixGlobalMinionSkillLevels");
    AssertFalse(retired.Known, "a retired mod key should not resolve");
}

static void HeartModsWithoutSpawnWeightStayUnknown()
{
    foreach (string key in new[] { "UniqueHeartSuffixBaseChanceToPoison", "UniqueHeartPrefixPercentOfLeechIsInstant" })
    {
        var result = CreateResolver().ResolveByModKey(Item("Jewel", 80), key);
        AssertFalse(result.Known, key + " has no spawn weight and should not resolve");
    }
}

// Rules whose class had come from a substring of a mod's name ("Offering" contains "Ring", "EnergyShield" contains
// "Shield", "Jewellery" contains "Jewel") are gone; the rules for the mods' real class stay.
static void JewelModIsNotADaggerRule()
{
    var result = CreateResolver().Resolve(Item("Dagger", 80), "10% increased Critical Hit Chance with Daggers");
    if (result.RuleId.Contains("forjewel", StringComparison.OrdinalIgnoreCase))
        throw new Exception($"a dagger matched a jewel mod's rule: {result.RuleId}");
}

static void JewelDaggerRuleKeepsCurrentRange()
{
    var result = CreateResolver().Resolve(Item("Jewel", 80), "10% increased Critical Hit Chance with Daggers");
    AssertKnown(result);
    AssertEqual("repoe_item_jewel_critchancewithdaggerforjewel_suffix_dagger_critical_strike_chance_critical_hit_chance_daggers", result.RuleId, "jewel dagger critical chance rule id");
    AssertEqual(9d, result.CurrentTier?.Min, "jewel dagger critical chance minimum");
    AssertEqual(12d, result.CurrentTier?.Max, "jewel dagger critical chance maximum");
}

static void OfferingDurationIsNotARingMod()
{
    var ring = CreateResolver().Resolve(Item("Ring", 80), "Offering Skills have 50% increased Duration");
    AssertFalse(ring.Known, "the Offering Duration ladder lists ring with weight 0 and should not resolve for a ring");

    var jewel = CreateResolver().Resolve(Item("Jewel", 80), "Offering Skills have 20% increased Duration");
    AssertKnown(jewel);
    AssertEqualIgnoreCase("suffix", jewel.AffixType, "jewel Offering Duration affix type");
    AssertEqual(16d, jewel.CurrentTier?.Min, "jewel Offering Duration minimum");
    AssertEqual(24d, jewel.CurrentTier?.Max, "jewel Offering Duration maximum");
}

static void CrestShieldRechargeRateHasRollableTiersOnly()
{
    // The 24-27, 20-23 and 16-19% tiers roll on Crest Shields; the three below them have no spawn weight anywhere.
    var result = CreateResolver().Resolve(Item("CrestShield", 82), "25% increased Energy Shield Recharge Rate");
    AssertKnown(result);
    AssertEqualIgnoreCase("suffix", result.AffixType, "crest shield recharge rate affix type");
    AssertEqual(1, result.CurrentTier?.Tier, "crest shield recharge rate tier");
    AssertEqual(24d, result.CurrentTier?.Min, "crest shield recharge rate minimum");
    AssertEqual(27d, result.CurrentTier?.Max, "crest shield recharge rate maximum");

    var low = CreateResolver().Resolve(Item("CrestShield", 82), "17% increased Energy Shield Recharge Rate");
    AssertKnown(low);
    AssertEqual(3, low.CurrentTier?.Tier, "crest shield lowest rollable recharge rate tier");
}

static void MergedShieldRechargeDelayLadderIsGone()
{
    var result = CreateResolver().Resolve(Item("CrestShield", 82), "30% faster start of Energy Shield Recharge");
    AssertFalse(result.Known, "the faster-start ladder mixed two mod families, neither rollable on a shield");
}

static void TowerShieldsDoNotGetEnergyShieldMods()
{
    const string text = "45% increased Energy Shield Recharge Rate if you've Blocked Recently";
    var tower = CreateResolver().Resolve(Item("TowerShield", 80), text);
    AssertFalse(tower.Known, "a Tower Shield has no energy shield and should not resolve an energy shield mod");

    var crest = CreateResolver().Resolve(Item("CrestShield", 80), text);
    AssertKnown(crest);
    AssertEqual("repoe_desecrated_AbyssModShieldKurgalSuffixEnergyShieldRechargeRateBlockedRecently", crest.RuleId, "crest shield recharge-if-blocked rule id");
}

static void RetiredJewelRecordStaysUnknown()
{
    var result = CreateResolver().Resolve(Item("Jewel", 80), "5% increased Trap Throwing Speed");
    AssertFalse(result.Known, "the jewel Trap Throwing Speed record has no text or weight in 1.0");
}

// Mods without a spawn weight keep a rule when their class is their own: it can only label its own text, and
// without it this text would fall through to the plain Attack Speed ladder.
static void TransformedGloveModKeepsItsOwnRule()
{
    var result = CreateResolver().Resolve(Item("Gloves", 80), "15% increased Attack Speed if you haven't been Hit Recently");
    AssertKnown(result);
    AssertEqual(13d, result.CurrentTier?.Min, "transformed glove attack speed minimum");
    AssertEqual(17d, result.CurrentTier?.Max, "transformed glove attack speed maximum");
}

static void AssertKnown(WellOfSoulsTierResult result)
{
    if (!result.Known)
        throw new InvalidOperationException($"Expected known tier, got unknown: {result.Detail}");

    if (result.CurrentTier == null)
        throw new InvalidOperationException($"Expected current tier. Summary: {result.Summary}");
}

static void AssertKnownWithoutTier(WellOfSoulsTierResult result)
{
    if (!result.Known)
        throw new InvalidOperationException($"Expected known stat, got unknown: {result.Detail}");
}

static void AssertEqual<T>(T expected, T actual, string label)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new InvalidOperationException($"{label}: expected '{expected}', got '{actual}'.");
}

static void AssertEqualIgnoreCase(string expected, string actual, string label)
{
    if (!string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException($"{label}: expected '{expected}', got '{actual}'.");
}

static void AssertContains(string value, string expectedPart, string label)
{
    if (!value.Contains(expectedPart, StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException($"{label}: expected '{value}' to contain '{expectedPart}'.");
}

static void AssertFalse(bool condition, string message)
{
    if (condition)
        throw new InvalidOperationException(message);
}
