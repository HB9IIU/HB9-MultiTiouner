$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
[Reflection.Assembly]::LoadFrom((Join-Path $root 'dist/heard-check/Newtonsoft.Json.dll')) | Out-Null
$source = (Get-Content (Join-Path $root 'Control/HeardLog.cs') -Raw).Replace('internal sealed class HeardLog','public sealed class HeardLog').Replace('internal sealed class Entry','public sealed class Entry').Replace('internal sealed class Period','public sealed class Period').Replace('internal sealed class Store','public sealed class Store')
$stub = 'namespace Serilog { public static class Log { public static void Warning(System.Exception ex, string text) {} } }'
Add-Type -TypeDefinition ($source + $stub) -ReferencedAssemblies (Join-Path $root 'dist/heard-check/Newtonsoft.Json.dll')
$path = Join-Path ([IO.Path]::GetTempPath()) ('heard-test-' + [guid]::NewGuid().ToString('N') + '.json')
try {
  $log = [QocastPlayer.Control.HeardLog]::new($path)
  $start = [DateTime]::SpecifyKind([datetime]'2026-01-01T12:00:00',[DateTimeKind]::Utc)
  $e = [QocastPlayer.Control.HeardLog+Entry]::new(); $e.callsign='HB9TEST'; $e.name='HB9TEST'; $e.mhz=10494; $e.srKs=333; $e.merSum=8.9; $e.strengthCount=1; $e.strengthSum=-2
  $samples = [System.Collections.Generic.List[QocastPlayer.Control.HeardLog+Entry]]::new(); $samples.Add($e)
  for($i=0;$i -lt 20;$i++) { $log.Tick($start.AddSeconds($i), $samples, $true) }
  $snap = $log.Snapshot(); if($snap.entries.Count -ne 1 -or $snap.listening.Count -ne 1) { throw 'Active station or listening interval missing' }
  $log.Close(); $again = [QocastPlayer.Control.HeardLog]::new($path); if($again.Snapshot().entries.Count -ne 1) { throw 'History not persisted' }
  'PASS: station capture, listening interval and persistence'
} finally { Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue }
