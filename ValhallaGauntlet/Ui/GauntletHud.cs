using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using ValhallaGauntlet.Armory;
using ValhallaGauntlet.Run;

namespace ValhallaGauntlet.Ui
{
    /// <summary>
    /// On every game: the run's HUD at the top of the screen (the wave and its biome, the
    /// countdown or the monsters left, the chains) and the score panel when a run ends. The host
    /// sends both. A HUD that hears nothing for a few seconds hides itself, so leaving the arena's
    /// range or a lost connection doesn't leave it hanging.
    /// </summary>
    internal class GauntletHud : MonoBehaviour
    {
        public const string HudRpc = "ValhallaGauntlet_Hud";
        public const string ScoreRpc = "ValhallaGauntlet_Score";

        private const float StaleSeconds = 4f;
        private const float ScoreSeconds = 30f;

        /// <summary>Gap above the HUD, below the top of the screen.</summary>
        private const float Top = 10f;

        private const float HudWidth = 520f;
        private const float ScoreWidth = 720f;

        private static readonly Color Chain = new Color(1f, 0.5f, 0.32f);
        private static readonly Color Faint = new Color(0.75f, 0.72f, 0.66f);

        private static GauntletHud instance;
        private static HudState state;
        private static float stateTime;
        private static RunScore lastScore;
        private static float scoreUntil;

        /// <summary>When the score screen last came up: the close key waits <see cref="CloseDelay"/> after it.</summary>
        private static float scoreShown;

        private const float CloseDelay = 1f;
        private static bool scoreDirty;

        private GameObject hudRoot;
        private RectTransform hudRect;
        private Text title;
        private Text line;

        /// <summary>The curses, in orange.</summary>
        private Text extra;

        /// <summary>Fighters standing, when some are down.</summary>
        private Text standing;
        private Text vote;

        /// <summary>Between waves: perk picks to spend, and the key for the panel.</summary>
        private Text perks;
        private GameObject scoreRoot;

        private void Awake()
        {
            instance = this;
        }

        /// <summary>A new world session: nothing to show yet, and the host's messages are listened for.</summary>
        public static void RegisterRpc()
        {
            state = null;
            lastScore = null;
            scoreUntil = 0f;
            ZRoutedRpc.instance.Register<ZPackage>(HudRpc, (sender, pkg) =>
            {
                if (!RunSnapshot.FromHost(sender)) return;
                HudState hud = HudState.Read(pkg);
                RunSnapshot.SkillsFor(hud.SkillLevel); // a new wave, a little more skill
                Show(hud);
            });
            ZRoutedRpc.instance.Register<ZPackage>(ScoreRpc, (sender, pkg) =>
            {
                if (RunSnapshot.FromHost(sender)) ShowScore(RunScore.Read(pkg));
            });
        }

        public static void Show(HudState hud)
        {
            state = hud;
            stateTime = Time.time;
            PerkEffects.Heard(hud);
            TrialRoom.Sync(Current);
        }

        /// <summary>The run as the host last described it, while it's on and the host is still being heard; otherwise null.</summary>
        public static HudState Current =>
            state != null && state.Active && Time.time - stateTime < StaleSeconds ? state : null;

        /// <summary>Whether a run has ended since this player came into the world, so there are results to show again.</summary>
        public static bool HasScore => lastScore != null;

        /// <summary>Whether the results screen is up.</summary>
        public static bool ScoreVisible => lastScore != null && Time.time < scoreUntil;

        public static void ShowScore(RunScore score)
        {
            lastScore = score;
            scoreUntil = Time.time + ScoreSeconds;
            scoreShown = Time.time;
            scoreDirty = true;
            foreach (string text in score.Lines()) ArenaCommand.Print(text);
        }

        /// <summary><c>arena score</c>: shows the last run's score again, or hides it.</summary>
        public static string ToggleScore()
        {
            if (lastScore == null) return "No run has ended since you came into this world.";
            if (Time.time < scoreUntil)
            {
                scoreUntil = 0f;
                return "Score hidden.";
            }

            ShowLastScore();
            return string.Join("\n", lastScore.Lines());
        }

