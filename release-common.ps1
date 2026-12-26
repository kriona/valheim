<#
.SYNOPSIS
Functions shared by build-release.ps1, build-bbcode.ps1 and stats.ps1 - dot-source it rather than running it

.DESCRIPTION
Reads the root README's "## Mods" table, the GitHub repository from the origin remote and secrets from .env, builds the
sections every mod's descriptions share, and sends HTTP requests to the Thunderstore, Hexium and Nexus Mods APIs
#>

<#
.SYNOPSIS
Splits a Markdown table row into its trimmed cells

.PARAMETER line
The table row, e.g. "| a | b |"

.OUTPUTS
The cells' text
#>
function Split-TableRow([string]$line)
{
	$cells = $line.Trim().Trim('|').Split('|')
	return(,($cells | ForEach-Object { $_.Trim() }))
}

<#
.SYNOPSIS
Reads the table under the "## Mods" heading in the root README.md

.DESCRIPTION
Each row is "| [Name](Folder) | Description | Nexus Mods link | Thunderstore link | Hexium link |", where the link cells
can be empty for a mod that has no page yet

.PARAMETER readmeFile
Path to the root README.md

.OUTPUTS
An object per mod with Folder, Name, Description, NexusUrl, ThunderstoreUrl and HexiumUrl, where a URL is an empty string
when its cell has no link
#>
function Get-ModList([string]$readmeFile)
{
	$mods = @()
	$inSection = $false
	$rowIndex = 0
	foreach ($line in Get-Content $readmeFile -Encoding UTF8)
	{
		if ($line -match '^## ')
		{
			if ($inSection)
			{
				break
			}
			$inSection = ($line.Trim() -eq '## Mods')
			continue
		}
		if (-not $inSection -or $line -notmatch '^\s*\|')
		{
			continue
		}
		$rowIndex++
		# The first two rows are the header and the separator
		if ($rowIndex -le 2)
		{
			continue
		}
		$cells = Split-TableRow $line
		if ($cells[0] -notmatch '^\[([^\]]+)\]\(([^)]+)\)$')
		{
			throw ('Expected "[Name](Folder)" in the Mods table: ' + $cells[0])
		}
		$name = $matches[1]
		$folder = $matches[2].Trim('/')
		$urls = @('', '', '')
		for ($i = 0; $i -lt $urls.Count; $i++)
		{
			if ($cells.Count -gt ($i + 2) -and $cells[$i + 2] -match 'https?://[^)\s]+')
			{
				$urls[$i] = $matches[0]
			}
		}
		$mods += [PSCustomObject]@{ Folder = $folder; Name = $name; Description = $cells[1]; NexusUrl = $urls[0]; ThunderstoreUrl = $urls[1]; HexiumUrl = $urls[2] }
	}
	return(,$mods)
}

<#
.SYNOPSIS
Reads the GitHub owner and repository from the origin remote

.PARAMETER root
The repository's root folder

.OUTPUTS
An object with Owner and Repo
#>
function Get-GitHubRepo([string]$root)
{
	$remote = (git -C $root remote get-url origin).Trim()
	if ($remote -notmatch 'github\.com[:/]([^/]+)/(.+?)(\.git)?$')
	{
		throw ('The origin remote is not a GitHub repository: ' + $remote)
	}
	return([PSCustomObject]@{ Owner = $matches[1]; Repo = $matches[2] })
}

<#
.SYNOPSIS
Builds the URL of a mod's open issues on GitHub - those with its "Mod: <Mod>" label

.PARAMETER gitHub
The repository, from Get-GitHubRepo

.PARAMETER mod
The mod's folder name

.OUTPUTS
The URL
#>
function Get-ModIssuesUrl([object]$gitHub, [string]$mod)
{
	return('https://github.com/' + $gitHub.Owner + '/' + $gitHub.Repo + '/issues?q=is%3Aissue+state%3Aopen+label%3A%22Mod%3A+' + $mod + '%22')
}

<#
.SYNOPSIS
Builds the "Issues?" and "Source" sections added to every mod's Nexus Mods description and package READMEs

.PARAMETER issuesUrl
URL of the mod's issues on GitHub, from Get-ModIssuesUrl

.PARAMETER treeUrl
URL of the mod's folder on GitHub, used for the source link

