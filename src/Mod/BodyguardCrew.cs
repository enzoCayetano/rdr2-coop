// The bodyguard crew (src/Net/GuardRecord.cs and GuardRules.cs hold the record and its rules): the men a player
// hired, saved to scripts\RDR2Coop.bodyguards.json so the same man comes back every session. This file owns the
// file, the slots, the waiting while a partner is in the game, and the menu; Bodyguard.cs drives one spawned man.
// Guests get no crew: enRage runs only in the host's game, so a guest's man could have no life there.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RDR2.Native;
using RDR2Coop.Net;
using Keys = System.Windows.Forms.Keys;

namespace RDR2Coop.Mod
{
    sealed class BodyguardCrew
    {
        public Keys Key;   // [Keys] Bodyguard: opens the crew (empty = the co-op menu's row only)

        static readonly string FilePath = Path.Combine("scripts", "RDR2Coop.bodyguards.json");
        static readonly Random _rng = new Random();

        readonly List<Bodyguard> _men = new List<Bodyguard>();      // everyone alive or waiting
        readonly List<GuardRecord> _fallen = new List<GuardRecord>();
        int _slots = 1;
        bool _loaded;
        long _aloneSince = -1, _lastSave;
        bool _wasAlone = true;

        public int Living => _men.Count;
        public int Spawned => _men.Count(m => m.Spawned);

        public void Load()
        {
            if (_loaded) return;
            _loaded = true;
            string json = null;
            try { if (File.Exists(FilePath)) json = File.ReadAllText(FilePath); }
            catch (Exception e) { CoopScript.Log("bodyguard: couldn't read the save: " + e.Message); }

            var result = CrewFile.Read(json, out var save);
            if (result == CrewReadResult.Corrupt || result == CrewReadResult.TooNew)
            {
                try { File.Copy(FilePath, FilePath + ".bad", true); File.Delete(FilePath); }
                catch (Exception e) { CoopScript.Log("bodyguard: couldn't set the bad save aside: " + e.Message); }
                CoopScript.Log($"bodyguard: save was {result.ToString().ToLowerInvariant()}, starting a fresh crew");
                CoopScript.Say("Co-op: your bodyguard save couldn't be read; the old one is kept beside it as .bad");
            }

            _slots = save.SlotsUnlocked;
            long now = NowGameMinutes();
            foreach (var r in save.Men)
            {
                r.State = GuardRules.OnLoad(r.State);
                if (r.LaidUpUntil > 0) r.LaidUpUntil = GuardRules.ClampLaidUp(r.LaidUpUntil, now);
                _men.Add(new Bodyguard(r));
            }
            _fallen.AddRange(save.Fallen);
        }

        public static long NowGameMinutes()
        {
            if (CLOCK.GET_CLOCK_YEAR() <= 0) return 0;
            return GuardRules.GameMinutes(CLOCK.GET_CLOCK_YEAR(), CLOCK.GET_CLOCK_MONTH(), CLOCK.GET_CLOCK_DAY_OF_MONTH(),
                CLOCK.GET_CLOCK_HOURS(), CLOCK.GET_CLOCK_MINUTES());
        }

        public string MenuLabel(bool alone, bool playerDown, bool guest)
        {
            if (!Sync.Bodyguard || guest) return null;
            if (!alone) return "Bodyguards: waiting until you ride alone";
            if (playerDown) return null;
            if (_men.Count == 0) return "Hire a bodyguard";
            return $"Bodyguards ({_men.Count}/{_slots})";
        }

        public void MenuAct(bool alone, bool playerDown, bool guest, long now)
        {
            if (!Sync.Bodyguard || guest || MenuLabel(alone, playerDown, guest) == null) return;
            if (!alone) { CoopScript.Say("Your men are waiting until you ride alone."); return; }
            if (_men.Count == 0) { Hire(now); return; }
            Open();
        }

        public bool OnKey(Keys key, bool alone, bool playerDown, bool guest, long now)
        {
            if (Key == Keys.None || key != Key || !Sync.Bodyguard || guest) return false;
            MenuAct(alone, playerDown, guest, now);
            return true;
        }

