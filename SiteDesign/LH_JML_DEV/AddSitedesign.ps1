Param( 
    [Parameter(Mandatory = $false)]
    [string] $AdminSiteUrl = "https://pavelwmdev-admin.sharepoint.com/",
    [Parameter(Mandatory = $false)]
    [string] $LHLogicAppUrl = "https://prod-29.northeurope.logic.azure.com:443/workflows/5833495c031d49aeb4d1e7b786efa5f2/triggers/manual/paths/invoke?api-version=2016-10-01&sp=%2Ftriggers%2Fmanual%2Frun&sv=1.0&sig=bSKmxDB7R0-inxd1ZUVCgAOM3YnSnyzwNJBcWbtmGpw",
    [Parameter(Mandatory = $false)]
    [string] $JMLLogicAppUrl = "https://prod-41.northeurope.logic.azure.com:443/workflows/e61384a22d714185879f364be56d15f8/triggers/manual/paths/invoke?api-version=2016-10-01&sp=%2Ftriggers%2Fmanual%2Frun&sv=1.0&sig=9ryD_c647p6OJZoxiI7eCy6e5JJG6b2HrxRNLr-tkLc",
    [Parameter(Mandatory = $false)]
    [string] $ScriptTitle = "LHSiteScript",
    [Parameter(Mandatory = $false)]
    [string] $PreviousDesignTitle = "LH Site Design",
    [Parameter(Mandatory = $false)]
    [string] $NewDesignTitle = "IA Site - (JML&LH) Site Design",
    [Parameter(Mandatory = $false)] #Because design exist
    [string] $ExistingId = "c466b40a-16aa-4547-b3bf-315999071c90"
)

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


if (!!$ExistingId -and !!$PreviousDesignTitle -and !!$NewDesignTitle -and
    !!$LHLogicAppUrl -and !!$JMLLogicAppUrl -and !!$ScriptTitle -and !!$AdminSiteUrl) {
        
    WriteMessage "Execute script"


    $LHreplaceTemplate = "##LHLogicAppUrl##"
    $JMLreplaceTemplate = "##JMLLogicAppUrl##"


    $siteScriptFile = $PSScriptRoot + "\DesignScript.json"
    $siteDesignDescription = "LH and JML site design adding site to LH and JML processing lists"

    Connect-PnPOnline -Url $adminSiteUrl -UseWebLogin
    $scriptText = Get-Content $siteScriptFile -Raw

    $scriptText = $scriptText -replace "$LHreplaceTemplate", "$LHLogicAppUrl"
    $scriptText = $scriptText -replace "$JMLreplaceTemplate", "$JMLLogicAppUrl"

    $siteScript = Get-PnPSiteScript | Where-Object { $_.Title -eq $ScriptTitle }
    $siteDesigns = Get-PnPSiteDesign | Where-Object { $_.Title -eq $PreviousDesignTitle }

    if ($siteScript) {
        WriteMessage "Update Site script"
        $siteScript = Set-PnPSiteScript -Identity $siteScript -Content $scriptText
    }
    else {
        WriteMessage "Create Site script"
        $siteScript = Add-PnPSiteScript -Title $ScriptTitle -Content $scriptText | Select -First 1 Id
    }

    $siteDesign = $null
    if ($siteDesigns) { 
        if ($ExistingId) {
            WriteMessage "Get required site design by id"
            $siteDesign = $siteDesigns | Where-Object { $_.Id.ToString() -eq $ExistingId }  
            WriteMessage "Required site design found by id"
            $irrelevantDesigns = $siteDesigns | Where-Object { $_.Id.ToString() -ne $ExistingId }  
            if ($irrelevantDesigns) {
                WriteMessage "Remove irrelevant site design copies"
                $irrelevantDesigns | Remove-PnPSiteDesign -Force
            }
        }
        else {
            $siteDesign = $siteDesigns[0]
        }
    }

    if ($siteDesign) {
        $scriptIds = $siteDesign.SiteScriptIds | Where-Object { $_.Id -eq $siteScript }
        if (!$scriptIds -or $siteDesign.Title -ne $NewDesignTitle) {
            WriteMessage "Update site design"
            Set-PnPSiteDesign -Identity $siteDesign.Id -SiteScriptIds $siteScript.Id  -Title $NewDesignTitle -WebTemplate CommunicationSite -Description $siteDesignDescription -ErrorAction Stop
            WriteMessage "Done"
        }
    }
    else {
        WriteMessage "Create site design"
        Add-PnPSiteDesign -SiteScriptIds $siteScript.Id -Title $NewDesignTitle -WebTemplate CommunicationSite  -Description $siteDesignDescription -ErrorAction Stop
        WriteMessage "Done"
    }


}
else {
    WriteMessage "VALIDATE PARAMETERS"
}