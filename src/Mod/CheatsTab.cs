// The F10 menu's Cheats tab (0.10.0): the host's cheats, or a solo player's. Guests never see the tab; every row
// goes through Cheats, the same code the dev bridge uses, and says what it did in the mod's own feed line.
using System;
using System.Collections.Generic;
using System.Linq;
using RDR2;
using RDR2Coop.Net;

namespace RDR2Coop.Mod
{
    static class CheatsTab
    {
        public static void Register(Func<bool> allowed)
        {
            ServerBrowser.CheatTabShown = allowed;
            ServerBrowser.Extras.Add(new MenuExtra(() => allowed() ? "God mode: " + (Cheats.God ? "On" : "Off") : null,
                () => SetGod(!Cheats.God), CheatRules.Tab, () => "You take no damage. Party moves, missions and going down can't switch it off.", keepOpen: true));
            ServerBrowser.Extras.Add(new MenuExtra(() => allowed() ? "Heal to full" : null,
                () => { Cheats.Heal(); Say("Cheats: health, stamina and Dead Eye"); }, CheatRules.Tab));
            ServerBrowser.Extras.Add(new MenuExtra(() => allowed() ? "Clear wanted level and bounty" : null,
                () => { Cheats.ClearWanted(); Say("Cheats: wanted level and bounty cleared"); }, CheatRules.Tab));
            ServerBrowser.Extras.Add(new MenuExtra(() => allowed() ? "Set the hour..." : null,
                () => Pick("Set the hour", CheatRules.Hours.Select(h => (h, (Action)(() => { Cheats.SetHour(Array.IndexOf(CheatRules.Hours, h)); Say("Cheats: the hour is " + h); }))).ToList()), CheatRules.Tab));
            ServerBrowser.Extras.Add(new MenuExtra(() => allowed() ? "Set the weather..." : null,
                () => Pick("Set the weather", CheatRules.Weathers.Select(w => (w, (Action)(() => { Cheats.SetWeather(w); Say("Cheats: the weather is " + w); }))).ToList()), CheatRules.Tab));
            ServerBrowser.Extras.Add(new MenuExtra(() => allowed() ? "Spawn..." : null,
                () => Pick("Spawn", CheatRules.Spawns.Select(p => (p.Label, (Action)(() => Spawn(p)))).ToList()), CheatRules.Tab));
            ServerBrowser.Extras.Add(new MenuExtra(() => allowed() ? "Remove spawned: " + Cheats.Spawned : null,
                () => { int n = Cheats.RemoveSpawned(); Say($"Cheats: removed {n} spawned"); }, CheatRules.Tab));
            ServerBrowser.Extras.Add(new MenuExtra(() => allowed() ? "Clear the area around you" : null,
                () => { Cheats.ClearArea(50f); Say("Cheats: cleared the area around you"); }, CheatRules.Tab));
            ServerBrowser.Extras.Add(new MenuExtra(() => allowed() ? "Give items..." : null,
                () => Pick("Give items", CheatRules.Items.Select(i => (i.Label, (Action)(() => { Cheats.GiveItem(i.Key); Say("Cheats: gave " + i.Label); }))).ToList()), CheatRules.Tab));
            foreach (int cents in CheatRules.CashSteps)
            {
                int step = cents;
                ServerBrowser.Extras.Add(new MenuExtra(() => allowed() ? "Add " + Money.Dollars(step) : null,
                    () => { if (Money.Give(step)) Say($"Cheats: {Money.Dollars(step)} more, {Money.Dollars(Money.Cents)} in all"); else Say("Cheats: the game refused the money"); }, CheatRules.Tab));
            }
        }

        static void SetGod(bool on)
        {
            Cheats.SetGod(on);
            Say("Cheats: god mode " + (on ? "on" : "off"));
        }

        static void Spawn(CheatRules.SpawnPreset preset)
        {
            var me = Game.Player.Character;
            if (me == null || !me.Exists()) { Say("Cheats: no player yet (loading?)"); return; }
            if (!CheatRules.CanSpawn(Cheats.Spawned, preset.Count)) { Say($"Cheats: {CheatRules.MaxSpawns} spawns at most; remove some first"); return; }
            var made = new List<int>();
            int n = Cheats.Spawn(preset.Key, preset.Count, me.Position + me.ForwardVector * 15f, me.Heading + 180f,
                                 null, null, 0, 20, null, true, made);
            Say(n > 0 ? $"Cheats: spawned {n} x {preset.Key}" : $"Cheats: {preset.Key} won't load (yet?); try again");
        }

        static void Pick(string title, IList<(string label, Action act)> rows) => PickList.Open(title, rows);

        static void Say(string line) { CoopScript.Say(line); CoopScript.Log(line); }
    }
}
