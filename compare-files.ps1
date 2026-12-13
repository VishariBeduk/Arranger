# Compares files the way FileIndexer and Arranger's Check do:
# size from the folder listing, size from the open file, SHA-256 of the first 10 KB, and SHA-256 of the whole file.
# Usage: .\compare-files.ps1 'E:\Photos\A\DSC_2933.jpg' 'E:\Photos\B\DSC_2933.jpg'
param([Parameter(Mandatory, ValueFromRemainingArguments)] [string[]] $Paths)

foreach ($p in $Paths) {
    $item = Get-Item -LiteralPath $p
    $buffer = [byte[]]::new(10240)
    $stream = [IO.File]::Open($item.FullName, 'Open', 'Read', 'ReadWrite')
    try {
        $read = $stream.ReadAtLeast($buffer, 10240, $false)
        $openSize = $stream.Length
        $stream.Position = 0
        $full = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)).ToLower()
    }
    finally { $stream.Close() }
    $head = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([ReadOnlySpan[byte]]::new($buffer, 0, $read))).ToLower()
    [pscustomobject]@{
        Path       = $item.FullName
        ListedSize = $item.Length
        OpenSize   = $openSize
        Checksum   = $head
        FullHash   = $full
    }
}