.PARAMETER nexusUrl
URL of the mod's page on Nexus Mods - the line about its Posts tab is left out when empty

.OUTPUTS
The sections' Markdown lines
#>
function Get-SupportSections([string]$issuesUrl, [string]$treeUrl, [string]$nexusUrl)
{
	$lines = @('## Issues?', '', ('- Submit issues on [GitHub](' + $issuesUrl + ')'))
	if ($nexusUrl -ne '')
	{
		$lines += ('- I try to keep on top of issues written on the [Nexus Mods forums](' + $nexusUrl + '?tab=posts)')
	}
	$lines += @('', '## Source', '', ('The source code is on [GitHub](' + $treeUrl + ').'))
	return(,$lines)
}

<#
.SYNOPSIS
Reads a secret from an environment variable, or failing that from the .env file in the repository's root

.DESCRIPTION
The .env file holds "KEY=value" lines, with blank lines and lines starting with # ignored. An environment variable of the
same name takes precedence

.PARAMETER root
The repository's root folder

.PARAMETER name
The variable's name, e.g. THUNDERSTORE_TOKEN

.OUTPUTS
The value, or an empty string when it isn't set
#>
function Get-Secret([string]$root, [string]$name)
{
	$value = [Environment]::GetEnvironmentVariable($name)
	if ($value)
	{
		return($value.Trim())
	}
	$envFile = Join-Path $root '.env'
	if (-not (Test-Path $envFile))
	{
		return('')
	}
	foreach ($line in Get-Content $envFile -Encoding UTF8)
	{
		$line = $line.Trim()
		if ($line -eq '' -or $line.StartsWith('#'))
		{
			continue
		}
		$index = $line.IndexOf('=')
		if ($index -gt 0 -and $line.Substring(0, $index).Trim() -eq $name)
		{
			return($line.Substring($index + 1).Trim())
		}
	}
	return('')
}

<#
.SYNOPSIS
Sends an HTTP request

.DESCRIPTION
Uses HttpClient rather than Invoke-WebRequest, since presigned upload URLs need exact control over the content headers
and Invoke-WebRequest in Windows PowerShell adds a Content-Type of its own

.PARAMETER method
The HTTP method, e.g. GET

.PARAMETER url
The URL to send it to

.PARAMETER headers
Request headers, or $null for none

.PARAMETER body
A string, a byte array or $null for no body

.PARAMETER contentType
The Content-Type for a string body - a byte array body is sent without one

.PARAMETER contentHeaders
Content headers such as Content-MD5 or Content-Disposition, or $null for none

.OUTPUTS
An object with StatusCode, Success, Text (the response body) and ETag (empty when the response has none)
#>
function Invoke-Http([string]$method, [string]$url, [hashtable]$headers, [object]$body, [string]$contentType, [hashtable]$contentHeaders)
{
	if (-not $script:httpClient)
	{
		Add-Type -AssemblyName System.Net.Http
		[Net.ServicePointManager]::SecurityProtocol = ([Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12)
		$script:httpClient = New-Object System.Net.Http.HttpClient
		$script:httpClient.Timeout = [TimeSpan]::FromMinutes(10)
	}
	$request = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($method)), $url)
	if ($headers)
	{
		foreach ($key in $headers.Keys)
		{
			$request.Headers.TryAddWithoutValidation($key, [string]$headers[$key]) | Out-Null
		}
	}
	if ($null -ne $body)
	{
		if ($body -is [byte[]])
		{
			$request.Content = New-Object System.Net.Http.ByteArrayContent -ArgumentList (,$body)
		}
		else
		{
			$request.Content = New-Object System.Net.Http.StringContent([string]$body, [Text.Encoding]::UTF8, $contentType)
		}
		if ($contentHeaders)
		{
			foreach ($key in $contentHeaders.Keys)
			{
				$request.Content.Headers.TryAddWithoutValidation($key, [string]$contentHeaders[$key]) | Out-Null
			}
		}
	}
	$response = $script:httpClient.SendAsync($request).GetAwaiter().GetResult()
	try
	{
		$text = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
		$etag = ''
		$etagValues = $null
		if ($response.Headers.ETag)
		{
			$etag = $response.Headers.ETag.Tag
		}
		# HttpClient only parses an ETag in quotes
		elseif ($response.Headers.TryGetValues('ETag', [ref]$etagValues))
		{
			$etag = @($etagValues)[0]
		}
		return([PSCustomObject]@{ StatusCode = [int]$response.StatusCode; Success = $response.IsSuccessStatusCode; Text = $text; ETag = $etag })
	}
	finally
	{
		$response.Dispose()
		$request.Dispose()
	}
}

