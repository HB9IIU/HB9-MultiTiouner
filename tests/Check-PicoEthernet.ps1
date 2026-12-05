$ErrorActionPreference = 'Stop'
$source = Get-Content (Join-Path $PSScriptRoot '../Receiver/PicoEthernetProtocol.cs') -Raw
$type = Add-Type -TypeDefinition $source -PassThru | Where-Object { $_.Name -eq 'PicoEthernetProtocol' }
$flags = [System.Reflection.BindingFlags]'Static,NonPublic'
$parse = $type.GetMethod('ParseBroadcast', $flags)
$tune = $type.GetMethod('TuneCommand', $flags)
$broadcast = "PicoTuner Broadcast`nPico Serial E6601234`nIP Address 192.168.77.191`nBoard type PicoTuner`nSoftware ptwh0v2c`nMode WinterHill`nBase IP Port 9904`n"
$result = $parse.Invoke($null, @($broadcast))
if ($null -eq $result) { throw 'Valid broadcast rejected' }
if ($null -ne $parse.Invoke($null, @($broadcast.Replace('WinterHill','other')))) { throw 'Invalid mode accepted' }
$command = $tune.Invoke($null, @([int]9904,[int]2,[long]10491500,[long]9750000,[uint32]1500))
if ($command -ne "[to@wh] rcv=6,freq=10491500,offset=9750000,srate=1500,fplug=A`n") { throw "Wrong tune command: $command" }
'PASS: Ethernet broadcast and tune command'
