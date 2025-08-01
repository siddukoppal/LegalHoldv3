using GraphAPI;

using LH.Functions.Models;

using Microsoft.Extensions.Options;

using Newtonsoft.Json;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Azure.Messaging.ServiceBus;
using System.Diagnostics;
using LH.Shared;
using System.Threading;

namespace LH.Functions.Services
{
    /// <inheritdoc cref="IComplianceCaseManagementService"/>
    internal class ComplianceCaseManagementService : IComplianceCaseManagementService
    {
        private readonly ILoggerService<ComplianceCaseManagementService> log;
        private readonly ComplianceManagementSettings options;

        public ComplianceCaseManagementService(IOptions<ComplianceManagementSettings> options,
             ILoggerService<ComplianceCaseManagementService> log)
        {
            this.options = options.Value;
            this.log = log;
            this.log.Prefix = "COMPLIANCE_CASE_MANAGEMENT";
        }

        public async Task ActivateComplianceCase(IUserInfo user, List<string> newMembers = null)
        {
            log.LogInformation($"User compliance case activation for user:{user.UserPrincipalName} started ");
            var caseInfo = await EnsureUserComplianceCase(user.UserPrincipalName, newMembers);
            log.LogInformation($"User compliance case activated. Case name = {caseInfo.CaseName} ", user.UserPrincipalName);
        }



        public async Task<ComplianceProcessingResult> ActivateComplianceCaseWithNewResources(IUserInfo user, UserResourcesAccessMap accessMap, List<string> newMembers = null, string newRule = null)
        {
            log.LogInformation($"User compliance case activation with policies processing for user:{user.UserPrincipalName} started", user.UserPrincipalName);
            var res = await ProcessComplianceCase(user, accessMap, newMembers, newRule);
            log.LogInformation($"User compliance case activated. Result status:{res}", user.UserPrincipalName);
            return res;
        }

        public async Task<ComplianceProcessingResult> UpdateUserComplianceCase(IUserInfo user, UserResourcesAccessMap accessMap, List<string> newMembers = null, string newRule = null, bool skipAddingLocations = false)
        {
            log.LogInformation($"User compliance case updating for user:{user.UserPrincipalName} started", user.UserPrincipalName);
            var res = await ProcessComplianceCase(user, accessMap, newMembers, newRule, true, skipAddingLocations);
            log.LogInformation($"User compliance case update done.  Result status:{res}", user.UserPrincipalName);

            return res;
        }

        public async Task<ComplianceProcessingResult> CloseUserComplianceCase(string userPrincipalName)
        {
            ComplianceProcessingResult result = ComplianceProcessingResult.Done;
            // try
            //{
            log.LogInformation($"User compliance case closing for user:{userPrincipalName} started", userPrincipalName);
            var caseName = GetComplianceCaseName(userPrincipalName);
            var values = new
            {
                UserPrincipalName = userPrincipalName,
                CaseName = caseName,
                Id = Guid.NewGuid().ToString()
            };

            var json = JsonConvert.SerializeObject(values);
            //await RequestPostAsync(GetEndpoint("CloseUserComplianceCase"), json);
            var reply = await SendAwaitRequestThroughBus("CloseUserComplianceCase", json, values.Id);

            if (reply.StatusCode == HttpStatusCode.Conflict)
            {
                this.log.LogWarning("Can't close compliance case. Case has closing status now");
                result = ComplianceProcessingResult.SkippedWithConflicts;
            }
            else if (reply.StatusCode == HttpStatusCode.NotFound)
            {
                this.log.LogWarning("Can't close compliance case. Case not found.");
                result = ComplianceProcessingResult.Done;
            }

            log.LogInformation($"User compliance case closing done. Result status:{result}", userPrincipalName);

            return result;
        }

