namespace RDR2Coop.Net
{
    /// <summary>The host's one repeat send and the guest's duplicate check for mission money. The wire carries
    /// no reward id, so timing decides: the repeat is worth sending only while it is still fresh.</summary>
    public static class RewardDedup
    {
        public const int ResendLateMs = 750;   // a repeat later than this means the host was paused: not sent
        public const int DedupMs = 1000;       // same amount this soon after the last: the same payout

        public static bool ShouldResend(long sentAt, long now) => now - sentAt <= ResendLateMs;

        public static bool IsDuplicate(int amount, int lastAmount, long now, long lastMs) =>
            amount == lastAmount && now - lastMs < DedupMs;
    }
}