        /// <summary>Brings the last run's results screen back for another <see cref="ScoreSeconds"/>, from the gauntlet panel.</summary>
        public static void ShowLastScore()
        {
            if (lastScore == null) return;
            scoreUntil = Time.time + ScoreSeconds;
            scoreShown = Time.time;
            scoreDirty = true;
        }

        private void Update()
        {
            UpdateHud();
            UpdateScore();
            UpdateLava();
            UpdateUltimate();
        }

        // ---- The ultimate

        private readonly Vector3[] staminaCorners = new Vector3[4];

        private GameObject ultimateRoot;
        private Image ultimateGlow;
        private Text ultimateText;

        /// <summary>
        /// This player's ultimate, at the bottom of the screen: glowing with its key while it's
        /// ready in a wave, greyed out once it's spent, quiet between waves.
        /// </summary>
        private void UpdateUltimate()
        {
            HudState hud = Current;
            Player player = Player.m_localPlayer;
            bool show = hud != null && player && !player.IsDead() && hud.PerkSteps.Length > 0 && GauntletUltimates.Valid(hud.Ultimate);
            if (!show)
            {
                if (ultimateRoot) ultimateRoot.SetActive(false);
                return;
            }

            if (!BuildUltimate()) return;
            ultimateRoot.SetActive(true);
            PositionUltimate();
            bool dual = GauntletUltimates.Valid(hud.SecondUltimate);
            bool waveOn = hud.Phase == RunPhase.Spawning || hud.Phase == RunPhase.Fighting;
            int rank = UltimateEffects.PowerAt(hud.Wave).Rank;
            string Line(int id, bool used, string key)
            {
                string status = !waveOn ? "next wave" : used ? "spent" : "READY";
                string color = waveOn && !used ? "#FFD479" : "#B7B3AB";
                string level = GauntletUltimates.Scales((Ultimate)id) ? $"  ·  Rank {rank}" : "";
                return $"<color={color}>[{key}]  {GauntletUltimates.NameOf(id)}{level}  ·  {status}</color>";
            }
            ((RectTransform)ultimateRoot.transform).sizeDelta = new Vector2(400f, dual ? 58f : 34f);
            ultimateText.rectTransform.sizeDelta = new Vector2(-12f, dual ? 50f : 26f);
            ultimateText.supportRichText = true;
            ultimateText.color = Color.white;
            ultimateText.text = Line(hud.Ultimate, hud.UltimateUsed, UltimateEffects.KeyName) +
                (dual ? "\n" + Line(hud.SecondUltimate, hud.SecondUsed, UltimateEffects.SecondKeyName) : "");
            ultimateGlow.color = waveOn && (!hud.UltimateUsed || (dual && !hud.SecondUsed))
                ? new Color(.45f, .08f, .04f, .55f) : new Color(0, 0, 0, .35f);
        }

        private void PositionUltimate()
        {
            RectTransform stamina = Hud.instance ? Hud.instance.m_staminaBar2Root : null;
            if (!stamina || !ultimateRoot) return;
            // A sibling, so stamina's idle fade does not hide or animate the ready indicator.
            stamina.GetWorldCorners(staminaCorners);
            var rect = (RectTransform)ultimateRoot.transform;
            var parent = (RectTransform)rect.parent;
            Vector3 bottom = parent.InverseTransformPoint((staminaCorners[0] + staminaCorners[3]) * 0.5f);
            rect.anchorMin = rect.anchorMax = parent.pivot;
            rect.anchoredPosition = new Vector2(bottom.x, bottom.y - 8f);
        }

        private bool BuildUltimate()
        {
            if (ultimateRoot) return true;
            if (!Hud.instance || !Hud.instance.m_rootObject) return false;
            Font font = GUIManager.Instance.AveriaSerifBold;
            if (!font) return false;

            ultimateRoot = new GameObject("ValhallaGauntletUltimate", typeof(RectTransform));
            var rect = (RectTransform)ultimateRoot.transform;
            rect.SetParent(Hud.instance.m_rootObject.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, 100f);
            rect.sizeDelta = new Vector2(380f, 34f);
            ultimateGlow = ultimateRoot.AddComponent<Image>();
            ultimateGlow.raycastTarget = false;
            ultimateText = AddText(rect, font, 20, Faint, new Vector2(0f, -4f), new Vector2(-12f, 26f), TextAnchor.MiddleCenter);
            ShrinkToFit(ultimateText);
            ultimateRoot.SetActive(false);
            return true;
        }

