<#
.SYNOPSIS
Hexium tag and upload functions for build-release.ps1 - dot-source it after release-common.ps1

.DESCRIPTION
Hexium takes the same packages as Thunderstore through a copy of its upload API, described at
https://hexium.gg/api/docs/. A package's tags and where it's installed are set after it's submitted, through Hexium's
set-metadata call, since a new package starts out as client-only
#>

# Valheim's own subdomain, so a package goes to the Valheim community
$hexiumUrl = 'https://valheim.hexium.gg/'
$hexiumApi = $hexiumUrl + 'api/experimental/'
# Hexium shows where a mod is installed as one of its tags, and sets it from one of these values
$hexiumInstallLocations = @{
	'Client-only' = 'client'
	'Server-only' = 'server'
	'Client & Server' = 'both'
	'Client (& Server)' = 'client_opt_server'
}

<#
.SYNOPSIS
Splits a mod's Hexium tags into where it's installed and the rest

.PARAMETER lines
The lines of the mod's hexium-tags.txt - blank ones are ignored

.PARAMETER sharedTags
Tags added to every mod, e.g. the current game version's

.PARAMETER knownTags
The names of the community's tags

.OUTPUTS
An object with InstallLocation, as set-metadata takes it, and Tags, the other tags without duplicates
#>
function Split-HexiumTags([string[]]$lines, [string[]]$sharedTags, [string[]]$knownTags)
{
	$names = @($lines | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' })
	$names = @(($names + $sharedTags) | Select-Object -Unique)
	foreach ($name in $names)
	{
		if ($knownTags -cnotcontains $name)
		{
			throw ('"' + $name + '" is not a Hexium tag - the valid tags are ' + (($knownTags | Sort-Object) -join ', '))
		}
	}
	$locations = @($names | Where-Object { $hexiumInstallLocations.ContainsKey($_) })
	if ($locations.Count -ne 1)
	{
		throw ('Hexium tags need exactly one of ' + (($hexiumInstallLocations.Keys | Sort-Object) -join ', ') + ' - found ' + $locations.Count)
	}
	$tags = @($names | Where-Object { -not $hexiumInstallLocations.ContainsKey($_) })
	return([PSCustomObject]@{ InstallLocation = $hexiumInstallLocations[$locations[0]]; Tags = $tags })
}

<#
.SYNOPSIS
Reads a mod's Hexium tags and checks them against the community's tag list

.PARAMETER tagsFile
Path to the mod's hexium-tags.txt, with one tag per line as Hexium shows it, one of them being where it's installed

.PARAMETER sharedTags
Tags added to every mod, e.g. the current game version's

.PARAMETER community
The Hexium community, e.g. valheim

.OUTPUTS
An object with InstallLocation and Tags, from Split-HexiumTags
#>
function Get-HexiumTags([string]$tagsFile, [string[]]$sharedTags, [string]$community)
{
	if (-not (Test-Path $tagsFile))
	{
		throw ('No Hexium tags at ' + $tagsFile + ' - add one tag per line')
	}
	$known = @()
	$url = $hexiumApi + 'community/' + $community + '/category/'
	while ($url)
	{
		$page = Invoke-JsonApi 'GET' $url $null $null
		$known += @($page.results | ForEach-Object { $_.name })
		$url = $page.next
	}
	return(Split-HexiumTags (Get-Content $tagsFile -Encoding UTF8) $sharedTags $known)
}

<#
.SYNOPSIS
Checks whether a package version is already on Hexium

.PARAMETER token
The Hexium team's API token

.PARAMETER team
The team the package belongs to

.PARAMETER name
The package name

.PARAMETER version
The version

.OUTPUTS
True when the version exists
#>
function Test-HexiumVersion([string]$token, [string]$team, [string]$name, [string]$version)
{
	$headers = @{ Authorization = ('Bearer ' + $token) }
	$response = Invoke-Http 'GET' ($hexiumApi + 'package/' + $team + '/' + $name + '/' + $version + '/') $headers $null $null $null
	if ($response.StatusCode -eq 404)
	{
		return($false)
	}
	if (-not $response.Success)
	{
		throw ('Checking for ' + $team + '-' + $name + '-' + $version + ' on Hexium returned ' + $response.StatusCode + ': ' + $response.Text)
	}
	return($true)
}

<#
.SYNOPSIS
Uploads a package zip to Hexium and submits it

.PARAMETER token
The Hexium team's API token

.PARAMETER zipPath
Path to the package zip

.PARAMETER team
The team the package belongs to

.PARAMETER community
The Hexium community, e.g. valheim

.PARAMETER tags
The package's tags, without where it's installed

.OUTPUTS
True when Hexium is keeping the version hidden, e.g. until it has been scanned
#>
function Publish-HexiumPackage([string]$token, [string]$zipPath, [string]$team, [string]$community, [string[]]$tags)
{
	$uuid = Send-PackageZip $hexiumApi 'Hexium' $token $zipPath
	$submission = [ordered]@{
		author_name = $team
		communities = @($community)
		community_categories = @{ $community = @($tags) }
		categories = @()
		has_nsfw_content = $false
		upload_uuid = $uuid
	}
	$result = Invoke-JsonApi 'POST' ($hexiumApi + 'submission/submit/') @{ Authorization = ('Bearer ' + $token) } $submission
	return([bool]$result.hidden)
}

<#
.SYNOPSIS
Sets a package's tags and where it's installed on Hexium

.PARAMETER token
The Hexium team's API token

.PARAMETER team
The team the package belongs to

.PARAMETER name
The package name

.PARAMETER tags
The tags and install location, from Get-HexiumTags
#>
function Set-HexiumMetadata([string]$token, [string]$team, [string]$name, [object]$tags)
{
	$metadata = [ordered]@{ install_location = $tags.InstallLocation; categories = @($tags.Tags) }
	Invoke-JsonApi 'POST' ($hexiumUrl + 'api/mod/' + $team + '/' + $name + '/set-metadata') @{ Authorization = ('Bearer ' + $token) } $metadata | Out-Null
}
