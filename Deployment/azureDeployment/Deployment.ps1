#Requires -RunAsAdministrator

Param( 
    [Parameter(Mandatory = $true)]
    [string] $SubscriptionId,
    [Parameter(Mandatory = $true)]
    [string] $ResourceGroupName,
    [Parameter(Mandatory = $false)]
    [Switch] $SQLcreation,
    [Parameter(Mandatory = $false)]
    [Switch] $StorageAccountCreation,
    [Parameter(Mandatory = $false)]
    [Switch] $AppInsightsCreation,
    [Parameter(Mandatory = $false)]
    [Switch] $AppServicePlanCreation,
    [Parameter(Mandatory = $false)]
    [Switch] $MainFunctionAppCreation,
    [Parameter(Mandatory = $false)]
    [Switch] $SecondaryFunctionAppCreation,
    [Parameter(Mandatory = $false)]
    [Switch] $ComplianceFunctionAppCreation,
    [Parameter(Mandatory = $false)]
    [Switch] $KeyVaultCreation,
    [Parameter(Mandatory = $false)]
    [Switch] $MainFunctionAppConfiguration,
    [Parameter(Mandatory = $false)]
    [Switch] $SecondaryFunctionAppConfiguration,
    [Parameter(Mandatory = $false)]
    [Switch] $ComplianceFunctionAppConfiguration,
    [Parameter(Mandatory = $false)]
    [Switch] $MainFunctionAppDeployment,
    [Parameter(Mandatory = $false)]
    [Switch] $SecondaryFunctionAppDeployment,
    [Parameter(Mandatory = $false)]
    [Switch] $ComplianceFunctionAppDeployment,
    [Parameter(Mandatory = $false)]
    [Switch] $MainFunctionCertificateUpload,
    [Parameter(Mandatory = $false)]
    [Switch] $SecondaryFunctionCertificateUpload,
    [Parameter(Mandatory = $false)]
    [Switch] $DeployArmLogicApp,
    [Parameter(Mandatory = $false)]
    [string] $ParametersJSONFilePath
)

$ErrorActionPreference = "Stop"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$scriptPath = Split-Path -Parent -Path $MyInvocation.MyCommand.Definition

#Import scripts
. "$(Resolve-Path ($scriptPath+"\Common.ps1"))"
. "$(Resolve-Path ($scriptPath+"\AzureSql.ps1"))"
. "$(Resolve-Path ($scriptPath+"\AzureFunctionApp.ps1"))"
. "$(Resolve-Path ($scriptPath+"\AzureWebApp.ps1"))"
. "$(Resolve-Path ($scriptPath+"\AzureKeyVault.ps1"))"
. "$(Resolve-Path ($scriptPath+"\AzureAdditionalResources.ps1"))"

#Constants
$global:COMPLIANCEADMINLOGINVAULTNAME = "compliance-admin-login"
$global:COMPLIANCEADMINLOGINPASSWORDVAULTNAME = "compliance-admin-password"
$global:NOTIFICATIONLOGINVAULTNAME = "notification-account-login"
$global:NOTIFICATIONLOGINPASSWORDVAULTNAME = "notification-account-password"

if ($MainFunctionAppDeployment) {
    $global:MAINFUNCTIONAPPZIPPATH = Resolve-Path ($scriptPath + "\publish\mainBuild.zip")
}
if ($SecondaryFunctionAppDeployment) {
    $global:SECFUNCTIONAPPZIPPATH = Resolve-Path ($scriptPath + "\publish\secBuild.zip")
}

if ($ComplianceFunctionAppDeployment) {
    $global:COMPLIANCEFUNCTIONAPPZIPPATH = Resolve-Path ($scriptPath + "\publish\complianceBuild.zip")
}

$global:SQLSERVERDEPLOYMENTFIREWALLRULENAME = "LH-Automatic-Deployment"
$global:SQLDATABASECREATIONSCRIPTPATH = Resolve-Path ($scriptPath + "\sql\TablesCreation.sql")

#--------------------------------------------------------------------------------------------------------------
WriteMessage -MessageText "Deployment script (Diageo Legal Hold solution) started..."
Write-Host "-----------------------------------------------------------"
Write-host

WriteMessage -MessageText "PowerShell modules validation started..."
#Module validation
if ($PSVersionTable.PSEdition -eq 'Desktop' -and (Get-Module -Name AzureRM -ListAvailable)) {
    WriteWarning -MessageText  ('Az module not installed. Having both the AzureRM and ' +
        'Az modules installed at the same time is not supported.')   
    StopWithWarning -MessageText "Script cancelled due to conflicts in modules!"
}

EnsureModule -Name "Az" -QueryModule "Az.*"
EnsureModule -Name "SqlServer"
WriteMessage -MessageText "PowerShell modules validation done!"
Write-Host "-----------------------------------------------------------"
Write-host

#--------------------------------------------------------------------------------------------------------------

#Azure Service connection
WriteMessage "Connect to Azure"
$acc = Connect-AzAccount -Subscription $SubscriptionId
if ($null -eq $acc) {
    StopWithWarning -MessageText "Script was not connected to Azure Portal. Script will be cancelled!"
}
Write-Host "-----------------------------------------------------------"
Write-host
    
#--------------------------------------------------------------------------------------------------------------

#Steps for configuration
WriteMessage -MessageText "Script requested steps:"
if ($SQLcreation) {
    Write-Host " - Azure SQL server and database creation. Legal Hold SQL database structure provisioning." -ForegroundColor DarkYellow
}
if ($StorageAccountCreation) {
    Write-Host " - Azure Storage Account creation." -ForegroundColor DarkYellow
}
if ($AppInsightsCreation) {
    Write-Host " - Azure Application Insights creation." -ForegroundColor DarkYellow
}
if ($AppServicePlanCreation) {
    Write-Host " - Azure App Service Plan creation."-ForegroundColor DarkYellow
}
if ($MainFunctionAppCreation) {
    Write-Host " - Azure Function App (Main .Net Core) creation."-ForegroundColor DarkYellow
}
if ($SecondaryFunctionAppCreation) {
    Write-Host " - Azure Function App (Secondary .Net Core) creation."-ForegroundColor DarkYellow
}
if ($ComplianceFunctionAppCreation) {
    Write-Host " - Azure Function App (Compliance PowerShell) creation."-ForegroundColor DarkYellow
}
if ($KeyVaultCreation) {
    Write-Host " - Azure Key Vault creation."-ForegroundColor DarkYellow
}
if ($MainFunctionCertificateUpload) {
    Write-Host " - SSL certificate upload for  Azure Function App (Main .Net Core)." -ForegroundColor DarkYellow
}
if ($MainFunctionAppConfiguration) {
    Write-Host " - Azure Function App configuration (Main .Net Core) - App settings, Legal Hold database connection string." -ForegroundColor DarkYellow
}
if ($ComplianceFunctionAppConfiguration) {
    Write-Host " - Azure Function App configuration (Compliance PowerShell) - App settings"-ForegroundColor DarkYellow
}
if ($MainFunctionAppDeployment) {
    Write-Host " - Azure Function App code deployment (Main .Net Core) - zip deployment of Function app build" -ForegroundColor DarkYellow
}
if ($ComplianceFunctionAppDeployment) {
    Write-Host " - Azure Function App code deployment (Compliance PowerShell) - zip deployment of Function app build" -ForegroundColor DarkYellow
}
if ($DeployArmLogicApp) {
    Write-Host " - Azure Logic App deployment" -ForegroundColor DarkYellow
}

