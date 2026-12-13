using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Grid;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    internal static class G
    {
        public static GridPos P(int x, int y) => new GridPos(x, y);
        public static GridPos[] Path(params (int x, int y)[] steps) => steps.Select(s => new GridPos(s.x, s.y)).ToArray();

        public static Combatant Hero(string id, BattleGrid grid = null, int x = 0, int y = 0)
        {
            var c = new Combatant(id, new HitPoints(30, true, 5)) { Side = "party" };
            grid?.Place(c, new GridPos(x, y));
            return c;
        }

        public static Combatant Foe(string id, BattleGrid grid = null, int x = 0, int y = 0, CreatureSize size = CreatureSize.Medium)
        {
            var c = new Combatant(id, new HitPoints(30, false)) { Side = "monsters", Size = size };
            grid?.Place(c, new GridPos(x, y));
            return c;
        }

        public static void Wall(BattleGrid g, int x, int y) => g[new GridPos(x, y)] = new TerrainCell { Blocking = true };
    }

    // Ref: 02 §3 Size, Space, Reach, Distance; Brief 04 §4 D1, D2.
    public class GridGeometryTests
    {
        [Test]
        public void Sizes()
        {
            Assert.AreEqual(1, CreatureSize.Medium.SpaceSide());
            Assert.AreEqual(2, CreatureSize.Large.SpaceSide());
            Assert.AreEqual(3, CreatureSize.Huge.SpaceSide());
            Assert.AreEqual(4, CreatureSize.Gargantuan.SpaceSide());
        }

        [Test]
        public void Distance_DiagonalsCountOne_AdjacentIncludesCorners()
        {
            Assert.AreEqual(3, GridGeometry.PlainDistance(GridRect.Square(G.P(0, 0)), GridRect.Square(G.P(3, 2))));
            Assert.IsTrue(GridGeometry.Adjacent(GridRect.Square(G.P(0, 0)), GridRect.Square(G.P(1, 1))));
            Assert.IsFalse(GridGeometry.Adjacent(GridRect.Square(G.P(0, 0)), GridRect.Square(G.P(2, 1))));
            Assert.AreEqual(1, GridGeometry.PlainDistance(new GridRect(0, 0, 2, 2), GridRect.Square(G.P(2, 2))), "large creature");
        }

        [Test]
        public void PathDistance_GoesAroundWalls_D2()
        {
            var g = new BattleGrid(7, 7);
            for (int y = 0; y <= 4; y++) G.Wall(g, 3, y);
            // From (2,0) to (4,0): around the wall's end at row 5.
            Assert.AreEqual(2, GridGeometry.PlainDistance(GridRect.Square(G.P(2, 0)), GridRect.Square(G.P(4, 0))));
            Assert.AreEqual(12, GridGeometry.PathDistance(g, GridRect.Square(G.P(2, 0)), GridRect.Square(G.P(4, 0))));
        }

        [Test]
        public void PathDistance_NoCuttingCorners_D2()
        {
            var g = new BattleGrid(4, 4);
            G.Wall(g, 1, 0);
            // (0,0) to (1,1) diagonally passes the corner of the wall at (1,0).
            Assert.AreEqual(2, GridGeometry.PathDistance(g, GridRect.Square(G.P(0, 0)), GridRect.Square(G.P(1, 1))));
        }

        [Test]
        public void LineOfEffect_CorridorIsClear_D1()
        {
            var g = new BattleGrid(10, 3);
            for (int x = 0; x < 10; x++)
            {
                G.Wall(g, x, 0);
                G.Wall(g, x, 2);
            }
            Assert.IsTrue(GridGeometry.LineOfEffect(g, GridRect.Square(G.P(0, 1)), GridRect.Square(G.P(9, 1))));
        }

        [Test]
        public void LineOfEffect_BlockedByWall()
        {
            var g = new BattleGrid(5, 5);
            for (int y = 0; y < 5; y++) G.Wall(g, 2, y);
            Assert.IsFalse(GridGeometry.LineOfEffect(g, GridRect.Square(G.P(0, 2)), GridRect.Square(G.P(4, 2))));
        }

        [Test]
        public void LineOfEffect_DiagonalPinchBlocks_SingleCornerDoesNot_D1()
        {
            var g = new BattleGrid(4, 4);
            G.Wall(g, 1, 0);
            G.Wall(g, 0, 1);
            Assert.IsFalse(GridGeometry.LineOfEffect(g, GridRect.Square(G.P(0, 0)), GridRect.Square(G.P(2, 2))));

            var h = new BattleGrid(4, 4);
            G.Wall(h, 1, 0);
            Assert.IsTrue(GridGeometry.LineOfEffect(h, GridRect.Square(G.P(0, 0)), GridRect.Square(G.P(2, 2))));
        }

        [Test]
        public void TransparentWall_BlocksEffectNotSight()
        {
            var g = new BattleGrid(5, 3);
            for (int y = 0; y < 3; y++) g[G.P(2, y)] = new TerrainCell { Blocking = true, Transparent = true };
            var a = GridRect.Square(G.P(0, 1));
            var b = GridRect.Square(G.P(4, 1));
            Assert.IsFalse(GridGeometry.LineOfEffect(g, a, b));
            Assert.IsTrue(GridGeometry.LineOfSight(g, a, b));
        }
    }

    // Ref: 02 §3 Basic Movement Rules, Terrain; 02 §8 Slowed, Prone; 02 §9 Charge, Run, Shift, Squeeze, Stand Up.
    public class MovementTests
    {
        [Test]
        public void Walk_UpToSpeed_DifficultCostsDouble()
        {
            var g = new BattleGrid(10, 10);
            var a = G.Hero("A", g);
            a.Speed = 3;
            Assert.IsTrue(Movement.Validate(g, a, G.Path((1, 1), (2, 2), (3, 3)), MoveMode.Walk).Legal);
            Assert.IsFalse(Movement.Validate(g, a, G.Path((1, 1), (2, 2), (3, 3), (4, 4)), MoveMode.Walk).Legal);
            g[G.P(1, 1)] = new TerrainCell { Difficult = true };
            var r = Movement.Validate(g, a, G.Path((1, 1), (2, 2)), MoveMode.Walk);
            Assert.IsTrue(r.Legal);
            Assert.AreEqual(3, r.Cost);
        }

        [Test]
        public void CantEnterBlocking_OrCutCorners()
        {
            var g = new BattleGrid(5, 5);
            G.Wall(g, 1, 0);
            var a = G.Hero("A", g);
            Assert.IsFalse(Movement.Validate(g, a, G.Path((1, 0)), MoveMode.Walk).Legal);
            Assert.IsFalse(Movement.Validate(g, a, G.Path((1, 1)), MoveMode.Walk).Legal);
            Assert.IsTrue(Movement.Validate(g, a, G.Path((0, 1), (1, 1)), MoveMode.Walk).Legal);
        }

        [Test]
        public void Shift_OneSquare_NotIntoDifficult_NoOpportunityAttacks()
        {
            var g = new BattleGrid(5, 5);
            var a = G.Hero("A", g, 1, 1);
            G.Foe("M", g, 2, 1);
            var r = Movement.Validate(g, a, G.Path((1, 2)), MoveMode.Shift);
            Assert.IsTrue(r.Legal);
            Assert.AreEqual(0, r.Provoked.Count);
            Assert.IsFalse(Movement.Validate(g, a, G.Path((1, 2), (1, 3)), MoveMode.Shift).Legal);
            g[G.P(0, 1)] = new TerrainCell { Difficult = true };
            Assert.IsFalse(Movement.Validate(g, a, G.Path((0, 1)), MoveMode.Shift).Legal);
        }

        [Test]
        public void LeavingAdjacentSquare_Provokes_OncePerEnemy()
        {
            var g = new BattleGrid(6, 6);
            var a = G.Hero("A", g, 1, 1);
            var m = G.Foe("M", g, 2, 1);
            var r = Movement.Validate(g, a, G.Path((1, 2), (1, 3), (1, 4)), MoveMode.Walk);
            Assert.IsTrue(r.Legal);
            Assert.AreEqual(1, r.Provoked.Count);
            Assert.AreEqual(m, r.Provoked[0].Attacker);
            Assert.AreEqual(0, r.Provoked[0].StepIndex, "before leaving the first square");
        }

        [Test]
        public void NoOpportunityAttack_FromAllies_StunnedOrBlinded()
        {
            var g = new BattleGrid(6, 6);
            var a = G.Hero("A", g, 1, 1);
            G.Hero("B", g, 2, 1);
            var m = G.Foe("M", g, 0, 1);
            m.AddEffect(new Effect("Stun", "B", DurationKind.SaveEnds).With(Condition.Stunned), "B");
            Assert.AreEqual(0, Movement.Validate(g, a, G.Path((1, 2), (1, 3)), MoveMode.Walk).Provoked.Count);
        }

        [Test]
        public void ThreateningReach_ProvokesWithinReach()
        {
            var g = new BattleGrid(8, 8);
            var a = G.Hero("A", g, 3, 1);
            var m = G.Foe("M", g, 1, 1);
            m.Reach = 2;
            Assert.AreEqual(0, Movement.Validate(g, a, G.Path((4, 1)), MoveMode.Walk).Provoked.Count);
            m.ThreateningReach = true;
            Assert.AreEqual(1, Movement.Validate(g, a, G.Path((4, 1)), MoveMode.Walk).Provoked.Count);
        }

        [Test]
        public void Allies_PassThrough_EndOnlyIfProne()
        {
            var g = new BattleGrid(5, 5);
            var a = G.Hero("A", g, 0, 0);
            var b = G.Hero("B", g, 1, 0);
            Assert.IsTrue(Movement.Validate(g, a, G.Path((1, 0), (2, 0)), MoveMode.Walk).Legal);
            Assert.IsFalse(Movement.Validate(g, a, G.Path((1, 0)), MoveMode.Walk).Legal);
            b.SetProne(true);
            Assert.IsTrue(Movement.Validate(g, a, G.Path((1, 0)), MoveMode.Walk).Legal);
        }

        [Test]
        public void Enemies_BlockUnlessHelplessOrTwoSizesApart()
        {
            var g = new BattleGrid(8, 8);
            var a = G.Hero("A", g, 0, 0);
            var m = G.Foe("M", g, 1, 0);
            Assert.IsFalse(Movement.Validate(g, a, G.Path((1, 0), (2, 0)), MoveMode.Walk).Legal);

            var h = new BattleGrid(8, 8);
            var b = G.Hero("B", h, 0, 1);
            G.Foe("Huge", h, 1, 0, CreatureSize.Huge);
            var r = Movement.Validate(h, b, G.Path((1, 1), (2, 1), (3, 1), (4, 1)), MoveMode.Walk);
            Assert.IsTrue(r.Legal, r.ToString());
            Assert.IsFalse(Movement.Validate(h, b, G.Path((1, 1)), MoveMode.Walk).Legal, "can't end there");
        }

        [Test]
        public void Prone_OnlyCrawl_HalfSpeed()
        {
            var g = new BattleGrid(8, 8);
            var a = G.Hero("A", g);
            a.SetProne(true);
            Assert.IsFalse(Movement.Validate(g, a, G.Path((1, 0)), MoveMode.Walk).Legal);
            Assert.IsTrue(Movement.Validate(g, a, G.Path((1, 0), (2, 0), (3, 0)), MoveMode.Crawl).Legal);
            Assert.IsFalse(Movement.Validate(g, a, G.Path((1, 0), (2, 0), (3, 0), (4, 0)), MoveMode.Crawl).Legal);
        }

        [Test]
        public void Slowed_SpeedTwo_RunStillAddsTwo()
        {
            var g = new BattleGrid(8, 8);
            var a = G.Hero("A", g);
            a.AddEffect(new Effect("Slow", "X", DurationKind.SaveEnds).With(Condition.Slowed), "X");
            Assert.AreEqual(2, Movement.Allowance(a, MoveMode.Walk));
            Assert.AreEqual(4, Movement.Allowance(a, MoveMode.Run));
        }

        [Test]
        public void Immobilized_CantMove()
        {
            var g = new BattleGrid(4, 4);
            var a = G.Hero("A", g);
            a.AddEffect(new Effect("Snare", "X", DurationKind.SaveEnds).With(Condition.Immobilized), "X");
            Assert.IsFalse(Movement.Validate(g, a, G.Path((1, 0)), MoveMode.Shift).Legal);
        }

        [Test]
        public void Charge_EachStepCloser_AtLeastTwoSquares_D3()
        {
            var g = new BattleGrid(10, 10);
            var a = G.Hero("A", g, 0, 0);
            var m = G.Foe("M", g, 5, 0);
            Assert.IsTrue(Movement.Validate(g, a, G.Path((1, 0), (2, 0), (3, 0), (4, 0)), MoveMode.Charge, m).Legal);
            Assert.IsTrue(Movement.Validate(g, a, G.Path((1, 1), (2, 2)), MoveMode.Charge, m).Legal,
                "diagonal steps still close the plain count");
            Assert.IsFalse(Movement.Validate(g, a, G.Path((0, 1)), MoveMode.Charge, m).Legal, "not closer");
            var b = G.Hero("B", g, 3, 0);
            Assert.IsFalse(Movement.Validate(g, b, G.Path((4, 0)), MoveMode.Charge, m).Legal, "must end 2 squares away");
        }

        [Test]
        public void Squeeze_LargeOnly_ShrinksSpace_D5()
        {
            var g = new BattleGrid(8, 8);
            var a = G.Hero("A", g);
            Assert.IsFalse(Movement.Validate(g, a, G.Path((1, 0)), MoveMode.Squeeze).Legal);

            var ogre = G.Foe("Ogre", g, 0, 3, CreatureSize.Large);
            for (int x = 0; x < 8; x++) if (x != 3) G.Wall(g, x, 5);
            Assert.IsFalse(Movement.Validate(g, ogre, G.Path((1, 4)), MoveMode.Walk).Legal);
            // Squeezing, the ogre counts as Medium and fits through the gap at (3,5).
            ogre.Speed = 8;
            var r = Movement.Validate(g, ogre, G.Path((1, 4), (2, 4), (3, 4), (3, 5)), MoveMode.Squeeze);
            Assert.IsTrue(r.Legal, r.ToString());
            Assert.IsFalse(ogre.Squeezing, "validation doesn't change the creature");
        }

        [Test]
        public void LargeCreature_PaysForDifficultOnce()
        {
            var g = new BattleGrid(8, 8);
            var ogre = G.Foe("Ogre", g, 0, 0, CreatureSize.Large);
            g[G.P(2, 0)] = new TerrainCell { Difficult = true };
            g[G.P(2, 1)] = new TerrainCell { Difficult = true };
            var r = Movement.Validate(g, ogre, G.Path((1, 0)), MoveMode.Walk);
            Assert.AreEqual(2, r.Cost);
        }

        [Test]
        public void StandUp_ShiftsOutOfSharedSpace()
        {
            var g = new BattleGrid(3, 3);
            var a = G.Hero("A", g, 1, 1);
            Assert.AreEqual(G.P(1, 1), Movement.StandUpPosition(g, a));
            var b = G.Hero("B", g, 1, 1);
            Assert.AreNotEqual(G.P(1, 1), Movement.StandUpPosition(g, a));
        }
    }

    // Ref: 02 §3 Forced Movement, Teleportation; DMG p. 44; Brief 04 §4 D3, D4.
    public class ForcedMovementTests
    {
        [Test]
        public void Push_EachStepFarther_Pull_EachStepCloser()
        {
            var g = new BattleGrid(10, 10);
            var a = G.Hero("A", g, 2, 2);
            var m = G.Foe("M", g, 3, 2);
            var src = g.SpaceOf(a);
            Assert.IsTrue(ForcedMovement.Validate(g, m, ForcedMoveKind.Push, src, 2, G.Path((4, 2), (5, 3))).Legal);
            Assert.IsFalse(ForcedMovement.Validate(g, m, ForcedMoveKind.Push, src, 2, G.Path((3, 3))).Legal);
            Assert.IsFalse(ForcedMovement.Validate(g, m, ForcedMoveKind.Push, src, 1, G.Path((4, 2), (5, 2))).Legal, "too far");
            g.Place(m, G.P(6, 2));
            Assert.IsTrue(ForcedMovement.Validate(g, m, ForcedMoveKind.Pull, src, 3, G.Path((5, 2), (4, 3))).Legal);
            Assert.IsFalse(ForcedMovement.Validate(g, m, ForcedMoveKind.Pull, src, 3, G.Path((6, 3))).Legal);
        }

        [Test]
        public void Slide_AnyDirection_IgnoresDifficult_NotThroughCreaturesOrWalls()
        {
            var g = new BattleGrid(6, 6);
            var a = G.Hero("A", g, 0, 0);
            var m = G.Foe("M", g, 2, 2);
            g[G.P(2, 3)] = new TerrainCell { Difficult = true };
            Assert.IsTrue(ForcedMovement.Validate(g, m, ForcedMoveKind.Slide, g.SpaceOf(a), 2, G.Path((2, 3), (1, 3))).Legal);
            G.Wall(g, 3, 2);
            Assert.IsFalse(ForcedMovement.Validate(g, m, ForcedMoveKind.Slide, g.SpaceOf(a), 1, G.Path((3, 2))).Legal);
            G.Hero("B", g, 2, 1);
            Assert.IsFalse(ForcedMovement.Validate(g, m, ForcedMoveKind.Slide, g.SpaceOf(a), 1, G.Path((2, 1))).Legal);
        }

        [Test]
        public void Restrained_CantBeMoved_ImmobilizedCan()
        {
            var g = new BattleGrid(6, 6);
            var a = G.Hero("A", g, 0, 0);
            var m = G.Foe("M", g, 1, 0);
            m.AddEffect(new Effect("Snare", "A", DurationKind.SaveEnds).With(Condition.Immobilized), "A");
            Assert.IsTrue(ForcedMovement.Validate(g, m, ForcedMoveKind.Push, g.SpaceOf(a), 1, G.Path((2, 0))).Legal);
            m.AddEffect(new Effect("Web", "A", DurationKind.SaveEnds).With(Condition.Restrained), "A");
            Assert.IsFalse(ForcedMovement.Validate(g, m, ForcedMoveKind.Push, g.SpaceOf(a), 1, G.Path((2, 0))).Legal);
        }

        [Test]
        public void Hindering_SaveStopsProneAtEdge()
        {
            var g = new BattleGrid(6, 3);
            var a = G.Hero("A", g, 0, 1);
            var m = G.Foe("M", g, 1, 1);
            g[G.P(3, 1)] = new TerrainCell { Hindering = true };
            var path = G.Path((2, 1), (3, 1));
            var r = ForcedMovement.Validate(g, m, ForcedMoveKind.Push, g.SpaceOf(a), 2, path);
            Assert.AreEqual(1, r.HinderingStepIndex);
            var end = ForcedMovement.Apply(g, m, r, path, new ScriptedRandomProvider(12));
            Assert.AreEqual(G.P(2, 1), end);
            Assert.IsTrue(m.Conditions.Has(Condition.Prone));

            g.Place(m, G.P(1, 1));
            m.SetProne(false);
            end = ForcedMovement.Apply(g, m, r, path, new ScriptedRandomProvider(4));
            Assert.AreEqual(G.P(3, 1), end, "failed save: in it goes");
            Assert.IsFalse(m.Conditions.Has(Condition.Prone));
        }

        [Test]
        public void Teleport_NeedsSightAndFreeSpace()
        {
            var g = new BattleGrid(8, 3);
            var a = G.Hero("A", g, 0, 1);
            Assert.IsTrue(Teleport.CanTeleport(g, a, a, G.P(6, 1), out _));
            G.Foe("M", g, 6, 1);
            Assert.IsFalse(Teleport.CanTeleport(g, a, a, G.P(6, 1), out _));
            for (int y = 0; y < 3; y++) G.Wall(g, 3, y);
            Assert.IsFalse(Teleport.CanTeleport(g, a, a, G.P(5, 1), out var why));
            StringAssert.Contains("line of sight", why);
            a.AddEffect(new Effect("Web", "M", DurationKind.SaveEnds).With(Condition.Restrained), "M");
            Assert.IsTrue(Teleport.CanTeleport(g, a, a, G.P(1, 0), out _), "restrained creatures can teleport");
        }
    }

    // Ref: 02 §5 Choosing Targets, Areas of Effect; 02 §6 Flanking, Cover, Concealment.
    public class TargetingTests
    {
        [Test]
        public void Reach()
        {
            var a = G.Hero("A");
            Assert.AreEqual(1, Targeting.MeleeWeaponReach(a, false));
            Assert.AreEqual(2, Targeting.MeleeWeaponReach(a, true));
            a.Reach = 2;
            Assert.AreEqual(3, Targeting.MeleeWeaponReach(a, true));
        }

        [Test]
        public void RangedWeapon_LongRange()
        {
            Assert.IsTrue(Targeting.RangedWeaponInRange(12, 10, 20, out var penalty));
            Assert.IsTrue(penalty);
            Assert.IsTrue(Targeting.RangedWeaponInRange(10, 10, 20, out penalty));
            Assert.IsFalse(penalty);
            Assert.IsFalse(Targeting.RangedWeaponInRange(21, 10, 20, out _));
        }

        [Test]
        public void CloseBurst_ExcludesUser_LargeUserMakesBiggerBurst()
        {
            var g = new BattleGrid(10, 10);
            var a = G.Hero("A", g, 4, 4);
            var near = G.Foe("Near", g, 5, 5);
            var far = G.Foe("Far", g, 7, 4);
            var area = Targeting.CloseBurst(g, a, 1);
            var hit = Targeting.CreaturesInArea(g, area.Squares(), g.SpaceOf(a), a);
            CollectionAssert.AreEquivalent(new[] { near }, hit);

            var ogre = G.Foe("Ogre", g, 0, 0, CreatureSize.Large);
            Assert.AreEqual(4, Targeting.CloseBurst(g, ogre, 1).Width);
        }

        [Test]
        public void Blast_AdjacentAndNotIncludingUser()
        {
            var g = new BattleGrid(10, 10);
            var a = G.Hero("A", g, 4, 4);
            Assert.IsTrue(Targeting.IsValidBlast(g, a, new GridRect(5, 3, 3, 3), 3));
            Assert.IsFalse(Targeting.IsValidBlast(g, a, new GridRect(4, 3, 3, 3), 3), "overlaps user");
            Assert.IsFalse(Targeting.IsValidBlast(g, a, new GridRect(6, 3, 3, 3), 3), "not adjacent");
        }

        [Test]
        public void AreaBurst_LineOfEffectFromOrigin()
        {
            var g = new BattleGrid(12, 12);
            var a = G.Hero("A", g, 0, 5);
            var m1 = G.Foe("M1", g, 6, 5);
            var m2 = G.Foe("M2", g, 8, 5);
            for (int y = 3; y <= 7; y++) G.Wall(g, 7, y);
            var origin = G.P(6, 6);
            Assert.IsTrue(Targeting.AreaOriginValid(g, a, origin, 10));
            var hit = Targeting.CreaturesInArea(g, Targeting.AreaBurst(origin, 2).Squares(), GridRect.Square(origin), a, true);
            CollectionAssert.AreEquivalent(new[] { m1 }, hit, "the wall shields M2");
        }

        [Test]
        public void Wall_Shape()
        {
            var g = new BattleGrid(10, 10);
            var a = G.Hero("A", g, 0, 0);
            Assert.IsTrue(Targeting.IsValidWall(g, a, G.Path((3, 3), (4, 3), (5, 3), (5, 4)), 4, 10, true, out _));
            Assert.IsFalse(Targeting.IsValidWall(g, a, G.Path((3, 3), (4, 4)), 2, 10, false, out _), "corners only");

            G.Foe("M", g, 4, 3);
            Assert.IsFalse(Targeting.IsValidWall(g, a, G.Path((3, 3), (4, 3)), 2, 10, true, out _), "solid wall on a creature");
        }

        [Test]
        public void Flanking_OppositeSidesOrCorners()
        {
            var g = new BattleGrid(6, 6);
            var m = G.Foe("M", g, 2, 2);
            var a = G.Hero("A", g, 1, 2);
            var b = G.Hero("B", g, 3, 2);
            Assert.IsTrue(Targeting.IsFlanking(g, a, m));
            g.Place(b, G.P(3, 3));
            Assert.IsFalse(Targeting.IsFlanking(g, a, m));
            g.Place(a, G.P(1, 1));
            Assert.IsTrue(Targeting.IsFlanking(g, a, m), "corners");
            b.AddEffect(new Effect("Stun", "M", DurationKind.SaveEnds).With(Condition.Stunned), "M");
            Assert.IsFalse(Targeting.IsFlanking(g, a, m), "an ally who can't act doesn't flank");
        }

        [Test]
        public void Flanking_LargeEnemy()
        {
            var g = new BattleGrid(6, 6);
            var ogre = G.Foe("Ogre", g, 2, 2, CreatureSize.Large);
            var a = G.Hero("A", g, 1, 2);
            var b = G.Hero("B", g, 4, 3);
            Assert.IsTrue(Targeting.IsFlanking(g, a, ogre));
        }

        [Test]
        public void Cover_AroundCorner_Partial_BehindEnemy_Ranged()
        {
            var g = new BattleGrid(8, 8);
            var a = G.Hero("A", g, 0, 0);
            var m = G.Foe("M", g, 4, 0);
            Assert.AreEqual(CoverLevel.None, Targeting.Cover(g, a, g.SpaceOf(a), m, AttackKind.Ranged));
            G.Foe("Shield", g, 2, 0);
            Assert.AreEqual(CoverLevel.Partial, Targeting.Cover(g, a, g.SpaceOf(a), m, AttackKind.Ranged));
            Assert.AreEqual(CoverLevel.None, Targeting.Cover(g, a, g.SpaceOf(a), m, AttackKind.Close), "creatures don't cover vs close");
        }

        [Test]
        public void Cover_AllyNeverCoversEnemy()
        {
            var g = new BattleGrid(8, 8);
            var a = G.Hero("A", g, 0, 0);
            var m = G.Foe("M", g, 4, 0);
            G.Hero("B", g, 2, 0);
            Assert.AreEqual(CoverLevel.None, Targeting.Cover(g, a, g.SpaceOf(a), m, AttackKind.Ranged));
        }

        [Test]
        public void Cover_WallCorner()
        {
            var g = new BattleGrid(8, 8);
            var a = G.Hero("A", g, 0, 0);
            var m = G.Foe("M", g, 3, 3);
            g[G.P(2, 3)] = new TerrainCell { CoverTerrain = true };
            Assert.AreEqual(CoverLevel.Partial, Targeting.Cover(g, a, g.SpaceOf(a), m, AttackKind.Ranged));
        }

        [Test]
        public void Concealment_FromObscuredSquares()
        {
            var g = new BattleGrid(6, 6);
            var a = G.Hero("A", g, 0, 0);
            var m = G.Foe("M", g, 3, 0);
            g[G.P(3, 0)] = new TerrainCell { Obscured = Obscurement.Light };
            Assert.AreEqual(ConcealmentLevel.Partial, Targeting.Concealment(g, a, m, AttackKind.Ranged));
            g[G.P(3, 0)] = new TerrainCell { Obscured = Obscurement.Heavy };
            Assert.AreEqual(ConcealmentLevel.Total, Targeting.Concealment(g, a, m, AttackKind.Ranged));
            g.Place(m, G.P(1, 0));
            g[G.P(1, 0)] = new TerrainCell { Obscured = Obscurement.Heavy };
            Assert.AreEqual(ConcealmentLevel.Partial, Targeting.Concealment(g, a, m, AttackKind.Melee), "adjacent");
            Assert.AreEqual(ConcealmentLevel.None, Targeting.Concealment(g, a, m, AttackKind.Area));
        }

        [Test]
        public void AttackContext_FlankAndCover()
        {
            var g = new BattleGrid(8, 8);
            var m = G.Foe("M", g, 2, 2);
            var a = G.Hero("A", g, 1, 2);
            G.Hero("B", g, 3, 2);
            Assert.AreEqual(2, AttackContext.Build(g, a, m, AttackKind.Melee).Total);
            a.SetProne(true);
            Assert.AreEqual(0, AttackContext.Build(g, a, m, AttackKind.Melee).Total, "prone −2 cancels the flank");
        }

        [Test]
        public void RangedAttack_ProvokesFromAdjacentEnemies()
        {
            var g = new BattleGrid(6, 6);
            var a = G.Hero("A", g, 1, 1);
            var m = G.Foe("M", g, 2, 2);
            G.Foe("Far", g, 5, 5);
            CollectionAssert.AreEquivalent(new[] { m }, Movement.ProvokedByRangedOrArea(g, a));
        }
    }

    // Ref: 02 §9 Charge, Run; 10_runtime/01 Each Turn step 2a; Brief 03 action economy.
    public class EncounterMovementTests
    {
        private static Encounter Setup(out Combatant a, out Combatant m, BattleGrid g)
        {
            a = G.Hero("A", g, 0, 2);
            a.InitiativeModifier = 10;
            m = G.Foe("M", g, 1, 2);
            var e = new Encounter(new[] { a, m }, new ScriptedRandomProvider(10, 10)) { Grid = g };
            e.Start();
            e.BeginTurn();
            return e;
        }

        [Test]
        public void Move_SpendsMoveAction_OpportunityAttackCanStopIt()
        {
            var g = new BattleGrid(8, 8);
            var e = Setup(out var a, out var m, g);
            var r = e.Move(G.Path((0, 3), (0, 4), (0, 5)), MoveMode.Walk, opportunityAttack: oa => true);
            Assert.IsTrue(r.Legal);
            Assert.IsTrue(r.Stopped);
            Assert.AreEqual(G.P(0, 2), g.PositionOf(a));
            Assert.IsTrue(m.OpportunityActionUsedThisTurn);
            Assert.IsFalse(e.TakeAction(ActionType.Move) && e.TakeAction(ActionType.Move), "move action was spent");
        }

        [Test]
        public void Run_AddsRunningEffect()
        {
            var g = new BattleGrid(10, 10);
            var e = Setup(out var a, out var m, g);
            e.Move(G.Path((0, 3), (0, 4)), MoveMode.Run);
            Assert.AreEqual(-5, a.AttackRollModifier());
            Assert.IsTrue(a.GrantsCombatAdvantage(false));
        }

        [Test]
        public void DoubleMove_AddsSpeeds()
        {
            var g = new BattleGrid(20, 20);
            var e = Setup(out var a, out var m, g);
            a.Speed = 2;
            var path = G.Path((0, 3), (0, 4), (0, 5), (0, 6));
            Assert.IsFalse(e.Move(path, MoveMode.Walk).Legal);
            Assert.IsTrue(e.Move(path, MoveMode.Walk, doubleMove: true).Legal);
            Assert.IsFalse(e.TakeAction(ActionType.Minor) && e.TakeAction(ActionType.Minor), "one minor left at most");
        }

        [Test]
        public void Charge_OnlyFreeActionsAfter()
        {
            var g = new BattleGrid(10, 10);
            var a = G.Hero("A", g, 0, 0);
            a.InitiativeModifier = 10;
            var m = G.Foe("M", g, 5, 0);
            var e = new Encounter(new[] { a, m }, new ScriptedRandomProvider(10, 10)) { Grid = g };
            e.Start();
            e.BeginTurn();
            Assert.IsTrue(e.Move(G.Path((1, 0), (2, 0), (3, 0), (4, 0)), MoveMode.Charge, m).Legal);
            Assert.IsFalse(e.TakeAction(ActionType.Minor));
            Assert.IsFalse(e.SpendActionPoint(ActionType.Standard));
            Assert.IsTrue(e.TakeAction(ActionType.Free));
        }

        [Test]
        public void StandUp_EndsProne()
        {
            var g = new BattleGrid(6, 6);
            var e = Setup(out var a, out var m, g);
            a.SetProne(true);
            Assert.IsTrue(e.StandUp());
            Assert.IsFalse(a.Conditions.Has(Condition.Prone));
        }
    }
}
