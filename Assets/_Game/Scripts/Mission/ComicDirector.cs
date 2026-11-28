using System.Collections;
using SniperGame.Combat;
using SniperGame.Core;
using SniperGame.NPC;
using SniperGame.UI;
using SniperGame.Vehicles;
using SniperGame.Weapons;
using UnityEngine;

namespace SniperGame.Mission
{
    public enum ComicKind
    {
        Pigeon,    // a pigeon flies through a shot at the target and loses a tail feather
        LuckyDuck, // the target bends down for a coin at the last instant, and the shot goes over him
        HatChase,  // a near miss takes his hat off instead of startling the street; he runs after it
        StreetGag  // a little scene to spot through the scope (a dog with sausages, an umbrella inside out)
    }

    /// <summary>
    /// Now and then something silly happens during a contract. The rules:
    ///  - about one contract in five, never two in a row, never in training and never against the Focus clock;
    ///  - it costs nothing: a spoiled shot raises no alarm, isn't counted, and the round comes back;
    ///  - no animal is hurt;
    ///  - the journal page gets a line about it, and "Comic moments" in Settings switches it all off.
    /// The save counts down the contracts to the next one. Sits next to the MissionManager, which adds it.
    /// </summary>
    public class ComicDirector : MonoBehaviour
    {
        /// <summary>Contracts from the first one played to the first comic moment, and from one moment to the next (both ends included).</summary>
        static readonly Vector2Int FirstAfter = new Vector2Int(2, 4);
        static readonly Vector2Int NextAfter = new Vector2Int(3, 7);

        /// <summary>The next contract has this moment whatever the countdown says (tests and previews).</summary>
        public static ComicKind? ForceNext;

        /// <summary>No moments by chance, only forced ones: tests switch this on so nothing surprises them.</summary>
        public static bool OnlyWhenForced;

        MissionManager mission;
        BulletCam bulletCam;
        RifleController rifle;
        JournalRecorder recorder;
        string journalLine;

        /// <summary>True when this contract has a comic moment waiting for its cue.</summary>
        public bool Armed { get; private set; }
        public ComicKind Kind { get; private set; }
        /// <summary>True from the moment it starts (it plays once per contract).</summary>
        public bool Played { get; private set; }
        /// <summary>True while the little film runs.</summary>
        public bool IsPlaying { get; private set; }

        void Awake() => mission = GetComponent<MissionManager>();

        void OnEnable()
        {
            mission.ContractStarted += OnContractStarted;
            mission.Finishing += AddJournalLine;
        }

        void OnDisable()
        {
            mission.ContractStarted -= OnContractStarted;
            mission.Finishing -= AddJournalLine;
            if (bulletCam != null && Armed) { bulletCam.Interrupt = null; bulletCam.Missing = null; }
        }

        void OnContractStarted()
        {
            var forced = ForceNext;
            ForceNext = null; // "the next contract" is this one, whether or not it may have a moment
            if (!Allowed()) return;

            if (forced.HasValue)
            {
                Arm(forced.Value);
                return;
            }
            if (OnlyWhenForced) return;

            var save = SaveStore.Data;
            if (SettingsStore.Active != null && SettingsStore.Active.testMode)
            {
                ArmForTesting(save);
                return;
            }

            if (save.contractsUntilComic < 0) save.contractsUntilComic = Random.Range(FirstAfter.x, FirstAfter.y + 1);
            if (save.contractsUntilComic > 0) save.contractsUntilComic--;
            SaveStore.Save();
            if (save.contractsUntilComic == 0) Arm(Pick()); // stays at 0 until one has really played
        }