        // ---- Floor is Lava

        private GameObject lavaRoot;
        private Text lavaText;

        /// <summary>
        /// Show the warning and countdown above the ground cracks and molten floor.
        /// </summary>
        private void UpdateLava()
        {
            CurseEffects.LavaState lava = CurseEffects.LocalLava;
            if (lava == CurseEffects.LavaState.None || !Player.m_localPlayer)
            {
                if (lavaRoot) lavaRoot.SetActive(false);
                return;
            }

            if (!BuildLava()) return;
            lavaRoot.SetActive(true);
            bool hot = lava == CurseEffects.LavaState.Lava;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 5f);
            int seconds = Mathf.Max(1, Mathf.CeilToInt(CurseEffects.LavaCountdown));
            lavaText.text = hot
                ? $"THE FLOOR IS LAVA for {seconds}s! Get off the ground: jump, or up on a low wall!"
                : $"The floor turns to LAVA in {seconds}... get off the ground!";
            lavaText.color = hot ? new Color(1f, 0.55f, 0.1f) : new Color(1f, 0.75f, 0.4f, 0.6f + 0.4f * pulse);
        }

        private bool BuildLava()
        {
            if (lavaRoot) return true;
            if (!Hud.instance || !Hud.instance.m_rootObject) return false;
            Font font = GUIManager.Instance.AveriaSerifBold;
            if (!font) return false;

            lavaRoot = new GameObject("ValhallaGauntletLava", typeof(RectTransform));
            var rect = (RectTransform)lavaRoot.transform;
            rect.SetParent(Hud.instance.m_rootObject.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.SetAsFirstSibling(); // behind the rest of the HUD
            lavaText = AddText(rect, font, 34, GUIManager.Instance.ValheimOrange, Vector2.zero, new Vector2(900f, 50f), TextAnchor.MiddleCenter);
            var textRect = (RectTransform)lavaText.transform;
            textRect.anchorMin = textRect.anchorMax = new Vector2(0.5f, 0.7f);
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.anchoredPosition = Vector2.zero;
            textRect.sizeDelta = new Vector2(900f, 50f);
            lavaRoot.SetActive(false);
            return true;
        }

        // ---- The HUD

        private void UpdateHud()
        {
            bool show = state != null && state.Active && Time.time - stateTime < StaleSeconds && Player.m_localPlayer;
            if (!show)
            {
                if (hudRoot) hudRoot.SetActive(false);
                return;
            }

            if (!BuildHud()) return;
            hudRoot.SetActive(true);

            title.text = $"Wave {state.Wave}  ·  {state.Biome}" + (state.Boss ? "  ·  Boss" : "") +
                         (state.Difficulty != Difficulty.Normal ? $"  ·  {state.Difficulty}" : "");

            bool intermission = state.Phase == RunPhase.Intermission;
            if (intermission)
            {
                float left = Mathf.Max(0f, state.SecondsLeft - (Time.time - stateTime));
                string ready = state.ReadyNeeded > 0 ? $"   ·   Ready {state.Ready} of {state.ReadyNeeded}" : "";
                line.text = $"Gear up! The wave starts in {RunScore.Clock(Mathf.Ceil(left))}{ready}";
            }
            else if (state.Paused)
            {
                line.text = "Paused: waiting for the host to come back";
            }
            else
            {
                // The next group may come sooner, once the arena thins out.
                string next = "";
                if (state.NextGroupSeconds >= 0f)
                {
                    float due = Mathf.Max(0f, state.NextGroupSeconds - (Time.time - stateTime));
                    next = $"   ·   More in {RunScore.Clock(Mathf.Ceil(due))}";
                }

                line.text = $"Monsters left {state.MonstersLeft} of {state.MonstersTotal}{next}   ·   Kills {state.Kills}";
            }

            extra.text = CurseLine(intermission);
            standing.text = !intermission && state.InFight < state.Fighters ? $"{state.InFight} of {state.Fighters} fighters standing" : "";
            string reward = ChallengeReward(state);
            vote.text = intermission && state.VoteId != 0
                ? $"Curse challenge: {state.VoteCurse}   ·   {state.VoteYes} of {state.VoteEligible} for" +
                  (state.CanVote && state.MyVote ? ", you too" : "") +
                  $"\nWin {reward}: vote at the rune stone"
                : state.ChallengeReward > 0 ? $"Curse challenge on: beat the wave for {reward}" : "";
            perks.text = intermission && PerkPanel.CanPick(state, out _)
                ? $"{GauntletPerks.Picks(state.PerkPicks)} to spend: press [{PerkPanel.KeyName}]"
                : "";
            if (PerkPanel.CanChooseUltimate(state))
            {
                perks.text = $"Choose your ULTIMATE: press [{PerkPanel.KeyName}]" +
                             (state.PerkPicks > 0 ? $"   ·   then {GauntletPerks.Picks(state.PerkPicks)} to spend" : "");
            }

            if (PerkPanel.CanChoosePath(state))
            {
                perks.text = $"Choose your PATH (warrior, archer or mage): press [{PerkPanel.KeyName}]";
            }

            if (state.Phase == RunPhase.Trial)
            {
                title.text = SecretTrial.Name(state.SecretWave);
                line.text = state.SecretStatus;
                extra.text = SecretTrial.Goal(state.SecretWave);
                standing.text = vote.text = perks.text = "";
            }
            else if (state.SecretWave != 0)
                standing.text = state.SecretStatus + (state.OptedIn ? "  ·  Joined" : "");

            // The lines below the first two stack up, with no gap for an empty one.
            float y = -60f;
            foreach (Text text in new[] { extra, vote, perks, standing })
            {
                if (text.text.Length == 0) continue;
                ((RectTransform)text.transform).anchoredPosition = new Vector2(0f, y);
                y -= text == vote && intermission && state.VoteId != 0 ? 48f : 24f;
            }

            hudRect.sizeDelta = new Vector2(HudWidth, -y + 2f);
        }

        /// <summary>What the curse challenge pays each player: "10 coins + 1 perk pick each".</summary>
        public static string ChallengeReward(HudState hud)
        {
            var parts = new List<string>();
            if (hud.ChallengeReward > 0) parts.Add(RunCoins.Text(hud.ChallengeReward));
            if (hud.ChallengePicks > 0) parts.Add(GauntletPerks.Picks(hud.ChallengePicks));
            return string.Join(" + ", parts.ToArray()) + " each";
        }

        /// <summary>
        /// The chains and curses: the coming wave's in an intermission. During a wave, this wave's,
        /// with who you're chained to, who smells delicious, and when the next Musical Chairs swap,
        /// lava and polymorph come (or how long they've left).
        /// </summary>
        private static string CurseLine(bool intermission)
        {
            bool cursed = !string.IsNullOrEmpty(state.Curses);
            var parts = new List<string>();
            if (intermission)
            {
                if (state.HarpoonNext) parts.Add("Next wave HARPOONED");
                if (cursed) parts.Add(state.HarpoonNext ? $"CURSED: {state.Curses}" : $"Next wave CURSED: {state.Curses}");
                return string.Join("   ·   ", parts.ToArray());
            }

            if (state.Chained && GauntletChains.Any)
            {
                List<string> partners = GauntletChains.PartnerNames(Player.m_localPlayer.GetZDOID());
                parts.Add(partners.Count > 0 ? $"HARPOONED to {string.Join(" and ", partners.ToArray())}" : "HARPOONED");
            }

            if (cursed) parts.Add($"CURSED: {state.Curses}");
            if (CurseEffects.LocalIsBait) parts.Add("YOU smell delicious");
            else if (!string.IsNullOrEmpty(state.Bait)) parts.Add($"{state.Bait} smells delicious");

            if (state.SwapSeconds >= 0f)
            {
                float due = Mathf.Max(0f, state.SwapSeconds - (Time.time - stateTime));
                parts.Add($"swap in {RunScore.Clock(Mathf.Ceil(due))}");
            }

            if (CurseEffects.LavaCountdown >= 0f)
            {
                string lavaClock = RunScore.Clock(Mathf.Max(1f, Mathf.Ceil(CurseEffects.LavaCountdown)));
                parts.Add(CurseEffects.LavaFlowing ? $"FLOOR IS LAVA for {lavaClock}" : $"lava in {lavaClock}");
            }

            bool animals = CurseEffects.PolymorphNow(out float polymorph, out _);
            if (polymorph >= 0f)
            {
                string morphClock = RunScore.Clock(Mathf.Max(1f, Mathf.Ceil(polymorph)));
                parts.Add(animals ? $"ANIMALS for {morphClock}" : $"polymorph in {morphClock}");
            }

            return string.Join("   ·   ", parts.ToArray());
        }

        private bool BuildHud()
        {
            if (hudRoot) return true;
            if (!Hud.instance || !Hud.instance.m_rootObject) return false;
            Font font = GUIManager.Instance.AveriaSerifBold;
            if (!font) return false;

            // Under the game's own HUD, so it hides with it.
            hudRoot = new GameObject("ValhallaGauntletHud", typeof(RectTransform));
            hudRect = (RectTransform)hudRoot.transform;
            hudRect.SetParent(Hud.instance.m_rootObject.transform, false);
            hudRect.anchorMin = hudRect.anchorMax = new Vector2(0.5f, 1f);
            hudRect.pivot = new Vector2(0.5f, 1f);
            hudRect.anchoredPosition = new Vector2(0f, -Top);
            hudRect.sizeDelta = new Vector2(HudWidth, 86f);
            Image background = hudRoot.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.5f);
            background.raycastTarget = false;

            title = AddText(hudRect, font, 24, GUIManager.Instance.ValheimOrange, new Vector2(0f, -6f), new Vector2(-16f, 30f), TextAnchor.MiddleCenter);
            line = AddText(hudRect, font, 18, GUIManager.Instance.ValheimBeige, new Vector2(0f, -36f), new Vector2(-16f, 24f), TextAnchor.MiddleCenter);
            extra = AddText(hudRect, font, 18, Chain, new Vector2(0f, -60f), new Vector2(-16f, 24f), TextAnchor.MiddleCenter);
            standing = AddText(hudRect, font, 18, Faint, new Vector2(0f, -84f), new Vector2(-16f, 24f), TextAnchor.MiddleCenter);
            vote = AddText(hudRect, font, 16, Chain, new Vector2(0f, -108f), new Vector2(-16f, 48f), TextAnchor.UpperCenter);
            perks = AddText(hudRect, font, 17, GUIManager.Instance.ValheimYellow, new Vector2(0f, -156f), new Vector2(-16f, 24f), TextAnchor.MiddleCenter);
            ShrinkToFit(vote);
            ShrinkToFit(perks);
            ShrinkToFit(title);
            ShrinkToFit(line);
            ShrinkToFit(extra);
            ShrinkToFit(standing);
            hudRoot.SetActive(false);
            return true;
        }

