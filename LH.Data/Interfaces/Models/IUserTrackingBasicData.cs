namespace LH.Data
{
    public interface IUserTrackingBasicData
    {
        public int Id { get; set; }
        public string UserPrincipalName { get; set; }
        public string Status { get; }
    }
}