Write-Host "-----------------------------------------------------------"
Write-host

#Resource group loading
$resourceGroup = Get-AzResourceGroup -Name $ResourceGroupName -ErrorAction SilentlyContinue

if ($null -eq $resourceGroup) {
    WriteWarning -MessageText "Azure Resource Group '$($ResourceGroupName)' not found!"
    $decision = ShowPrompt -PromptText "Do you want to create resource group with this name?"
    if ($true -eq $decision) {
        WriteMessage -MessageText "Resource group requires location"   
        ShowSupportedLocations
        $locationName = RequestParameter -Message "Write one of available locations"
        $resourceGroup = New-AzResourceGroup -Name $ResourceGroupName -Location $locationName
    }
    else {        
        StopWithWarning -MessageText "Resource group '$($ResourceGroupName)' was not resolved. Script will be cancelled!"
    }

    Write-Host "-----------------------------------------------------------"
    Write-host
}

#--------------------------------------------------------------------------------------------------------------

#--------------------------------------------------------------------------------------------------------------

#Parameters list
$global:AzureSqlServerName = $null           
$global:AzureSqlDatabaseName = $null
$global:AzureSqlAdminLogin = $null
$global:AzureSqlAdminPassword = $null
$global:AppServicePlanName = $null
$global:StorageAccountName = $null
$global:AppInsightsName = $null

$global:MainFunctionAppName = $null
$global:SecondaryFunctionAppName = $null
$global:ComplianceFunctionAppName = $null

$global:KeyVaultName = $null 

$global:ComplianceAdminLoginVaultValue = $null            
$global:ComplianceAdminPasswordVaultValue = $null
$global:NotificationLoginVaultValue = $null            
$global:NotificationPasswordVaultValue = $null

$global:SharedMaibox = $null
$global:NotificationGroupId = $null

$global:MailFrom = $null
$global:MailAttachmentName = $null

$global:AppId = $null
$global:TenantId = $null
$global:SharePointAdminUrl = $null
$global:SharePointRootUrl = $null
$global:OneDriveRootUrl = $null

$global:ComplianceCaseUserMembers = $null

$global:CertificateThumbprint = $null
$global:CertificateFilePath = $null
$global:CertificatePassword = $null

$global:LogicAppName = $null
$global:LogicAppTargetAzureFunctionId = $null

$global:ReportingSiteUrl = $null

$global:ComplianceSbConnectionString = $null
$global:ResetAppAfter = 50
$global:BusResponceTimeoutMins = 140
$global:M365AdvancedAuditingServicePlan = "2f442157-a11c-46b9-ae5b-6e39ff4e5849"
$global:ExchangeEnterpriseServicePlan = "efb87545-963c-4e0d-99df-69c6916d9eb0"


#--------------------------------------------------------------------------------------------------------------

#Parameters configuration
#Try to parse from parameter JSON file
if ($ParametersJSONFilePath) {
    WriteMessage "Load parameters from file $($ParametersJSONFilePath)"
    try {
        $paramsObject = Get-Content -Raw -Path $ParametersJSONFilePath -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop
        $global:AzureSqlServerName = $paramsObject.AzureSqlServerName.value        
        $global:AzureSqlDatabaseName = $paramsObject.AzureSqlDatabaseName.value
        $global:AzureSqlAdminLogin = $paramsObject.AzureSqlAdminLogin.value
        $global:AzureSqlAdminPassword = $paramsObject.AzureSqlAdminPassword.value
        $global:AppServicePlanName = $paramsObject.AppServicePlanName.value
        $global:StorageAccountName = $paramsObject.storageAccountName.value
        $global:AppInsightsName = $paramsObject.appInsightsName.value

        $global:MainFunctionAppName = $paramsObject.mainFunctionAppName.value
        $global:SecondaryFunctionAppName = $paramsObject.secondaryFunctionAppName.value
        $global:ComplianceFunctionAppName = $paramsObject.complianceFunctionAppName.value

        $global:KeyVaultName = $paramsObject.keyVaultName.value

        $global:ComplianceAdminLoginVaultValue = $paramsObject.complianceAdminLoginVaultValue.value
        $global:ComplianceAdminPasswordVaultValue = $paramsObject.complianceAdminPasswordVaultValue.value

        $global:NotificationLoginVaultValue = $paramsObject.notificationLoginVaultValue.value
        $global:NotificationPasswordVaultValue = $paramsObject.notificationPasswordVaultValue.value
        $global:SharedMaibox = $paramsObject.sharedMaibox.value
        $global:NotificationGroupId = $paramsObject.notificationGroupId.value

        $global:MailFrom = $paramsObject.mailFrom.value
        $global:MailAttachmentName = $paramsObject.mailAttachmentName.value

        $global:AppId = $paramsObject.appId.value
        $global:TenantId = $paramsObject.tenantId.value
        $global:SharePointAdminUrl = $paramsObject.sharePointAdminUrl.value
        $global:SharePointRootUrl = $paramsObject.sharePointRootUrl.value
        $global:OneDriveRootUrl = $paramsObject.oneDriveRootUrl.value      

        $global:ComplianceCaseUserMembers = $paramsObject.complianceCaseUserMembers.value
        

        $global:CertificateThumbprint = $paramsObject.certificateThumbprint.value
        $global:CertificateFilePath = $paramsObject.certificateFilePath.value
        $global:CertificatePassword = $paramsObject.certificatePassword.value   

        $global:LogicAppName = $paramsObject.logicAppName.value
        $global:LogicAppTargetAzureFunctionId = $paramsObject.logicAppTargetAzureFunctionId.value   

        $global:ReportingSiteUrl = $paramsObject.reportingSiteUrl.value
    }
    catch {
        StopWitError -ErrorText "Can't load parameters from file '$($ParametersJSONFilePath)'"
    }

    Write-Host "-----------------------------------------------------------"
    Write-host
}

#--------------------------------------------------------------------------------------------------------------