        // ---- The score panel

        private void UpdateScore()
        {
            bool show = lastScore != null && Time.time < scoreUntil && Player.m_localPlayer;
            if (!show)
            {
                if (scoreRoot) Destroy(scoreRoot);
                scoreRoot = null;
                return;
            }

            if (!scoreRoot || scoreDirty)
            {
                scoreDirty = false;
                if (scoreRoot) Destroy(scoreRoot);
                scoreRoot = BuildScore(lastScore);
                if (!scoreRoot) return;
            }

            // It sits above the game's own windows, so it steps aside for them.
            bool covered = Menu.IsVisible() || InventoryGui.IsVisible() || Minimap.IsOpen() || GauntletPanel.IsOpen;
            if (scoreRoot.activeSelf == covered) scoreRoot.SetActive(!covered);
            if (!covered && Time.time - scoreShown >= CloseDelay && ClosePressed())
            {
                scoreUntil = 0f;
                Destroy(scoreRoot);
                scoreRoot = null;
            }
        }

        /// <summary>The score screen's close key (<c>16 - Score screen / CloseKey</c>), unless the player is typing.</summary>
        private static bool ClosePressed()
        {
            KeyboardShortcut key = GauntletConfig.ScoreKey.Value;
            if (key.MainKey == KeyCode.None || Console.IsVisible() || (Chat.instance && Chat.instance.HasFocus()) || TextInput.IsVisible()) return false;
            if (!ZInput.GetKeyDown(key.MainKey, false)) return false;
            return key.Modifiers.All(m => ZInput.GetKey(m, false));
        }

