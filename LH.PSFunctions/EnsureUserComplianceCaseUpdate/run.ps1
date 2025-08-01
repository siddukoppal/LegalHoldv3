using namespace System.Net

#Input bindings are passed in via param block
param($Request, $TriggerMetadata)

$ErrorActionPreference = "Stop"

$FUNC_PREFIX = "PROCESS_USER_COMPLIANCE_CASE"

#Parameters
#---------------------------------------------------------------------------------------

[string]$CaseName = $Request.CaseName   
[string]$UserPrincipalName = $Request.UserPrincipalName  
#optional (maybe it will be required)
[string[]]$NewMembers = $Request.NewMembers 
[string]$Id = $Request.Id

Write-Information "Processing request with id: $($Request.Id)"
Write-Information "New members: $([string]$Request.NewMembers)"

if (!$UserPrincipalName -or !$CaseName -or !$Id) {
    Write-Error "$($FUNC_PREFIX). Some of request parameters are missed!"
    
    Push-OutputBinding -Name Response -Value (@{
            StatusCode = [HttpStatusCode]::BadRequest
            Id         = $Id
            Body       = "Please pass all parameteres in the request body. $(IF($ErrorMessage){"Error: $ErrorMessage"})"
        })
    return;
}

#appSettings
#---------------------------------------------------------------------------------------
$complianceAdminLogin = $env:ComplianceAdminLogin  
$complianceAdminPassword = $env:ComplianceAdminPassword  

if (!$complianceAdminLogin -or !$complianceAdminPassword) {
    Write-Error "$($FUNC_PREFIX). Function parameters are not specified or can't be recognized."
    Push-OutputBinding -Name Response -Value (@{
            StatusCode = [HttpStatusCode]::InternalServerError
            Id         = $Id
            Body       = "Function app settings are not configured"
        } | ConvertTo-Json)
    return;
}

#---------------------------------------------------------------------------------------





#for quick loggings
function LogInfo {
    param([string]$Text)
    Write-Information "$($FUNC_PREFIX). (User - $($UserPrincipalName)). $($Text)"
}

#---------------------------------------------------------------------------------------

#connecting eDiscovery
function Connect-ComplianceCenter {
    param (
        [Collections.Generic.List[String]]$commands
    )

    $complianceAdminLogin = $Env:ComplianceAdminLogin;
    $complianceAdminPassword = $Env:ComplianceAdminPassword;

    if ([string]::IsNullOrEmpty($complianceAdminLogin)) {
        Write-Error "Service account login is blank or empty";

        exit;
    }

    if ([string]::IsNullOrEmpty($complianceAdminPassword)) {
        Write-Error "Service account password is blank or empty";

        exit;
    }

    $pwdAsSecureString = ConvertTo-SecureString $complianceAdminPassword -asplaintext -force

    $credentials = New-Object -TypeName System.Management.Automation.PSCredential -argumentlist $complianceAdminLogin, $pwdAsSecureString
    
    $isLogInSucces = $false;
    $attemptNo = 0;
    $attemptsMax = 4;
    $sleepSeconds = 90;

    do {
        $attemptNo++;

        try {
            Write-Debug "#$attemptNo of $attemptsMax. Attempt to log in as '$complianceAdminLogin'" -Debug
            
            Connect-IPPSSession `
                -Credential $credentials `
                -ConnectionUri https://ps.compliance.protection.outlook.com/powershell-liveid/ `
                -CommandName $commands | Out-Null

            $isLogInSucces = $true;

            Write-Debug "#$attemptNo of $attemptsMax. Success. Logged in as '$complianceAdminLogin'" -Debug
        }
        catch {
            Write-Warning $($_.Exception.Message);
            Write-Warning "Can not set up a session to compliance center. Retry in $sleepSeconds seconds";
            Start-Sleep -Seconds $sleepSeconds;        
        }
    } while ($attemptNo -lt $attemptsMax -and !$isLogInSucces)
}
#---------------------------------------------------------------------------------------

