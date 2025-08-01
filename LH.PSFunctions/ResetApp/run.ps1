using namespace System.Net

#Input bindings are passed in via param block.
param($Request, $TriggerMetadata)
$FUNC_PREFIX = "RESET_APP"


#for quick loggings
function LogInfo {
    param([string]$Text)
    Write-Information "$($FUNC_PREFIX). $($Text)"
}

LogInfo "Reset app requested"


try {
    LogInfo "Trying to stop process."
    Stop-Process -Name "w3wp" 
    LogInfo "Process stopped."
}
catch {
    $ErrorMessage = $_.Exception.Message 
    LogWarning "Error happened Stop-Process $($ErrorMessage)"
}