        private static GameObject BuildScore(RunScore score)
        {
            Transform parent = GUIManager.CustomGUIFront ? GUIManager.CustomGUIFront.transform : null;
            if (!parent && Hud.instance) parent = Hud.instance.m_rootObject.transform;
            Font font = GUIManager.Instance.AveriaSerifBold;
            Font titleFont = GUIManager.Instance.NorseBold ? GUIManager.Instance.NorseBold : font;
            if (!parent || !font) return null;

            bool record = score.BestWave > 0;
            bool note = !string.IsNullOrEmpty(score.Note);
            GameObject panel = GUIManager.Instance.CreateWoodpanel(parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -40f), ScoreWidth, 600f, false);
            panel.name = "ValhallaGauntletScore";
            var rect = (RectTransform)panel.transform;
            foreach (Graphic g in panel.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;

            // Made to be screenshotted and shared: the mod's name, the run's numbers, the awards, the table.
            float y = -16f;
            bool normal = score.Difficulty == Difficulty.Normal;
            string mode = normal ? "" : $" on {score.Difficulty}";
            Row(rect, titleFont, 44, GUIManager.Instance.ValheimOrange, ref y, 52f, "Valhalla Gauntlet", fit: false);
            Row(rect, font, 20, GUIManager.Instance.ValheimBeige, ref y, 30f, GauntletPlayers.Localize(score.Headline));
            y -= 6f;

            string reached = score.HasHighlights
                ? (score.LastBeaten > 0 ? $"Wave {score.LastBeaten}" : "None")
                : score.WavesBeaten.ToString();
            Tiles(rect, font, ref y,
                (score.HasHighlights ? "Highest wave beaten" : "Waves beaten", reached),
                ("Difficulty", score.Difficulty.ToString()),
                ("Party", score.Party()),
                ("Time", RunScore.Clock(score.Seconds)));
            if (score.HasHighlights)
            {
                Tiles(rect, font, ref y,
                    ("Kills", score.Kills.ToString()),
                    ("Bosses defeated", score.Bosses.ToString()),
                    ("Curses survived", score.CursesSurvived.ToString()),
                    ("Secret rooms won", score.SecretsWon.ToString()));
            }

            y -= 4f;
            if (record && score.NewBest)
            {
                Row(rect, font, 20, GUIManager.Instance.ValheimYellow, ref y, 30f, $"A new best for this arena{mode}: wave {score.BestWave}!");
            }
            else if (record)
            {
                Row(rect, font, 20, GUIManager.Instance.ValheimYellow, ref y, 30f, $"This arena's best{mode}: wave {score.BestWave}");
                Row(rect, font, 16, Faint, ref y, 24f, $"by {score.BestBy}");
            }

            if (note) Row(rect, font, 16, Faint, ref y, 24f, score.Note);

            List<RunAward> awards = score.Awards();
            if (awards.Count > 0)
            {
                y -= 6f;
                foreach (RunAward award in awards)
                {
                    Row(rect, font, 18, GUIManager.Instance.ValheimBeige, ref y, 26f,
                        $"<color=#FFD479>{award.Title}</color>   {award.Names}   <color=#BFB8A8>{award.Detail}</color>");
                }
            }

            y -= 12f;
            Columns(rect, font, 18, GUIManager.Instance.ValheimOrange, ref y, "Fighter", "Kills", "Damage", "Deaths");
            foreach (FighterScore f in score.Fighters)
            {
                Columns(rect, font, 18, GUIManager.Instance.ValheimBeige, ref y, f.Name, f.Kills.ToString(), f.Damage.ToString("0"),
                    f.Deaths.ToString());
            }

            y -= 10f;
            string panelKey = GauntletConfig.PanelKey.Value.MainKey == KeyCode.None ? "" : $" Press [{GauntletConfig.PanelKey.Value}] for the feedback links.";
            Row(rect, font, 16, GUIManager.Instance.ValheimYellow, ref y, 24f,
                $"Enjoying Valhalla Gauntlet? Tell us your highest wave, favorite curse or what you'd change.{panelKey}");
            string close = GauntletConfig.ScoreKey.Value.MainKey == KeyCode.None ? "" : $"Press [{GauntletConfig.ScoreKey.Value}] to close this. ";
            string again = GauntletConfig.PanelKey.Value.MainKey == KeyCode.None ? "'arena score' shows it again." : $"[{GauntletConfig.PanelKey.Value}] shows it again.";
            Row(rect, font, 15, Faint, ref y, 22f, $"{close}{again}");
            Row(rect, font, 13, Faint, ref y, 20f, $"Valhalla Gauntlet {ValhallaGauntletPlugin.PluginVersion} for Valheim · thunderstore.io · scoot_the_hero");
            float height = -y + 14f;
            rect.sizeDelta = new Vector2(ScoreWidth, height);

            // Ten fighters and every award make a tall screen: shrink it to fit a small window.
            if (parent is RectTransform canvas && canvas.rect.height > 0f)
            {
                float fit = Mathf.Min(1f, (canvas.rect.height - 40f) / height, (canvas.rect.width - 24f) / ScoreWidth);
                rect.localScale = Vector3.one * Mathf.Max(0.5f, fit);
                rect.anchoredPosition = new Vector2(0f, fit < 1f ? 0f : -40f);
            }

            return panel;
        }

