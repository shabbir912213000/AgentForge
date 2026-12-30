# Fingerprint the implementation, configuration and checks independently of the evidence document.
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$paths = git ls-files --cached --others --exclude-standard -- src deploy tests contracts .config .github .node-version .editorconfig .gitignore .gitattributes AgentForge.slnx global.json Directory.Build.props Directory.Packages.props NuGet.Config
[array]::Sort($paths,[StringComparer]::Ordinal)
$hash = [Security.Cryptography.IncrementalHash]::CreateHash('SHA256')
foreach ($path in $paths) {
    $content = [IO.File]::ReadAllText((Resolve-Path -LiteralPath $path)).Replace("`r`n","`n")
    $hash.AppendData([Text.Encoding]::UTF8.GetBytes("$path`0$content`0"))
}
[Convert]::ToHexString($hash.GetHashAndReset())
$hash.Dispose()
