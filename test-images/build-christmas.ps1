# Generates Christmas-themed test images (1920x1080 JPG) for a set of libraries.
# Same layout for all: night background, garland, snow, centred illustration, library name at the bottom.
#
# Run:  powershell -ExecutionPolicy Bypass -File test-images\build-christmas.ps1
# Needs Microsoft Edge (renders the SVGs headless). Output: test-images\christmas\<Library>.jpg

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$outDir = Join-Path $PSScriptRoot 'christmas'
$svgDir = Join-Path $outDir 'svg'
New-Item -ItemType Directory -Force $outDir, $svgDir | Out-Null

$edge = @(
    "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe",
    "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Microsoft Edge was not found.' }

$inv = [System.Globalization.CultureInfo]::InvariantCulture
function N([double]$v) { $v.ToString('0.#', $inv) }

# ---------- Shared pieces ----------

$rand = New-Object System.Random 42
$snow = New-Object System.Text.StringBuilder
for ($i = 0; $i -lt 170; $i++) {
    $x = $rand.Next(0, 1920); $y = $rand.Next(0, 1000)
    $r = 1.5 + $rand.NextDouble() * 4.5; $o = 0.35 + $rand.NextDouble() * 0.55
    [void]$snow.Append("<circle cx='$x' cy='$y' r='$(N $r)' fill='#fff' fill-opacity='$(N $o)'/>")
}

# Garland: four swags across the top with bulbs along each one.
$bulbColors = @('#ff4d4d', '#ffd23f', '#4fd17a', '#5ab4ff', '#ff8ad8')
$garland = New-Object System.Text.StringBuilder
$wire = 'M-10,30'
$bulbIndex = 0
for ($s = 0; $s -lt 4; $s++) {
    $x0 = -10 + $s * 485; $x1 = $x0 + 485; $cx = ($x0 + $x1) / 2; $cy = 150
    $wire += " Q$cx,$cy $x1,30"
    foreach ($t in 0.17, 0.39, 0.61, 0.83) {
        $bx = (1 - $t) * (1 - $t) * $x0 + 2 * (1 - $t) * $t * $cx + $t * $t * $x1
        $by = (1 - $t) * (1 - $t) * 30 + 2 * (1 - $t) * $t * $cy + $t * $t * 30
        $c = $bulbColors[$bulbIndex % $bulbColors.Count]; $bulbIndex++
        [void]$garland.Append("<g transform='translate($(N $bx),$(N $by))'><circle cy='26' r='26' fill='$c' opacity='0.35' filter='url(#blur)'/><rect x='-7' y='-2' width='14' height='12' rx='2' fill='#c9b37a'/><ellipse cy='26' rx='12' ry='17' fill='$c'/><ellipse cx='-4' cy='20' rx='3' ry='6' fill='#fff' fill-opacity='0.6'/></g>")
    }
}
$garlandSvg = "<path d='$wire' fill='none' stroke='#0b2a1f' stroke-width='5'/>" + $garland.ToString()

$defs = @"
<defs>
  <radialGradient id="bg" cx="50%" cy="30%" r="85%">
    <stop offset="0" stop-color="#1f5a44"/>
    <stop offset="0.55" stop-color="#113629"/>
    <stop offset="1" stop-color="#07161a"/>
  </radialGradient>
  <radialGradient id="glow" cx="50%" cy="50%" r="50%">
    <stop offset="0" stop-color="#fff6d5" stop-opacity="0.30"/>
    <stop offset="1" stop-color="#fff6d5" stop-opacity="0"/>
  </radialGradient>
  <filter id="shadow" x="-30%" y="-30%" width="160%" height="160%">
    <feDropShadow dx="0" dy="10" stdDeviation="12" flood-color="#000" flood-opacity="0.45"/>
  </filter>
  <filter id="blur" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="8"/></filter>
  <filter id="saber" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="14"/></filter>
  <g id="hat">
    <path d="M-100,0 Q-80,-125 25,-155 Q105,-165 125,-80 Q90,-112 55,-98 Q38,-45 100,0 Z" fill="#d62828"/>
    <path d="M-100,0 Q-80,-125 25,-155 Q-30,-110 -40,0 Z" fill="#b51f1f"/>
    <rect x="-118" y="-24" width="236" height="48" rx="24" fill="#ffffff"/>
    <circle cx="128" cy="-74" r="27" fill="#ffffff"/>
  </g>
  <g id="holly">
    <path d="M0,0 C-20,-30 -60,-30 -85,-10 C-70,-5 -65,10 -55,15 C-45,5 -25,5 0,0 Z" fill="#2e8b57"/>
    <path d="M0,0 C20,-30 60,-30 85,-10 C70,-5 65,10 55,15 C45,5 25,5 0,0 Z" fill="#3aa56a"/>
    <circle cx="-10" cy="4" r="13" fill="#d62828"/><circle cx="12" cy="6" r="13" fill="#e23b3b"/><circle cx="1" cy="-12" r="13" fill="#c81f1f"/>
  </g>
</defs>
"@

$drift = @"
<path d="M0,925 C260,870 560,960 900,920 C1240,880 1560,965 1920,905 L1920,1080 L0,1080 Z" fill="#dfeaf0"/>
<path d="M0,975 C320,935 640,1000 980,965 C1320,930 1620,995 1920,960 L1920,1080 L0,1080 Z" fill="#f4f8fb"/>
"@

function Get-Svg([string]$name, [string]$icon) {
    $label = [System.Security.SecurityElement]::Escape($name)
    return @"
<svg xmlns="http://www.w3.org/2000/svg" width="1920" height="1080" viewBox="0 0 1920 1080">
$defs
<rect width="1920" height="1080" fill="url(#bg)"/>
<circle cx="960" cy="470" r="420" fill="url(#glow)"/>
$($snow.ToString())
$garlandSvg
<g transform="translate(960,470)" filter="url(#shadow)">
$icon
</g>
$drift
<text x="960" y="848" text-anchor="middle" font-family="'Segoe UI Variable Display','Segoe UI',Arial,sans-serif" font-weight="700" font-size="118" letter-spacing="2" fill="#ffffff" filter="url(#shadow)">$label</text>
</svg>
"@
}

# ---------- Illustrations (centred on 0,0, roughly 460x460) ----------

$icons = [ordered]@{}

$icons['Cartoons'] = @"
<polygon points="0,-235 52,-120 175,-170 125,-55 240,0 125,55 175,170 52,120 0,235 -52,120 -175,170 -125,55 -240,0 -125,-55 -175,-170 -52,-120" fill="#ffd23f" stroke="#d62828" stroke-width="10" stroke-linejoin="round"/>
<circle cx="0" cy="105" r="112" fill="#ffffff"/>
<circle cx="0" cy="-55" r="86" fill="#ffffff"/>
<path d="M-82,10 Q0,45 82,10 L88,40 Q0,78 -88,40 Z" fill="#d62828"/>
<rect x="45" y="30" width="34" height="85" rx="10" fill="#d62828" transform="rotate(-12 60 70)"/>
<ellipse cx="-30" cy="-70" rx="24" ry="30" fill="#ffffff" stroke="#1b2a2f" stroke-width="6"/>
<ellipse cx="30" cy="-70" rx="24" ry="30" fill="#ffffff" stroke="#1b2a2f" stroke-width="6"/>
<circle cx="-24" cy="-64" r="11" fill="#1b2a2f"/><circle cx="36" cy="-64" r="11" fill="#1b2a2f"/>
<path d="M0,-42 L72,-30 L0,-24 Z" fill="#f08a24"/>
<path d="M-38,-8 Q0,22 38,-8" fill="none" stroke="#1b2a2f" stroke-width="7" stroke-linecap="round"/>
<circle cx="0" cy="85" r="10" fill="#1b2a2f"/><circle cx="0" cy="125" r="10" fill="#1b2a2f"/><circle cx="0" cy="165" r="10" fill="#1b2a2f"/>
<use href="#hat" transform="translate(-6,-128) rotate(-8) scale(0.85)"/>
"@

$icons['Christmas'] = @"
<polygon points="0,-185 85,-60 -85,-60" fill="#2e8b57"/>
<polygon points="0,-120 125,40 -125,40" fill="#2a7d4f"/>
<polygon points="0,-40 165,145 -165,145" fill="#256f46"/>
<rect x="-24" y="145" width="48" height="45" fill="#7a4a2a"/>
<polygon points="0,-245 14,-205 56,-205 22,-180 35,-140 0,-165 -35,-140 -22,-180 -56,-205 -14,-205" fill="#ffd23f"/>
<path d="M-70,-45 Q0,-10 75,-55" fill="none" stroke="#ffd23f" stroke-width="7"/>
<path d="M-115,40 Q0,85 110,25" fill="none" stroke="#ffd23f" stroke-width="7"/>
<circle cx="-40" cy="-90" r="14" fill="#d62828"/><circle cx="35" cy="-25" r="14" fill="#5ab4ff"/>
<circle cx="-70" cy="15" r="15" fill="#ffffff"/><circle cx="60" cy="70" r="16" fill="#d62828"/>
<circle cx="-35" cy="100" r="16" fill="#ffd23f"/><circle cx="110" cy="125" r="15" fill="#ffffff"/><circle cx="-110" cy="128" r="15" fill="#5ab4ff"/>
<rect x="-215" y="130" width="95" height="75" rx="6" fill="#d62828"/><rect x="-172" y="130" width="14" height="75" fill="#ffd23f"/>
<rect x="118" y="120" width="105" height="85" rx="6" fill="#ffd23f"/><rect x="164" y="120" width="14" height="85" fill="#d62828"/>
"@

$icons['Collections'] = @"
<g transform="rotate(-3)">
  <rect x="-185" y="55" width="370" height="155" rx="12" fill="#d62828"/>
  <rect x="-185" y="115" width="370" height="26" fill="#ffd23f"/><rect x="-20" y="55" width="40" height="155" fill="#ffd23f"/>
</g>
<g transform="rotate(4)">
  <rect x="-140" y="-75" width="275" height="135" rx="12" fill="#2e8b57"/>
  <rect x="-140" y="-22" width="275" height="24" fill="#ffffff"/><rect x="-18" y="-75" width="36" height="135" fill="#ffffff"/>
</g>
<g transform="rotate(-6)">
  <rect x="-90" y="-185" width="180" height="115" rx="12" fill="#ffd23f"/>
  <rect x="-90" y="-140" width="180" height="22" fill="#d62828"/><rect x="-14" y="-185" width="28" height="115" fill="#d62828"/>
  <ellipse cx="-38" cy="-200" rx="42" ry="22" fill="#d62828" transform="rotate(-25 -38 -200)"/>
  <ellipse cx="38" cy="-200" rx="42" ry="22" fill="#d62828" transform="rotate(25 38 -200)"/>
  <circle cx="0" cy="-192" r="16" fill="#b51f1f"/>
</g>
"@

$icons['Documentaries'] = @"
<circle cx="0" cy="20" r="175" fill="#2f80d1"/>
<path d="M-120,-60 C-80,-110 -10,-95 -20,-40 C-30,10 -90,0 -110,40 C-150,10 -150,-30 -120,-60 Z" fill="#4fbf6a"/>
<path d="M30,-20 C90,-50 150,-10 140,60 C120,120 60,150 40,110 C70,60 0,40 30,-20 Z" fill="#4fbf6a"/>
<path d="M-60,120 C-20,100 10,140 -10,170 C-40,175 -70,150 -60,120 Z" fill="#4fbf6a"/>
<ellipse cx="0" cy="20" rx="70" ry="175" fill="none" stroke="#ffffff" stroke-opacity="0.55" stroke-width="5"/>
<ellipse cx="0" cy="20" rx="175" ry="60" fill="none" stroke="#ffffff" stroke-opacity="0.55" stroke-width="5"/>
<line x1="0" y1="-155" x2="0" y2="195" stroke="#ffffff" stroke-opacity="0.55" stroke-width="5"/>
<circle cx="0" cy="20" r="175" fill="none" stroke="#ffffff" stroke-width="8"/>
<use href="#hat" transform="translate(30,-138) rotate(14) scale(0.95)"/>
<g transform="translate(150,150) rotate(-35)">
  <circle cx="0" cy="0" r="55" fill="#ffffff" fill-opacity="0.25" stroke="#ffd23f" stroke-width="14"/>
  <rect x="-12" y="58" width="24" height="90" rx="10" fill="#ffd23f"/>
</g>
"@

$icons['HorrorKnights'] = @"
<circle cx="-120" cy="-120" r="120" fill="#f4e6b0" fill-opacity="0.35"/>
<path d="M-140,-10 C-150,-150 150,-150 140,-10 C140,40 110,60 95,85 L95,140 L-95,140 L-95,85 C-110,60 -140,40 -140,-10 Z" fill="#f2f2ec"/>
<ellipse cx="-55" cy="0" rx="42" ry="48" fill="#1b2a2f"/>
<ellipse cx="55" cy="0" rx="42" ry="48" fill="#1b2a2f"/>
<circle cx="-55" cy="5" r="11" fill="#ff3b3b"/><circle cx="55" cy="5" r="11" fill="#ff3b3b"/>
<path d="M0,55 L-20,90 L20,90 Z" fill="#1b2a2f"/>
<path d="M-70,140 L-70,175 M-35,140 L-35,182 M0,140 L0,185 M35,140 L35,182 M70,140 L70,175" stroke="#1b2a2f" stroke-width="8" stroke-linecap="round"/>
<path d="M-95,140 L-95,165 Q0,215 95,165 L95,140" fill="#f2f2ec"/>
<path d="M-75,150 L-75,175 M-40,150 L-40,185 M0,150 L0,190 M40,150 L40,185 M75,150 L75,175" stroke="#1b2a2f" stroke-width="7" stroke-linecap="round"/>
<use href="#hat" transform="translate(5,-110) rotate(-6) scale(1.05)"/>
<g transform="translate(160,140)"><rect x="-18" y="-10" width="36" height="80" rx="6" fill="#f4e6b0"/><path d="M0,-45 C15,-25 12,-15 0,-12 C-12,-15 -15,-25 0,-45 Z" fill="#ffd23f"/></g>
"@

# "So bad it's good" films, with a nod to The Room: the framed spoon picture,
# plastic spoons thrown at screenings, and the football. No logos, people or quotes.
$icons['MovieKnights'] = @"
<defs>
  <g id="spoon">
    <ellipse cx="0" cy="-52" rx="24" ry="34"/>
    <rect x="-7" y="-25" width="14" height="105" rx="7"/>
  </g>
</defs>
<rect x="-165" y="-165" width="330" height="290" rx="6" fill="#dbe9f2"/>
<rect x="-165" y="-165" width="330" height="290" rx="6" fill="none" stroke="#c9a227" stroke-width="26"/>
<rect x="-140" y="-140" width="280" height="240" fill="none" stroke="#e8c95a" stroke-width="4"/>
<g fill="#9aa7ad" transform="translate(10,-10) rotate(-35)"><use href="#spoon" transform="scale(1.45)"/></g>
<ellipse cx="-12" cy="-90" rx="12" ry="20" fill="#ffffff" fill-opacity="0.6" transform="rotate(-35 -12 -90)"/>
<use href="#hat" transform="translate(-150,-175) rotate(-22) scale(0.7)"/>
<g fill="#ffffff">
  <use href="#spoon" transform="translate(-235,-40) rotate(-60) scale(0.65)"/>
  <use href="#spoon" transform="translate(225,-150) rotate(40) scale(0.6)"/>
  <use href="#spoon" transform="translate(-215,165) rotate(-120) scale(0.55)"/>
  <use href="#spoon" transform="translate(240,30) rotate(110) scale(0.5)"/>
</g>
<g stroke="#ffffff" stroke-opacity="0.55" stroke-width="5" stroke-linecap="round">
  <line x1="-300" y1="-10" x2="-270" y2="-5"/><line x1="-295" y1="15" x2="-262" y2="12"/>
  <line x1="270" y1="-190" x2="248" y2="-172"/><line x1="290" y1="-170" x2="262" y2="-152"/>
</g>
<g transform="translate(165,160) rotate(-28)">
  <ellipse cx="0" cy="0" rx="78" ry="46" fill="#8b4a2b"/>
  <path d="M-52,-26 Q-58,0 -52,26 M52,-26 Q58,0 52,26" fill="none" stroke="#ffffff" stroke-width="6"/>
  <line x1="-28" y1="-12" x2="28" y2="-12" stroke="#ffffff" stroke-width="6" stroke-linecap="round"/>
  <path d="M-18,-20 L-18,-4 M-6,-20 L-6,-4 M6,-20 L6,-4 M18,-20 L18,-4" stroke="#ffffff" stroke-width="5" stroke-linecap="round"/>
</g>
<use href="#holly" transform="translate(-75,125) scale(0.75)"/>
"@

$icons['Movies'] = @"
<rect x="-200" y="-40" width="400" height="230" rx="16" fill="#1b2a2f"/>
<rect x="-200" y="-40" width="400" height="230" rx="16" fill="none" stroke="#ffffff" stroke-width="8"/>
<line x1="-160" y1="40" x2="160" y2="40" stroke="#ffffff" stroke-opacity="0.6" stroke-width="7"/>
<line x1="-160" y1="95" x2="160" y2="95" stroke="#ffffff" stroke-opacity="0.6" stroke-width="7"/>
<line x1="-160" y1="150" x2="60" y2="150" stroke="#ffffff" stroke-opacity="0.6" stroke-width="7"/>
<g transform="rotate(-14 -200 -50)">
  <clipPath id="clap"><rect x="-200" y="-125" width="400" height="75" rx="10"/></clipPath>
  <g clip-path="url(#clap)">
    <rect x="-200" y="-125" width="400" height="75" fill="#ffffff"/>
    <path d="M-190,-125 L-130,-125 L-170,-50 L-230,-50 Z M-70,-125 L-10,-125 L-50,-50 L-110,-50 Z M50,-125 L110,-125 L70,-50 L10,-50 Z M170,-125 L230,-125 L190,-50 L130,-50 Z" fill="#d62828"/>
  </g>
  <rect x="-200" y="-125" width="400" height="75" rx="10" fill="none" stroke="#ffffff" stroke-width="6"/>
</g>
<use href="#holly" transform="translate(140,165) scale(0.9)"/>
<use href="#hat" transform="translate(-120,-150) rotate(-20) scale(0.75)"/>
"@

$icons['Music'] = @"
<path d="M-95,-150 L135,-195 L135,-125 L-95,-80 Z" fill="#ffffff"/>
<rect x="-110" y="-150" width="22" height="270" fill="#ffffff"/>
<rect x="120" y="-195" width="22" height="270" fill="#ffffff"/>
<ellipse cx="-145" cy="125" rx="62" ry="45" fill="#ffffff" transform="rotate(-20 -145 125)"/>
<ellipse cx="85" cy="80" rx="62" ry="45" fill="#ffffff" transform="rotate(-20 85 80)"/>
<use href="#hat" transform="translate(-60,-175) rotate(-14) scale(0.7)"/>
<g transform="translate(170,150)">
  <path d="M-55,40 C-55,-30 -35,-60 0,-60 C35,-60 55,-30 55,40 Z" fill="#ffd23f"/>
  <rect x="-62" y="35" width="124" height="16" rx="8" fill="#e0b12a"/>
  <circle cx="0" cy="58" r="12" fill="#e0b12a"/>
  <path d="M0,-60 C-30,-95 -55,-70 -35,-55 Z M0,-60 C30,-95 55,-70 35,-55 Z" fill="#d62828"/>
</g>
"@

$icons['Music Videos'] = @"
<rect x="-215" y="-145" width="430" height="290" rx="28" fill="#1b2a2f" stroke="#ffffff" stroke-width="10"/>
<circle cx="0" cy="0" r="85" fill="#d62828"/>
<path d="M-28,-48 L55,0 L-28,48 Z" fill="#ffffff"/>
<g transform="translate(190,120)">
  <circle cx="0" cy="0" r="78" fill="#ffd23f"/>
  <rect x="2" y="-50" width="12" height="70" fill="#1b2a2f"/>
  <ellipse cx="-10" cy="22" rx="22" ry="16" fill="#1b2a2f" transform="rotate(-20 -10 22)"/>
  <path d="M14,-50 Q40,-40 38,-15 Q30,-30 14,-30 Z" fill="#1b2a2f"/>
</g>
<use href="#hat" transform="translate(-180,-150) rotate(-22) scale(0.75)"/>
"@

$icons['Playlists'] = @"
<rect x="-215" y="-185" width="430" height="370" rx="28" fill="#ffffff" fill-opacity="0.12" stroke="#ffffff" stroke-width="8"/>
<g transform="translate(-140,-95)"><rect x="-6" y="-38" width="12" height="12" fill="#c9b37a"/><circle r="28" fill="#d62828"/></g>
<rect x="-85" y="-110" width="250" height="30" rx="15" fill="#ffffff"/>
<g transform="translate(-140,5)"><rect x="-6" y="-38" width="12" height="12" fill="#c9b37a"/><circle r="28" fill="#ffd23f"/></g>
<rect x="-85" y="-10" width="210" height="30" rx="15" fill="#ffffff"/>
<g transform="translate(-140,105)"><rect x="-6" y="-38" width="12" height="12" fill="#c9b37a"/><circle r="28" fill="#4fd17a"/></g>
<rect x="-85" y="90" width="160" height="30" rx="15" fill="#ffffff"/>
<g transform="translate(165,135)"><circle r="62" fill="#d62828"/><path d="M-20,-34 L38,0 L-20,34 Z" fill="#ffffff"/></g>
<use href="#hat" transform="translate(-170,-185) rotate(-20) scale(0.75)"/>
"@

$icons['Stand Up'] = @"
<polygon points="-30,-280 30,-280 230,210 -230,210" fill="#fff6d5" fill-opacity="0.13"/>
<rect x="-10" y="-20" width="20" height="200" fill="#9aa7ad"/>
<ellipse cx="0" cy="195" rx="110" ry="22" fill="#9aa7ad"/>
<path d="M-75,-90 L-75,-55 Q-75,0 0,0 Q75,0 75,-55 L75,-90" fill="none" stroke="#cfd8dc" stroke-width="12"/>
<rect x="-55" y="-215" width="110" height="170" rx="55" fill="#cfd8dc"/>
<path d="M-55,-170 L55,-170 M-55,-140 L55,-140 M-55,-110 L55,-110 M-30,-215 L-30,-45 M0,-215 L0,-45 M30,-215 L30,-45" stroke="#8d9aa0" stroke-width="5"/>
<rect x="-55" y="-215" width="110" height="170" rx="55" fill="none" stroke="#ffffff" stroke-width="6"/>
<use href="#hat" transform="translate(5,-200) rotate(10) scale(0.7)"/>
<use href="#holly" transform="translate(0,-25) scale(0.7)"/>
"@

$icons['Star Wars'] = @"
<g filter="url(#saber)" opacity="0.9">
  <rect x="-15" y="-260" width="30" height="330" rx="15" fill="#3cff7a" transform="rotate(-35)"/>
  <rect x="-15" y="-260" width="30" height="330" rx="15" fill="#ff3b3b" transform="rotate(35)"/>
</g>
<rect x="-9" y="-255" width="18" height="320" rx="9" fill="#eafff0" transform="rotate(-35)"/>
<rect x="-9" y="-255" width="18" height="320" rx="9" fill="#ffecec" transform="rotate(35)"/>
<rect x="-14" y="60" width="28" height="95" rx="6" fill="#9aa7ad" transform="rotate(-35)"/>
<rect x="-14" y="60" width="28" height="95" rx="6" fill="#9aa7ad" transform="rotate(35)"/>
<circle cx="0" cy="20" r="118" fill="#d62828"/>
<path d="M-118,20 A118,118 0 0 0 118,20 A118,60 0 0 1 -118,20 Z" fill="#b51f1f"/>
<ellipse cx="-40" cy="-25" rx="30" ry="18" fill="#ffffff" fill-opacity="0.35" transform="rotate(-30 -40 -25)"/>
<ellipse cx="0" cy="20" rx="190" ry="48" fill="none" stroke="#ffd23f" stroke-width="12" transform="rotate(-16)"/>
<rect x="-24" y="-118" width="48" height="26" rx="5" fill="#ffd23f"/>
<circle cx="0" cy="-128" r="13" fill="none" stroke="#ffd23f" stroke-width="6"/>
<g fill="#ffffff"><circle cx="-190" cy="-160" r="5"/><circle cx="175" cy="-185" r="6"/><circle cx="205" cy="105" r="4"/><circle cx="-210" cy="140" r="5"/></g>
"@

$icons['Trailers'] = @"
<g transform="translate(-60,85) rotate(-10)">
  <path d="M-190,-90 L190,-90 L190,-35 A28,28 0 0 0 190,35 L190,90 L-190,90 L-190,35 A28,28 0 0 0 -190,-35 Z" fill="#ffd23f"/>
  <rect x="-150" y="-62" width="300" height="124" rx="10" fill="none" stroke="#d62828" stroke-width="6" stroke-dasharray="14 10"/>
  <text x="0" y="17" text-anchor="middle" font-family="'Segoe UI Variable Display','Segoe UI',Arial,sans-serif" font-weight="800" font-size="46" fill="#d62828" letter-spacing="2">ADMIT ONE</text>
</g>
<g transform="translate(80,-105) rotate(12) scale(0.85)">
  <path d="M-170,-80 L170,-80 L170,-30 A25,25 0 0 0 170,30 L170,80 L-170,80 L-170,30 A25,25 0 0 0 -170,-30 Z" fill="#d62828"/>
  <rect x="-132" y="-54" width="264" height="108" rx="10" fill="none" stroke="#ffffff" stroke-width="5" stroke-dasharray="12 9"/>
  <path d="M-25,-32 L35,0 L-25,32 Z" fill="#ffffff"/>
</g>
<use href="#hat" transform="translate(175,-185) rotate(22) scale(0.65)"/>
<use href="#holly" transform="translate(150,175) scale(0.8)"/>
"@

$icons['TV Series'] = @"
<line x1="-10" y1="-125" x2="-95" y2="-235" stroke="#cfd8dc" stroke-width="9" stroke-linecap="round"/>
<line x1="10" y1="-125" x2="70" y2="-240" stroke="#cfd8dc" stroke-width="9" stroke-linecap="round"/>
<circle cx="-95" cy="-235" r="14" fill="#d62828"/><circle cx="70" cy="-240" r="14" fill="#ffd23f"/>
<rect x="-210" y="-130" width="420" height="290" rx="34" fill="#d62828"/>
<rect x="-180" y="-100" width="270" height="230" rx="26" fill="#0f2a33"/>
<g stroke="#ffffff" stroke-width="8" stroke-linecap="round" transform="translate(-45,15)">
  <line x1="0" y1="-62" x2="0" y2="62"/><line x1="-54" y1="-31" x2="54" y2="31"/><line x1="-54" y1="31" x2="54" y2="-31"/>
  <polyline points="-14,-48 0,-34 14,-48" fill="none"/><polyline points="-14,48 0,34 14,48" fill="none"/>
</g>
<circle cx="150" cy="-45" r="26" fill="#ffd23f"/><circle cx="150" cy="30" r="26" fill="#ffd23f"/>
<rect x="125" y="85" width="50" height="10" rx="5" fill="#b51f1f"/><rect x="125" y="105" width="50" height="10" rx="5" fill="#b51f1f"/>
<rect x="-160" y="160" width="26" height="40" rx="6" fill="#b51f1f"/><rect x="134" y="160" width="26" height="40" rx="6" fill="#b51f1f"/>
<use href="#hat" transform="translate(150,-135) rotate(18) scale(0.7)"/>
"@

# Trailers for films not out yet: a cinema marquee with chasing bulbs and "COMING SOON".
$marqueeBulbs = New-Object System.Text.StringBuilder
$bulbPoints = @()
for ($x = -200; $x -le 200; $x += 40) { $bulbPoints += , @($x, -130); $bulbPoints += , @($x, 80) }
foreach ($y in -88, -46, -4, 38) { $bulbPoints += , @(-200, $y); $bulbPoints += , @(200, $y) }
foreach ($pt in $bulbPoints) {
    [void]$marqueeBulbs.Append("<circle cx='$($pt[0])' cy='$($pt[1])' r='16' fill='#ffd23f' opacity='0.45' filter='url(#blur)'/><circle cx='$($pt[0])' cy='$($pt[1])' r='9' fill='#fff3b0'/>")
}
$icons['Upcoming movies'] = @"
<rect x="-150" y="95" width="26" height="110" fill="#7a4a2a"/>
<rect x="124" y="95" width="26" height="110" fill="#7a4a2a"/>
<rect x="-225" y="-155" width="450" height="260" rx="22" fill="#d62828"/>
<rect x="-225" y="-155" width="450" height="260" rx="22" fill="none" stroke="#b51f1f" stroke-width="8"/>
$($marqueeBulbs.ToString())
<rect x="-172" y="-104" width="344" height="158" rx="12" fill="#fff6d5"/>
<text x="0" y="-32" text-anchor="middle" font-family="'Segoe UI Variable Display','Segoe UI',Arial,sans-serif" font-weight="800" font-size="62" letter-spacing="4" fill="#1b2a2f">COMING</text>
<text x="0" y="38" text-anchor="middle" font-family="'Segoe UI Variable Display','Segoe UI',Arial,sans-serif" font-weight="800" font-size="62" letter-spacing="4" fill="#d62828">SOON</text>
<g transform="translate(185,165)">
  <circle r="72" fill="#cfd8dc"/>
  <circle r="72" fill="none" stroke="#9aa7ad" stroke-width="6"/>
  <g fill="#1b2a2f"><circle cy="-38" r="17"/><circle cy="38" r="17"/><circle cx="-38" r="17"/><circle cx="38" r="17"/></g>
  <circle r="12" fill="#9aa7ad"/>
</g>
<use href="#hat" transform="translate(-185,-160) rotate(-20) scale(0.7)"/>
<use href="#holly" transform="translate(175,-150) rotate(12) scale(0.75)"/>
"@

# ---------- Render ----------

function Invoke-EdgeScreenshot([string]$svgPath, [string]$pngPath) {
    $profileDir = Join-Path $env:TEMP ('sla-xmas-' + [guid]::NewGuid().ToString('N'))
    if (Test-Path $pngPath) { Remove-Item $pngPath -Force }
    $uri = ([System.Uri]$svgPath).AbsoluteUri
    $p = Start-Process -FilePath $edge -PassThru -WindowStyle Hidden -ArgumentList @(
        '--headless=new', '--disable-gpu', '--hide-scrollbars', '--force-device-scale-factor=1',
        "--user-data-dir=$profileDir", '--window-size=1920,1080', "--screenshot=`"$pngPath`"", $uri)
    $deadline = (Get-Date).AddSeconds(30)
    while (-not (Test-Path $pngPath) -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 300 }
    Start-Sleep -Milliseconds 500
    if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue }
    Get-CimInstance Win32_Process -Filter "Name='msedge.exe'" |
        Where-Object { $_.CommandLine -like "*$profileDir*" } |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    Remove-Item -Recurse -Force $profileDir -ErrorAction SilentlyContinue
    if (-not (Test-Path $pngPath)) { throw "Edge did not render $svgPath" }
}

$jpegCodec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
$quality = New-Object System.Drawing.Imaging.EncoderParameters 1
$quality.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), 90L

foreach ($name in $icons.Keys) {
    $svgPath = Join-Path $svgDir "$name.svg"
    $pngPath = Join-Path $svgDir "$name.png"
    $jpgPath = Join-Path $outDir "$name.jpg"
    [System.IO.File]::WriteAllText($svgPath, (Get-Svg $name $icons[$name]), (New-Object System.Text.UTF8Encoding $false))
    Invoke-EdgeScreenshot $svgPath $pngPath
    $img = [System.Drawing.Image]::FromFile($pngPath)
    try { $img.Save($jpgPath, $jpegCodec, $quality) } finally { $img.Dispose() }
    Remove-Item $pngPath -Force
    Write-Host "Rendered $name"
}

# Contact sheet for a quick overview (4 per row).
$names = @($icons.Keys)
$cols = 4; $w = 480; $h = 270; $rows = [math]::Ceiling($names.Count / $cols)
$sheet = New-Object System.Drawing.Bitmap ($cols * $w), ($rows * $h)
$g = [System.Drawing.Graphics]::FromImage($sheet)
$g.Clear([System.Drawing.Color]::FromArgb(20, 20, 20))
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
for ($i = 0; $i -lt $names.Count; $i++) {
    $img = [System.Drawing.Image]::FromFile((Join-Path $outDir "$($names[$i]).jpg"))
    $g.DrawImage($img, ($i % $cols) * $w, [math]::Floor($i / $cols) * $h, $w, $h)
    $img.Dispose()
}
$g.Dispose()
$sheet.Save((Join-Path $PSScriptRoot 'christmas-overview.jpg'), $jpegCodec, $quality)
$sheet.Dispose()
Write-Host "Done: $outDir"