#Parameters input functions
function EnsureSqlParameters {
    param (
        [Parameter(Mandatory = $false)]
        [Switch] $Force
    )  

    if ($SQLcreation -or $MainFunctionAppConfiguration -or $SecondaryFunctionAppConfiguration) { 
        if ($null -eq $global:AzureSqlServerName -or $Force) {  
            WriteMessage -MessageText "Name for Azure SQL server creation."        
            WriteWarning -MessageText "Name rules: length - 1-128 symbols. Can't use:<>*%&:\/? Can't end with period or space."
            $global:AzureSqlServerName = RequestParameter -Message "Provide value"
            Write-Host
        }
    
        if ($null -eq $global:AzureSqlDatabaseName -or $Force) {        
            WriteMessage -MessageText "Name for Azure SQL database creation."  
            WriteWarning -MessageText "Name rules: length - 1-128 symbols. Can't use:<>*%&:\/? Can't end with period or space."
            $global:AzureSqlDatabaseName = RequestParameter -Message "Provide value"
            Write-Host
        }
    
        if ($null -eq $global:AzureSqlAdminLogin -or $Force) {        
            WriteMessage -MessageText "Azure SQL server administrator login."
            WriteWarning -MessageText "Your login name must not contain a SQL Identifier or a typical system name (like admin, administrator, sa, root, dbmanager, loginmanager, etc.) or a built-in database user or role (like dbo, guest, public, etc.)"
            WriteWarning -MessageText "Your login name must not include non-alphanumeric characters"
            $global:AzureSqlAdminLogin = RequestParameter -Message "Provide value"
            Write-Host
        }    
    
        if ($null -eq $global:AzureSqlAdminPassword -or $Force) {        
            WriteMessage -MessageText "Azure SQL server administrator password."
            WriteWarning -MessageText "Your password must be at least 8 characters in length."
            WriteWarning -MessageText "Your password must contain characters from three of the following categories: English uppercase letters, English lowercase letters, numbers (0-9), and non-alphanumeric characters (!, $, #, %, etc.)."
            WriteWarning -MessageText "Your password cannot contain all or part of the login name. Part of a login name is defined as three or more consecutive alphanumeric characters."       
            $global:AzureSqlAdminPassword = RequestParameter -Message "Provide value"
            Write-Host
        }       
    }
}
function EnsureMainFunctionAppName {
    param (
        [Parameter(Mandatory = $false)]
        [Switch] $Force
    )  

    if ($MainFunctionAppCreation -or $MainFunctionAppConfiguration -or $MainFunctionCertificateUpload -or $MainFunctionAppDeployment) {  
        if ($null -eq $global:MainFunctionAppName -or $Force) {          
            WriteMessage -MessageText "Name for Azure Function app (Main .Net Core) creation/configuration."    
            WriteWarning -MessageText "Name rules: length - 2-60 symbols. Contains alphanumerics and hyphens only. Can't start or end with hyphen."
            $global:MainFunctionAppName = RequestParameter -Message "Provide value"
            Write-Host
        }
    }  
}

function EnsureSecondaryFunctionAppName {
    param (
        [Parameter(Mandatory = $false)]
        [Switch] $Force
    )  

    if ($SecondaryFunctionAppCreation -or $SecondaryFunctionAppConfiguration -or $SecondaryFunctionCertificateUpload -or $SecondaryFunctionAppDeployment) {  
        if ($null -eq $global:SecondaryFunctionAppName -or $Force) {          
            WriteMessage -MessageText "Name for Azure Function app (Secondary .Net Core) creation/configuration."    
            WriteWarning -MessageText "Name rules: length - 2-60 symbols. Contains alphanumerics and hyphens only. Can't start or end with hyphen."
            $global:SecondaryFunctionAppName = RequestParameter -Message "Provide value"
            Write-Host
        }
    }  
}