        /// <summary>
        /// Test mode: every contract has a moment, each kind in turn (the hat chase is skipped where no target wears
        /// a hat), a street gag starts within seconds, and a note says which it is and what to do to see it.
        /// </summary>
        void ArmForTesting(SaveData save)
        {
            bool hat = false;
            foreach (var npc in NpcBrain.All)
                if (npc.IsTarget && npc.TryGetComponent(out CharacterModel body) && body.Hat != null) hat = true;
            var kind = (ComicKind)(Mathf.Abs(save.testComicNext) % 4);
            if (kind == ComicKind.HatChase && !hat) kind = ComicKind.StreetGag;
            save.testComicNext = (int)kind + 1;
            SaveStore.Save();

            GagWait = 5f;
            Arm(kind);
            var (title, detail) = kind switch
            {
                ComicKind.LuckyDuck => ("Test mode · the lucky duck", "Shoot the target in the chest or head: he bends down for a coin."),
                ComicKind.HatChase => ("Test mode · the hat chase", "Miss him narrowly, just over his hat: it flies off and he fetches it."),
                ComicKind.StreetGag => ("Test mode · a street gag", "Watch the street around the target through the scope for a few seconds."),
                _ => ("Test mode · the pigeon", "Shoot the target: a pigeon takes the first shot that would hit him.")
            };
            var note = FindFirstObjectByType<CuriosityNote>();
            if (note != null) note.Show(title, detail);
        }

        /// <summary>One of the moments this contract can have (the hat chase needs a target in a hat).</summary>
        static ComicKind Pick()
        {
            var kinds = new System.Collections.Generic.List<ComicKind> { ComicKind.Pigeon, ComicKind.LuckyDuck, ComicKind.StreetGag };
            foreach (var npc in NpcBrain.All)
                if (npc.IsTarget && npc.TryGetComponent(out CharacterModel body) && body.Hat != null) { kinds.Add(ComicKind.HatChase); break; }
            return kinds[Random.Range(0, kinds.Count)];
        }

        bool Allowed()
        {
            var settings = SettingsStore.Active;
            if (settings != null && !settings.comicMoments) return false;
            if (GetComponent<PhaseDirector>() != null) return false; // training
            if (mission.UsesFocusTimer) return false;                // a spoiled shot would cost time there
            bulletCam = FindFirstObjectByType<BulletCam>();
            rifle = FindFirstObjectByType<RifleController>();
            recorder = FindFirstObjectByType<JournalRecorder>();
            return bulletCam != null && rifle != null;
        }

        void Arm(ComicKind kind)
        {
            Kind = kind;
            Armed = true;
            bulletCam.Interrupt = OnShotAboutToHit;
            bulletCam.Missing = OnShotAboutToMiss;
            if (kind != ComicKind.StreetGag) return;

            NpcBrain target = null;
            foreach (var npc in NpcBrain.All)
                if (npc.IsTarget) { target = npc; break; }
            if (target == null) return;
            var gags = gameObject.AddComponent<StreetGags>();
            gags.Spotted += OnGagSpotted;
            gags.Begin(target, GagWait);
        }

        /// <summary>Seconds a street gag waits before it looks for its moment (-1 = its own choice; previews shorten it).</summary>
        public static float GagWait = -1f;

        /// <summary>A street gag was in the player's picture: that counts as this contract's moment.</summary>
        void OnGagSpotted(string title, string detail, string line)
        {
            Played = true;
            Finished(title, detail, line);
        }

        /// <summary>
        /// The bullet-cam says this shot will hit nobody. For the hat chase that is the cue, if it passes close
        /// enough to a target's hat: the miss is forgiven, and takes the hat.
        /// </summary>
        void OnShotAboutToMiss(ShotLaunch shot, bool lands, Vector3 impact)
        {
            if (Kind != ComicKind.HatChase || !Armed || Played || !mission.ContractRunning || mission.Phase != MissionPhase.Playing) return;
            Vector3 bullet = shot.Projectile.transform.position;
            Vector3 end = lands ? impact : bullet + shot.Velocity.normalized * 1500f;
            foreach (var person in NpcBrain.All)
            {
                if (!person.IsTarget || person.GetComponentInParent<Vehicle>() != null) continue;
                if (!HatChase.TryPlan(bullet, end, person, out var plan)) continue;
                Played = true;
                StartCoroutine(PlaySpoiledShot(HatChase.Play(bulletCam, shot, plan), "His hat. Only his hat.",
                    "He has gone after it. Your round is back, and nobody noticed.",
                    $"{NameOf(person)}'s hat left his head and he chased it down the street. Close, in a way."));
                return;
            }
        }

