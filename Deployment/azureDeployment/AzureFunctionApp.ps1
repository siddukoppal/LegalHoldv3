$ErrorActionPreference = "Stop"

$scriptPath = Split-Path -Parent -Path $MyInvocation.MyCommand.Definition
. "$(Resolve-Path ($scriptPath+"\Common.ps1"))"

#Constants
$mainFunctionAppTemplatePath = $(Resolve-Path ($scriptPath + "\templates\mainFunctionApp.json"))
$secFunctionAppTemplatePath = $(Resolve-Path ($scriptPath + "\templates\secondaryFunctionApp.json"))
$complianceFunctionAppTemplatePath = $(Resolve-Path ($scriptPath + "\templates\complianceFunctionApp.json"))

function TryCreateFunctionAppByTemplate {
    param (
        [Parameter(Mandatory = $true)][string] $ResourceGroupName,
        [Parameter(Mandatory = $true)][string] $SubscriptionId,
        [Parameter(Mandatory = $true)][string] $FunctionAppName,
        [Parameter(Mandatory = $true)][string] $AppServicePlanName,
        [Parameter(Mandatory = $true)][string] $StorageAccountName,
        [Parameter(Mandatory = $true)][string] $AppInsightsName,
        [Parameter(Mandatory = $true)][string] $TemplatePath
    )      
    
    try {
        $ParametersObj = @{
            subscriptionId          = $SubscriptionId
            serverFarmResourceGroup = $ResourceGroupName
            name                    = $FunctionAppName
            hostingPlanName         = $AppServicePlanName
            storageAccountName      = $StorageAccountName
            appInsightsName         = $AppInsightsName
        }
        
        WriteMessage "Azure Function app creation started..." 
        WriteMessage "ARM template will be used with parameters:" 
        WriteMessage ($ParametersObj | Out-String )        
        WriteMessage "Creation might take few minutes. Please wait..."
        
        $res = New-AzResourceGroupDeployment `
            -ResourceGroupName $ResourceGroupName `
            -TemplateFile $TemplatePath `
            -TemplateParameterObject $ParametersObj

        WriteMessage "Azure Function app creation finished with status: $($res.ProvisioningState)..."  

        return ($null -eq $res -or $res.ProvisioningState -ne 'Failed')
    }
    catch {
        WriteError ($Error[0] | Out-String)
        WriteError "Azure Function app creation was interrupted due to error!"

        return $false
    }
}


function TryCreateMainFunctionAppByTemplate {
    param (
        [Parameter(Mandatory = $true)][string] $ResourceGroupName,
        [Parameter(Mandatory = $true)][string] $SubscriptionId,
        [Parameter(Mandatory = $true)][string] $FunctionAppName,
        [Parameter(Mandatory = $true)][string] $AppServicePlanName,
        [Parameter(Mandatory = $true)][string] $StorageAccountName,
        [Parameter(Mandatory = $true)][string] $AppInsightsName
    )      
    
    $res = TryCreateFunctionAppByTemplate `
        -SubscriptionId $SubscriptionId `
        -StorageAccountName $StorageAccountName `
        -FunctionAppName $FunctionAppName `
        -AppServicePlanName $AppServicePlanName `
        -AppInsightsName $AppInsightsName `
        -ResourceGroupName $ResourceGroupName `
        -TemplatePath $mainFunctionAppTemplatePath     
   
    return $res;
}


function TryCreateSecFunctionAppByTemplate {
    param (
        [Parameter(Mandatory = $true)][string] $ResourceGroupName,
        [Parameter(Mandatory = $true)][string] $SubscriptionId,
        [Parameter(Mandatory = $true)][string] $FunctionAppName,
        [Parameter(Mandatory = $true)][string] $AppServicePlanName,
        [Parameter(Mandatory = $true)][string] $StorageAccountName,
        [Parameter(Mandatory = $true)][string] $AppInsightsName
    )      
    
    $res = TryCreateFunctionAppByTemplate `
        -SubscriptionId $SubscriptionId `
        -StorageAccountName $StorageAccountName `
        -FunctionAppName $FunctionAppName `
        -AppServicePlanName $AppServicePlanName `
        -AppInsightsName $AppInsightsName `
        -ResourceGroupName $ResourceGroupName `
        -TemplatePath $secFunctionAppTemplatePath     
   
    return $res;
}

function TryCreateComplianceFunctionAppByTemplate {
    param (
        [Parameter(Mandatory = $true)][string] $ResourceGroupName,
        [Parameter(Mandatory = $true)][string] $SubscriptionId,
        [Parameter(Mandatory = $true)][string] $FunctionAppName,
        [Parameter(Mandatory = $true)][string] $AppServicePlanName,
        [Parameter(Mandatory = $true)][string] $StorageAccountName,
        [Parameter(Mandatory = $true)][string] $AppInsightsName
    )      
    
    $res = TryCreateFunctionAppByTemplate `
        -SubscriptionId $SubscriptionId `
        -StorageAccountName $StorageAccountName `
        -FunctionAppName $FunctionAppName `
        -AppServicePlanName $AppServicePlanName `
        -AppInsightsName $AppInsightsName `
        -ResourceGroupName $ResourceGroupName `
        -TemplatePath $complianceFunctionAppTemplatePath     
   
    return $res;
}

function GetFunctionAppMasterKey {
    param (
        [Parameter(Mandatory = $true)][string] $ResourceGroupName,
        [Parameter(Mandatory = $true)][string] $SubscriptionId,
        [Parameter(Mandatory = $true)][string] $FunctionAppName
    )      

    $apiUrl="/subscriptions/$($SubscriptionId)/resourceGroups/$($ResourceGroupName)/providers/Microsoft.Web/sites/$($FunctionAppName)/host/default/listkeys?api-version=2018-11-01" 
    $result=Invoke-AzRestMethod -Path $apiUrl -Method POST

    $keys=$result.Content |ConvertFrom-Json

    return $keys.masterKey    
}