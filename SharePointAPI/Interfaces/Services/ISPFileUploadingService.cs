using System.IO;

namespace SharePointAPI
{
    public interface ISPFileUploadingService
    {
        string UploadFileToLibrary(byte[] content, string siteUrl, string libraryName, string fileName);
    }
}
