// Masks in the law overhaul: a masked crime is booked against an unknown suspect,
// and a description (outfit, horse, mask) is kept for the law to match later.
// The rules live in src/Net/Disguise.cs; this file is the game side.
using System;
using System.Collections.Generic;
using RDR2;
using RDR2.Native;
using RDR2Coop.Net;
using static RDR2Coop.Net.Disguise;

namespace RDR2Coop.Mod
{
    sealed class Disguise
    {
        internal sealed class Booking
        {
            public Suspect Seen;
            public Vec3 At;
            public long AtMs;
        }

        static readonly uint Bandana = LawRules.Joaat("BANDANA");
        const int LookMs = 2000;        // the look is read this often, so a mask toggle has a recent one to diff against
        const int KeepMs = 600000;      // a booked crime's description lives 10 minutes
        const int MaxBooked = 4;        // the last four, all regions together

        readonly List<Booking> _booked = new List<Booking>();
        readonly HashSet<int> _maskTags = new HashSet<int>();   // tag positions the mask itself changes
        Appearance _lastLook;
        int _masked = -1;
        long _lastLookMs = -60000, _lastNullLogMs = -60000;

        // Task 7 reads the current descriptions; expired ones are dropped first.
        internal IReadOnlyList<Booking> Bookings(long now)
        {
            for (int i = _booked.Count - 1; i >= 0; i--)
                if (now - _booked[i].AtMs > KeepMs) _booked.RemoveAt(i);
            return _booked;
        }

        // The game's own flag for the bandana component.
        public static bool Masked(int ped) => PED._IS_META_PED_USING_COMPONENT(ped, Bandana);

        // Who the law would describe: outfit and horse, never the mask itself.
        public Suspect Describe(int ped)
        {
            var look = Observe(ped);
            int horse = PED.GET_VEHICLE_PED_IS_USING(ped);
            uint model = 0, coat = 0;
            if (horse != 0 && ENTITY.DOES_ENTITY_EXIST(horse))
            {
                model = ENTITY.GET_ENTITY_MODEL(horse);
                coat = Hash(0, Looks.Capture(horse).Tags, false);
            }
            return new Suspect
            {
                Outfit = Hash(look.Model, look.Tags, true),
                HorseModel = model,
                HorseCoat = coat,
                Masked = _masked == 1,
            };
        }

        // The notice asks only whether we are masked right now (R11). `GivesAway` is for
        // a witness seeing the mask come off at the scene, not this path.
        public bool BookingMasked()
        {
            if (!Sync.Masks) return false;
            int ped = PLAYER.PLAYER_PED_ID();
            var me = Game.Player.Character;
            if (me == null || !me.Exists())
            {
                long now = Environment.TickCount;
                if (now - _lastNullLogMs > 60000)
                {
                    _lastNullLogMs = now;
                    CoopScript.Log("law: no player to read the mask from: booking the crime as a known suspect");
                }
                return false;
            }
            return Masked(ped);
        }

        public void Booked(long now, Suspect seen, Vec3 at)
        {
            _booked.Add(new Booking { Seen = seen, At = at, AtMs = now });
            for (int i = _booked.Count - 1; i >= 0; i--)
                if (now - _booked[i].AtMs > KeepMs) _booked.RemoveAt(i);
            while (_booked.Count > MaxBooked) _booked.RemoveAt(0);
        }

        // The mod turned off: forget every booking and the learnt mask positions.
        public void Disable()
        {
            _booked.Clear();
            _maskTags.Clear();
            _lastLook = default;
            _masked = -1;
            _lastLookMs = _lastNullLogMs = -60000;
        }

        // Task 7 adds suspicion here; this only keeps a recent look so a mask toggle can
        // be diffed (R10) and the outfit hash stays the same with or without the mask.
        public void Tick(long now)
        {
            if (!Sync.Masks || now - _lastLookMs < LookMs) return;
            _lastLookMs = now;
            int ped = PLAYER.PLAYER_PED_ID();
            if (ped != 0 && ENTITY.DOES_ENTITY_EXIST(ped)) Observe(ped);
        }

        // Capture the look; on a mask toggle, remember which tag positions the mask
        // changes so the outfit hash can leave them out.
        Appearance Observe(int ped)
        {
            var look = Looks.Capture(ped);
            int masked = Masked(ped) ? 1 : 0;
            if (_masked >= 0 && masked != _masked && _lastLook.Tags != null && look.Tags != null)
            {
                _maskTags.Clear();
                int n = Math.Min(_lastLook.Tags.Count, look.Tags.Count);
                for (int i = 0; i < n; i++)
                    if (_lastLook.Tags[i].Drawable != look.Tags[i].Drawable) _maskTags.Add(i);
            }
            _masked = masked;
            _lastLook = look;
            return look;
        }

        // Hash of the given tags, skipping the mask positions for an outfit. Each piece
        // is hashed on its own and added, as Appearance.Signature does, so order is free.
        uint Hash(uint model, List<MetaTag> tags, bool skipMask)
        {
            uint h = 2166136261u ^ model;
            if (tags == null) return h;
            for (int i = 0; i < tags.Count; i++)
            {
                if (skipMask && _maskTags.Contains(i)) continue;
                var t = tags[i];
                uint p = 2166136261u;
                foreach (uint v in new[] { t.Drawable, t.Albedo, t.Normal, t.Material, t.Palette, (uint)(t.Tint0 | t.Tint1 << 8 | t.Tint2 << 16) })
                    p = (p ^ v) * 16777619u;
                h += p;
            }
            return h;
        }
    }
}
