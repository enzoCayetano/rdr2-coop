// A bodyguard's saved record and the file the crew lives in (src/Mod/BodyguardCrew.cs reads and writes it).
// Pure: no game calls, so tests/NetTests.csproj runs it without RDR2. JSON through DataContractJsonSerializer,
// the same way src/Net/RoomList.cs reads the list server: its reads skip field initialisers, so Read() fills the
// lists and slots back in after every load.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace RDR2Coop.Net
{
    public enum GuardState : byte { Active, OffDuty, Downed, LaidUp, Dead }
    public enum ReviveFate : byte { BackUp, LaidUp }   // his first revive puts him back in the fight, a second does not

    [DataContract]
    public sealed class GuardRecord
    {
        [DataMember] public string Id;
        [DataMember] public string Name;
        [DataMember] public string KilledBy;
        [DataMember] public string Bio;          // enRage's backstory, cached so it survives without enRage
        [DataMember] public uint Model;          // ped model, outfit hash and kit: the same man every session
        [DataMember] public uint Outfit;
        [DataMember] public uint Sidearm;
        [DataMember] public uint LongGun;
        [DataMember] public uint Horse;
        [DataMember] public uint HorseOutfit;
        [DataMember] public Appearance Look;    // every meta-ped piece, so his face and clothes come back too
        [DataMember] public int HiredDay;
        [DataMember] public int DaysRidden;
        [DataMember] public int LastRiddenDay;
        [DataMember] public int FightsSurvived;
        [DataMember] public int Kills;
        [DataMember] public int NemesesKilled;
        [DataMember] public int AmbushesBeaten;
        [DataMember] public int Revives;
        [DataMember] public int DiedDay;
        [DataMember] public GuardState State;
        [DataMember] public long LaidUpUntil;    // game minutes; see GuardRules.GameMinutes
        [DataMember] public long FirstDownAt;    // game minutes of his first down in this spell (stamped at that revive); 0 = none
        [DataMember] public int BledMs;          // bleed-out already counted; paused time is never added
    }

    [DataContract]
    public sealed class CrewSave
    {
        public const int CurrentVersion = 1;

        [DataMember] public int Version;
        [DataMember] public int SlotsUnlocked;
        [DataMember] public List<GuardRecord> Men;      // everyone alive or waiting, whatever their state
        [DataMember] public List<GuardRecord> Fallen;   // kept forever, shown in the menu
    }

    public enum CrewReadResult { Ok, Empty, Corrupt, TooNew }

    public static class CrewFile
    {
        public static string Write(CrewSave s)
        {
            using (var ms = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(CrewSave)).WriteObject(ms, s);
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        /// <summary>Reads a save; on anything but Ok the out value is a fresh crew, so callers can always use it.</summary>
        public static CrewReadResult Read(string json, out CrewSave save)
        {
            save = Fresh();
            if (string.IsNullOrEmpty(json)) return CrewReadResult.Empty;
            CrewSave read;
            try
            {
                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                    read = (CrewSave)new DataContractJsonSerializer(typeof(CrewSave)).ReadObject(ms);
            }
            catch (Exception) { return CrewReadResult.Corrupt; }   // a truncated or hand-edited file, never a crash

            if (read == null) return CrewReadResult.Corrupt;
            if (read.Version > CrewSave.CurrentVersion) return CrewReadResult.TooNew;   // an older build must not eat it
            read.Men = read.Men ?? new List<GuardRecord>();
            read.Fallen = read.Fallen ?? new List<GuardRecord>();
            read.Men.RemoveAll(r => r == null);
            read.Fallen.RemoveAll(r => r == null);
            read.SlotsUnlocked = Math.Max(1, Math.Min(3, read.SlotsUnlocked));
            save = read;
            return CrewReadResult.Ok;
        }

        static CrewSave Fresh() => new CrewSave
        {
            Version = CrewSave.CurrentVersion,
            SlotsUnlocked = 1,
            Men = new List<GuardRecord>(),
            Fallen = new List<GuardRecord>(),
        };
    }
}
