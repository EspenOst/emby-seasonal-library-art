define(['loading'], function (loading) {
    'use strict';

    var pluginId = 'b6a1f3d2-7c4e-4f19-9a85-2e6d0c71f5ab';

    var MONTHS = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];
    var WEEKDAYS = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
    var NTH = { '1': '1st', '2': '2nd', '3': '3rd', '4': '4th', '5': '5th', '-1': 'Last' };
    var RULE_TYPES = [
        ['Fixed', 'Fixed date'],
        ['Easter', 'Relative to Easter'],
        ['OrthodoxEaster', 'Relative to Orthodox Easter'],
        ['NthWeekday', 'Weekday of a month'],
        ['WeekdayOnOrAfter', 'Weekday on or after a date'],
        ['Lunar', 'Lunar calendar date']
    ];
    var CALENDARS = [['Chinese', 'Chinese'], ['Hijri', 'Islamic (Hijri)'], ['Hebrew', 'Hebrew']];
    var LUNAR_MONTHS = {
        Chinese: ['1st month', '2nd month', '3rd month', '4th month', '5th month', '6th month', '7th month', '8th month', '9th month', '10th month', '11th month', '12th month'],
        Hijri: ['Muharram', 'Safar', 'Rabi al-Awwal', 'Rabi al-Thani', 'Jumada al-Ula', 'Jumada al-Akhirah', 'Rajab', 'Shaban', 'Ramadan', 'Shawwal', 'Dhu al-Qadah', 'Dhu al-Hijjah'],
        Hebrew: ['Tishrei', 'Cheshvan', 'Kislev', 'Tevet', 'Shevat', 'Adar', 'Nisan', 'Iyar', 'Sivan', 'Tammuz', 'Av', 'Elul']
    };
    var SEASON_PRESETS = ['spring', 'summer', 'autumn', 'winter'];
    var COLORS = ['#e0503a', '#3f9e4d', '#e8901c', '#8e44ad', '#2f80d1', '#16a085', '#c0392b', '#5c6bc0', '#b5b52a', '#d63384', '#8d6e63', '#0097a7'];
    var SUGGESTIONS_VISIBLE = 8;

    // ---------- Small helpers ----------

    function esc(value) {
        return String(value == null ? '' : value)
            .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;').replace(/'/g, '&#39;');
    }

    function clone(obj) {
        return JSON.parse(JSON.stringify(obj));
    }

    function newId() {
        var s = 't';
        for (var i = 0; i < 12; i++) {
            s += Math.floor(Math.random() * 16).toString(16);
        }
        return s;
    }

    function parseDate(text) {
        var p = String(text).split('-');
        return new Date(+p[0], +p[1] - 1, +p[2]);
    }

    function isoDate(date) {
        var m = date.getMonth() + 1, d = date.getDate();
        return date.getFullYear() + '-' + (m < 10 ? '0' : '') + m + '-' + (d < 10 ? '0' : '') + d;
    }

    function fmt(text, withYear) {
        var opts = { day: 'numeric', month: 'short' };
        if (withYear) {
            opts.year = 'numeric';
        }
        return parseDate(text).toLocaleDateString(undefined, opts);
    }

    function fmtPeriod(p) {
        if (!p) {
            return '';
        }
        var sameYear = p.Start.substring(0, 4) === p.End.substring(0, 4);
        if (p.Start === p.End) {
            return fmt(p.Start, true);
        }
        return fmt(p.Start, !sameYear) + ' – ' + fmt(p.End, true);
    }

    function periodDays(p) {
        return Math.round((parseDate(p.End) - parseDate(p.Start)) / 86400000) + 1;
    }

    function offsetText(days) {
        if (!days) {
            return '';
        }
        return (days > 0 ? ' + ' : ' − ') + Math.abs(days) + (Math.abs(days) === 1 ? ' day' : ' days');
    }

    function lunarMonthName(calendar, month) {
        var names = LUNAR_MONTHS[calendar] || [];
        return names[month - 1] || ('month ' + month);
    }

    function ruleText(r) {
        if (!r) {
            return '';
        }
        var off = offsetText(r.OffsetDays);
        switch (r.Type) {
            case 'Easter':
                return 'Easter Sunday' + off;
            case 'OrthodoxEaster':
                return 'Orthodox Easter' + off;
            case 'NthWeekday':
                return (NTH[String(r.Nth)] || r.Nth) + ' ' + WEEKDAYS[r.Weekday] + ' of ' + MONTHS[r.Month - 1] + off;
            case 'WeekdayOnOrAfter':
                return WEEKDAYS[r.Weekday] + ' on/after ' + r.Day + ' ' + MONTHS[r.Month - 1] + off;
            case 'Lunar':
                return r.Day + ' ' + lunarMonthName(r.Calendar, r.Month) + ' (' + (r.Calendar === 'Hijri' ? 'Islamic' : r.Calendar) + ')' + off;
            default:
                return r.Day + ' ' + MONTHS[r.Month - 1] + off;
        }
    }

    function fixedRule(date) {
        return { Type: 'Fixed', Month: date.getMonth() + 1, Day: date.getDate(), Weekday: 0, Nth: 1, Calendar: null, OffsetDays: 0 };
    }

    function options(list, selected) {
        return list.map(function (o) {
            return '<option value="' + esc(o[0]) + '"' + (String(o[0]) === String(selected) ? ' selected' : '') + '>' + esc(o[1]) + '</option>';
        }).join('');
    }

    function apiUrl(path, query) {
        return ApiClient.getUrl('SeasonalLibraryArt/' + path, query);
    }

    function pluginImageUrl(slot, libraryId, version) {
        return apiUrl('Images/' + encodeURIComponent(slot) + '/' + encodeURIComponent(libraryId), { api_key: ApiClient.accessToken(), v: version || '' });
    }

    function embyImageUrl(libraryId) {
        return ApiClient.getUrl('Items/' + encodeURIComponent(libraryId) + '/Images/Primary', { maxWidth: 480, v: Date.now() });
    }

    function postJson(path, body, query) {
        return ApiClient.ajax({
            type: 'POST',
            url: apiUrl(path, query),
            data: JSON.stringify(body || {}),
            contentType: 'application/json',
            dataType: 'json'
        });
    }

    function errorText(err, fallback) {
        if (err && typeof err.text === 'function') {
            return err.text().then(function (t) {
                return (t && t.length < 300 ? t : null) || (fallback + ' (HTTP ' + err.status + ')');
            }, function () {
                return fallback;
            });
        }
        return Promise.resolve((err && err.message) || fallback);
    }

    function debounce(fn, ms) {
        var timer = null;
        return function () {
            var args = arguments;
            clearTimeout(timer);
            timer = setTimeout(function () {
                fn.apply(null, args);
            }, ms);
        };
    }

    // ---------- Page controller ----------

    return function (view) {
        var config = null;
        var overview = null;
        var previewDate = '';
        var editing = null; // { theme, isNew, lastSuggestionName, suggestions, showAll }

        function $(id) {
            return view.querySelector('#' + id);
        }

        function setStatus(text, isError) {
            var el = $('slaStatus');
            el.textContent = text || '';
            el.classList.toggle('sla-error', !!isError);
        }

        function fail(fallback) {
            return function (err) {
                return errorText(err, fallback).then(function (message) {
                    setStatus(message, true);
                });
            };
        }

        function themes() {
            return config && config.Themes ? config.Themes : [];
        }

        function themeById(id) {
            if (editing && editing.theme.Id === id) {
                return editing.theme;
            }
            return themes().filter(function (t) {
                return t.Id === id;
            })[0];
        }

        function colorOf(id) {
            var list = previewThemes();
            for (var i = 0; i < list.length; i++) {
                if (list[i].Id === id) {
                    return COLORS[i % COLORS.length];
                }
            }
            return '#888';
        }

        function isSeason(theme) {
            return SEASON_PRESETS.indexOf(theme.PresetId) >= 0;
        }

        /** Where a new theme goes: holidays above the seasons, seasons at the bottom. */
        function insertIndex(theme) {
            var list = themes();
            if (isSeason(theme)) {
                return list.length;
            }
            for (var i = 0; i < list.length; i++) {
                if (isSeason(list[i])) {
                    return i;
                }
            }
            return list.length;
        }

        /** The theme list including unsaved edits, as sent to the server for previews. */
        function previewThemes() {
            var list = themes().slice();
            if (editing) {
                var idx = -1;
                for (var i = 0; i < list.length; i++) {
                    if (list[i].Id === editing.theme.Id) {
                        idx = i;
                    }
                }
                if (idx >= 0) {
                    list[idx] = editing.theme;
                } else {
                    list.splice(insertIndex(editing.theme), 0, editing.theme);
                }
            }
            return list;
        }

        function themeInfo(id) {
            return overview ? overview.Themes.filter(function (t) {
                return t.Id === id;
            })[0] : null;
        }

        function librariesWithImage(slot) {
            return overview ? overview.Libraries.filter(function (l) {
                return l.Images && l.Images[slot];
            }) : [];
        }

        // ---------- Loading & saving ----------

        function load() {
            loading.show();
            return ApiClient.getPluginConfiguration(pluginId).then(function (c) {
                config = c || {};
                config.Themes = config.Themes || [];
                config.Hemisphere = config.Hemisphere || 'North';
                $('slaHemisphere').value = config.Hemisphere;
                return refresh();
            }).catch(fail('Could not load the settings')).then(function () {
                loading.hide();
            });
        }

        function refresh() {
            return postJson('Overview', { Themes: previewThemes(), Date: previewDate || null }).then(function (o) {
                overview = o;
                renderAll();
            }).catch(fail('Could not load the overview'));
        }

        var refreshSoon = debounce(refresh, 300);

        function save(applyAfter) {
            setStatus('Saving…');
            return ApiClient.updatePluginConfiguration(pluginId, config).then(function () {
                setStatus('Saved.');
                return applyAfter === false ? refresh() : applyNow(false, true);
            }).catch(fail('Could not save the settings'));
        }

        function applyNow(force, quiet) {
            if (!quiet) {
                loading.show();
            }
            return postJson('Apply', null, { Force: !!force }).then(function (results) {
                var changed = results.filter(function (r) {
                    return r.Action === 'Applied' || r.Action === 'Restored' || r.Action === 'Removed';
                });
                var failed = results.filter(function (r) {
                    return r.Action === 'Failed';
                });
                if (failed.length) {
                    setStatus('Could not update ' + failed.map(function (r) {
                        return r.LibraryName + (r.Message ? ' (' + r.Message + ')' : '');
                    }).join(', '), true);
                } else if (changed.length) {
                    setStatus('Saved. Updated ' + changed.map(function (r) {
                        return r.LibraryName;
                    }).join(', ') + '.');
                } else if (!quiet) {
                    setStatus('All libraries already show the right image.');
                }
                return refresh();
            }).catch(fail('Could not apply the images')).then(function () {
                loading.hide();
            });
        }

        // ---------- Images ----------

        function pickAndUpload(slot, libraryId) {
            var input = document.createElement('input');
            input.type = 'file';
            input.accept = 'image/jpeg,image/png,image/webp,image/gif';
            input.addEventListener('change', function () {
                var file = input.files && input.files[0];
                if (!file) {
                    return;
                }
                if (file.size > 25 * 1024 * 1024) {
                    setStatus('The image is larger than 25 MB.', true);
                    return;
                }
                var reader = new FileReader();
                reader.onload = function () {
                    var data = String(reader.result);
                    data = data.substring(data.indexOf(',') + 1);
                    loading.show();
                    setStatus('Uploading…');
                    ApiClient.ajax({
                        type: 'POST',
                        url: apiUrl('Images/' + encodeURIComponent(slot) + '/' + encodeURIComponent(libraryId)),
                        data: data,
                        contentType: file.type || 'image/jpeg',
                        dataType: 'json'
                    }).then(function () {
                        setStatus('Image stored.');
                        return afterImageChange(slot);
                    }).catch(fail('Upload failed')).then(function () {
                        loading.hide();
                    });
                };
                reader.readAsDataURL(file);
            });
            input.click();
        }

        function removeImage(slot, libraryId) {
            loading.show();
            return ApiClient.ajax({
                type: 'DELETE',
                url: apiUrl('Images/' + encodeURIComponent(slot) + '/' + encodeURIComponent(libraryId))
            }).then(function () {
                setStatus('Image removed.');
                return afterImageChange(slot);
            }).catch(fail('Could not remove the image')).then(function () {
                loading.hide();
            });
        }

        function copyCurrent(slot, libraryId) {
            loading.show();
            return postJson('Images/' + encodeURIComponent(slot) + '/' + encodeURIComponent(libraryId) + '/CopyCurrent').then(function () {
                setStatus('Copied the current Emby image.');
                return afterImageChange(slot);
            }).catch(fail('Could not copy the image')).then(function () {
                loading.hide();
            });
        }

        /** Saved themes and main images take effect right away; images of an unsaved theme wait for "Save theme season". */
        function afterImageChange(slot) {
            var saved = slot === 'default' || themes().some(function (t) {
                return t.Id === slot;
            });
            return saved ? applyNow(false, true) : refresh();
        }

        function thumbHtml(imageUrl, label, dim, emptyText) {
            return '<div class="sla-thumb' + (dim ? ' sla-dim' : '') + (imageUrl ? ' sla-hasImage' : '') + '">' +
                '<span class="sla-empty">' + esc(emptyText || 'No image') + '</span>' +
                (imageUrl ? '<img src="' + esc(imageUrl) + '" alt="" loading="lazy" onerror="this.parentNode.classList.remove(\'sla-hasImage\');this.remove()" />' : '') +
                (label ? '<span class="sla-thumbLabel">' + esc(label) + '</span>' : '') +
                '</div>';
        }

        // ---------- Rendering ----------

        function renderAll() {
            if (!overview) {
                return;
            }
            renderNow();
            renderThemeList();
            renderTimeline();
            renderDefaults();
            if (editing) {
                renderEditorDynamic();
            }
        }

        function renderNow() {
            var isPreview = !!previewDate;
            var active = overview.Themes.filter(function (t) {
                return t.ActiveOnDate;
            }).map(function (t) {
                var theme = themeById(t.Id);
                return theme ? theme.Name : '';
            }).filter(Boolean);

            var day = parseDate(overview.Date).toLocaleDateString(undefined, { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });
            $('slaNowText').innerHTML = (isPreview ? 'Preview of <b>' : 'Today, <b>') + esc(day) + '</b>: ' +
                (active.length ? 'active theme season' + (active.length > 1 ? 's' : '') + ': <b>' + esc(active.join(', ')) + '</b>' : 'no theme season is active');
            $('slaNowHelp').textContent = isPreview
                ? 'This is what the libraries would show on that day. Nothing is changed.'
                : 'What each library shows today.';
            $('slaPreviewReset').classList.toggle('sla-hidden', !isPreview);
            $('slaApplyNow').disabled = isPreview;

            $('slaNowGrid').innerHTML = overview.Libraries.map(function (lib) {
                var slot = lib.ShowingSlot;
                var usesPlugin = lib.Managed || Object.keys(lib.Images || {}).length > 0;
                var thumb;
                if (slot) {
                    var source = lib.ShowingThemeName ? lib.ShowingThemeName : slot === 'default' ? 'Main image' : 'Original image';
                    thumb = thumbHtml(pluginImageUrl(slot, lib.Id, lib.Images[slot]), source, false);
                } else if (usesPlugin) {
                    // No theme and no main image that day: the library goes back to what it had in Emby.
                    thumb = thumbHtml(null, 'Usual Emby image', false, 'Its usual Emby image');
                } else {
                    thumb = thumbHtml(embyImageUrl(lib.Id), 'Not changed by this plugin', true, 'Emby\'s automatic image');
                }
                return '<div class="sla-card">' + thumb +
                    '<div class="sla-cardBody"><div class="sla-cardTitle">' + esc(lib.Name) + '</div></div></div>';
            }).join('') || '<p class="sla-help">No libraries found.</p>';
        }

        function renderThemeList() {
            var list = themes();
            var libraryCount = overview.Libraries.length;
            if (!list.length) {
                $('slaThemeList').innerHTML = '<div class="sla-emptyList">No theme seasons yet. Click <b>Add theme season</b> to pick from suggestions like Christmas, Easter or the four seasons.</div>';
                return;
            }

            $('slaThemeList').innerHTML = list.map(function (theme, i) {
                var info = themeInfo(theme.Id);
                var withImage = librariesWithImage(theme.Id).length;
                var badges = '';
                if (!theme.Enabled) {
                    badges += '<span class="sla-badge">Off</span>';
                } else if (info && info.ActiveOnDate) {
                    badges += '<span class="sla-badge sla-on">' + (previewDate ? 'Active that day' : 'Active now') + '</span>';
                }
                if (!withImage) {
                    badges += '<span class="sla-badge sla-warn" title="This theme changes nothing until it has at least one image">No images</span>';
                }
                if (info && info.Problem) {
                    badges += '<span class="sla-badge sla-warn" title="' + esc(info.Problem) + '">Check dates</span>';
                }

                var next = info && info.Periods && info.Periods[0];
                var sub = esc(ruleText(theme.Start)) + ' → ' + esc(ruleText(theme.End));
                if (next) {
                    sub += ' · ' + (info.ActiveOnDate ? 'Now: ' : 'Next: ') + esc(fmtPeriod(next));
                }
                sub += ' · Images for ' + withImage + ' of ' + libraryCount + ' librar' + (libraryCount === 1 ? 'y' : 'ies');

                return '<div class="sla-theme' + (theme.Enabled ? '' : ' sla-off') + (list.length > 1 ? ' sla-sortable' : '') + '" data-id="' + esc(theme.Id) + '">' +
                    (list.length > 1 ? '<button type="button" class="sla-handle" title="Drag to change priority (or use the arrow keys)" aria-label="Move ' + esc(theme.Name) + '">⠿</button>' : '') +
                    '<span class="sla-prio">' + (i + 1) + '</span>' +
                    '<span class="sla-dot" style="background:' + colorOf(theme.Id) + '"></span>' +
                    '<div class="sla-themeMain"><div class="sla-themeName">' + esc(theme.Name) + badges + '</div>' +
                    '<div class="sla-themeSub">' + sub + '</div></div>' +
                    '<div class="sla-themeActions">' +
                    '<label class="sla-check" title="Enabled"><input type="checkbox" data-action="toggle"' + (theme.Enabled ? ' checked' : '') + ' /></label>' +
                    '<button type="button" class="sla-btn sla-small" data-action="edit">Edit</button>' +
                    '</div></div>';
            }).join('');
        }

        function renderTimeline() {
            var segments = overview.Timeline || [];
            if (!themes().length || !segments.length) {
                $('slaTimeline').innerHTML = '';
                return;
            }

            var start = parseDate(segments[0].Start);
            var total = 365;
            var bar = segments.map(function (s) {
                var days = periodDays(s);
                var theme = s.ThemeId ? themeById(s.ThemeId) : null;
                var title = fmtPeriod(s) + ': ' + (theme ? theme.Name : 'main images');
                return '<div style="width:' + (days / total * 100) + '%;background:' + (theme ? colorOf(theme.Id) : 'transparent') + '" title="' + esc(title) + '"></div>';
            }).join('');

            var months = '';
            var d = new Date(start.getFullYear(), start.getMonth() + 1, 1);
            while ((d - start) / 86400000 < total - 10) {
                var left = (d - start) / 86400000 / total * 100;
                var label = d.getMonth() === 0 ? String(d.getFullYear()) : d.toLocaleDateString(undefined, { month: 'short' });
                months += '<span style="left:' + left + '%">' + esc(label) + '</span>';
                d = new Date(d.getFullYear(), d.getMonth() + 1, 1);
            }

            var seen = {};
            var legend = segments.filter(function (s) {
                if (!s.ThemeId || seen[s.ThemeId]) {
                    return false;
                }
                seen[s.ThemeId] = true;
                return true;
            }).map(function (s) {
                var theme = themeById(s.ThemeId);
                return '<span><span class="sla-dot" style="background:' + colorOf(s.ThemeId) + '"></span>' + esc(theme ? theme.Name : '') + '</span>';
            }).join('');

            $('slaTimeline').innerHTML = '<div class="sla-fieldLabel">The coming year</div>' +
                '<div class="sla-bar">' + bar + '</div><div class="sla-months">' + months + '</div>' +
                '<div class="sla-legend">' + legend + '<span><span class="sla-dot" style="border:1px solid currentColor"></span>Main images</span></div>' +
                '<p class="sla-help">Shows which theme wins each day. A library without an image for that theme shows the next active theme or its main image.</p>';
        }

        function renderDefaults() {
            $('slaDefaultsGrid').innerHTML = overview.Libraries.map(function (lib) {
                var has = lib.Images && lib.Images['default'];
                var thumb = has
                    ? thumbHtml(pluginImageUrl('default', lib.Id, lib.Images['default']), 'Main image', false)
                    : thumbHtml(embyImageUrl(lib.Id), 'Current Emby image', true, 'Emby\'s automatic image');
                return '<div class="sla-card" data-library="' + esc(lib.Id) + '">' + thumb +
                    '<div class="sla-cardBody"><div class="sla-cardTitle">' + esc(lib.Name) + '</div>' +
                    '<div class="sla-cardActions">' +
                    '<button type="button" class="sla-btn sla-small" data-action="upload">' + (has ? 'Replace' : 'Upload') + '</button>' +
                    (has ? '<button type="button" class="sla-btn sla-small sla-danger" data-action="remove">Remove</button>'
                        : '<button type="button" class="sla-btn sla-small" data-action="copy" title="Keep the image the library has in Emby today as its main image">Use current</button>') +
                    '</div></div></div>';
            }).join('') || '<p class="sla-help">No libraries found.</p>';
        }

        // ---------- Theme editor ----------

        function openEditor(theme) {
            var isNew = !theme;
            editing = {
                isNew: isNew,
                theme: isNew ? {
                    Id: newId(),
                    Name: '',
                    Enabled: true,
                    PresetId: null,
                    Start: fixedRule(new Date()),
                    End: fixedRule(new Date(Date.now() + 13 * 86400000))
                } : clone(theme),
                lastSuggestionName: null,
                suggestions: [],
                showAll: false
            };

            $('slaEditorTitle').textContent = isNew ? 'New theme season' : 'Edit theme season';
            $('slaName').value = editing.theme.Name;
            $('slaEnabled').checked = editing.theme.Enabled !== false;
            $('slaEditorDelete').classList.toggle('sla-hidden', isNew);
            $('slaEditor').classList.remove('sla-hidden');
            $('slaThemesSection').classList.add('sla-hidden');
            $('slaDefaultsSection').classList.add('sla-hidden');
            $('slaSettingsSection').classList.add('sla-hidden');

            renderRuleEditors();
            loadSuggestions();
            refresh();
            $('slaEditor').scrollIntoView({ behavior: 'smooth', block: 'start' });
            if (isNew) {
                $('slaName').focus();
            }
        }

        function closeEditor() {
            editing = null;
            $('slaEditor').classList.add('sla-hidden');
            $('slaThemesSection').classList.remove('sla-hidden');
            $('slaDefaultsSection').classList.remove('sla-hidden');
            $('slaSettingsSection').classList.remove('sla-hidden');
        }

        function loadSuggestions() {
            if (!editing) {
                return;
            }
            var query = $('slaName').value.trim();
            if (query && query === editing.lastSuggestionName) {
                // The name came from a suggestion: keep showing the full list.
                query = '';
            }
            var existing = themes().map(function (t) {
                return t.PresetId;
            }).filter(Boolean).join(',');

            ApiClient.getJSON(apiUrl('Suggestions', {
                Query: query,
                Hemisphere: config.Hemisphere,
                Existing: existing,
                Date: previewDate || null
            })).then(function (list) {
                if (!editing) {
                    return;
                }
                editing.suggestions = list;
                editing.query = query;
                renderSuggestions();
            }).catch(fail('Could not load suggestions'));
        }

        var loadSuggestionsSoon = debounce(loadSuggestions, 250);

        function renderSuggestions() {
            var list = editing.suggestions || [];
            var query = editing.query;
            var noMatch = query && !list.length;

            $('slaSuggestionsTitle').textContent = query && list.length ? 'Suggested periods for “' + query + '”' : 'Suggested periods';
            $('slaSuggestionsHelp').textContent = noMatch
                ? 'No suggestions match “' + query + '”. Pick the dates yourself below, start from the custom period, or clear the name to see every suggestion.'
                : (query ? 'Click a suggestion to use its dates. You can adjust them afterwards.'
                    : 'Coming up first. Click one to use its name and dates, or type a name to search (also in other languages, e.g. “jul”, “Ostern”, “høst”).');

            var visible = editing.showAll || query ? list : list.slice(0, SUGGESTIONS_VISIBLE);
            var today = new Date();
            var custom = {
                PresetId: null,
                Name: query || 'Custom period',
                Region: 'Starts today, two weeks',
                Start: fixedRule(today),
                End: fixedRule(new Date(today.getTime() + 13 * 86400000)),
                Next: { Start: isoDate(today), End: isoDate(new Date(today.getTime() + 13 * 86400000)) },
                custom: true
            };
            if (noMatch) {
                visible = [custom];
            }

            $('slaSuggestions').innerHTML = visible.map(function (s, i) {
                var selected = !s.custom && editing.theme.PresetId === s.PresetId;
                var meta = s.custom ? s.Region : (s.Category === 'Season' ? 'Season' : s.Region) +
                    (s.Next ? ' · ' + periodDays(s.Next) + (periodDays(s.Next) === 1 ? ' day' : ' days') : '');
                return '<button type="button" class="sla-suggestion' + (selected ? ' sla-selected' : '') + '" data-index="' + i + '"' + (s.custom ? ' data-custom="1"' : '') + '>' +
                    '<div class="sla-sName">' + esc(s.Name) + (s.AlreadyAdded ? '<span class="sla-badge">Added</span>' : '') + '</div>' +
                    '<div class="sla-sDates">' + (s.Next ? esc(fmtPeriod(s.Next)) : '') + '</div>' +
                    '<div class="sla-sMeta">' + esc(meta) + '</div></button>';
            }).join('');
            editing.visibleSuggestions = visible;

            var more = !query && !editing.showAll && list.length > SUGGESTIONS_VISIBLE;
            $('slaShowAllSuggestions').classList.toggle('sla-hidden', !more);
            $('slaShowAllSuggestions').textContent = 'Show all ' + list.length + ' suggestions';
        }

        function useSuggestion(s) {
            var name = $('slaName').value.trim();
            if (!name || name === editing.lastSuggestionName || s.custom) {
                $('slaName').value = s.custom ? (name || '') : s.Name;
                editing.lastSuggestionName = s.custom ? null : s.Name;
            }
            editing.theme.Name = $('slaName').value.trim();
            editing.theme.Start = clone(s.Start);
            editing.theme.End = clone(s.End);
            editing.theme.PresetId = s.PresetId || null;
            renderRuleEditors();
            renderSuggestions();
            refresh();
        }

        function renderRuleEditors() {
            renderRuleEditor($('slaStartRule'), editing.theme.Start);
            renderRuleEditor($('slaEndRule'), editing.theme.End);
        }

        function renderRuleEditor(container, rule) {
            var type = rule.Type || 'Fixed';
            var monthOptions = MONTHS.map(function (m, i) {
                return [i + 1, m];
            });
            var dayInput = function (max) {
                return '<input type="number" class="sla-input" data-field="Day" min="1" max="' + max + '" value="' + esc(rule.Day) + '" title="Day" />';
            };
            var weekdaySelect = '<select class="sla-input" data-field="Weekday">' + options(WEEKDAYS.map(function (w, i) {
                return [i, w];
            }), rule.Weekday) + '</select>';
            var monthSelect = '<select class="sla-input" data-field="Month">' + options(monthOptions, rule.Month) + '</select>';

            var fields;
            switch (type) {
                case 'Easter':
                case 'OrthodoxEaster':
                    fields = '<span class="sla-help" style="margin:0">' + (type === 'Easter' ? 'Easter Sunday' : 'Orthodox Easter Sunday') + ', moves every year</span>';
                    break;
                case 'NthWeekday':
                    fields = '<select class="sla-input" data-field="Nth">' + options([[1, '1st'], [2, '2nd'], [3, '3rd'], [4, '4th'], [5, '5th'], [-1, 'Last']], rule.Nth) + '</select>' +
                        weekdaySelect + '<span>of</span>' + monthSelect;
                    break;
                case 'WeekdayOnOrAfter':
                    fields = weekdaySelect + '<span>on or after</span>' + dayInput(31) + monthSelect;
                    break;
                case 'Lunar':
                    var calendar = rule.Calendar || 'Chinese';
                    fields = '<select class="sla-input" data-field="Calendar">' + options(CALENDARS, calendar) + '</select>' + dayInput(30) +
                        '<select class="sla-input" data-field="Month">' + options(LUNAR_MONTHS[calendar].map(function (m, i) {
                            return [i + 1, m];
                        }), rule.Month) + '</select>';
                    break;
                default:
                    fields = dayInput(31) + monthSelect;
            }

            container.innerHTML =
                '<div class="sla-row"><select class="sla-input" data-field="Type">' + options(RULE_TYPES, type) + '</select></div>' +
                '<div class="sla-row">' + fields + '</div>' +
                '<div class="sla-row"><input type="number" class="sla-input" data-field="OffsetDays" value="' + esc(rule.OffsetDays || 0) + '" />' +
                '<span>days offset (−7 = a week before, 3 = three days after)</span></div>';

            container.onchange = function (e) {
                var field = e.target.getAttribute('data-field');
                if (!field) {
                    return;
                }
                var value = e.target.value;
                if (field === 'Type' || field === 'Calendar') {
                    rule[field] = value;
                    if (value === 'Lunar' && !rule.Calendar) {
                        rule.Calendar = 'Chinese';
                    }
                    if (field === 'Calendar' || value === 'Lunar') {
                        rule.Month = Math.min(rule.Month || 1, 12);
                    }
                    renderRuleEditor(container, rule);
                } else {
                    var n = parseInt(value, 10);
                    rule[field] = isNaN(n) ? 0 : n;
                }
                // Hand-edited dates no longer match the suggestion they came from.
                editing.theme.PresetId = null;
                renderSuggestions();
                refreshSoon();
            };
        }

        function renderEditorDynamic() {
            var theme = editing.theme;
            var info = themeInfo(theme.Id);
            var html = '';
            if (!info || info.Problem) {
                html = '<span class="sla-problem">' + esc(info ? info.Problem : 'Checking the dates…') + '</span>';
            } else {
                var p = info.Periods;
                html = (info.ActiveOnDate ? 'Now: ' : 'Next: ') + '<b>' + esc(fmtPeriod(p[0])) + '</b> (' + periodDays(p[0]) + (periodDays(p[0]) === 1 ? ' day' : ' days') + ')';
                if (p[1]) {
                    html += ' · then ' + esc(fmtPeriod(p[1]));
                }
                html += (info.Overlaps || []).map(function (o) {
                    return '<div class="sla-overlap">Overlaps <b>' + esc(o.ThemeName) + '</b> ' + esc(fmtPeriod(o.Days)) + ': ' +
                        (o.Wins ? 'this theme wins (it is higher in the list).' : esc(o.ThemeName) + ' wins for libraries it has images for. Move this theme up to win.') +
                        '</div>';
                }).join('');
            }
            $('slaPeriodInfo').innerHTML = html;

            $('slaEditorImages').innerHTML = overview.Libraries.map(function (lib) {
                var version = lib.Images && lib.Images[theme.Id];
                var thumb = version
                    ? thumbHtml(pluginImageUrl(theme.Id, lib.Id, version), null, false)
                    : thumbHtml(null, null, false, 'No image – keeps its usual image');
                return '<div class="sla-card" data-library="' + esc(lib.Id) + '">' + thumb +
                    '<div class="sla-cardBody"><div class="sla-cardTitle">' + esc(lib.Name) + '</div>' +
                    '<div class="sla-cardActions"><button type="button" class="sla-btn sla-small" data-action="upload">' + (version ? 'Replace' : 'Upload') + '</button>' +
                    (version ? '<button type="button" class="sla-btn sla-small sla-danger" data-action="remove">Remove</button>' : '') +
                    '</div></div></div>';
            }).join('');
        }

        function saveEditor() {
            var theme = editing.theme;
            theme.Name = $('slaName').value.trim();
            theme.Enabled = $('slaEnabled').checked;
            if (!theme.Name) {
                setStatus('Give the theme season a name.', true);
                $('slaName').focus();
                return;
            }
            var info = themeInfo(theme.Id);
            if (info && info.Problem) {
                setStatus(info.Problem, true);
                return;
            }

            var list = themes();
            var existing = -1;
            for (var i = 0; i < list.length; i++) {
                if (list[i].Id === theme.Id) {
                    existing = i;
                }
            }
            if (existing >= 0) {
                list[existing] = theme;
            } else {
                list.splice(insertIndex(theme), 0, theme);
            }
            closeEditor();
            save();
        }

        function cancelEditor() {
            var theme = editing.theme;
            var wasNew = editing.isNew;
            closeEditor();
            if (wasNew) {
                // Throw away images uploaded for a theme that was never saved.
                Promise.all(librariesWithImage(theme.Id).map(function (lib) {
                    return ApiClient.ajax({ type: 'DELETE', url: apiUrl('Images/' + theme.Id + '/' + encodeURIComponent(lib.Id)) });
                })).catch(function () { }).then(refresh);
            } else {
                refresh();
            }
        }

        function deleteTheme() {
            var theme = editing.theme;
            if (!window.confirm('Delete the theme season “' + (theme.Name || 'unnamed') + '” and its images?')) {
                return;
            }
            var libs = librariesWithImage(theme.Id);
            config.Themes = themes().filter(function (t) {
                return t.Id !== theme.Id;
            });
            closeEditor();
            Promise.all(libs.map(function (lib) {
                return ApiClient.ajax({ type: 'DELETE', url: apiUrl('Images/' + theme.Id + '/' + encodeURIComponent(lib.Id)) });
            })).catch(function () { }).then(function () {
                return save();
            });
        }

        // ---------- Events ----------

        $('slaApplyNow').addEventListener('click', function () {
            applyNow(true, false);
        });

        $('slaPreviewDate').addEventListener('change', function (e) {
            previewDate = e.target.value || '';
            refresh();
            if (editing) {
                loadSuggestions();
            }
        });

        $('slaPreviewReset').addEventListener('click', function () {
            previewDate = '';
            $('slaPreviewDate').value = '';
            refresh();
        });

        $('slaAddTheme').addEventListener('click', function () {
            openEditor(null);
        });

        $('slaThemeList').addEventListener('click', function (e) {
            var button = e.target.closest('[data-action]');
            var row = e.target.closest('[data-id]');
            if (!button || !row) {
                return;
            }
            var list = themes();
            var id = row.getAttribute('data-id');
            var index = -1;
            for (var i = 0; i < list.length; i++) {
                if (list[i].Id === id) {
                    index = i;
                }
            }
            if (index < 0) {
                return;
            }
            var action = button.getAttribute('data-action');
            if (action === 'edit') {
                openEditor(list[index]);
            } else if (action === 'toggle') {
                list[index].Enabled = button.checked;
                save();
            }
        });

        // Drag and drop to change priority. Pointer events cover mouse, touch and pen. The handle starts a drag for
        // every pointer; with a mouse the rest of the row works too (touch needs the row free for scrolling).
        var themeList = $('slaThemeList');
        var drag = null;

        function themeRows() {
            return Array.prototype.slice.call(themeList.querySelectorAll('.sla-theme'));
        }

        function rowOrder() {
            return themeRows().map(function (row) {
                return row.getAttribute('data-id');
            });
        }

        function renumberRows() {
            themeRows().forEach(function (row, i) {
                var prio = row.querySelector('.sla-prio');
                if (prio) {
                    prio.textContent = i + 1;
                }
            });
        }

        // The first solid background colour behind the list (Emby's themes differ, light or dark).
        function pageBackground() {
            for (var el = themeList.parentNode; el && el.nodeType === 1; el = el.parentNode) {
                var color = window.getComputedStyle(el).backgroundColor;
                var alpha = /rgba\([^)]*,\s*([\d.]+)\)/.exec(color);
                if (color && color !== 'transparent' && (!alpha || parseFloat(alpha[1]) >= 0.95)) {
                    return color;
                }
            }
            return window.matchMedia && window.matchMedia('(prefers-color-scheme: light)').matches ? '#fff' : '#1c1c1c';
        }

        // Puts config.Themes in the given order of ids and saves when it changed.
        function saveOrder(ids) {
            var list = themes();
            var before = list.map(function (t) {
                return t.Id;
            }).join('|');
            if (ids.join('|') === before) {
                return null;
            }
            config.Themes = ids.map(themeById).filter(function (t) {
                return !!t;
            });
            return save();
        }

        themeList.addEventListener('pointerdown', function (e) {
            if (drag || e.button !== 0) {
                return;
            }
            var row = e.target.closest('.sla-sortable');
            if (!row) {
                return;
            }
            var onHandle = !!e.target.closest('.sla-handle');
            if (!onHandle && (e.pointerType !== 'mouse' || e.target.closest('button, input, label, a, select'))) {
                return;
            }
            e.preventDefault();
            drag = { row: row, pointerId: e.pointerId, startY: e.clientY, grabY: e.clientY - row.getBoundingClientRect().top, started: false };
            try {
                themeList.setPointerCapture(e.pointerId);
            } catch (ignore) {
                // Older browsers: the drag still works while the pointer stays over the list.
            }
        });

        themeList.addEventListener('pointermove', function (e) {
            if (!drag || e.pointerId !== drag.pointerId) {
                return;
            }
            var row = drag.row;
            if (!drag.started) {
                if (Math.abs(e.clientY - drag.startY) < 4) {
                    return;
                }
                drag.started = true;
                // The panel colour is see-through; lay it over the page's own background so rows under it don't show.
                row.style.background = 'linear-gradient(var(--sla-panel), var(--sla-panel)), ' + pageBackground();
                row.classList.add('sla-dragging');
                themeList.classList.add('sla-sorting');
            }
            e.preventDefault();

            // Move the row in the list once the pointer passes the middle of a neighbour.
            row.style.transform = '';
            var others = themeRows().filter(function (r) {
                return r !== row;
            });
            var before = null;
            for (var i = 0; i < others.length; i++) {
                var rect = others[i].getBoundingClientRect();
                if (e.clientY < rect.top + rect.height / 2) {
                    before = others[i];
                    break;
                }
            }
            if (before !== row.nextElementSibling || (!before && row !== themeList.lastElementChild)) {
                themeList.insertBefore(row, before);
                renumberRows();
            }

            // Let the row follow the pointer from where it sits in the list now.
            var top = row.getBoundingClientRect().top;
            row.style.transform = 'translateY(' + (e.clientY - drag.grabY - top) + 'px)';
        });

        function endDrag(e) {
            if (!drag || e.pointerId !== drag.pointerId) {
                return;
            }
            var current = drag;
            drag = null;
            current.row.style.transform = '';
            current.row.style.background = '';
            current.row.classList.remove('sla-dragging');
            themeList.classList.remove('sla-sorting');
            if (current.started && e.type === 'pointerup') {
                saveOrder(rowOrder());
            } else if (current.started) {
                renderThemeList();
            }
        }

        themeList.addEventListener('pointerup', endDrag);
        themeList.addEventListener('pointercancel', endDrag);

        // Keyboard: arrow up/down on the handle moves the theme one step.
        themeList.addEventListener('keydown', function (e) {
            var handle = e.target.closest('.sla-handle');
            var key = e.key || '';
            if (!handle || (key !== 'ArrowUp' && key !== 'ArrowDown' && key !== 'Up' && key !== 'Down')) {
                return;
            }
            e.preventDefault();
            var row = handle.closest('.sla-theme');
            var id = row.getAttribute('data-id');
            var ids = rowOrder();
            var index = ids.indexOf(id);
            var target = key.indexOf('Up') >= 0 ? index - 1 : index + 1;
            if (target < 0 || target >= ids.length) {
                return;
            }
            ids.splice(target, 0, ids.splice(index, 1)[0]);
            themeList.insertBefore(row, target < index ? themeRows()[target] : themeRows()[target].nextElementSibling);
            renumberRows();
            handle.focus();
            var saving = saveOrder(ids);
            if (saving) {
                saving.then(function () {
                    var moved = themeList.querySelector('.sla-theme[data-id="' + id + '"] .sla-handle');
                    if (moved) {
                        moved.focus();
                    }
                });
            }
        });

        $('slaDefaultsGrid').addEventListener('click', function (e) {
            var button = e.target.closest('[data-action]');
            var card = e.target.closest('[data-library]');
            if (!button || !card) {
                return;
            }
            var libraryId = card.getAttribute('data-library');
            var action = button.getAttribute('data-action');
            if (action === 'upload') {
                pickAndUpload('default', libraryId);
            } else if (action === 'remove') {
                removeImage('default', libraryId);
            } else if (action === 'copy') {
                copyCurrent('default', libraryId);
            }
        });

        $('slaEditorImages').addEventListener('click', function (e) {
            var button = e.target.closest('[data-action]');
            var card = e.target.closest('[data-library]');
            if (!button || !card || !editing) {
                return;
            }
            var libraryId = card.getAttribute('data-library');
            if (button.getAttribute('data-action') === 'upload') {
                pickAndUpload(editing.theme.Id, libraryId);
            } else {
                removeImage(editing.theme.Id, libraryId);
            }
        });

        $('slaSuggestions').addEventListener('click', function (e) {
            var button = e.target.closest('.sla-suggestion');
            if (!button || !editing) {
                return;
            }
            var s = editing.visibleSuggestions[parseInt(button.getAttribute('data-index'), 10)];
            if (s) {
                useSuggestion(s);
            }
        });

        $('slaShowAllSuggestions').addEventListener('click', function () {
            if (editing) {
                editing.showAll = true;
                renderSuggestions();
            }
        });

        $('slaName').addEventListener('input', function () {
            if (editing) {
                editing.theme.Name = $('slaName').value.trim();
                loadSuggestionsSoon();
            }
        });

        $('slaEnabled').addEventListener('change', function () {
            if (editing) {
                editing.theme.Enabled = $('slaEnabled').checked;
                refreshSoon();
            }
        });

        $('slaEditorSave').addEventListener('click', saveEditor);
        $('slaEditorCancel').addEventListener('click', cancelEditor);
        $('slaEditorDelete').addEventListener('click', deleteTheme);

        $('slaHemisphere').addEventListener('change', function (e) {
            config.Hemisphere = e.target.value;
            save(false);
            if (editing) {
                loadSuggestions();
            }
        });

        view.addEventListener('viewshow', function () {
            if (editing) {
                closeEditor();
            }
            load();
        });
    };
});
