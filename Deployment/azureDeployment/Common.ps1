function StopWithWarning {
    param ([Parameter(Mandatory = $true)][string] $MessageText)        
    try {
        Write-Warning $MessageText
        Start-Sleep -Seconds 3   
        Exit    
    }
    finally {
        Start-Sleep -Seconds 3   
        Exit
    }
}

function WriteError {
    param ([Parameter(Mandatory = $true)][string] $MessageText)            
    Write-Host  $MessageText -ForegroundColor Red
}


function WriteWarning {
    param ([Parameter(Mandatory = $true)][string] $MessageText)            
    Write-Warning  $MessageText
}

function WriteMessage {
    param ([Parameter(Mandatory = $true)][string] $MessageText)            
    Write-Host $MessageText -ForegroundColor Green
}

function RequestParameter {
    param (
        [Parameter(Mandatory = $true)][string] $Message,
        [Parameter(Mandatory = $false)][Switch] $Optional
    )    
    do {
        Write-Host "$($Message): " -ForegroundColor Yellow -NoNewLine
        $reply = Read-Host
        if ("" -ne $reply -and $null -ne $reply ) {   
            return $reply
        }

        if ($Optional) {
            return $null
        }
        
    } while ($true)
}

function ShowPrompt {
    param ([Parameter(Mandatory = $true)][string] $PromptText)    
    do {
       
        WriteMessage($PromptText)
        Write-Host "Confirm - [Y/N]: " -ForegroundColor Yellow -NoNewLine
        $reply = Read-Host
        if ( $reply -match "[nN]" ) {   
            return $false
        }
        if ($reply -match "[yY]") {
            return $true
        }
    } while ($true)
}

function ShowSupportedLocations {
    WriteMessage("List of supported locations:")
    $locationsList = "centralus", `
        "eastasia", `
        "southeastasia", `
        "eastus", `
        "eastus2", `
        "westus", `
        "westus2", `
        "northcentralus", `
        "southcentralus", `
        "westcentralus", `
        "northeurope", `
        "westeurope", `
        "japaneast", `
        "japanwest", `
        "brazilsouth", `
        "australiasoutheast", `
        "australiaeast", `
        "westindia", `
        "southindia", `
        "centralindia", `
        "canadacentral", `
        "canadaeast", `
        "uksouth", `
        "ukwest", `
        "koreacentral", `
        "koreasouth", `
        "francecentral", `
        "southafricanorth", `
        "uaenorth", `
        "australiacentral", `
        "switzerlandnorth", `
        "germanywestcentral", `
        "norwayeast", `
        "australiacentral2"
        
    $locationsList | Write-host
}


function EnsureModule {
    Param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $false)][string]$QueryModule
    )
    #workaround for AZ module
    if ($null -ne $QueryModule -and $QueryModule -ne '') {
        if (Get-Module  -Name $QueryModule -ListAvailable) {
            WriteMessage "Module found by query '$($QueryModule)'..."
            return;
        }

        WriteWarning "Module not found by query '$($QueryModule)'..."
    }
    
    # If module is imported say that and do nothing
    if (Get-Module -Name "$($Name)" -ErrorAction SilentlyContinue -ListAvailable) {
        WriteMessage "Module '$($Name)' found."
    }
    else {
        WriteMessage "Module $Name is not imported."
        # If module is not imported, but available on disk then import
        if (Get-Module -ListAvailable -Name "$($Name)" -ErrorAction SilentlyContinue) {
            WriteMessage "Import module '$($Name)'..."
            Import-Module $Name 
        }
        else {
            WriteMessage "Try to find '$($Name)' module..."
            # If module is not imported, not available on disk, but is in online gallery then install and import
            if (Find-Module -Name $Name -ErrorAction SilentlyContinue) {
                WriteMessage "'$($Name)' module found..."
                WriteMessage "'$($Name)' module installing..."
                Install-Module -Name $Name -Force
                Import-Module $Name
                WriteMessage "'$($Name)' module installed and imported!"
            }
            else {   
                # If module is not imported, not available and not in online gallery then abort
                StopWithWarning -MessageText "Module '$($Name)' not imported, not available and not in online gallery, exiting."                
            }
        }
    }
}