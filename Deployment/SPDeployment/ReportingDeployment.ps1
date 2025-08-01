
Param(
    [Parameter(HelpMessage = "Site collection url", Mandatory = $true)]
    [string] $SiteUrl,

    [Parameter(Mandatory = $false)]
    [switch] $ProvisionLists,

    [Parameter(Mandatory = $false)]
    [switch] $SetupRER,

    [Parameter(HelpMessage = "RER end point url (azure function) such as https://<functionAppName>.azurewebsites.net/api/<AzureFunctionName>?code=<FunctionKey>",
        Mandatory = $false)]
    [string] $RERUrl
)

[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

#NOTE: PnP.PowerShell has some issues with RER triggers
#https://github.com/pnp/powershell/issues/581

# Constats
$ReportRequestsListName = "LH Report Requests"
$RERName = "DIAGEO_LH_AUTOMATION_REPORTING_ITEMADDED"

$scriptPath = Split-Path -Parent -Path $MyInvocation.MyCommand.Definition


if ([string]::IsNullOrEmpty($SiteUrl)) {
    Write-Error "Site collection url is not provided!" -ErrorAction Stop
}

if ($SetupRER -and [string]::IsNullOrEmpty($RERUrl)) {
    Write-Error "Remote event receiver configuration enabled but URL to service is not provided!" -ErrorAction Stop
}


#Ensure PnP module
$ModuleName = "SharePointPnPPowerShellOnline"
if (Get-Module -Name "$($ModuleName)" -ErrorAction SilentlyContinue -ListAvailable) {
    Write-Host "Module '$($ModuleName)' found."
    Import-Module  $ModuleName 
}
else {
    Write-Host "Module $ModuleName is not imported."
    # If module is not imported, but available on disk then import
    if (Get-Module -ListAvailable -Name "$($ModuleName)" -ErrorAction SilentlyContinue) {
        Write-Host "Import module '$($ModuleName)'..."
        Import-Module $ModuleName 
    }
    else {
        Write-Host "Try to find '$($ModuleName)' module..."
        # If module is not imported, not available on disk, but is in online gallery then install and import
        if (Find-Module -Name $ModuleName -ErrorAction SilentlyContinue) {
            Write-Host "'$($ModuleName)' module found..."
            Write-Host "'$($ModuleName)' module installing..."
            Install-Module -Name $ModuleName -Force -AllowClobber
            Import-Module $ModuleName
            Write-Host "'$($ModuleName)' module installed and imported!"
        }
        else {   
            # If module is not imported, not available and not in online gallery then abort
            Write-Warning "Module '$($ModuleName)' not imported, not available and not in online gallery, exiting."                
        }
    }
}



Write-Host "SharePoint provisioning script started!" -ForegroundColor Yellow

Write-Host "Connect to SharePoint..." -ForegroundColor Yellow
Write-HOst "Credentials is not provided. Sign in, please!" -ForegroundColor DarkYellow
Connect-PnPOnline -Url $SiteUrl -UseWebLogin -WarningAction Ignore


Write-Host "Connected to SharePoint - $($SiteUrl)" -ForegroundColor Yellow

if ($ProvisionLists) {

    $timezoneName = "(UTC) Coordinated Universal Time"  
    $web = Get-PnPWeb -Includes RegionalSettings.TimeZones      
    $timezone = $web.RegionalSettings.TimeZones | Where-Object { $_.Description -eq $timezoneName }  
    if ($null -ne $timezone) {
        $web.RegionalSettings.TimeZone = $timezone
        $web.Update()
        $web.Context.ExecuteQuery()

        Write-Host "UTC Timezone applied for site!" -ForegroundColor Yellow
    }

    Write-Host "SharePoint Lists Provisioning started" -ForegroundColor Yellow
        
    $tempPath = Resolve-Path ($scriptPath + "\Schemas\Reporting.xml");
    try {
        Apply-PnPProvisioningTemplate -Path "$tempPath" -ErrorAction Stop
    }
    catch {
        Invoke-PnPSiteTemplate -Path "$tempPath" -ErrorAction Stop
    }
    
    Write-Host "SharePoint Libraries Provisioning done" -ForegroundColor Yellow
}

if ($SetupRER) {
    Write-Host "Remote event receivers configuration started" -ForegroundColor Yellow
    $list = Get-PnPList -Identity $ReportRequestsListName
    Write-Host "Remote event receivers configuration for list '$($list.Title)'" -ForegroundColor Yellow
    if ($list) {
        $addedRER = Get-PnPEventReceiver -List $list -Identity $RERName
        if ($addedRER) {
            if ($addedRER.EventType -eq "ItemAdded" -and $addedRER.ReceiverUrl -eq $RERUrl) {
                Write-Host "Remote event receiver with ItemAdded event type exists already for '$($RERUrl)' endpoint" -ForegroundColor Yellow
            }
            else {
                Remove-PnPEventReceiver -Identity $addedRER -List $list -Force
                Add-PnPEventReceiver -Name $RERName -List $list -Url $RERUrl -EventReceiverType ItemAdded -Synchronization Asynchronous | Out-Null

                Write-Host "Remote event receiver with ItemAdded event type was recreated for '$($RERUrl)' endpoint" -ForegroundColor Yellow
            }
        }
        else {
            Add-PnPEventReceiver -Name $RERName -List $list -Url $RERUrl -EventReceiverType ItemAdded -Synchronization Asynchronous | Out-Null
            Write-Host "Remote event receiver with ItemAdded event type was created for '$($RERUrl)' endpoint" -ForegroundColor Yellow
        }
    }
    else {
        Write-Host "List '$($ListName)' not found" -ForegroundColor Yellow
    }

    Write-Host "Remote event receiver configuration done" -ForegroundColor Yellow
}