        /// <summary>A row of up to four numbers, each under its own small label.</summary>
        private static void Tiles(RectTransform parent, Font font, ref float y, params (string Label, string Value)[] tiles)
        {
            float width = (ScoreWidth - 60f) / tiles.Length;
            float left = -(ScoreWidth - 60f) / 2f;
            for (int i = 0; i < tiles.Length; i++)
            {
                Cell(parent, font, 14, Faint, y, left + i * width, width, 20f, tiles[i].Label, TextAnchor.MiddleCenter);
                Cell(parent, font, 22, GUIManager.Instance.ValheimBeige, y - 20f, left + i * width, width, 30f, tiles[i].Value, TextAnchor.MiddleCenter);
            }

            y -= 56f;
        }

        /// <summary>A centred line across the panel. With <paramref name="fit"/>, a line too long for it shrinks to fit.</summary>
        private static void Row(RectTransform parent, Font font, int size, Color color, ref float y, float height, string text,
            bool fit = true)
        {
            Text line = AddText(parent, font, size, color, new Vector2(0f, y), new Vector2(-40f, height), TextAnchor.MiddleCenter);
            line.text = text;
            if (fit) ShrinkToFit(line);
            y -= height;
        }

        private static void ShrinkToFit(Text text)
        {
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = text.fontSize;
        }

