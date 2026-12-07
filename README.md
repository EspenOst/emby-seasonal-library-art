# Seasonal Library Art for Emby

Give your Emby libraries new images for the seasons and holidays. Upload a **main image** for each library,
add **theme seasons** such as Christmas, Halloween or Summer with their own images, and the plugin swaps
the library images automatically every night.

![Seasonal Library Art](art/thumb.svg)

- Works with any set of libraries, with Live TV, and with channels from plugins (such as Trailers) that show up next to
  them. You decide which libraries each theme changes.
- **Suggested periods** when you add a theme season: start typing a name ("Christmas", "jul", "Ostern",
  "høst", "Ramadan", …) and matching suggestions appear with their dates for this year. Without a name you get
  every suggestion, soonest first.
- Dates that move every year are handled: Easter (Western and Orthodox), "4th Thursday of November",
  "the Sunday on or after 27 November" (Advent), and dates in the Chinese, Islamic (Hijri) and Hebrew calendars.
- Overlapping periods are fine: the theme highest in the list wins. A library without an image for that
  theme falls through to the next active theme, then to its main image.
- Preview any day in the dashboard to see what each library will show, plus a timeline of the coming year.

Requires **Emby Server 4.9** or later (built against the 4.9.1.90 SDK).

## Install

1. Build the plugin (see [Building](#building)) or download `Emby.SeasonalLibraryArt.dll` from a release.
2. Copy the DLL to Emby's plugin folder:
   - Windows: `%AppData%\Emby-Server\programdata\plugins\`
   - Linux: `/var/lib/emby/plugins/`
   - Docker: the `plugins` folder inside the container's `/config`
3. Restart Emby Server.
4. Open **Settings → Plugins → Seasonal Library Art** (it is also in the dashboard menu).

## Using it

### Main images

Under **Main images**, upload an image per library, or click **Use current** to keep the image the library has
in Emby today. The main image is shown whenever no theme season with an image for that library is active.

A library without a main image goes back to the image it had before the plugin first changed it. The plugin
makes a backup the first time it changes a library, and puts it back when nothing else applies. Libraries
with no images in the plugin at all are never touched.

### Theme seasons

Click **Add theme season**:

1. Type a name, or just pick one of the **suggested periods**. Picking a suggestion fills in its dates
   (and the name, if you have not typed one).
2. Adjust the **period** if you like. Start and end each have a type:

   | Type | Example |
   |---|---|
   | Fixed date | 1 December |
   | Relative to Easter | Easter Sunday − 7 days (Palm Sunday) |
   | Relative to Orthodox Easter | Orthodox Easter + 1 day |
   | Weekday of a month | 4th Thursday of November, last Monday of May |
   | Weekday on or after a date | Sunday on or after 27 November (1st Advent) |
   | Lunar calendar date | 1 Ramadan (Islamic), 1st day of the 1st month (Chinese), 25 Kislev (Hebrew) |

   Each can be moved with an offset in days. Both the first and last day are included. If the end comes
   before the start, the period runs into the next year (e.g. 1 December → end of February). The editor
   shows the next two periods and any overlaps with other themes.
3. Upload images for the libraries this theme should change. Leave the others empty.
4. Click **Save theme season**.

Drag the themes in the list (by the ⠿ handle) to set priorities, or focus the handle and use the arrow keys. New holidays are placed above the seasons, so Christmas wins over
Winter by default. The checkbox turns a theme off without deleting it.

Images look best at 16:9 (for example 1920×1080). JPEG, PNG, WebP and GIF up to 25 MB are accepted.

### When images change

The scheduled task **Apply seasonal library images** runs just after midnight and when the server starts.
Change its schedule under **Settings → Scheduled Tasks**. Saving in the plugin page and uploading images take
effect right away. **Apply now** rewrites every image the plugin manages.

The plugin only writes an image when the right image for a library changes, so the nightly run usually does
nothing.

### Hemisphere

Under **Settings**, choose the northern or southern hemisphere. It only affects the suggested dates for the
four seasons (meteorological: spring is March–May in the north and September–November in the south).

## Suggestions included

Seasons (both hemispheres), Christmas, Advent, New Year, Valentine's Day, Carnival, Easter, Orthodox Easter,
Orthodox Christmas, Halloween, Pride Month, Star Wars Day, 17 May (Norway), National Day (Sweden),
Constitution Day (Denmark), Independence Day (Finland), Midsummer, St. Lucia, Thanksgiving (US and Canada),
Independence Day (US), Canada Day, Day of the Dead, St. Patrick's Day, Bonfire Night, Oktoberfest,
King's Day (Netherlands), Lunar New Year, Mid-Autumn Festival, Ramadan & Eid al-Fitr, Eid al-Adha, Hanukkah,
Passover, and Rosh Hashanah & Yom Kippur.

Every suggestion is only a starting point; you can change the dates after picking it. Missing a holiday?
Add it to `PresetCatalog.cs` and open a pull request.

## Good to know

- The plugin sets the library's **Primary** image, which Emby shows on the home screen and in the library list.
- If you change a library's image in Emby yourself while the plugin manages it, the plugin overwrites it at the
  next change. Use **Use current** under Main images to keep an image you set in Emby.
- Islamic dates use the Umm al-Qura calendar (valid until 2077). Islamic holidays can differ by a day locally.
  Holidays based on the Hindu calendar (such as Diwali) can't be calculated yet. Add them as fixed dates and
  adjust them each year.
- Dates follow the server's local time zone.
- Data is stored in Emby's plugin configuration folder: settings in `SeasonalLibraryArt.xml`, images and state
  in the `SeasonalLibraryArt` folder. Images of deleted themes are cleaned up automatically.

## Building

Requires the .NET 8 SDK or newer.

```powershell
.\build.ps1
```

This runs the tests and writes `dist\Emby.SeasonalLibraryArt.dll`.

The plugin's picture is `art/thumb.svg`. After changing it, run
`powershell -ExecutionPolicy Bypass -File art\build-art.ps1` (needs Microsoft Edge) to regenerate
`src/SeasonalLibraryArt/Resources/thumb.png`.

### Layout

| Path | What |
|---|---|
| `src/SeasonalLibraryArt/Dates` | Date rules, presets/suggestions and the schedule (no Emby dependencies, unit tested) |
| `src/SeasonalLibraryArt/Imaging` | Image storage and the code that sets library images in Emby |
| `src/SeasonalLibraryArt/Api` | REST endpoints used by the dashboard page (`/SeasonalLibraryArt/...`, admins only) |
| `src/SeasonalLibraryArt/Tasks` | The scheduled task |
| `src/SeasonalLibraryArt/Web` | The dashboard page (HTML + JS) |
| `tests` | xUnit tests for the date logic |
