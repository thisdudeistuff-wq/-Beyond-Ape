# The account server

You do not need this to play. Without it every account is kept on the player's own device, by the same rules, and everything except buying Coins with real
money works. With it, accounts are kept by Unity, players cannot edit them, and they follow the Player ID.

It is a Unity **Cloud Code** module. It keeps every account in Unity **Cloud Save**, in the part that a game can read but not write. The game sends requests
such as "buy this hat". `Accounts/Accounts.cs` checks them with `Wares.cs` and `Ledger.cs`, the very files the game itself uses, so prices are only written down once.

## Setting it up

Everything is in one window: **Beyond Ape > Real Money Shop**, step 3.

1. **Link This Project To Unity Cloud.** Sign in and pick or make a project. It is free to start with.
2. **Get .NET 8 SDK.** Install it, then close Unity and open it again. Unity needs it to put the server together.
3. **Get Unity's Upload Window.** When Unity is done, press the same button again. It now says **Open The Upload Window**.
4. In that window tick **Accounts** and press **Deploy Selection**. It takes a minute or two.
5. Back in the Real Money Shop window press **Test The Account Server**.

The **You** page of the wrist menu says "saved online" once it works, and "saved here" while the account is on the device. An account that was on the device so far moves to the server
the first time. What it brings along is limited (up to level 9 and 500 amber, and no Coins), because a file on a device can be edited.

If you change prices or limits in `Wares.cs` or `Ledger.cs`, deploy again, or the server goes on with the old ones.

<details><summary>Without the Unity Editor</summary>

Install the .NET 8 SDK and the [Unity Gaming Services CLI](https://services.docs.unity.com/guides/ugs-cli/latest/general/get-started/install-the-cli), make a service account that may edit Cloud Code, and in this folder run:

```
ugs login
ugs config set project-id YOUR_PROJECT_ID
ugs config set environment-name production
ugs deploy Accounts.sln
```

</details>

## Selling Coins in Meta's store

Steps for the shop are in the [main guide](../README.md#selling-coins-for-real-money). The server needs two secrets, in Unity Cloud's **Secret Manager**: `META_APP_ID` and `META_APP_SECRET`. They stay on the server. **Never put the App Secret into the game,
this repository or a chat.** Whoever has it can speak to Meta as if they were your game.

How one purchase goes:

1. Meta's own window takes the payment. The game never sees a card.
2. The game asks this server for the Coins. The server asks Meta who the player is and whether the pack was really paid for. What the game says about it does not count.
3. The server writes the bill into the account, tells Meta that the pack is used up, and hands out the Coins.

If anything stops halfway, the open bill is finished the next time, also after the game was deleted and installed again. No answer from Meta never counts as a no. The same bill never pays out twice, and a pack
with an open bill is not sold again. Meta gives the money back by itself when a pack is not used up within three days.
