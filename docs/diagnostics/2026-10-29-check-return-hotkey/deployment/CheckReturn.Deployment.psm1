# The Node entry owns all runtime gates and mandatory recovery.
function Get-CheckReturnCommand {
    'node C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-check-return-hotkey\deployment\Deploy-CheckReturn.cjs --deploy --manifest C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\check-return-deployment-prep\verified-release.json'
}
Export-ModuleMember -Function Get-CheckReturnCommand
