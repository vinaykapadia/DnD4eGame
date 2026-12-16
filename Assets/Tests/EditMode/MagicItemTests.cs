using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Exploration;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;
using DnD4e.Data;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>
    /// Magic items, treasure and the shop. Refs: Docs/RulesCorpus/06_equipment_and_magic_items/02_magic_item_rules.md,
    /// 03_math_and_design_chassis.md "Generating Treasure (RC pp. 298–299)".
    /// </summary>
    public class MagicItemTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        /// <summary>d20 rolls 19 (or the given one); every other die rolls the given value, clamped.</summary>
        private sealed class Dice : IRandomProvider
        {
            private readonly int _value, _d20;
            public Dice(int value, int d20 = 19)
            {
                _value = value;
                _d20 = d20;
            }
            public int NextInclusive(int min, int max) => max == 20 ? _d20 : Math.Max(min, Math.Min(max, _value));
        }

        private static CharacterBuild Wearing(string hero, params (string slot, string key)[] items)
        {
            var build = Lib.Hero(hero).Copy();
            build.Magic = items.ToDictionary(i => i.slot, i => i.key);
            return build;
        }

        private static Combatant Place(BattleGrid g, CharacterBuild build, string id, int x, int y)
        {
            var h = HeroFactory.Create(build, Lib, Scenario.PartySide, id);
            g.Place(h, new GridPos(x, y));
            return h;
        }

        private static Combatant Kobold(BattleGrid g, string id, int x, int y)
        {
            var k = MonsterFactory.Create(Lib.Monster("kobold-dragonshield"), id, Scenario.MonsterSide);
            g.Place(k, new GridPos(x, y));
            k.HasActed = true;
            return k;
        }

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, IRandomProvider random, Combatant target, TestChoices choices = null)
        {
            var p = user.PowerDefinitions.First(x => x.Id == power);
            var o = PowerResolver.Resolve(g, user, p, new[] { target }, random, choices ?? new TestChoices(), user.Id);
            Assert.That(o.Used, Is.True, o.Reason);
            return o;
        }

        private static int Dealt(PowerOutcome o) => o.Targets[0].Damage.Sum(d => d.Final);

        // ---- The catalog ----

        [Test]
        public void EveryItemHasAVersionAndEveryVersionComesBackFromItsKey()
        {
            Assert.That(Lib.Errors, Is.Empty);
            foreach (var d in Lib.Items)
            {
                var versions = MagicItem.Versions(d, Lib).ToList();
                Assert.That(versions, Is.Not.Empty, d.Id);
                foreach (var v in versions) Assert.That(MagicItem.Parse(v.Key, Lib)?.Name, Is.EqualTo(v.Name), v.Key);
            }
        }

        [Test]
        public void EnhancementAndPriceFollowTheLevel()
        {
            var low = MagicItem.Parse("magic-weapon@1:longsword", Lib);
            var high = MagicItem.Parse("magic-weapon@6:longsword", Lib);
            Assert.That((low.Enhancement, low.Price, low.SalePrice), Is.EqualTo((1, 360, 72)));
            Assert.That((high.Enhancement, high.Price), Is.EqualTo((2, 1800)));
            Assert.That(MagicItem.Parse("magic-weapon@2:longsword", Lib), Is.Null, "versions are five levels apart");
        }

        // ---- Worn items ----

        [Test]
        public void ArmorAndNeckRaiseDefenses()
        {
            var plain = CharacterSheet.Compute(Lib.Hero("example-fighter"), Lib);
            var armor = plain.Armor.Id;
            var worn = CharacterSheet.Compute(Wearing("example-fighter", (ItemSlots.Armor, $"magic-armor@1:{armor}"), (ItemSlots.Neck, "amulet-of-protection@6")), Lib);
            Assert.That(worn.Defenses[DefenseKind.AC].Total, Is.EqualTo(plain.Defenses[DefenseKind.AC].Total + 1));
            foreach (var d in new[] { DefenseKind.Fortitude, DefenseKind.Reflex, DefenseKind.Will })
                Assert.That(worn.Defenses[d].Total, Is.EqualTo(plain.Defenses[d].Total + 2), d.ToString());
        }

        [Test]
        public void MagicWeaponAddsToAttackAndDamage()
        {
            var g = new BattleGrid(12, 12);
            var plain = Place(g, Lib.Hero("example-fighter"), "A", 1, 1);
            var magic = Place(g, Wearing("example-fighter", (ItemSlots.Main, "magic-weapon@6:longsword")), "B", 1, 3);
            var k1 = Kobold(g, "K1", 2, 1);
            var k2 = Kobold(g, "K2", 2, 3);
            var a = Use(g, plain, "melee-basic-attack", new Dice(4), k1);
            var b = Use(g, magic, "melee-basic-attack", new Dice(4), k2);
            Assert.That(b.Targets[0].Roll.Value.Total - a.Targets[0].Roll.Value.Total, Is.EqualTo(2));
            Assert.That(Dealt(b) - Dealt(a), Is.EqualTo(2));
        }

        [Test]
        public void ACriticalHitAddsTheItemsDice()
        {
            var g = new BattleGrid(12, 12);
            var plain = Place(g, Lib.Hero("example-fighter"), "A", 1, 1);
            var magic = Place(g, Wearing("example-fighter", (ItemSlots.Main, "vicious-weapon@2:longsword")), "B", 1, 3);
            var k1 = Kobold(g, "K1", 2, 1);
            var k2 = Kobold(g, "K2", 2, 3);
            int a = Dealt(Use(g, plain, "melee-basic-attack", new Dice(12, d20: 20), k1));
            int b = Dealt(Use(g, magic, "melee-basic-attack", new Dice(12, d20: 20), k2));
            Assert.That(b - a, Is.EqualTo(1 + 12), "+1 enhancement and one d12");
        }

        [Test]
        public void TheDailyOnHitPowerIsUsedOnce()
        {
            var g = new BattleGrid(12, 12);
            var hero = Place(g, Wearing("example-fighter", (ItemSlots.Main, "flaming-weapon@5:longsword")), "A", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            k.HitPoints.Heal(0);
            var item = MagicItem.Parse("flaming-weapon@5:longsword", Lib);
            Assert.That(hero.Powers.IsAvailable(item.OnHitId), Is.True);
            Use(g, hero, "melee-basic-attack", new Dice(1), k);
            Assert.That(hero.Powers.IsAvailable(item.OnHitId), Is.False);
            Assert.That(k.Effects.Any(e => e.Ongoing.Count > 0), Is.True, "ongoing fire damage");
        }

        [Test]
        public void APotionSpendsASurgeAndRestoresTen()
        {
            var g = new BattleGrid(12, 12);
            var build = Lib.Hero("example-fighter").Copy();
            build.Potions = 1;
            var hero = Place(g, build, "A", 1, 1);
            hero.TakeDamage(new DamageInstance(20, DamageTypes.None));
            int before = hero.HitPoints.Current, surges = hero.HitPoints.SurgesRemaining;
            Use(g, hero, HeroFactory.DrinkPotion, new Dice(1), hero);
            Assert.That(hero.HitPoints.Current, Is.EqualTo(before + 10));
            Assert.That(hero.HitPoints.SurgesRemaining, Is.EqualTo(surges - 1));
            Assert.That(hero.Potions, Is.EqualTo(0));
            var drink = hero.PowerDefinitions.First(p => p.Id == HeroFactory.DrinkPotion);
            Assert.That(PowerResolver.CheckUse(g, hero, drink, new[] { hero }), Is.EqualTo("no potions left"));
        }

        [Test]
        public void WornResistanceReducesThatDamage()
        {
            var g = new BattleGrid(12, 12);
            var hero = Place(g, Wearing("example-fighter", (ItemSlots.Neck, "amulet-of-health@3")), "A", 1, 1);
            Assert.That(hero.TakeDamage(new DamageInstance(10, DamageTypes.Poison)).Final, Is.EqualTo(8));
            Assert.That(hero.TakeDamage(new DamageInstance(10, DamageTypes.Fire)).Final, Is.EqualTo(10));
        }

        // ---- The party's gold and items ----

        private static ExplorationSession Session(PartyInventory inventory = null) =>
            new ExplorationSession(Lib, "kobold-warren", new[] { Lib.Hero("example-fighter"), Lib.Hero("example-wizard") }, new Dice(1), null, null, inventory);

        [Test]
        public void ANewPartyStartsWithTheGoldItDidNotSpend()
        {
            var s = Session();
            double spent = s.Party.Sum(p => p.Sheet.GoldSpent);
            Assert.That(s.Inventory.Gold, Is.EqualTo((int)Math.Floor(200 - spent)));
        }

        [Test]
        public void BuyWearTakeOffAndSell()
        {
            var s = Session(new PartyInventory { Gold = 1000 });
            var fighter = s.Party[0];
            const string key = "magic-weapon@1:longsword";
            Assert.That(s.Buy(key), Is.Null);
            Assert.That(s.Inventory.Gold, Is.EqualTo(640));
            Assert.That(s.Equip(fighter, key, ItemSlots.Main), Is.Null);
            Assert.That(fighter.Creature.MainWeapon.Magic?.Key, Is.EqualTo(key));
            Assert.That(s.Inventory.Stash, Is.Empty);
            Assert.That(s.Unequip(fighter, ItemSlots.Main), Is.Null);
            Assert.That(fighter.Creature.MainWeapon.Magic, Is.Null);
            Assert.That(fighter.Creature.MainWeapon.Id, Is.EqualTo("longsword"));
            Assert.That(s.Sell(key), Is.Null);
            Assert.That(s.Inventory.Gold, Is.EqualTo(712), "a common item sells for a fifth");
        }

        [Test]
        public void TheShopSellsOnlyCommonItemsAndOnlyForGold()
        {
            var s = Session(new PartyInventory { Gold = 100 });
            Assert.That(s.ShopStock().All(i => i.Rarity == ItemRarity.Common), Is.True);
            Assert.That(s.Buy("flaming-weapon@5:longsword"), Is.Not.Null);
            Assert.That(s.Buy("magic-weapon@1:longsword"), Is.Not.Null, "not enough gold");
            Assert.That(s.Inventory.Gold, Is.EqualTo(100));
        }

        [Test]
        public void SavesKeepGoldItemsAndWhatIsWorn()
        {
            var s = Session(new PartyInventory { Gold = 1234, Stash = new List<string> { "amulet-of-protection@1" } });
            s.Inventory.Stash.Add("frost-weapon@3:longsword");
            Assert.That(s.Equip(s.Party[0], "frost-weapon@3:longsword", ItemSlots.Main), Is.Null);
            var back = ExplorationSession.FromSave(Lib, GameSaveFile.Parse(GameSaveFile.Serialize(s.Capture())), new Dice(1));
            Assert.That(back.Inventory.Gold, Is.EqualTo(1234));
            Assert.That(back.Inventory.Stash, Is.EqualTo(new[] { "amulet-of-protection@1" }));
            Assert.That(back.Party[0].Creature.MainWeapon.Magic?.Id, Is.EqualTo("frost-weapon"));
            Assert.That(back.Party[0].Creature.Stowed.Count(w => w.Id == "longsword"), Is.EqualTo(0), "no second copy");
        }

        [Test]
        public void TheInventoryFileRoundTrips()
        {
            var i = new PartyInventory { Gold = 55, Stash = new List<string> { "magic-orb@1" } };
            var back = PartyInventory.FromSaveText(i.ToSaveText(new[] { "potion-of-healing@5" }));
            Assert.That(back.Gold, Is.EqualTo(55));
            Assert.That(back.Stash, Is.EqualTo(new[] { "magic-orb@1", "potion-of-healing@5" }));
            Assert.That(PartyInventory.FromSaveText(""), Is.Null);
        }

        // ---- Treasure ----

        [Test]
        public void TreasureRowOneNaturalTwenties()
        {
            var party = new[] { "example-fighter", "example-cleric", "example-rogue", "example-wizard", "example-warlord" }
                .Select(id => CharacterSheet.Compute(Lib.Hero(id), Lib)).ToList();
            // Coins 15+: 2d6 × 10 gp; gems 1d2 × 100; art 250; item die 20 (rare, so an uncommon one), level 1d4 + 1.
            var hoard = Treasure.Roll(party, 1, Lib, new ScriptedRandomProvider(20, 3, 4, 20, 2, 20, 20, 4, 0, 0));
            Assert.That(hoard.Gold, Is.EqualTo(70 + 200 + 250));
            Assert.That(hoard.Item, Is.Not.Null);
            Assert.That(hoard.Item.Rarity, Is.EqualTo(ItemRarity.Uncommon));
            Assert.That(hoard.Item.Level, Is.LessThanOrEqualTo(5));
        }

        [Test]
        public void TreasureSilverIsTurnedIntoGoldAndASmallPartyRollsLower()
        {
            var party = new[] { "example-fighter", "example-cleric", "example-rogue", "example-wizard", "example-warlord" }
                .Select(id => CharacterSheet.Compute(Lib.Hero(id), Lib)).ToList();
            // Coins 11: 2d6 × 100 sp; nothing else.
            Assert.That(Treasure.Roll(party, 1, Lib, new ScriptedRandomProvider(11, 3, 4, 1, 1, 1)).Gold, Is.EqualTo(70));
            // Four heroes roll at −2: the same 11 gives nothing.
            Assert.That(Treasure.Roll(party.Take(4).ToList(), 1, Lib, new ScriptedRandomProvider(11, 1, 1, 1)).Empty, Is.True);
        }
    }
}
