# Google Play listing

Everything to fill in on Play Console for `com.bregan.rabbithole.app`. Graphics are in `docs/play/`.

## First release, in order

1. Create the app in Play Console: name **Rabbithole**, app (not game), free.
2. Make a new upload keystore and add the repo secrets: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`,
   `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`, plus `PLAY_SERVICE_ACCOUNT_JSON` (the RetroTrack service account works once it's
   given access to Rabbithole under Users and permissions).
3. Run **Release Android (Rabbithole)** with **First upload** ticked. Play's API can't take an app's first bundle, so this run
   builds versionCode 1 and keeps the `.aab` as a build artifact. Download it and upload it to the internal testing track by hand.
4. After that, run the workflow normally. It finds the next versionCode from Play and uploads to the track you pick.
5. Fill in everything below (App content and Store listing), then send the release for review.
6. A personal developer account made after November 2023 needs a closed test (alpha) with at least 12 testers opted in for
   14 days before it can apply for production.

## Store listing

**App name:** Rabbithole

**Short description** (80 characters max):

> Your household's music, from your own Navidrome server.

**Full description:**

> Rabbithole is a music player for your own Navidrome server. Sign in with your Navidrome username and password and your whole library is there: artists, albums, songs and playlists.
>
> • Play anything in your library, with a queue you can reorder, add to and clear
> • Search across artists, albums and songs
> • Make, rename and edit playlists, and favourite songs
> • Songs coming up are downloaded ahead, so playback carries on through a bad connection
> • Lock screen, notification and headphone controls, and playback with the screen off
> • Cast to Chromecast, Sonos and other speakers on your home network
> • Pick a streaming quality per device
> • Five themes (Dark, Light, Midnight, OLED, Slate) and six accent colours
>
> Rabbithole needs a Navidrome server to play from. It has no adverts, no analytics and no tracking.

**App icon:** `docs/play/icon-512.png` (512 × 512)

**Feature graphic:** `docs/play/feature-graphic.png` (1024 × 500)

**Phone screenshots:** `docs/play/screenshots/` (1080 × 2160, from the mock library): home, album, library, search,
now playing, settings.

**Category:** Music & Audio. **Tags:** Music player.

**Contact details:** an email address is required and is shown on the listing. The privacy policy points people here for
deletion requests, so use one you read.

**Privacy policy:** `https://rabbithole.bregan.me/privacy`

## App content

**Privacy policy:** `https://rabbithole.bregan.me/privacy`

**Ads:** No, the app doesn't contain ads.

**App access:** All or some functionality is restricted. Give reviewers a Navidrome account made for them:

> Sign in with username `<reviewer account>` and password `<password>`. These are an account on our Navidrome music server, which Rabbithole uses for sign-in. After signing in, tap an album on the home page and press Play.

Make a Navidrome user for Google with access to a small library, and keep it until review is done. The app always talks to
`rabbitholeapi.bregan.me`, so it must be reachable from the internet while the review runs.

**Content rating** (IARC questionnaire): category *All other app types*. No violence, sexual content, profanity, drugs,
gambling, or user-to-user chat or content sharing. Doesn't share location. The music itself comes from the household's own
library, which can include explicit lyrics; answer the music questions with that in mind.

**Target audience:** 18 and over (keeps the app out of the Families policy).

**News app:** No. **Government app:** No. **Financial features:** None. **Health:** None.

**Foreground service:** declare `FOREGROUND_SERVICE_MEDIA_PLAYBACK`, task type *Media playback*:

> Rabbithole plays music the user started. The media playback service keeps the music playing with the screen off or the app in the background, and shows the playback notification with play, pause, next and previous controls.

Attach a short video (a YouTube link): start a song, lock the phone, show it still playing, and use the notification controls.

**Account deletion:** if Play asks (signing in creates a Rabbithole account, even though accounts are made in Navidrome), give the privacy policy link (`https://rabbithole.bregan.me/privacy`, "Deleting your data" section), which says how to ask
for it.

**Android Auto:** the bundle declares `com.google.android.gms.car.application` (media), so Play reviews it for Android Auto.
Opt in under *Advanced settings → Form factors → Android Auto*, and check it against Google's car app quality guidelines with the
Desktop Head Unit first. Reviewers need a way in: give them the demo account (see *App access*) so the car's "sign in on your
phone" message can be cleared.

## Data safety

**Does the app collect or share any of the required user data types?** Yes.
**Is all of the user data collected by the app encrypted in transit?** Yes (HTTPS).
**Do you provide a way for users to request that their data is deleted?** Yes.

Nothing is **shared** (passed to a third party). The Rabbithole server and the household's Navidrome aren't third parties: they are
the app's own backend.

| Data type | Collected | Required or optional | Why |
|---|---|---|---|
| Personal info → **User IDs** (Navidrome username) | Yes | Required | App functionality, Account management |
| App activity → **App interactions** (songs played; albums, playlists, artists and radios started) | Yes | Required | App functionality |
| App info and performance → **Diagnostics** (server logs) | Yes | Required | App functionality |
| Files and docs → **Files and docs** (audiobooks the user uploads, with who uploaded them) | Yes | Optional | App functionality |

Not collected: location, name, email, contacts, photos, audio recordings (no microphone permission), health,
financial info, messages, calendar, web history, device IDs.

Notes for the form:
- The Navidrome password is sent to the server to sign in and kept encrypted there. Google has no "password" data type; it is
  part of account management under User IDs.
- Uploading an audiobook sends only the files the user picks in the system file picker (no storage permission). They're
  kept on the household's server as part of its audiobook library, so they count as collected; only uploading is optional.
- Searches go to the server and Navidrome to get results and aren't kept, apart from the server logs. Google treats data that is
  only processed in passing as not collected.
- Radio stations: the server sends the station's name, artist names and the time of day to the host's writer (Anthropic or
  Google, by the `StationHostWriter` setting) and the written line to ElevenLabs, with nothing that identifies the user. A
  playlist station's name is the playlist's name, which the user chose: if you count that as user content, declare
  *App activity → Other user-generated content* as shared, for App functionality.
- Casting to Chromecast on Android goes through Google Play services (the Cast SDK). Check Google's current data disclosure for
  the Cast SDK and add what it lists, if anything.

## Permissions the bundle asks for

Checked with `expo prebuild` after removing the ones Rabbithole doesn't use (`app.json` `blockedPermissions`, and the expo-audio
plugin with `recordAudioAndroid: false`):

- `INTERNET`, `ACCESS_NETWORK_STATE`: talk to the server.
- `FOREGROUND_SERVICE`, `FOREGROUND_SERVICE_MEDIA_PLAYBACK`: keep playing in the background (declared above).
- `MODIFY_AUDIO_SETTINGS`: expo-audio's audio focus and routing.
- `VIBRATE`: haptics.
- `CHANGE_WIFI_MULTICAST_STATE`: finding Sonos and DLNA speakers (SSDP) on phones that filter multicast on Wi-Fi.
- `WAKE_LOCK`: the car player keeps streaming with the screen off.

Removed: `RECORD_AUDIO` (expo-audio adds it for recording, which Rabbithole doesn't do; Play would otherwise ask about the
microphone), `SYSTEM_ALERT_WINDOW`, and `READ`/`WRITE_EXTERNAL_STORAGE` (downloaded songs go in the app's own cache).
Libraries such as the Cast SDK merge in a few more (Wi-Fi and network state) at build time; check the bundle's manifest in Play
Console after the first upload.