function EnsureComplianceFunctionAppName {
    param (
        [Parameter(Mandatory = $false)]
        [Switch] $Force
    )  

    if ($ComplianceFunctionAppCreation -or $ComplianceFunctionAppConfiguration -or $KeyVaultCreation -or $ComplianceFunctionAppDeployment -or $MainFunctionAppConfiguration) {  
        if ($null -eq $global:ComplianceFunctionAppName -or $Force) {          
            WriteMessage -MessageText "Name for Azure Function app  (Compliance PowerShell) creation/configuration"    
            WriteWarning -MessageText "Name rules: length - 2-60 symbols. Contains alphanumerics and hyphens only. Can't start or end with hyphen."
            $global:ComplianceFunctionAppName = RequestParameter -Message "Provide value"
            Write-Host
        }
    } 
}
function EnsureStorageAccountParams {
    param (
        [Parameter(Mandatory = $false)]
        [Switch] $Force
    )  

    if ($StorageAccountCreation -or $MainFunctionAppConfiguration -or $MainFunctionAppCreation -or $ComplianceFunctionAppCreation -or $SecondaryFunctionAppCreation -or $SecondaryFunctionAppConfiguration) {  
        if ($null -eq $global:StorageAccountName -or $Force) {          
            WriteMessage -MessageText "Name for Azure Storage account creation."
            WriteWarning -MessageText "Name rules: length - 3-24 symbols. Lowercase letters and numbers only."     
            $global:StorageAccountName = RequestParameter -Message "Provide value"
            Write-Host
        }   
    }    
}
function EnsureAppServicePlanParams {
    param (
        [Parameter(Mandatory = $false)]
        [Switch] $Force
    )  
    if ($AppServicePlanCreation -or $MainFunctionAppCreation -or $ComplianceFunctionAppCreation -or $SecondaryFunctionAppCreation) {  
        if ($null -eq $global:AppServicePlanName -or $Force) {          
            WriteMessage -MessageText "Name for Azure App Service Plan creation." 
            WriteWarning -MessageText "Name rules: length - 1-40 symbols. Contains alphanumerics and hyphens only."   
            $global:AppServicePlanName = RequestParameter -Message "Provide value"
            Write-Host
        }   
    }    
}
function EnsureAppInsightsParams {
    param (
        [Parameter(Mandatory = $false)]
        [Switch] $Force
    )  
    if ($AppServicePlanCreation -or $MainFunctionAppCreation -or $ComplianceFunctionAppCreation -or $SecondaryFunctionAppCreation) { 
        if ($null -eq $global:AppInsightsName -or $Force) {          
            WriteMessage -MessageText "Name for Azure Application Insights creation."    
            WriteWarning -MessageText "The name must contain between 1 to 255 characters inclusive. The name only allows alphanumeric characters, periods, underscores, hyphens and parenthesis and cannot end in a period."
            WriteWarning -MessageText "The name must be unique in the current resource group."
            $global:AppInsightsName = RequestParameter -Message "Provide value"
            Write-Host
        }    
    }      
}
function EnsureKeyVaultName {
    param (
        [Parameter(Mandatory = $false)]
        [Switch] $Force
    )  

    if ($KeyVaultCreation -or $MainFunctionAppConfiguration -or $SecondaryFunctionAppConfiguration -or $ComplianceFunctionAppConfiguration) {  
        if ($null -eq $global:KeyVaultName -or $Force) {          
            WriteMessage -MessageText "Name for Azure Key Vault creation."    
            WriteWarning -MessageText "Vault name must only contain alphanumeric characters and dashes and cannot start with a number."
            WriteWarning -MessageText "Vault name must be between 3-24 alphanumeric characters."
            WriteWarning -MessageText "The name must begin with a letter, end with a letter or digit, and not contain consecutive hyphens."
            $global:KeyVaultName = RequestParameter -Message "Provide value"
            Write-Host
        }
    }
}
function EnsureKeyVaultParams {
    param (
        [Parameter(Mandatory = $false)]
        [Switch] $Force
    )  
    if ($KeyVaultCreation) {  
        if ($null -eq $global:ComplianceAdminLoginVaultValue -or $Force) {          
            WriteMessage -MessageText "Legal Hold compliance admin login (login of technical account for Advanced eDiscovery management)."    
            WriteMessage -MessageText "Will be used for Key Vault Secret creation."    
            $global:ComplianceAdminLoginVaultValue = RequestParameter -Message "Provide value"
            Write-Host
        }
        
        if ($null -eq $global:ComplianceAdminPasswordVaultValue -or $Force) {          
            WriteMessage -MessageText "Legal Hold compliance admin password (password of technical account for Advanced eDiscovery management)"    
            WriteMessage -MessageText "Will be used for Key Vault Secret creation."    
            $global:ComplianceAdminPasswordVaultValue = RequestParameter -Message "Provide value"
            Write-Host
        }

        if ($null -eq $global:NotificationLoginVaultValue -or $Force) {          
            WriteMessage -MessageText "Legal Hold notification account login (login of technical account for sending error notification)"    
            WriteMessage -MessageText "Will be used for Key Vault Secret creation."    
            $global:NotificationLoginVaultValue = RequestParameter -Message "Provide value"
            Write-Host
        }

        if ($null -eq $global:NotificationPasswordVaultValue -or $Force) {          
            WriteMessage -MessageText "Legal Hold notification password (password of technical account for sending error notification)"    
            WriteMessage -MessageText "Will be used for Key Vault Secret creation."    
            $global:NotificationPasswordVaultValue = RequestParameter -Message "Provide value"
            Write-Host
        }
    }     
}
function EnsureFunctionAppCertificateParams {
    param (
        [Parameter(Mandatory = $false)]
        [Switch] $Force
    ) 
        
    if ($MainFunctionCertificateUpload -or $SecondaryFunctionCertificateUpload) {      
        if ($null -eq $global:CertificateFilePath -or $Force) {          
            WriteMessage -MessageText "Path to certificate (.PFX) file."   
            WriteMessage -MessageText "Sample: C:\Certificates\sample.pfx"  
            $global:CertificateFilePath = RequestParameter -Message "Provide value"
            Write-Host
        }

        if ($null -eq $global:CertificatePassword -or $Force) {          
            WriteMessage -MessageText "The certificate (.PFX) password."    
            $global:CertificatePassword = RequestParameter -Message "Provide value"
            Write-Host
        }   
    }
}
function EnsureFunctionAppConfigurationParams {
    param (
        [Parameter(Mandatory = $false)]
        [Switch] $Force
    ) 
   
    if ($MainFunctionAppConfiguration) {
        
        if ($null -eq $global:SharePointAdminUrl -or $Force) {          
            WriteMessage -MessageText "SharePoint Tenant admin site url."  
            WriteMessage -MessageText "Sample:https://xxxxxxxxx-admin.sharepoint.com."   
            $global:SharePointAdminUrl = RequestParameter -Message "Provide value"
            Write-Host
        }
    
        if ($null -eq $global:SharePointRootUrl -or $Force) {          
            WriteMessage -MessageText "SharePoint root site collection url. "    
            WriteMessage -MessageText "Sample:https://xxxxxxxxx.sharepoint.com"   
            $global:SharePointRootUrl = RequestParameter -Message "Provide value"
            Write-Host
        }

        if ($null -eq $global:OneDriveRootUrl -or $Force) {          
            WriteMessage -MessageText "OneDrive root site url."    
            WriteMessage -MessageText "Sample:https://xxxxxxxxx-my.sharepoint.com"   
            $global:OneDriveRootUrl = RequestParameter -Message "Provide value"
            Write-Host
        }

        if ($null -eq $global:ComplianceCaseUserMembers -or $Force) {          
            WriteMessage -MessageText "(Optional) List of user principal names for access assignment to compliance cases."    
            WriteMessage -MessageText "Template: user1@contoso.onmicrosoft.com; user2@contoso.onmicrosoft.com"    
            $global:ComplianceCaseUserMembers = RequestParameter -Message "Provide value" -Optional
            Write-Host
        }

        if ($null -eq $global:MailFrom -or $Force) {          
            WriteMessage -MessageText "Mail account to receive control emails from (used for filtering). Sample: legal-hold-notification@test.com."    
            $global:MailFrom = RequestParameter -Message "Provide value" -Optional
            Write-Host
        }

        if ($null -eq $global:MailAttachmentName -or $Force) {          
            WriteMessage -MessageText "Name for file attachment in control email (used for filtering). Sample: users.csv."    
            $global:MailAttachmentName = RequestParameter -Message "Provide value"
            Write-Host
        }
        
    }

    if ($MainFunctionAppConfiguration -or $SecondaryFunctionAppConfiguration) {
        if ($null -eq $global:AppId -or $Force) {          
            WriteMessage -MessageText "Azure AD App Id (Application (client) ID)."    
            WriteMessage -MessageText "Guid value."   
            $global:AppId = RequestParameter -Message "Provide value"
            Write-Host
        }
    
        if ($null -eq $global:TenantId -or $Force) {          
            WriteMessage -MessageText "Directory (tenant) ID." 
            WriteMessage -MessageText "Guid value."      
            $global:TenantId = RequestParameter -Message "Provide value"
            Write-Host
        }

        if ($null -eq $global:CertificateThumbprint -or $Force) {          
            WriteMessage -MessageText "Thumbprint of certificate for Azure Function app and Azure AD App."  
            WriteMessage -MessageText "Guid value. Sample: 73ed9a544f480546e70856f6b2a136fe02c4e9b4"    
            $global:CertificateThumbprint = RequestParameter -Message "Provide value"
            Write-Host
        }
        
        if ($null -eq $global:NotificationGroupId -or $Force) {          
            WriteMessage -MessageText "ID of Azure Ad group for sending notifications (members of group will be recipients)."
            $global:NotificationGroupId = RequestParameter -Message "Provide value"
            Write-Host
        }

        if ($null -eq $global:SharedMaibox -or $Force) {          
            WriteMessage -MessageText "Shared mailbox for sending notifications. Sample: legal-hold-notification@test.com."    
            WriteMessage -MessageText "Template: user1@contoso.onmicrosoft.com; user2@contoso.onmicrosoft.com"    
            $global:SharedMaibox = RequestParameter -Message "Provide value" -Optional
            Write-Host
        }
    }

    if ($SecondaryFunctionAppConfiguration) {
        if ($null -eq $global:ReportingSiteUrl -or $Force) {          
            WriteMessage -MessageText "Absolute Reporting Sharepoint Site url"                
            $global:ReportingSiteUrl = RequestParameter -Message "Provide value" -Optional
            Write-Host
        }
    }
}


function EnsureArmLogicAppParams {
    param (
        [Parameter(Mandatory = $false)]
        [Switch] $Force
    ) 

    if ($DeployArmLogicApp) {      
        if ($null -eq $global:LogicAppName -or $Force) {          
            WriteMessage -MessageText "Logic app name."   
            $global:LogicAppName = RequestParameter -Message "Provide value"
            Write-Host
        }

        if ($null -eq $global:LogicAppTargetAzureFunctionId -or $Force) {          
            WriteMessage -MessageText "Target function id for logic app."    
            $global:LogicAppTargetAzureFunctionId = RequestParameter -Message "Provide value"
            Write-Host
        }   
    }
}

#--------------------------------------------------------------------------------------------------------------

#Ensure parameters
WriteMessage -MessageText "Required parameters setup/validation started..."

EnsureSqlParameters
EnsureStorageAccountParams
EnsureAppInsightsParams
EnsureAppServicePlanParams
EnsureMainFunctionAppName
EnsureSecondaryFunctionAppName
EnsureComplianceFunctionAppName
EnsureKeyVaultName
EnsureKeyVaultParams
EnsureFunctionAppConfigurationParams
EnsureFunctionAppCertificateParams
EnsureArmLogicAppParams

