param(
    [string]$RepositoryName = "JellyfinFaceRecognition",
    [string]$Description = "Jellyfin plugin that recognizes actors in paused video frames using DeepFace.",
    [string]$Branch = "main"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$tokenPath = Join-Path $root "token.txt"
if (-not (Test-Path -LiteralPath $tokenPath)) {
    throw "token.txt was not found."
}

$token = (Get-Content -LiteralPath $tokenPath -Raw).Trim().Trim([char]0xFEFF).Trim('"').Trim("'")
if ($token.StartsWith("Bearer ", [System.StringComparison]::OrdinalIgnoreCase)) {
    $token = $token.Substring(7).Trim()
}

if ($token.StartsWith("token ", [System.StringComparison]::OrdinalIgnoreCase)) {
    $token = $token.Substring(6).Trim()
}

if ($token.IndexOf("=", [System.StringComparison]::Ordinal) -ge 0 -and -not $token.StartsWith("github_pat_", [System.StringComparison]::OrdinalIgnoreCase)) {
    $token = ($token -split "=", 2)[1].Trim().Trim('"').Trim("'")
}
if ([string]::IsNullOrWhiteSpace($token)) {
    throw "token.txt is empty."
}

$headers = @{
    Authorization = "Bearer $token"
    Accept = "application/vnd.github+json"
    "X-GitHub-Api-Version" = "2022-11-28"
    "User-Agent" = "JellyfinFaceRecognitionPublisher"
}

function Invoke-GitHub {
    param(
        [string]$Method,
        [string]$Uri,
        [object]$Body = $null,
        [switch]$AllowNotFound
    )

    try {
        if ($null -eq $Body) {
            return Invoke-RestMethod -Method $Method -Uri $Uri -Headers $headers
        }

        $json = $Body | ConvertTo-Json -Depth 100
        return Invoke-RestMethod -Method $Method -Uri $Uri -Headers $headers -Body $json -ContentType "application/json"
    } catch {
        $response = $_.Exception.Response
        if ($AllowNotFound -and $response) {
            $statusCode = [int]$response.StatusCode
            if ($statusCode -eq 404 -or $statusCode -eq 409) {
                return $null
            }
        }

        throw
    }
}

function Get-RelativePath {
    param(
        [string]$BasePath,
        [string]$TargetPath
    )

    $baseUri = New-Object System.Uri (($BasePath.TrimEnd('\') + '\'))
    $targetUri = New-Object System.Uri $TargetPath
    return [System.Uri]::UnescapeDataString($baseUri.MakeRelativeUri($targetUri).ToString()).Replace('/', '\')
}

$user = Invoke-GitHub -Method Get -Uri "https://api.github.com/user"
$owner = $user.login
$repo = Invoke-GitHub -Method Get -Uri "https://api.github.com/repos/$owner/$RepositoryName" -AllowNotFound

if ($null -eq $repo) {
    $repo = Invoke-GitHub -Method Post -Uri "https://api.github.com/user/repos" -Body @{
        name = $RepositoryName
        description = $Description
        private = $false
        auto_init = $false
    }
}

$ref = Invoke-GitHub -Method Get -Uri "https://api.github.com/repos/$owner/$RepositoryName/git/ref/heads/$Branch" -AllowNotFound
$baseCommitSha = $null
$baseTreeSha = $null
if ($null -eq $ref) {
    Invoke-GitHub -Method Put -Uri "https://api.github.com/repos/$owner/$RepositoryName/contents/.bootstrap" -Body @{
        message = "Initialize repository"
        content = [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes("bootstrap"))
        branch = $Branch
    } | Out-Null
    $ref = Invoke-GitHub -Method Get -Uri "https://api.github.com/repos/$owner/$RepositoryName/git/ref/heads/$Branch"
}

if ($null -ne $ref) {
    $baseCommitSha = $ref.object.sha
    $baseCommit = Invoke-GitHub -Method Get -Uri "https://api.github.com/repos/$owner/$RepositoryName/git/commits/$baseCommitSha"
    $baseTreeSha = $baseCommit.tree.sha
}

$excludedDirs = @(
    ".git",
    "bin",
    "obj",
    "artifacts",
    "TestResults",
    ".vs"
)

$excludedFiles = @(
    "token.txt"
)

$files = Get-ChildItem -LiteralPath $root -Recurse -File | Where-Object {
    $relative = Get-RelativePath -BasePath $root -TargetPath $_.FullName
    $parts = $relative -split "[\\/]"
    -not ($excludedFiles -contains $_.Name) -and
    -not ($parts | Where-Object { $excludedDirs -contains $_ })
}

$tree = @()
foreach ($file in $files) {
    $relativePath = (Get-RelativePath -BasePath $root -TargetPath $file.FullName).Replace("\", "/")
    $tree += @{
        path = $relativePath
        mode = "100644"
        type = "blob"
        content = [System.IO.File]::ReadAllText($file.FullName, [System.Text.Encoding]::UTF8)
    }
}

$treeBody = @{
    tree = @(
        @{
            path = ".bootstrap"
            mode = "100644"
            type = "blob"
            sha = $null
        }
    ) + $tree
}
if ($baseTreeSha) {
    $treeBody.base_tree = $baseTreeSha
}

$newTree = Invoke-GitHub -Method Post -Uri "https://api.github.com/repos/$owner/$RepositoryName/git/trees" -Body $treeBody

$commitBody = @{
    message = "Initial Jellyfin Face Recognition plugin"
    tree = $newTree.sha
}
if ($baseCommitSha) {
    $commitBody.parents = @($baseCommitSha)
}

$commit = Invoke-GitHub -Method Post -Uri "https://api.github.com/repos/$owner/$RepositoryName/git/commits" -Body $commitBody

if ($null -eq $ref) {
    Invoke-GitHub -Method Post -Uri "https://api.github.com/repos/$owner/$RepositoryName/git/refs" -Body @{
        ref = "refs/heads/$Branch"
        sha = $commit.sha
    } | Out-Null
} else {
    Invoke-GitHub -Method Patch -Uri "https://api.github.com/repos/$owner/$RepositoryName/git/refs/heads/$Branch" -Body @{
        sha = $commit.sha
        force = $false
    } | Out-Null
}

"Repository: https://github.com/$owner/$RepositoryName"
"Manifest: https://raw.githubusercontent.com/$owner/$RepositoryName/$Branch/manifest.json"
"Actions: https://github.com/$owner/$RepositoryName/actions"
