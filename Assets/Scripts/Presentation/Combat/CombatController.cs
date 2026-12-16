using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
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
    /// The combat sandbox (Brief 06): builds the fight from content data, runs it through a <see cref="SessionBridge"/>,
    /// plays its events and turns clicks into commands. The only object the generated scene holds besides the camera and
    /// the light. Command line: <c>-encounter id</c>, <c>-autoplay</c> (computer plays both sides),
    /// <c>-screenshot path</c> with <c>-screenshotAfter seconds</c> (saves an image and quits).
    /// </summary>
    public sealed partial class CombatController : MonoBehaviour
    {
        public BoardStyle Style;
        public string EncounterId = "sandbox-skirmish";

        private static readonly Color PartyColor = new Color(0.25f, 0.5f, 0.95f);
        private static readonly Color MonsterColor = new Color(0.85f, 0.3f, 0.2f);
        private static readonly Color MoveColor = new Color(0.2f, 0.55f, 1f);
        private static readonly Color RiskColor = new Color(1f, 0.55f, 0.1f);
        private static readonly Color PathColor = new Color(1f, 0.9f, 0.3f);
        private static readonly Color TargetColor = new Color(1f, 0.2f, 0.2f);

        private enum Mode { Walk, Shift, Run, DoubleMove, Charge, ChargeRush, Power, ZoneMove, ZoneAttack, FirstAid }

        private ContentLibrary _library;
        private CombatHud _hud;
        private PanelRenderer _panel;
        private int _uiVersion;
        private RenderTexture _uiTexture;
        private PanelSettings _uiSettings;
        private string _clicks;
        private string _screenshot;
        private float _screenshotAfter;
        private CameraRig _rig;
        private BoardView _board;
        private Transform _creatureRoot;
        private readonly Dictionary<Combatant, CreatureView> _views = new Dictionary<Combatant, CreatureView>();
        private SessionBridge _bridge;
        private FudgeDice _fudge;
        private SwitchableDecisions _monsterDecisions;
        /// <summary>The heroes: the player's, except any handed to the computer (Brief 09 P7).</summary>
        private SwitchableDecisions _partyDecisions;
        /// <summary>Which reactions the player answers for their heroes (the screen's toggles); kept in saves.</summary>
        private readonly ReactionSettings _reactions = new ReactionSettings();
        private Scenario _scenario;
        private bool _autoplay;
        private bool _playing;
        private Combatant _active;

        // Interaction state for the current request.
        private Request _shownRequest;
        private Mode _mode;
        private PowerDefinition _power;
        /// <summary>The zone being moved or attacked with (<see cref="Mode.ZoneMove"/>, <see cref="Mode.ZoneAttack"/>).</summary>
        private PowerZone _zone;
        private List<GridPos> _zoneSquares = new List<GridPos>();
        /// <summary>The conjurations and zones a power that targets one (dispel magic) can be used on now.</summary>
        private List<PowerZone> _zoneTargets = new List<PowerZone>();
        private Dictionary<GridPos, PathOption> _reach = new Dictionary<GridPos, PathOption>();
        private Dictionary<GridPos, List<GridPos>> _squareChoices = new Dictionary<GridPos, List<GridPos>>();
        private List<Combatant> _targets = new List<Combatant>();
        private List<GridRect> _areas = new List<GridRect>();
        private readonly Dictionary<Combatant, List<GridPos>> _chargePaths = new Dictionary<Combatant, List<GridPos>>();
        private bool _barDirty;
        private VisualElement _uiRoot;
        /// <summary>The party chosen on the hero screen, in starting order (Brief 09 §3.1); null: the encounter's own heroes.</summary>
        private List<CharacterBuild> _party;
        private string _heroArg;
        private readonly HeroSelectScreen _select = new HeroSelectScreen();
        private readonly MainMenuScreen _mainMenu = new MainMenuScreen();
        private readonly CreationScreen _creation = new CreationScreen();

        private BattleGrid Grid => _scenario?.Grid;

        private void Start()
        {
            var args = Environment.GetCommandLineArgs();
            string Arg(string name)
            {
                int i = Array.IndexOf(args, name);
                return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
            }
            _autoplay = args.Contains("-autoplay");
            EncounterId = Arg("-encounter") ?? EncounterId;

            var cam = Camera.main;
            _rig = cam.gameObject.GetComponent<CameraRig>() ?? cam.gameObject.AddComponent<CameraRig>();

            _screenshot = Arg("-screenshot");
            // Unattended checks keep running when another window takes the focus (the player pauses otherwise).
            if (_screenshot != null) Application.runInBackground = true;
            _clicks = Arg("-clicks");
            _heroArg = Arg("-hero"); // a saved or example hero id, for unattended checks
            _screenshotAfter = float.TryParse(Arg("-screenshotAfter"), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var s) ? s : 4f;

            // Unity 6.7 runtime UI: the Panel Renderer hands over its root once the UI is attached to the panel.
            _panel = GetComponent<PanelRenderer>() ?? gameObject.AddComponent<PanelRenderer>();
            if (_panel.panelSettings == null) _panel.panelSettings = Style.Panel;
            if (!args.Contains("-overlayUi")) DrawUiThroughTexture();
            _panel.RegisterUIReloadCallback(OnUIReload);
        }

        private void OnUIReload(PanelRenderer renderer, VisualElement root, int version)
        {
            if (version == _uiVersion) return;
            bool first = _uiVersion == 0;
            _uiVersion = version;
            _uiRoot = root;
            _hud = new CombatHud { Restart = () => { if (_worldLevel != null) StartWorld(_worldParty, _worldLevel); else Setup(EncounterId); }, Quit = QuitGame, ChangeHero = ShowHeroSelect, MainMenu = ShowMainMenu };
            _hud.Build(root);
            _hud.GridToggle.RegisterValueChangedCallback(e => { if (_board != null) _board.GridVisible = e.newValue; });
            _hud.ManualMonstersToggle.RegisterValueChangedCallback(e => { if (_monsterDecisions != null) _monsterDecisions.Manual = e.newValue; });
            _hud.RevealToggle.RegisterValueChangedCallback(_ => _barDirty = true);
            _hud.OpportunityToggle.RegisterValueChangedCallback(e => _reactions.AutoOpportunityAttacks = !e.newValue);
            _hud.InterruptToggle.RegisterValueChangedCallback(e => _reactions.AutoInterrupts = !e.newValue);
            _hud.ReactionToggle.RegisterValueChangedCallback(e => _reactions.AutoReactions = !e.newValue);
            _hud.FudgeToggle.RegisterValueChangedCallback(e => { if (_fudge != null) _fudge.Enabled = e.newValue; });
            if (!first) return;

            _library = ContentLoader.LoadDirectory();
            if (_library.Errors.Count > 0)
            {
                _hud.ShowBanner("Content errors:\n" + string.Join("\n", _library.Errors.Take(6)));
                return;
            }
            _select.Fight = (party, encounter) => { _select.Hide(); _party = party.ToList(); Setup(encounter); };
            _select.Explore = (party, level) => { _select.Hide(); _party = party.ToList(); StartWorld(_party, level); };
            _select.LoadGame = LoadFromHeroScreen;
            _select.Create = () =>
            {
                // A new hero starts blank: scores at 10s with Constitution 8, nothing chosen (Brief 10 F1, F2).
                OpenCreation(new CharacterBuild { Name = "", AbilityScores = PointBuy.Start() });
            };
            _select.Edit = OpenCreation;
            _select.Quit = QuitGame;
            _select.Back = ShowMainMenu;
            _mainMenu.NewGame = ShowHeroSelect;
            _mainMenu.Party = ShowHeroSelect;
            _mainMenu.Sandbox = ShowHeroSelect;
            _mainMenu.LoadGame = LoadFromHeroScreen;
            _mainMenu.Quit = QuitGame;
            _creation.Saved = hero => { _creation.Hide(); ShowHeroSelect(hero.Id); };
            _creation.Cancelled = () => { _creation.Hide(); ShowHeroSelect(); };
            // -encounter or -autoplay go straight into the fight with the encounter's own hero; otherwise the hero list comes first.
            bool direct = _autoplay || Environment.GetCommandLineArgs().Contains("-encounter");
            if (_heroArg != null) _party = _heroArg.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(id => _library.Hero(id.Trim())).ToList();
            var levelArg = CommandLineArg("-level");
            if (levelArg != null) StartWorld(_party ?? new List<CharacterBuild> { _library.Hero("example-fighter") }, levelArg);
            else if (direct) Setup(EncounterId);
            else ShowMainMenu();
            if (_clicks != null) StartCoroutine(Clicks(_clicks));
            if (_screenshot != null) StartCoroutine(Screenshot(_screenshot, _screenshotAfter));
        }

        /// <summary>
        /// Workaround: in this Unity 6.7 + URP 17.7 project a screen-space overlay panel is never sized or drawn
        /// (its visual tree stays 0×0). The panel renders into a screen-sized texture instead, drawn over the frame
        /// in <see cref="OnGUI"/>, with mouse positions mapped back into the panel. Run with <c>-overlayUi</c> to try overlay again.
        /// </summary>
        private void DrawUiThroughTexture()
        {
            var ps = Instantiate(_panel.panelSettings);
            ps.clearColor = true;
            ps.colorClearValue = Color.clear;
            ps.SetScreenToPanelSpaceFunction(p => p); // UI Toolkit hands this screen positions with the origin at the top left already.
            _uiSettings = ps;
            ResizeUiTexture();
            _panel.panelSettings = ps;
        }

        private void ResizeUiTexture()
        {
            if (_uiSettings == null) return;
            if (_uiTexture != null && _uiTexture.width == Screen.width && _uiTexture.height == Screen.height) return;
            var old = _uiTexture;
            _uiTexture = new RenderTexture(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32) { name = "Combat UI" };
            _uiSettings.targetTexture = _uiTexture;
            if (old != null) old.Release();
        }

        private void OnGUI()
        {
            if (_uiTexture == null || Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _uiTexture, ScaleMode.StretchToFill, true);
        }

        /// <summary>Verification aid: <c>-clicks "x,y;x,y"</c> (screen pixels from the top left) clicks the mouse there, two seconds apart.</summary>
        private IEnumerator Clicks(string spec)
        {
            var mouse = Mouse.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();
            foreach (var part in spec.Split(';'))
            {
                var xy = part.Split(',');
                var pos = new Vector2(float.Parse(xy[0], System.Globalization.CultureInfo.InvariantCulture),
                    Screen.height - float.Parse(xy[1], System.Globalization.CultureInfo.InvariantCulture));
                yield return new WaitForSecondsRealtime(2f);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new UnityEngine.InputSystem.LowLevel.MouseState { position = pos });
                yield return null;
                yield return null;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new UnityEngine.InputSystem.LowLevel.MouseState { position = pos, buttons = 1 });
                yield return null;
                yield return null;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new UnityEngine.InputSystem.LowLevel.MouseState { position = pos, buttons = 0 });
            }
        }

        private IEnumerator Screenshot(string path, float after)
        {
            yield return new WaitForSecondsRealtime(after);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(path);
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }

        /// <summary>The first screen and the way back from a game: leaves any fight or level running.</summary>
        private void ShowMainMenu()
        {
            Teardown();
            _select.Hide();
            _hud.SetActionBar("", Array.Empty<HudButton>());
            _mainMenu.Show(_uiRoot);
        }

        private void ShowHeroSelect() => ShowHeroSelect(_party?.FirstOrDefault()?.Id);

        private void ShowHeroSelect(string selectedId)
        {
            Teardown();
            _mainMenu.Hide();
            _hud.SetActionBar("", Array.Empty<HudButton>());
            _select.Show(_uiRoot, _library, EncounterId, selectedId);
        }

        private void OpenCreation(CharacterBuild start)
        {
            _select.Hide();
            _creation.Show(_uiRoot, _library, start);
        }

        /// <summary>Builds (or rebuilds) the board, the creatures and the session for an encounter.</summary>
        public void Setup(string encounterId)
        {
            Teardown();
            EncounterId = encounterId;
            _scenario = Scenario.Build(_library, encounterId, (IReadOnlyList<CharacterBuild>)_party);

            _board = new GameObject("Board").AddComponent<BoardView>();
            _board.Build(_scenario.Map, Style);
            _board.GridVisible = _hud.GridToggle.value;
            _creatureRoot = new GameObject("Creatures").transform;
            foreach (var c in _scenario.Combatants)
            {
                var v = CreatureView.Create(c, _board, Style, c.Side == Scenario.PartySide ? PartyColor : TintFor(c), _creatureRoot);
                v.Grid = Grid;
                v.SnapTo(_board);
                _views[c] = v;
            }
            _rig.Init(Camera.main, new Vector3(_board.Width * 0.5f, 0f, _board.Height * 0.5f));

            var random = new FudgeDice(new SeededRandomProvider(Environment.TickCount)) { Enabled = _hud.FudgeToggle.value };
            _fudge = random;
            ICombatDecisions party;
            _bridge = null;
            var session = default(CombatSession);
            // The bridge needs the session and the player's decisions need the bridge: build in two steps.
            var holder = new BridgeHolder();
            var player = new DeferredPlayer(holder);
            _partyDecisions = new SwitchableDecisions(new TacticalAI(), player) { Manual = !_autoplay, Reactions = _reactions };
            party = _partyDecisions;
            _monsterDecisions = new SwitchableDecisions(new TacticalAI(), player) { Manual = _hud.ManualMonstersToggle.value };
            session = CombatSession.FromScenario(_scenario, random, party, _monsterDecisions);
            _bridge = new SessionBridge(session);
            holder.Bridge = _bridge;
            random.Bridge = _bridge;
            _hud.SetActionBar("", Array.Empty<HudButton>());
            _bridge.Start();
        }

        private static Color TintFor(Combatant c)
        {
            int h = (c.DefinitionId ?? c.Id).Aggregate(17, (a, ch) => a * 31 + ch);
            float shift = ((h & 0xff) / 255f - 0.5f) * 0.25f;
            return new Color(Mathf.Clamp01(MonsterColor.r + shift), Mathf.Clamp01(MonsterColor.g + shift * 0.8f), Mathf.Clamp01(MonsterColor.b - shift));
        }

        private void Teardown()
        {
            StopAllCoroutinesExceptScreenshot();
            _bridge?.Dispose();
            _bridge = null;
            if (_board != null) Destroy(_board.gameObject);
            if (_creatureRoot != null) Destroy(_creatureRoot.gameObject);
            _views.Clear();
            _hud.ClearNameplates();
            _hud.ClearLog();
            _hud.HideBanner();
            _hud.HidePrompt();
            _hud.SetHint("");
            _shownRequest = null;
            _playing = false;
            _active = null;
            ClearWorld();
        }

        private void StopAllCoroutinesExceptScreenshot()
        {
            foreach (var v in _views.Values) if (v != null) v.StopAllCoroutines();
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnDestroy()
        {
            _panel?.UnregisterUIReloadCallback(OnUIReload);
            _bridge?.Dispose();
        }

        // ---- Main loop ----

        private void Update()
        {
            ResizeUiTexture();
            if (_hud == null) return;
            _hud.Tick();
            if (_world != null && WorldUpdate()) return;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && _bridge != null)
            {
                // Esc backs out of choosing a target first; otherwise it opens or closes the menu.
                var waiting = _bridge?.Pending;
                if (!_hud.MenuOpen && waiting != null && waiting == _shownRequest && waiting.Kind == RequestKind.Command && _mode == Mode.Power)
                    SetMode(waiting, Mode.Walk);
                else
                    _hud.SetMenu(!_hud.MenuOpen);
            }
            if (_bridge == null) return;
            if (kb != null && kb.gKey.wasPressedThisFrame && !_hud.MenuOpen) _hud.GridToggle.value = !_hud.GridToggle.value;
            if (_bridge.Failure != null)
            {
                _hud.ShowBanner("The rules thread stopped:\n" + _bridge.Failure.Message);
                Debug.LogException(_bridge.Failure);
                _bridge.Dispose();
                _bridge = null;
                return;
            }

            // Play events until one needs time on screen or the rules wait for a decision.
            for (int guard = 0; guard < 50 && !_playing; guard++)
            {
                var r = _bridge.WaitForPending(guard == 0 ? 2 : 0);
                if (r == null || r.Kind != RequestKind.Event) break;
                PlayEvent(r);
            }

            var pending = _bridge.Pending;
            if (pending != null || _bridge.Finished) RefreshViews();
            if (pending != null && !_playing && pending.Kind != RequestKind.Event) HandleDecision(pending);
            else if (pending == null || pending.Kind == RequestKind.Event) _board?.ClearHighlights();
        }

        /// <summary>Ice blue for icy and freezing zones, violet for force, orange for fire, pale gold for a guardian.</summary>
        private static Color ZoneColor(PowerZone z)
        {
            var types = z.Def.EnterOrStartDamage?.Types ?? z.Def.StartAdjacentDamage?.Types ?? z.Def.EndAdjacentHit?.Types ?? z.Def.SustainGrabDamage?.Types ?? DamageTypes.None;
            if (z.Def.DifficultTerrain || (types & DamageTypes.Cold) != 0) return new Color(0.55f, 0.85f, 1f);
            if ((types & DamageTypes.Fire) != 0) return new Color(1f, 0.55f, 0.15f);
            if ((types & DamageTypes.Force) != 0) return new Color(0.7f, 0.5f, 1f);
            if ((types & DamageTypes.Necrotic) != 0) return new Color(0.5f, 0.3f, 0.65f);
            if ((types & DamageTypes.Poison) != 0) return new Color(0.55f, 0.85f, 0.35f);
            if (z.Def.Obscured != Obscurement.None || z.Def.BlocksSight) return new Color(0.75f, 0.78f, 0.85f); // fog
            return new Color(1f, 0.92f, 0.6f);
        }

        /// <summary>Safe only while the rules thread waits (or has finished).</summary>
        private void RefreshViews()
        {
            if (_board != null && Grid != null)
            {
                _board.ShowItems(Grid.Items.Select(i => i.Position).ToList());
                _board.ShowZones(Grid.Zones.Select(z => (z.Area, z.Conjuration, ZoneColor(z))).ToList());
            }
            var cam = _rig.Camera;
            foreach (var kv in _views)
            {
                var c = kv.Key;
                var v = kv.Value;
                bool placed = Grid.IsPlaced(c);
                v.gameObject.SetActive(placed);
                if (!placed)
                {
                    _hud.Nameplate(c, Vector3.zero, cam, "", Color.white, false);
                    continue;
                }
                v.SnapTo(_board);
                v.Refresh(c == _active);
                _hud.Nameplate(c, v.transform.position + Vector3.up * (v.Height + 0.25f), cam, Plate(c),
                    c.Side == Scenario.PartySide ? new Color(0.75f, 0.88f, 1f) : new Color(1f, 0.8f, 0.75f), true);
            }
            // Heroes next in line with the one acting: click a name to act with that hero (Brief 09 §6).
            var pending = _bridge.Pending;
            var switchable = pending != null && pending.Kind == RequestKind.Command && pending.Actor.Side == Scenario.PartySide
                ? _bridge.Session.SwitchTargets(pending.Actor) : (IReadOnlyList<Combatant>)Array.Empty<Combatant>();
            var enc = _bridge.Session.Encounter;
            _hud.SetTurnOrder(enc.Initiative.Order.Select(c => new HudCreature
            {
                Name = c.Id,
                Info = Plate(c, line: false) + (enc.IsPaused(c) ? " · turn paused" : ""),
                Select = switchable.Contains(c) ? () => SwitchTo(c) : (Action)null,
                Active = c == _active,
                Party = c.Side == Scenario.PartySide,
                Details = () => Details(c),
                Down = c.HitPoints.State != LifeState.Conscious,
                Computer = c.Side == Scenario.PartySide && _partyDecisions != null && !_partyDecisions.PlayerRuns(c),
                Toggle = c.Side == Scenario.PartySide && _partyDecisions != null && !_autoplay ? () => ToggleComputer(c) : (Action)null,
            }));
        }

        /// <summary>Stops the acting hero's turn here and acts with <paramref name="ally"/>; the turn can be picked up again.</summary>
        private void SwitchTo(Combatant ally)
        {
            var r = _bridge?.Pending;
            if (r == null || r.Kind != RequestKind.Command || !_bridge.Session.SwitchTargets(r.Actor).Contains(ally)) return;
            Answer(r, CombatCommand.SwitchTo(ally));
        }

        /// <summary>
        /// Hands a hero to the computer or takes it back (Brief 09 P7). If the hero is waiting for your command right now,
        /// the computer takes over this turn at once.
        /// </summary>
        private void ToggleComputer(Combatant c)
        {
            bool toComputer = _partyDecisions.PlayerRuns(c);
            _partyDecisions.SetPlayerRuns(c, !toComputer);
            var pending = _bridge?.Pending;
            if (toComputer && pending != null && pending.Kind == RequestKind.Command && pending.Actor == c)
                Answer(pending, SwitchableDecisions.Handover);
        }

        /// <summary>
        /// What the player is told about a creature: everything about the party; for monsters, bloodied state, conditions
        /// and marks but not hit points or defenses (Brief 06 D7; 01 "Informing Players (DMG pp. 26–27)").
        /// </summary>
        /// <summary>
        /// The panel shown while hovering a name in the turn order. A hero: everything on its sheet that matters in a fight.
        /// A monster: what the heroes can see, and its defenses as far as their attacks have shown them (Brief 10 F7, F8).
        /// </summary>
        private readonly Dictionary<Combatant, string> _details = new Dictionary<Combatant, string>();

        /// <summary>
        /// The game state may be read only while the rules thread waits for an answer (SessionBridge); between requests the
        /// last panel shown for the creature stands in.
        /// </summary>
        private string Details(Combatant c)
        {
            if (Grid == null) return "";
            if (_bridge?.Pending == null) return _details.TryGetValue(c, out var old) ? old : $"<b>{c.Id}</b>";
            return _details[c] = DetailsNow(c);
        }

        private string DetailsNow(Combatant c)
        {
            var sb = new System.Text.StringBuilder();
            var hp = c.HitPoints;
            bool hero = c.Side == Scenario.PartySide;
            bool reveal = hero || _hud.RevealToggle.value;
            sb.Append($"<b>{c.Id}</b>");
            if (!string.IsNullOrEmpty(c.Role)) sb.Append($"   <color=#a9adb3>Level {c.Level} {c.Role}</color>");
            sb.Append("\n");
            string state = hp.State == LifeState.Dead ? "dead" : hp.State == LifeState.Dying ? $"dying ({hp.DeathSaveFailures} failed death saves)" : null;
            if (reveal)
            {
                sb.Append($"Hit points {hp.Current}/{hp.Maximum}" + (hp.Temporary > 0 ? $" (+{hp.Temporary} temporary)" : "") + $"   Bloodied at {hp.BloodiedValue}");
                if (state != null) sb.Append($"   {state}");
                sb.Append("\n");
            }
            else sb.Append(state ?? (hp.IsBloodied ? "Bloodied" : "Not bloodied")).Append("\n");
            if (hp.IsAdventurer && reveal)
                sb.Append($"Healing surges {hp.SurgesRemaining} (worth {hp.SurgeValue})   Action points {c.ActionPoints.Count}   Second wind {(c.SecondWindUsed ? "used" : "ready")}\n");
            string D(DefenseKind k)
            {
                if (reveal) return c.Defense(k).ToString();
                return Grid.Knowledge.Describe(c, k);
            }
            sb.Append($"AC {D(DefenseKind.AC)}   Fortitude {D(DefenseKind.Fortitude)}   Reflex {D(DefenseKind.Reflex)}   Will {D(DefenseKind.Will)}\n");
            if (!reveal) sb.Append("<color=#a9adb3>Defenses as far as your attacks have shown them.</color>\n");
            sb.Append($"Speed {c.Speed}");
            if (hero)
            {
                sb.Append($"   Initiative {c.InitiativeModifier:+0;-0}");
                if (c.HealSkill != null) sb.Append($"   Heal {c.HealSkill.Value:+0;-0}");
                sb.Append("\n");
                if (c.MainWeapon != null) sb.Append($"Wielding {c.MainWeapon.Name}" + (c.OffHandWeapon != null ? $" and {c.OffHandWeapon.Name}" : "") + (c.Shield != null ? $", {c.Shield.Name}" : "") + "\n");
                var spent = c.PowerDefinitions.Where(p => p.Usage != PowerUsage.AtWill && !c.Powers.IsAvailable(p.Id)).Select(p => p.Name).ToList();
                if (spent.Count > 0) sb.Append($"Expended: {string.Join(", ", spent)}\n");
            }
            else sb.Append("\n");
            var conds = c.Conditions.All.Where(k => k != Condition.Dying && k != Condition.Unconscious && k != Condition.Helpless)
                .Select(k => k.ToString().ToLowerInvariant()).ToList();
            if (conds.Count > 0) sb.Append($"Conditions: {string.Join(", ", conds)}\n");
            var effects = c.Effects.Select(e => $"{e.Name} ({e.Duration})").Distinct().ToList();
            if (effects.Count > 0) sb.Append($"Effects: {string.Join("; ", effects)}");
            if (!hero && _world != null) sb.Append("\n").Append(_world.KnowledgeText(c)); // Brief 11 E13
            return sb.ToString().TrimEnd();
        }

        /// <summary>A defense as the player may see it: a hero's exactly, a monster's as far as it is known (Brief 10 F8).</summary>
        private string DefenseShown(Combatant c, DefenseKind k) =>
            c.Side == Scenario.PartySide || _hud.RevealToggle.value ? c.Defense(k).ToString() : Grid.Knowledge.Describe(c, k);

        private string Plate(Combatant c, bool line = true)
        {
            var parts = new List<string>();
            bool reveal = c.Side == Scenario.PartySide || _hud.RevealToggle.value;
            if (c.HitPoints.State == LifeState.Dead) parts.Add("dead");
            else if (c.HitPoints.State == LifeState.Dying) parts.Add("dying");
            else if (reveal) parts.Add($"{c.HitPoints.Current}/{c.HitPoints.Maximum} hp" + (c.HitPoints.Temporary > 0 ? $" +{c.HitPoints.Temporary}" : ""));
            else if (c.HitPoints.IsBloodied) parts.Add("bloodied");
            if (reveal && c.Side != Scenario.PartySide)
                parts.Add($"AC {c.Defense(DefenseKind.AC)} F {c.Defense(DefenseKind.Fortitude)} R {c.Defense(DefenseKind.Reflex)} W {c.Defense(DefenseKind.Will)}");
            var conds = c.Conditions.All.Where(k => k != Condition.Dying && k != Condition.Unconscious && k != Condition.Helpless)
                .Select(k => k == Condition.Marked && c.MarkedBy != null ? $"marked by {c.MarkedBy}" : k.ToString().ToLowerInvariant()).ToList();
            parts.AddRange(conds);
            if (!line) return string.Join(", ", parts);
            return parts.Count == 0 ? c.Id : $"{c.Id}\n{string.Join(", ", parts)}";
        }

        // ---- Events ----

        private void PlayEvent(Request r)
        {
            var e = r.Event;
            switch (e.Kind)
            {
                case CombatEventKind.Log:
                    _hud.AppendLog(e.Text);
                    // On the computer's turns, what happens is also spelled out above the action bar, one beat at a time.
                    if (Paced) { _hud.SetHint(e.Text); StartCoroutine(Hold(r, 0.55f)); }
                    else _bridge.Answer(r, null);
                    break;
                case CombatEventKind.Status:
                    _hud.AppendLog(e.Text);
                    if (e.Actor != null && _views.TryGetValue(e.Actor, out var sv) && (e.Text.EndsWith("bloodied.") || e.Text.Contains(" is ")))
                        _hud.Float(sv.transform.position + Vector3.up * (sv.Height + 0.6f), _rig.Camera, StatusWord(e.Text), new Color(1f, 0.75f, 0.3f));
                    _bridge.Answer(r, null);
                    break;
                case CombatEventKind.TurnStarted:
                    _active = e.Actor;
                    _shownRequest = null;
                    if (_views.TryGetValue(e.Actor, out var tv) && Grid.IsPlaced(e.Actor)) _rig.FocusOn(tv.transform.position);
                    if (Paced) _hud.SetHint($"{e.Actor.Id}'s turn");
                    StartCoroutine(Hold(r, Paced ? 1.0f : e.Actor.Side == Scenario.PartySide && !_autoplay ? 0.1f : 0.45f));
                    break;
                case CombatEventKind.Moved:
                    if (_views.TryGetValue(e.Actor, out var mv)) StartCoroutine(Play(r, mv.WalkAlong(e.Path, Paced ? 3f : 5f)));
                    else _bridge.Answer(r, null);
                    break;
                case CombatEventKind.Attack:
                    if (_views.TryGetValue(e.Actor, out var av) && _views.TryGetValue(e.Target, out var target))
                    {
                        _hud.Float(target.transform.position + Vector3.up * (target.Height + 0.3f), _rig.Camera,
                            e.Critical ? "Critical!" : e.Hit ? "Hit" : "Miss", e.Hit ? new Color(1f, 0.9f, 0.4f) : new Color(0.75f, 0.75f, 0.8f));
                        StartCoroutine(Play(r, av.Lunge(target.transform.position, e.Hit)));
                    }
                    else _bridge.Answer(r, null);
                    break;
                case CombatEventKind.Damage:
                    if (_views.TryGetValue(e.Target, out var dv))
                        _hud.Float(dv.transform.position + Vector3.up * (dv.Height + 0.9f), _rig.Camera, $"-{e.Amount}", new Color(1f, 0.35f, 0.3f));
                    StartCoroutine(Hold(r, Paced ? 0.7f : 0.3f));
                    break;
                case CombatEventKind.Ended:
                    _hud.AppendLog(e.Text);
                    _hud.ShowBanner(e.Text);
                    _bridge.Answer(r, null);
                    break;
                default:
                    _bridge.Answer(r, null);
                    break;
            }
        }

        /// <summary>
        /// The computer is running the creature whose turn it is (a monster, or a hero handed to it), in a fight the player is
        /// watching: play it slowly enough to follow (Brief 10 F5). Autoplay checks keep the quick pace.
        /// </summary>
        private bool Paced => !_autoplay && _active != null && (_active.Side == Scenario.PartySide
            ? _partyDecisions != null && !_partyDecisions.PlayerRuns(_active)
            : _monsterDecisions == null || !_monsterDecisions.Manual);

        private static string StatusWord(string text)
        {
            if (text.EndsWith("is bloodied.")) return "Bloodied";
            if (text.EndsWith("is dead.")) return "Dead";
            if (text.EndsWith("is dying.")) return "Dying";
            return "";
        }

        private IEnumerator Hold(Request r, float seconds)
        {
            _playing = true;
            yield return new WaitForSecondsRealtime(seconds);
            _playing = false;
            _bridge?.Answer(r, null);
        }

        private IEnumerator Play(Request r, IEnumerator animation)
        {
            _playing = true;
            yield return StartCoroutine(animation);
            _playing = false;
            _bridge?.Answer(r, null);
        }

        // ---- Decisions ----

        private void HandleDecision(Request r)
        {
            if (r != _shownRequest)
            {
                _shownRequest = r;
                OnNewRequest(r);
            }
            switch (r.Kind)
            {
                case RequestKind.Command:
                    if (_barDirty) BuildActionBar(r);
                    CommandInput(r);
                    break;
                case RequestKind.Squares:
                    SquaresInput(r);
                    break;
                default:
                    _board.ClearHighlights();
                    break;
            }
        }

        private void OnNewRequest(Request r)
        {
            _hud.HidePrompt();
            _hud.SetHint("");
            switch (r.Kind)
            {
                case RequestKind.Command:
                    _active = r.Actor;
                    _power = null;
                    _mode = _bridge.Session.Encounter.Budget.CanTake(ActionType.Move) ? Mode.Walk : Mode.Power;
                    PrepareMode(r);
                    BuildActionBar(r);
                    if (r.LastRefusal != null) _hud.SetHint("Not allowed: " + r.LastRefusal);
                    break;
                case RequestKind.YesNo:
                    _hud.SetActionBar("", Array.Empty<HudButton>());
                    _hud.ShowPrompt(r.Text, ("Yes", () => Answer(r, true)), ("No", () => Answer(r, false)));
                    break;
                case RequestKind.Option:
                    _hud.SetActionBar("", Array.Empty<HudButton>());
                    _hud.ShowPrompt(r.Text, r.Options.Select((o, i) => (o, (Action)(() => Answer(r, i)))).ToArray());
                    break;
                case RequestKind.Creature:
                    _hud.SetActionBar("", Array.Empty<HudButton>());
                    _hud.ShowPrompt(r.Text, r.Choices.Select(c => (c.Id, (Action)(() => Answer(r, c))))
                        .Append(("None", () => Answer(r, null))).ToArray());
                    break;
                case RequestKind.Squares:
                    _hud.SetActionBar("", Array.Empty<HudButton>());
                    _squareChoices = r.Forced ? ForcedDestinations(r) : ShiftDestinations(r);
                    _hud.ShowPrompt(r.Text + (_squareChoices.Count == 0 ? " There is nowhere to go." : " Click a highlighted square."),
                        ("Don't move", () => Answer(r, (IReadOnlyList<GridPos>)Array.Empty<GridPos>())));
                    break;
            }
        }

        private void Answer(Request r, object value)
        {
            _hud.HidePrompt();
            _hud.SetHint("");
            _board.ClearHighlights();
            _bridge.Answer(r, value);
        }

        // ---- The active creature's turn ----

        private void PrepareMode(Request r)
        {
            var me = r.Actor;
            _reach = new Dictionary<GridPos, PathOption>();
            _targets = new List<Combatant>();
            _chargePaths.Clear();
            switch (_mode)
            {
                case Mode.Walk: _reach = Pathfinder.Reachable(Grid, me, MoveMode.Walk); break;
                case Mode.Shift: _reach = Pathfinder.Reachable(Grid, me, MoveMode.Shift); break;
                case Mode.Run: _reach = Pathfinder.Reachable(Grid, me, MoveMode.Run); break;
                case Mode.DoubleMove: _reach = Pathfinder.Reachable(Grid, me, MoveMode.Walk, Movement.Allowance(me, MoveMode.Walk)); break;
                case Mode.Charge:
                case Mode.ChargeRush:
                    var mba = _mode == Mode.ChargeRush ? me.PowerDefinitions.FirstOrDefault(p => p.IsBullRush) : me.MeleeBasicAttack;
                    foreach (var e in Grid.Combatants.Where(e => !e.IsAllyOf(me) && CombatSession.IsUp(e)))
                    {
                        var best = Pathfinder.Reachable(Grid, me, MoveMode.Charge, 0, e).Values
                            .Where(o => mba != null && GridGeometry.Adjacent(BattleGrid.SpaceAt(me, o.Destination), Grid.SpaceOf(e)))
                            .OrderBy(o => o.Risk).ThenBy(o => o.Cost).FirstOrDefault();
                        if (best == null) continue;
                        _chargePaths[e] = best.Path;
                        _targets.Add(e);
                    }
                    break;
                case Mode.ZoneMove:
                    _zoneSquares = _zone == null ? new List<GridPos>()
                        : !_zone.Conjuration
                            // A zone that fills an area (stinking cloud) moves by its centre square, up to its move distance.
                            ? Zones.AreaMoveOrigins(Grid, _zone).Select(o => new GridPos(o.X + (_zone.Area.Width - 1) / 2, o.Y + (_zone.Area.Height - 1) / 2)).ToList()
                            : Zones.MoveDestinations(Grid, _zone)
                                .Where(p => Targeting.Range(Grid, Grid.SpaceOf(me), GridRect.Square(p)) <= System.Math.Max(1, _zone.Power.Range.Distance)).ToList();
                    break;
                case Mode.ZoneAttack:
                    _targets = _zone == null ? new List<Combatant>() : Zones.AttackTargets(Grid, _zone);
                    break;
                case Mode.FirstAid:
                    _targets = Grid.Combatants.Where(a => FirstAid.Problem(Grid, me, a) == null).ToList();
                    break;
                case Mode.Power:
                    _areas = new List<GridRect>();
                    _zoneTargets = _power != null && _power.Target.Kind == TargetKind.ConjurationOrZone ? Zones.DispelTargets(Grid, me, _power) : new List<PowerZone>();
                    if (_power != null && _power.Target.Kind == TargetKind.ConjurationOrZone) { }
                    else if (_power != null && PowerResolver.UsesArea(_power))
                        _areas = PowerResolver.AreaChoices(Grid, me, _power);
                    else if (_power != null)
                        _targets = Grid.Combatants.Where(t => CanStartWith(me, _power, t)).ToList();
                    break;
            }
        }

        /// <summary>A creature that can be one of the power's targets: alone, or with another (two-target powers).</summary>
        private bool CanStartWith(Combatant me, PowerDefinition power, Combatant t) =>
            PowerResolver.CheckUse(Grid, me, power, new[] { t }) == null
            || (power.Target.Count > 1 && Grid.Combatants.Any(o => o != t && PowerResolver.CheckUse(Grid, me, power, new[] { t, o }) == null));

        /// <summary>Creatures picked so far for a power with more than one target (twin strike, split the tree).</summary>
        private readonly List<Combatant> _picked = new List<Combatant>();

        private void SetMode(Request r, Mode mode, PowerDefinition power = null)
        {
            _picked.Clear();
            _mode = mode;
            _power = power;
            PrepareMode(r);
            BuildActionBar(r);
            _hud.SetHint(mode == Mode.Power && power != null
                ? (PowerResolver.UsesArea(power) ? $"{power.Name}: point at where to aim it, then click."
                    : power.Target.Kind == TargetKind.ConjurationOrZone ? $"{power.Name}: click a highlighted conjuration or zone."
                    : $"{power.Name}: click a highlighted target.")
                : "");
        }

        private void BuildActionBar(Request r)
        {
            _barDirty = false;
            var me = r.Actor;
            var enc = _bridge.Session.Encounter;
            var budget = enc.Budget;
            bool move = budget.CanTake(ActionType.Move);
            bool standard = budget.CanTake(ActionType.Standard);
            string Mark(bool ok) => ok ? "✓" : "✗";
            string title = $"{me.Id}'s turn   Standard {Mark(standard)}   Move {Mark(move)}   Minor {Mark(budget.CanTake(ActionType.Minor))}" +
                           (me.HitPoints.IsAdventurer ? $"   Action points {me.ActionPoints.Count}   Surges {me.HitPoints.SurgesRemaining}" : "");
            var mates = me.Side == Scenario.PartySide ? _bridge.Session.SwitchTargets(me) : (IReadOnlyList<Combatant>)Array.Empty<Combatant>();
            if (mates.Count > 0) title += $"\nAlso up now: {string.Join(", ", mates.Select(m => m.Id))}. Click a name in the turn order to switch.";
            var buttons = new List<HudButton>();
            bool prone = me.Conditions.Has(Condition.Prone);
            HudButton ModeButton(string label, Mode m, bool enabled, string tip, string act) => new HudButton
            {
                Label = label, Enabled = enabled, Selected = _mode == m, Tooltip = tip, OnClick = () => SetMode(r, m), Action = act,
            };
            buttons.Add(ModeButton("Walk", Mode.Walk, move && !prone, "Move action: move up to your speed.", "Move"));
            buttons.Add(ModeButton("Shift", Mode.Shift, move && !prone, "Move action: move 1 square without provoking opportunity attacks.", "Move"));
            buttons.Add(ModeButton("Run", Mode.Run, move && !prone, "Move action: speed + 2; −5 to attack rolls and you grant combat advantage until your next turn.", "Move"));
            buttons.Add(ModeButton("Double move", Mode.DoubleMove, move && standard && !prone, "Two move actions: move up to twice your speed.", "Move ×2"));
            buttons.Add(ModeButton("Charge", Mode.Charge, standard && !prone && me.MeleeBasicAttack != null, "Standard action: move and make a melee basic attack with +1.", "Standard"));
            buttons.Add(ModeButton("Charge (bull rush)", Mode.ChargeRush, standard && !prone && me.PowerDefinitions.Any(p => p.IsBullRush),
                "Standard action: move, then bull rush the target with +1: push it 1 square and shift into its space.", "Standard"));
            foreach (var p in me.PowerDefinitions.Where(p => !p.IsTriggered))
            {
                var action = Encounter.ToActionType(p.Action);
                bool available = me.Powers.IsAvailable(p.Id);
                bool canAct = budget.CanTake(action);
                string unmet = PowerResolver.RequirementUnmet(me, p.Requirement);
                bool requirement = unmet == null;
                var pp = p;
                buttons.Add(new HudButton
                {
                    Label = p.Name,
                    Detail = $"{(p.Usage == PowerUsage.AtWill ? "At-will" : p.Usage.ToString())} · {p.Action}",
                    Usage = UsageOf(p.Usage), Action = ActionTag(p.Action),
                    Enabled = available && canAct && requirement,
                    Selected = _mode == Mode.Power && _power == p,
                    Tooltip = (!available ? "<color=#ffb070>Expended.</color>\n" : !canAct ? $"<color=#ffb070>No {action.ToString().ToLowerInvariant()} action left.</color>\n"
                               : !requirement ? $"<color=#ffb070>{char.ToUpperInvariant(unmet[0]) + unmet.Substring(1)}.</color>\n" : "")
                              + Describe(me, p) + "\n" + PowerText.Full(p),
                    OnClick = () =>
                    {
                        // A zone or wall with no targets (sacred circle, wall of fire) still asks where to put it.
                        if (pp.Range.IsPersonal || pp.Target.Kind == TargetKind.Self || (pp.Target.Kind == TargetKind.None && !PowerResolver.UsesArea(pp))) Answer(r, CombatCommand.Power(pp.Id));
                        else SetMode(r, Mode.Power, pp);
                    },
                });
            }
            AddFeatureButtons(r, me, budget, buttons);
            AddSustainButtons(r, me, budget, buttons);
            AddZoneButtons(r, me, budget, buttons);
            AddWeaponButtons(r, me, budget, buttons);
            if (prone) buttons.Add(new HudButton { Label = "Stand up", Enabled = move, Action = "Move", OnClick = () => Answer(r, CombatCommand.StandUp()) });
            if (Grabs.GrabsOn(me).Any())
                buttons.Add(new HudButton
                {
                    Label = "Escape", Enabled = move, Action = "Move",
                    Tooltip = "Move action: Acrobatics against the grabber's Reflex or Athletics against its Fortitude (or the grab's escape DC). On a success you are free and can shift 1 square.",
                    OnClick = () => Answer(r, CombatCommand.Escape()),
                });
            {
                bool canHide = Stealth.HideCandidates(Grid, Grid.Combatants.ToList(), me).Any();
                buttons.Add(new HudButton
                {
                    Label = "Hide", Enabled = move && canHide, Action = "Move",
                    Tooltip = "Move action: a Stealth check against each enemy's passive Perception. Needs superior cover or total concealment (or no line of sight) against the enemy; attacking ends it." + (canHide ? "" : " Nothing here to hide behind."),
                    OnClick = () => Answer(r, CombatCommand.Hide()),
                });
                if (Stealth.HiddenFrom(me).Any())
                    buttons.Add(new HudButton
                    {
                        Label = "Find hidden", Enabled = budget.CanTake(ActionType.Minor), Action = "Minor",
                        Tooltip = "Minor action: a Perception check against the Stealth result of each enemy hidden from you.",
                        OnClick = () => Answer(r, CombatCommand.FindHidden()),
                    });
            }
            if (me.CanSecondWind)
                buttons.Add(new HudButton
                {
                    Label = "Second wind", Enabled = standard && !me.SecondWindUsed && me.HitPoints.SurgesRemaining > 0,
                    Action = "Standard", Usage = HudUsage.Encounter,
                    Tooltip = "Standard action, once per encounter: spend a healing surge and gain +2 to all defenses until your next turn.",
                    OnClick = () => Answer(r, CombatCommand.SecondWind()),
                });
            buttons.Add(new HudButton { Label = "Total defense", Enabled = standard, Action = "Standard", Tooltip = "Standard action: +2 to all defenses until your next turn.", OnClick = () => Answer(r, CombatCommand.TotalDefense()) });
            if (me.HitPoints.IsAdventurer)
                buttons.Add(new HudButton
                {
                    Label = "Action point", Enabled = me.ActionPoints.CanSpend(enc.Round, enc.InSurpriseRound) && budget.CanAct && !budget.OnlyFreeActions,
                    Tooltip = "Free action: gain an extra standard action.", Action = "Free",
                    OnClick = () => Answer(r, CombatCommand.ActionPoint(ActionType.Standard)),
                });
            if (me.HealSkill != null)
            {
                bool anyone = Grid.Combatants.Any(a => FirstAid.Problem(Grid, me, a) == null);
                buttons.Add(new HudButton
                {
                    Label = "First aid", Enabled = standard && anyone, Selected = _mode == Mode.FirstAid, Action = "Standard",
                    Tooltip = $"Standard action, Heal {me.HealSkill.Value:+0;-0} against an adjacent ally: DC 10 lets it use its second wind; " +
                              "DC 15 grants a saving throw (or +2 to its next one), or stabilizes it if it is dying." + (anyone ? "" : " No adjacent ally needs it."),
                    OnClick = () => SetMode(r, Mode.FirstAid),
                });
            }
            if (me.Side == Scenario.PartySide)
                buttons.Add(new HudButton
                {
                    Label = "Delay", Enabled = budget.ActionsTaken == 0, Action = "Free",
                    Tooltip = budget.ActionsTaken == 0
                        ? "Free action, before doing anything else: step out of the turn order and act later this round, after any other creature's turn."
                        : "Only before taking any action this turn.",
                    OnClick = () => Answer(r, CombatCommand.Delay()),
                });
            buttons.Add(new HudButton { Label = "End turn", Tooltip = "Enter", OnClick = () => Answer(r, CombatCommand.EndTurn()) });
            _hud.SetActionBar(title, buttons);
        }

        /// <summary>Your zones and conjurations: sustain, end, move, attack (Brief 08 step 5).</summary>
        private void AddZoneButtons(Request r, Combatant me, ActionBudget budget, List<HudButton> buttons)
        {
            foreach (var z in Grid.Zones.Where(z => z.Owner == me).ToList())
            {
                var zz = z;
                string title = char.ToUpperInvariant(z.Name[0]) + z.Name.Substring(1);
                if (z.Def.Lasts == ZoneLasts.Sustained && z.Def.SustainAction != null && !z.CreatedThisTurn)
                {
                    var action = Encounter.ToActionType(z.Def.SustainAction.Value);
                    buttons.Add(new HudButton
                    {
                        Label = $"Sustain {z.Name}", Enabled = !z.SustainedThisTurn && budget.CanTake(action), Action = action.ToString(),
                        Tooltip = z.SustainedThisTurn ? "Already sustained this turn." : $"{action} action: keep the {z.Name} until the end of your next turn. Otherwise it ends at the end of this turn.",
                        OnClick = () => Answer(r, CombatCommand.Sustain(zz)),
                    });
                }
                if (z.Def.DismissAsMinor)
                    buttons.Add(new HudButton
                    {
                        Label = $"End {z.Name}", Enabled = budget.CanTake(ActionType.Minor), Action = "Minor",
                        Tooltip = $"Minor action: end the {z.Name} now.", OnClick = () => Answer(r, CombatCommand.Dismiss(zz)),
                    });
                if (z.Def.ReleaseAsFree && Grabs.HeldBy(Grid, z).Count > 0)
                    buttons.Add(new HudButton
                    {
                        Label = $"Let go ({z.Name})", Action = "Free",
                        Tooltip = $"Free action: the {z.Name} lets go of {string.Join(", ", Grabs.HeldBy(Grid, z).Select(h => h.Id))}.",
                        OnClick = () => Answer(r, CombatCommand.Release(zz)),
                    });
                if (z.Def.MoveDistance > 0)
                {
                    var action = Encounter.ToActionType(z.Def.MoveAction);
                    bool holding = Zones.Holding(Grid, z), canMove = Zones.CanMoveNow(Grid, z);
                    // Several conjurations of one power (soldiers, knights) are told apart by where they stand.
                    string where = z.Group != null ? $" ({z.Area.X},{z.Area.Y})" : "";
                    string shared = z.Group == null ? "" : z.Def.MoveGroupTotal ? $" The {z.Group.Members.Count} share {z.Def.MoveDistance} squares of movement." : " Each can move once per move action.";
                    buttons.Add(new HudButton
                    {
                        Label = $"Move {z.Name}{where}", Enabled = canMove && (!z.MoveCostsAction || budget.CanTake(action)), Selected = _mode == Mode.ZoneMove && _zone == z,
                        Action = z.MoveCostsAction ? action.ToString() : "Free",
                        Tooltip = holding ? $"The {z.Name} has hold of a creature." : !canMove ? "Already moved this round."
                            : $"{(z.MoveCostsAction ? action + " action" : "Part of the move action already taken")}: move the {z.Name} up to {Zones.MoveAllowance(z)} squares.{shared}",
                        OnClick = () => { _zone = zz; SetMode(r, Mode.ZoneMove); },
                    });
                }
                if (z.CanAttack)
                {
                    var action = Encounter.ToActionType(z.Def.AttackAction.Value);
                    bool any = Zones.AttackTargets(Grid, z).Count > 0, holding = Zones.Holding(Grid, z);
                    buttons.Add(new HudButton
                    {
                        Label = $"{title} attack", Enabled = any && !holding && budget.CanTake(action), Selected = _mode == Mode.ZoneAttack && _zone == z, Action = action.ToString(),
                        Tooltip = holding ? $"The {z.Name} has hold of a creature." : !any ? $"No creature next to the {z.Name}." : $"{action} action: the {z.Name} attacks a creature next to it ({z.Power.Name}).",
                        OnClick = () => { _zone = zz; SetMode(r, Mode.ZoneAttack); },
                    });
                }
            }
        }

        /// <summary>Hunter's Quarry and Warlock's Curse: a minor action on the nearest enemy you can see.</summary>
        private void AddFeatureButtons(Request r, Combatant me, ActionBudget budget, List<HudButton> buttons)
        {
            bool minor = budget.CanTake(ActionType.Minor);
            void Add(string label, string tip, List<Combatant> candidates, bool used, Func<Combatant, CombatCommand> make)
            {
                string why = used ? "Already used this turn." : candidates.Count == 0 ? "No enemy in sight." : null;
                buttons.Add(new HudButton
                {
                    Label = label, Detail = "Minor", Action = "Minor", Enabled = minor && why == null,
                    Tooltip = (why != null ? $"<color=#ffb070>{why}</color>\n" : "") + tip,
                    OnClick = () =>
                    {
                        if (candidates.Count == 1) { Answer(r, make(candidates[0])); return; }
                        _hud.ShowPrompt($"{label}: which enemy?", candidates.Select(c => (c.Id, (Action)(() => Answer(r, make(c)))))
                            .Append(("Cancel", (Action)(() => _hud.HidePrompt()))).ToArray());
                    },
                });
            }
            if (me.HasFeat("power-attack"))
            {
                int tier = me.Level >= 21 ? 3 : me.Level >= 11 ? 2 : 1;
                buttons.Add(new HudButton
                {
                    Label = "Power attack", Detail = me.PowerAttackOn ? "On" : "Off", Selected = me.PowerAttackOn, Enabled = true, Action = "Free",
                    Tooltip = $"Power Attack: while on, your melee attacks take -2 to the attack roll and, on a hit, deal +{2 * tier} damage (+{3 * tier} with a two-handed weapon). Opportunity attacks too. Click to switch.",
                    OnClick = () => { me.PowerAttackOn = !me.PowerAttackOn; BuildActionBar(r); },
                });
            }
            if (me.HasFeat("radiant-power"))
            {
                int extra = me.Level >= 21 ? 6 : me.Level >= 11 ? 4 : 2;
                buttons.Add(new HudButton
                {
                    Label = "Radiant power", Detail = me.RadiantPowerOn ? "On" : "Off", Selected = me.RadiantPowerOn, Enabled = true, Action = "Free",
                    Tooltip = $"Radiant Power: while on, your implement attacks take -2 to the attack roll and, on a hit, deal {extra} extra radiant damage. Click to switch.",
                    OnClick = () => { me.RadiantPowerOn = !me.RadiantPowerOn; BuildActionBar(r); },
                });
            }
            if (me.HasFeat("enlarged-dragon-breath"))
            {
                buttons.Add(new HudButton
                {
                    Label = "Enlarged breath", Detail = me.EnlargedBreathOn ? "On" : "Off", Selected = me.EnlargedBreathOn, Enabled = true, Action = "Free",
                    Tooltip = "Enlarged Dragon Breath: while on, your dragon breath is a close blast 5 instead of 3. Click to switch.",
                    OnClick = () => { me.EnlargedBreathOn = !me.EnlargedBreathOn; BuildActionBar(r); },
                });
            }
            if (me.Has(ClassFeature.HuntersQuarry) || me.Has(ClassFeature.MulticlassQuarry))
                Add("Hunter's Quarry", "Minor action, once per turn: the nearest enemy you can see becomes your quarry. Once per round your first hit on it deals +"
                        + ClassFeatures.QuarryDice(me) + " damage.",
                    ClassFeatures.NearestVisibleEnemies(Grid, me), !ClassFeatures.CanDesignateQuarry(me), CombatCommand.Quarry);
            if (me.Has(ClassFeature.WarlocksCurse))
                Add("Warlock's Curse", "Minor action, once per turn: curse the nearest uncursed enemy you can see. Your first hit on a cursed enemy each turn deals +"
                        + ClassFeatures.CurseDice(me.Level) + " damage. When a cursed enemy drops, you gain your pact boon.",
                    ClassFeatures.NearestVisibleEnemies(Grid, me, e => !ClassFeatures.IsCursed(e)), me.Feature.CurseDesignatedThisTurn, CombatCommand.Curse);
            var dreaming = Grid.Combatants.Where(t => EffectHooks.DreamSlide(me, t) != null).ToList();
            if (dreaming.Count > 0)
                Add("Dark dream slide", "Minor action, once per round: slide a creature under your curse of the dark dream 1 square.",
                    dreaming.Where(t => EffectHooks.DreamSlide(me, t).HookCount == 0).ToList(),
                    dreaming.All(t => EffectHooks.DreamSlide(me, t).HookCount > 0), CombatCommand.Dream);
            // Bloody fangs, crown of madness, black frost, summons of khirad: the curse's minor action follow-up.
            foreach (var curse in Grid.Combatants.SelectMany(t => t.Effects.Where(x => x.Hook == EffectHook.MinorActionPower && x.HookCreatureId == me.Id && x.HookPower != null)
                         .Select(x => (Target: t, Curse: x))).ToList())
            {
                var (cursed, effect) = curse;
                var use = effect.HookPower;
                string what = use.Effect.Any(x => x.Kind == StepKind.ForcedBasicAttack) ? "makes the target attack one of its adjacent allies"
                    : use.Attack != null ? "attacks the target and, on a hit, teleports it within 3 squares of you"
                    : "hurts the target";
                Add(effect.Name + " (" + cursed.Id + ")", "Minor action, once per round: " + what + ".",
                    effect.HookCount == 0 ? new List<Combatant> { cursed } : new List<Combatant>(), effect.HookCount > 0, CombatCommand.FollowUp);
            }
        }

        /// <summary>Sustaining a power such as invisibility: one button per power the hero is holding.</summary>
        private void AddSustainButtons(Request r, Combatant me, ActionBudget budget, List<HudButton> buttons)
        {
            foreach (var p in me.PowerDefinitions.Where(x => x.SustainAction != null).ToList())
            {
                var power = p;
                bool holding = Grid.Combatants.Any(t => t.Effects.Any(x => x.Duration == DurationKind.Sustain && x.SourceId == me.Id
                    && x.Name.StartsWith(power.Name + " (", StringComparison.Ordinal)));
                if (!holding) continue;
                var type = power.SustainAction.Value.ToString();
                buttons.Add(new HudButton
                {
                    Label = "Sustain " + power.Name, Detail = type, Action = type, Enabled = budget.CanTake(Encounter.ToActionType(power.SustainAction.Value)),
                    Tooltip = type + " action: keep " + power.Name + " going while the target is within " + Math.Max(1, power.Range.Distance) + " squares of you.",
                    OnClick = () => Answer(r, CombatCommand.SustainEffect(power.Id)),
                });
            }
        }

        /// <summary>Weapons in hand (Brief 08 G11): draw, put away, drop, pick up and load.</summary>
        private void AddWeaponButtons(Request r, Combatant me, ActionBudget budget, List<HudButton> buttons)
        {
            if (me.Improvised == null) return; // monsters don't juggle weapons
            bool minor = budget.CanTake(ActionType.Minor);
            string Lower(WeaponDefinition w) => w.Name.ToLowerInvariant();
            foreach (var w in me.Stowed.Distinct().ToList())
            {
                var why = Hands.WhyCannotDraw(me, w);
                var ww = w;
                buttons.Add(new HudButton
                {
                    Label = $"Draw {Lower(w)}", Detail = "Minor", Action = "Minor", Enabled = minor && why == null,
                    Tooltip = (why != null ? $"<color=#ffb070>{Capital(why)}.</color>\n" : "") + "Minor action: draw a carried weapon. Needs a free hand (both for a two-handed weapon).",
                    OnClick = () => Answer(r, CombatCommand.Draw(ww)),
                });
            }
            foreach (var hand in new[] { HandSlot.Main, HandSlot.Off })
            {
                var w = Hands.Held(me, hand);
                if (w == null) continue;
                var h = hand;
                buttons.Add(new HudButton
                {
                    Label = $"Put away {Lower(w)}", Detail = "Minor", Action = "Minor", Enabled = minor,
                    Tooltip = "Minor action: sheathe or sling the weapon. You can draw it again later.",
                    OnClick = () => Answer(r, CombatCommand.Sheathe(h)),
                });
                buttons.Add(new HudButton
                {
                    Label = $"Drop {Lower(w)}", Detail = "Free", Action = "Free",
                    Tooltip = "Free action: drop the weapon in your square. Picking it up again is a minor action.",
                    OnClick = () => Answer(r, CombatCommand.Drop(h)),
                });
            }
            foreach (var item in Grid.Items.ToList())
            {
                var why = Hands.WhyCannotPickUp(me, item, Grid);
                if (why != null && why.Contains("out of reach")) continue;
                var it = item;
                buttons.Add(new HudButton
                {
                    Label = $"Pick up {Lower(item.Weapon)}", Detail = "Minor", Action = "Minor", Enabled = minor && why == null,
                    Tooltip = (why != null ? $"<color=#ffb070>{Capital(why)}.</color>\n" : "") + "Minor action: pick up a weapon in your square or within reach.",
                    OnClick = () => Answer(r, CombatCommand.PickUp(it)),
                });
            }
            var unloaded = Hands.Unloaded(me);
            if (unloaded != null)
            {
                var why = Hands.WhyCannotLoad(me);
                buttons.Add(new HudButton
                {
                    Label = $"Load {Lower(unloaded)}", Detail = "Minor", Action = "Minor", Enabled = minor && why == null,
                    Tooltip = (why != null ? $"<color=#ffb070>{Capital(why)}.</color>\n" : "") + "Minor action: load the crossbow before each power that shoots it.",
                    OnClick = () => Answer(r, CombatCommand.Load()),
                });
            }
        }

        private static HudUsage UsageOf(PowerUsage u) =>
            u == PowerUsage.AtWill ? HudUsage.AtWill : u == PowerUsage.Encounter ? HudUsage.Encounter : u == PowerUsage.Daily ? HudUsage.Daily : HudUsage.None;

        /// <summary>The action a power takes, as the button's tag (02 §2 "Action Types").</summary>
        private static string ActionTag(PowerAction a) =>
            a == PowerAction.ImmediateInterrupt ? "Interrupt" : a == PowerAction.ImmediateReaction ? "Reaction"
            : a == PowerAction.NoAction ? null : a.ToString();

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        private string Describe(Combatant me, PowerDefinition p)
        {
            if (p.Attack == null) return string.Join(" ", p.Effect.Select(s => s.Kind == StepKind.Shift ? $"Shift up to {s.Distance}." : s.Kind.ToString()));
            int bonus = PowerResolver.AttackBonus(me, p);
            return $"+{bonus} vs {p.Attack.Defense}. Range: {p.Range.Kind}{(p.Range.Distance > 0 ? " " + p.Range.Distance : "")}.";
        }

        private void CommandInput(Request r)
        {
            if (_hud.MenuOpen) return;
            var me = r.Actor;
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                Answer(r, CombatCommand.EndTurn());
                return;
            }

            _board.ClearHighlights();
            GridPos? hover = null;
            bool overUi = mouse != null && _hud.IsPointerOverUi(mouse.position.ReadValue());
            if (!overUi && _rig.PointerOnFloor(out var w))
            {
                var cell = _board.FromWorld(w);
                if (_board.InBounds(cell)) hover = cell;
            }
            bool click = !overUi && mouse != null && mouse.leftButton.wasPressedThisFrame;

            if (_mode == Mode.Walk || _mode == Mode.Shift || _mode == Mode.Run || _mode == Mode.DoubleMove)
            {
                foreach (var o in _reach.Values) _board.Highlight(o.Destination, o.Risk > 0 ? RiskColor * 0.8f : MoveColor * 0.8f, 0.12f);
                if (hover != null && _reach.TryGetValue(hover.Value, out var opt))
                {
                    foreach (var p in opt.Path) _board.Highlight(p, PathColor, 0.3f, 0.02f);
                    string what = _mode == Mode.Shift ? "Shift" : _mode == Mode.Run ? "Run" : _mode == Mode.DoubleMove ? "Double move" : "Walk";
                    _hud.SetHint($"{what}: {opt.Cost} of {opt.Check.Allowance} squares" +
                                 (opt.Risk > 0 ? $" · provokes {opt.Risk} opportunity attack{(opt.Risk > 1 ? "s" : "")}" : ""));
                    if (click)
                    {
                        var mode = _mode == Mode.Shift ? MoveMode.Shift : _mode == Mode.Run ? MoveMode.Run : MoveMode.Walk;
                        Answer(r, CombatCommand.Move(opt.Path, mode, _mode == Mode.DoubleMove));
                    }
                }
                else if (r.LastRefusal == null) _hud.SetHint(_reach.Count == 0 ? "Nowhere to move. Pick a power or end the turn." : "");
                return;
            }

            if (_mode == Mode.Power && _power != null && PowerResolver.UsesArea(_power))
            {
                AreaInput(r, me, hover, click);
                return;
            }
            if (_mode == Mode.ZoneMove && _zone != null)
            {
                foreach (var p in _zoneSquares) _board.Highlight(p, MoveColor * 0.8f, 0.12f);
                if (hover != null && _zoneSquares.Contains(hover.Value))
                {
                    _board.Highlight(hover.Value, PathColor, 0.3f, 0.02f);
                    _hud.SetHint($"Move the {_zone.Name} here.");
                    if (click)
                        Answer(r, CombatCommand.MoveZone(_zone, _zone.Conjuration ? hover.Value
                            : new GridPos(hover.Value.X - (_zone.Area.Width - 1) / 2, hover.Value.Y - (_zone.Area.Height - 1) / 2)));
                }
                else _hud.SetHint(_zoneSquares.Count == 0 ? $"The {_zone.Name} has nowhere to go." : $"Click where the {_zone.Name} goes.");
                return;
            }
            if (_mode == Mode.FirstAid)
            {
                foreach (var t in _targets)
                    foreach (var sq in Grid.SpaceOf(t).Squares()) _board.Highlight(sq, MoveColor * 0.9f, 0.1f);
                var patient = hover == null ? null : _targets.FirstOrDefault(t => Grid.SpaceOf(t).Contains(hover.Value));
                _hud.SetHint(_targets.Count == 0 ? "No adjacent ally needs first aid." :
                    patient == null ? "Click an adjacent ally to give first aid." :
                    $"First aid for {patient.Id}: " + string.Join(", ", FirstAid.Tasks(patient).Select(FirstAid.Describe)));
                if (click && patient != null) Answer(r, CombatCommand.FirstAid(patient));
                return;
            }
            if (_mode == Mode.ZoneAttack && _zone != null)
            {
                foreach (var t in _targets)
                    foreach (var sq in Grid.SpaceOf(t).Squares()) _board.Highlight(sq, TargetColor * 0.85f, 0.1f);
                var victim = hover == null ? null : _targets.FirstOrDefault(t => Grid.SpaceOf(t).Contains(hover.Value));
                _hud.SetHint(victim == null ? $"Click a creature next to the {_zone.Name}." : $"The {_zone.Name} attacks {victim.Id}");
                if (click && victim != null) Answer(r, CombatCommand.ZoneAttack(_zone, victim));
                return;
            }
            if (_mode == Mode.Power && _power != null && _power.Target.Kind == TargetKind.ConjurationOrZone)
            {
                foreach (var z in _zoneTargets)
                    foreach (var sq in z.Area.Squares()) _board.Highlight(sq, TargetColor * 0.85f, 0.1f);
                var picked = hover == null ? null : _zoneTargets.FirstOrDefault(z => z.Area.Contains(hover.Value));
                _hud.SetHint(_zoneTargets.Count == 0 ? $"{_power.Name}: no conjuration or zone in range."
                    : picked == null ? $"{_power.Name}: click a highlighted conjuration or zone."
                    : $"{_power.Name} on {picked.Owner.Id}'s {picked.Name} · +{PowerResolver.AttackBonus(me, _power)} vs Will {picked.Owner.Defense(_power.Attack.Defense)}");
                if (click && picked != null) Answer(r, CombatCommand.PowerOnZone(_power.Id, picked));
                return;
            }
            if (_mode == Mode.Power && _power != null && _power.Target.Count > 1)
            {
                PickTargets(r, me, hover, click);
                return;
            }
            foreach (var t in _targets)
                foreach (var sq in Grid.SpaceOf(t).Squares()) _board.Highlight(sq, TargetColor * 0.85f, 0.1f);
            var under = hover == null ? null : _targets.FirstOrDefault(t => Grid.SpaceOf(t).Contains(hover.Value));
            if (under == null) return;
            if (_mode == Mode.Charge)
            {
                foreach (var p in _chargePaths[under]) _board.Highlight(p, PathColor, 0.3f, 0.02f);
                _hud.SetHint($"Charge {under.Id}: melee basic attack +{PowerResolver.AttackBonus(me, me.MeleeBasicAttack) + 1}");
                if (click) Answer(r, CombatCommand.Charge(_chargePaths[under], under));
            }
            else if (_mode == Mode.ChargeRush)
            {
                var rush = me.PowerDefinitions.First(p => p.IsBullRush);
                foreach (var p in _chargePaths[under]) _board.Highlight(p, PathColor, 0.3f, 0.02f);
                int bonus = 1 + (me.HasFeat("powerful-charge") ? 2 : 0);
                _hud.SetHint($"Charge {under.Id} with a bull rush: +{PowerResolver.AttackBonus(me, rush) + bonus} vs Fortitude {DefenseShown(under, rush.Attack.Defense)}");
                if (click) Answer(r, CombatCommand.ChargeWith(rush.Id, _chargePaths[under], under));
            }
            else if (_power != null)
            {
                string vs = _power.Attack == null ? "" :
                    $" · +{PowerResolver.AttackBonus(me, _power)} vs {_power.Attack.Defense}" +
                    $" {DefenseShown(under, _power.Attack.Defense)}";
                _hud.SetHint($"{_power.Name} on {under.Id}{vs}");
                if (click) Answer(r, CombatCommand.Power(_power.Id, under));
            }
        }

        /// <summary>
        /// Powers with more than one target, one click per target: "one or two creatures" (twin strike: click the first again
        /// to make both attacks against it) or exactly two (split the tree). Ref: ranger.md "Twin Strike", "Split the Tree".
        /// </summary>
        private void PickTargets(Request r, Combatant me, GridPos? hover, bool click)
        {
            bool exact = _power.Target.Exact;
            var next = _picked.Count == 0 ? _targets
                : Grid.Combatants.Where(o => !_picked.Contains(o) && PowerResolver.CheckUse(Grid, me, _power, _picked.Append(o).ToArray()) == null).ToList();
            foreach (var t in next)
                foreach (var sq in Grid.SpaceOf(t).Squares()) _board.Highlight(sq, TargetColor * 0.85f, 0.1f);
            foreach (var t in _picked)
                foreach (var sq in Grid.SpaceOf(t).Squares()) _board.Highlight(sq, PathColor, 0.3f, 0.02f);
            var under = hover == null ? null : Grid.Combatants.FirstOrDefault(t => (next.Contains(t) || _picked.Contains(t)) && Grid.SpaceOf(t).Contains(hover.Value));
            string Vs(Combatant t) => _power.Attack == null ? "" : $" +{PowerResolver.AttackBonus(me, _power)} vs {_power.Attack.Defense}" +
                $" {DefenseShown(t, _power.Attack.Defense)}";
            string chosen = string.Join(" and ", _picked.Select(p => p.Id));
            if (under == null)
            {
                _hud.SetHint(_picked.Count == 0 ? $"{_power.Name}: click {(exact ? "the first of " + _power.Target.Count + " targets" : "a target")}."
                    : next.Count == 0 && exact ? $"{_power.Name}: no other target fits with {chosen}. Click {chosen} to pick again."
                    : exact ? $"{_power.Name} on {chosen}: click the next target."
                    : $"{_power.Name} on {chosen}: click another target, or {chosen} again to make every attack against it.");
                return;
            }
            if (_picked.Contains(under))
            {
                bool alone = !exact && PowerResolver.CheckUse(Grid, me, _power, _picked.ToArray()) == null;
                _hud.SetHint(alone ? $"{_power.Name}: every attack against {chosen}{Vs(under)}" : $"Click to unpick {under.Id}.");
                if (!click) return;
                if (alone) Answer(r, CombatCommand.Power(_power.Id, _picked.ToArray()));
                else _picked.Remove(under);
                return;
            }
            var with = _picked.Append(under).ToList();
            _hud.SetHint($"{_power.Name} on {string.Join(" and ", with.Select(t => t.Id))}{Vs(under)}");
            if (!click) return;
            if (with.Count >= _power.Target.Count) Answer(r, CombatCommand.Power(_power.Id, with.ToArray()));
            else _picked.Add(under);
        }

        /// <summary>
        /// Aiming a blast or burst: the area follows the pointer (the burst centred on it, or the blast nearest to it), and
        /// every creature it would affect is shown. Ref: Brief 07 §7; 02 "Areas of Effect (RC pp. 108–110)".
        /// </summary>
        private void AreaInput(Request r, Combatant me, GridPos? hover, bool click)
        {
            if (_areas.Count == 0)
            {
                _hud.SetHint($"{_power.Name}: there's nowhere to aim it.");
                return;
            }
            GridRect? area = null;
            if (_areas.Count == 1) area = _areas[0];
            else if (hover != null)
            {
                var h = hover.Value;
                float Dist(GridRect a) =>
                    Mathf.Abs(a.X + (a.Width - 1) / 2f - h.X) + Mathf.Abs(a.Y + (a.Height - 1) / 2f - h.Y);
                var best = _areas.OrderBy(Dist).First();
                if (Dist(best) <= Mathf.Max(best.Width, best.Height)) area = best;
            }
            if (area == null)
            {
                _hud.SetHint($"{_power.Name}: point at where to aim it.");
                return;
            }
            foreach (var sq in area.Value.Squares())
                if (Grid.InBounds(sq)) _board.Highlight(sq, PathColor * 0.6f, 0.08f);
            bool each = _power.Target.Kind == TargetKind.EachCreature || _power.Target.Kind == TargetKind.EachEnemy
                        || _power.Target.Kind == TargetKind.EachAlly || _power.Target.Kind == TargetKind.SelfAndAllies || _power.Target.Kind == TargetKind.EachUndead
                        || _power.Target.Kind == TargetKind.None; // a zone or wall: only the area is chosen
            var inArea = PowerResolver.AreaTargets(Grid, me, _power, area.Value);
            foreach (var t in inArea)
                foreach (var sq in Grid.SpaceOf(t).Squares()) _board.Highlight(sq, TargetColor * 0.85f, 0.12f);
            if (each)
            {
                string vs = _power.Attack == null ? "" : $" · +{PowerResolver.AttackBonus(me, _power)} vs {_power.Attack.Defense}";
                _hud.SetHint(_power.Target.Kind == TargetKind.None ? $"{_power.Name}: click to place it."
                             : $"{_power.Name}: {inArea.Count} target{(inArea.Count == 1 ? "" : "s")}{vs}" +
                             (inArea.Any(t => t.IsAllyOf(me)) ? " · includes allies" : ""));
                if (click) Answer(r, CombatCommand.PowerInArea(_power.Id, area.Value));
                return;
            }
            var under = hover == null ? null : inArea.FirstOrDefault(t => Grid.SpaceOf(t).Contains(hover.Value));
            _hud.SetHint(under == null ? $"{_power.Name}: click a creature in the area." : $"{_power.Name} on {under.Id}");
            if (click && under != null) Answer(r, CombatCommand.PowerInArea(_power.Id, area.Value, under));
        }

        // ---- Choosing squares for shifts and forced movement ----

        /// <summary>
        /// Where a shift (or a power's move) of up to the request's distance can end. Before a power's attack, only squares
        /// from which the power can still be used on its target.
        /// </summary>
        private Dictionary<GridPos, List<GridPos>> ShiftDestinations(Request r)
        {
            if (r.Candidates != null) return r.Candidates.Distinct().ToDictionary(p => p, p => new List<GridPos> { p });
            if (r.Teleport)
            {
                var result = new Dictionary<GridPos, List<GridPos>>();
                var at = Grid.PositionOf(r.Actor);
                var me = Grid.SpaceOf(r.Actor);
                for (int dy = -r.Distance; dy <= r.Distance; dy++)
                for (int dx = -r.Distance; dx <= r.Distance; dx++)
                {
                    var p = at.Offset(dx, dy);
                    var space = BattleGrid.SpaceAt(r.Actor, p);
                    if ((dx == 0 && dy == 0) || !Grid.InBounds(space) || Targeting.Range(Grid, me, space) > r.Distance) continue;
                    if (Teleport.CanTeleport(Grid, r.Actor, r.Actor, p, out _)) result[p] = new List<GridPos> { p };
                }
                return result;
            }
            var mode = r.Mode == MoveMode.Walk ? MoveMode.Walk : MoveMode.Shift;
            var options = Pathfinder.Reachable(Grid, r.Actor, mode, r.Distance - Movement.Allowance(r.Actor, mode)).Values
                .Where(o => o.Path.Count <= r.Distance);
            if (r.Power != null && r.Before && r.Other != null)
            {
                var start = Grid.PositionOf(r.Actor);
                options = options.Where(o =>
                {
                    Grid.Place(r.Actor, o.Destination);
                    bool ok = PowerResolver.CheckUse(Grid, r.Actor, r.Power, new[] { r.Other }) == null;
                    Grid.Place(r.Actor, start);
                    return ok;
                }).ToList();
            }
            return options.ToDictionary(o => o.Destination, o => o.Path);
        }

        /// <summary>Every legal push, pull or slide path up to the distance, keeping the shortest to each square (Brief 04 forced movement rules).</summary>
        private Dictionary<GridPos, List<GridPos>> ForcedDestinations(Request r)
        {
            var target = r.Other;
            var source = Grid.SpaceOf(r.Actor);
            var result = new Dictionary<GridPos, List<GridPos>>();
            var frontier = new List<List<GridPos>> { new List<GridPos>() };
            var start = Grid.PositionOf(target);
            for (int step = 0; step < r.Distance; step++)
            {
                var next = new List<List<GridPos>>();
                foreach (var path in frontier)
                {
                    var at = path.Count == 0 ? start : path[path.Count - 1];
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        var trial = new List<GridPos>(path) { at.Offset(dx, dy) };
                        if (trial.Last() == start || result.ContainsKey(trial.Last())) continue;
                        if (!ForcedMovement.Validate(Grid, target, r.ForcedKind, source, r.Distance, trial).Legal) continue;
                        result[trial.Last()] = trial;
                        next.Add(trial);
                    }
                }
                frontier = next;
            }
            return result;
        }

        private void SquaresInput(Request r)
        {
            if (_hud.MenuOpen) return;
            _board.ClearHighlights();
            foreach (var p in _squareChoices.Keys) _board.Highlight(p, MoveColor * 0.85f, 0.12f);
            var mouse = Mouse.current;
            if (mouse == null || _hud.IsPointerOverUi(mouse.position.ReadValue()) || !_rig.PointerOnFloor(out var w)) return;
            var cell = _board.FromWorld(w);
            if (!_squareChoices.TryGetValue(cell, out var path)) return;
            foreach (var p in path) _board.Highlight(p, PathColor, 0.3f, 0.02f);
            if (mouse.leftButton.wasPressedThisFrame) Answer(r, (IReadOnlyList<GridPos>)path);
        }

        // The player's decisions need the bridge, which needs the session, which needs the decisions.
        private sealed class BridgeHolder
        {
            public SessionBridge Bridge;
        }

        private sealed class DeferredPlayer : ICombatDecisions
        {
            private readonly BridgeHolder _holder;
            private PlayerDecisions _inner;
            public DeferredPlayer(BridgeHolder holder) => _holder = holder;
            private PlayerDecisions P => _inner ??= new PlayerDecisions(_holder.Bridge);
            public CombatCommand ChooseCommand(CombatSession s, Combatant a) => P.ChooseCommand(s, a);
            public void CommandRefused(CombatSession s, Combatant a, CombatCommand c, string why) => P.CommandRefused(s, a, c, why);
            public bool UseTrigger(CombatSession s, TriggerOffer o) => P.UseTrigger(s, o);
            public bool TakeOpportunityAttack(CombatSession s, Combatant a, Combatant t) => P.TakeOpportunityAttack(s, a, t);
            public IReadOnlyList<GridPos> ShiftPath(Combatant m, int d) => P.ShiftPath(m, d);
            public IReadOnlyList<GridPos> ForcedMovePath(Combatant u, Combatant t, ForcedMoveKind k, int d) => P.ForcedMovePath(u, t, k, d);
            public Combatant ChooseCreature(Combatant u, IReadOnlyList<Combatant> c) => P.ChooseCreature(u, c);
            public bool TakeOptional(Combatant u, EffectStep s) => P.TakeOptional(u, s);
            public IReadOnlyList<GridPos> ManeuverPath(Combatant m, PowerDefinition p, IReadOnlyList<Combatant> t, int d, bool b) => P.ManeuverPath(m, p, t, d, b);
            public GridPos? TeleportDestination(Combatant m, int d, string w) => P.TeleportDestination(m, d, w);
            public bool UseFeature(Combatant u, string q) => P.UseFeature(u, q);
        public int ChooseOption(Combatant u, string q, IReadOnlyList<string> o) => P.ChooseOption(u, q, o);
        public GridPos? ChooseSquare(Combatant u, PowerDefinition p, IReadOnlyList<GridPos> s, string q) => P.ChooseSquare(u, p, s, q);
            public bool ReturnFromDelay(CombatSession s, Combatant d) => P.ReturnFromDelay(s, d);
        }
    }
}
