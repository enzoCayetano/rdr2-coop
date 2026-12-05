using System;
using RDR2Coop.Net;

static class BodyguardTests
{
    public static void Run(Action<bool, string> check)
    {
        check(BodyguardRules.Alone(false, false, false, 0) && BodyguardRules.Alone(true, false, false, 3) && BodyguardRules.Alone(true, true, true, 1),
            "no link, a dropped link, or a host with a roster of one counts as alone");
        check(!BodyguardRules.Alone(true, true, false, 1), "a guest is never alone, even as the only one in the session");
        check(!BodyguardRules.Alone(true, true, true, 2), "a second player in the roster is not alone");

        check(!BodyguardRules.CanHire(true, true, exists: true, false, 0, 0), "no hire while one exists");
        check(!BodyguardRules.CanHire(false, true, false, false, 0, 0), "no hire with the setting off");
        check(!BodyguardRules.CanHire(true, false, false, false, 0, 0), "no hire with a partner present");
        check(!BodyguardRules.CanHire(true, true, false, playerDown: true, 0, 0), "no hire while the player is down");
        check(!BodyguardRules.CanHire(true, true, false, false, 59999, 60000), "no hire during the rehire cooldown");
        check(BodyguardRules.CanHire(true, true, false, false, 60000, 60000), "hire once the cooldown is over");

        check(BodyguardRules.ShouldLeave(BodyguardRules.Alone(true, true, true, 2)), "leaves when a partner joins, whatever it is doing");
        check(!BodyguardRules.ShouldLeave(BodyguardRules.Alone(true, true, true, 1)), "stays with a roster of one");

        check(!BodyguardRules.MayTarget(MissionRole.Ally, false), "never targets a mapped ally");
        check(!BodyguardRules.MayTarget(MissionRole.None, true), "a guessed ally is not a target");
        check(BodyguardRules.MayTarget(MissionRole.Enemy, false), "targets a mapped enemy");
        check(BodyguardRules.MayTarget(MissionRole.Enemy, true), "the map wins over the friendly guess");
        check(BodyguardRules.MayTarget(MissionRole.None, false), "an unmapped, unfriendly ped is a target");

        var hold = new HoldFire();
        hold.Update(false, false);
        check(hold.MayEngage, "outside a mission it engages on its own");
        hold.Update(true, false);
        check(!hold.MayEngage, "in a mission it waits until the player starts the fight");
        hold.Update(true, true);
        check(hold.MayEngage, "the player shooting or getting hurt lets it fight");
        hold.Update(true, false);
        check(hold.MayEngage, "once let loose in a mission it stays let loose");
        hold.Update(true, true);
        hold.Update(false, true);
        hold.Update(true, false);
        check(!hold.MayEngage, "a new mission resets the latch");

        var rng = new Random(7);
        var name = BodyguardRules.PickName(rng);
        var words = name.Split(' ');
        check(words.Length == 2 && Array.IndexOf(BodyguardRules.FirstNames, words[0]) >= 0
            && Array.IndexOf(BodyguardRules.LastNames, words[1]) >= 0, "a picked name is a known first and last name");
        var names = new System.Collections.Generic.HashSet<string>();
        for (int i = 0; i < 200; i++) names.Add(BodyguardRules.PickName(rng));
        check(names.Count >= 10, "200 picks give many different names, so the pick is random");

        for (int i = 0; i < 200; i++)
        {
            var (sidearm, longGun) = BodyguardRules.PickLoadout(rng);
            if (Array.IndexOf(BodyguardRules.Sidearms, sidearm) < 0 || Array.IndexOf(BodyguardRules.LongGuns, longGun) < 0)
            {
                check(false, "a picked loadout comes from the kit lists");
                break;
            }
            if (i == 199) check(Array.IndexOf(BodyguardRules.Sidearms, longGun) < 0, "the long gun is never a sidearm");
        }
    }
}