WriteMessage -MessageText "Required parameters setup/validation done..."
Write-Host "-----------------------------------------------------------"
Write-host

#--------------------------------------------------------------------------------------------------------------

#Azure SQL server/sql database deployment
if ($SQLcreation) {
    $sqlStatus = $false
    do {
        
        $sqlStatus = TryCreateSqlServerAndDatabaseByTemplate `
            -ResourceGroupName $ResourceGroupName `
            -SqlServerAdminLogin $global:AzureSqlAdminLogin `
            -SqlDatabaseName $global:AzureSqlDatabaseName `
            -SqlServerAdminPassword $global:AzureSqlAdminPassword `
            -SqlServerName $global:AzureSqlServerName  

        if ($false -eq $sqlStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup Azure Sql Server/Database parameters manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {
                EnsureSqlParameters -Force
            }
            else {
                StopWithWarning -MessageText "Azure Sql Server/Database creation was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)
     
    if ($sqlStatus) {
        
        Write-Host "-----------------------------------------------------------"
        Write-host

        #Script and query must work stable, otherwise some problem in script
        $scriptStatus = TryRunSQLScript `
            -ResourceGroupName $ResourceGroupName `
            -SqlServerAdminLogin $global:AzureSqlAdminLogin `
            -SqlDatabaseName $global:AzureSqlDatabaseName `
            -SqlServerAdminPassword $global:AzureSqlAdminPassword `
            -SqlServerName $global:AzureSqlServerName `
            -SqlServerFirewallRuleName $global:SQLSERVERDEPLOYMENTFIREWALLRULENAME `
            -ScriptPath $global:SQLDATABASECREATIONSCRIPTPATH   
        if ($false -eq $scriptStatus) {
            StopWithWarning -MessageText "Azure Sql Database structure provisioning (by SQL script) was failed! Script will be aborted!"
        }
    }

    Write-Host "-----------------------------------------------------------"
    Write-host
}

#--------------------------------------------------------------------------------------------------------------

#Storage Account Creation


