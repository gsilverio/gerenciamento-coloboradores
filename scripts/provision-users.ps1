<#
.SYNOPSIS
    Cria ADMINISTRADORES DA PLATAFORMA na API em execução e já define a senha escolhida, sem troca pendente.

.DESCRIPTION
    Usa os próprios endpoints da API: POST /api/v1/users (com X-Provisioning-Key), login com a senha inicial
    aleatória e troca para a senha informada. Nenhuma senha fica no repositório: ela é lida de -Password,
    da variável USERS_PASSWORD ou de TEST_USER_PASSWORD em .env.local (ignorado pelo Git).
    Usuário já existente é ignorado (409). Depois de provisionar, deixe PROVISIONING_KEY vazia e recrie o contêiner.
    Desde o multi-tenant (16/11/2026) o provisionamento cria só administradores da plataforma, sem acesso a empresas;
    usuários de empresa são incluídos por POST /api/v1/tenant/members (Owner/Admin) ou pela plataforma.

.EXAMPLE
    powershell -File scripts/provision-users.ps1 -BaseUrl http://localhost:8080 -ProvisioningKey $env:PROVISIONING_KEY
#>
[CmdletBinding()]
param(
    [string]$BaseUrl = 'http://localhost:8080',
    [Parameter(Mandatory = $true)][string]$ProvisioningKey,
    [string]$Password
)

$ErrorActionPreference = 'Stop'
$root = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))

# Administradores da plataforma: e-mail e nome de exibição. Os e-mails abaixo já existem em produção como Owners da
# Coordenação Yuri (o script os ignora com 409); para tornar um deles administrador da plataforma, ver docs/planejamento-multi-tenant.md.
# Acentos via [char]: o Windows PowerShell 5.1 lê .ps1 sem BOM como Windows-1252 e corromperia o literal ("SilvÃ©rio").
$users = @(
    @{ Email = 'gsilverio@teste'; DisplayName = "Guilherme Silv$([char]0x00E9)rio" },
    @{ Email = 'laine.uri@teste'; DisplayName = 'Laine Uri' }
)

if (-not $Password) { $Password = $env:USERS_PASSWORD }
if (-not $Password) {
    $envFile = Join-Path $root '.env.local'
    if (Test-Path $envFile) {
        $line = [System.IO.File]::ReadAllLines($envFile, [System.Text.Encoding]::UTF8) | Where-Object { $_ -match '^TEST_USER_PASSWORD=' } | Select-Object -First 1
        if ($line) { $Password = $line.Substring('TEST_USER_PASSWORD='.Length) }
    }
}
if (-not $Password) { throw 'Informe a senha (-Password, USERS_PASSWORD ou TEST_USER_PASSWORD em .env.local).' }

function Invoke-Api([string]$Path, [hashtable]$Body, [hashtable]$Headers = @{}) {
    $json = [System.Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Compress))
    try {
        $response = Invoke-WebRequest -Uri "$BaseUrl/api/v1$Path" -Method Post -Body $json -ContentType 'application/json; charset=utf-8' -Headers $Headers -UseBasicParsing
        return @{ Status = [int]$response.StatusCode; Body = ($response.Content | ConvertFrom-Json) }
    } catch [System.Net.WebException] {
        $status = [int]$_.Exception.Response.StatusCode
        $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream(), [System.Text.Encoding]::UTF8)
        $text = $reader.ReadToEnd()
        return @{ Status = $status; Body = $(if ($text) { $text | ConvertFrom-Json } else { $null }) }
    }
}

foreach ($user in $users) {
    $initial = 'inicial ' + [Guid]::NewGuid().ToString('N')
    $created = Invoke-Api '/users' @{ email = $user.Email; displayName = $user.DisplayName; initialPassword = $initial } @{ 'X-Provisioning-Key' = $ProvisioningKey }
    if ($created.Status -eq 409) { Write-Output "$($user.Email): já existe, mantido como está."; continue }
    if ($created.Status -ne 201) { throw "$($user.Email): provisionamento falhou ($($created.Status)): $($created.Body.detail)" }

    $login = Invoke-Api '/auth/login' @{ email = $user.Email; password = $initial }
    if ($login.Status -ne 200) { throw "$($user.Email): login inicial falhou ($($login.Status))." }

    $changed = Invoke-Api '/auth/change-password' @{ currentPassword = $initial; newPassword = $Password } @{ Authorization = "Bearer $($login.Body.accessToken)" }
    if ($changed.Status -ne 200) { throw "$($user.Email): definição da senha falhou ($($changed.Status)): $($changed.Body.detail)" }

    Write-Output "$($user.Email): criado com a senha definida (sem troca pendente)."
}
