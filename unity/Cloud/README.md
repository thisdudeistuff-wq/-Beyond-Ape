# The account server

You do not need this to play. Without it every account is kept on the player's own device, by the same rules, and everything except buying Coins with real
money works. With it, accounts are kept by Unity, players cannot edit them, and they follow the Player ID.

It is a Unity **Cloud Code** module. It keeps every account in Unity **Cloud Save**, in the part that a game can read but not write. The game sends requests
such as "buy this hat". `Accounts/Accounts.cs` checks them with `Wares.cs` and `Ledger.cs`, the very files the game itself uses, so prices are only written down once.

## Setting it up

1. In the Unity Editor open **Edit > Project Settings > Services** and link the project to a Unity Cloud project. Lobbies over the internet need this too.
2. On your computer install the [.NET SDK](https://dotnet.microsoft.com/download), version 8 or newer, and the [Unity Gaming Services CLI](https://services.docs.unity.com/guides/ugs-cli/latest/general/get-started/install-the-cli).
3. In the Unity Cloud dashboard make a **service account** (Administration > Service Accounts) that may edit Cloud Code. Then, in this folder:

   ```
   ugs login
   ugs config set project-id YOUR_PROJECT_ID
   ugs config set environment-name production
   ugs deploy Accounts.sln
   ```

4. Start the game. The **You** page of the wrist menu says "saved online" once it works, and "saved here" while the account is on the device. An account that was on the device so far moves to the server the first time. What
   it brings along is limited (up to level 9 and 500 amber), because a file on a device can be edited.

## Selling Coins in the Meta store

The server side of this is ready. The Coin shop inside the game is not part of version 2.4 yet, so there is no need to do this now.

1. In the Meta developer dashboard add four **consumable** add-ons with the SKUs `coins_250`, `coins_700`, `coins_1500` and `coins_4000`.
2. In the Unity Cloud dashboard open **Secret Manager** and add `META_APP_ID` and `META_APP_SECRET`. They stay on the server and must never be put into the game or this repository.

The server asks Meta who the player is and whether the pack was paid for, writes the bill down, uses the pack up, and only then hands out the Coins. If anything
stops halfway, the next try carries on from there, so a purchase is never lost and never counted twice.

Until this is set up the shop says that Coins cannot be bought yet.
