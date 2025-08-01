namespace LH.Data
{
    public interface ITrackingStatuses
    {
        string Active { get; }
        string ActiveWithConflicts { get; }
        string New { get; }
        string Litigation { get; }
        string LitigationWithConflicts { get; }
        string Restart { get; }
        string Closing { get; }
        string ClosingRefresh { get; }
        string Closed  { get; }
    }
}
