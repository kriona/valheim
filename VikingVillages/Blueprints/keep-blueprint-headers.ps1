<#
.SYNOPSIS
Puts back the committed first 4 lines and snap points of every changed .blueprint file

.DESCRIPTION
PlanBuild rewrites a blueprint's #Name, #Creator, #Description and #Category lines when it's saved again in game. This
copies those lines from HEAD over the working copy of each tracked .blueprint file with uncommitted changes, keeping the
rest of the file and its line endings. New files, which have no committed lines, are left as they are

Saving also drops the snap points and moves the origin they count from to the design's lowest corner. A design saved
without the snap points it has in HEAD gets them back, and its pieces are moved to count from the committed origin
again. How far they moved is worked out from the pieces that are in both, so the design can have changed, and can have
been saved turned a quarter, a half or three quarters. A design saved with snap points keeps those and its origin
#>

$ErrorActionPreference = 'Stop'

$HeaderLines = 4

# How near a piece has to be to where the committed one goes to count as the same, how near to take the committed
# position as it's written, and how finely the moves between pieces are sorted to find the most common, in meters
$SamePiece = 0.01
$SamePosition = 0.001
$MoveStep = 0.05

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

<#
.SYNOPSIS
Finds the lines of a section of a blueprint

.PARAMETER lines
The blueprint's lines

.PARAMETER name
The section's first line, e.g. #Pieces

.OUTPUTS
The numbers of the section's lines that aren't empty, without its first, or none when it has no such section
#>
function Get-Section([string[]]$lines, [string]$name)
{
	$numbers = New-Object System.Collections.Generic.List[int]
	$inside = $false
	for ($i = 0; $i -lt $lines.Count; $i++)
	{
		if ($lines[$i].StartsWith('#'))
		{
			$inside = ($lines[$i].Trim() -eq $name)
		}
		elseif ($inside -and $lines[$i].Trim() -ne '')
		{
			$numbers.Add($i)
		}
	}
	return(,$numbers.ToArray())
}

<#
.SYNOPSIS
Reads 3 numbers in a row from a line's fields

.PARAMETER fields
The fields

.PARAMETER first
Which field has the first number

.OUTPUTS
The numbers, x, y and z
#>
function Read-Position([string[]]$fields, [int]$first)
{
	return(,[double[]]@(0, 1, 2 | ForEach-Object { [double]::Parse($fields[$first + $_], [System.Globalization.CultureInfo]::InvariantCulture) }))
}

<#
.SYNOPSIS
Writes a number the way blueprints do

.PARAMETER number
The number

.OUTPUTS
The text, to 5 decimals
#>
function Format-Number([double]$number)
{
	# Adding 0 turns a rounded -0 into 0
	return(([Math]::Round($number, 5) + 0.0).ToString('0.#####', [System.Globalization.CultureInfo]::InvariantCulture))
}

<#
.SYNOPSIS
Turns a position about the vertical

.PARAMETER position
The position, x, y and z

.PARAMETER quarters
How many quarter turns

.OUTPUTS
The turned position
#>
function Get-Turned([double[]]$position, [int]$quarters)
{
	$x = $position[0]
	$z = $position[2]
	for ($i = 0; $i -lt $quarters; $i++)
	{
		$x, $z = $z, (-$x)
	}
	return(,[double[]]@($x, $position[1], $z))
}

<#
.SYNOPSIS
Groups a blueprint's pieces by prefab

.PARAMETER lines
The blueprint's lines

.OUTPUTS
For each prefab, a list of its pieces, each with its Line number and Position
#>
function Get-Pieces([string[]]$lines)
{
	$pieces = New-Object 'System.Collections.Generic.Dictionary[string,object]'
	foreach ($number in (Get-Section $lines '#Pieces'))
	{
		$fields = $lines[$number].Split(';')
		if (-not $pieces.ContainsKey($fields[0]))
		{
			$pieces[$fields[0]] = New-Object System.Collections.Generic.List[object]
		}
		$pieces[$fields[0]].Add([pscustomobject]@{ Line = $number; Position = (Read-Position $fields 2) })
	}
	return($pieces)
}

<#
.SYNOPSIS
Works out how a design moved and turned when it was saved again, by the move most of its pieces share

.PARAMETER before
The committed pieces, from Get-Pieces

.PARAMETER after
The saved pieces

