using GraphAPI;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.Graph;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LH.Functions.Services
{
    class ProductLicenseService : IProductLicenseService
    {
        private static readonly string tenantSKUs = "ALL_TENANT_SKUS";
        private static readonly string tenantSKUsWithAdvancedEdiscovery = "ADVANCED_EDISCOVERY_SKUS";
        private static readonly string tenantSKUsWithLitigationHold = "LITIGATION_HOLD_SKUS";

        private readonly Guid m365AdvancedAuditingServicePlan;
        private readonly Guid exchangeEnterpriseServicePlan;

        private readonly IMemoryCache memoryCache;
        private readonly IGraphOrganisationService graphOrganisationService;

        public ProductLicenseService(
            IMemoryCache memoryCache,
            IGraphOrganisationService graphOrganisationService,
            IOptions<UserValidationSettings> options)
        {
            this.memoryCache = memoryCache;
            this.graphOrganisationService = graphOrganisationService;
            this.m365AdvancedAuditingServicePlan = options.Value?.M365AdvancedAuditingServicePlan ?? throw new NullReferenceException("M365AdvancedAuditingServicePlan is not provided!");
            this.exchangeEnterpriseServicePlan = options.Value?.ExchangeEnterpriseServicePlan ?? throw new NullReferenceException("ExchangeEnterpriseServicePlan is not provided!");
        }

        private async Task<List<SubscribedSku>> CalculateAllTenantSKUs()
        {
            // get all SKUs in Organisation
            var allSKUs = await this.graphOrganisationService.GetSubscribedSKUs();
            this.memoryCache.Set(tenantSKUs, allSKUs);

            return allSKUs.ToList();
        }

        private async Task<List<Guid>> CalculateTenantSKUsWithAdvancedAnalytics(Guid servicePlan)
        { 
            // get all SKUs in Organisation
            var allSKUs = await this.CalculateAllTenantSKUs();

            // get only ones containing service plan
            var results = allSKUs.Where(sku => sku.ServicePlans.Any(sp => sp.ServicePlanId == servicePlan)).Select(sku => sku.SkuId.Value);

            this.memoryCache.Set(tenantSKUs, allSKUs);
            this.memoryCache.Set(tenantSKUsWithAdvancedEdiscovery, results);

            return results.ToList();
        }

        public async Task<List<Guid>> GetTenantSKUsWithAdvancedEdiscovery()
        {
            if (memoryCache.TryGetValue<List<Guid>>(tenantSKUsWithAdvancedEdiscovery, out var skus))
            {
                return skus;
            }
            else
            {
                return await this.CalculateTenantSKUsWithAdvancedAnalytics(this.m365AdvancedAuditingServicePlan);
            }
        }

        public async Task<List<Guid>> GetTenantSKUsWithLitigationHold()
        {
            if (memoryCache.TryGetValue<List<Guid>>(tenantSKUsWithLitigationHold, out var skus))
            {
                return skus;
            }
            else
            {
                return await this.CalculateTenantSKUsWithAdvancedAnalytics(this.exchangeEnterpriseServicePlan);
            }
        }

        public async Task<SubscribedSku> GetSKU(Guid id)
        {
            List<SubscribedSku> skus = null;
            if (!memoryCache.TryGetValue<List<SubscribedSku>>(tenantSKUs, out skus))
            {
                skus = await this.CalculateAllTenantSKUs();
            }

            /// here and below - since this function is used for information purpose only, I'd prefere to return NULL rather then throw
            if (skus == null)
            {
                //throw new ArgumentOutOfRangeException($"No SKU could be found with id {id} - was not ableto retrieve SKUs for the Tenant");
                return null;
            }

            var matchingSku = skus.Where(sku => sku.SkuId == id).FirstOrDefault();

            if (matchingSku == null)
            {
                //throw new ArgumentOutOfRangeException($"No SKU could be found with id {id}");
                return null;
            }

            return matchingSku;
        }
    }
}
