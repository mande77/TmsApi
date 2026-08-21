$logDir = 'C:\Users\CSUG\Desktop\tms-fresh\.freebuff'
$log = Join-Path $logDir 'preview-c092bd9b-8a7a-491e-9d3b-d5de60823a5d.log'
$logErr = Join-Path $logDir 'preview-c092bd9b-8a7a-491e-9d3b-d5de60823a5d.log.err'
$p = Start-Process -FilePath 'npm.cmd' `
  -ArgumentList 'run','start' `
  -WorkingDirectory 'C:\Users\CSUG\Desktop\tms-fresh\tms-client' `
  -RedirectStandardOutput $log `
  -RedirectStandardError $logErr `
  -WindowStyle Hidden -PassThru
Write-Output $p.Id
