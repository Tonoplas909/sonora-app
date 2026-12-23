# Patch notes

What changed in each version of Sonora, newest first. A stable version includes everything its betas brought, so the betas are not listed apart. Every version can be downloaded from the [releases page](https://github.com/Tonoplas909/sonora-app/releases).

## [1.4.3] - 2026-12-23

**Added**
- These patch notes, in the app: *What's new* in *Settings › Updates*, and in the card that offers an update.
- Middle-click a page or a list, then move the pointer to scroll it, as in a browser.

**Changed**
- A file that cannot be played says so, and Sonora moves on to the next one ([#66](https://github.com/Tonoplas909/sonora-app/issues/66)).
- Clearing the listening history asks first ([#58](https://github.com/Tonoplas909/sonora-app/issues/58)).
- Turning lyrics off puts away the button, the panel and the shortcut, and nothing is looked up any more ([#73](https://github.com/Tonoplas909/sonora-app/issues/73)).
- The keyboard shortcuts you chose also work in the mini player and in full screen, so `Ctrl+M` closes the mini player and `F11` goes from it to full screen ([#71](https://github.com/Tonoplas909/sonora-app/issues/71)).
- The pink and orange palette of Standard is now called *Miami*. If it was your theme, choose it again in *Appearance*.
- Drop-down lists follow the theme ([#61](https://github.com/Tonoplas909/sonora-app/issues/61)).

**Fixed: playback**
- Sonora no longer skips several songs in a row ([#54](https://github.com/Tonoplas909/sonora-app/issues/54)).
- "Previous" after a "Play next" track goes back to the right song ([#63](https://github.com/Tonoplas909/sonora-app/issues/63)).
- Sonora stays paused at launch when the last track's file is gone ([#60](https://github.com/Tonoplas909/sonora-app/issues/60)).
- Liked Songs resumes with the liked songs after a restart ([#64](https://github.com/Tonoplas909/sonora-app/issues/64)).
- Two playlists of the same name no longer both show as playing ([#67](https://github.com/Tonoplas909/sonora-app/issues/67)).
- Turning the volume up at 100% unmutes ([#65](https://github.com/Tonoplas909/sonora-app/issues/65)).

**Fixed: library and playlists**
- Removing or moving a track in a playlist with a missing file acts on the right track ([#56](https://github.com/Tonoplas909/sonora-app/issues/56)).
- Local files you like are placed by the date you liked them ([#53](https://github.com/Tonoplas909/sonora-app/issues/53)).
- "Show all" on local playlists lists them ([#72](https://github.com/Tonoplas909/sonora-app/issues/72)).
- A cover added to an album folder later appears after a rescan ([#74](https://github.com/Tonoplas909/sonora-app/issues/74)).
- Your settings survive a damaged settings file: a backup copy takes over ([#57](https://github.com/Tonoplas909/sonora-app/issues/57)).

**Fixed: keyboard**
- Shortcuts keep working after `Esc` in a text box ([#59](https://github.com/Tonoplas909/sonora-app/issues/59)).
- `Ctrl+Left` and the other editing keys stay in the text box instead of skipping tracks ([#68](https://github.com/Tonoplas909/sonora-app/issues/68)).
- `Space` presses the button or switch reached with `Tab` ([#69](https://github.com/Tonoplas909/sonora-app/issues/69)).
- Choosing a new shortcut is cancelled when you click elsewhere or leave the page ([#70](https://github.com/Tonoplas909/sonora-app/issues/70)).

**Fixed: display**
- The cover shows in a narrow side player ([#28](https://github.com/Tonoplas909/sonora-app/issues/28)).
- The window can no longer be made smaller than its content ([#62](https://github.com/Tonoplas909/sonora-app/issues/62)).
- The track title stays next to its cover in a wide window ([#76](https://github.com/Tonoplas909/sonora-app/issues/76)).
- With Verre liquide, the colour taken from the cover stays readable on the glass panels ([#77](https://github.com/Tonoplas909/sonora-app/issues/77)).
- The track notification no longer covers the mini player ([#78](https://github.com/Tonoplas909/sonora-app/issues/78)).
- "Artist" is translated on artist cards ([#75](https://github.com/Tonoplas909/sonora-app/issues/75)).

## [1.4.1] - 2026-12-09

**Added**
- **Discovery mix:** endless recommendations from ListenBrainz, played on Spotify.
- **Play here:** bring the music playing on another Spotify device to this PC.
- A History tab in the queue panel, with what was played before and a way back to it.
- ListenBrainz statistics for albums, genres and release years, as a list, bars, columns or a pie.
- A searchable list to choose the playlist a track is added to.
- The playing track can be dragged from the player onto a playlist.
- Volume control in full screen.

**Changed**
- The volume slider follows how loud the music sounds.
- Playing a row of the queue keeps the original playlist as the one being played.
- Sonora says so when ListenBrainz or MusicBrainz cannot be reached.

**Fixed**
- Removing or moving a track in a sorted or filtered playlist acts on the right track ([#39](https://github.com/Tonoplas909/sonora-app/issues/39)).
- The discovery mix keeps refilling ([#40](https://github.com/Tonoplas909/sonora-app/issues/40)).
- A failed lyrics search is tried again instead of being remembered as "no lyrics" ([#41](https://github.com/Tonoplas909/sonora-app/issues/41)).
- The listening history and scrobbles record the track's artist, not the album's ([#42](https://github.com/Tonoplas909/sonora-app/issues/42)).
- A hand-made theme is no longer duplicated when edited, and stays deleted ([#43](https://github.com/Tonoplas909/sonora-app/issues/43)).
- Artists are matched by their whole name ([#44](https://github.com/Tonoplas909/sonora-app/issues/44)).
- Theme colours written with stray spaces are refused instead of misread ([#45](https://github.com/Tonoplas909/sonora-app/issues/45)).
- Searching no longer fails on a file with a broken tag ([#46](https://github.com/Tonoplas909/sonora-app/issues/46)).
- Signing out of Spotify empties the player ([#47](https://github.com/Tonoplas909/sonora-app/issues/47)).
- "Stop after this track" stops a queue of local files ([#48](https://github.com/Tonoplas909/sonora-app/issues/48)).

## [1.4.0] - 2026-12-07

**Added**
- A choice between stable and beta updates in *Settings › Updates*.

**Fixed**
- Notifications sit in the corner on screens scaled above 100% ([#25](https://github.com/Tonoplas909/sonora-app/issues/25)).
- Playing a row of the queue keeps the tracks that follow it ([#23](https://github.com/Tonoplas909/sonora-app/issues/23)).
- A local file played from Spotify on another device shows as playing ([#22](https://github.com/Tonoplas909/sonora-app/issues/22)).

## [1.3.2] - 2026-11-25

**Added**
- The home page can be arranged from the home page itself: add, rename, resize and fill shelves by hand.
- A crash log, to help find problems.

**Fixed**
- Two crashes at launch.

## [1.3.1] - 2026-11-25

**Added**
- A ListenBrainz statistics page, once your token is confirmed.

## [1.3.0] - 2026-11-24

**Added**
- A local file can have its own cover, and lyrics picked by hand.
- Buttons, cards, panels, pages and the window are animated.

**Fixed**
- The player names the playlist Spotify plays from when it was started on another device ([#14](https://github.com/Tonoplas909/sonora-app/issues/14)).
- Lyrics are only used when they belong to the same recording ([#11](https://github.com/Tonoplas909/sonora-app/issues/11)).

## [1.2.0] - 2026-11-19

**Added**
- Sonora can be used with local files only, without connecting to Spotify.
- The Spotify button of the welcome screen is translated.

**Changed**
- Features that need a connection are greyed out while there is none.

## [1.1.2] - 2026-11-19

**Fixed**
- When Spotify asks Sonora to wait, the wait is remembered after a restart.
- The playlist header no longer flickers on lists that barely overflow.

## [1.1.1] - 2026-11-17

**Changed**
- An update is offered in a card over the window, not only in the settings.

## [1.1.0] - 2026-11-17

**Added**
- Library tabs by source: All, Local and Spotify.
- Local files in Spotify playlists are listed, found in your library and played in turn with the Spotify tracks.
- Local files you like appear in Liked Songs.
- Playlists can be exported and imported as a Sonora playlist file, Spotify tracks included.
- Dragged tracks show where they will land, and why a drop is refused.

## [1.0.1] - 2026-11-17

**Fixed**
- The app no longer freezes with a long track title in the player bar.

## [1.0.0] - 2026-11-17

The first version of Sonora.

- **Local files and Spotify together:** your music folders next to your Spotify playlists, albums, artists, podcasts and liked songs. Sonora also appears as a Spotify Connect device.
- **Seven themes** with colour variants, a theme editor, and an app icon that follows the theme.
- **Dockable panels** for navigation, library, queue, lyrics and player.
- **Synchronized lyrics**, a full-screen view, a mini player, a sleep timer and a notification when the track changes.
- Media keys, shortcuts you can change, M3U playlists, sorting and filtering, and search.
- Top tracks and artists, history, new releases and listening statistics, with optional similar artists and ListenBrainz scrobbling.
- Twelve languages.

[1.4.3]: https://github.com/Tonoplas909/sonora-app/releases/tag/v1.4.3
[1.4.1]: https://github.com/Tonoplas909/sonora-app/releases/tag/v1.4.1
[1.4.0]: https://github.com/Tonoplas909/sonora-app/releases/tag/v1.4.0
[1.3.2]: https://github.com/Tonoplas909/sonora-app/releases/tag/v1.3.2
[1.3.1]: https://github.com/Tonoplas909/sonora-app/releases/tag/v1.3.1
[1.3.0]: https://github.com/Tonoplas909/sonora-app/releases/tag/v1.3.0
[1.2.0]: https://github.com/Tonoplas909/sonora-app/releases/tag/v1.2.0
[1.1.2]: https://github.com/Tonoplas909/sonora-app/releases/tag/v1.1.2
[1.1.1]: https://github.com/Tonoplas909/sonora-app/releases/tag/v1.1.1
[1.1.0]: https://github.com/Tonoplas909/sonora-app/releases/tag/v1.1.0
[1.0.1]: https://github.com/Tonoplas909/sonora-app/releases/tag/v1.0.1
[1.0.0]: https://github.com/Tonoplas909/sonora-app/releases/tag/v1.0.0