        private async Task<ComplianceProcessingResult> ProcessComplianceCase(IUserInfo user, UserResourcesAccessMap accessMap, List<string> newMembers = null, string newRule = null, bool processingActive = false, bool skipAddingLocations = false)
        {
            ComplianceProcessingResult result = ComplianceProcessingResult.Done;

            var caseInfo = await EnsureUserComplianceCase(user.UserPrincipalName, newMembers, processingActive);
            log.LogInformation($"User compliance case ensured. Existed policies count={caseInfo.CasePolicies?.Count}", user.UserPrincipalName);

            log.LogInformation($"Compare case holds with actual access and prepare hold policies operations", user.UserPrincipalName);
            var operations = GetCaseHoldsOperations(accessMap, caseInfo, user, newRule, skipAddingLocations);
            log.LogInformation($"policies operations prepared", user.UserPrincipalName);
            foreach (var operation in operations)
            {
                try
                {
                    if (!string.IsNullOrEmpty(newRule) ||
                        (operation.Operation == ComplianceConstants.ComplianceCaseHoldUpdateOperation &&
                        (operation.AddExchangeLocations.Any() || operation.AddSharePointLocations.Any()))
                        // || operation.RemoveExchangeLocations.Any() || operation.RemoveSharePointLocations.Any()))
                        || operation.Operation != ComplianceConstants.ComplianceCaseHoldUpdateOperation)
                    {
                        log.LogInformation($"Start case hold policy operation. Parameters:{JsonConvert.SerializeObject(operation)} ", user.UserPrincipalName);
                        var reply = await ProcessComplianceCasePolicy(operation, processingActive);
                        log.LogInformation($"Case hold policy operation executed", user.UserPrincipalName);

                        if (reply.StatusCode == HttpStatusCode.Conflict)
                        {
                            this.log.LogWarning("Can't execute case hold policy operation due to policy status conflict.");
                            continue;
                        }
                    }
                    else
                    {
                        log.LogInformation($"Case hold policy operation skipped. No any changes required. Parameters:{JsonConvert.SerializeObject(operation)} ", user.UserPrincipalName);
                    }
                }
                catch (Exception ex)
                {
                    this.log.LogWarning(ex, "Can't execute case hold policy operation");
                    result = ComplianceProcessingResult.DoneWithConflicts;
                }
            }

            return result;
        }

        private List<CaseHoldPolicyOperationDetails> GetCaseHoldsOperations(UserResourcesAccessMap accessMap, ComplianceCaseInfo caseInfo, IUserInfo user, string newRule = null, bool skipAddingLocations = false)
        {
            var activePolicies = caseInfo.CasePolicies.Where(c => !c.Mode.Equals("PendingDeletion")).ToList();
            var deletingPolicies = caseInfo.CasePolicies.Where(c => c.Mode.Equals("PendingDeletion")).ToList();

            //Compare policies and actual access
            //Detect resources which should be added or removed from compliance case holds

            var allSpSites = activePolicies.SelectMany(c => c.SharePointLocations);
            var allMaiboxes = activePolicies.SelectMany(c => c.ExchangeLocations);

            var sitesShouldBeAdded = new List<string>();
            var mailboxesBeAdded = new List<string>();

            if (!skipAddingLocations)
            {
                sitesShouldBeAdded = accessMap.SPSites
                    .Where(c => !allSpSites.Where(s => s.Equals(c, StringComparison.InvariantCultureIgnoreCase)).Any()).ToList();

                mailboxesBeAdded = accessMap.Mailboxes
                  .Where(c => !allMaiboxes.Where(s => s.Equals(c, StringComparison.InvariantCultureIgnoreCase)).Any()).ToList();
            }

            //var sitesShouldBeDeleted = allSpSites
            //  .Where(c => !accessMap.SPSites.Where(s => s.Equals(c, StringComparison.InvariantCultureIgnoreCase)).Any()).ToList();

            //var mailboxesShouldBeDeleted = allMaiboxes
            //  .Where(c => !accessMap.Mailboxes.Where(s => s.Equals(c, StringComparison.InvariantCultureIgnoreCase)).Any()).ToList();

            var operations = new List<CaseHoldPolicyOperationDetails>();

            //Setup delete operations for policies which are should be deleted            
            deletingPolicies.ForEach(c => operations.Add(new CaseHoldPolicyOperationDetails
            {
                CaseName = caseInfo.CaseName,
                PolicyName = Guid.NewGuid().ToString(),
                UserName = user.DisplayName,
                UserPrincipalName = user.UserPrincipalName,
                Operation = ComplianceConstants.ComplianceCaseHoldRemoveOperation,
                Id = Guid.NewGuid().ToString()
            }));

            //Process updates for existed policies
            foreach (var policy in activePolicies)
            {
                //var deleteSites = policy.SharePointLocations
                //    .Where(c => sitesShouldBeDeleted.Where(s => s.Equals(c, System.StringComparison.InvariantCultureIgnoreCase)).Any()).ToList();
                //var deleteMailboxes = policy.ExchangeLocations
                //    .Where(c => mailboxesShouldBeDeleted.Where(s => s.Equals(c, System.StringComparison.InvariantCultureIgnoreCase)).Any()).ToList();

                var newSites = new List<string>();
                var newMailboxes = new List<string>();

                var availableNewSites = ComplianceConstants.ComplianceSpLocationsLimit - policy.SharePointLocations.Count;//+ deleteSites.Count;
                var availableMailboxes = ComplianceConstants.ComplianceExchangeLocationsLimit - policy.ExchangeLocations.Count;// +deleteMailboxes.Count;

                if (availableNewSites > 0)
                {
                    newSites = sitesShouldBeAdded.Take(availableNewSites).ToList();
                    sitesShouldBeAdded = sitesShouldBeAdded.Skip(availableNewSites).ToList();
                }

                if (availableMailboxes > 0)
                {
                    newMailboxes = mailboxesBeAdded.Take(availableMailboxes).ToList();
                    mailboxesBeAdded = mailboxesBeAdded.Skip(availableMailboxes).ToList();
                }

                operations.Add(new CaseHoldPolicyOperationDetails
                {
                    CaseName = caseInfo.CaseName,
                    PolicyName = policy.Name,
                    UserName = user.DisplayName,
                    UserPrincipalName = user.UserPrincipalName,
                    Operation = ComplianceConstants.ComplianceCaseHoldUpdateOperation,
                    AddExchangeLocations = newMailboxes,
                    AddSharePointLocations = newSites,
                    // RemoveExchangeLocations = deleteMailboxes,
                    // RemoveSharePointLocations = deleteSites,
                    NewRule = newRule,
                    Id = Guid.NewGuid().ToString()
                });
            }
            //Process new policies
            while (sitesShouldBeAdded.Any() || mailboxesBeAdded.Any())
            {
                var newMailboxes = mailboxesBeAdded.Take(ComplianceConstants.ComplianceExchangeLocationsLimit).ToList();
                mailboxesBeAdded = mailboxesBeAdded.Skip(ComplianceConstants.ComplianceExchangeLocationsLimit).ToList();
                var newSites = sitesShouldBeAdded.Take(ComplianceConstants.ComplianceSpLocationsLimit).ToList();
                sitesShouldBeAdded = sitesShouldBeAdded.Skip(ComplianceConstants.ComplianceSpLocationsLimit).ToList();

                operations.Add(new CaseHoldPolicyOperationDetails
                {
                    CaseName = caseInfo.CaseName,
                    PolicyName = System.Guid.NewGuid().ToString(),
                    UserName = user.DisplayName,
                    UserPrincipalName = user.UserPrincipalName,
                    Operation = ComplianceConstants.ComplianceCaseHoldCreateOperation,
                    AddExchangeLocations = newMailboxes,
                    AddSharePointLocations = newSites,
                    NewRule = newRule,
                    Id = Guid.NewGuid().ToString()
                });
            }

            //Delete policies skipped for now.

            return operations;
        }

