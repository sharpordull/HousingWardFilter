# Writes a plugin listing (test/repo.json) and zip (test/latest.zip) for a test build of a branch.
param(
    [Parameter(Mandatory)] [string] $Branch,
    [Parameter(Mandatory)] [string] $Repository
)
$ErrorActionPreference = 'Stop'

$tag = 'test-' + ($Branch -replace '[^A-Za-z0-9._-]', '-')
$base = "https://github.com/$Repository/releases/download/$tag"

New-Item -ItemType Directory -Force test | Out-Null
Copy-Item WardTagFilter/bin/x64/Release/WardTagFilter/latest.zip test/latest.zip
Expand-Archive -Force test/latest.zip test/check
$built = Get-Content test/check/WardTagFilter.json -Raw | ConvertFrom-Json

$listing = (Get-Content repo.json -Raw | ConvertFrom-Json)[0]
$listing.Name = "$($listing.Name) ($Branch test)"
$listing.AssemblyVersion = $built.AssemblyVersion
foreach ($link in 'DownloadLinkInstall', 'DownloadLinkUpdate', 'DownloadLinkTesting') {
    $listing.$link = "$base/latest.zip"
}

# Dalamud expects a list, even for one plugin.
ConvertTo-Json -InputObject @($listing) -Depth 5 | Set-Content -Encoding utf8NoBOM test/repo.json
Get-Content test/repo.json

"tag=$tag" | Out-File -Append $env:GITHUB_OUTPUT
"link=$base/repo.json" | Out-File -Append $env:GITHUB_OUTPUT
