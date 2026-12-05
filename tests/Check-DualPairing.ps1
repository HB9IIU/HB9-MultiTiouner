$ErrorActionPreference = 'Stop'
$source = Get-Content (Join-Path $PSScriptRoot '../Receiver/DualStreamPairing.cs') -Raw
$type = Add-Type -TypeDefinition $source -PassThru
$method = $type.GetMethod('Unambiguous', [System.Reflection.BindingFlags]'Static,NonPublic')
function CheckPair([string[]]$boards, [string[]]$streams, [int]$expected) {
    $result = $method.Invoke($null, [object[]]@($boards, $streams))
    if ($result.Count -ne $expected) { throw "Unexpected pairing count: $($result.Count)" }
}
CheckPair @('board-a') @('stream-a') 1
CheckPair @('board-a','board-b') @('stream-a') 0
CheckPair @('board-a') @('stream-a','stream-b') 0
CheckPair @('board-a') @() 0
Write-Output 'PASS: unique and ambiguous pairing cases'