        /// <summary>A line of the fighters' table: name on the left, the numbers in columns.</summary>
        private static void Columns(RectTransform parent, Font font, int size, Color color, ref float y, string name,
            string kills, string damage, string deaths)
        {
            const float height = 28f;
            Cell(parent, font, size, color, y, -300f, 300f, height, name, TextAnchor.MiddleLeft);
            Cell(parent, font, size, color, y, 20f, 100f, height, kills, TextAnchor.MiddleCenter);
            Cell(parent, font, size, color, y, 120f, 100f, height, damage, TextAnchor.MiddleCenter);
            Cell(parent, font, size, color, y, 220f, 90f, height, deaths, TextAnchor.MiddleCenter);
            y -= height;
        }

        private static void Cell(RectTransform parent, Font font, int size, Color color, float y, float left, float width,
            float height, string text, TextAnchor anchor)
        {
            Text cell = AddText(parent, font, size, color, new Vector2(left + width / 2f, y), new Vector2(width, height), anchor, stretch: false);
            cell.text = text;
            ShrinkToFit(cell);
        }

        /// <summary>
        /// A line of text hung from the top of <paramref name="parent"/>, at <paramref name="position"/>
        /// from its top centre. With <paramref name="stretch"/> it spans the parent's width, less size.x.
        /// </summary>
        private static Text AddText(RectTransform parent, Font font, int size, Color color, Vector2 position, Vector2 sizeDelta,
            TextAnchor anchor, bool stretch = true)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(stretch ? 0f : 0.5f, 1f);
            rect.anchorMax = new Vector2(stretch ? 1f : 0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = sizeDelta;

            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(1f, -1f);
            return text;
        }
    }
}
