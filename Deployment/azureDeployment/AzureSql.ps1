$ErrorActionPreference = "Stop"

$scriptPath = Split-Path -Parent -Path $MyInvocation.MyCommand.Definition
. "$(Resolve-Path ($scriptPath+"\Common.ps1"))"

#Constants
$armSqlTemplatePath = $(Resolve-Path ($scriptPath + "\templates\sql.json"))

function TryCreateSqlServerAndDatabaseByTemplate {
    param (
        [Parameter(Mandatory = $true)][string] $ResourceGroupName,
        [Parameter(Mandatory = $true)][string] $SqlServerAdminLogin,
        [Parameter(Mandatory = $true)][string] $SqlServerAdminPassword,
        [Parameter(Mandatory = $true)][string] $SqlDatabaseName,
        [Parameter(Mandatory = $true)][string] $SqlServerName
    )           
               
    try {
        $ParametersObj = @{
            administratorLogin         = $SqlServerAdminLogin
            administratorLoginPassword = $SqlServerAdminPassword
            databaseName               = $SqlDatabaseName
            serverName                 = $SqlServerName
        }
        
        WriteMessage "Azure SQL Server/Database creation started..." 
        WriteMessage "ARM template will be used with parameters:" 
        WriteMessage ($ParametersObj | Out-String )        
        WriteMessage "Creation might take few minutes. Please wait..."

        $res = New-AzResourceGroupDeployment `
            -ResourceGroupName $ResourceGroupName `
            -TemplateFile $armSqlTemplatePath `
            -TemplateParameterObject $ParametersObj `

        WriteMessage "Azure SQL Server/Database creation finished with status: $($res.ProvisioningState)..."  

        return ($null -ne $res -and $res.ProvisioningState -ne 'Failed')
    }
    catch {              
        WriteError ($Error[0] | Out-String)
        WriteError "Azure SQL Server/Database creation was interrupted due to error!"        

        return $false
    }    
}

#Overall functions
function EnsureSQLConfiguration {
    param (
        [Parameter(Mandatory = $true)][string] $ResourceGroupName,
        [Parameter(Mandatory = $true)][string] $SqlDatabaseName,
        [Parameter(Mandatory = $true)][string] $SqlServerName,
        [Parameter(Mandatory = $true)][string] $SqlServerFirewallRuleName        
    )  

    try {
        WriteMessage "Azure Sql Server '$($SqlServerName)' access checking..."
        Get-AzSqlServer -ResourceGroupName $ResourceGroupName -ServerName $SqlServerName
        WriteMessage "Azure Sql Server '$($SqlServerName)' access checked..."

        WriteMessage "Azure Sql database '$($SqlDatabaseName)' access checking..."
        Get-AzSqlDatabase  -ResourceGroupName $ResourceGroupName -DatabaseName $SqlDatabaseName -ServerName $SqlServerName
        WriteMessage "Azure Sql database '$($SqlDatabaseName)' access checked..."

        WriteMessage "Client IP address loading..."
        $clientIp = Invoke-WebRequest 'https://api.ipify.org' | Select-Object -ExpandProperty Content
        WriteMessage "Your IP address: $($clientIp)"

        WriteMessage "Azure Sql Server firewall rule '$($SqlServerFirewallRuleName)' loading..."
        $rule = Get-AzSqlServerFirewallRule  `
            -FirewallRuleName $SqlServerFirewallRuleName    `
            -ServerName $SqlServerName  `
            -ResourceGroupName $ResourceGroupName `
            -ErrorAction SilentlyContinue
        if ($null -eq $rule) {
            WriteMessage "Azure Sql Server firewall rule '$($SqlServerFirewallRuleName)' not found."
            WriteMessage "Generate new Azure Sql Server firewall rule '$($SqlServerFirewallRuleName)' for your IP address '$($clientIp)'..."
            New-AzSqlServerFirewallRule  `
                -FirewallRuleName $SqlServerFirewallRuleName `
                -ServerName $SqlServerName `
                -ResourceGroupName $ResourceGroupName ` -StartIpAddress $clientIp `
                -EndIpAddress $clientIp | Out-Null

            WriteMessage "New Azure Sql Server firewall rule '$($SqlServerFirewallRuleName)' generated..."
        }
        else {
            WriteMessage "Ensure new Azure Sql Server firewall rule '$($SqlServerFirewallRuleName)' for your IP address '$($clientIp)'..."
            Set-AzSqlServerFirewallRule `
                -FirewallRuleName $SqlServerFirewallRuleName `
                -ServerName $SqlServerName `
                -ResourceGroupName $ResourceGroupName `
                -StartIpAddress $clientIp `
                -EndIpAddress $clientIp | Out-Null

            WriteMessage "New Azure Sql Server firewall rule '$($SqlServerFirewallRuleName)' updated..."
        }          
        WriteMessage "Azure SQL Server/Database configuration checking done!"
        return $true
    }
    catch {
        WriteError ($Error[0] | Out-String) 
        WriteError "Azure SQL Server/Database configuration checking failed!"
        return $false
    }
}

