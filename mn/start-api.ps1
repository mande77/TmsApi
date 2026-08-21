$logDir = 'C:\Users\CSUG\Desktop\tms-fresh\.freebuff'
$p = Start-Process -FilePath 'dotnet.exe' `
  -ArgumentList 'run','--project','TmsApi.Api','--launch-profile','http' `
  -WorkingDirectory 'C:\Users\CSUG\Desktop\tms-fresh' `
  -RedirectStandardOutput (Join-Path $logDir 'api.log') `
  -RedirectStandardError (Join-Path $logDir 'api.log.err') `
  -WindowStyle Hidden -PassThru
Write-Output $p.Id
