$ErrorActionPreference = "Stop"

$scriptPath = Split-Path -Parent -Path $MyInvocation.MyCommand.Definition
. "$(Resolve-Path ($scriptPath+"\Common.ps1"))"

function TryConfigureWebApp {
    param (
        [Parameter(Mandatory = $true)][string] $ResourceGroupName,
        [Parameter(Mandatory = $true)][string] $WebAppName,
        [Parameter(Mandatory = $false)][HashTable] $AppSettings,
        [Parameter(Mandatory = $false)][HashTable] $ConnectionStrings
    )  
    try {
        $webApp = Get-AzWebApp -ResourceGroupName $ResourceGroupName -Name $WebAppName
        
        #App Settings
        $newAppSettings = $webApp.SiteConfig.AppSettings        
        if ($AppSettings) {
            $newAppSettings = @{}                 
            $webApp.SiteConfig.AppSettings | ForEach-Object { $newAppSettings[$_.Name] = $_.Value }
            $AppSettings.GetEnumerator()  | ForEach-Object { $newAppSettings[$_.Name] = $_.Value }
        }

        #Connection Strings
        $newAppConnectionStrings = , $webApp.SiteConfig.ConnectionStrings
        if ($ConnectionStrings) {
            $newAppConnectionStrings = @{}           
            $webApp.SiteConfig.ConnectionStrings | ForEach-Object { $newAppConnectionStrings[$_.Name] = $_.Value }
            $ConnectionStrings.GetEnumerator()  | ForEach-Object { $newAppConnectionStrings[$_.Name] = $_.Value }
        }    
        
        WriteMessage "Configure Azure Web App (Function App) '$($WebAppName)' with parameters:"    
        Write-Host
        WriteMessage "App settings:"
        WriteMessage ($newAppSettings | Out-String )         
        WriteMessage "Connection Strings:"
        $newAppConnectionStrings.GetEnumerator()  | ForEach-Object { 
            WriteMessage ("'$($_.Name)' connection string params:")
            WriteMessage ($_.Value | Out-String )  
        }

        WriteMessage "Azure Web App (Function App) configuration started. Please wait..."
        if ($newAppSettings.Count -ne 0  -and $newAppConnectionStrings.Count -ne 0 ) {
            Set-AzWebApp `
                -AppSettings $newAppSettings `
                -ConnectionStrings $newAppConnectionStrings `
                -Name $WebAppName `
                -ResourceGroupName $ResourceGroupName  | Out-Null
        }
        else {
            if ($newAppSettings.Count -ne 0 ) {
                Set-AzWebApp `
                    -AppSettings $newAppSettings `
                    -Name $WebAppName `
                    -ResourceGroupName $ResourceGroupName  | Out-Null
            }

            if ($newAppConnectionStrings.Count -ne 0 ) {
                Set-AzWebApp `
                    -ConnectionStrings $newAppConnectionStrings `
                    -Name $WebAppName `
                    -ResourceGroupName $ResourceGroupName  | Out-Null
            }
        }
        WriteMessage "Azure Web App (Function App) configuration done!"

        return $true
    }
    catch {
        WriteError ($Error[0] | Out-String)
        WriteError "Azure Web App (Function App) configuration was interrupted due to error!" 
           
        return $false
    } 
    
}

function TryUploadCertificate {
    param (
        [Parameter(Mandatory = $true)][string] $ResourceGroupName,
        [Parameter(Mandatory = $true)][string] $WebAppName,        
        [Parameter(Mandatory = $true)][string] $CertificateFilePath,
        [Parameter(Mandatory = $true)][string] $CertificatePassword
    )     
    try {    
        WriteMessage "Upload certificate for Azure Web App (Function App) '$($WebAppName)'."  
        WriteMessage "Certificate (.PFX) file - $($CertificateFilePath)"        
        WriteMessage "Certificate password - $($CertificatePassword)"
        
        WriteMessage "Certificate uploading started. Please wait..."

        New-AzWebAppSSLBinding `
            -WebAppName $WebAppName `
            -Name "$($WebAppName).azurewebsites.net" `
            -ResourceGroupName $ResourceGroupName  `
            -CertificateFilePath $CertificateFilePath `
            -CertificatePassword $CertificatePassword `
            -SslState Disabled
        
        WriteMessage "Certificate uploaded!"        

        return $true
    }
    catch {        
        WriteError ($Error[0] | Out-String)
        WriteError "Certificate uploading for Azure Web App was interrupted due to error!"  

        return $false
    }
}

function TryDeployWebAppZip {
    Param(
        [Parameter(Mandatory = $true)][string]$WebAppName,
        [Parameter(Mandatory = $true)][string]$ResourceGroupName,
        [Parameter(Mandatory = $true)][string]$ZipArchivePath
    )  
    
    try {
        WriteMessage "Azure Web App (Function App) ZIP deploy started..." 
        Stop-AzWebApp -ResourceGroupName $ResourceGroupName -Name $WebAppName | Out-Null
        WriteMessage "Azure Web App (Function App) $($WebAppName) stopped..." 
        Publish-AzWebApp -ResourceGroupName $ResourceGroupName -Name $WebAppName -ArchivePath $ZipArchivePath -Force | Out-Null
        WriteMessage "Azure Web App (Function App) $($WebAppName) deployed using ZIP deployment"
        Start-AzWebApp -ResourceGroupName $ResourceGroupName -Name $WebAppName | Out-Null
        WriteMessage "Azure Web App (Function App) $($WebAppName) started..."
        return $true
    }
    catch {
        WriteError ($Error[0] | Out-String)
        WriteError "Certificate uploading for Azure Web App was interrupted due to error!"  

        return $false
    } 
}