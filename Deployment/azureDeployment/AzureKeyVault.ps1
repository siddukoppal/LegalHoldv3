$ErrorActionPreference = "Stop"

$scriptPath = Split-Path -Parent -Path $MyInvocation.MyCommand.Definition
. "$(Resolve-Path ($scriptPath+"\Common.ps1"))"

#Constants
$armKeyVaultTemplatePath = $(Resolve-Path ($scriptPath + "\templates\keyvault.json"))

function TryCreateKeyVaultByTemplate {
    param (
        [Parameter(Mandatory = $true)][string] $ResourceGroupName,
        [Parameter(Mandatory = $true)][string] $MainFunctionAppIdentity,
        [Parameter(Mandatory = $true)][string] $SecFunctionAppIdentity,        
        [Parameter(Mandatory = $true)][string] $ComplianceFunctionAppIdentity,
        [Parameter(Mandatory = $true)][string] $OwnerUserIdentity,
        [Parameter(Mandatory = $true)][string] $KeyVaultName,
        [Parameter(Mandatory = $true)][string] $ComplianceAdminLoginPasswordVaultName,
        [Parameter(Mandatory = $true)][string] $ComplianceAdminLoginPasswordVaultValue,
        [Parameter(Mandatory = $true)][string] $ComplianceAdminLoginVaultName,
        [Parameter(Mandatory = $true)][string] $ComplianceAdminLoginVaultValue,
        [Parameter(Mandatory = $true)][string] $NotificationLoginPasswordVaultName,
        [Parameter(Mandatory = $true)][string] $NotificationLoginPasswordVaultValue,
        [Parameter(Mandatory = $true)][string] $NotificationLoginVaultName,
        [Parameter(Mandatory = $true)][string] $NotificationLoginVaultValue
    )
      
    try {
        $ParametersObj = @{
            name                                   = $KeyVaultName
            complianceAdminLoginPasswordVaultValue = $ComplianceAdminLoginPasswordVaultValue
            complianceAdminLoginVaultValue         = $ComplianceAdminLoginVaultValue
            complianceAdminLoginVaultName          = $ComplianceAdminLoginVaultName
            complianceAdminLoginPasswordVaultName  = $ComplianceAdminLoginPasswordVaultName

            userIdentity                           = $OwnerUserIdentity
            mainFunctionAppIdentity                = $MainFunctionAppIdentity
            secFunctionAppIdentity                = $SecFunctionAppIdentity
            complianceFunctionAppIdentity          = $complianceFunctionAppIdentity

            notificationLoginPasswordVaultValue    = $NotificationLoginPasswordVaultValue
            notificationLoginVaultValue            = $NotificationLoginVaultValue
            notificationLoginVaultName             = $NotificationLoginVaultName
            notificationLoginPasswordVaultName     = $NotificationLoginPasswordVaultName
        }
            
        WriteMessage "Azure Key Vault creation started..." 
        WriteMessage "ARM template will be used with parameters:" 
        WriteMessage ($ParametersObj | Out-String )        
        WriteMessage "Creation might take few minutes. Please wait..."
                    
        $res = New-AzResourceGroupDeployment `
            -ResourceGroupName $ResourceGroupName `
            -TemplateFile $armKeyVaultTemplatePath `
            -TemplateParameterObject $ParametersObj

        WriteMessage "Azure Key Vault creation finished with status: $($res.ProvisioningState)..."  
    
        return ($null -eq $res -or $res.ProvisioningState -ne 'Failed')
    }
    catch {
        WriteError ($Error[0] | Out-String) 
        WriteError "Azure Key Vault creation was interrupted due to error!"
    
        return $false
    }
}

function GetKeyVaultSecretIdentifier {
    param (        
        [Parameter(Mandatory = $true)][string] $KeyVaultName,
        [Parameter(Mandatory = $true)][string] $SecretName
    ) 

    return (Get-AzKeyVaultSecret -VaultName $KeyVaultName -Name $SecretName).Id  
}