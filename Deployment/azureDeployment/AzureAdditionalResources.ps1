$ErrorActionPreference = "Stop"

$scriptPath = Split-Path -Parent -Path $MyInvocation.MyCommand.Definition
. "$(Resolve-Path ($scriptPath+"\Common.ps1"))"

#Constants
$storageaccTemplatePath = $(Resolve-Path ($scriptPath + "\templates\storageacc.json"))
$appInsigthsTemplatePath = $(Resolve-Path ($scriptPath + "\templates\appInsights.json"))
$appServicePlanTemplatePath = $(Resolve-Path ($scriptPath + "\templates\appServicePlan.json"))

function TryCreateStorageAccountByTemplate {
    param (
        [Parameter(Mandatory = $true)][string] $ResourceGroupName,        
        [Parameter(Mandatory = $true)][string] $StorageAccountName
    )      
    
    try {
        $ParametersObj = @{
            storageAccountName = $StorageAccountName
        }
        
        WriteMessage "Azure Storage Account creation started..." 
        WriteMessage "ARM template will be used with parameters:" 
        WriteMessage ($ParametersObj | Out-String )        
        WriteMessage "Creation might take few minutes. Please wait..."
        
        $res = New-AzResourceGroupDeployment `
            -ResourceGroupName $ResourceGroupName `
            -TemplateFile $storageaccTemplatePath `
            -TemplateParameterObject $ParametersObj

        WriteMessage "Azure Storage Account finished with status: $($res.ProvisioningState)..."  

        return ($null -eq $res -or $res.ProvisioningState -ne 'Failed')
    }
    catch {
        WriteError ($Error[0] | Out-String)
        WriteError "Azure Storage Account was interrupted due to error!"

        return $false
    }
}

function TryCreateAppInsightsByTemplate {
    param (
        [Parameter(Mandatory = $true)][string] $ResourceGroupName,        
        [Parameter(Mandatory = $true)][string] $ApplicationInsightsName
    )      
    
    try {
        $ParametersObj = @{
            name = $ApplicationInsightsName
        }
        
        WriteMessage "Azure Application insights creation started..." 
        WriteMessage "ARM template will be used with parameters:" 
        WriteMessage ($ParametersObj | Out-String )        
        WriteMessage "Creation might take few minutes. Please wait..."
        
        $res = New-AzResourceGroupDeployment `
            -ResourceGroupName $ResourceGroupName `
            -TemplateFile $appInsigthsTemplatePath `
            -TemplateParameterObject $ParametersObj

        WriteMessage "Azure Application insights finished with status: $($res.ProvisioningState)..."  

        return ($null -eq $res -or $res.ProvisioningState -ne 'Failed')
    }
    catch {
        WriteError ($Error[0] | Out-String)
        WriteError "Azure Application insights was interrupted due to error!"

        return $false
    }
}

function TryCreateAppServicePlanByTemplate {
    param (
        [Parameter(Mandatory = $true)][string] $ResourceGroupName,        
        [Parameter(Mandatory = $true)][string] $AppServicePlanName
    )      
    
    try {
        $ParametersObj = @{
            name = $AppServicePlanName
        }
        
        WriteMessage "Azure App Service Plan creation started..." 
        WriteMessage "ARM template will be used with parameters:" 
        WriteMessage ($ParametersObj | Out-String )        
        WriteMessage "Creation might take few minutes. Please wait..."
        
        $res = New-AzResourceGroupDeployment `
            -ResourceGroupName $ResourceGroupName `
            -TemplateFile $appServicePlanTemplatePath `
            -TemplateParameterObject $ParametersObj

        WriteMessage "Azure App Service Plan finished with status: $($res.ProvisioningState)..."  

        return ($null -eq $res -or $res.ProvisioningState -ne 'Failed')
    }
    catch {
        WriteError ($Error[0] | Out-String)
        WriteError "Azure App Service Plan was interrupted due to error!"

        return $false
    }
}