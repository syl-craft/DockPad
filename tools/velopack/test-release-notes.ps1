# Vérifie l'extraction réelle des deux scripts sans compiler, empaqueter ni publier.
$ErrorActionPreference = 'Stop'
$Version = '1.36.0'
$changelog = @'
# Changelog
## [1.36.0] — 2026-12-23
### Nouveautés
- **Créer une tuile.** Une illustration et un GIF.
  ![Nouvelle tuile](https://example.test/tile.png)

![Dépôt animé](https://example.test/drop.gif)
## [1.35.0] — 2026-11-13
- Ancienne entrée à exclure.
'@
$expected = @('![Nouvelle tuile](https://example.test/tile.png)', '![Dépôt animé](https://example.test/drop.gif)')
$stage = Join-Path ([IO.Path]::GetTempPath()) ('dockpad-notes-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
try {
    foreach ($script in 'pack', 'publish') {
        $tokens = $null; $errors = $null
        $ast = [Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/$script.ps1", [ref]$tokens, [ref]$errors)
        if ($errors.Count) { throw "Erreur de syntaxe : $script.ps1" }
        # Exécuter les expressions du script, sans recopier sa regex dans le test.
        $assignments = $ast.FindAll({ param($node) $node -is [Management.Automation.Language.AssignmentStatementAst] }, $true)
        $sectionCode = @($assignments | Where-Object { $_.Left.Extent.Text -eq '$section' })
        if ($sectionCode.Count -ne 1) { throw "Extraction introuvable : $script.ps1" }
        . ([scriptblock]::Create($sectionCode[0].Extent.Text))
        if ($script -eq 'pack') {
            $ReleaseNotes = "$stage/velopack.md"
            $write = $ast.FindAll({ param($node) $node -is [Management.Automation.Language.CommandAst] -and $node.GetCommandName() -eq 'Set-Content' }, $true)
            if ($write.Count -ne 1) { throw 'Écriture des notes Velopack introuvable' }
            . ([scriptblock]::Create($write[0].Extent.Text))
            $result = Get-Content -LiteralPath $ReleaseNotes -Raw -Encoding utf8
        } else {
            $notesCode = @($assignments | Where-Object { $_.Left.Extent.Text -eq '$notes' })
            if ($notesCode.Count -ne 1) { throw 'Extraction des notes GitHub introuvable' }
            . ([scriptblock]::Create($notesCode[0].Extent.Text))
            [IO.File]::WriteAllText("$stage/github.md", $notes)
            $result = Get-Content -LiteralPath "$stage/github.md" -Raw -Encoding utf8
        }
        foreach ($image in $expected) { if (!$result.Contains($image)) { throw "Image altérée dans $script : $image" } }
        if ($result.Contains('Ancienne entrée')) { throw "Entrée précédente incluse : $script" }
        if (!$result.Contains('### Nouveautés')) { throw "Section perdue : $script" }
        Write-Host "$script.ps1 : PNG et GIF Markdown conservés en UTF-8, entrée suivante exclue."
    }
} finally {
    # Suppression de fichiers connus seulement, sans effacement récursif.
    foreach ($name in 'velopack.md', 'github.md') {
        $path = Join-Path $stage $name
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path }
    }
    Remove-Item -LiteralPath $stage
}