        public void Tick(bool alone, bool gateOpen, bool playerDown, long now)
        {
            Load();
            if (!Sync.Bodyguard) { if (Spawned > 0) { DespawnAll(); Save(now); } return; }

            long minute = NowGameMinutes();
            if (minute > 0) foreach (var m in _men) m.Recover(minute);

            if (!alone) { _wasAlone = false; _aloneSince = -1; }
            else
            {
                // First tick of the session: no waiting, the saved men ride with you straight away.
                if (_aloneSince < 0) _aloneSince = now - (_wasAlone ? GuardRules.BackAfterAloneMs : 0);
                _wasAlone = true;
            }
            bool ready = alone && gateOpen && now - _aloneSince >= GuardRules.BackAfterAloneMs;
            bool bleedPaused = GuardRules.BleedPaused(!gateOpen, Cutscenes.Playing, TableGames.Busy, playerDown, alone);

            foreach (var m in _men.ToList())
            {
                if (m.WantsRelease) { CoopScript.Say($"{m.Name} rides off for good."); _men.Remove(m); m.Despawn(); Save(now); continue; }
                if (m.Record.State == GuardState.Downed)
                {
                    if (!m.Spawned) { m.LostWhenDowned(); Save(now); continue; }   // a cull or a load never kills him
                    if (m.Tick(gateOpen, bleedPaused, now) == GuardTick.Died) Fall(m, now);
                    continue;
                }
                if (m.Record.State == GuardState.LaidUp || m.Record.State == GuardState.OffDuty) { if (m.Spawned) m.Despawn(); continue; }
                if (m.Record.State != GuardState.Active) { if (m.Spawned) m.Despawn(); continue; }

                if (!m.Spawned)
                {
                    if (!ready || Spawned >= SpawnCap()) continue;
                    if (!m.TrySpawn(gateOpen, _men.IndexOf(m), now)) continue;
                }
                if (!alone) { m.StepAside(now); continue; }
                var what = m.Tick(gateOpen, bleedPaused, now);
                if (what == GuardTick.Died) Fall(m, now);
            }

            if (Spawned > 0 && now - _lastSave >= GuardRules.SaveEveryMs) Save(now);
            else if (_men.Any(m => m.Dirty)) Save(now);
        }

        int SpawnCap() => GuardRules.SpawnCap(0);   // enRage's camp companions join this in Task 6

        public void Draw(bool menusOpen) => _men.ForEach(m => m.Draw(menusOpen, false));

        /// <summary>The revive key next to a downed man (CoopScript.HandleSupportInteraction).</summary>
        public bool TryReviveNear()
        {
            foreach (var m in _men)
                if (m.Record.State == GuardState.Downed && m.NearPlayer(2f)) { m.Revive(); return true; }
            return false;
        }

        public void Clear()
        {
            DespawnAll();
            Save(0);
        }

        void DespawnAll() { foreach (var m in _men) m.Despawn(); }

        void Fall(Bodyguard m, long now)
        {
            CoopScript.Say($"{m.Name} is dead.");
            CoopScript.Log("bodyguard: died: " + m.Name);
            m.Record.State = GuardState.Dead;
            m.Record.KilledBy = GuardRules.KilledByText(m.KilledByPlayer, null);
            _men.Remove(m);
            _fallen.Add(m.Record);
            Save(now);
        }

        void Hire(long now)
        {
            if (!GuardRules.CanHire(_men.Count, _slots)) { CoopScript.Say("Every slot is taken. Let a man go first."); return; }
            string name = BodyguardRules.UniqueName(_rng, _men.Select(m => m.Name).Concat(_fallen.Select(f => f.Name)).ToList());
            if (name == null) { CoopScript.Say("No new names left to hire."); return; }
            var kit = BodyguardRules.PickLoadout(_rng);
            var rec = new GuardRecord
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = name,
                State = GuardState.Active,
                Model = MISC.GET_HASH_KEY(Bodyguard.Models[(int)(now / 1000 % Bodyguard.Models.Length)]),
                Sidearm = MISC.GET_HASH_KEY(kit.sidearm),
                LongGun = MISC.GET_HASH_KEY(kit.longGun),
                Horse = MISC.GET_HASH_KEY(Bodyguard.HorseModel),
                HiredDay = (int)(NowGameMinutes() / GuardRules.LaidUpMinutes),
            };
            _men.Add(new Bodyguard(rec));
            Save(now);
            CoopScript.Say($"You look around for a hired gun... {name} signs on: he'll follow and fight for you.");
            CoopScript.Log($"bodyguard: hired {rec.Model:X8} '{name}' {kit.longGun}/{kit.sidearm}");
        }

        void Open()
        {
            var rows = new List<(string, Action)>();
            foreach (var m in _men)
            {
                string state = m.Spawned ? "riding with you" : m.Record.State == GuardState.OffDuty ? "off duty" : "laid up";
                rows.Add(($"{m.Name} ({state})", m.Open));
                if (m.Record.State == GuardState.OffDuty)
                    rows.Add(($"Call up {m.Name}", () => { m.Record.State = GuardState.Active; m.Dirty = true; }));
            }
            rows.Add(("Hire a bodyguard", () => Hire(0)));
            PickList.Open("BODYGUARDS", rows, null, "Each man has his own orders and record.");
        }

        public void Save(long now)
        {
            try
            {
                var save = new CrewSave
                {
                    Version = CrewSave.CurrentVersion,
                    SlotsUnlocked = _slots,
                    Men = _men.Select(m => m.Record).ToList(),
                    Fallen = _fallen.ToList(),
                };
                string tmp = FilePath + ".tmp";
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(tmp, CrewFile.Write(save));
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
                else File.Move(tmp, FilePath);
                foreach (var m in _men) m.Dirty = false;
                _lastSave = now;
            }
            catch (Exception e) { CoopScript.Log("bodyguard: couldn't save the crew: " + e.Message); }
        }
    }
}
