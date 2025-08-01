namespace LH.Data.Models.DTO
{
    internal class TrackingStatuses : ITrackingStatuses
    {
        public string New => "New";
        public string Restart => "Restart";
        public string Active => "Active";
        public string Litigation => "Litigation";
        public string LitigationWithConflicts => "LitigationToE5WithConflicts";
        public string ActiveWithConflicts => "ActiveWithConflicts";
        public string Closing => "Closing";
        public string ClosingRefresh => "ClosingRefresh";
        public string Closed => "Closed";

    }
}
