namespace PluInBlueRobin
{
    public class HeartRateMessage
    {
        public string TrackerId { get; set; }
        public long Timestamp { get; set; }
        public byte HeartRate { get; set; }
        public byte SignalStrenght { get; set; }
        public byte Sequence { get; set; }

    }
}