<#
.SYNOPSIS
Sends a JSON request to an API and parses the JSON response, failing on any status other than 2xx

.PARAMETER method
The HTTP method, e.g. POST

.PARAMETER url
The URL to send it to

.PARAMETER headers
Request headers such as the API key, or $null for none

.PARAMETER data
An object to send as the JSON body, or $null for no body

.OUTPUTS
The parsed response, or $null when the response has no body
#>
function Invoke-JsonApi([string]$method, [string]$url, [hashtable]$headers, [object]$data)
{
	$body = $null
	if ($null -ne $data)
	{
		$body = ConvertTo-Json -InputObject $data -Depth 10 -Compress
	}
	$response = Invoke-Http $method $url $headers $body 'application/json' $null
	if (-not $response.Success)
	{
		throw ($method + ' ' + $url + ' returned ' + $response.StatusCode + ': ' + $response.Text)
	}
	if ($response.Text.Trim() -eq '')
	{
		return($null)
	}
	return($response.Text | ConvertFrom-Json)
}

<#
.SYNOPSIS
Returns the MD5 digest of some bytes

.PARAMETER bytes
The bytes to hash

.OUTPUTS
The 16-byte digest
#>
function Get-Md5([byte[]]$bytes)
{
	$md5 = [System.Security.Cryptography.MD5]::Create()
	try
	{
		return(,$md5.ComputeHash($bytes))
	}
	finally
	{
		$md5.Dispose()
	}
}

<#
.SYNOPSIS
Uploads a package zip through Thunderstore's upload API, which Hexium shares, ready to be submitted

.DESCRIPTION
Starts an upload, PUTs each part the server asks for to its presigned URL with its MD5 and finishes the upload. The
upload is aborted when a part or the finish fails

.PARAMETER api
The base URL of the site's experimental API

.PARAMETER siteName
The site's name, for error messages

.PARAMETER token
The site's API token

.PARAMETER zipPath
Path to the package zip

.OUTPUTS
The upload's UUID, which the submission takes
#>
function Send-PackageZip([string]$api, [string]$siteName, [string]$token, [string]$zipPath)
{
	$headers = @{ Authorization = ('Bearer ' + $token) }
	$bytes = [IO.File]::ReadAllBytes($zipPath)
	$initiate = Invoke-JsonApi 'POST' ($api + 'usermedia/initiate-upload/') $headers ([ordered]@{ filename = [IO.Path]::GetFileName($zipPath); file_size_bytes = $bytes.Length })
	$uuid = $initiate.user_media.uuid
	try
	{
		$parts = New-Object System.Collections.Generic.List[object]
		foreach ($part in $initiate.upload_urls)
		{
			$chunk = New-Object byte[] ([int]$part.length)
			[Array]::Copy($bytes, [long]$part.offset, $chunk, 0, [int]$part.length)
			$contentHeaders = @{ 'Content-MD5' = [Convert]::ToBase64String((Get-Md5 $chunk)) }
			$response = Invoke-Http 'PUT' $part.url $null $chunk $null $contentHeaders
			if (-not $response.Success)
			{
				throw ('Uploading part ' + $part.part_number + ' to ' + $siteName + ' returned ' + $response.StatusCode + ': ' + $response.Text)
			}
			if ($response.ETag -eq '')
			{
				throw ($siteName + ' returned no ETag for part ' + $part.part_number)
			}
			$parts.Add([ordered]@{ ETag = $response.ETag; PartNumber = [int]$part.part_number })
		}
		Invoke-JsonApi 'POST' ($api + 'usermedia/' + $uuid + '/finish-upload/') $headers ([ordered]@{ parts = @($parts.ToArray()) }) | Out-Null
	}
	catch
	{
		Invoke-Http 'POST' ($api + 'usermedia/' + $uuid + '/abort-upload/') $headers $null $null $null | Out-Null
		throw
	}
	return($uuid)
}