if ($StorageAccountCreation) {  
    do {
        $storageAccountStatus = TryCreateStorageAccountByTemplate `
            -StorageAccountName $global:StorageAccountName `
            -ResourceGroupName $ResourceGroupName          

        if ($false -eq $storageAccountStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup Azure Storage Account parameters manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {
                EnsureStorageAccountParams -Force
            }
            else {
                StopWithWarning -MessageText "Azure Storage Account creation was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)   
    
    Write-Host "-----------------------------------------------------------"
    Write-host
}

if ($AppInsightsCreation) {  
    do {
        $appInsightsStatus = TryCreateAppInsightsByTemplate `
            -ApplicationInsightsName $global:AppInsightsName `
            -ResourceGroupName $ResourceGroupName          

        if ($false -eq $appInsightsStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup Azure Application insights parameters manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {
                EnsureAppInsightsParams -Force
            }
            else {
                StopWithWarning -MessageText "Azure Application insights creation was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)   
    
    Write-Host "-----------------------------------------------------------"
    Write-host
}

if ($AppServicePlanCreation) {  
    do {
        $appServicePlanStatus = TryCreateAppServicePlanByTemplate `
            -AppServicePlanName $global:AppServicePlanName `
            -ResourceGroupName $ResourceGroupName          

        if ($false -eq $appServicePlanStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup Azure App Service Plan parameters manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {
                EnsureAppServicePlanParams -Force
            }
            else {
                StopWithWarning -MessageText "Azure App Service Plan creation was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)   
    
    Write-Host "-----------------------------------------------------------"
    Write-host
}

#Main Function app creation 
if ($MainFunctionAppCreation) {  
    do {
        $mainFuncAppStatus = TryCreateMainFunctionAppByTemplate `
            -SubscriptionId $SubscriptionId `
            -StorageAccountName $global:StorageAccountName `
            -FunctionAppName $global:MainFunctionAppName `
            -AppServicePlanName $global:AppServicePlanName `
            -AppInsightsName $global:AppInsightsName `
            -ResourceGroupName $ResourceGroupName          

        if ($false -eq $mainFuncAppStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup Azure Function app (Main .Net Core) parameters manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {
                EnsureMainFunctionAppName -Force
                EnsureAppInsightsParams -Force
                EnsureAppServicePlanParams -Force
                EnsureStorageAccountParams -Force
            }
            else {
                StopWithWarning -MessageText "Azure Function app (Main .Net Core) creation was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)   
    
    Write-Host "-----------------------------------------------------------"
    Write-host
}

#Main Function app creation 
if ($SecondaryFunctionAppCreation) {  
    do {
        $secFuncAppStatus = TryCreateSecFunctionAppByTemplate `
            -SubscriptionId $SubscriptionId `
            -StorageAccountName $global:StorageAccountName `
            -FunctionAppName $global:SecondaryFunctionAppName `
            -AppServicePlanName $global:AppServicePlanName `
            -AppInsightsName $global:AppInsightsName `
            -ResourceGroupName $ResourceGroupName          

        if ($false -eq $secFuncAppStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup Azure Function app (Secondary .Net Core) parameters manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {
                EnsureSecondaryFunctionAppName -Force
                EnsureAppInsightsParams -Force
                EnsureAppServicePlanParams -Force
                EnsureStorageAccountParams -Force
            }
            else {
                StopWithWarning -MessageText "Azure Function app (Secondary .Net Core) creation was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)   
    
    Write-Host "-----------------------------------------------------------"
    Write-host
}

#Compliance function ap creation

if ($ComplianceFunctionAppCreation) {  
    do {
        $complianceFuncAppStatus = TryCreateComplianceFunctionAppByTemplate `
            -SubscriptionId $SubscriptionId `
            -StorageAccountName $global:StorageAccountName `
            -FunctionAppName $global:ComplianceFunctionAppName `
            -AppServicePlanName $global:AppServicePlanName `
            -AppInsightsName $global:AppInsightsName `
            -ResourceGroupName $ResourceGroupName          

        if ($false -eq $complianceFuncAppStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup Azure Function app (Compliance PowerShell) parameters manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {
                EnsureComplianceFunctionAppName -Force
                EnsureAppInsightsParams -Force
                EnsureAppServicePlanParams -Force
                EnsureStorageAccountParams -Force
            }
            else {
                StopWithWarning -MessageText "Azure Function app (Compliance PowerShell) creation was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)   
    
    Write-Host "-----------------------------------------------------------"
    Write-host
}

#--------------------------------------------------------------------------------------------------------------
#Azure Key Vault creation with permissions and secrets
if ($KeyVaultCreation) {  
    do {

        WriteMessage -MessageText "Load identities for Key Vault permissions assignment"

        WriteMessage -MessageText "Azure Function app (Compliance PowerShell) '$($global:ComplianceFunctionAppName)' identity loading..."
        $compliancefAppIdentity = $null
        $mainfAppIdentity = $null
        $secFAppIdentity = $null

        $cfApp = Get-AzWebApp -ResourceGroupName $ResourceGroupName -Name $global:ComplianceFunctionAppName -ErrorAction SilentlyContinue
        $compliancefAppIdentity = $cfApp.Identity.PrincipalId 
        if ($null -eq $compliancefAppIdentity) {
            WriteWarning -MessageText "Can't get identity of '$($global:ComplianceFunctionAppName)' Azure Function app (Compliance PowerShell) in '$($ResourceGroupName)' resource group".  
            $compliancefAppIdentity = RequestParameter -Message "Provide '$($global:ComplianceFunctionAppName)' Azure Function app (Compliance PowerShell) identity (Guid) value:"         
        }

        
        $mfApp = Get-AzWebApp -ResourceGroupName $ResourceGroupName -Name $global:MainFunctionAppName -ErrorAction SilentlyContinue
        $mainfAppIdentity = $mfApp.Identity.PrincipalId 
        if ($null -eq $mainfAppIdentity) {
            WriteWarning -MessageText "Can't get identity of '$($global:MainFunctionAppName)' Azure Function app (Main .Net Core) in '$($ResourceGroupName)' resource group".  
            $mainfAppIdentity = RequestParameter -Message "Provide '$($global:MainFunctionAppName)' Azure Function app (Main .Net Core) identity (Guid) value:"         
        }

        $sfApp = Get-AzWebApp -ResourceGroupName $ResourceGroupName -Name $global:SecondaryFunctionAppName -ErrorAction SilentlyContinue
        $secfAppIdentity = $sfApp.Identity.PrincipalId 
        if ($null -eq $secfAppIdentity) {
            WriteWarning -MessageText "Can't get identity of '$($global:SecondaryFunctionAppName)' Azure Function app (Secondary .Net Core) in '$($ResourceGroupName)' resource group".  
            $secfAppIdentity = RequestParameter -Message "Provide '$($global:SecondaryFunctionAppName)' Azure Function app (Secondary .Net Core) identity (Guid) value:"         
        }


        WriteMessage -MessageText "Azure Function app  identities loaded - $($fAppIdentity)"

        WriteMessage -MessageText "Owner (your) identity loading..."
        $ownerIdentity = (Get-AzADUser -UserPrincipalName $acc.Context.Account.Id).Id
        WriteMessage -MessageText "Owner (your) identity loaded - $($ownerIdentity)"

        $keyVaultStatus = TryCreateKeyVaultByTemplate `
            -ResourceGroupName $ResourceGroupName `
            -KeyVaultName $global:KeyVaultName `
            -MainFunctionAppIdentity $mainfAppIdentity `
            -SecFunctionAppIdentity $secfAppIdentity `
            -ComplianceFunctionAppIdentity $compliancefAppIdentity `
            -OwnerUserIdentity $ownerIdentity `
            -ComplianceAdminLoginPasswordVaultName $global:COMPLIANCEADMINLOGINPASSWORDVAULTNAME `
            -ComplianceAdminLoginPasswordVaultValue $global:ComplianceAdminPasswordVaultValue `
            -ComplianceAdminLoginVaultName $global:COMPLIANCEADMINLOGINVAULTNAME `
            -ComplianceAdminLoginVaultValue $global:ComplianceAdminLoginVaultValue `
            -NotificationLoginPasswordVaultName $global:NOTIFICATIONLOGINPASSWORDVAULTNAME `
            -NotificationLoginPasswordVaultValue $global:NotificationPasswordVaultValue `
            -NotificationLoginVaultName $global:NOTIFICATIONLOGINVAULTNAME `
            -NotificationLoginVaultValue $global:NotificationLoginVaultValue 

        if ($false -eq $keyVaultStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup Azure Key Vault parameters manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {
                EnsureMainFunctionAppName -Force
                EnsureSecondaryFunctionAppName -Force
                EnsureComplianceFunctionAppName -Force
                EnsureKeyVaultName -Force
                EnsureKeyVaultCreationParams -Force
            }
            else {
                StopWithWarning -MessageText "Azure Key Vault creation was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)   
    
    Write-Host "-----------------------------------------------------------"
    Write-host
}

#--------------------------------------------------------------------------------------------------------------

#function app certificate uploading (Main function app)

if ($MainFunctionCertificateUpload) {
    do {
        $certificateStatus = TryUploadCertificate `
            -ResourceGroupName $ResourceGroupName `
            -WebAppName $global:MainFunctionAppName `
            -CertificateFilePath $global:CertificateFilePath `
            -CertificatePassword $global:CertificatePassword        

        if ($false -eq $certificateStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup  SSL (.PFX) certificate uploading paramters for Azure Function app (Main .Net Core) manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {
                EnsureMainFunctionAppName -Force
                EnsureCertificateParams -Force
            }
            else {
                StopWithWarning -MessageText "Azure Function app (Main .Net Core) certificate upload was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)   
    
    Write-Host "-----------------------------------------------------------"
    Write-host
}

if ($SecondaryFunctionCertificateUpload) {
    do {
        $certificateStatus = TryUploadCertificate `
            -ResourceGroupName $ResourceGroupName `
            -WebAppName $global:SecondaryFunctionAppName `
            -CertificateFilePath $global:CertificateFilePath `
            -CertificatePassword $global:CertificatePassword        

        if ($false -eq $certificateStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup  SSL (.PFX) certificate uploading paramters for Azure Function app (Secondary .Net Core) manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {
                EnsureSecondaryFunctionAppName -Force
                EnsureCertificateParams -Force
            }
            else {
                StopWithWarning -MessageText "Azure Function app (Secondary .Net Core) certificate upload was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)   
    
    Write-Host "-----------------------------------------------------------"
    Write-host
}

#--------------------------------------------------------------------------------------------------------------


#TODO:Make up to date
#Azure Function app (main) configuration
if ($MainFunctionAppConfiguration) {   
    do {
        WriteMessage -MessageText "Azure Function app (Main .Net Core) '$($global:MainFunctionAppName)' configuration started..."        

        WriteMessage -MessageText "Azure Key Vault '$($global:KeyVaultName)' secrets (for compliance admin account) loading..."

        $notifcationLoginVaultId = GetKeyVaultSecretIdentifier -KeyVaultName $global:KeyVaultName -SecretName $global:NOTIFICATIONLOGINVAULTNAME
        if ($null -eq $notifcationLoginVaultId) {
            WriteWarning -MessageText "Can't find Azure Key Vault secret by name '$($global:NOTIFICATIONLOGINVAULTNAME)' in Azure Key Vault '$($global:KeyVaultName)'"
            $notifcationLoginVaultId = RequestParameter -Message "Write Azure Key Vault '$($global:NOTIFICATIONLOGINVAULTNAME)' secret identifier manually"
        }
 
        $notifcationLoginPasswordVaultId = GetKeyVaultSecretIdentifier -KeyVaultName $global:KeyVaultName -SecretName $global:NOTIFICATIONLOGINPASSWORDVAULTNAME
        if ($null -eq $notifcationLoginPasswordVaultId) {
            WriteWarning -MessageText "Can't find Azure Key Vault secret by name '$($global:NOTIFICATIONLOGINPASSWORDVAULTNAME)' in Azure Key Vault '$($global:KeyVaultName)'"
            $notifcationLoginPasswordVaultId = RequestParameter -Message "Write Azure Key Vault '$($global:NOTIFICATIONLOGINPASSWORDVAULTNAME)' secret identifier directly"
        }

        $appSettings = @{}
        $appSettings["Graph:CertificateThumbprint"] = "$global:CertificateThumbprint"              
        $appSettings["Graph:TenantId"] = "$global:TenantId"
        $appSettings["Graph:AppId"] = "$global:AppId"    
        $appSettings["Graph:Scopes"] = "User.Read Mail.Send Mail.Send.Shared"   
        $appSettings["Graph:LoginName"] = "@Microsoft.KeyVault(SecretUri=$($notifcationLoginVaultId))"
        $appSettings["Graph:Password"] = "@Microsoft.KeyVault(SecretUri=$($notifcationLoginPasswordVaultId))"
        
        $appSettings["Notification:SharedMailbox"] = "$global:SharedMaibox"
        $appSettings["Notification:NotificationGroupId"] = "$global:NotificationGroupId"

        $appSettings["SP:AppId"] = "$global:AppId"
        $appSettings["SP:TenantId"] = "$global:TenantId"
        $appSettings["SP:CertificateThumbprint"] = "$global:CertificateThumbprint"
  
        $appSettings["UserSynchronization:Sender"] = "$global:MailFrom"
        $appSettings["UserSynchronization:MailAttachmentName"] = "$global:MailAttachmentName"

        $appSettings["FuncSettings:SharePointAdminUrl"] = "$global:SharePointAdminUrl"
        $appSettings["FuncSettings:SharePointRootUrl"] = "$global:SharePointRootUrl"
        $appSettings["FuncSettings:OneDriveRootUrl"] = "$global:OneDriveRootUrl"
    
        $appSettings["FuncSettings:StoredRequestsProcessingFunction"] = "0 0 0 * * *"

        $appSettings["Compliance:ComplianceAdminsGroup"] = "$global:ComplianceCaseUserMembers"

        $appSettings["Compliance:ComplianceSbConnectionString"] = "$global:ComplianceSbConnectionString"
        $appSettings["Compliance:ResetAppAfter"] = "$global:ResetAppAfter"
        $appSettings["Compliance:BusResponceTimeoutMins"] = "$global:BusResponceTimeoutMins"
        
        $appSettings["UserValidation:ExchangeEnterpriseServicePlan"] = "$global:ExchangeEnterpriseServicePlan"
        $appSettings["UserValidation:M365AdvancedAuditingServicePlan"] = "$global:M365AdvancedAuditingServicePlan"
        
        $appSettings["UserSynchronization:Sender"] = "$global:Sender"
        $appSettings["UserSynchronization:MailAttachmentName"] = "$global:MailAttachmentName"

        $appSettings["WEBSITE_LOAD_CERTIFICATES"] = "*"

        $appconnectionStrings = @{}
        $appconnectionStrings["LHConnectionString"] = @{Value = "Server=tcp:$($global:AzureSqlServerName ).database.windows.net,1433;Initial Catalog=$($global:AzureSqlDatabaseName);Persist Security Info=False;User ID=$($global:AzureSqlAdminLogin);Password=$($global:AzureSqlAdminPassword);MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"; Type = "SQLAZURE" }      

        $configurationStatus = TryConfigureWebApp `
            -ResourceGroupName $ResourceGroupName `
            -WebAppName $global:MainFunctionAppName `
            -AppSettings $appSettings `
            -ConnectionStrings $appconnectionStrings

        if ($false -eq $configurationStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup Azure Function App (Main .Net Core) configuration parameters manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {

                EnsureMainFunctionAppName -Force
                EnsureComplianceFunctionAppName -Force
                EnsureKeyVaultName -Force
                EnsureSqlParameters -Force
                EnsureFunctionAppConfigurationParams -Force
            }
            else {
                StopWithWarning -MessageText "Azure Function App (Main .Net Core) configuration was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)   
    
    Write-Host "-----------------------------------------------------------"
    Write-host
}
 
#Azure Function app (secondary) configuration
if ($SecondaryFunctionAppConfiguration) {   
    do {
        WriteMessage -MessageText "Azure Function app (Secondary .Net Core) '$($global:SecondaryFunctionAppName)' configuration started..."        

        WriteMessage -MessageText "Azure Key Vault '$($global:KeyVaultName)' secrets (for compliance admin account) loading..."

        $notifcationLoginVaultId = GetKeyVaultSecretIdentifier -KeyVaultName $global:KeyVaultName -SecretName $global:NOTIFICATIONLOGINVAULTNAME
        if ($null -eq $notifcationLoginVaultId) {
            WriteWarning -MessageText "Can't find Azure Key Vault secret by name '$($global:NOTIFICATIONLOGINVAULTNAME)' in Azure Key Vault '$($global:KeyVaultName)'"
            $notifcationLoginVaultId = RequestParameter -Message "Write Azure Key Vault '$($global:NOTIFICATIONLOGINVAULTNAME)' secret identifier manually"
        }
 
        $notifcationLoginPasswordVaultId = GetKeyVaultSecretIdentifier -KeyVaultName $global:KeyVaultName -SecretName $global:NOTIFICATIONLOGINPASSWORDVAULTNAME
        if ($null -eq $notifcationLoginPasswordVaultId) {
            WriteWarning -MessageText "Can't find Azure Key Vault secret by name '$($global:NOTIFICATIONLOGINPASSWORDVAULTNAME)' in Azure Key Vault '$($global:KeyVaultName)'"
            $notifcationLoginPasswordVaultId = RequestParameter -Message "Write Azure Key Vault '$($global:NOTIFICATIONLOGINPASSWORDVAULTNAME)' secret identifier directly"
        }
      
        $appSettings = @{}
        $appSettings["Graph:CertificateThumbprint"] = "$global:CertificateThumbprint"              
        $appSettings["Graph:TenantId"] = "$global:TenantId"
        $appSettings["Graph:AppId"] = "$global:AppId"    
        $appSettings["Graph:Scopes"] = "User.Read Mail.Send Mail.Send.Shared"   
        $appSettings["Graph:LoginName"] = "@Microsoft.KeyVault(SecretUri=$($notifcationLoginVaultId))"
        $appSettings["Graph:Password"] = "@Microsoft.KeyVault(SecretUri=$($notifcationLoginPasswordVaultId))"
        
        $appSettings["Notification:SharedMailbox"] = "$global:SharedMaibox"
        $appSettings["Notification:NotificationGroupId"] = "$global:NotificationGroupId"

        $appSettings["SP:AppId"] = "$global:AppId"
        $appSettings["SP:TenantId"] = "$global:TenantId"
        $appSettings["SP:CertificateThumbprint"] = "$global:CertificateThumbprint" 
        $appSettings["SP:TenantAdminUrl"] = "$global:TenantAdminUrl"
        $appSettings["Reporting:SiteUrl"] = "$global:ReportingSiteUrl"
        $appSettings["WEBSITE_LOAD_CERTIFICATES"] = "*"

        $appconnectionStrings = @{}
        $appconnectionStrings["LHConnectionString"] = @{Value = "Server=tcp:$($global:AzureSqlServerName ).database.windows.net,1433;Initial Catalog=$($global:AzureSqlDatabaseName);Persist Security Info=False;User ID=$($global:AzureSqlAdminLogin);Password=$($global:AzureSqlAdminPassword);MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"; Type = "SQLAZURE" }      

        $configurationStatus = TryConfigureWebApp `
            -ResourceGroupName $ResourceGroupName `
            -WebAppName $global:SecondaryFunctionAppName `
            -AppSettings $appSettings `
            -ConnectionStrings $appconnectionStrings

        if ($false -eq $configurationStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup Azure Function App (Main .Net Core) configuration parameters manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {

                EnsureSecondaryMainFunctionAppName -Force                
                EnsureKeyVaultName -Force
                EnsureSqlParameters -Force
                EnsureFunctionAppConfigurationParams -Force
            }
            else {
                StopWithWarning -MessageText "Azure Function App (Main .Net Core) configuration was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)   
    
    Write-Host "-----------------------------------------------------------"
    Write-host
}

#Azure Function app configuration
if ($ComplianceFunctionAppConfiguration) {   
    do {
        WriteMessage -MessageText "Azure Function app (Compliance PowerShell) '$($global:ComplianceFunctionAppName)' configuration started..."
        WriteMessage -MessageText "Azure Key Vault '$($global:KeyVaultName)' secrets (for compliance admin account) loading..."

        $complianceAdminLoginVaultId = GetKeyVaultSecretIdentifier -KeyVaultName $global:KeyVaultName -SecretName $global:COMPLIANCEADMINLOGINVAULTNAME
        if ($null -eq $complianceAdminLoginVaultId) {
            WriteWarning -MessageText "Can't find Azure Key Vault secret by name '$($global:COMPLIANCEADMINLOGINVAULTNAME)' in Azure Key Vault '$($global:KeyVaultName)'"
            $complianceAdminLoginVaultId = RequestParameter -Message "Write Azure Key Vault '$($global:COMPLIANCEADMINLOGINVAULTNAME)' secret identifier manually"
        }
 
        $complianceAdminLoginPasswordVaultId = GetKeyVaultSecretIdentifier -KeyVaultName $global:KeyVaultName -SecretName $global:COMPLIANCEADMINLOGINPASSWORDVAULTNAME
        if ($null -eq $complianceAdminLoginPasswordVaultId) {
            WriteWarning -MessageText "Can't find Azure Key Vault secret by name '$($global:COMPLIANCEADMINLOGINPASSWORDVAULTNAME)' in Azure Key Vault '$($global:KeyVaultName)'"
            $complianceAdminLoginPasswordVaultId = RequestParameter -Message "Write Azure Key Vault '$($global:COMPLIANCEADMINLOGINPASSWORDVAULTNAME)' secret identifier directly"
        }

        $appSettings = @{}       
        $appSettings["ComplianceAdminLogin"] = "@Microsoft.KeyVault(SecretUri=$($complianceAdminLoginVaultId))"
        $appSettings["ComplianceAdminPassword"] = "@Microsoft.KeyVault(SecretUri=$($complianceAdminLoginPasswordVaultId))"
     
        $appSettings["WEBSITE_LOAD_CERTIFICATES"] = "*"
     
        $appconnectionStrings = @{}

        $configurationStatus = TryConfigureWebApp `
            -ResourceGroupName $ResourceGroupName `
            -WebAppName $global:ComplianceFunctionAppName `
            -AppSettings $appSettings `
            -ConnectionStrings $appconnectionStrings

        if ($false -eq $configurationStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup Azure Function App (Compliance PowerShell) configuration parameters manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {
                EnsureComplianceFunctionAppName -Force 
                EnsureKeyVaultName -Force
            }
            else {
                StopWithWarning -MessageText "Azure Function App (Compliance PowerShell) configuration was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)   
    
    Write-Host "-----------------------------------------------------------"
    Write-host
}
 
if ($MainFunctionAppDeployment) {
    do {
        $deploymentStatus = TryDeployWebAppZip  -ResourceGroupName $ResourceGroupName  -WebAppName $global:MainFunctionAppName -ZipArchivePath $global:MAINFUNCTIONAPPZIPPATH

        if ($false -eq $deploymentStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup Azure Function app (Main .Net Core) deployment parameters manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {
                EnsureMainFunctionAppName -Force                
            }
            else {
                StopWithWarning -MessageText "Azure Function app deployment (Main .Net Core) was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)   
    
    Write-Host "-----------------------------------------------------------"
    Write-host 
}

if ($SecondaryFunctionAppDeployment) {
    do {
        $deploymentStatus = TryDeployWebAppZip  -ResourceGroupName $ResourceGroupName  -WebAppName $global:SecondaryFunctionAppName -ZipArchivePath $global:SECFUNCTIONAPPZIPPATH

        if ($false -eq $deploymentStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup Azure Function app (Secondary .Net Core) deployment parameters manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {
                EnsureSecondaryFunctionAppName -Force                
            }
            else {
                StopWithWarning -MessageText "Azure Function app deployment (Secondary .Net Core) was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)   
    
    Write-Host "-----------------------------------------------------------"
    Write-host 
}



if ($ComplianceFunctionAppDeployment) {
    do {
        $deploymentStatus = TryDeployWebAppZip  -ResourceGroupName $ResourceGroupName  -WebAppName $global:ComplianceFunctionAppName -ZipArchivePath $global:COMPLIANCEFUNCTIONAPPZIPPATH

        if ($false -eq $deploymentStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup Azure Function app (Compliance PowerShell) deployment parameters manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {
                EnsureComplianceFunctionAppName -Force                
            }
            else {
                StopWithWarning -MessageText "Azure Function app deployment (Compliance PowerShell) was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)   
    
    Write-Host "-----------------------------------------------------------"
    Write-host 
}

if ($DeployArmLogicApp) {
    do {
        $scriptUrl = $scriptPath + "\arm\LogicApp.json"
        #$LogicAppTargetAzureFunctionId = "/subscriptions/de55d361-5eb3-41f0-9e20-8454924d3123/resourceGroups/diageo-digital-workplace-poc-teams/providers/Microsoft.Web/sites/diageo-fapp-main-lhdev-01/functions/TrackSPsiteFunction"
        $deploymentStatus = $false
        try {
            New-AzResourceGroupDeployment -ResourceGroupName $ResourceGroupName `
                -TemplateFile $scriptUrl `
                -logicAppName $global:LogicAppName `
                -azureFunctionId $global:LogicAppTargetAzureFunctionId

            $deploymentStatus = $true
        }
        catch {
            WriteError ($Error[0] | Out-String)
            WriteError "Creating logic app interrupted due to error!"  
        } 

        if ($false -eq $deploymentStatus) {
            $runAgain = ShowPrompt -PromptText "Do you want to setup Azure Logic App deployment parameters manually and run again? If no - further script execution will be aborted."
            if ($runAgain) {
                EnsureArmLogicAppParams -Force                
            }
            else {
                StopWithWarning -MessageText "Azure Logic app deployment was not finished successfully! Script will be aborted!"
            }
        }
        else {
            $runAgain = $false
        }

    }  while ($runAgain)   
    
    Write-Host "-----------------------------------------------------------"
    Write-host 
}
    

Write-host 
Write-Host "-----------------------------------------------------------"
Write-Host "-----------------------------------------------------------"
WriteMessage "Deployment script done!"
Write-Host "-----------------------------------------------------------"