LogInfo "Compliance case checking for user $($UserPrincipalName) started..."

try {
    Connect-ComplianceCenter ('Get-CaseHoldPolicy', 'Get-ComplianceCase', 'Get-CaseHoldRule','Set-ComplianceCase','New-ComplianceCase','Update-ComplianceCaseMember')
    LogInfo "EDiscovery session established..."   
       
    #Case policies variable
    $casePolicies = $null

    #assumption - this case is unique and available for service account
    $userCase = Get-ComplianceCase -CaseType AdvancedEdiscovery -Identity $CaseName -ErrorAction SilentlyContinue
    #Ensure compliance case
    if (-not $userCase) {
        LogInfo "Compliance case not found for user $($CaseName). New case will be created..."
        $userCase = New-ComplianceCase -Name $CaseName `
            -CaseType AdvancedEdiscovery `
            -Description ("This is the Legal Hold solution created compliance case for user $($UserName) $($UserPrincipalName)")  -ErrorAction Stop   
        LogInfo "Compliance case ($CaseName) has been created..."
    }
    else {
        LogInfo "Compliance case for user $($CaseName) found."
        if ($userCase.Status -ne 'Active') {
            LogInfo "Compliance case for user $($CaseName) not active, reopening."
            Set-ComplianceCase -Reopen -Confirm:$false -Identity $CaseName
            LogInfo "Compliance case for user $($CaseName) reopened."
        }
      
        $casePolicies = Get-CaseHoldPolicy -Case  $CaseName  -ErrorAction Stop -IncludeBindings    
    }
    
    if ($null -ne $NewMembers) {
        #required as could come in uppercase
        $membersToLower = @($NewMembers | % { $_.ToLowerInvariant() })
        $complianceAdminLoginToLower = $complianceAdminLogin.ToLowerInvariant()

        if (!$membersToLower.Contains($complianceAdminLoginToLower)) {
            $NewMembers += $complianceAdminLogin
        }
        LogInfo "Updating compliance case members."
        Update-ComplianceCaseMember -Case $CaseName -Members $NewMembers -Confirm:$false -ErrorAction Stop   
        LogInfo "Compliance case members updated."
    }
    
    $casePoliciesInfo = @()

    if ($casePolicies) {
        foreach ($pol in $casePolicies) {

            $exchangeLocations = @()
            $pol.ExchangeLocation | ForEach-Object { $exchangeLocations += $_.Name }  
            #retrieve sharepoint sites urls
            $sharePointLocations = @()
            $pol.SharePointLocation  | ForEach-Object { $sharePointLocations += $_.Name }  

            $casePoliciesInfo += @{
                Name                = $pol.Name
                SharePointLocations = $sharePointLocations
                ExchangeLocations   = $exchangeLocations
                DistributionStatus  = $pol.DistributionStatus
                Mode                = $pol.Mode
            }
        } 
    }
}
catch {
    $ErrorActionPreference = "Continue"
    $ErrorMessage = $_.Exception.Message  

    Push-OutputBinding -Name Response -Value (@{
            StatusCode = [HttpStatusCode]::InternalServerError
            Id         = $Id
            Body       = $ErrorMessage
        })
        
    Write-Information "$($FUNC_PREFIX). Executed with error (User - $($UserPrincipalName)).  $($ErrorMessage)"
}
finally {
    Disconnect-ExchangeOnline -Confirm:$false -InformationAction Ignore -ErrorAction SilentlyContinue
}

if (-not $ErrorMessage) {
    $respText = @{
        StatusCode = [HttpStatusCode]::OK
        Id         = $Id
        Body       = @{
            CaseName     = $CaseName
            Status       = $userCase.Status
            CasePolicies = $casePoliciesInfo
        } | ConvertTo-Json -Depth 5
    }

    Push-OutputBinding -Name Response -Value $respText

    LogInfo "Completed."
}