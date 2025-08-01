using namespace System.Net

#Input bindings are passed in via param block.
param($Request, $TriggerMetadata)
$FUNC_PREFIX = "PROCESS_LITIGATION_HOLD"


#Parameters
#---------------------------------------------------------------------------------------
 
[string]$UserPrincipalName = $Request.UserPrincipalName  
[string]$Operation = $Request.Operation
[string]$Id = $Request.Id

if (!$UserPrincipalName -or !$Operation -or !$Id) {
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


LogInfo "Compliance litigation hold policy $($Operation) operation for user $($UserPrincipalName) started..."

$statusCode = [HttpStatusCode]::OK

try {
    Write-Information "$($complianceAdminLogin)"
    $credentials = New-Object -TypeName System.Management.Automation.PSCredential -argumentlist $complianceAdminLogin, $(convertto-securestring $complianceAdminPassword -asplaintext -force)
    #$Session = New-PSSession -ConfigurationName Microsoft.Exchange -ConnectionUri https://ps.compliance.protection.outlook.com/powershell-liveid/ -Credential $credentials -Authentication Basic -AllowRedirection;
    #$Session = New-PSSession -ConfigurationName Microsoft.Exchange -ConnectionUri https://ps.outlook.com/powershell/ -Credential $credentials -Authentication Basic -AllowRedirection -ErrorAction Stop
   
    LogInfo "Remote Exchange PS session established..."   

    # Import-PSSession $Session -DisableNameChecking | Out-Null 

    #Import-Module ExchangeOnline

    Connect-ExchangeOnline -Credential $credentials -InformationAction Ignore -ErrorAction Stop

    if ($Operation -eq 'CREATE') {

        Set-Mailbox $UserPrincipalName -LitigationHoldEnabled $true -ErrorAction Stop

        LogInfo "Litigation hold policy for user '$($UserPrincipalName)' has been enabled."
    }

    if ($Operation -eq 'REMOVE') {
        Set-Mailbox $UserPrincipalName -LitigationHoldEnabled $false -ErrorAction Stop

        LogInfo "Litigation hold policy for user '$($UserPrincipalName)' has been disabled."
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
finally {
    Disconnect-ExchangeOnline -Confirm:$false -InformationAction Ignore -ErrorAction SilentlyContinue
    Get-PSSession | Remove-PSSession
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