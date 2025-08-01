namespace GraphAPI
{
    /// <summary>
    /// Graph Authentication provider.
    /// Implementation must inject Authorization header into request message
    /// </summary>
    public interface IGraphAuthProvider : IGraphAppOnlyAuthProvider { }
}
