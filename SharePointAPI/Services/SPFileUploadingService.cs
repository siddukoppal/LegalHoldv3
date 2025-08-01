using Microsoft.SharePoint.Client;
using System;

namespace SharePointAPI
{
    public class SPFileUploadingService : SharePointServiceBase, ISPFileUploadingService
    {
        public SPFileUploadingService(ISharePointAppOnlyAuthProvider provider) : base(provider) { }

        public string UploadFileToLibrary(byte[] content, string siteUrl, string libraryName, string fileName)
        {
            return ExecuteWithAttempts(() =>
            {
                string fileLink = string.Empty;
                using (var ctx = GetContext(siteUrl))
                {
                    try
                    {
                        var list = ctx.Web.Lists.GetByTitle(libraryName);
                        ctx.Load(list);

                        var file = list.RootFolder.Files.Add(new FileCreationInformation
                        {
                            Content = content,
                            Overwrite = true,
                            Url = $"{fileName}.xlsx"
                        });

                        ctx.Load(file);

                        ctx.ExecuteQueryRetry();

                        fileLink = file.LinkingUri;
                    }
                    catch (Exception ex)
                    {
                        throw;
                    }
                }

                return fileLink;
            });
        }
    }
}
