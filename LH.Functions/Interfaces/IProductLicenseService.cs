using Microsoft.Graph;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace LH.Functions
{
    interface IProductLicenseService
    {
        public Task<List<Guid>> GetTenantSKUsWithAdvancedEdiscovery();

        public Task<List<Guid>> GetTenantSKUsWithLitigationHold();

        public Task<SubscribedSku> GetSKU(Guid id);
    }
}
