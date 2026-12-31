<#
.SYNOPSIS
取得並驗證用來建置 NuGet 套件的 Git 標籤。
.DESCRIPTION
GitHub Actions 採用觸發工作流程的標籤。本機只接受目前提交上唯一的 v* 標籤。
缺少標籤、版本不明確或格式不符時拋出錯誤，避免 NuGet 正規化後產生不同的版號。
.OUTPUTS
包含小寫 v 前綴的版本標籤，可傳給 MSBuild 的 MilestonesGitTag 屬性。
#>
#requires -Version 7.0
$ErrorActionPreference = 'Stop'

if ($env:GITHUB_ACTIONS -eq 'true') {
    if ($env:GITHUB_REF_TYPE -ne 'tag') {
        throw '只有 Git 標籤可以產生套件版本。'
    }
    $tag = $env:GITHUB_REF_NAME
} else {
    $tags = @(git -C $PSScriptRoot tag --points-at HEAD --list 'v*')
    if ($LASTEXITCODE -ne 0 -or $tags.Count -ne 1) {
        throw '目前提交必須有且只有一個 v* 版本標籤。'
    }
    $tag = $tags[0]
}

# 限制為完整的三段版本及選填的預覽識別碼，排除 NuGet 套件檔名會省略的組建中繼資料。
$version = $null
if ($tag -cnotmatch '^v[0-9][0-9A-Za-z.-]*$' -or
    -not [semver]::TryParse($tag.Substring(1), [ref]$version) -or
    $tag -cne "v$version") {
    throw '版本標籤須符合 v1.2.3 或 v1.2.3-preview.1 格式。'
}
$tag
