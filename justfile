set shell := ["D:/dev/git/bin/bash.exe", "-cu"]

# List recipes
default:
    @just --list

# Build one mod's package: just build RainCheck
build mod:
    pwsh -NoProfile -File scripts/build.ps1 {{mod}}

# Check mods are fit to release: just check, or just check RainCheck,PartyDamage
check *mods:
    pwsh -NoProfile -File scripts/check.ps1 {{mods}}

# Check and build one mod, then open the folder with its zip
release mod: (check mod) (build mod)
    explorer.exe "$(cygpath -w '{{mod}}/build')" || true

# Push main to GitHub after checking nothing private goes with it: just push, or just push -DryRun
push *args:
    pwsh -NoProfile -File scripts/push.ps1 {{args}}

# Upload a mod's new version to Thunderstore: just publish RainCheck, or add -DryRun to only check it
publish mod *args:
    pwsh -NoProfile -File scripts/publish.ps1 {{mod}} {{args}}

# Push main and upload every new version, the pack last, with no questions: just update --all, or add -DryRun to only look
update *args:
    pwsh -NoProfile -File scripts/update.ps1 {{args}}

# Start the game with BepInExPack and one mod at a time, to prove each loads alone
clean-test *args:
    pwsh -NoProfile -File scripts/clean-test.ps1 {{args}}

# Set lunar coins to max, or to a number: just lunar 123 (capped at 2147483647)
lunar amount="max":
    pwsh -NoProfile -File scripts/lunar.ps1 "{{amount}}"
