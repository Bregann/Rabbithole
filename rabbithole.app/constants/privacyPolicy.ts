import { PolicySection } from '@/interfaces/privacy/PolicySection'

// Google Play links to this page (rabbithole.bregan.me/privacy). Change the date when the wording changes.
export const privacyPolicyUpdated = '8 December 2026'

export const privacyPolicySections: PolicySection[] = [
  {
    title: 'Who runs Rabbithole',
    paragraphs: [
      'Rabbithole is a music player for one household, made and run by Benjamin Regan. It plays music from the household\'s own Navidrome music server. There are no adverts, no analytics and no tracking, and nothing is sold or shared for marketing.',
    ],
  },
  {
    title: 'What Rabbithole stores',
    paragraphs: [
      'Your Navidrome username and password. You sign in with your Navidrome account, and the Rabbithole server keeps your password encrypted so it can talk to Navidrome for you. It is never stored in plain text.',
      'Sign-in tokens, so you stay signed in. On Android they are kept in the device\'s secure storage; on the web they are cookies the page itself can\'t read.',
      'When you signed up and last signed in, whether you are a Navidrome admin, and the albums, playlists, artists, radios and songs you started playing and when (for "recently played" on the home page; the last 50 are kept), and whether radio leaves out live songs.',
      'The songs and artists you mark "Not for me", so radio and shuffle can leave them out. Take them off the list in Settings.',
      'Audiobooks you upload: the files you choose, with the title and author you give them, are saved in the household\'s audiobooks folder for everyone in the household to listen to, along with who uploaded them. Rabbithole only reads the files you pick, nothing else on your device.',
      'Your library, playlists, favourites, play counts and play queue stay in Navidrome, not in Rabbithole.',
    ],
  },
  {
    title: 'What stays on your device',
    paragraphs: [
      'Your theme, accent, streaming quality and similar choices are saved on the device you picked them on.',
      'Your queue and where you are in it are kept on the device, so it\'s there when you open the app again. Signing out removes them.',
      'Songs coming up in your queue are downloaded to the app\'s cache so playback carries on through a bad connection. Clear them any time in Settings.',
    ],
  },
  {
    title: 'Listening history',
    paragraphs: [
      'When you play a song, Rabbithole tells Navidrome ("scrobbling"), so your play counts and recently played stay up to date. If the household\'s Navidrome is set up to pass plays on to a service such as Last.fm or ListenBrainz, Navidrome does that, under that service\'s own privacy policy.',
      'Rabbithole also keeps its own list of the songs you\'ve listened to and when, for your yearly wrap-up. Only you see your wrap-up.',
      'If you link a ListenBrainz account in Settings, Rabbithole copies your public ListenBrainz listens from this year and last into that list, so your wrap-up covers the time before you used Rabbithole. Unlinking stops new copies; ask to have the list deleted as below.',
    ],
  },
  {
    title: 'Lyrics',
    paragraphs: [
      'When Navidrome has no lyrics for a song, the Rabbithole server can look them up on LRCLIB, a free public lyrics database, if the household\'s server is set up to. It sends LRCLIB the song\'s title, artist, album and length, never anything about you.',
    ],
  },
  {
    title: 'Radio stations',
    paragraphs: [
      'When you tune in to a station, the Rabbithole server can have its radio host\'s lines written by an AI service (Anthropic\'s Claude or Google\'s Gemini, whichever the household\'s server is set up with) and read aloud by ElevenLabs. The writer is sent the station\'s name (for a playlist station, the playlist\'s name), the names of artists coming up or just played and the time of day; ElevenLabs is sent only the line to read. Neither is sent your username or anything else about you. The recordings are kept on the server and reused for everyone in the household.',
    ],
  },
  {
    title: 'Casting to speakers',
    paragraphs: [
      'To find speakers and TVs to cast to, the app looks for them on your home network. When you cast, the speaker is given a link to the song and its cover that stops working after a day, never your password or sign-in tokens.',
      'On Android, casting to Chromecast and Google Cast devices uses Google Play services, which handles that connection under Google\'s privacy policy.',
    ],
  },
  {
    title: 'Discord',
    paragraphs: [
      'In the Windows app you can choose to show the song you\'re playing on your Discord profile. It is off until you turn it on in Settings. When it\'s on, the Discord app on your computer is given the song\'s title, artist and album and a link to its cover that stops working after a day, and Discord shows them to people who can see your profile, under Discord\'s privacy policy.',
    ],
  },
  {
    title: 'Server logs',
    paragraphs: [
      'The Rabbithole server keeps logs to fix problems. They can include your username, what you asked the server to do and your IP address, and are only kept for a limited time. Your IP address is also used to limit repeated sign-in attempts.',
    ],
  },
  {
    title: 'Where it lives and who sees it',
    paragraphs: [
      'Everything Rabbithole stores is on the household\'s own server, not a cloud service. Connections to it are encrypted (HTTPS). Only the person who runs the server can see what it stores. Nothing is passed to anyone else.',
    ],
  },
  {
    title: 'Deleting your data',
    paragraphs: [
      'Sign out on a device to remove its sign-in tokens, and uninstall the app to remove everything it saved on the phone. To have your account and everything stored about you deleted from the Rabbithole server, ask Benjamin Regan, using the contact details on the Rabbithole Google Play listing, and it will be done.',
    ],
  },
  {
    title: 'Children',
    paragraphs: [
      'Rabbithole is not aimed at children, and accounts are only created by the household\'s Navidrome admin.',
    ],
  },
]
