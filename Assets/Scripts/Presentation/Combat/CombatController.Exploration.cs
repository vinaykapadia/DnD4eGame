using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Exploration;
using DnD4e.Core.Grid;
using DnD4e.Core.Play;
using DnD4e.Core.Rules;
using DnD4e.Data;
using DnD4e.Presentation.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DnD4e.Presentation.Combat
{
    /// <summary>
    /// Exploration mode (Brief 11): the same board, camera and creature views as a fight. Out of combat the party walks
    /// where you click and the clock runs a game minute per real second; when monsters notice the party (or you attack
    /// first) the grid appears and the fight runs on the same squares; afterwards the party walks on.
    /// </summary>
    public sealed partial class CombatController
    {
        private const float StepSeconds = 0.22f;
        private const float WalkSpeed = 4.5f;

        private ExplorationSession _world;
        private string _worldLevel;
        private List<CharacterBuild> _worldParty;
        private readonly Dictionary<Combatant, CreatureView> _worldViews = new Dictionary<Combatant, CreatureView>();
        private readonly Dictionary<Door, GameObject> _doorViews = new Dictionary<Door, GameObject>();
        private Fight _fight;
        private Label _clockLabel;
        private Button _skipButton;
        private VisualElement _restPanel;
        private VisualElement _preparePanel;
        private readonly LevelUpScreen _levelUp = new LevelUpScreen();
        private readonly InventoryScreen _inventory = new InventoryScreen();
        private readonly RitualScreen _rituals = new RitualScreen();
        private float _stepTimer;
        private Combatant _alone;
        private Door _doorTarget;
        private readonly Queue<GridPos> _walkScript = new Queue<GridPos>();
        private MaterialPropertyBlock _doorBlock;
        private bool _worldBarDirty;

        private static string CommandLineArg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        /// <summary>Starts (or restarts) a level with the party.</summary>
        public void StartWorld(IReadOnlyList<CharacterBuild> party, string levelId, GameSave load = null, ExplorationSession travelled = null)
        {
            var heroes = load != null ? load.Heroes.Select(h => h.Build).ToList() : party.ToList();
            Teardown();
            _worldParty = heroes;
            _worldLevel = levelId;
            var random = new FudgeDice(new SeededRandomProvider(Environment.TickCount)) { Enabled = _hud.FudgeToggle.value };
            _fudge = random;
            if (travelled != null)
                _world = travelled; // arrived through an exit: the session already holds the party, clock and the levels left behind
            else if (load != null)
                _world = ExplorationSession.FromSave(_library, load, random);
            else
            {
                var saved = HeroStore.LoadProgress(_library.Advancement, heroes.Max(h => h.Level));
                // The example heroes aren't saved: what they carried went back to the stash, so they start without it.
                heroes = heroes.Select(h => IsExample(h) ? WithoutItems(h) : h).ToList();
                _worldParty = heroes;
                _world = new ExplorationSession(_library, levelId, heroes, random, null, saved, HeroStore.LoadInventory());
            }
            if (load != null) // a loaded game brings its own reaction settings
            {
                var saved = _world.Reactions ?? new ReactionSettings();
                _hud.OpportunityToggle.SetValueWithoutNotify(!saved.AutoOpportunityAttacks);
                _hud.InterruptToggle.SetValueWithoutNotify(!saved.AutoInterrupts);
                _hud.ReactionToggle.SetValueWithoutNotify(!saved.AutoReactions);
                _reactions.AutoOpportunityAttacks = saved.AutoOpportunityAttacks;
                _reactions.AutoInterrupts = saved.AutoInterrupts;
                _reactions.AutoReactions = saved.AutoReactions;
            }
            _world.Reactions = _reactions; // saves and level travel carry what the screen shows
            var progress = _world.Progress;
            progress.Changed += () => HeroStore.SaveProgress(progress); // the XP bank survives between runs
            if (load != null) HeroStore.SaveProgress(progress);
            _world.Inventory.Changed += PersistInventory; // gold, items and what heroes wear survive between runs
            PersistInventory();
            _world.Logged += line => _hud.AppendLog(line);
            foreach (var line in _world.Log) _hud.AppendLog(line);

            _board = new GameObject("Board").AddComponent<BoardView>();
            _board.Build(_world.Map, Style);
            _board.GridVisible = false; // the grid shows only in combat (Brief 11 §3.1)
            _creatureRoot = new GameObject("Creatures").transform;
            foreach (var c in _world.Party.Select(p => p.Creature).Concat(_world.Groups.SelectMany(g => g.Members)))
            {
                var v = CreatureView.Create(c, _board, Style, c.Side == Scenario.PartySide ? PartyColor : TintFor(c), _creatureRoot);
                v.Grid = _world.Grid;
                v.SnapTo(_board);
                _worldViews[c] = v;
            }
            _doorBlock = new MaterialPropertyBlock();
            foreach (var d in _world.Doors)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = $"Door {d.Definition.Id}";
                g.transform.SetParent(_board.transform, false);
                g.transform.position = _board.ToWorld(d.Position, 0.6f);
                g.transform.localScale = new Vector3(0.96f, 1.2f, 0.96f);
                Destroy(g.GetComponent<Collider>());
                _doorViews[d] = g;
            }
            foreach (var exit in _world.Level.Exits) // a flat gold marker on each exit square
                for (int y = exit.Area.Y; y < exit.Area.Y + exit.Area.Height; y++)
                for (int x = exit.Area.X; x < exit.Area.X + exit.Area.Width; x++)
                {
                    var m = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    m.name = $"Exit {exit.Id} {x},{y}";
                    m.transform.SetParent(_board.transform, false);
                    m.transform.position = _board.ToWorld(new GridPos(x, y), 0.03f);
                    m.transform.localScale = new Vector3(0.9f, 0.04f, 0.9f);
                    Destroy(m.GetComponent<Collider>());
                    var block = new MaterialPropertyBlock();
                    block.SetColor("_BaseColor", new Color(0.95f, 0.8f, 0.25f));
                    m.GetComponent<Renderer>().SetPropertyBlock(block);
                }
            var leader = _world.Party[0].Creature;
            _rig.Init(Camera.main, _board.ToWorld(_world.Grid.PositionOf(leader)));

            _clockLabel = new Label { name = "clock" };
            _clockLabel.style.position = Position.Absolute;
            _clockLabel.style.top = 8;
            _clockLabel.style.left = new Length(50, LengthUnit.Percent);
            _clockLabel.style.translate = new Translate(new Length(-50, LengthUnit.Percent), 0);
            _clockLabel.style.fontSize = 18;
            _clockLabel.style.color = new Color(0.95f, 0.92f, 0.8f);
            _clockLabel.style.backgroundColor = new Color(0f, 0f, 0f, 0.55f);
            _clockLabel.style.paddingLeft = 12;
            _clockLabel.style.paddingRight = 12;
            _clockLabel.style.paddingTop = 4;
            _clockLabel.style.paddingBottom = 4;
            _clockLabel.pickingMode = PickingMode.Ignore;
            _uiRoot.Add(_clockLabel);

            _skipButton = new Button(SkipRounds) { text = "Skip rounds" };
            _skipButton.style.position = Position.Absolute;
            _skipButton.style.top = 44;
            _skipButton.style.left = new Length(50, LengthUnit.Percent);
            _skipButton.style.translate = new Translate(new Length(-50, LengthUnit.Percent), 0);
            _skipButton.style.display = DisplayStyle.None;
            _uiRoot.Add(_skipButton);

            var walk = CommandLineArg("-walk"); // verification aid: "x,y;x,y" squares to walk to in turn
            if (walk != null)
                foreach (var part in walk.Split(';'))
                {
                    var xy = part.Split(',');
                    if (xy.Length == 2 && int.TryParse(xy[0], out var x) && int.TryParse(xy[1], out var y)) _walkScript.Enqueue(new GridPos(x, y));
                }
            _worldBarDirty = true;
        }

        /// <summary>Forgets the level (called by Teardown; the board and creatures are destroyed there).</summary>
        private void ClearWorld()
        {
            _slots.Hide();
            _world = null;
            _worldLevel = null;
            _fight = null;
            _worldViews.Clear();
            _doorViews.Clear();
            _clockLabel?.RemoveFromHierarchy();
            _clockLabel = null;
            _skipButton?.RemoveFromHierarchy();
            _skipButton = null;
            _restPanel?.RemoveFromHierarchy();
            _restPanel = null;
            _preparePanel?.RemoveFromHierarchy();
            _preparePanel = null;
            _levelUp.Hide();
            _inventory.Hide();
            _rituals.Hide();
            _alone = null;
            _doorTarget = null;
            _walkScript.Clear();
            if (_board != null) _board.GridVisible = _hud.GridToggle.value;
        }

        /// <summary>
        /// One frame of the level. Returns true when it handled the frame (out of combat); in combat the fight's own update
        /// runs as usual.
        /// </summary>
        private bool WorldUpdate()
        {
            var kb = Keyboard.current;
            UpdateClock();
            if (_bridge != null)
            {
                if (_bridge.Finished && _bridge.Failure == null && _bridge.Pending == null && !_playing)
                {
                    EndWorldFight();
                    return true;
                }
                ShowBystanders();
                UpdateSkipButton();
                return false;
            }

            // Choosing a level or spells: the world waits.
            if (_levelUp.Visible || _inventory.Visible || _rituals.Visible || _preparePanel != null) return true;

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (_restPanel != null) CloseRestPanel();
                else _hud.SetMenu(!_hud.MenuOpen);
            }
            if (_world.State == ExplorationState.Defeated) return true;
            if (_world.State == ExplorationState.Combat && _world.PendingFight != null)
            {
                StartWorldFight();
                return true;
            }
            if (_hud.MenuOpen) return true;
            if (kb != null && kb.spaceKey.wasPressedThisFrame) TogglePause();
            if (kb != null && kb.gKey.wasPressedThisFrame) _hud.GridToggle.value = !_hud.GridToggle.value;
            _board.GridVisible = _hud.GridToggle.value;

            _world.Tick(Time.unscaledDeltaTime);
            if (!_world.Paused)
            {
                if (!_world.IsMoving && _walkScript.Count > 0 && _world.State == ExplorationState.Exploring) _world.MoveTo(_walkScript.Dequeue());
                _stepTimer += Time.unscaledDeltaTime;
                if (_world.IsMoving && _stepTimer >= StepSeconds)
                {
                    _stepTimer = 0f;
                    var moved = _world.Step();
                    if (moved.Count > 0) _rig.FocusOn(_board.ToWorld(_world.Grid.PositionOf(moved[0].who)));
                    if (!_world.IsMoving) { _worldBarDirty = true; ArriveAtDoor(); }
                }
            }
            GlideWorldViews();
            WorldInput();
            if (_worldBarDirty) WorldBar();
            WorldTurnOrder();
            return true;
        }

        private void UpdateClock()
        {
            if (_clockLabel == null) return;
            string state = _world.State == ExplorationState.Combat ? "   · combat" : _world.Paused ? "   · paused (Space)" : "";
            _clockLabel.text = _world.Clock + state;
        }

        private void TogglePause()
        {
            _world.Paused = !_world.Paused;
            _worldBarDirty = true;
        }

        /// <summary>Creatures move smoothly toward their squares; hidden and removed creatures are not drawn.</summary>
        private void GlideWorldViews()
        {
            var cam = _rig.Camera;
            foreach (var kv in _worldViews)
            {
                var c = kv.Key;
                var v = kv.Value;
                if (v == null) continue;
                var g = _world.GroupOf(c);
                bool shown = _world.Grid.IsPlaced(c) && (g == null || !g.Hidden);
                v.gameObject.SetActive(shown);
                if (!shown)
                {
                    _hud.Nameplate(c, Vector3.zero, cam, "", Color.white, false);
                    continue;
                }
                var target = _board.ToWorld(_world.Grid.SpaceOf(c));
                v.transform.position = Vector3.MoveTowards(v.transform.position, target, WalkSpeed * Time.unscaledDeltaTime);
                v.Refresh(c == _alone);
                bool hero = c.Side == Scenario.PartySide;
                string text = hero ? c.Id : c.Id + (g != null && !g.Aware ? "\n<size=10>unaware</size>" : "");
                _hud.Nameplate(c, v.transform.position + Vector3.up * (v.Height + 0.25f), cam, text,
                    hero ? new Color(0.75f, 0.88f, 1f) : new Color(1f, 0.8f, 0.75f), true);
            }
            foreach (var kv in _doorViews)
            {
                var d = kv.Key;
                kv.Value.SetActive(!d.Open);
                var r = kv.Value.GetComponent<Renderer>();
                r.sharedMaterial = d.Visible ? Style.Creature : Style.Wall;
                if (d.Visible)
                {
                    _doorBlock.SetColor("_BaseColor", d.Locked ? new Color(0.45f, 0.28f, 0.15f) : new Color(0.6f, 0.4f, 0.22f));
                    r.SetPropertyBlock(_doorBlock);
                }
                else r.SetPropertyBlock(null);
            }
        }

        private void WorldInput()
        {
            if (_restPanel != null) return;
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            if (_hud.IsPointerOverUi(mouse.position.ReadValue())) return;
            if (!_rig.PointerOnFloor(out var w)) return;
            var cell = _board.FromWorld(w);
            if (!_board.InBounds(cell)) return;
            _hud.HidePrompt();
            _hud.SetHint("");

            var monster = _world.Grid.OccupantsOf(GridRect.Square(cell)).FirstOrDefault(c => c.Side != Scenario.PartySide);
            if (monster != null)
            {
                var g = _world.GroupOf(monster);
                if (g != null && _world.UnawareInSight().Contains(g))
                    _hud.ShowPrompt($"Attack {g.Name} first? They haven't noticed you, so they will be surprised.",
                        ("Attack", () => { _hud.HidePrompt(); _world.AttackFirst(g); }), ("Not yet", () => _hud.HidePrompt()));
                return;
            }
            var hero = _world.Grid.OccupantsOf(GridRect.Square(cell)).FirstOrDefault(c => c.Side == Scenario.PartySide);
            if (hero != null)
            {
                SelectAlone(hero);
                return;
            }
            var door = _world.DoorAt(cell);
            if (door != null && !door.Open)
            {
                _doorTarget = door;
                if (_world.HeroesAt(door).Count > 0) ShowDoorPrompt(door);
                else if (!_world.MoveTo(cell, _alone)) _hud.SetHint("There is no way there.");
                return;
            }
            _doorTarget = null;
            if (!_world.MoveTo(cell, _alone)) _hud.SetHint("There is no way there.");
            _stepTimer = StepSeconds;
        }

        /// <summary>Click a hero (or its name) to move it alone; click it again to move the whole party (Brief 11 E2).</summary>
        private void SelectAlone(Combatant hero)
        {
            _alone = _alone == hero ? null : hero;
            _hud.SetHint(_alone == null ? "The whole party moves together." : $"{hero.Id} moves alone. Click {hero.Id} again to move the whole party.");
            _worldBarDirty = true;
        }

        private void ArriveAtDoor()
        {
            if (_doorTarget != null && !_doorTarget.Open && _world.HeroesAt(_doorTarget).Count > 0) ShowDoorPrompt(_doorTarget);
        }

        private void ShowDoorPrompt(Door d)
        {
            var heroes = _world.HeroesAt(d);
            var options = new List<(string, Action)>();
            if (!d.Locked) options.Add(("Open", () => { _hud.HidePrompt(); Report(_world.Open(d)); _doorTarget = null; _worldBarDirty = true; }));
            foreach (var h in heroes)
            {
                var hero = h;
                int str = hero.Sheet.Modifier(Ability.Strength) + hero.Level / 2;
                options.Add(($"Force: {hero.Creature.Id} ({str:+0;-0})", () => { _hud.HidePrompt(); _world.Force(d, hero); AfterDoorCheck(d); }));
                if (d.Locked)
                    options.Add(($"Pick the lock: {hero.Creature.Id} ({hero.SkillFor("thievery", "open-lock"):+0;-0})", () => { _hud.HidePrompt(); _world.PickLock(d, hero); AfterDoorCheck(d); }));
            }
            options.Add(("Leave it", () => { _hud.HidePrompt(); _doorTarget = null; }));
            _hud.ShowPrompt(d.Locked ? "The door is locked." : "A closed door.", options.ToArray());
        }

        private void AfterDoorCheck(Door d)
        {
            _worldBarDirty = true;
            if (!d.Open && _world.State == ExplorationState.Exploring) ShowDoorPrompt(d);
            else _doorTarget = null;
        }

        private void Report(string why)
        {
            if (why != null) _hud.SetHint(why);
        }

        private void WorldBar()
        {
            _worldBarDirty = false;
            var buttons = new List<HudButton>
            {
                new HudButton { Label = _world.Paused ? "Resume" : "Pause", Detail = "Space", Tooltip = "Stops the clock and the party.", OnClick = TogglePause },
                new HudButton { Label = "Sneak", Selected = _world.Sneaking, Detail = _world.Sneaking ? "on" : "off",
                    Tooltip = "A sneaking party makes a group Stealth check when it nears monsters that can't see it (Brief 11 E4).",
                    OnClick = () => { _world.Sneaking = !_world.Sneaking; _worldBarDirty = true; } },
                new HudButton { Label = "Search", Detail = "2 min", Tooltip = "Search the room the party is in: the best passive Perception + 10.",
                    Enabled = !_world.IsMoving, OnClick = () => { _hud.SetHint(_world.Search()); _worldBarDirty = true; } },
                new HudButton { Label = "Short rest", Detail = "5 min", Enabled = _world.WhyCannotRest() == null,
                    Tooltip = _world.WhyCannotRest() is string w1 ? "Can't rest: " + w1 : "Encounter powers return; spend healing surges.",
                    OnClick = () => OfferLevelUp(OpenRestPanel) },
                new HudButton { Label = "Extended rest", Detail = "6 h", Enabled = _world.WhyCannotRestLong() == null,
                    Tooltip = _world.WhyCannotRestLong() is string w2 ? "Can't rest: " + w2 : "Everything returns; once a day.",
                    OnClick = () => OfferLevelUp(ExtendedRestNow) },
                new HudButton { Label = "Gear & shop", Detail = $"{_world.Inventory.Gold} gp", Enabled = _world.WhyCannotTrade() == null && !_world.IsMoving,
                    Tooltip = "Wear magic items, hand out potions, and buy and sell.", OnClick = OpenInventory },
                new HudButton { Label = "Rituals", Detail = "book", Enabled = _world.WhyCannotTrade() == null && !_world.IsMoving,
                    Tooltip = "Perform rituals, such as raising the dead or opening a lock, and add them to ritual books.", OnClick = OpenRituals },
                new HudButton { Label = "Save / Load", Detail = "slots", Tooltip = "Save the game in a slot, or load one. Saving works between fights.",
                    OnClick = OpenSaveSlots },
                new HudButton { Label = "XP (test)", Detail = "next level", Enabled = !_world.Progress.AtOpenLimit && !_world.Progress.LevelUpReady,
                    Tooltip = "A test control: gives the XP for the next level (Brief 12).",
                    OnClick = () => { _world.Progress.GrantToNextLevel(); _hud.AppendLog($"Test: {_world.Progress.Describe()}."); _worldBarDirty = true; } },
            };
            var exitHere = _world.ExitHere();
            if (exitHere != null)
            {
                var why = _world.WhyCannotTravel(exitHere);
                var to = _library.Level(exitHere.To).Name;
                buttons.Add(new HudButton { Label = $"Go to {to}", Detail = exitHere.Name ?? exitHere.Id, Enabled = why == null,
                    Tooltip = why != null ? "Can't leave: " + why : "The whole party travels to " + to + ". Each level stays as the party leaves it.",
                    OnClick = () => TravelThrough(exitHere) });
            }
            foreach (var g in _world.UnawareInSight())
            {
                var group = g;
                buttons.Add(new HudButton { Label = $"Attack {g.Name}", Detail = "surprise", Tooltip = "They haven't noticed you.",
                    OnClick = () => _world.AttackFirst(group) });
            }
            string who = _alone != null ? $" · {_alone.Id} alone" : "";
            _hud.SetActionBar($"{_world.Level.Name} · {_world.Progress.Describe()}{who}", buttons);
        }

        private void WorldTurnOrder()
        {
            _hud.SetTurnOrder(_world.Party.Select(p => p.Creature).Select(c => new HudCreature
            {
                Name = c.Id,
                Info = c.HitPoints.IsDead ? "dead" : c.HitPoints.State == LifeState.Dying ? "dying" :
                    $"{c.HitPoints.Current}/{c.HitPoints.Maximum} hp, {c.HitPoints.SurgesRemaining} surges, {c.ActionPoints.Count} AP",
                Active = c == _alone,
                Party = true,
                Down = c.HitPoints.State != LifeState.Conscious,
                Select = c.HitPoints.IsDead ? (Action)null : () => SelectAlone(c),
                Details = () => DetailsNow(c),
            }));
        }

        // ---- Rest panel (Brief 11 §3.6, E11) ----

        private void OpenRestPanel()
        {
            if (_world.WhyCannotRest() is string why) { _hud.SetHint("Can't rest: " + why); return; }
            var plan = _world.HealUpPlan();
            _restPanel = new VisualElement();
            var p = _restPanel.style;
            p.position = Position.Absolute;
            p.top = new Length(20, LengthUnit.Percent);
            p.left = new Length(50, LengthUnit.Percent);
            p.translate = new Translate(new Length(-50, LengthUnit.Percent), 0);
            p.backgroundColor = new Color(0.08f, 0.09f, 0.11f, 0.95f);
            p.paddingLeft = p.paddingRight = 16;
            p.paddingTop = p.paddingBottom = 12;
            p.minWidth = 420;
            _uiRoot.Add(_restPanel);
            Build();

            void Build()
            {
                _restPanel.Clear();
                _restPanel.Add(Ui.Heading("Short rest (5 minutes)", 16));
                _restPanel.Add(Ui.Line("Encounter powers and second wind return. Choose how many healing surges each hero spends.", Ui.Muted, 12));
                foreach (var m in _world.Party.Where(x => !x.IsDead))
                {
                    var c = m.Creature;
                    var hp = c.HitPoints;
                    int n = plan[c];
                    int after = Math.Min(hp.Maximum, Math.Max(0, hp.Current) + n * hp.SurgeValue);
                    var row = Ui.Wrap();
                    row.Add(Ui.Line($"{c.Id}: {hp.Current}/{hp.Maximum} hp, {hp.SurgesRemaining} surges (worth {hp.SurgeValue})", Ui.Text, 13));
                    row.Add(Ui.Choice("−", false, n > 0, () => { plan[c] = n - 1; Build(); }));
                    row.Add(Ui.Line($"spend {n} → {after} hp", Ui.Text, 13));
                    row.Add(Ui.Choice("+", false, n < hp.SurgesRemaining, () => { plan[c] = n + 1; Build(); }));
                    _restPanel.Add(row);
                }
                var buttons = Ui.Wrap();
                buttons.Add(Ui.Choice("Heal up", false, true, () => { foreach (var kv in _world.HealUpPlan()) plan[kv.Key] = kv.Value; Build(); }));
                buttons.Add(Ui.Choice("Rest", false, true, () => { var rested = _world.ShortRest(plan); Report(rested); if (rested == null) Autosave(); CloseRestPanel(); }));
                buttons.Add(Ui.Choice("Cancel", false, true, CloseRestPanel));
                _restPanel.Add(buttons);
            }
        }

        private void CloseRestPanel()
        {
            _restPanel?.RemoveFromHierarchy();
            _restPanel = null;
            _worldBarDirty = true;
        }

        // ---- Levels and prepared spells (Brief 12) ----

        /// <summary>A level the party has the XP for is taken at the next rest, or put off (Brief 12 §6 L2).</summary>
        private void OfferLevelUp(Action thenRest)
        {
            if (!_world.Progress.LevelUpReady) { thenRest(); return; }
            _levelUp.Show(_uiRoot, _library, _world.Party.Select(p => p.Build).ToList(), choices =>
            {
                var problems = _world.LevelUp(choices);
                if (problems.Count > 0) _hud.SetHint(string.Join(" ", problems));
                else
                {
                    foreach (var m in _world.Party) SaveHero(m.Build);
                    _worldParty = _world.Party.Select(p => p.Build).ToList();
                }
                _worldBarDirty = true;
                thenRest();
            }, thenRest);
        }

        /// <summary>Saved heroes keep what they gained; the examples are left as they are.</summary>
        private void SaveHero(CharacterBuild build)
        {
            if (!IsExample(build)) HeroStore.Save(build);
        }

        private bool IsExample(CharacterBuild build) => _library.Heroes.Any(h => h.Id == build.Id);

        private static CharacterBuild WithoutItems(CharacterBuild build)
        {
            var copy = build.Copy();
            copy.Magic.Clear();
            copy.Potions = 0;
            return copy;
        }

        // ---- Gear and the shop ----

        private void OpenInventory()
        {
            if (_world == null || _world.WhyCannotTrade() != null) return;
            _inventory.Show(_uiRoot, _library, _world, () =>
            {
                Autosave();
                _worldBarDirty = true;
            });
        }

        private void OpenRituals()
        {
            if (_world == null || _world.WhyCannotTrade() != null) return;
            _rituals.Show(_uiRoot, _library, _world, () =>
            {
                Autosave();
                _worldBarDirty = true;
            });
        }

        private void PersistInventory()
        {
            if (_world == null) return;
            var unsaved = _world.Party.Where(m => IsExample(m.Build)).SelectMany(_world.ItemsOn).ToList();
            HeroStore.SaveInventory(_world.Inventory, unsaved);
            foreach (var m in _world.Party) SaveHero(m.Build);
            _worldParty = _world.Party.Select(p => p.Build).ToList();
        }

        private void ExtendedRestNow()
        {
            var why = _world.ExtendedRest();
            Report(why);
            if (why == null) Autosave();
            _worldBarDirty = true;
            if (why == null) PrepareSpells(0);
        }

        /// <summary>After an extended rest each wizard with more spells than it uses a day chooses them (PHB p. 158).</summary>
        private void PrepareSpells(int from)
        {
            _preparePanel?.RemoveFromHierarchy();
            _preparePanel = null;
            for (int i = from; i < _world.Party.Count; i++)
            {
                var member = _world.Party[i];
                var spells = LevelRules.Preparable(member.Sheet, _library);
                int level = member.Build.Level;
                var table = _library.Advancement;
                if (member.IsDead || (spells.Count(p => p.Kind == PowerKind.Utility) <= table.UtilitySlots(level)
                                      && spells.Count(p => p.Kind == PowerKind.Attack) <= table.DailySlots(level))) continue;
                int next = i + 1;
                var chosen = member.Sheet.PreparedSpells.ToList();
                _preparePanel = new VisualElement();
                var s = _preparePanel.style;
                s.position = Position.Absolute;
                s.top = new Length(15, LengthUnit.Percent);
                s.left = new Length(50, LengthUnit.Percent);
                s.translate = new Translate(new Length(-50, LengthUnit.Percent), 0);
                s.backgroundColor = new Color(0.08f, 0.09f, 0.11f, 0.97f);
                s.paddingLeft = s.paddingRight = 16;
                s.paddingTop = s.paddingBottom = 12;
                s.width = 640;
                _uiRoot.Add(_preparePanel);
                var about = Ui.Line("", Ui.Muted, 12);
                Ui.Describe = text => about.text = text;
                Build();
                return;

                void Build()
                {
                    _preparePanel.Clear();
                    _preparePanel.Add(Ui.Heading($"{member.Creature.Id}: prepare spells", 16));
                    _preparePanel.Add(Ui.Line($"Up to {table.DailySlots(level)} daily and {table.UtilitySlots(level)} utility spells.", Ui.Muted, 12));
                    foreach (var kind in new[] { PowerKind.Attack, PowerKind.Utility })
                    {
                        var row = Ui.Wrap();
                        foreach (var p in spells.Where(x => x.Kind == kind))
                        {
                            var id = p.Id;
                            row.Add(Ui.Choice(p.Name + (p.Unsupported != null ? " *" : ""), chosen.Contains(id), true,
                                () => { chosen = LevelRules.TogglePrepared(chosen, id, level, _library); Build(); }, PowerText.Full(p)));
                        }
                        _preparePanel.Add(Ui.Heading(kind == PowerKind.Utility ? "Utility" : "Daily", 13));
                        _preparePanel.Add(row);
                    }
                    var done = Ui.Choice("Done", false, true, () =>
                    {
                        _world.Prepare(member, chosen);
                        SaveHero(member.Build);
                        PrepareSpells(next);
                    });
                    _preparePanel.Add(done);
                    _preparePanel.Add(about);
                }
            }
            _worldBarDirty = true;
        }

        // ---- Fights on the level ----

        private void StartWorldFight()
        {
            CloseRestPanel();
            _hud.HidePrompt();
            _doorTarget = null;
            _fight = _world.BeginFight();
            var def = new EncounterDefinition { Id = _world.Level.Id, Name = _world.Level.Name, Map = _world.Level.Map, Design = "exploration" };
            _scenario = Scenario.FromWorld(def, _world.Map, _fight.Grid, _fight.Combatants);
            _views.Clear();
            foreach (var kv in _worldViews)
            {
                if (kv.Value == null) continue;
                kv.Value.Grid = _fight.Grid;
                _views[kv.Key] = kv.Value;
            }
            _board.GridVisible = true; // the grid appears when combat starts (Brief 11 §3.1)

            var holder = new BridgeHolder();
            var player = new DeferredPlayer(holder);
            _partyDecisions = new SwitchableDecisions(new TacticalAI(), player) { Manual = !_autoplay, Reactions = _reactions };
            _monsterDecisions = new SwitchableDecisions(new TacticalAI(), player) { Manual = _hud.ManualMonstersToggle.value };
            var session = new CombatSession(_fight.Grid, _fight.Combatants, _fudge, new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = _partyDecisions,
                [Scenario.MonsterSide] = new MoraleDecisions(_monsterDecisions, _fight.Morale),
            });
            _world.Attach(session);
            _bridge = new SessionBridge(session);
            holder.Bridge = _bridge;
            _fudge.Bridge = _bridge;
            _hud.SetActionBar("", Array.Empty<HudButton>());
            _bridge.Start();
        }

        /// <summary>Creatures not in the fight stay where they are on the level, drawn but out of it.</summary>
        private void ShowBystanders()
        {
            if (_fight == null) return;
            foreach (var kv in _worldViews)
            {
                var c = kv.Key;
                if (kv.Value == null || _fight.Grid.IsPlaced(c)) continue;
                var g = _world.GroupOf(c);
                bool shown = _world.Grid.IsPlaced(c) && (g == null || !g.Hidden) && !c.HitPoints.IsDead;
                kv.Value.gameObject.SetActive(shown);
                if (shown) kv.Value.transform.position = _board.ToWorld(_world.Grid.SpaceOf(c));
            }
        }

        /// <summary>Brief 11 E9: once no monster stands, "Skip rounds" hands the heroes to the computer to play the rest out.</summary>
        private void UpdateSkipButton()
        {
            if (_skipButton == null) return;
            var s = _bridge?.Session;
            bool show = s != null && _bridge.Pending != null && !s.Combatants.Any(c => c.Side != Scenario.PartySide && CombatSession.IsUp(c));
            _skipButton.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void SkipRounds()
        {
            if (_partyDecisions == null || _bridge == null) return;
            _partyDecisions.Manual = false;
            var pending = _bridge.Pending;
            if (pending != null && pending.Kind == RequestKind.Command && pending.Actor.Side == Scenario.PartySide)
                Answer(pending, SwitchableDecisions.Handover);
        }

        private void EndWorldFight()
        {
            var session = _bridge.Session;
            _bridge.Dispose();
            _bridge = null;
            _world.EndFight(session);
            _fight = null;
            _scenario = null;
            _views.Clear();
            _active = null;
            _shownRequest = null;
            foreach (var kv in _worldViews)
                if (kv.Value != null) kv.Value.Grid = _world.Grid;
            _board.ClearHighlights();
            _board.ShowZones(Array.Empty<(GridRect, bool, Color)>());
            _board.ShowItems(_world.Grid.Items.Select(i => i.Position).ToList());
            _board.GridVisible = _hud.GridToggle.value;
            _hud.HideBanner();
            _hud.HidePrompt();
            _hud.SetHint("");
            if (_skipButton != null) _skipButton.style.display = DisplayStyle.None;
            if (_world.State == ExplorationState.Defeated)
            {
                _hud.ShowBanner("The party has fallen.");
                _hud.ShowPrompt("The party has fallen.", ("Restart the level", () => StartWorld(_worldParty, _worldLevel)), ("Choose another party", ShowHeroSelect), ("Main menu", ShowMainMenu));
            }
            else Autosave();
            _worldBarDirty = true;
        }

        /// <summary>Takes the party through an exit: the new level's session replaces this one, then the game autosaves.</summary>
        private void TravelThrough(ExitDefinition exit)
        {
            if (_world == null) return;
            var why = _world.WhyCannotTravel(exit);
            if (why != null) { _hud.SetHint("Can't leave: " + why + "."); return; }
            try
            {
                var next = _world.Travel(exit);
                StartWorld(next.Party.Select(p => p.Build).ToList(), next.Level.Id, null, next);
                Autosave();
            }
            catch (Exception e)
            {
                _hud.SetHint("Couldn't travel: " + e.Message);
            }
        }

        // ---- Saving and loading ----

        private readonly SaveSlotsPanel _slots = new SaveSlotsPanel();

        private void OpenSaveSlots()
        {
            if (_world == null) return;
            _world.Paused = true; // the clock waits while choosing a slot; Space or Resume carries on
            _slots.Show(_uiRoot, SaveToSlot, LoadFromSlot, () => _worldBarDirty = true, _world.WhyCannotSave());
        }

        private void SaveToSlot(int slot)
        {
            try
            {
                GameSaveStore.Save(slot, _world.Capture());
                _hud.SetHint(slot == GameSaveStore.AutosaveSlot ? "Autosaved." : $"Saved to slot {slot}.");
            }
            catch (Exception e)
            {
                _hud.SetHint("Couldn't save: " + e.Message);
            }
        }

        /// <summary>Written after each fight and rest, to the autosave slot. A failure only shows a hint: it must never stop the game.</summary>
        private void Autosave()
        {
            if (_world == null || _world.WhyCannotSave() != null) return;
            try { GameSaveStore.Save(GameSaveStore.AutosaveSlot, _world.Capture()); }
            catch (Exception e) { Debug.LogWarning("Autosave failed: " + e.Message); }
        }

        private void LoadFromSlot(int slot)
        {
            try
            {
                var save = GameSaveStore.Load(slot);
                StartWorld(null, save.LevelId, save);
                _hud.SetHint(slot == GameSaveStore.AutosaveSlot ? "Loaded the autosave." : $"Loaded slot {slot}.");
            }
            catch (Exception e)
            {
                _hud.SetHint("Couldn't load: " + e.Message);
            }
        }

        /// <summary>Hero screen: load a slot straight into exploration.</summary>
        private void LoadFromHeroScreen(int slot)
        {
            try
            {
                var save = GameSaveStore.Load(slot);
                _select.Hide();
                _mainMenu.Hide();
                _party = save.Heroes.Select(h => h.Build).ToList();
                StartWorld(null, save.LevelId, save);
            }
            catch (Exception e)
            {
                _hud.SetHint("Couldn't load: " + e.Message);
                ShowMainMenu();
            }
        }
    }
}
