using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using DnD4e.Core.Combat;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Content
{
    /// <summary>One power as printed in the corpus: its heading, its header line and its labelled lines.</summary>
    public sealed class CorpusPower
    {
        public string Heading { get; set; }
        public string Name { get; set; }
        /// <summary>"Fighter", "Warlock", "Dragonborn"...</summary>
        public string Owner { get; set; }
        /// <summary>The warlock pact in "Warlock (Star) Attack 1", if any.</summary>
        public string Subtype { get; set; }
        /// <summary>Attack, Utility, Feature, Cantrip, Racial Attack, Racial Utility, Racial Power.</summary>
        public string KindLabel { get; set; }
        public int Level { get; set; }
        public string HeaderLine { get; set; }
        public List<KeyValuePair<string, string>> Entries { get; } = new List<KeyValuePair<string, string>>();

        public string OwnerId => PowerImport.Slug(Owner);
    }

    /// <summary>
    /// Reads powers from the corpus Markdown and turns them into <see cref="PowerDefinition"/>s (Brief 07 Tooling).
    /// The header (usage, keywords, action, range, target, attack) is always read from the corpus; Hit, Miss and Effect
    /// lines are turned into steps when every clause matches a known pattern. Anything else is reported as a gap and
    /// lands in <see cref="PowerDefinition.Unsupported"/>, so a power is never half-modelled without saying so.
    /// The rules for reading the format: 00_SYSTEM_INDEX.md (power block layout used throughout the corpus).
    /// </summary>
    public static partial class PowerImport
    {
        private const RegexOptions I = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static readonly Regex HeadingPattern = new Regex(
            @"^#{4,6} (?<name>.+?) — (?<owner>.+?)(?: \((?<sub>\w+)\))? (?<kind>Racial Attack|Racial Utility|Racial Power|Attack|Utility|Feature|Cantrip)(?: (?<level>\d+))? \((?<src>[^)]+)\)$",
            RegexOptions.CultureInvariant);

        private static readonly Regex EntryPattern = new Regex(@"^- \*\*(?<label>[^*]+?):\*\* ?(?<text>.*)$", RegexOptions.CultureInvariant);

        /// <summary>Every power block in a corpus file.</summary>
        public static List<CorpusPower> ReadBlocks(IEnumerable<string> lines)
        {
            var result = new List<CorpusPower>();
            CorpusPower current = null;
            foreach (var raw in lines)
            {
                var line = raw.TrimEnd();
                var h = HeadingPattern.Match(line);
                if (h.Success)
                {
                    current = new CorpusPower
                    {
                        Heading = line.TrimStart('#').Trim(),
                        Name = h.Groups["name"].Value,
                        Owner = h.Groups["owner"].Value,
                        Subtype = h.Groups["sub"].Success ? h.Groups["sub"].Value : null,
                        KindLabel = h.Groups["kind"].Value,
                        Level = h.Groups["level"].Success ? int.Parse(h.Groups["level"].Value, CultureInfo.InvariantCulture) : 0,
                    };
                    result.Add(current);
                    continue;
                }
                if (current == null) continue;
                if (line.StartsWith("#", StringComparison.Ordinal)) { current = null; continue; }
                if (line.Length == 0 || line.StartsWith("_Flavor", StringComparison.Ordinal) || line.StartsWith(">", StringComparison.Ordinal)) continue;
                if (current.HeaderLine == null && line.StartsWith("`", StringComparison.Ordinal)) { current.HeaderLine = line; continue; }
                var e = EntryPattern.Match(line);
                if (e.Success)
                    current.Entries.Add(new KeyValuePair<string, string>(e.Groups["label"].Value.Trim(), e.Groups["text"].Value.Trim()));
                else if (current.Entries.Count > 0 && char.IsWhiteSpace(raw[0]))
                {
                    var last = current.Entries[current.Entries.Count - 1];
                    current.Entries[current.Entries.Count - 1] = new KeyValuePair<string, string>(last.Key, last.Value + " " + line.Trim().TrimStart('-').Trim());
                }
                else if (current.HeaderLine != null && current.Entries.Count == 0 && !line.StartsWith("-", StringComparison.Ordinal))
                {
                    current.HeaderLine += " " + line;
                }
            }
            return result;
        }

        public static string Slug(string s) =>
            Regex.Replace(s.ToLowerInvariant().Replace("'", "").Replace(":", ""), "[^a-z0-9]+", "-").Trim('-');

        /// <summary>The content id for a corpus power: owner-name, without a "Channel Divinity:" prefix.</summary>
        public static string IdFor(CorpusPower p)
        {
            string name = p.Name.StartsWith("Channel Divinity: ", StringComparison.Ordinal) ? p.Name.Substring("Channel Divinity: ".Length) : p.Name;
            return $"{p.OwnerId}-{Slug(name)}";
        }

        public static PowerKind KindOf(CorpusPower p)
        {
            switch (p.KindLabel)
            {
                case "Attack": return PowerKind.Attack;
                case "Utility": return PowerKind.Utility;
                case "Feature": return PowerKind.Feature;
                default: return p.KindLabel.StartsWith("Racial", StringComparison.Ordinal) ? PowerKind.Racial : PowerKind.Utility;
            }
        }

        /// <summary>Converts a corpus power. Gaps (what couldn't be read into steps) go into <c>gaps</c>.</summary>
        public static PowerDefinition Convert(CorpusPower p, string file, List<string> gaps)
        {
            var def = new PowerDefinition
            {
                Id = IdFor(p),
                Name = p.Name,
                Owner = p.OwnerId,
                Kind = KindOf(p),
                Level = p.Level,
                Source = new SourceRef { File = file, Heading = p.Heading },
                ChannelDivinity = p.Name.StartsWith("Channel Divinity: ", StringComparison.Ordinal),
            };
            def.Text.Add(Clean(p.HeaderLine ?? ""));
            foreach (var e in p.Entries) def.Text.Add($"{e.Key}: {e.Value}");
            ReadHeader(p.HeaderLine ?? "", def, gaps);
            ReadEntries(p, def, gaps);
            // "Encounter (Special)": the Special line must say how often (healing word: twice per encounter, once per round).
            if (Regex.IsMatch(p.HeaderLine ?? "", @"\(Special\)") && def.UsesPerEncounter == 0 && def.UsesAbility == null && !def.OncePerTurn)
                gaps.Add("special usage limits");
            return def;
        }

        private static string Clean(string s) => s.Replace("`", "").Trim();

        // ------------------------------------------------------------------ header

        private static void ReadHeader(string header, PowerDefinition def, List<string> gaps)
        {
            var parts = Clean(header).Split('·').Select(x => x.Trim()).ToArray();
            if (parts.Length < 3)
            {
                gaps.Add($"header: '{header}'");
                return;
            }
            var usage = Regex.Match(parts[0], @"^(?<u>At-Will|Encounter|Daily)(?<special> \(Special\))?(?: ✦ (?<k>.+))?$", I);
            if (!usage.Success) gaps.Add($"usage: '{parts[0]}'");
            else
            {
                def.Usage = usage.Groups["u"].Value.Equals("At-Will", StringComparison.OrdinalIgnoreCase) ? PowerUsage.AtWill
                    : usage.Groups["u"].Value.Equals("Encounter", StringComparison.OrdinalIgnoreCase) ? PowerUsage.Encounter : PowerUsage.Daily;

                if (usage.Groups["k"].Success)
                    foreach (var k in usage.Groups["k"].Value.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0))
                    {
                        if (k == "Varies") def.ChooseAtCreation = true;
                        else def.Keywords.Add(k);
                    }
            }
            if (!Actions.TryGetValue(parts[1], out var action)) gaps.Add($"action: '{parts[1]}'");
            else def.Action = action;
            def.Range = ReadRange(string.Join(" ", parts.Skip(2)), gaps);
            if (def.Range.Kind == RangeKind.Personal) def.Target = new TargetDefinition { Kind = TargetKind.Self };
        }

        private static readonly Dictionary<string, PowerAction> Actions = new Dictionary<string, PowerAction>(StringComparer.OrdinalIgnoreCase)
        {
            ["Standard Action"] = PowerAction.Standard,
            ["Move Action"] = PowerAction.Move,
            ["Minor Action"] = PowerAction.Minor,
            ["Free Action"] = PowerAction.Free,
            ["Immediate Interrupt"] = PowerAction.ImmediateInterrupt,
            ["Immediate Reaction"] = PowerAction.ImmediateReaction,
            ["Opportunity Action"] = PowerAction.Opportunity,
            ["No Action"] = PowerAction.NoAction,
        };

        private static readonly Dictionary<string, RequirementKind> Requirements = new Dictionary<string, RequirementKind>(StringComparer.OrdinalIgnoreCase)
        {
            ["You must be using a shield"] = RequirementKind.UsingShield,
            ["You must be wielding a light blade"] = RequirementKind.LightBlade,
            ["You must be wielding a crossbow, a light blade, or a sling"] = RequirementKind.CrossbowLightBladeOrSling,
            ["You must be wielding a crossbow, a light thrown weapon, or a sling"] = RequirementKind.CrossbowLightThrownOrSling,
            ["You must be wielding two melee weapons"] = RequirementKind.TwoMeleeWeapons,
            ["You must be wielding two melee weapons or a ranged weapon"] = RequirementKind.TwoMeleeWeaponsOrRanged,
            ["You must be wielding a ranged weapon"] = RequirementKind.RangedWeapon,
            ["You must be hidden"] = RequirementKind.Hidden,
        };

        private static RangeDefinition ReadRange(string text, List<string> gaps)
        {
            Match m;
            string t = text.Trim();
            if (t.Equals("Personal", StringComparison.OrdinalIgnoreCase)) return new RangeDefinition { Kind = RangeKind.Personal };
            if (t.Equals("Melee weapon", StringComparison.OrdinalIgnoreCase)) return new RangeDefinition { Kind = RangeKind.MeleeWeapon };
            if (t.Equals("Ranged weapon", StringComparison.OrdinalIgnoreCase)) return new RangeDefinition { Kind = RangeKind.RangedWeapon };
            if (t.Equals("Melee or Ranged weapon", StringComparison.OrdinalIgnoreCase)) return new RangeDefinition { Kind = RangeKind.MeleeOrRangedWeapon };
            if (t.Equals("Melee touch", StringComparison.OrdinalIgnoreCase)) return new RangeDefinition { Kind = RangeKind.MeleeTouch };
            if (t.Equals("Ranged sight", StringComparison.OrdinalIgnoreCase)) return new RangeDefinition { Kind = RangeKind.RangedSight };
            if ((m = Regex.Match(t, @"^Melee (\d+)$", I)).Success) return new RangeDefinition { Kind = RangeKind.Melee, Distance = Int(m.Groups[1]) };
            if ((m = Regex.Match(t, @"^Ranged (\d+)$", I)).Success) return new RangeDefinition { Kind = RangeKind.Ranged, Distance = Int(m.Groups[1]) };
            // Sizes that grow at 11th and 21st level are printed in parentheses; heroes are 1st level for now (Brief 07 D1).
            if ((m = Regex.Match(t, @"^Close (burst|blast) (\d+)(?: \([^)]*\))?$", I)).Success)
                return new RangeDefinition { Kind = m.Groups[1].Value.Equals("burst", StringComparison.OrdinalIgnoreCase) ? RangeKind.CloseBurst : RangeKind.CloseBlast, Size = Int(m.Groups[2]) };
            if ((m = Regex.Match(t, @"^Area burst (\d+) within (\d+)(?: squares)?$", I)).Success)
                return new RangeDefinition { Kind = RangeKind.AreaBurst, Size = Int(m.Groups[1]), Distance = Int(m.Groups[2]) };
            if ((m = Regex.Match(t, @"^Area 1 square within (\d+)(?: squares)?$", I)).Success)
                return new RangeDefinition { Kind = RangeKind.AreaBurst, Size = 0, Distance = Int(m.Groups[1]) };
            if ((m = Regex.Match(t, @"^Area wall (\d+) within (\d+)(?: squares)?$", I)).Success)
                return new RangeDefinition { Kind = RangeKind.AreaWall, Size = Int(m.Groups[1]), Distance = Int(m.Groups[2]) };
            gaps.Add($"range: '{text}'");
            return new RangeDefinition();
        }

        private static int Int(Group g) => int.Parse(g.Value, CultureInfo.InvariantCulture);

        // ------------------------------------------------------------------ entries

        /// <summary>The invoker's covenant lines are printed inline ("... Covenant of Wrath: The number of squares ...");
        /// each becomes a line of its own, labelled with the covenant, like a pact line. Ref: invoker.md power entries.</summary>
        private static IEnumerable<KeyValuePair<string, string>> SplitCovenantLines(IEnumerable<KeyValuePair<string, string>> entries)
        {
            foreach (var kv in entries)
            {
                var m = Regex.Match(kv.Value, @"^(?<a>.*?)\s*\b(?<c>Covenant of (?:Preservation|Wrath)): (?<b>.*)$", RegexOptions.Singleline);
                if (!m.Success || kv.Key.StartsWith("Covenant", StringComparison.Ordinal)) { yield return kv; continue; }
                if (m.Groups["a"].Value.Trim().Length > 0) yield return new KeyValuePair<string, string>(kv.Key, m.Groups["a"].Value.Trim());
                yield return new KeyValuePair<string, string>(m.Groups["c"].Value, m.Groups["b"].Value.Trim());
            }
        }

        private static void ReadEntries(CorpusPower p, PowerDefinition def, List<string> gaps)
        {
            SecondaryAttackDefinition sec = null;
            foreach (var kv in SplitCovenantLines(p.Entries))
            {
                string label = kv.Key, text = kv.Value;
                // A secondary attack's own lines: everything from its first "Secondary ..." line on (02 §5 power format).
                if (label.StartsWith("Secondary", StringComparison.Ordinal))
                {
                    sec = sec ?? (def.Secondary = new SecondaryAttackDefinition());
                    if (label == "Secondary Target") ReadSecondaryTarget(text, sec, gaps);
                    else if (label == "Secondary Attack") ReadSecondaryAttackLine(text, sec, gaps);
                    else gaps.Add($"{label.ToLowerInvariant()} rider");
                    continue;
                }
                if (sec != null)
                {
                    switch (label)
                    {
                        case "Attack": sec.Attack = ReadAttack(text, gaps); continue;
                        case "Hit": sec.Hit.AddRange(ReadSteps("secondary hit", text, def, gaps)); continue;
                        case "Miss":
                            // Radiant pulse: "Half damage, and no secondary attack" is the primary attack's miss (listed last).
                            var noSecondary = Regex.Match(text.Trim(), @"^(?<m>.*?),? and no secondary attack\.?$", I);
                            if (noSecondary.Success) def.Miss.AddRange(ReadSteps("miss", noSecondary.Groups["m"].Value + ".", def, gaps));
                            else sec.Miss.AddRange(ReadSteps("secondary miss", text, def, gaps));
                            continue;
                        case "Effect": sec.Effect.AddRange(ReadSteps("secondary effect", text, def, gaps)); continue;
                    }
                    // A class-feature line inside the secondary attack's lines changes the secondary attack (rogue's luck).
                    if (RiderFeatures.ContainsKey(label) && ReadFeatureRider(label, text, def, sec.Attack, sec.Hit)) continue;
                }
                switch (label)
                {
                    case "Target":
                    case "Targets":
                    case "Primary Target":
                        def.Target = ReadTarget(text, gaps);
                        break;
                    case "Attack":
                    case "Primary Attack":
                        // Fox's cunning: the attack is a basic attack, after an optional shift (ranger.md PHB p. 105).
                        var basic = Regex.Match(text.Trim(), @"^You can shift (?<n>\d+) squares?, then make a basic attack against the enemy\.?$", I);
                        if (basic.Success)
                        {
                            def.Effect.Add(new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.User, Distance = Int(basic.Groups["n"]), Optional = true });
                            def.Effect.Add(new EffectStep { Kind = StepKind.BasicAttack, Applies = StepTarget.Target });
                            break;
                        }
                        if (ReadAttackSpecial(text, def) || ReadDispelAttack(text, def)) break;
                        def.Attack = ReadAttack(text, gaps);
                        break;
                    case "Hit":
                        def.Hit.AddRange(ReadSteps("hit", text, def, gaps));
                        break;
                    case "Miss":
                        def.Miss.AddRange(ReadSteps("miss", text, def, gaps));
                        break;
                    case "Effect":
                        if (ReadZone(text, def, gaps) || ReadManeuverEffect(text, def)) break;
                        var whole = WholeEffect(text);
                        if (whole != null) def.Effect.Add(whole);
                        else def.Effect.AddRange(ReadSteps("effect", text, def, gaps));
                        break;
                    case "Requirement":
                        if (Requirements.TryGetValue(text.TrimEnd('.'), out var req)) def.Requirement = req;
                        else gaps.Add($"requirement: '{text}'");
                        break;
                    case "Scaling":
                        ReadScaling(text, def);
                        break;
                    case "Weapon":
                        if (!ReadWeaponRider(text, def, gaps)) gaps.Add("weapon rider");
                        break;
                    case "Level 11":
                    case "Level 21":
                        ReadLevelLine(label == "Level 11" ? 11 : 21, text, def, gaps);
                        break;
                    case "Special":
                        ReadSpecial(text, def, gaps);
                        break;
                    case "Trigger":
                        if (TriggerTexts.TryGetValue(text.Trim().TrimEnd('.'), out var trig))
                        {
                            def.Trigger = trig;
                            // A personal power triggered by something "within N squares of you" answers within that range
                            // (preserver's rebuke, PHB2 p. 102).
                            var within = Regex.Match(text, @"within (\d+) squares", I);
                            if (within.Success && def.Range != null && def.Range.Kind == RangeKind.Personal)
                                def.Range = new RangeDefinition { Kind = RangeKind.CloseBurst, Size = Int(within.Groups[1]) };
                        }
                        else gaps.Add($"trigger: '{text}'");
                        break;
                    case "Prerequisite":
                    {
                        var pm = Regex.Match(text.Trim(), @"^You must be trained in (\w+)\.?$");
                        if (pm.Success) def.RequiresTrained = pm.Groups[1].Value.ToLowerInvariant();
                        else gaps.Add($"prerequisite: '{text}'");
                        break;
                    }
                    default:
                        if (label.StartsWith("Sustain", StringComparison.Ordinal))
                        {
                            if (!ReadSustain(label, text, def, gaps)) gaps.Add("sustain");
                        }
                        else if (!ReadFeatureRider(label, text, def)) gaps.Add($"{label.ToLowerInvariant()} rider");
                        break;
                }
            }
            // A conjuration with no attack and no Target line affects squares, not creatures (guardian of faith).
            if (def.Attack == null && def.Effect.Any(s => s.Kind == StepKind.Zone)
                && !p.Entries.Any(e => e.Key == "Target" || e.Key == "Targets"))
                def.Target = new TargetDefinition { Kind = TargetKind.None };
            // The chosen damage type of dragon breath ("Varies") goes on its damage steps.
            if (def.ChooseAtCreation && def.DamageTypeOptions.Count > 0)
                foreach (var s in def.Hit.Concat(def.Miss).Concat(def.Effect).Where(s => s.Kind == StepKind.Damage)) s.ChosenType = true;
            if (def.Attack == null && def.Kind != PowerKind.Feature && def.Effect.Count == 0 && def.Hit.Count == 0 && def.Maneuver == null)
                gaps.Add("no attack or effect read");
            // "Make a secondary attack against the target": the primary target again (sudden strike).
            if (def.Secondary != null && p.Entries.Any(e => Regex.IsMatch(e.Value, @"secondary attack against the target\b", I)))
                def.Secondary.SameTarget = true;
            bool makesSecondary = def.Hit.Concat(def.Miss).Concat(def.Effect).Any(s => s.Kind == StepKind.SecondaryAttack)
                                  || def.Effect.Any(s => s.Kind == StepKind.Zone && s.Zone.SustainSecondaryAttack); // hunger of hadar: made when sustained
            if (makesSecondary && def.Secondary?.Attack == null) gaps.Add("secondary attack not read");
            if (def.Secondary != null && !makesSecondary) gaps.Add("secondary attack never made");
        }

        /// <summary>
        /// "Weapon: If you're wielding an axe, a hammer, or a mace, you gain a bonus to the damage roll equal to your
        /// Constitution modifier" and its relatives (fighter.md level 3 powers): a bonus to the attack roll, to the damage roll,
        /// or an effect on the Hit line, when the weapon is in one of the named groups.
        /// </summary>
        private static List<string> WeaponGroupList(string text) =>
            Regex.Split(text, @",\s*(?:or\s+)?|\s+or\s+")
                .Select(x => Regex.Replace(x.Trim(), @"^(?:an?|the)\s+", "", I)).Where(x => x.Length > 0)
                .Select(x => char.ToUpperInvariant(x[0]) + x.Substring(1).ToLowerInvariant()).ToList();

        private static bool ReadWeaponRider(string text, PowerDefinition def, List<string> gaps)
        {
            // Rain of blows: a third attack with the right weapon and enough Dexterity.
            var third = Regex.Match(text.Trim().TrimEnd('.'), $@"^If you['’]re wielding (?<g>.+?) and have (?<a>{AbilityWord}) (?<n>\d+) or higher, make the attack a third time against either the target or a different creature$", I);
            if (third.Success)
            {
                if (def.Attack == null) return false;
                def.Attack.ExtraAttack = new ExtraAttackRule { Groups = WeaponGroupList(third.Groups["g"].Value), Ability = ParseAbility(third.Groups["a"].Value), MinScore = Int(third.Groups["n"]) };
                return true;
            }
            var m = Regex.Match(text.Trim().TrimEnd('.'), @"^If you['’]re wielding (?<g>.+?), (?<rest>(?:you|the target) .+)$", I);
            if (!m.Success) return false;
            var groups = WeaponGroupList(m.Groups["g"].Value);
            string rest = m.Groups["rest"].Value;
            Match r;
            if ((r = Regex.Match(rest, $@"^you gain a bonus to the attack roll equal to (?<half>one-half )?your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                if (def.Attack == null) return false;
                def.Attack.ConditionalBonus = new ConditionalAttackBonus { Groups = groups, Ability = ParseAbility(r.Groups["a"].Value), Half = r.Groups["half"].Success };
                return true;
            }
            var inner = ReadClause(rest);
            if (inner == null) return false;
            def.Hit.Add(new EffectStep { Kind = StepKind.Conditional, When = StepCondition.WieldingWeaponGroup, Groups = groups, Steps = inner });
            return true;
        }

        private static void ReadSecondaryTarget(string text, SecondaryAttackDefinition sec, List<string> gaps)
        {
            string t = text.TrimEnd('.').Trim();
            if (Regex.IsMatch(t, @"^Each creature within the zone$", I))
            {
                sec.Target = new TargetDefinition { Kind = TargetKind.EachCreature };
                sec.InZone = true;
                return;
            }
            if (Regex.IsMatch(t, @"^One enemy$", I))
            {
                sec.Target = new TargetDefinition { Kind = TargetKind.Enemy, Count = 1 };
                return;
            }
            if (Regex.IsMatch(t, @"^Each enemy adjacent to the primary target$", I))
            {
                sec.Target = new TargetDefinition { Kind = TargetKind.EachEnemy };
                sec.BurstOnPrimary = 1;
                sec.OtherThanPrimary = true;
                return;
            }
            var m = Regex.Match(t, @"^(?<k>One creature|Each creature in the burst|Each enemy in the burst) other than the primary target$", I);
            if (!m.Success)
            {
                gaps.Add($"secondary target: '{text}'");
                return;
            }
            string k = m.Groups["k"].Value.ToLowerInvariant();
            sec.Target = new TargetDefinition { Kind = k.StartsWith("one") ? TargetKind.Creature : k.StartsWith("each enemy") ? TargetKind.EachEnemy : TargetKind.EachCreature };
            sec.OtherThanPrimary = true;
        }

        /// <summary>"Strength + 2 vs. AC", "Area burst 1 centered on the primary target", or both joined by "; ".</summary>
        private static void ReadSecondaryAttackLine(string text, SecondaryAttackDefinition sec, List<string> gaps)
        {
            foreach (var part in text.Split(';').Select(x => x.Trim().TrimEnd('.')).Where(x => x.Length > 0))
            {
                var m = Regex.Match(part, @"^Area burst (?<n>\d+) centered on the primary target$", I);
                if (m.Success) sec.BurstOnPrimary = Int(m.Groups["n"]);
                else sec.Attack = ReadAttack(part, gaps);
            }
        }

        /// <summary>The options of knack for success (01a_races.md "Knack for Success").</summary>
        private static EffectStep ReadOption(string s)
        {
            s = s.Trim().TrimEnd('.');
            Match m;
            if (Regex.IsMatch(s, @"^The target makes a saving throw$", I))
                return new EffectStep { Kind = StepKind.SavingThrow, Applies = StepTarget.Target };
            if ((m = Regex.Match(s, @"^The target shifts up to (?<n>\d+) squares as a free action$", I)).Success)
                return new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.Target, Distance = Int(m.Groups["n"]) };
            if ((m = Regex.Match(s, @"^The target gains a \+(?<n>\d+) power bonus to his or her next attack roll made before the end of his or her next turn$", I)).Success)
                return new EffectStep { Kind = StepKind.AttackModifier, Applies = StepTarget.Target, Amount = Int(m.Groups["n"]), PowerBonus = true,
                    NextAttackOnly = true, Duration = DurationKind.EndOfNextTurn, TargetsTurn = true };
            return null;
        }

        /// <summary>Trigger lines of the imported powers (Brief 08 step 4): 01a_races.md, ranger.md "Fox's Cunning".</summary>
        private static readonly Dictionary<string, TriggerKind> TriggerTexts = new Dictionary<string, TriggerKind>(StringComparer.OrdinalIgnoreCase)
        {
            ["An enemy within 10 squares of you hits you"] = TriggerKind.EnemyHitsYouWithin,
            ["An enemy within 5 squares of you hits you"] = TriggerKind.EnemyHitsYouWithin,
            ["An enemy within 10 squares of you hits your ally"] = TriggerKind.AllyHitByAttack,
            ["You make an attack roll and dislike the result"] = TriggerKind.OwnAttackRoll,
            ["You are hit by an attack"] = TriggerKind.HitByAttack,
            ["You are hidden and lose cover or concealment against an opponent"] = TriggerKind.HiddenLosesCover,
            ["You miss with an attack or fail a saving throw"] = TriggerKind.MissOrFailedSave,
            ["An enemy makes a melee attack against you"] = TriggerKind.EnemyMeleeAttacksYou,
            ["An enemy misses you with a melee attack"] = TriggerKind.MissedByMeleeAttack,
            ["An enemy damages you with a melee attack"] = TriggerKind.DamagedByMeleeAttack,
            ["An enemy moves adjacent to you"] = TriggerKind.EnemyEntersAdjacent,
            ["A creature hits your ally with a melee or a ranged attack"] = TriggerKind.AllyHitByAttack,
            ["You or an adjacent ally takes damage"] = TriggerKind.YouOrAdjacentAllyTakesDamage,
            ["An ally within range scores a critical hit"] = TriggerKind.AllyScoresCriticalHit,
            ["An enemy attacks you and has combat advantage against you"] = TriggerKind.AttackedWithCombatAdvantage,
            ["You are hit by an attack against your Will defense"] = TriggerKind.HitByWillAttack,
            ["An adjacent ally is hit by a melee or a ranged attack"] = TriggerKind.AdjacentAllyHitByMeleeOrRanged,
            ["An ally in range is hit by an attack"] = TriggerKind.AllyInRangeHit,
            ["You are targeted by a close attack or an area attack"] = TriggerKind.TargetedByCloseOrAreaAttack,
            ["You or an ally is attacked by a creature"] = TriggerKind.YouOrAllyAttacked,
            ["An ally charges"] = TriggerKind.AllyCharges,
            ["You make a roll you dislike"] = TriggerKind.OwnAttackRoll,
        };

        private static TargetDefinition ReadTarget(string text, List<string> gaps)
        {
            string t = text.TrimEnd('.').Trim();
            if (Regex.IsMatch(t, @"^One creature(?: in (?:the )?burst)?$", I)) return new TargetDefinition { Kind = TargetKind.Creature, Count = 1 };
            // Objects aren't on the battle map yet, so "one creature or object" can only target a creature.
            if (Regex.IsMatch(t, @"^One creature or object$", I)) return new TargetDefinition { Kind = TargetKind.Creature, Count = 1 };
            var size = Regex.Match(t, @"^One creature of size (?<s>Tiny|Small|Medium|Large|Huge|Gargantuan) or smaller$", I);
            if (size.Success)
                return new TargetDefinition { Kind = TargetKind.Creature, Count = 1, MaxSize = (CreatureSize)Enum.Parse(typeof(CreatureSize), size.Groups["s"].Value, true) };
            if (Regex.IsMatch(t, @"^One or two creatures$", I)) return new TargetDefinition { Kind = TargetKind.Creature, Count = 2 };
            var apart = Regex.Match(t, @"^One creature, or two creatures no more than (?<n>\d+) squares apart from each other$", I);
            if (apart.Success) return new TargetDefinition { Kind = TargetKind.Creature, Count = 2, WithinEachOther = Int(apart.Groups["n"]) };
            if (Regex.IsMatch(t, @"^One, two, or three creatures$", I)) return new TargetDefinition { Kind = TargetKind.Creature, Count = 3 };
            if (Regex.IsMatch(t, @"^One adjacent enemy$", I)) return new TargetDefinition { Kind = TargetKind.Enemy, Count = 1 };
            if (Regex.IsMatch(t, @"^One (?:willing )?(?:adjacent )?ally$", I)) return new TargetDefinition { Kind = TargetKind.Ally, Count = 1 };
            if (Regex.IsMatch(t, @"^Each ally in (?:the )?burst$", I)) return new TargetDefinition { Kind = TargetKind.EachAlly };
            var m = Regex.Match(t, @"^Two creatures within (?<n>\d+) squares of each other$", I);
            if (m.Success) return new TargetDefinition { Kind = TargetKind.Creature, Count = 2, Exact = true, WithinEachOther = Int(m.Groups["n"]) };
            if (Regex.IsMatch(t, @"^Each creature in (?:the )?(?:burst|blast|area of effect)$", I)) return new TargetDefinition { Kind = TargetKind.EachCreature };
            if (Regex.IsMatch(t, @"^Each enemy in (?:the )?(?:burst|blast)(?: you can see)?$", I)) return new TargetDefinition { Kind = TargetKind.EachEnemy };
            // "You or one creature" (cure light wounds) only heals, so it is read as you or an ally.
            if (Regex.IsMatch(t, @"^You or one (?:adjacent )?(?:ally|creature)(?: in (?:the )?burst)?$", I)) return new TargetDefinition { Kind = TargetKind.SelfOrAlly };
            if (Regex.IsMatch(t, @"^You and each ally in (?:the )?burst$", I)) return new TargetDefinition { Kind = TargetKind.SelfAndAllies };
            if (Regex.IsMatch(t, @"^Each undead creature in (?:the )?burst$", I)) return new TargetDefinition { Kind = TargetKind.EachUndead };
            // Flaming sphere: "One creature adjacent to the flaming sphere".
            if (Regex.IsMatch(t, @"^One creature adjacent to the [a-z ]+$", I))
                return new TargetDefinition { Kind = TargetKind.Creature, Count = 1, AdjacentToConjuration = true };
            // Infernal wrath: the enemy that hit you.
            if (Regex.IsMatch(t, @"^The triggering enemy in (?:the )?burst$", I)) return new TargetDefinition { Kind = TargetKind.Enemy, Count = 1 };
            var extraTarget = ReadTargetSpecial(t) ?? ReadConjurationTarget(t) ?? ReadLastPowersTarget(t);
            if (extraTarget != null) return extraTarget;
            gaps.Add($"target: '{text}'");
            return new TargetDefinition();
        }

        private static readonly string AbilityWord = "(?:Strength|Constitution|Dexterity|Intelligence|Wisdom|Charisma)";

        // ------------------------------------------------------------------ Zones and conjurations

        /// <summary>
        /// An Effect line that creates a zone or a conjuration (cloud of daggers, icy terrain, freezing cloud, flaming sphere,
        /// guardian of faith): one <see cref="StepKind.Zone"/> step holding what the zone does. False if the line doesn't
        /// start by creating one. Ref: 02 §5 "Conjuration (RC p. 117)", "Zone (RC p. 121)".
        /// </summary>
        private static bool ReadZone(string text, PowerDefinition def, List<string> gaps)
        {
            var sentences = Sentences(text).ToList();
            if (sentences.Count == 0) return false;
            if (ReadBigConjuration(sentences, def, gaps)) return true;
            var zone = new ZoneDefinition();
            Match m;
            string ability = AbilityWord, type = TypeWord;
            if ((m = Regex.Match(sentences[0], $@"^The burst creates a zone that, until the end of the encounter, gives you and allies within it a \+(?<n>\d+) power bonus to (?<d>AC|all defenses)$", I)).Success)
            {
                zone.Lasts = ZoneLasts.Encounter;
                zone.DefenseBonus = Int(m.Groups["n"]);
                zone.DefenseBonusKind = m.Groups["d"].Value.Equals("AC", StringComparison.OrdinalIgnoreCase) ? DefenseKind.AC : (DefenseKind?)null;
            }
            else if ((m = Regex.Match(sentences[0], @"^The (?:power's area becomes|burst creates) a zone(?: of [a-z ]+?)?(?<rest>(?: that| until|,).*)?$", I)).Success)
            {
                // "... that lasts until the end of your next turn or until you dismiss it as a minor action", "... until the end of your
                // next turn, blocking line of sight", "... that fills the area until the end of the encounter or for 5 minutes".
                string rest = m.Groups["rest"].Value;
                if (Regex.IsMatch(rest, @"(?:dismiss|end) it as a minor action", I)) zone.DismissAsMinor = true;
                if (Regex.IsMatch(rest, @"until the end of the encounter", I)) zone.Lasts = ZoneLasts.Encounter;
                if (Regex.IsMatch(rest, @"blocking line of sight", I)) zone.BlocksSight = true;
                if (!Regex.IsMatch(rest, @"^(?:\s*that lasts|\s*that fills the area|\s*until|,|\s*$)", I) && rest.Length > 0) { gaps.Add($"effect: '{sentences[0]}'"); }
            }
            else if ((m = Regex.Match(sentences[0], @"^You conjure an? (?:Medium )?(?<n>[a-z ]+?) (?:that occupies (?:1|a)|in an unoccupied) square within range(?<att>, and (?:the [a-z ]+|it) attacks)?$", I)).Success)
            {
                zone.Conjuration = true;
                zone.Name = m.Groups["n"].Value.ToLowerInvariant();
                zone.AttacksWhenCreated = m.Groups["att"].Success;
            }
            else if (Regex.IsMatch(sentences[0], @"^You conjure a weapon that appears in the target's square and attacks$", I))
            {
                zone.Conjuration = true;
                zone.OccupiesTarget = true;
            }
            else if (Regex.IsMatch(sentences[0], @"^You conjure a wall (?:of fire|of contiguous squares filled with [a-z ]+?|that consists of contiguous squares filled with [a-z ]+?)(?: that lasts until the end of your next turn)?$", I)
                     && def.Range.Kind == RangeKind.AreaWall)
                zone.Wall = true;
            else return false;
            def.Effect.Add(new EffectStep { Kind = StepKind.Zone, Applies = StepTarget.User, Zone = zone });
            // "The zone is lightly obscured, and any creature that starts its turn in the zone takes ..." is two clauses.
            var rest2 = new List<string>();
            foreach (var s0 in sentences.Skip(1))
            {
                var split = Regex.Match(s0, @"^(?<a>The zone is (?:lightly|heavily) obscured), and (?<b>.+)$", I);
                if (split.Success) { rest2.Add(split.Groups["a"].Value); rest2.Add(split.Groups["b"].Value); }
                else rest2.Add(s0);
            }
            foreach (var s in rest2)
            {
                if (Regex.IsMatch(s, @"^The ground of the zone is difficult terrain$", I)) zone.DifficultTerrain = true;
                // Web, ice storm, blade barrier.
                else if (Regex.IsMatch(s, @"^The (?:zone|spaces occupied by the [a-z ]+) (?:is|are) (?:considered )?difficult terrain(?: until the end of the encounter or for 5 minutes)?$", I))
                {
                    zone.DifficultTerrain = true;
                    if (Regex.IsMatch(s, @"until the end of the encounter", I)) zone.Lasts = ZoneLasts.Encounter;
                }
                else if ((m = Regex.Match(s, @"^The zone is (?<o>lightly|heavily) obscured$", I)).Success)
                    zone.Obscured = m.Groups["o"].Value.Equals("lightly", StringComparison.OrdinalIgnoreCase) ? Obscurement.Light : Obscurement.Heavy;
                else if (Regex.IsMatch(s, @"^The fog's area is heavily obscured and blocks line of sight$", I)) { zone.Obscured = Obscurement.Heavy; zone.BlocksSight = true; }
                else if (Regex.IsMatch(s, @"^The wall blocks line of sight$", I)) zone.BlocksSight = true;
                else if (Regex.IsMatch(s, @"^(?:The wall can be|It can be) up to (?:\d+ squares long and up to )?\d+ squares high$", I)) { } // a wall's height doesn't matter on a flat grid
                else if (Regex.IsMatch(s, @"^The [a-z ]+ lasts until the end of your next turn$", I)) { }
                else if (zone.OccupiesTarget && Regex.IsMatch(s, @"^Your allies gain combat advantage against the target$", I)) zone.AlliesCombatAdvantage = true;
                else if (zone.OccupiesTarget && (m = Regex.Match(s, @"^You can move the weapon up to (?<n>\d+) squares to another enemy's square as a move action$", I)).Success)
                {
                    zone.MoveDistance = Int(m.Groups["n"]);
                    zone.MoveToEnemySquare = true;
                }
                // Mordenkainen's sword: "As a move action, you can move the sword to a new target within range": up to range + range squares.
                else if (Regex.IsMatch(s, @"^As a move action, you can move the [a-z ]+ to a new target within range$", I)) zone.MoveDistance = 2 * Math.Max(1, def.Range.Distance);
                else if ((m = Regex.Match(s, $@"^Each square of movement that includes one or more squares of the wall costs (?<n>\d+) extra squares of movement$", I)).Success)
                    zone.ExtraMoveCost = Int(m.Groups["n"]);
                else if (Regex.IsMatch(s, @"^Any creature that ends its move in the web is immobilized \(save ends\)$", I)) zone.EndMoveImmobilizes = true;
                else if ((m = Regex.Match(s, @"^As a move action, you can move the zone up to (?<n>\d+) squares$", I)).Success)
                    zone.MoveDistance = Int(m.Groups["n"]);
                else if (Regex.IsMatch(s, @"^The zone can damage an enemy only once per turn$", I)) zone.OncePerTurn = true;
                else if ((m = Regex.Match(s, $@"^You and any allies who are bloodied and start their turns within the zone regain hit points equal to (?<f>\d+) \+ your (?<a>{ability}) modifier$", I)).Success)
                {
                    zone.StartHealsBloodied = true;
                    zone.StartHealFlat = Int(m.Groups["f"]);
                    zone.StartHealAbility = ParseAbility(m.Groups["a"].Value);
                }
                else if ((m = Regex.Match(s, $@"^You and your allies gain a \+(?<n>\d+) power bonus to all defenses while within the zone$", I)).Success)
                    zone.DefenseBonus = Int(m.Groups["n"]);
                // Blade barrier: "If a creature enters the barrier's space or starts its turn there, it takes 3d6 + Wisdom modifier damage plus ongoing 5 damage (save ends)".
                else if ((m = Regex.Match(s, $@"^If a creature enters the barrier's space or starts its turn there, it takes (?<amt>.+?) damage plus ongoing (?<o>\d+) damage \(save ends\)$", I)).Success
                         && ReadZoneAmount(m.Groups["amt"].Value, DamageTypes.None) is EffectStep barrier)
                {
                    zone.EnterOrStartDamage = barrier;
                    zone.EnterOrStartOngoing = Int(m.Groups["o"]);
                }
                // "Any creature that enters the zone or starts its turn there takes ..." and its variants (see ReadZoneDamage).
                else if (ReadZoneDamage(s, zone)) { }
                else if (Regex.IsMatch(s, @"^A creature can take this damage only once per turn$", I)) zone.OncePerTurn = true;
                else if ((m = Regex.Match(s, $@"^Any creature that starts its turn adjacent to the [a-z ]+ takes (?<d>\d+d\d+) \+ (?<a>{ability}) modifier (?<t>{type}) damage$", I)).Success)
                    zone.StartAdjacentDamage = new EffectStep { Kind = StepKind.Damage, Dice = m.Groups["d"].Value, Ability = ParseAbility(m.Groups["a"].Value), Types = Types(m.Groups["t"]) };
                else if ((m = Regex.Match(s, @"^As a move action, you can move the [a-z ]+ (?<n>\d+) squares$", I)).Success)
                    zone.MoveDistance = Int(m.Groups["n"]);
                else if ((m = Regex.Match(s, @"^Every round, you can move the [a-z ]+ (?<n>\d+) squares as a move action$", I)).Success)
                {
                    zone.MoveDistance = Int(m.Groups["n"]);
                    zone.MoveOncePerRound = true;
                }
                else if (Regex.IsMatch(s, @"^The [a-z ]+ lasts until the end of the encounter$", I)) zone.Lasts = ZoneLasts.Encounter;
                else if (Regex.IsMatch(s, @"^Creatures can move through the space occupied by the [a-z ]+$", I)) zone.PassThrough = true;
                else if ((m = Regex.Match(s, $@"^Any enemy that ends its turn next to the (?:conjured )?[a-z ]+ is subject to an? (?<a>{ability}) vs\. (?<d>AC|Fortitude|Reflex|Will) attack$", I)).Success)
                    zone.EndAdjacentAttack = new AttackDefinition { Ability = ParseAbility(m.Groups["a"].Value), Defense = (DefenseKind)Enum.Parse(typeof(DefenseKind), m.Groups["d"].Value, true) };
                else if ((m = Regex.Match(s, $@"^On a hit, the attack deals (?<d>\d+d\d+) \+ (?<a>{ability}) modifier (?<t>{type}) damage$", I)).Success && zone.EndAdjacentAttack != null)
                    zone.EndAdjacentHit = new EffectStep { Kind = StepKind.Damage, Dice = m.Groups["d"].Value, Ability = ParseAbility(m.Groups["a"].Value), Types = Types(m.Groups["t"]) };
                else gaps.Add($"effect: '{s}'");
            }
            return true;
        }

        /// <summary>"5 + your Intelligence modifier", "2d10", "1d6 + your Charisma modifier", "3d6 + Wisdom modifier": a damage amount of a zone.</summary>
        private static EffectStep ReadZoneAmount(string amount, DamageTypes types)
        {
            var step = new EffectStep { Kind = StepKind.Damage, Types = types };
            foreach (var part in amount.Split(new[] { " + " }, StringSplitOptions.None).Select(x => x.Trim()))
            {
                Match m;
                if ((m = Regex.Match(part, @"^(?<d>\d+d\d+)$", I)).Success) step.Dice = m.Groups["d"].Value;
                else if ((m = Regex.Match(part, @"^(?<f>\d+)$", I)).Success) step.Flat = Int(m.Groups["f"]);
                else if ((m = Regex.Match(part, $@"^(?:your )?(?<a>{AbilityWord}) modifier$", I)).Success) step.Ability = ParseAbility(m.Groups["a"].Value);
                else return null;
            }
            return step;
        }

        /// <summary>
        /// The damage line of a zone: "Any creature that enters the zone or starts its turn there takes 5 radiant damage"; "Enemies that
        /// start their turns within the zone take 1d6 + your Charisma modifier radiant damage"; "any creature that starts its turn in the
        /// zone takes cold damage equal to your Intelligence modifier"; "(a creature can take this damage only once per turn)".
        /// </summary>
        private static bool ReadZoneDamage(string s, ZoneDefinition zone)
        {
            string ability = AbilityWord, type = TypeWord;
            var m = Regex.Match(s, $@"^(?<who>Any creature|Creatures|Any enemy|Enemies) (?:that |who )?(?<when>enters? the (?:zone|wall) or starts? (?:its|their) turns? there|starts? (?:its|their) turns? (?:within|in) the zone) takes? (?<body>.+)$", I);
            if (!m.Success) return false;
            string body = m.Groups["body"].Value;
            bool once = Regex.IsMatch(body, @"\(a creature can take this damage only once per turn\)$", I);
            body = Regex.Replace(body, @" \(a creature can take this damage only once per turn\)$", "", RegexOptions.IgnoreCase);
            EffectStep step = null;
            Match b;
            if ((b = Regex.Match(body, $@"^(?<amt>.+?) (?<t>{type}) damage$", I)).Success) step = ReadZoneAmount(b.Groups["amt"].Value, Types(b.Groups["t"]));
            else if ((b = Regex.Match(body, $@"^(?<t>{type}) damage equal to your (?<a>{ability}) modifier(?: \(minimum (?<min>\d+)\))?$", I)).Success)
            {
                step = new EffectStep { Kind = StepKind.Damage, Ability = ParseAbility(b.Groups["a"].Value), Types = Types(b.Groups["t"]) };
                if (b.Groups["min"].Success) zone.DamageMinimum = Int(b.Groups["min"]);
            }
            if (step == null) return false;
            zone.EnterOrStartDamage = step;
            if (once) zone.OncePerTurn = true;
            zone.DamageAtStartOnly = !Regex.IsMatch(m.Groups["when"].Value, @"^enters?", I);
            zone.DamageEnemiesOnly = Regex.IsMatch(m.Groups["who"].Value, @"enem", I);
            return true;
        }

        /// <summary>"Sustain Minor: You can sustain this power until the end of the encounter. As a standard action, you can make another attack with the sphere."</summary>
        private static bool ReadSustain(string label, string text, PowerDefinition def, List<string> gaps)
        {
            var zone = def.Effect.FirstOrDefault(s => s.Kind == StepKind.Zone)?.Zone;
            var action = Regex.Match(label, @"^Sustain (?<a>Minor|Move|Standard)$", I);
            // Invisibility: the effects on the creatures it hides the target from last while the wizard sustains them.
            var invisible = def.Effect.FirstOrDefault(s => s.Kind == StepKind.Invisible);
            if (zone == null && invisible != null && action.Success
                && Regex.IsMatch(text.Trim().TrimEnd('.'), @"^If the target is within range, you can sustain the effect$", I))
            {
                def.SustainAction = (PowerAction)Enum.Parse(typeof(PowerAction), action.Groups["a"].Value, true);
                invisible.Duration = DurationKind.Sustain;
                return true;
            }
            // Radiant pulse: no zone line; the sustained "zone" follows the primary target and repeats the secondary attack.
            if (zone == null && action.Success && def.Secondary != null
                && Regex.IsMatch(text.Trim().TrimEnd('.'), @"^When you sustain this power, you can repeat the secondary attack \(the primary target is the same each time\)$", I))
            {
                zone = new ZoneDefinition { Name = def.Name.ToLowerInvariant(), Anchor = ZoneAnchor.Target, SustainSecondaryNextToAnchor = true };
                def.Effect.Add(new EffectStep { Kind = StepKind.Zone, Zone = zone });
            }
            if (zone == null || !action.Success) return false;
            zone.Lasts = ZoneLasts.Sustained;
            zone.SustainAction = (PowerAction)Enum.Parse(typeof(PowerAction), action.Groups["a"].Value, true);
            foreach (var s in Sentences(text))
            {
                if (ReadConjurationSustain(s, zone)) continue;
                if (Regex.IsMatch(s, @"^You can sustain this power until the end of the encounter$", I)) continue;
                if (Regex.IsMatch(s, @"^The (?:zone|wall|barrier|rift) persists$", I)) continue;
                if (Regex.IsMatch(s, @"^When you sustain this power, you can repeat the secondary attack \(the primary target is the same each time\)$", I)) continue;
                if (zone.Anchor == ZoneAnchor.Owner && Regex.IsMatch(s, @"^You can sustain the power's effect$", I)) continue;
                if (Regex.IsMatch(s, @"^When you sustain the power, you make a secondary attack$", I)) { zone.SustainSecondaryAttack = true; continue; }
                if (Regex.IsMatch(s, @"^When you sustain the [a-z ]+, it attacks again$", I)) { zone.SustainRepeatsAttack = true; continue; }
                if (zone.OccupiesTarget && Regex.IsMatch(s, @"^When you sustain the power, repeat the attack$", I)) { zone.SustainRepeatsAttack = true; continue; }
                if (zone.OccupiesTarget && Regex.IsMatch(s, @"^Your allies continue to gain combat advantage against the weapon's target$", I)) continue;
                var again = Regex.Match(s, @"^As an? (?<a>standard|move|minor) action, you can make another attack with the [a-z ]+$", I);
                if (again.Success) zone.AttackAction = (PowerAction)Enum.Parse(typeof(PowerAction), again.Groups["a"].Value, true);
                else gaps.Add($"sustain: '{s}'");
            }
            return true;
        }

        private static Ability ParseAbility(string s) => (Ability)Enum.Parse(typeof(Ability), s, ignoreCase: true);

        private static AttackDefinition ReadAttack(string text, List<string> gaps)
        {
            string t = text.Trim().TrimEnd('.');
            // Weapon powers usable in melee or at range: "Strength + 2 vs. AC (melee) or Dexterity + 2 vs. AC (ranged)",
            // "Strength vs. AC (melee; main weapon and off-hand weapon) or Dexterity vs. AC (ranged), two attacks".
            var w = Regex.Match(t, $@"^(?<a>{AbilityWord})(?: \+ (?<bonus>\d+))? vs\. (?<d>AC|Fortitude|Reflex|Will) \(melee(?<two>; main weapon and off-hand weapon)?\) or (?<b>{AbilityWord})(?: \+ \d+)? vs\. (?:AC|Fortitude|Reflex|Will) \(ranged\)(?<attacks>, two attacks)?$", I);
            if (w.Success)
                return new AttackDefinition
                {
                    Ability = ParseAbility(w.Groups["a"].Value), RangedAbility = ParseAbility(w.Groups["b"].Value),
                    PowerBonus = w.Groups["bonus"].Success ? Int(w.Groups["bonus"]) : 0, Defense = ParseDefense(w.Groups["d"].Value),
                    Attacks = w.Groups["attacks"].Success ? 2 : 0,
                };
            // "Strength vs. AC (main weapon and off-hand weapon), two attacks"; "Strength vs. AC (off-hand weapon)".
            w = Regex.Match(t, $@"^(?<a>{AbilityWord}) vs\. (?<d>AC|Fortitude|Reflex|Will) \((?<which>main weapon and off-hand weapon\), two attacks|off-hand weapon\)|main weapon\))$", I);
            if (w.Success)
                return new AttackDefinition
                {
                    Ability = ParseAbility(w.Groups["a"].Value), Defense = ParseDefense(w.Groups["d"].Value),
                    Attacks = w.Groups["which"].Value.StartsWith("main weapon and", StringComparison.OrdinalIgnoreCase) ? 2 : 0,
                    OffHand = w.Groups["which"].Value.StartsWith("off-hand", StringComparison.OrdinalIgnoreCase),
                };
            // Valiant strike: "Strength + 1 per enemy adjacent to you vs. AC".
            w = Regex.Match(t, $@"^(?<a>{AbilityWord}) \+ (?<n>\d+) per enemy adjacent to you vs\. (?<d>AC|Fortitude|Reflex|Will)$", I);
            if (w.Success)
                return new AttackDefinition { Ability = ParseAbility(w.Groups["a"].Value), BonusPerAdjacentEnemy = Int(w.Groups["n"]), Defense = ParseDefense(w.Groups["d"].Value) };
            // Split the tree: "Dexterity vs. AC. Make two attack rolls, take the higher result, and apply it to both targets."
            w = Regex.Match(t, $@"^(?<a>{AbilityWord}) vs\. (?<d>AC|Fortitude|Reflex|Will)\. Make two attack rolls, take the higher result, and apply it to both targets$", I);
            if (w.Success)
                return new AttackDefinition { Ability = ParseAbility(w.Groups["a"].Value), Defense = ParseDefense(w.Groups["d"].Value), RollTwiceTakeHigher = true };
            var m = Regex.Match(t, $@"^(?<a>{AbilityWord})(?: or (?<b>{AbilityWord}))?(?: ?(?<sign>[+–-]) ?(?<bonus>\d+))? vs\. (?<d>AC|Fortitude|Reflex|Will)(?<per>, one attack per target)?(?<two>, two attacks)?\.?$", I);
            if (m.Success)
            {
                var a = new AttackDefinition { PowerBonus = m.Groups["bonus"].Success ? (m.Groups["sign"].Value == "+" ? 1 : -1) * Int(m.Groups["bonus"]) : 0, Defense = ParseDefense(m.Groups["d"].Value),
                    Attacks = m.Groups["two"].Success ? 2 : 0, SameWeapon = m.Groups["two"].Success };
                if (m.Groups["b"].Success) a.AbilityOptions.AddRange(new[] { ParseAbility(m.Groups["a"].Value), ParseAbility(m.Groups["b"].Value) });
                else a.Ability = ParseAbility(m.Groups["a"].Value);
                return a;
            }
            // Racial attacks: "Strength, Constitution, or Dexterity vs. Reflex. You gain a +2 bonus to the attack roll."
            m = Regex.Match(t, $@"^(?<a>{AbilityWord}), (?<b>{AbilityWord}), or (?<c>{AbilityWord}) vs\. (?<d>AC|Fortitude|Reflex|Will)\. You gain a \+(?<bonus>\d+) bonus to the attack roll\.?$", I);
            if (m.Success)
            {
                var a = new AttackDefinition { PowerBonus = Int(m.Groups["bonus"]), Defense = ParseDefense(m.Groups["d"].Value) };
                a.AbilityOptions.AddRange(new[] { "a", "b", "c" }.Select(g => ParseAbility(m.Groups[g].Value)));
                return a;
            }
            // Thunder smite (paladin.md PHB p. 94), martyr's retribution (p. 93).
            m = Regex.Match(t, $@"^(?<a>{AbilityWord}) vs\. (?<d>AC|Fortitude|Reflex|Will) \(If the target is marked by you, the attack can score a critical hit on a roll of (?<n>\d+)[–-]20\.?\)$", I);
            if (m.Success)
                return new AttackDefinition { Ability = ParseAbility(m.Groups["a"].Value), Defense = ParseDefense(m.Groups["d"].Value), CriticalMinIfMarkedByUser = Int(m.Groups["n"]) };
            m = Regex.Match(t, $@"^(?<a>{AbilityWord}) vs\. (?<d>AC|Fortitude|Reflex|Will), and you must spend a healing surge without regaining any hit points$", I);
            if (m.Success)
                return new AttackDefinition { Ability = ParseAbility(m.Groups["a"].Value), Defense = ParseDefense(m.Groups["d"].Value), SpendsHealingSurge = true };
            gaps.Add($"attack: '{text}'");
            return new AttackDefinition();
        }

        private static DefenseKind ParseDefense(string s) => (DefenseKind)Enum.Parse(typeof(DefenseKind), s, ignoreCase: true);

        /// <summary>"2d6 at 6th level, 3d6 at 11th level..." as level-scaled dice (healing word, inspiring word).</summary>
        private static void ReadAmounts(string text, PowerDefinition def)
        {
            foreach (Match x in Regex.Matches(text, @"(?<d>\d+d\d+) at (?<lvl>\d+)(?:st|nd|rd|th)", I))
                def.Scaling.Add(new ScalingDefinition { Level = Int(x.Groups["lvl"]), Dice = x.Groups["d"].Value });
        }

        private static void ReadScaling(string text, PowerDefinition def)
        {
            if (Regex.IsMatch(text, @"^additional hit points rise to ", I)) { ReadAmounts(text, def); return; }
            var m = Regex.Match(text, @"(?:Increase damage to )?(?<n>\d)\[W\].* at (?<lvl>\d+)(?:st|th) level", I);
            if (m.Success) { def.Scaling.Add(new ScalingDefinition { Level = Int(m.Groups["lvl"]), WeaponDice = Int(m.Groups["n"]) }); return; }
            m = Regex.Match(text, @"^(?:Increase damage to )?(?<d>\d+d\d+)\b.* at (?<lvl>\d+)(?:st|th) level\.?$", I);
            if (m.Success) { def.Scaling.Add(new ScalingDefinition { Level = Int(m.Groups["lvl"]), Dice = m.Groups["d"].Value }); return; }
            m = Regex.Match(text, @"^Level (?<lvl>\d+): (?<d>\d+d\d+)\b", I);
            if (m.Success) def.Scaling.Add(new ScalingDefinition { Level = Int(m.Groups["lvl"]), Dice = m.Groups["d"].Value });
            // Other scaling lines only matter past 1st level (Brief 07 D1); they stay in the power's text.
        }

        /// <summary>A "Level 11:" or "Level 21:" line: the number the power's attack bonus or damage grows to.</summary>
        private static void ReadLevelLine(int level, string text, PowerDefinition def, List<string> gaps)
        {
            string t = text.Trim().TrimEnd('.');
            Match m;
            if ((m = Regex.Match(t, @"^The bonus increases to \+(?<n>\d+)$", I)).Success)
                def.Scaling.Add(new ScalingDefinition { Level = level, AttackBonus = Int(m.Groups["n"]) });
            else if ((m = Regex.Match(t, @"^(?<d>\d+d\d+) \+ .+ damage$", I)).Success)
                def.Scaling.Add(new ScalingDefinition { Level = level, Dice = m.Groups["d"].Value });
            else if ((m = Regex.Match(t, @"^(?<n>\d+) \+ .+ damage$", I)).Success)
                def.Scaling.Add(new ScalingDefinition { Level = level, Flat = Int(m.Groups["n"]) });
            else gaps.Add($"level {level} line: '{text}'");
        }

        private static void ReadSpecial(string text, PowerDefinition def, List<string> gaps)
        {
            foreach (var sentence in Sentences(text))
            {
                if (Regex.IsMatch(sentence, @"^(?:When you create your character|At 1st level), (?:choose|you determine whether you use) ", I))
                {
                    def.ChooseAtCreation = true;
                    var types = Regex.Match(sentence, @"damage type: (?<list>[a-z, ]+?)\.?$", I);
                    if (!types.Success) types = Regex.Match(text, @"damage type: (?<list>[a-z, ]+?)\.", I);
                    if (types.Success)
                        foreach (var w in Regex.Split(types.Groups["list"].Value, @",\s*(?:or\s+)?|\s+or\s+").Where(x => x.Length > 0))
                            if (Enum.TryParse<DamageTypes>(w.Trim(), true, out var dt)) def.DamageTypeOptions.Add(dt);
                    continue;
                }
                if (Regex.IsMatch(sentence, @"^(?:Once you make that choice, you can't change it later|These two choices remain throughout your character's life|This choice remains throughout|You also choose the power's damage type: )", I)) continue;
                // "counts as a ranged basic attack", "you can use this power as a ranged basic attack".
                if (Regex.IsMatch(sentence, @"^(?:This power counts as a ranged basic attack|(?:In addition, y|Y)ou can use this power as a ranged basic attack|When a power allows you to make a ranged basic attack, you can use this power)$", I))
                {
                    def.BasicAttack = true;
                    continue;
                }
                if (Regex.IsMatch(sentence, @"^If the implement used with this power has an enhancement bonus, add that bonus to the damage$", I))
                {
                    def.AddsImplementEnhancement = true;
                    continue;
                }
                string plain = sentence.Replace("**", "");
                // Fox's cunning: "Gain a power bonus to your basic attack roll equal to your Wisdom modifier".
                var basicBonus = Regex.Match(plain, $@"^Gain a power bonus to your basic attack roll equal to your (?<a>{AbilityWord}) modifier$", I);
                var basicStep = def.Effect.FirstOrDefault(s => s.Kind == StepKind.BasicAttack);
                if (basicBonus.Success && basicStep != null)
                {
                    basicStep.Ability = ParseAbility(basicBonus.Groups["a"].Value);
                    continue;
                }
                // Lay on hands: "per day" is per encounter here (Brief 08 G9).
                var per = Regex.Match(plain, $@"^You can use this power a number of times per day equal to your (?<a>{AbilityWord}) modifier \(minimum 1\), but only once per round$", I);
                if (per.Success)
                {
                    def.UsesAbility = ParseAbility(per.Groups["a"].Value);
                    def.OncePerRound = true;
                    continue;
                }
                if (Regex.IsMatch(plain, @"^You can use this power only once per turn$", I))
                {
                    def.OncePerTurn = true;
                    continue;
                }
                // Healing word, inspiring word.
                if (Regex.IsMatch(plain, @"^(?:Usable|You can use this power) twice per encounter, but only once per round$", I))
                {
                    def.UsesPerEncounter = 2;
                    def.OncePerRound = true;
                    continue;
                }
                // Movement before or after the attack (nimble strike, evasive strike, deft strike).
                var mv = Regex.Match(plain, $@"^(?:you can )?(?<k>shift|move) (?:(?<n>\d+) squares?|a number of squares equal to (?<base>\d+) \+ your (?<ab>{AbilityWord}) modifier) (?<when>before or after you attack|either before or after the attack|before the attack|before making this attack)$", I);
                if (mv.Success)
                {
                    string when = mv.Groups["when"].Value.ToLowerInvariant();
                    def.Maneuver = new ManeuverDefinition
                    {
                        Shift = mv.Groups["k"].Value.Equals("shift", StringComparison.OrdinalIgnoreCase),
                        Distance = mv.Groups["n"].Success ? Int(mv.Groups["n"]) : Int(mv.Groups["base"]),
                        DistanceAbility = mv.Groups["ab"].Success ? ParseAbility(mv.Groups["ab"].Value) : (Ability?)null,
                        Before = true,
                        After = when.Contains("after"),
                    };
                    continue;
                }
                // Avenging flame (cleric.md PHB p. 64).
                if (Regex.IsMatch(plain, @"^If the target attacks on its turn, it can['’]t attempt a saving throw against the ongoing damage$", I)
                    && def.Hit.Any(s => s.Kind == StepKind.OngoingDamage))
                {
                    foreach (var s in def.Hit.Where(s => s.Kind == StepKind.OngoingDamage)) s.NoSaveIfAttacked = true;
                    continue;
                }
                // Wolf pack tactics: "Before you attack, you let one ally adjacent to either you or the target shift 1 square as
                // a free action" (warlord.md PHB p. 145).
                var before = Regex.Match(plain, @"^Before you attack, you let one ally adjacent to either you or the target shift (?<n>\d+) squares? as a free action$", I);
                if (before.Success)
                {
                    def.BeforeAttack.Add(new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.AllyAdjacentToUserOrTarget, Distance = Int(before.Groups["n"]), Optional = true });
                    continue;
                }
                // More uses at 16th level: heroes are 1st level for now (Brief 07 D1).
                if (Regex.IsMatch(plain, @"^At 16th level, (?:usable|you can use [a-z ]+) three times per encounter$", I)) continue;
                if (ReadSpecialSpecial(plain, def)) continue;
                gaps.Add($"special: '{sentence}'");
            }
        }

        private static IEnumerable<string> Sentences(string text) =>
            Regex.Split(text.Trim(), @"(?<=[.!])(?<!\bvs\.)\s+(?=[A-Z])").Select(s => s.Trim().TrimEnd('.').Trim()).Where(s => s.Length > 0);

        // ------------------------------------------------------------------ Hit / Miss / Effect clauses

        private static readonly string TypeWord = "(?:acid|cold|fire|force|lightning|necrotic|poison|psychic|radiant|thunder)";
        private static readonly string Duration = @"(?<dur>until the end of your next turn|until end of your next turn|until the start of your next turn|\(save ends\)|until the end of the encounter)";

        private static List<EffectStep> ReadSteps(string what, string text, PowerDefinition def, List<string> gaps)
        {
            var steps = new List<EffectStep>();
            // "Choose one ally within 10 squares." names the ally that later clauses call "the ally" or "this ally".
            (StepTarget applies, int within)? chosen = null;
            // "Choose one of the following." (knack for success): the clauses after it are the options.
            EffectStep choosing = null;
            foreach (var s in Sentences(text))
            {
                if (Regex.IsMatch(s, @"^Choose one of the following\.?$", I))
                {
                    choosing = new EffectStep { Kind = StepKind.ChooseOne };
                    steps.Add(choosing);
                    continue;
                }
                if (choosing != null)
                {
                    // Skill checks aren't part of fights yet, so that option is left out (Brief 08 G3).
                    if (Regex.IsMatch(s, @"^The target gains a \+\d+ power bonus to his or her next skill check\b", I)) continue;
                    var option = ReadOption(s);
                    if (option != null) choosing.Options.Add(option);
                    else gaps.Add($"{what}: '{s}'");
                    continue;
                }
                var special = ReadConjurationSentence(s, def) ?? ReadFighterPaladinSentence(s, def, steps) ?? ReadSentenceSpecial(s, def, steps);
                if (special != null)
                {
                    steps.AddRange(special);
                    continue;
                }
                var whole = ReadWholeSentence(s, steps);
                if (whole != null)
                {
                    steps.AddRange(whole);
                    continue;
                }
                // Higher-level amounts ("The amount of additional hit points regained is 2d6 at 6th level...").
                if (Regex.IsMatch(s, @"^The amount of additional hit points regained is ", I))
                {
                    ReadAmounts(s, def);
                    continue;
                }
                // "Until the end of your next turn, X" reads as "X until the end of your next turn".
                string sentence = Regex.Replace(s, @"^(until the end of (?:your next turn|the encounter)), (.+)$", "$2 $1", I);
                foreach (var raw in Regex.Split(sentence, @",\s+and\s+|;\s+"))
                {
                    string clause = Regex.Replace(raw.Trim(), @"^(?:and|in addition,)\s+", "", I).Trim();
                    // Which weapon deals the damage follows the attack ("(main weapon)", "(off-hand weapon)"); "per attack" is how
                    // every Hit line of a two-attack power works.
                    clause = Regex.Replace(clause, @" \((?:main|off-hand) weapon\)| per attack$", "", I).Trim();
                    // Sleep: "If the target fails its first saving throw against this power, the target becomes unconscious
                    // (save ends)" changes the condition before it.
                    var first = Regex.Match(clause, @"^if the target fails its first saving throw against this power, the target becomes (?<c>unconscious|stunned|dazed|immobilized|helpless) \(save ends\)$", I);
                    var previous = steps.LastOrDefault();
                    if (first.Success && previous != null && previous.Kind == StepKind.Condition && previous.Duration == DurationKind.SaveEnds)
                    {
                        previous.OnFirstFailedSave.Add(ParseCondition(first.Groups["c"].Value));
                        continue;
                    }
                    var addHp = Regex.Match(clause, $@"^add your (?<a>{AbilityWord}) modifier to the hit points regained$", I);
                    if (addHp.Success && previous != null && (previous.Kind == StepKind.SpendHealingSurge || previous.Kind == StepKind.HealAsSurge))
                    {
                        previous.Ability = ParseAbility(addHp.Groups["a"].Value);
                        continue;
                    }
                    var pick = Regex.Match(clause, @"^(?:then )?choose (?:(?<adj>one ally adjacent to either you or the target)|one ally within (?<n>\d+) squares(?: of you)?)$", I);
                    if (pick.Success)
                    {
                        chosen = pick.Groups["adj"].Success ? (StepTarget.AllyAdjacentToUserOrTarget, 0) : (StepTarget.OneAlly, Int(pick.Groups["n"]));
                        continue;
                    }
                    var ally = ReadAllyClause(clause, previous, chosen, out var added);
                    if (ally == true)
                    {
                        if (added != null) steps.Add(added);
                        continue;
                    }
                    if (ally == false)
                    {
                        gaps.Add($"{what}: '{clause}'");
                        continue;
                    }
                    // Curse of the dark dream: "Until this effect ends, you can slide the target 1 square as a minor action
                    // once per round, starting on your next turn" says what the dark dream does.
                    var dream = Regex.Match(clause, @"^until this effect ends, you can slide the target (?<n>\d+) squares? as a minor action once per round, starting on your next turn$", I);
                    if (dream.Success && previous != null && previous.Kind == StepKind.Hook && previous.Hook == EffectHook.MinorActionSlide)
                    {
                        previous.Distance = Int(dream.Groups["n"]);
                        continue;
                    }
                    // "Until the end of its next turn": timed by the target's turns (beacon of hope).
                    bool itsTurn = Regex.IsMatch(clause, @" until the end of its next turn$", I);
                    if (itsTurn) clause = Regex.Replace(clause, @" until the end of its next turn$", " until the end of your next turn", I);
                    var read = ReadConjurationGrab(clause) ?? ReadClause(clause);
                    if (read != null && itsTurn) foreach (var r in read.Where(r => r.Duration == DurationKind.EndOfNextTurn)) r.TargetsTurn = true;
                    if (read != null) steps.AddRange(read);
                    else gaps.Add($"{what}: '{clause}'");
                }
            }
            return steps;
        }

        /// <summary>
        /// Sentences read as a whole because splitting them at their commas would cut them in the wrong places (stances and
        /// the like), or because they only change a step already read. Null if the sentence isn't one of these.
        /// </summary>
        private static List<EffectStep> ReadWholeSentence(string s, List<EffectStep> steps)
        {
            Match m;
            string t = s.Trim().TrimEnd('.');
            // Stance powers: "You assume the defensive training stance" only names the stance (its keyword is in the header).
            if (Regex.IsMatch(t, @"^you assume the [a-z' -]+ stance$", I)) return new List<EffectStep>();
            m = Regex.Match(t, @"^until the stance ends, you gain a \+(?<n>\d+) power bonus to Fortitude, Reflex, and Will$", I);
            if (m.Success)
                return new[] { DefenseKind.Fortitude, DefenseKind.Reflex, DefenseKind.Will }.Select(d => new EffectStep
                    { Kind = StepKind.DefenseModifier, Applies = StepTarget.User, Defense = d, Amount = Int(m.Groups["n"]), PowerBonus = true, Duration = DurationKind.EndOfEncounter }).ToList();
            m = Regex.Match(t, $@"^you gain regeneration (?<n>\d+) \+ your (?<a>{AbilityWord}) modifier when you are bloodied$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Regeneration, Applies = StepTarget.User, Amount = Int(m.Groups["n"]), Ability = ParseAbility(m.Groups["a"].Value),
                    When = StepCondition.UserBloodied, Duration = DurationKind.EndOfEncounter } };
            // Shroud of black steel.
            m = Regex.Match(t, @"^you gain a \+(?<n>\d+) power bonus to AC and Fortitude defense but take a [–-](?<s>\d+) penalty to speed until the end of the encounter$", I);
            if (m.Success)
                return new List<EffectStep>
                {
                    new EffectStep { Kind = StepKind.DefenseModifier, Applies = StepTarget.User, Defense = DefenseKind.AC, Amount = Int(m.Groups["n"]), PowerBonus = true, Duration = DurationKind.EndOfEncounter },
                    new EffectStep { Kind = StepKind.DefenseModifier, Applies = StepTarget.User, Defense = DefenseKind.Fortitude, Amount = Int(m.Groups["n"]), PowerBonus = true, Duration = DurationKind.EndOfEncounter },
                    new EffectStep { Kind = StepKind.SpeedModifier, Applies = StepTarget.User, Amount = -Int(m.Groups["s"]), Duration = DurationKind.EndOfEncounter },
                };
            if (Regex.IsMatch(t, @"^(?:you change your skin into living steel|you can end this effect as a minor action|you can['’]t take other creatures with you)$", I)) return new List<EffectStep>();
            m = Regex.Match(t, $@"^the targets? regains? hit points equal to (?<n>\d+) \+ your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.RegainHitPoints, Amount = Int(m.Groups["n"]), Ability = ParseAbility(m.Groups["a"].Value) } };
            m = Regex.Match(t, @"^increase the ally['’]s speed by (?<n>\d+) until the end of the encounter$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.SpeedModifier, Amount = Int(m.Groups["n"]), Duration = DurationKind.EndOfEncounter } };
            if (Regex.IsMatch(t, @"^each target can spend a healing surge and make a saving throw against any single effect that a save can end$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.SpendHealingSurge }, new EffectStep { Kind = StepKind.SavingThrow } };
            // Sanctuary.
            m = Regex.Match(t, @"^the target receives a \+(?<n>\d+) bonus to all defenses$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.DefenseModifier, Amount = Int(m.Groups["n"]), Duration = DurationKind.EndOfNextTurn, EndsOnAttack = true } };
            if (Regex.IsMatch(t, @"^the effect lasts until the target attacks or until the end of your next turn$", I))
                return steps.Count > 0 && steps[steps.Count - 1].EndsOnAttack ? new List<EffectStep>() : null;
            m = Regex.Match(t, $@"^the targets gain a power bonus to damage rolls equal to your (?<a>{AbilityWord}) modifier {Duration}$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.DamageModifier, Ability = ParseAbility(m.Groups["a"].Value), PowerBonus = true, Duration = ParseDuration(m.Groups["dur"].Value) } };
            if (Regex.IsMatch(t, @"^the targets? makes? saving throws against every effect that a save can end$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.SavingThrowAll } };
            if (Regex.IsMatch(t, @"^each target regains the use of his or her second wind$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.RegainSecondWind } };
            m = Regex.Match(t, @"^teleport (?<n>\d+) squares$", I);
            if (m.Success) return new List<EffectStep> { new EffectStep { Kind = StepKind.Teleport, Applies = StepTarget.User, Distance = Int(m.Groups["n"]) } };
            return null;
        }

        /// <summary>
        /// Clauses about "the ally" a power named before: the damage bonus of an ally's basic attack (commander's strike,
        /// hammer and anvil), and the chosen ally of furious smash and white raven onslaught (warlord.md PHB pp. 145–146).
        /// Returns true when the clause changed <paramref name="previous"/> or produced <paramref name="added"/>, false when it
        /// is about an ally nothing named, and null when it isn't about the ally.
        /// </summary>
        private static bool? ReadAllyClause(string c, EffectStep previous, (StepTarget applies, int within)? chosen, out EffectStep added)
        {
            added = null;
            Match m;
            if ((m = Regex.Match(c, $@"^the ally (?:gains a bonus to the damage roll equal to|adds) your (?<a>{AbilityWord}) modifier(?: to the damage)?$", I)).Success)
            {
                if (previous?.Kind != StepKind.AllyBasicAttack) return false;
                previous.Ability = ParseAbility(m.Groups["a"].Value);
                return true;
            }
            if ((m = Regex.Match(c, $@"^this ally applies your (?<a>{AbilityWord}) modifier as a power bonus to the attack roll and the damage roll on his or her next attack against the target$", I)).Success)
            {
                if (chosen == null) return false;
                added = new EffectStep { Kind = StepKind.AllyNextAttackBonus, Applies = chosen.Value.applies, Within = chosen.Value.within, Ability = ParseAbility(m.Groups["a"].Value), PowerBonus = true };
                return true;
            }
            // Furious smash: the bonus lasts to the end of the ally's next turn, which AllyNextAttackBonus already does.
            if (Regex.IsMatch(c, @"^if the ally does not attack the target by the end of his or her next turn, the bonus is lost$", I))
                return previous?.Kind == StepKind.AllyNextAttackBonus ? true : false;
            if ((m = Regex.Match(c, $@"^the ally slides an adjacent ally (?<n>\d+) squares? after making a successful attack {Duration}$", I)).Success)
            {
                if (chosen == null) return false;
                added = new EffectStep { Kind = StepKind.SlideAllyAfterHit, Applies = chosen.Value.applies, Within = chosen.Value.within, Distance = Int(m.Groups["n"]), Duration = ParseDuration(m.Groups["dur"].Value) };
                return true;
            }
            return null;
        }

        /// <summary>Who an ally clause names: "you", "one ally within 5 squares of you", "allies within 5 squares of you"...</summary>
        private static readonly string Who =
            @"(?<who>the targets?|all targets|allies in the (?:blast|burst)|one ally adjacent to either you or the target|you and one adjacent ally|you and each ally adjacent to the target|you and each ally within (?<w1>\d+) squares of you|you or one ally within (?<w2>\d+) squares of you|one ally within (?<w3>\d+) squares of you|one ally you can see|allies within (?<w4>\d+) squares of you|you)";

        private static void SetWho(Match m, EffectStep s)
        {
            string who = m.Groups["who"].Success ? m.Groups["who"].Value.ToLowerInvariant() : "you";
            int within = new[] { "w1", "w2", "w3", "w4" }.Where(g => m.Groups[g].Success).Select(g => Int(m.Groups[g])).FirstOrDefault();
            s.Within = within;
            if (who == "the target" || who == "the targets" || who == "all targets") s.Applies = StepTarget.Target;
            else if (who.StartsWith("allies in the")) s.Applies = StepTarget.AlliesInArea;
            else if (who.StartsWith("one ally adjacent to either")) s.Applies = StepTarget.AllyAdjacentToUserOrTarget;
            else if (who == "you") s.Applies = StepTarget.User;
            else if (who.StartsWith("you and one adjacent")) { s.Applies = StepTarget.UserAndOneAlly; s.Within = 1; }
            else if (who.StartsWith("you and each ally adjacent to the target")) s.Applies = StepTarget.UserAndAlliesAdjacentToTarget;
            else if (who.StartsWith("you and each")) s.Applies = StepTarget.UserAndAllies;
            else if (who.StartsWith("you or one")) s.Applies = StepTarget.UserOrOneAlly;
            else if (who.StartsWith("one ally")) s.Applies = StepTarget.OneAlly;
            else s.Applies = StepTarget.Allies;
        }

        /// <summary>A clause read as zero or more steps, or null if it isn't understood.</summary>
        private static List<EffectStep> ReadClause(string c)
        {
            Match m;
            var utility = ReadUtilityClause(c) ?? ReadLastPowersClause(c);
            if (utility != null) return utility;
            // What a Miss line says doesn't happen: nothing to do ("the target is not blinded", "no ongoing fire damage").
            if (Regex.IsMatch(c, @"^(?:the target is not (?:blinded|dazed|slowed|immobilized|weakened|pushed|pushed or immobilized|knocked prone)|no ongoing(?: \w+)? damage|the target gains no vulnerability)$", I))
                return new List<EffectStep>();
            // Elven accuracy: "Use the second roll, even if it is lower" (how every reroll here works).
            if (Regex.IsMatch(c, @"^use the second roll, even if it['\u2019]s lower$", I))
                return new List<EffectStep>();
            // How cause fear's flight goes, which Movement.FleePath follows (Brief 08 G7).
            if (Regex.IsMatch(c, @"^(?:the fleeing target avoids unsafe squares and difficult terrain if it can|this movement provokes opportunity attacks)$", I))
                return new List<EffectStep>();
            if (Regex.IsMatch(c, @"^make (?:a|the) secondary attack(?: against the target)?$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.SecondaryAttack } };
            // Sudden strike: "You shift 1 square and make a secondary attack against the target".
            m = Regex.Match(c, @"^you shift (?<n>\d+) squares? and make a secondary attack against the target$", I);
            if (m.Success)
                return new List<EffectStep>
                {
                    new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.User, Distance = Int(m.Groups["n"]) },
                    new EffectStep { Kind = StepKind.SecondaryAttack },
                };
            if (Regex.IsMatch(c, @"^switch places with a willing adjacent ally$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.SwapWithAlly, Applies = StepTarget.User } };
            // "Half damage, no ongoing damage" (the Miss line of hunter's bear trap).
            if (Regex.IsMatch(c, @"^half damage, no ongoing damage$", I)) return new List<EffectStep> { new EffectStep { Kind = StepKind.HalfDamage } };
            // Two-fanged strike: "If both attacks hit, you deal extra damage equal to your Wisdom modifier".
            m = Regex.Match(c, $@"^if both attacks hit, you deal extra damage equal to your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Conditional, When = StepCondition.BothAttacksHit,
                    Steps = { new EffectStep { Kind = StepKind.Damage, Ability = ParseAbility(m.Groups["a"].Value) } } } };
            // Damage that depends on the attack: "1[W] + Strength modifier damage (melee) or 1[W] + Dexterity modifier damage (ranged)".
            m = Regex.Match(c, $@"^(?<x>.+? damage) \(melee\) or .+? \+ (?<b>{AbilityWord}) modifier(?: {TypeWord})? damage \(ranged\)$", I);
            if (m.Success)
            {
                var melee = ReadSingle(m.Groups["x"].Value);
                if (melee == null || melee.Kind != StepKind.Damage) return null;
                melee.RangedAbility = ParseAbility(m.Groups["b"].Value);
                return new List<EffectStep> { melee };
            }
            // "the target is slowed and takes ongoing 5 damage (save ends both)", "the target is slowed and grants combat
            // advantage to you (save ends both)", "the target grants combat advantage to you until the end of your next turn".
            m = Regex.Match(c, $@"^the target (?:is (?<c>slowed|dazed|immobilized|weakened|blinded) and )?(?:takes ongoing (?<n>\d+)(?: (?<t>{TypeWord}))? damage|(?<ca>grants combat advantage to you(?<side> and your allies)?)) (?:\(save ends both\)|{Duration})$", I);
            if (m.Success && (m.Groups["c"].Success || m.Groups["ca"].Success))
            {
                var s = new EffectStep
                {
                    Kind = StepKind.Condition,
                    CombatAdvantageToUser = m.Groups["ca"].Success,
                    CombatAdvantageToSide = m.Groups["side"].Success,
                    Amount = m.Groups["n"].Success ? Int(m.Groups["n"]) : 0,
                    Types = Types(m.Groups["t"]),
                    Duration = m.Groups["dur"].Success ? ParseDuration(m.Groups["dur"].Value) : DurationKind.SaveEnds,
                };
                if (m.Groups["c"].Success) s.Conditions.Add(ParseCondition(m.Groups["c"].Value));
                return new List<EffectStep> { s };
            }

            // Ongoing damage with more than a number, and what ends with it: "the target takes ongoing 5 damage and a –2 penalty to AC
            // (save ends both)", "ongoing damage equal to 5 + your Strength modifier and grants combat advantage to you (save ends both)",
            // "ongoing 5 poison damage and is slowed (save ends both)".
            m = Regex.Match(c, $@"^the target takes ongoing (?:(?<n>\d+)(?: \+ (?<a>{AbilityWord}) modifier)?(?: (?<t>{TypeWord}))? damage|damage equal to (?<n2>\d+) \+ your (?<a2>{AbilityWord}) modifier) and (?:a [–-](?<pen>\d+) penalty to (?<pd>AC|Fortitude|Reflex|Will|all defenses)|(?<ca>grants combat advantage to you)|is (?<c>slowed|dazed|immobilized|weakened|blinded)) \(save ends both\)$", I);
            if (m.Success)
            {
                var s = new EffectStep
                {
                    Kind = StepKind.Condition, Duration = DurationKind.SaveEnds, Types = Types(m.Groups["t"]),
                    Amount = Int(m.Groups["n"].Success ? m.Groups["n"] : m.Groups["n2"]),
                    CombatAdvantageToUser = m.Groups["ca"].Success,
                };
                if (m.Groups["a"].Success) s.Ability = ParseAbility(m.Groups["a"].Value);
                if (m.Groups["a2"].Success) s.Ability = ParseAbility(m.Groups["a2"].Value);
                if (m.Groups["c"].Success) s.Conditions.Add(ParseCondition(m.Groups["c"].Value));
                if (m.Groups["pen"].Success)
                {
                    s.DefensePenalty = Int(m.Groups["pen"]);
                    if (!m.Groups["pd"].Value.StartsWith("all", StringComparison.OrdinalIgnoreCase)) s.Defense = ParseDefense(m.Groups["pd"].Value);
                }
                return new List<EffectStep> { s };
            }

            // "the target is slowed and cannot shift until end of your next turn"
            m = Regex.Match(c, $@"^(?<a>the target is (?:slowed|dazed|immobilized|weakened)) and cannot shift {Duration}$", I);
            if (m.Success)
            {
                var first = ReadSingle(m.Groups["a"].Value + " " + m.Groups["dur"].Value);
                if (first == null) return null;
                return new List<EffectStep> { first, new EffectStep { Kind = StepKind.PreventShift, Duration = ParseDuration(m.Groups["dur"].Value) } };
            }

            // "If you marked the target, it takes a –2 penalty...", "If you marked the target, you gain a bonus to the damage roll..."
            m = Regex.Match(c, @"^if you marked the target, (?<rest>.+)$", I);
            if (m.Success)
            {
                string rest = Regex.Replace(m.Groups["rest"].Value, @"^it ", "the target ", I);
                var inner = ReadClause(rest);
                return inner == null ? null : new List<EffectStep> { new EffectStep { Kind = StepKind.Conditional, When = StepCondition.TargetMarkedByUser, Steps = inner } };
            }
            // Holy strike: "you gain a bonus to the damage roll equal to your Wisdom modifier" is extra damage to the target.
            m = Regex.Match(c, $@"^you gain a bonus to the damage roll equal to your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success) return new List<EffectStep> { new EffectStep { Kind = StepKind.Damage, Ability = ParseAbility(m.Groups["a"].Value) } };

            // Villain's menace: "you gain a +2 power bonus to attack rolls and a +4 power bonus to damage rolls against the target until the end of the encounter".
            m = Regex.Match(c, $@"^(?:you )?gain a \+(?<a>\d+) power bonus to attack rolls and a \+(?<d>\d+) power bonus to damage rolls against the target {Duration}$", I);
            if (m.Success)
            {
                var dur = ParseDuration(m.Groups["dur"].Value);
                return new List<EffectStep>
                {
                    new EffectStep { Kind = StepKind.AttackModifier, Applies = StepTarget.User, Amount = Int(m.Groups["a"]), PowerBonus = true, AgainstTarget = true, Duration = dur },
                    new EffectStep { Kind = StepKind.DamageModifier, Applies = StepTarget.User, Amount = Int(m.Groups["d"]), PowerBonus = true, AgainstTarget = true, Duration = dur },
                };
            }

            // Power bonuses to attack rolls or defenses, for you, allies or both.
            m = Regex.Match(c, $@"^{Who} gains? a (?:\+(?<n>\d+) )?power bonus to (?<what>his or her next attack roll|(?:melee )?attack rolls|AC and Reflex(?: defense)?|AC|all defenses|Fortitude|Reflex|Will)(?<vs> against the target(?:['’]s attacks)?)?(?: equal to (?:(?<base>\d+) \+ )?your (?<ab>{AbilityWord}) modifier)?(?: {Duration})?$", I);
            if (m.Success && (m.Groups["n"].Success || m.Groups["ab"].Success))
            {
                string what = m.Groups["what"].Value.ToLowerInvariant();
                bool next = what.StartsWith("his or her next");
                // A bonus to "his or her next attack roll" ends once that roll is made, or at the end of the encounter.
                if (!m.Groups["dur"].Success && !next) return null;
                var s = new EffectStep
                {
                    Kind = what.Contains("attack") ? StepKind.AttackModifier : StepKind.DefenseModifier,
                    Amount = m.Groups["n"].Success ? Int(m.Groups["n"]) : m.Groups["base"].Success ? Int(m.Groups["base"]) : 0,
                    Ability = m.Groups["ab"].Success ? ParseAbility(m.Groups["ab"].Value) : (Ability?)null,
                    PowerBonus = true,
                    AgainstTarget = m.Groups["vs"].Success,
                    MeleeOnly = what.StartsWith("melee"),
                    NextAttackOnly = next,
                    Duration = m.Groups["dur"].Success ? ParseDuration(m.Groups["dur"].Value) : DurationKind.EndOfEncounter,
                };
                bool both = what.StartsWith("ac and reflex");
                if (s.Kind == StepKind.DefenseModifier && what != "all defenses") s.Defense = both ? DefenseKind.AC : ParseDefense(what);
                SetWho(m, s);
                if (!both) return new List<EffectStep> { s };
                var reflex = new EffectStep { Kind = s.Kind, Amount = s.Amount, Ability = s.Ability, PowerBonus = true, AgainstTarget = s.AgainstTarget, Duration = s.Duration, Defense = DefenseKind.Reflex };
                SetWho(m, reflex);
                return new List<EffectStep> { s, reflex };
            }

            // "the target takes a penalty to attack rolls equal to your Wisdom modifier until the end of your next turn"
            m = Regex.Match(c, $@"^the target takes a penalty to attack rolls equal to your (?<ab>{AbilityWord}) modifier {Duration}$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.AttackModifier, Ability = ParseAbility(m.Groups["ab"].Value), Penalty = true, Duration = ParseDuration(m.Groups["dur"].Value) } };

            // Healing surges: "you can spend a healing surge", "one ally within 5 squares of you can spend a healing surge",
            // "The target can spend a healing surge and regain an additional 1d6 hit points".
            m = Regex.Match(c, $@"^{Who} can spend a healing surge(?: and regain an additional (?<d>\d+d\d+) hit points)?$", I);
            if (m.Success)
            {
                var s = new EffectStep { Kind = StepKind.SpendHealingSurge, Dice = m.Groups["d"].Success ? m.Groups["d"].Value : null };
                SetWho(m, s);
                return new List<EffectStep> { s };
            }

            // Temporary hit points for you or allies.
            m = Regex.Match(c, $@"^{Who} gains? temporary hit points equal to (?:(?<n>\d+) \+ )?your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success && m.Groups["who"].Value.ToLowerInvariant() != "you")
            {
                var s = new EffectStep { Kind = StepKind.TemporaryHitPoints, Amount = m.Groups["n"].Success ? Int(m.Groups["n"]) : 0, Ability = ParseAbility(m.Groups["a"].Value) };
                SetWho(m, s);
                return new List<EffectStep> { s };
            }

            // Allies attacking and moving (warlord.md PHB pp. 145–146; fighter.md "Covering Attack"; paladin.md "Piercing
            // Smite"; cleric.md "Sacred Flame").
            if (Regex.IsMatch(c, @"^one of your allies can take a free action to make a melee basic attack against the target$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.AllyBasicAttack, Applies = StepTarget.OneAlly } };
            if (Regex.IsMatch(c, @"^one ally adjacent to the target makes a melee basic attack against it as a free action$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.AllyBasicAttack, Applies = StepTarget.AllyAdjacentToTarget } };
            m = Regex.Match(c, @"^an ally adjacent to the target can shift (?<n>\d+) squares?$", I);
            if (m.Success) return new List<EffectStep> { new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.AllyAdjacentToTarget, Distance = Int(m.Groups["n"]), Optional = true } };
            m = Regex.Match(c, @"^you slide an adjacent ally (?<n>\d+) squares?$", I);
            if (m.Success) return new List<EffectStep> { new EffectStep { Kind = StepKind.Slide, Applies = StepTarget.OneAlly, Within = 1, Distance = Int(m.Groups["n"]) } };
            m = Regex.Match(c, $@"^whenever you or an ally within (?<r>\d+) squares of you makes a successful attack, the attacker slides an adjacent ally (?<n>\d+) squares? {Duration}$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.SlideAllyAfterHit, Applies = StepTarget.User, Amount = Int(m.Groups["r"]), Distance = Int(m.Groups["n"]), Duration = ParseDuration(m.Groups["dur"].Value) } };
            if (Regex.IsMatch(c, @"^you \(only if you are adjacent to the target\) or one ally adjacent to the target can take a free action to swap places with it, sliding it 1 square and shifting 1 square$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.SwapWithTarget } };
            m = Regex.Match(c, $@"^the target and a number of enemies adjacent to you equal to your (?<a>{AbilityWord}) modifier are marked {Duration}$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Mark, Applies = StepTarget.AdjacentEnemiesOtherThanTarget, Ability = ParseAbility(m.Groups["a"].Value), Duration = ParseDuration(m.Groups["dur"].Value) } };
            m = Regex.Match(c, $@"^one ally you can see chooses either to gain temporary hit points equal to your (?<a>{AbilityWord}) modifier \+ one-half your level or to make a saving throw$", I);
            if (m.Success)
                return new List<EffectStep>
                {
                    new EffectStep
                    {
                        Kind = StepKind.AllyChoice, Applies = StepTarget.OneAlly,
                        Steps = { new EffectStep { Kind = StepKind.TemporaryHitPoints, Applies = StepTarget.OneAlly, Ability = ParseAbility(m.Groups["a"].Value), HalfLevel = true } },
                        Otherwise = { new EffectStep { Kind = StepKind.SavingThrow, Applies = StepTarget.OneAlly } },
                    },
                };

            // Healing as surges: "The target regains hit points as if it had spent two healing surges", "you regain hit points as if
            // you had spent a healing surge" (cure serious wounds, victorious surge).
            m = Regex.Match(c, @"^(?<who>the targets?|you) regains? hit points as if (?:it|they|you) had spent (?<k>a|two|three) healing surges?$", I);
            if (m.Success)
            {
                var heal = new EffectStep { Kind = StepKind.HealAsSurge, Amount = m.Groups["k"].Value.ToLowerInvariant() == "a" ? 1 : m.Groups["k"].Value.ToLowerInvariant() == "two" ? 2 : 3 };
                SetWho(m, heal);
                return new List<EffectStep> { heal };
            }
            // Stand the fallen: "Each ally within 10 squares can spend a healing surge and regains additional hit points equal to your Charisma modifier".
            m = Regex.Match(c, $@"^each ally within (?<r>\d+) squares can spend a healing surge and regains additional hit points equal to your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.SpendHealingSurge, Applies = StepTarget.AlliesNearNotUser, Within = Int(m.Groups["r"]), Ability = ParseAbility(m.Groups["a"].Value) } };
            // Invigorating smite.
            m = Regex.Match(c, $@"^if you are bloodied, you regain hit points equal to (?<n>\d+) \+ your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Conditional, When = StepCondition.UserBloodied,
                    Steps = { new EffectStep { Kind = StepKind.RegainHitPoints, Applies = StepTarget.User, Amount = Int(m.Groups["n"]), Ability = ParseAbility(m.Groups["a"].Value) } } } };
            m = Regex.Match(c, $@"^bloodied allies within (?<r>\d+) squares of you also regain hit points equal to (?<n>\d+) \+ your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.RegainHitPoints, Applies = StepTarget.BloodiedAlliesWithin, Within = Int(m.Groups["r"]),
                    Amount = Int(m.Groups["n"]), Ability = ParseAbility(m.Groups["a"].Value) } };
            // Iron bulwark.
            m = Regex.Match(c, $@"^you gain a \+(?<a>\d+) power bonus to AC \(or a \+(?<b>\d+) bonus if you['’]re using a shield\) {Duration}$", I);
            if (m.Success)
            {
                EffectStep Bonus(string n) => new EffectStep { Kind = StepKind.DefenseModifier, Applies = StepTarget.User, Defense = DefenseKind.AC, Amount = int.Parse(n), PowerBonus = true, Duration = ParseDuration(m.Groups["dur"].Value) };
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Conditional, When = StepCondition.UserUsingShield,
                    Steps = { Bonus(m.Groups["b"].Value) }, Otherwise = { Bonus(m.Groups["a"].Value) } } };
            }
            // Trickster's blade: "Add your Charisma modifier to your AC until the start of your next turn".
            m = Regex.Match(c, $@"^add your (?<a>{AbilityWord}) modifier to your (?<d>AC|Fortitude|Reflex|Will) {Duration}$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.DefenseModifier, Applies = StepTarget.User, Defense = ParseDefense(m.Groups["d"].Value),
                    Ability = ParseAbility(m.Groups["a"].Value), Duration = ParseDuration(m.Groups["dur"].Value) } };
            // Imperiling strike: "the target takes a –1 penalty to AC and Reflex defense until the end of your next turn".
            m = Regex.Match(c, $@"^the target takes a [–-](?<n>\d+) penalty to (?<d1>AC|Fortitude|Reflex|Will) and (?<d2>AC|Fortitude|Reflex|Will)(?: defense)? {Duration}$", I);
            if (m.Success)
                return new List<EffectStep>
                {
                    new EffectStep { Kind = StepKind.DefenseModifier, Amount = -Int(m.Groups["n"]), Defense = ParseDefense(m.Groups["d1"].Value), Duration = ParseDuration(m.Groups["dur"].Value) },
                    new EffectStep { Kind = StepKind.DefenseModifier, Amount = -Int(m.Groups["n"]), Defense = ParseDefense(m.Groups["d2"].Value), Duration = ParseDuration(m.Groups["dur"].Value) },
                };
            // Command: "you can choose to knock the target prone or slide the target a number of squares equal to 3 + your Charisma modifier".
            m = Regex.Match(c, $@"^you can choose to knock the target prone or slide the target a number of squares equal to (?<n>\d+) \+ your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.ChooseOne, Options =
                {
                    new EffectStep { Kind = StepKind.Condition, Conditions = { Condition.Prone }, Duration = DurationKind.UntilRemoved },
                    new EffectStep { Kind = StepKind.Slide, Distance = Int(m.Groups["n"]), DistanceAbility = ParseAbility(m.Groups["a"].Value) },
                } } };
            // Daunting light: "One ally you can see gains combat advantage against the target until the end of your next turn".
            m = Regex.Match(c, $@"^one ally you can see gains combat advantage against the target {Duration}$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.AllyCombatAdvantage, Applies = StepTarget.OneAlly, Duration = ParseDuration(m.Groups["dur"].Value) } };
            // Warlord's strike.
            m = Regex.Match(c, $@"^all of your allies gain a \+(?<n>\d+) bonus to damage rolls against the target {Duration}$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.DamageModifier, Applies = StepTarget.Allies, Amount = Int(m.Groups["n"]), AgainstTarget = true, Duration = ParseDuration(m.Groups["dur"].Value) } };
            // Steel monsoon: "one ally within 5 squares of you can shift 1 square as a free action".
            m = Regex.Match(c, @"^one ally within (?<r>\d+) squares of you can shift (?<n>\d+) squares? as a free action$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.OneAlly, Within = Int(m.Groups["r"]), Distance = Int(m.Groups["n"]), Optional = true } };
            // Inspiring war cry, turning point.
            m = Regex.Match(c, @"^one ally who can hear you and is within (?<r>\d+) squares of you makes a saving throw$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.SavingThrow, Applies = StepTarget.OneAlly, Within = Int(m.Groups["r"]) } };
            m = Regex.Match(c, @"^you or one ally within (?<r>\d+) squares(?: of you)? makes a saving throw$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.SavingThrow, Applies = StepTarget.UserOrOneAlly, Within = Int(m.Groups["r"]) } };
            // Blazing beacon: "all ranged attack rolls against the target gain a +4 power bonus until the end of your next turn".
            m = Regex.Match(c, $@"^all (?<k>ranged )?attack rolls against the target gain a \+(?<n>\d+) power bonus {Duration}$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.AttackBonusAgainst, Amount = Int(m.Groups["n"]), RangedOnly = m.Groups["k"].Success, PowerBonus = true, Duration = ParseDuration(m.Groups["dur"].Value) } };
            // Fiery bolt: damage to the creatures around the target.
            m = Regex.Match(c, @"^creatures adjacent to the target take (?<rest>.+ damage)$", I);
            if (m.Success)
            {
                var around = ReadSingle(m.Groups["rest"].Value);
                if (around != null && around.Kind == StepKind.Damage)
                {
                    around.Applies = StepTarget.CreaturesAdjacentToTarget;
                    return new List<EffectStep> { around };
                }
            }
            // Bait and switch: "you switch places with the target and can then shift 1 square".
            m = Regex.Match(c, @"^you switch places with the target and can then shift (?<n>\d+) squares?$", I);
            if (m.Success)
                return new List<EffectStep>
                {
                    new EffectStep { Kind = StepKind.SwitchPlaces, Applies = StepTarget.Target },
                    new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.User, Distance = Int(m.Groups["n"]), Optional = true },
                };
            // Otherwind stride.
            m = Regex.Match(c, @"^you teleport (?<n>\d+) squares?$", I);
            if (m.Success) return new List<EffectStep> { new EffectStep { Kind = StepKind.Teleport, Applies = StepTarget.User, Distance = Int(m.Groups["n"]) } };

            var hook = ReadHook(c);
            if (hook != null) return new List<EffectStep> { hook };

            var single = ReadSingle(c);
            if (single != null) return new List<EffectStep> { single };

            // "you push the target 2 squares and knock it prone": two clauses joined by "and".
            m = Regex.Match(c, @"^(?<l>(?:you|the target) .+?) and (?<r>knock it prone|it is knocked prone|the target is knocked prone)$", I);
            if (m.Success)
            {
                var left = ReadClause(m.Groups["l"].Value);
                if (left != null)
                {
                    left.Add(new EffectStep { Kind = StepKind.Condition, Conditions = { Condition.Prone }, Duration = DurationKind.UntilRemoved });
                    return left;
                }
            }
            return null;
        }

        /// <summary>
        /// Lines that wait for an event (Brief 08 step 3): rogue.md "Riposte Strike", "Trick Strike"; warlock.md "Hellish
        /// Rebuke", "Dire Radiance", "Armor of Agathys"; paladin.md "On Pain of Death"; warlord.md "Viper's Strike", "Pin
        /// the Foe"; ranger.md "Hit and Run".
        /// </summary>
        private static EffectStep ReadHook(string c)
        {
            Match m;
            if ((m = Regex.Match(c, $@"^if the target attacks you before the start of your next turn, you make your riposte against the target as an immediate interrupt: a (?<a>{AbilityWord}) vs\. (?<d>AC|Fortitude|Reflex|Will) attack that deals (?<w>\d)\[W\] \+ (?<a2>{AbilityWord}) modifier damage$", I)).Success)
                return new EffectStep { Kind = StepKind.Hook, Hook = EffectHook.Riposte, Applies = StepTarget.Target, Ability = ParseAbility(m.Groups["a"].Value),
                    Defense = ParseDefense(m.Groups["d"].Value), WeaponDice = Int(m.Groups["w"]), Duration = DurationKind.StartOfNextTurn };
            if ((m = Regex.Match(c, $@"^the first time you take damage before the end of your next turn, the target takes (?<d>\d+d\d+) \+ (?<a>{AbilityWord}) modifier(?: (?<t>{TypeWord}))? damage$", I)).Success)
                return new EffectStep { Kind = StepKind.Hook, Hook = EffectHook.DamagedRetaliation, Applies = StepTarget.User, Dice = m.Groups["d"].Value,
                    Ability = ParseAbility(m.Groups["a"].Value), Types = Types(m.Groups["t"]), Duration = DurationKind.EndOfNextTurn };
            if ((m = Regex.Match(c, $@"^the first time the target moves closer to you on its next turn, it takes an extra (?<d>\d+d\d+) \+ (?<a>{AbilityWord}) or (?<b>{AbilityWord}) modifier damage$", I)).Success)
                return new EffectStep { Kind = StepKind.Hook, Hook = EffectHook.MovesCloserDamage, Applies = StepTarget.Target, TargetsTurn = true, Dice = m.Groups["d"].Value,
                    AbilityOptions = { ParseAbility(m.Groups["a"].Value), ParseAbility(m.Groups["b"].Value) }, Duration = DurationKind.EndOfNextTurn };
            if ((m = Regex.Match(c, @"^once per round, the target takes (?<d>\d+d\d+) damage after making any attacks on its turn \(save ends\)$", I)).Success)
                return new EffectStep { Kind = StepKind.Hook, Hook = EffectHook.AfterAttackingDamage, Applies = StepTarget.Target, Dice = m.Groups["d"].Value, Duration = DurationKind.SaveEnds };
            if ((m = Regex.Match(c, $@"^an enemy that starts its turn adjacent to you takes (?<d>\d+d\d+) \+ (?<a>{AbilityWord}) modifier(?: (?<t>{TypeWord}))? damage {Duration}$", I)).Success)
                return new EffectStep { Kind = StepKind.Hook, Hook = EffectHook.StartsTurnAdjacentDamage, Applies = StepTarget.User, Dice = m.Groups["d"].Value,
                    Ability = ParseAbility(m.Groups["a"].Value), Types = Types(m.Groups["t"]), Duration = ParseDuration(m.Groups["dur"].Value) };
            if (Regex.IsMatch(c, @"^if the target shifts before the start of your next turn, it provokes an opportunity attack from an ally of your choice$", I))
                return new EffectStep { Kind = StepKind.Hook, Hook = EffectHook.ProvokesOnShift, Applies = StepTarget.Target, Duration = DurationKind.StartOfNextTurn };
            if (Regex.IsMatch(c, @"^if you move in the same turn after this attack, leaving the first square adjacent to the target does not provoke an opportunity attack from the target$", I))
                return new EffectStep { Kind = StepKind.Hook, Hook = EffectHook.NoOpportunityAttackFrom, Applies = StepTarget.User, Duration = DurationKind.EndOfTurn };
            if ((m = Regex.Match(c, $@"^the target cannot shift if at least two of your allies \(or you and one ally\) are adjacent to it {Duration}$", I)).Success)
                return new EffectStep { Kind = StepKind.Hook, Hook = EffectHook.PinnedByTwoEnemies, Applies = StepTarget.Target, Duration = ParseDuration(m.Groups["dur"].Value) };
            // Elven accuracy, second chance, heroic effort (01a_races.md): see StepKind.RollReaction.
            if (Regex.IsMatch(c, @"^(?:reroll the attack roll|the attacker must reroll the attack and use the second roll, even if it is lower)$", I))
                return new EffectStep { Kind = StepKind.RollReaction };
            if ((m = Regex.Match(c, @"^you gain a \+(?<n>\d+) racial bonus to the attack roll or the saving throw$", I)).Success)
                return new EffectStep { Kind = StepKind.RollReaction, Amount = Int(m.Groups["n"]) };
            if (Regex.IsMatch(c, @"^you use your second wind$", I))
                return new EffectStep { Kind = StepKind.SecondWind, Applies = StepTarget.User };
            if ((m = Regex.Match(c, @"^you teleport up to (?<n>\d+) squares?$", I)).Success)
                return new EffectStep { Kind = StepKind.Teleport, Applies = StepTarget.User, Distance = Int(m.Groups["n"]) };
            if ((m = Regex.Match(c, $@"^the target gains vulnerability (?<n>\d+) to (?<t>{TypeWord}) damage {Duration}$", I)).Success)
                return new EffectStep { Kind = StepKind.TypeVulnerability, Amount = Int(m.Groups["n"]), Types = Types(m.Groups["t"]), Duration = ParseDuration(m.Groups["dur"].Value) };
            // Sunder armor (warlord.md PHB p. 148), sign of ill omen, mire the mind, thief of five fates (warlock.md PHB p. 135).
            if ((m = Regex.Match(c, $@"^any attack roll against the target can score a critical hit on a roll of (?<n>\d+)[-–]20 {Duration}$", I)).Success)
                return new EffectStep { Kind = StepKind.CriticalRangeAgainst, Amount = Int(m.Groups["n"]), Duration = ParseDuration(m.Groups["dur"].Value) };
            if (Regex.IsMatch(c, @"^the target must roll twice for its next attack and use the lower of the two rolls$", I))
                return new EffectStep { Kind = StepKind.RollTwiceLower, Duration = DurationKind.EndOfEncounter };
            if ((m = Regex.Match(c, $@"^you and all of your allies in range are invisible to the target {Duration}$", I)).Success)
                return new EffectStep { Kind = StepKind.InvisibleAlliesToTarget, Duration = ParseDuration(m.Groups["dur"].Value) };
            if (Regex.IsMatch(c, @"^the target is subjected to the curse of five fates$", I))
                return new EffectStep { Kind = StepKind.FateCurse, Duration = DurationKind.UntilRemoved };
            // Summons of khirad (warlock.md PHB p. 135), crown of madness (p. 134).
            if ((m = Regex.Match(c, @"^you teleport the target to an unoccupied square within (?<n>\d+) squares of you$", I)).Success)
                return new EffectStep { Kind = StepKind.TeleportTarget, Distance = Int(m.Groups["n"]) };
            if (Regex.IsMatch(c, @"^the target must use a free action to make a melee basic attack against one of its adjacent allies of your choice$", I))
                return new EffectStep { Kind = StepKind.ForcedBasicAttack };
            if (Regex.IsMatch(c, @"^the target is subjected to the dark dream \(save ends\)$", I))
                return new EffectStep { Kind = StepKind.Hook, Hook = EffectHook.MinorActionSlide, Applies = StepTarget.Target, Distance = 1, Duration = DurationKind.SaveEnds };
            // Eyebite (warlock.md PHB p. 132): invisible to the target.
            if (Regex.IsMatch(c, @"^you are invisible to the target until the start of your next turn$", I))
                return new EffectStep { Kind = StepKind.Condition, Applies = StepTarget.Target, InvisibleToTarget = true, Duration = DurationKind.StartOfNextTurn };
            // Cascade of light (cleric.md PHB p. 64).
            if ((m = Regex.Match(c, @"^the target gains vulnerability (?<n>\d+) to all your attacks \(save ends\)$", I)).Success)
                return new EffectStep { Kind = StepKind.Condition, Applies = StepTarget.Target, AttackVulnerability = Int(m.Groups["n"]), Duration = DurationKind.SaveEnds };
            // Beacon of hope (cleric.md PHB p. 64).
            if ((m = Regex.Match(c, @"^you and all your allies in the burst regain (?<n>\d+) hit points$", I)).Success)
                return new EffectStep { Kind = StepKind.RegainHitPoints, Applies = StepTarget.UserAndAlliesInArea, Amount = Int(m.Groups["n"]) };
            if ((m = Regex.Match(c, $@"^your healing powers restore \+(?<n>\d+) hit points {Duration}$", I)).Success)
                return new EffectStep { Kind = StepKind.Condition, Applies = StepTarget.User, HealingPowerBonus = Int(m.Groups["n"]), Duration = ParseDuration(m.Groups["dur"].Value) };
            // Cause fear (cleric.md PHB p. 63; Brief 08 G7).
            if ((m = Regex.Match(c, $@"^the target moves its speed \+ your (?<a>{AbilityWord}) modifier away from you$", I)).Success)
                return new EffectStep { Kind = StepKind.Flee, Applies = StepTarget.Target, Ability = ParseAbility(m.Groups["a"].Value) };
            if ((m = Regex.Match(c, $@"^each time you hit the target you slide it (?<n>\d+) squares? {Duration}$", I)).Success)
                return new EffectStep { Kind = StepKind.Hook, Hook = EffectHook.SlideOnHit, Applies = StepTarget.User, Distance = Int(m.Groups["n"]), Duration = ParseDuration(m.Groups["dur"].Value) };
            return null;
        }

        private static EffectStep ReadSingle(string c)
        {
            Match m;
            // Damage: "2[W] + Strength modifier damage", "1d6 + Charisma or Constitution modifier radiant damage",
            // "2 + Intelligence modifier force damage", "the target takes 1d6 + ... fire damage".
            m = Regex.Match(c, $@"^(?:the target takes )?(?:(?<w>\d)\[W\]|(?<d>\d+d\d+)|(?<f>\d+))(?: \+ (?<a>{AbilityWord})(?: or (?<b>{AbilityWord}))? modifier)?(?: \+ (?<x>{AbilityWord}) modifier)?(?: (?<t>{TypeWord}))? damage$", I);
            if (m.Success) return Damage(m);
            // "Dexterity modifier damage", "Half Strength modifier damage", "Deal damage equal to your Strength modifier".
            m = Regex.Match(c, $@"^(?<half>half )?(?<a>{AbilityWord}) modifier(?: (?<t>{TypeWord}))? damage$", I);
            if (!m.Success) m = Regex.Match(c, $@"^deal damage equal to your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success) return Damage(m);
            if (Regex.IsMatch(c, "^half damage$", I)) return new EffectStep { Kind = StepKind.HalfDamage };

            m = Regex.Match(c, $@"^(?:the target is (?:held )?|the target is knocked )?(?<c1>slowed|dazed|immobilized|weakened|blinded|stunned|prone)(?: and (?<c2>slowed|dazed|immobilized|weakened|blinded|stunned))?(?: 5 feet off the ground)? {Duration}$", I);
            if (m.Success)
            {
                var s = new EffectStep { Kind = StepKind.Condition, Duration = ParseDuration(m.Groups["dur"].Value) };
                s.Conditions.Add(ParseCondition(m.Groups["c1"].Value));
                if (m.Groups["c2"].Success) s.Conditions.Add(ParseCondition(m.Groups["c2"].Value));
                return s;
            }
            if (Regex.IsMatch(c, "^(?:you knock the target prone|the target is knocked prone)$", I))
                return new EffectStep { Kind = StepKind.Condition, Conditions = { Condition.Prone }, Duration = DurationKind.UntilRemoved };
            m = Regex.Match(c, $@"^the target is marked {Duration}$", I);
            if (m.Success) return new EffectStep { Kind = StepKind.Mark, Duration = ParseDuration(m.Groups["dur"].Value) };

            m = Regex.Match(c, $@"^(?:the target takes )?ongoing (?:(?<n>\d+)(?: \+ (?<a>{AbilityWord}) modifier)?(?: (?<t>{TypeWord}))? damage|damage equal to (?<n2>\d+) \+ your (?<a2>{AbilityWord}) modifier) \(save ends\)$", I);
            if (m.Success)
                return new EffectStep
                {
                    Kind = StepKind.OngoingDamage, Amount = Int(m.Groups["n"].Success ? m.Groups["n"] : m.Groups["n2"]), Types = Types(m.Groups["t"]), Duration = DurationKind.SaveEnds,
                    Ability = m.Groups["a"].Success ? ParseAbility(m.Groups["a"].Value) : m.Groups["a2"].Success ? ParseAbility(m.Groups["a2"].Value) : (Ability?)null,
                };

            // Channel Divinity effects (cleric.md "Cleric Feature Powers (PHB p. 62)"; paladin.md PHB p. 91).
            m = Regex.Match(c, @"^you gain a \+(?<n>\d+) bonus to your next attack roll or saving throw before the end of your next turn$", I);
            if (m.Success) return new EffectStep { Kind = StepKind.NextRollBonus, Applies = StepTarget.User, Amount = Int(m.Groups["n"]), Duration = DurationKind.EndOfNextTurn };
            m = Regex.Match(c, $@"^the target makes a saving throw(?: with a (?:power )?bonus equal to your (?<a>{AbilityWord}) modifier| with a \+(?<n>\d+) bonus)?$", I);
            if (m.Success) return new EffectStep { Kind = StepKind.SavingThrow, Amount = m.Groups["n"].Success ? Int(m.Groups["n"]) : 0, Ability = m.Groups["a"].Success ? ParseAbility(m.Groups["a"].Value) : (Ability?)null };
            m = Regex.Match(c, $@"^apply your (?<a>{AbilityWord}) modifier as extra damage on your next attack this turn$", I);
            if (m.Success) return new EffectStep { Kind = StepKind.NextAttackDamage, Applies = StepTarget.User, Ability = ParseAbility(m.Groups["a"].Value), Duration = DurationKind.EndOfTurn };

            m = Regex.Match(c, $@"^you (?<k>push|pull|slide) the target (?:(?<n>\d+) squares?|a number of squares equal to (?:(?<base>\d+) \+ )?your (?<a>{AbilityWord}) modifier)$", I);
            if (m.Success)
            {
                var kind = m.Groups["k"].Value.ToLowerInvariant();
                return new EffectStep
                {
                    Kind = kind == "push" ? StepKind.Push : kind == "pull" ? StepKind.Pull : StepKind.Slide,
                    Distance = m.Groups["n"].Success ? Int(m.Groups["n"]) : m.Groups["base"].Success ? Int(m.Groups["base"]) : 0,
                    DistanceAbility = m.Groups["a"].Success ? ParseAbility(m.Groups["a"].Value) : (Ability?)null,
                };
            }
            if (Regex.IsMatch(c, @"^the target regains hit points as if it had spent a healing surge$", I))
                return new EffectStep { Kind = StepKind.HealAsSurge };
            if (Regex.IsMatch(c, @"^shift up to twice your speed$", I))
                return new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.User, SpeedTimes = 2 };
            m = Regex.Match(c, @"^you can teleport (?<n>\d+) squares?$", I);
            if (m.Success) return new EffectStep { Kind = StepKind.Teleport, Applies = StepTarget.User, Distance = Int(m.Groups["n"]) };
            if (Regex.IsMatch(c, @"^you can shift (?:up to your speed|a number of squares equal to your speed)$", I))
                return new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.User, SpeedTimes = 1, Optional = true };
            m = Regex.Match(c, @"^you can shift (?<n>\d+) squares?$", I);
            if (m.Success) return new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.User, Distance = Int(m.Groups["n"]), Optional = true };

            m = Regex.Match(c, @"^you gain (?<n>\d+) temporary hit points$", I);
            if (m.Success) return new EffectStep { Kind = StepKind.TemporaryHitPoints, Applies = StepTarget.User, Amount = Int(m.Groups["n"]) };
            m = Regex.Match(c, $@"^you gain temporary hit points equal to (?:(?<d>\d+d\d+) \+ |(?<n>\d+) \+ )?your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success)
                return new EffectStep { Kind = StepKind.TemporaryHitPoints, Applies = StepTarget.User, Dice = m.Groups["d"].Success ? m.Groups["d"].Value : null,
                    Amount = m.Groups["n"].Success ? Int(m.Groups["n"]) : 0, Ability = ParseAbility(m.Groups["a"].Value) };

            m = Regex.Match(c, $@"^the target takes a [–-](?<n>\d+) penalty to attack rolls {Duration}$", I);
            if (m.Success) return new EffectStep { Kind = StepKind.AttackModifier, Amount = -Int(m.Groups["n"]), Duration = ParseDuration(m.Groups["dur"].Value) };
            m = Regex.Match(c, $@"^the target takes a [–-](?<n>\d+) penalty to (?<d>AC|Fortitude|Reflex|Will)(?: defense)? {Duration}$", I);
            if (m.Success)
                return new EffectStep { Kind = StepKind.DefenseModifier, Amount = -Int(m.Groups["n"]), Defense = ParseDefense(m.Groups["d"].Value), Duration = ParseDuration(m.Groups["dur"].Value) };
            return null;
        }

        /// <summary>
        /// Effect paragraphs read as one step, because their sentences only make sense together: divine challenge and lay on
        /// hands (paladin.md "Paladin Feature Powers (PHB p. 91)").
        /// </summary>
        private static EffectStep WholeEffect(string text)
        {
            var t = Regex.Replace(text.Trim(), @"\s+", " ");
            var m = Regex.Match(t, $@"^You mark the target\. The mark lasts until you use this power again\. The mark also ends at the end of your turn if you didn't engage the target, meaning you neither attacked it during your turn nor are adjacent to it at the end of your turn\. Until the mark ends, the target takes radiant damage the first time each round when it targets any of your allies with an attack power that doesn't include you as a target\. The damage equals (?<n>\d+) \+ your (?<a>{AbilityWord}) modifier\.?$", I);
            if (m.Success)
                return new EffectStep { Kind = StepKind.DivineChallenge, Amount = Int(m.Groups["n"]), Ability = ParseAbility(m.Groups["a"].Value), Types = DamageTypes.Radiant };
            if (Regex.IsMatch(t, @"^You spend a healing surge but regain no hit points\. Instead, the target regains hit points as if it had spent a healing surge\. You must have at least one healing surge remaining to use this power\.?$", I))
                return new EffectStep { Kind = StepKind.TransferSurge };
            return null;
        }

        /// <summary>Class features named by rider lines (02 §5: "Some powers also give pact-specific bonuses").</summary>
        private static readonly Dictionary<string, ClassFeature> RiderFeatures = new Dictionary<string, ClassFeature>
        {
            ["Fey Pact"] = ClassFeature.FeyPact,
            ["Infernal Pact"] = ClassFeature.InfernalPact,
            ["Star Pact"] = ClassFeature.StarPact,
            ["Artful Dodger"] = ClassFeature.ArtfulDodger,
            ["Brutal Scoundrel"] = ClassFeature.BrutalScoundrel,
            ["Inspiring Presence"] = ClassFeature.InspiringPresence,
            ["Tactical Presence"] = ClassFeature.TacticalPresence,
            ["Covenant of Preservation"] = ClassFeature.CovenantOfPreservation,
            ["Covenant of Wrath"] = ClassFeature.CovenantOfWrath,
        };

        /// <summary>
        /// A rider line that changes a number on the Hit line: the forced-move distance, a penalty or bonus, temporary hit
        /// points, or a bonus to the damage roll. Returns false if the line or its Hit step isn't recognised.
        /// </summary>
        private static bool ReadFeatureRider(string label, string text, PowerDefinition def, AttackDefinition attack = null, List<EffectStep> hit = null)
        {
            attack = attack ?? def.Attack;
            hit = hit ?? def.Hit;
            if (!RiderFeatures.TryGetValue(label, out var feature)) return false;
            var t = text.Trim().TrimEnd('.');
            Match m;
            EffectStep Last(params StepKind[] kinds) => hit.LastOrDefault(s => kinds.Contains(s.Kind));
            FeatureRider Rider(Match x, bool negative = false) => new FeatureRider
            {
                Feature = feature,
                Amount = x.Groups["n"].Success ? (negative ? -1 : 1) * Int(x.Groups["n"]) : 0,
                Ability = ParseAbility(x.Groups["a"].Value),
                Penalty = negative,
            };
            EffectStep step = null;
            FeatureRider rider = null;
            if ((m = Regex.Match(t, $@"^You (?:slide|push|pull) the target a number of squares equal to (?:(?<n>\d+) \+ )?your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                step = Last(StepKind.Slide, StepKind.Push, StepKind.Pull);
                rider = Rider(m);
            }
            else if ((m = Regex.Match(t, $@"^The number of squares you (?:slide|push|pull|teleport) (?:the target|each target) equals (?:(?<n>\d+) \+ )?your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                // Covenant riders (invoker): the distance of the power's own forced move or teleport.
                step = Last(StepKind.Slide, StepKind.Push, StepKind.Pull, StepKind.TeleportTarget) ?? def.Effect.LastOrDefault(x => x.Kind == StepKind.Teleport || x.Kind == StepKind.TeleportTarget);
                rider = Rider(m);
            }
            else if ((m = Regex.Match(t, $@"^You also push the target a number of squares equal to your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                // A push only the covenant gives (thunder of judgment).
                hit.Add(new EffectStep { Kind = StepKind.Push, Rider = Rider(m) });
                return true;
            }
            else if ((m = Regex.Match(t, $@"^The bonus to (?:attack rolls|AC|Fortitude|Reflex|Will)(?: defense)? equals (?:(?<n>\d+) \+ )?your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                // Covenant of Preservation: the ally bonus is 1 + the ability modifier instead of the printed number.
                step = Last(StepKind.AttackModifier, StepKind.DefenseModifier);
                rider = Rider(m);
            }
            else if ((m = Regex.Match(t, $@"^The penalty to (?:attack rolls|AC|Fortitude|Reflex|Will)(?: defense)? is equal to (?:(?<n>\d+) \+ )?your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                step = Last(StepKind.AttackModifier, StepKind.DefenseModifier);
                rider = Rider(m, negative: true);
            }
            else if ((m = Regex.Match(t, $@"^The (?:power )?bonus to (?:attack rolls|damage rolls|AC)(?: that you grant)? equals (?:(?<n>\d+) \+ )?your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                step = Last(StepKind.AttackModifier, StepKind.DefenseModifier, StepKind.DamageModifier);
                rider = Rider(m);
            }
            else if ((m = Regex.Match(t, $@"^You gain temporary hit points equal to (?:(?<n>\d+) \+ )?your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                step = Last(StepKind.TemporaryHitPoints);
                rider = Rider(m);
            }
            else if ((m = Regex.Match(t, $@"^You gain a bonus to the damage roll equal to your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                step = Last(StepKind.Damage);
                rider = new FeatureRider { Feature = feature, ExtraAbility = ParseAbility(m.Groups["a"].Value) };
            }
            else if ((m = Regex.Match(t, $@"^(?:You gain|Gain) a bonus to (?:each attack['’]s|the) damage roll equal to your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                step = Last(StepKind.Damage);
                rider = new FeatureRider { Feature = feature, ExtraAbility = ParseAbility(m.Groups["a"].Value) };
            }
            else if ((m = Regex.Match(t, $@"^You gain a bonus to the attack roll(?: for the secondary attack)? equal to your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                // A bonus to the attack roll: the attack carries it, for users with the feature.
                if (attack == null) return false;
                attack.ConditionalBonus = new ConditionalAttackBonus { Feature = feature, Ability = ParseAbility(m.Groups["a"].Value) };
                return true;
            }
            else if ((m = Regex.Match(t, $@"^When the target rolls twice, it takes a penalty to both rolls equal to your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                step = Last(StepKind.RollTwiceLower);
                rider = Rider(m, negative: true);
            }
            else if (Regex.IsMatch(t, $@"^You gain a power bonus to Stealth checks equal to your {AbilityWord} modifier until the end of the encounter$", I))
                return true; // Mire the mind's fey pact: skill checks are no part of combat here (Brief 08 G3).
            else if ((m = Regex.Match(t, $@"^The ally gains a bonus to the attack roll equal to your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                step = Last(StepKind.AllyFreeBasicAttack);
                rider = Rider(m);
            }
            else if ((m = Regex.Match(t, $@"^The penalty to AC and Reflex defense is equal to your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                var both = hit.Where(x => x.Kind == StepKind.DefenseModifier).ToList();
                if (both.Count == 0) return false;
                foreach (var b in both) b.Rider = Rider(m, negative: true);
                return true;
            }
            else if ((m = Regex.Match(t, $@"^Creatures adjacent to the target take extra (?:{TypeWord} )?damage equal to your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                step = hit.LastOrDefault(x => x.Kind == StepKind.Damage && x.Applies == StepTarget.CreaturesAdjacentToTarget);
                rider = new FeatureRider { Feature = feature, ExtraAbility = ParseAbility(m.Groups["a"].Value) };
            }
            else if ((m = Regex.Match(t, $@"^You teleport a number of squares equal to (?<n>\d+) \+ your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                step = def.Effect.Concat(hit).LastOrDefault(x => x.Kind == StepKind.Teleport);
                rider = Rider(m);
            }
            else if ((m = Regex.Match(t, $@"^Your ally \(but not you\) gains additional hit points equal to your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                step = def.Effect.Concat(hit).LastOrDefault(x => x.Kind == StepKind.SpendHealingSurge);
                rider = Rider(m);
                if (step != null) step.NoBonusToUser = true;
            }
            else if ((m = Regex.Match(t, $@"^The number of allies who can shift equals your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                step = hit.LastOrDefault(x => x.Kind == StepKind.Shift && x.Applies == StepTarget.OneAlly);
                rider = Rider(m);
            }
            else if ((m = Regex.Match(t, $@"^You can shift a number of squares equal to your (?<a>{AbilityWord}) modifier$", I)).Success)
            {
                step = hit.LastOrDefault(x => x.Kind == StepKind.Shift && x.Applies == StepTarget.User);
                rider = Rider(m);
            }
            else if ((m = Regex.Match(t, $@"^The target takes a penalty to (?<d>AC|Fortitude|Reflex|Will) equal to your (?<a>{AbilityWord}) modifier {Duration}$", I)).Success)
            {
                // A penalty only the feature gives: a step with no number of its own, counted when the user has the feature.
                hit.Add(new EffectStep { Kind = StepKind.DefenseModifier, Defense = ParseDefense(m.Groups["d"].Value), Duration = ParseDuration(m.Groups["dur"].Value),
                    Rider = new FeatureRider { Feature = feature, Ability = ParseAbility(m.Groups["a"].Value), Penalty = true } });
                return true;
            }
            if (step == null || rider == null) return false;
            step.Rider = rider;
            return true;
        }

        private static EffectStep Damage(Match m)
        {
            var s = new EffectStep { Kind = StepKind.Damage, Types = Types(m.Groups["t"]) };
            if (m.Groups["w"].Success) s.WeaponDice = Int(m.Groups["w"]);
            if (m.Groups["d"].Success) s.Dice = m.Groups["d"].Value;
            if (m.Groups["f"].Success) s.Flat = Int(m.Groups["f"]);
            if (m.Groups["b"].Success) s.AbilityOptions.AddRange(new[] { ParseAbility(m.Groups["a"].Value), ParseAbility(m.Groups["b"].Value) });
            else if (m.Groups["a"].Success) s.Ability = ParseAbility(m.Groups["a"].Value);
            if (m.Groups["x"].Success) s.ExtraAbility = ParseAbility(m.Groups["x"].Value);
            if (m.Groups["half"].Success) s.HalfAbility = true;
            return s;
        }

        private static DamageTypes Types(Group g) =>
            g.Success && Enum.TryParse<DamageTypes>(g.Value, true, out var t) ? t : DamageTypes.None;

        private static Condition ParseCondition(string s) => (Condition)Enum.Parse(typeof(Condition), s, ignoreCase: true);

        private static DurationKind ParseDuration(string s)
        {
            s = s.ToLowerInvariant();
            if (s.Contains("save ends")) return DurationKind.SaveEnds;
            if (s.Contains("encounter")) return DurationKind.EndOfEncounter;
            if (s.Contains("start of your next turn")) return DurationKind.StartOfNextTurn;
            return DurationKind.EndOfNextTurn;
        }
    }
}
