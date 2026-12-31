# Install with Rigging: SHIP Directory (C28)

Version 1. Owner: Rigging (it receives the link). User: SHIP.

SHIP's setup can offer the built-in directory, [SHIP Directory](https://github.com/joshlove007/SHIP-Directory). When SHIP
knows there is a Rigging, it may link to Rigging's install page for it. This page is the whole contract: a link, three
values, and who does what. There is no API call, token or shared secret.

## The link

```text
https://<rigging>/library/install/ship-directory?realm=<name>&firstUser=<user>&returnUrl=<url>
```

`<rigging>` is Rigging's own address. Values are URL encoded. All three are optional to Rigging: a missing or unusable
one leaves its box empty, or offers no way back. Nothing in the link may be secret. Rigging may add query parameters of
its own to this page; SHIP sends only these three.

| Parameter | Becomes | Rule |
|---|---|---|
| `realm` | `SD_REALM`, the directory's DNS name. **It can never be changed after the first start**, and Rigging's page says so | Lowercase ASCII letters, digits and dashes, in two or more parts split by dots; no part starts or ends with a dash. At most 44 characters. The last part isn't all digits. The first part, without dashes and cut to 15 characters, isn't `dc1` or `builtin` |
| `firstUser` | `SD_FIRST_USER`, the first person, a SHIP admin | `^[a-z][a-z0-9._-]{0,19}$`, not ending in a dot, and not a name the domain already has (`administrator`, `administrators`, `guest`, `guests`, `users`, `krbtgt`, `replicator`, `dnsadmins`, `dnsupdateproxy`, `iis_iusrs`, `svc-ship`) |
| `returnUrl` | The **Back to SHIP** button | Absolute http or https, printable ASCII, no user name, no backslash, at most 512 characters |

The 44 character limit on `realm` comes from the image: it puts the name in its certificate authority's name, which may
be 64 characters at most, so a longer name never starts. SHIP should apply the same rules in its own form.

### The way back

Rigging offers **Back to SHIP** only when `returnUrl` has exactly the scheme, host and port of an address saved in
Rigging's own SHIP sign-in settings. Otherwise it ignores it, without saying why.

On a first setup Rigging usually has no SHIP address saved, because signing in with SHIP needs the directory this page
installs. So **SHIP must not count on the admin coming back through the link**. It should keep its own setup page where it
was, and carry on whenever the admin returns.

## What Rigging does

- The link only fills in the form. Nothing is installed until a signed-in Rigging admin checks the values, clicks
  **Install** and confirms it's them with their second factor.
- Signing in on the way keeps the link's values.
- Checks the values again on the server and on the host's agent. The agent deploys only the exact recipe.
- Installs the apps profile: a volume on `/data`, image pinned by digest, project and container both named
  `ship-directory`. Publishes only LDAPS (636). Plain LDAP (389) is published only when the admin ticks it, which the
  link can't do. The admin picks other ports when these are taken.
- Says where the first person's password is (`/data/secrets/users` in the container). Rigging never reads it.
- Does not pair the broker. The full domain controller isn't offered.

## What SHIP does

- Shows the link only when it knows Rigging's address, and only once a SHIP Directory image is published and Rigging
  pins it (see below). How SHIP learns about Rigging is SHIP's own setting or detection, not part of this contract.
- Opens it as a top level page, never inside a frame.
- Sends the realm and first user it has from its own form. No secrets.
- Keeps showing the manual `docker compose` steps for people without Rigging.
- Pairs the broker as today (`docker exec ship-directory ship-broker enroll <token>`), and tells the admin how to read the
  first password if it wants to.

## Releases

SHIP Directory has no published image yet. Until it does, Rigging's page says so and installs nothing.

SHIP and SHIP Directory must be the same version. Rigging pins one image, so **each SHIP Directory release needs a Rigging
change that pins it**, and SHIP tells Rigging when it publishes one. An admin whose SHIP is newer than the pinned image
updates the directory in Arcane. Versioned tags on the image are what make this readable.
