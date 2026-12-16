# Contacts and chat

A contact request and a conversation have separate state. If someone appears in the chat list but a contact request stays open, check the pairing first.

## Pairing a contact

[ContactRequests](../../NeuroAccessMaui/Services/Contacts/ContactRequests.cs) handles incoming requests and connects them with pending pairings. [ContactPairingRules](../../NeuroAccessMaui/Services/Contacts/ContactPairingRules.cs) checks the chat address and current legal identity. A pairing lasts 24 hours.

When reproducing a timing issue, try both orders. Have a request waiting when the pairing is recorded, then try sending the request after pairing. Check the [pairing tests](../../tests/NeuroAccessMaui.UnitTests/Contacts/ContactPairingRulesTests.cs) for stale and mismatched identities.

## Follow a message

- [ChatSender](../../NeuroAccessMaui/Services/Chat/ChatSender.cs) sends Markdown to the contact's bare JID, the account address without a device suffix. It also sends typing state.
- [ChatEvents](../../NeuroAccessMaui/Services/Chat/ChatEvents.cs) handles incoming events. [ChatAttachments](../../NeuroAccessMaui/Services/Chat/ChatAttachments.cs) handles attached files.
- [ConversationStore](../../NeuroAccessMaui/Services/Chat/ConversationStore.cs) tracks unread, pinned and muted conversations for the [chat views](../../NeuroAccessMaui/UI/Pages/Chats).

If messages appear twice or disappear when scrolling back, try a conversation where several messages share a timestamp across a page boundary. [ChatPageCursorTests](../../tests/NeuroAccessMaui.UnitTests/Contacts/ChatPageCursorTests.cs) shows how the next page handles that case.

---

[All documentation](../README.md)
