# C12 Dock status: `mfaAvailable` (additive)

An additive change to the status read of C12 (SHIP Dock surfaces and status, Dock §8.4): `GET /api/dock/v1/status`. It
tells a home portal whether SHIP offers a second factor at sign-in at all, so a portal doesn't warn "No MFA" about every
person when nobody can set one up. Test vectors: [dock-status-mfa-vectors.json](dock-status-mfa-vectors.json).

## 1. The field

The status answer gains an optional top-level boolean:

```json
{ "users": [ ... ], "mfaAvailable": false }
```

| Value | Means |
|---|---|
| `true` | SHIP offers at least one second factor at sign-in: authenticator apps, or passkeys as the second step. |
| `false` | SHIP offers no second factor at sign-in. |
| left out | Not known (an older SHIP, or SHIP couldn't tell). The consumer behaves exactly as it does today. |

- It's a display hint only. It never changes access, sign-in, what a person may do, or the per-person fields in `users`.
- It's not a claim: there is no `ship_mfa_available` claim in tokens, and none is planned.
- Consumers ignore fields they don't know, so older consumers keep working; producers that don't send it keep working too.

## 2. What a consumer MUST do

- With `true`, or with the field left out: per-person "No MFA" warnings stay as they are today.
- With `false`: the per-person "No MFA" warnings may go, but they're replaced by one clear warning that SHIP doesn't offer a
  second factor (for example "SHIP doesn't offer a second factor, so nobody can turn on MFA there"), never by silence.

## 3. Versions

C12 additive revision, Dock wire 1 unchanged. SHIP's side is built separately; consumers may adopt it before or after.
