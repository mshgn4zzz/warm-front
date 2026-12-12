#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")"
hud="../Assets/WarmFront/Art/Hud"
font="$hud/Resources/WarmFrontHud/RussoOne-Regular.ttf"
flight="$hud/Endless/Resources/EndlessFlightHud"
menu="$hud/Fleet/Resources/WarmFrontFleet"

for sprite in ReportSky SkyRacer ReportTitle RecordRibbon ReturnDeck; do
    resvg --use-font-file "$font" -z 2 "Flight/$sprite.svg" "$flight/$sprite.png"
done
resvg -z 3 Flight/FoldGuide.svg "$flight/FoldGuide.png"
resvg --use-font-file "$font" -z 2 Menu/WalletBadge.svg "$menu/WalletBadge.png"

for source in Flight/Post/*.svg; do
    sprite="$(basename "$source" .svg)"
    resvg -z 2 "$source" "$flight/$sprite.png"
done
