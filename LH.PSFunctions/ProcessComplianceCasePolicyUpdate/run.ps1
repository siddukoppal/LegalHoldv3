using namespace System.Net

#Input bindings are passed in via param block.
param($Request, $TriggerMetadata)
$FUNC_PREFIX = "PROCESS_COMPLIANCE_CASE_POLICY"

#Parameters
#---------------------------------------------------------------------------------------


[string[]]$AddExchangeLocations = $Request.AddExchangeLocations  ? $Request.AddExchangeLocations: @()
[string[]]$AddSharePointLocations = $Request.AddSharePointLocations ? $Request.AddSharePointLocations:  @()
# [string[]]$RemoveExchangeLocations = $Request.Body.RemoveExchangeLocations  ? $Request.Body.RemoveExchangeLocations: @()
# [string[]]$RemoveSharePointLocations = $Request.Body.RemoveSharePointLocations ? $Request.Body.RemoveSharePointLocations:  @()
[string]$CaseName = $Request.CaseName 
[string]$NewRule = $Request.NewRule      
[string]$PolicyName = $Request.PolicyName   
[string]$UserName = $Request.UserName   
[string]$UserPrincipalName = $Request.UserPrincipalName  
[string]$Operation = $Request.Operation
[string]$Id = $Request.Id

Write-Information "Processing request with id: $($Request.Id)"
Write-Information "Processing Operation: $($Request.Operation)"
Write-Information "Processing request with names: $($Request.UserName) $($Request.UserPrincipalName)"

if (!$UserPrincipalName -or !$UserName -or !$Operation -or !$Id) {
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
        })
    return;
}



#for quick loggings
function LogInfo {
    param([string]$Text)
    Write-Information "$($FUNC_PREFIX). (User - $($UserPrincipalName)). $($Text)"
}

function LogWarning {
    param([string]$Text)
    Write-Warning "$($FUNC_PREFIX). (User - $($UserPrincipalName)). $($Text)"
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

LogInfo "Compliance case  hold policy $($Operation) operation for user $($UserPrincipalName) started..."

$statusCode = [HttpStatusCode]::OK

try {
    Connect-ComplianceCenter ('New-CaseHoldPolicy','Get-CaseHoldPolicy','Set-CaseHoldPolicy','Get-CaseHoldRule','Set-CaseHoldRule','New-CaseHoldRule','Remove-CaseHoldPolicy')
    LogInfo "EDiscovery session established..."   

    $ruleName = "$($PolicyName)-rule"
    LogInfo "Operation: $($Operation)."
    if ($Operation -eq 'CREATE') {
        LogInfo "Creating '$($PolicyName)' compliance case hold policy."   
        New-CaseHoldPolicy -Name $PolicyName `
            -Case $CaseName `
            -ExchangeLocation $AddExchangeLocations `
            -SharePointLocation $AddSharePointLocations -ErrorAction Stop

        LogInfo "'$($PolicyName)' compliance case hold policy with rule has been created."
    }

    if ($Operation -eq 'UPDATE') {    
        LogInfo "Updating '$($PolicyName)' compliance case hold policy."   
        $p = Get-CaseHoldPolicy -Identity $PolicyName

        if ($p.DistributionStatus -ne "Pending") {
            # policy no longer pending
            if ($null -eq $AddExchangeLocations -and $null -eq $AddSharePointLocations) {
                LogInfo "'$($PolicyName)' nothing to update."
            }
            elseif ($null -eq $AddExchangeLocations) {
                LogInfo "'$($PolicyName)' updating SP location to update."
                Set-CaseHoldPolicy -Identity $PolicyName -AddSharePointLocation $AddSharePointLocations -ErrorAction Stop
            }
            elseif ($null -eq $AddSharePointLocations) {
                LogInfo "'$($PolicyName)' updaing excange locaions."
                Set-CaseHoldPolicy -Identity $PolicyName -AddExchangeLocation $AddExchangeLocations -ErrorAction Stop
            }
            else {
                LogInfo "'$($PolicyName)' updating exchange and SP locaions."
                Set-CaseHoldPolicy -Identity $PolicyName -AddExchangeLocation $AddExchangeLocations -AddSharePointLocation $AddSharePointLocations -ErrorAction Stop
            }
            #do not remove locations on permissions change
            #-RemoveExchangeLocation $RemoveExchangeLocations -RemoveSharePointLocation $RemoveSharePointLocations  

            LogInfo "'$($PolicyName)' compliance case hold policy has been updated."
        }
        else {
            LogInfo "'$($PolicyName)' compliance case hold policy still in pending."
            $statusCode = [HttpStatusCode]::Conflict
        }        
    }
    if (($Operation -eq 'CREATE' -or $Operation -eq 'UPDATE') -and $null -ne $NewRule) {
        LogInfo "Trying to '$($Operation)' '$($PolicyName)' compliance case hold rule."  
        $rule = Get-CaseHoldRule -Identity $ruleName -ErrorAction SilentlyContinue #-ErrorAction SilentlyContinue -Policy $PolicyName 
        LogInfo "Rule is null: $($null -eq $rule)"  
        if ($null -ne $rule) {
            LogInfo "'Updating:"
            Set-CaseHoldRule -Identity $ruleName -ContentMatchQuery $NewRule -ErrorAction Stop
            LogInfo "'$($PolicyName)' compliance case hold policy rule has been updated."
        }
        else {
            LogInfo "Creating:"
            New-CaseHoldRule -Name $ruleName -Policy $PolicyName -ContentMatchQuery $NewRule -ErrorAction Stop
            LogInfo "'$($PolicyName)' compliance case hold policy rule has been created."
        }
    }

    if ($Operation -eq 'REMOVE') {
        $p = Get-CaseHoldPolicy -Identity $PolicyName
        if ($p.Mode -eq 'PendingDeletion') {
            LogInfo "'$($PolicyName)' compliance case hold policy  in pending deletion."
            $statusCode = [HttpStatusCode]::Conflict
        }
        else {
            Remove-CaseHoldPolicy -Identity $PolicyName -Confirm:$false -ErrorAction Stop
        }
        LogInfo "'$($PolicyName)' compliance case hold policy with rule has been removed."
    }  
}
catch {
    $ErrorActionPreference = "Continue"
    $ErrorMessage = $_.Exception.Message 

    LogWarning "Error happened $($ErrorMessage)"

    Push-OutputBinding -Name Response -Value (@{
            StatusCode = [HttpStatusCode]::InternalServerError
            Id         = $Id
            Body       = $ErrorMessage
        })

    LogWarning "$($FUNC_PREFIX). Executed with error (User - $($UserPrincipalName)).  $($ErrorMessage)"
}
Finally {
    Disconnect-ExchangeOnline -Confirm:$false -InformationAction Ignore -ErrorAction SilentlyContinue
}

if (-not $ErrorMessage) {
    #Associate values to output bindings by calling 'Push-OutputBinding'.
    Push-OutputBinding -Name Response -Value (@{
            StatusCode = $statusCode
            Id         = $Id
            Body       = "Done"
        })

    LogInfo "Completed."
}