.OUTPUTS
The Quarters it turned, the Move after that, and in Matches the saved line number of each piece that's in both, with
the committed one's line number and how far Off it is - or $null when less than half the committed pieces are there
#>
function Find-Move($before, $after)
{
	$best = $null
	$total = 0
	foreach ($prefab in $before.Keys)
	{
		$total += $before[$prefab].Count
	}
	for ($quarters = 0; $quarters -lt 4; $quarters++)
	{
		$votes = @{}
		$top = $null
		$turned = @{}
		foreach ($prefab in $before.Keys)
		{
			if (-not $after.ContainsKey($prefab))
			{
				continue
			}
			$turned[$prefab] = @($before[$prefab] | ForEach-Object { [pscustomobject]@{ Line = $_.Line; Position = (Get-Turned $_.Position $quarters) } })
			foreach ($old in $turned[$prefab])
			{
				$from = $old.Position
				foreach ($new in $after[$prefab])
				{
					$to = $new.Position
					$x = $to[0] - $from[0]
					$y = $to[1] - $from[1]
					$z = $to[2] - $from[2]
					$key = ('{0},{1},{2}' -f [Math]::Round($x / $MoveStep), [Math]::Round($y / $MoveStep), [Math]::Round($z / $MoveStep))
					$vote = $votes[$key]
					if ($null -eq $vote)
					{
						$vote = [double[]]@(0, 0, 0, 0)
						$votes[$key] = $vote
					}
					$vote[0]++
					$vote[1] += $x
					$vote[2] += $y
					$vote[3] += $z
					if ($null -eq $top -or $vote[0] -gt $top[0])
					{
						$top = $vote
					}
				}
			}
		}
		if ($null -eq $top)
		{
			continue
		}
		$move = [double[]]@(($top[1] / $top[0]), ($top[2] / $top[0]), ($top[3] / $top[0]))
		$found = @{}
		foreach ($prefab in $turned.Keys)
		{
			foreach ($old in $turned[$prefab])
			{
				foreach ($new in $after[$prefab])
				{
					$off = [Math]::Max([Math]::Max([Math]::Abs($new.Position[0] - $old.Position[0] - $move[0]), [Math]::Abs($new.Position[1] - $old.Position[1] - $move[1])), [Math]::Abs($new.Position[2] - $old.Position[2] - $move[2]))
					if ($off -lt $SamePiece -and -not $found.ContainsKey($new.Line))
					{
						$found[$new.Line] = [pscustomobject]@{ Line = $old.Line; Off = $off }
						break
					}
				}
			}
		}
		if ($null -eq $best -or $found.Count -gt $best.Matches.Count)
		{
			$best = [pscustomobject]@{ Quarters = $quarters; Move = $move; Matches = $found }
		}
	}
	if ($null -eq $best -or $best.Matches.Count * 2 -lt $total)
	{
		return($null)
	}
	return($best)
}

<#
.SYNOPSIS
Puts a design's committed snap points back, moving its pieces to count from the committed origin

.PARAMETER committedLines
The committed lines

.PARAMETER workingLines
The lines saved without snap points

.OUTPUTS
The lines with the snap points, or $null when the design changed too much to tell where they go
#>
function Restore-SnapPoints([string[]]$committedLines, [string[]]$workingLines)
{
	$moved = Find-Move (Get-Pieces $committedLines) (Get-Pieces $workingLines)
	if ($null -eq $moved)
	{
		return($null)
	}
	$lines = [string[]]$workingLines.Clone()
	foreach ($section in @(@('#Pieces', 2), @('#Terrain', 1)))
	{
		$first = $section[1]
		foreach ($number in (Get-Section $lines $section[0]))
		{
			$fields = $lines[$number].Split(';')
			$position = Read-Position $fields $first
			for ($i = 0; $i -lt 3; $i++)
			{
				$fields[$first + $i] = Format-Number ($position[$i] - $moved.Move[$i])
			}
			$match = $moved.Matches[$number]
			if ($section[0] -eq '#Pieces' -and $moved.Quarters -eq 0 -and $null -ne $match -and $match.Off -lt $SamePosition)
			{
				$old = $committedLines[$match.Line].Split(';')
				for ($i = 0; $i -lt 3; $i++)
				{
					$fields[$first + $i] = $old[$first + $i]
				}
			}
			$lines[$number] = ($fields -join ';')
		}
	}
	$points = @('#SnapPoints')
	foreach ($number in (Get-Section $committedLines '#SnapPoints'))
	{
		$point = Get-Turned (Read-Position $committedLines[$number].Split(';') 0) $moved.Quarters
		$points += (($point | ForEach-Object { Format-Number $_ }) -join ';')
	}
	$start = [Array]::FindIndex($lines, [Predicate[string]]{ param($line) $line.Trim() -eq '#Pieces' })
	return(,[string[]]($lines[0..($start - 1)] + $points + $lines[$start..($lines.Count - 1)]))
}

$root = (git -C $PSScriptRoot rev-parse --show-toplevel).Trim()
$changed = (git -C $root -c core.quotepath=off diff --name-only HEAD -- '*.blueprint')
$fixed = 0
$snapped = 0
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
	$restored = $null
	if ((Get-Section $committedLines '#SnapPoints').Count -gt 0 -and (Get-Section $workingLines '#SnapPoints').Count -eq 0)
	{
		$restored = Restore-SnapPoints $committedLines ([string[]]($workingLines | Where-Object { $_.Trim() -ne '#SnapPoints' }))
		if ($null -eq $restored)
		{
			Write-Warning ('Left ' + $path + ' without its snap points, since too few of its pieces are where they were to tell where the points go')
		}
		else
		{
			$workingLines = $restored
		}
	}
	if ($same -and $null -eq $restored)
	{
		continue
	}
	$newline = ($(if ($working.Contains("`r`n")) { "`r`n" } else { "`n" }))
	[System.IO.File]::WriteAllText($file, ($workingLines -join $newline), (New-Object System.Text.UTF8Encoding($hasBom)))
	if (-not $same)
	{
		Write-Host ('Kept the header of ' + $path)
		$fixed++
	}
	if ($null -ne $restored)
	{
		Write-Host ('Kept the snap points of ' + $path)
		$snapped++
	}
}
Write-Host ('Kept the headers of ' + $fixed + ' and the snap points of ' + $snapped + ' changed blueprint files')
