<#
.SYNOPSIS
Puts back the committed first 4 lines of every changed .blueprint file

.DESCRIPTION
PlanBuild rewrites a blueprint's #Name, #Creator, #Description and #Category lines when it's saved again in game. This
copies those lines from HEAD over the working copy of each tracked .blueprint file with uncommitted changes, keeping the
rest of the file and its line endings. New files, which have no committed lines, are left as they are
#>

$ErrorActionPreference = 'Stop'

$HeaderLines = 4

<#
.SYNOPSIS
Reads a file's committed contents at a commit as UTF-8 text, byte for byte, so PowerShell's pipeline doesn't re-encode
them

.PARAMETER root
The repository's root folder

.PARAMETER commit
The commit, e.g. HEAD

.PARAMETER path
The file's path from the root, with forward slashes

.OUTPUTS
The text, or $null when the file isn't in that commit
#>
function Get-CommittedText([string]$root, [string]$commit, [string]$path)
{
	$info = New-Object System.Diagnostics.ProcessStartInfo
	$info.FileName = 'git'
	$info.Arguments = ('-C "' + $root + '" show "' + $commit + ':' + $path + '"')
	$info.UseShellExecute = $false
	$info.RedirectStandardOutput = $true
	$info.RedirectStandardError = $true
	$process = [System.Diagnostics.Process]::Start($info)
	$stream = New-Object System.IO.MemoryStream
	$process.StandardOutput.BaseStream.CopyTo($stream)
	$process.StandardError.ReadToEnd() | Out-Null
	$process.WaitForExit()
	if ($process.ExitCode -ne 0)
	{
		return($null)
	}
	return([System.Text.Encoding]::UTF8.GetString($stream.ToArray()))
}

<#
.SYNOPSIS
Splits text into its lines, whether they end in CRLF or LF

.PARAMETER text
The text

.OUTPUTS
The lines, with an empty last one when the text ends in a line break
#>
function Split-Lines([string]$text)
{
	return(,($text -split "`r?`n"))
}

$root = (git -C $PSScriptRoot rev-parse --show-toplevel).Trim()
$changed = (git -C $root -c core.quotepath=off diff --name-only HEAD -- '*.blueprint')
$fixed = 0
foreach ($path in $changed)
{
	$file = Join-Path $root $path
	if (-not (Test-Path -LiteralPath $file))
	{
		continue
	}
	$committed = Get-CommittedText $root 'HEAD' $path
	if ($null -eq $committed)
	{
		continue
	}
	$committedLines = Split-Lines $committed
	$bytes = [System.IO.File]::ReadAllBytes($file)
	$hasBom = ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF)
	$working = (New-Object System.Text.UTF8Encoding($false)).GetString($bytes)
	if ($hasBom)
	{
		$working = $working.Substring(1)
	}
	$workingLines = Split-Lines $working
	if ($committedLines.Count -le $HeaderLines -or $workingLines.Count -le $HeaderLines)
	{
		continue
	}
	$same = $true
	for ($i = 0; $i -lt $HeaderLines; $i++)
	{
		if ($workingLines[$i] -cne $committedLines[$i])
		{
			$workingLines[$i] = $committedLines[$i]
			$same = $false
		}
	}
	if ($same)
	{
		continue
	}
	$newline = ($(if ($working.Contains("`r`n")) { "`r`n" } else { "`n" }))
	[System.IO.File]::WriteAllText($file, ($workingLines -join $newline), (New-Object System.Text.UTF8Encoding($hasBom)))
	Write-Host ('Kept the header of ' + $path)
	$fixed++
}
Write-Host ('Kept the headers of ' + $fixed + ' changed blueprint files')
