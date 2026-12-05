$ErrorActionPreference = 'Stop'
$folder = (Resolve-Path (Join-Path $PSScriptRoot '../bin/Release')).Path
[System.Reflection.Assembly]::LoadFrom((Join-Path $folder 'Serilog.dll')) | Out-Null
[System.Reflection.Assembly]::LoadFrom((Join-Path $folder 'Newtonsoft.Json.dll')) | Out-Null
[System.Reflection.Assembly]::LoadFrom((Join-Path $folder 'HB9-MultiTiouner.exe')) | Out-Null
$receiver = [QocastPlayer.Receiver.ReceiverService]::new([QocastPlayer.PlayerConfig]::new(), 'test', 0, $null, $null, $null, 0, $null, 0, 0)
try {
    $flags = [System.Reflection.BindingFlags]'Instance,NonPublic'
    $parserField = $receiver.GetType().GetField('_parser', $flags)
    $callback = $receiver.GetType().GetMethod('OnService', $flags)
    $receiver.Tune(10491500, 1500, $false)
    $old = $parserField.GetValue($receiver)
    $beacon = [opentuner.TSStatus]::new(); $beacon.ServiceName = 'A71A'
    $callback.Invoke($receiver, @($old, $beacon))
    if ($receiver.Service.ServiceName -ne 'A71A') { throw 'Initial station was not accepted' }
    $receiver.Tune(10499251, 333, $false)
    if ($null -ne $receiver.Service) { throw 'Station was not cleared on retune' }
    $callback.Invoke($receiver, @($old, $beacon))
    if ($null -ne $receiver.Service) { throw 'Old parser restored the previous station' }
    $new = $parserField.GetValue($receiver)
    $station = [opentuner.TSStatus]::new(); $station.ServiceName = 'NEW'
    $callback.Invoke($receiver, @($new, $station))
    if ($receiver.Service.ServiceName -ne 'NEW') { throw 'New station was not accepted' }
    $receiver.Park()
    $callback.Invoke($receiver, @($new, $station))
    if ($null -ne $receiver.Service) { throw 'Old station restored after parking' }
    'PASS: retune and park discard stale station identities'
} finally { $receiver.Dispose() }
