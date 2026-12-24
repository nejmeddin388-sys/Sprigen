# Sprigen multiplayer setup (early test)

The Android app's first multiplayer milestone uses Firebase Realtime Database REST to share a room's live player list and scores. It currently synchronizes the room scoreboard; players still aim at locally placed AR targets. Shared target spawning, remote avatars, and synchronized hit events are not implemented yet.

## Create a test database

1. Open the Firebase Console and create a Firebase project.
2. Add a Realtime Database in test mode.
3. Copy the database URL, for example `https://YOUR-PROJECT-default-rtdb.REGION.firebasedatabase.app`.
4. In Sprigen, tap **MULTIPLAYER ROOM** on both phones.
5. Enter the same database URL and room code on both phones. Use a different player name on each phone.

## Important security warning

The current prototype does not implement Firebase Authentication. For a quick private test only, the database rules must allow unauthenticated reads and writes under `/rooms`. This is insecure: anyone who discovers the URL can read or alter test room data. Do not use this configuration for a public release or store real personal data in it. Before public testing, add Firebase Authentication and rules that restrict each player to their own record and validate room data.

## Current scope

- Room code and player name entry
- Live player presence and score refresh (about every 2 seconds)
- Inactive players disappear from the count after 15 seconds
- Each phone still has its own local AR target layout