        static string NameOf(NpcBrain person) =>
            person.Target != null && person.Target.Profile != null ? person.Target.Profile.targetName : "The target";

        /// <summary>
        /// The bullet-cam asks before every shot that will hit someone: true = this contract's comic moment takes
        /// the shot. Only a shot at a target on foot, and only where there is room for the moment to play out
        /// (otherwise it waits for a later shot).
        /// </summary>
        bool OnShotAboutToHit(ShotLaunch shot, Hitbox hitbox, Vector3 impact)
        {
            if (!Armed || Played || !mission.ContractRunning || mission.Phase != MissionPhase.Playing) return false;
            var person = hitbox.GetComponentInParent<NpcBrain>();
            if (person == null || !person.IsTarget) return false;
            if (hitbox.GetComponentInParent<Vehicle>() != null) return false; // through a car window: no room for any of it

            Vector3 bullet = shot.Projectile.transform.position;
            string name = NameOf(person);
            IEnumerator film;
            string title, detail, line;
            switch (Kind)
            {
                case ComicKind.HatChase:
                case ComicKind.StreetGag:
                    return false; // these never take a shot that is on its way to him
                case ComicKind.LuckyDuck:
                    if (!LuckyDuck.TryPlan(bullet, impact, person, out var duck)) return false;
                    film = LuckyDuck.Play(bulletCam, shot, duck);
                    title = "A coin on the pavement. Lucky him.";
                    detail = "He bent down for it just as you fired. Your round is back, and nobody noticed.";
                    line = $"{name} bent down for a coin just as you fired. Some people have all the luck.";
                    break;
                default:
                    if (!PigeonFlyBy.TryPlan(bullet, impact, out var pigeon)) return false;
                    film = PigeonFlyBy.Play(bulletCam, shot, pigeon);
                    title = "A pigeon. Of all the things.";
                    detail = "One tail feather lost. Your round is back, and nobody noticed.";
                    line = "A pigeon flew through one of your shots. It lost a tail feather; you lost nothing.";
                    break;
            }

            Played = true;
            StartCoroutine(PlaySpoiledShot(film, title, detail, line));
            return true;
        }

        /// <summary>A moment that spoils a shot: the shot is undone, the film plays, then the note and the journal line.</summary>
        IEnumerator PlaySpoiledShot(IEnumerator film, string title, string detail, string line)
        {
            IsPlaying = true;
            // As far as the town, the journal and the magazine go, this shot never happened
            AlertManager.ForgiveShotsSoFar();
            if (recorder != null) recorder.ForgetLastShot();
            rifle.GiveBackRound();

            yield return film;

            Finished(title, detail, line);
            IsPlaying = false;
        }

        /// <summary>This contract has had its moment: the countdown starts again, the note shows, the journal gets its line.</summary>
        void Finished(string title, string detail, string line)
        {
            bulletCam.Interrupt = null;
            bulletCam.Missing = null;
            SaveStore.Data.contractsUntilComic = Random.Range(NextAfter.x, NextAfter.y + 1);
            SaveStore.Save();
            journalLine = line;
            var note = FindFirstObjectByType<CuriosityNote>();
            if (note != null) note.Show(title, detail);
        }

        void AddJournalLine(JournalPage page)
        {
            if (journalLine != null) page.notes.Add(journalLine);
        }

        /// <summary>Clears static state when Play Mode starts, even if domain reload is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ForceNext = null;
            OnlyWhenForced = false;
            GagWait = -1f;
        }
    }
}