function TryRunSQLScript {
    param (
        [Parameter(Mandatory = $true)][string] $ResourceGroupName,
        [Parameter(Mandatory = $true)][string] $SqlServerAdminLogin,
        [Parameter(Mandatory = $true)][string] $SqlServerAdminPassword,
        [Parameter(Mandatory = $true)][string] $SqlDatabaseName,
        [Parameter(Mandatory = $true)][string] $SqlServerName,
        [Parameter(Mandatory = $true)][string] $SqlServerFirewallRuleName,
        [Parameter(Mandatory = $true)][string] $ScriptPath
    )  

    try {       
        $sqlStatus = EnsureSQLConfiguration `
            -ResourceGroupName $ResourceGroupName `
            -SqlDatabaseName $SqlDatabaseName `
            -SqlServerName $SqlServerName `
            -SqlServerFirewallRuleName $SqlServerFirewallRuleName
    
        if ($sqlStatus) {

            WriteMessage "Invoke SQL script by file path $($ScriptPath)..." 
            Invoke-Sqlcmd  `
                -ServerInstance "$($SQLServerName).database.windows.net" `
                -Database $SqlDatabaseName `
                -Username $SqlServerAdminLogin `
                -Password $SqlServerAdminPassword `
                -InputFile $ScriptPath

            return $true
        }
        else {
            return $false
        }
    }
    catch {
        WriteError ($Error[0] | Out-String) 
        WriteError "SQL Script execution for Azure SQL database was interrupted due to error!"
        
        return $false
    }
}


function TryRunSQLQuery {
    param (
        [Parameter(Mandatory = $true)][string] $ResourceGroupName,
        [Parameter(Mandatory = $true)][string] $SqlServerAdminLogin,
        [Parameter(Mandatory = $true)][string] $SqlServerAdminPassword,
        [Parameter(Mandatory = $true)][string] $SqlDatabaseName,
        [Parameter(Mandatory = $true)][string] $SqlServerName,
        [Parameter(Mandatory = $true)][string] $SqlServerFirewallRuleName,
        [Parameter(Mandatory = $true)][string] $Query
    )  

    try {       
        $sqlStatus = EnsureSQLConfiguration `
            -ResourceGroupName $ResourceGroupName `
            -SqlDatabaseName $SqlDatabaseName `
            -SqlServerName $SqlServerName `
            -SqlServerFirewallRuleName $SqlServerFirewallRuleName
    
        if ($sqlStatus) {

            WriteMessage "Invoke SQL query - '$($Query)'" 
            Invoke-Sqlcmd `
                -ServerInstance "$($SQLServerName).database.windows.net" `
                -Database $SqlDatabaseName `
                -Username $SqlServerAdminLogin `
                -Password $SqlServerAdminPassword `
                -Query $Query

            return $true
        }
        else {
            return $false
        }
    }
    catch {
        Write-Error $Error[0]
        WriteWarning "SQL Query execution for Azure SQL database was interrupted due to error!"

        return $false
    }    
}