        private async Task<ComplianceCaseInfo> EnsureUserComplianceCase(string userPrincipalName, List<string> newMembers = null, bool processingActive = false)
        {
            var caseName = GetComplianceCaseName(userPrincipalName);
            var values = new
            {
                CaseName = caseName,
                UserPrincipalName = userPrincipalName,
                NewMembers = newMembers,
                Id = Guid.NewGuid().ToString()
            };

            var json = JsonConvert.SerializeObject(values);
            //var response = await RequestPostAsync(GetEndpoint("EnsureUserComplianceCase"), json);
            var response = await SendAwaitRequestThroughBus("EnsureUserComplianceCase", json, values.Id, processingActive);
            var res = JsonConvert.DeserializeObject<ComplianceCaseInfo>(response.Body);

            return res;
        }


        public async Task<ComplianceProcessingResult> ActivateLitigationHold(IUserInfo user)
        {
            log.LogInformation($"User litigation hold activation for user:{user.UserPrincipalName} started ");
            var res = await EnableUserLitigationHold(user.UserPrincipalName);
            log.LogInformation($"User litigation hold activated. ", user.UserPrincipalName);
            return res;
        }

        public async Task<ComplianceProcessingResult> RemoveLitigationHold(string userPrincipalName, bool isFromUpdate = false)
        {
            log.LogInformation($"Disabling user litigation hold for user:{userPrincipalName} started ");
            var res = await DisableUserLitigationHold(userPrincipalName, isFromUpdate);
            log.LogInformation($"User litigation hold disabled. ", userPrincipalName);
            return res;
        }


        private async Task<ComplianceProcessingResult> EnableUserLitigationHold(string userPrincipalName)
        {
            var values = new
            {
                UserPrincipalName = userPrincipalName,
                Operation = ComplianceConstants.ComplianceCaseHoldCreateOperation,
                Id = Guid.NewGuid().ToString()
            };

            var json = JsonConvert.SerializeObject(values);
            var response = await SendAwaitRequestThroughBus("ProcessLitigationHold", json, values.Id);

            if (response.StatusCode == HttpStatusCode.OK)
            {
                return ComplianceProcessingResult.Litigation;
            }
            else return ComplianceProcessingResult.Skipped;
        }

