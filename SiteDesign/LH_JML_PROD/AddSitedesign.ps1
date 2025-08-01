Param( 
    [Parameter(Mandatory = $false)]
    [string] $AdminSiteUrl = "",
    [Parameter(Mandatory = $false)]
    [string] $LHLogicAppUrl = "",
    [Parameter(Mandatory = $false)]
    [string] $JMLLogicAppUrl = "",
    [Parameter(Mandatory = $false)]
    [string] $ScriptTitle = "LHSiteScript",
    [Parameter(Mandatory = $false)]
    [string] $PreviousDesignTitle = "LH Site Design",
    [Parameter(Mandatory = $false)]
    [string] $NewDesignTitle = "IA Site - (JML&LH) Site Design",
    [Parameter(Mandatory = $false)] 
    [string] $ExistingId = "7d3924de-63e7-4631-9882-bb6635be59b3" #PROD ID here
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