#Requires -Version 5.1
<#
.SYNOPSIS
    Creates a local root CA and the TLS certificates used by MedicalApp for local and Docker testing.

.DESCRIPTION
    Writes to ./certs (git-ignored):
      medical-ca.crt  - public root CA certificate (PEM). Clients trust it explicitly; it holds no private key.
      server.pfx      - Medical.GrpcService certificate (SANs: localhost, grpcservice)
      client.pfx      - Medical.Client certificate (SANs: localhost, client, medicalapp-client)

    The PFX password is never hard-coded: pass it with -Password or type it at the prompt,
    and put the same value into CERT_PASSWORD in .env.

.EXAMPLE
    pwsh -File makemedicalcerts.ps1
#>
[CmdletBinding()]
param(
    [Parameter()]
    [SecureString] $Password
)

$ErrorActionPreference = 'Stop'

if (-not $Password) {
    $Password = Read-Host -AsSecureString -Prompt 'PFX password (store it as CERT_PASSWORD in .env)'
}

Write-Host 'Creating certificates for self-signed testing'

$certsDir = Join-Path $PSScriptRoot 'certs'
if (-not (Test-Path $certsDir)) {
    New-Item -ItemType Directory -Path $certsDir | Out-Null
    Write-Host "Created directory: $certsDir"
}

$rootCert = New-SelfSignedCertificate -Type Custom -KeySpec Signature `
    -Subject 'CN=MedicalRootCA' `
    -FriendlyName 'Medical Root CA' `
    -KeyExportPolicy Exportable `
    -HashAlgorithm sha256 -KeyLength 4096 `
    -CertStoreLocation 'cert:\CurrentUser\My' `
    -KeyUsageProperty Sign `
    -KeyUsage CertSign `
    -TextExtension @('2.5.29.19={critical}{text}ca=1&pathlength=0') `
    -NotAfter (Get-Date).AddYears(5)

# GrpcService certificate: Server Authentication EKU; SANs: localhost + grpcservice (compose service name)
$serverCert = New-SelfSignedCertificate -Type Custom -KeySpec KeyExchange `
    -Subject 'CN=grpcservice' `
    -FriendlyName 'Medical GrpcService Cert' `
    -DnsName 'localhost', 'grpcservice' `
    -HashAlgorithm sha256 -KeyLength 2048 `
    -NotAfter (Get-Date).AddYears(2) `
    -CertStoreLocation 'cert:\CurrentUser\My' `
    -Signer $rootCert `
    -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.1')

# Client (web app) certificate: Server Authentication EKU (Kestrel serves HTTPS with it)
$clientCert = New-SelfSignedCertificate -Type Custom -KeySpec KeyExchange `
    -Subject 'CN=localhost' `
    -FriendlyName 'Medical Client Cert' `
    -DnsName 'localhost', 'client', 'medicalapp-client' `
    -HashAlgorithm sha256 -KeyLength 2048 `
    -NotAfter (Get-Date).AddYears(2) `
    -CertStoreLocation 'cert:\CurrentUser\My' `
    -Signer $rootCert `
    -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.1')

$serverPfx = Join-Path $certsDir 'server.pfx'
$clientPfx = Join-Path $certsDir 'client.pfx'
$caPem = Join-Path $certsDir 'medical-ca.crt'

Export-PfxCertificate -Cert $serverCert -FilePath $serverPfx -Password $Password | Out-Null
Export-PfxCertificate -Cert $clientCert -FilePath $clientPfx -Password $Password | Out-Null

# Public CA certificate only (no private key), PEM encoded
$base64 = [Convert]::ToBase64String($rootCert.RawData, 'InsertLineBreaks')
Set-Content -Path $caPem -Value "-----BEGIN CERTIFICATE-----`n$base64`n-----END CERTIFICATE-----" -Encoding ascii

# The CA private key must not outlive this script: remove it from the user store.
Remove-Item -Path "cert:\CurrentUser\My\$($rootCert.Thumbprint)"

Write-Host "server.pfx     -> $serverPfx (SANs: localhost, grpcservice)"
Write-Host "client.pfx     -> $clientPfx (SANs: localhost, client, medicalapp-client)"
Write-Host "medical-ca.crt -> $caPem (public root CA, trusted explicitly by Medical.Client)"