        private async Task<ComplianceProcessingResult> DisableUserLitigationHold(string userPrincipalName, bool isFromUpdate = false)
        {
            var values = new
            {
                UserPrincipalName = userPrincipalName,
                Operation = ComplianceConstants.ComplianceCaseHoldRemoveOperation,
                Id = Guid.NewGuid().ToString()
            };

            var json = JsonConvert.SerializeObject(values);
            var response = await SendAwaitRequestThroughBus("ProcessLitigationHold", json, values.Id, isFromUpdate);

            if (response.StatusCode == HttpStatusCode.OK)
            {
                return ComplianceProcessingResult.Done;
            }
            else return ComplianceProcessingResult.Skipped;
        }

        private string GetComplianceCaseName(string userPrincipalName)
        {
            var name = userPrincipalName.Split('@')[0];
            if (name.Length > ComplianceConstants.ComplianceCaseNameLengthLimit)
            {
                return name.Substring(0, ComplianceConstants.ComplianceCaseNameLengthLimit - 1);
            }

            return name;
        }

        private async Task<QueueReplyRaw> ProcessComplianceCasePolicy(CaseHoldPolicyOperationDetails operation, bool processingActive = false)
        {
            var json = JsonConvert.SerializeObject(operation);
            //await RequestPostAsync(GetEndpoint("ProcessComplianceCasePolicy"), json);
            return await SendAwaitRequestThroughBus("ProcessComplianceCasePolicy", json, operation.Id, processingActive);
        }

        private async Task<QueueReplyRaw> SendAwaitRequestThroughBus(string RequestType, string postData = "", string operationId = "", bool isUpdate = false)
        {
            string updateString = isUpdate ? "Update" : "";
            // connection string to your Service Bus namespace
            string connectionString = this.options.ComplianceSbConnectionString;
            string requestQueue = RequestType + updateString + "Request";
            string responceQueue = RequestType + updateString + "Reply";

            var client = new ServiceBusClient(connectionString);
            var sender = client.CreateSender(requestQueue);
            var receiver = client.CreateReceiver(responceQueue);

            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();


            log.LogInformation($"Pipeline request sent. Request Id: {operationId} ", postData);

            await sender.SendMessageAsync(new ServiceBusMessage(postData));
            QueueReplyRaw res = new QueueReplyRaw();
            do
            {
                var responce = await receiver.ReceiveMessageAsync(new TimeSpan(0, options.BusResponceTimeoutMins, 0));

                //throw before azure timeout (50 mins) happens and terminates whole program
                if (responce == null)
                    throw new Exception($"Execution timeout {options.BusResponceTimeoutMins} min on {requestQueue} {postData}");

                var str = responce.Body.ToString();
                res = JsonConvert.DeserializeObject<QueueReplyRaw>(str);
                await receiver.CompleteMessageAsync(responce);
                if (String.IsNullOrEmpty(res.Id) || !res.Id.Equals(operationId))
                {
                    log.LogWarning($"Unexpected responce in responce queue! {res.Id}.");
                }
            }
            while (String.IsNullOrEmpty(res.Id) || !res.Id.Equals(operationId));

            stopwatch.Stop();
            log.LogInformation($"Request processing took {stopwatch.Elapsed:c}. ");

            if (res.StatusCode == HttpStatusCode.InternalServerError)
            {
                log.LogWarning($"Received error from bus {requestQueue}: {res.Body}");
                log.LogWarning($"Request data: {postData}");
                throw new Exception($"Error: {requestQueue} {res.Body}");
            }

            // Ediscovery delay to prevent flooding MS api by MS suggestion 10th of seconds
            if (RequestType.Contains("ProcessComplianceCasePolicy"))
            {
                Thread.Sleep(options.BusEdiscoveryRequestsDelayMins * 10 * 1000);
            }

            return res;
        }

        public async Task SendResetRequestThroughBus()
        {
            string connectionString = this.options.ComplianceSbConnectionString;
            string requestQueue = "ResetApp";

            var client = new ServiceBusClient(connectionString);
            var sender = client.CreateSender(requestQueue);

            await sender.SendMessageAsync(new ServiceBusMessage("Reset"));
            log.LogInformation($"Reset powershell app command sent.");
        }
        private async Task<HttpWebResponse> RequestPostAsync(string url, string postData = "")
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "POST";
            request.Timeout = 230 * 1000;
            request.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);

            if (!string.IsNullOrWhiteSpace(postData))
            {
                byte[] postBytes = new ASCIIEncoding().GetBytes(postData);
                var postStream = request.GetRequestStream();
                postStream.Write(postBytes, 0, postBytes.Length);
                postStream.Flush();
                postStream.Close();
            }
            else
            {
                request.ContentLength = 0;
            }


            var res = (HttpWebResponse)await request.GetResponseAsync();
            return res;
        }
    }
}
