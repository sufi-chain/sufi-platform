# Licensing

User limit, storage limit, and expiry come from the SaaS plan. An empty value means that limit is unlimited. The free plan is a seeded plan with 100 users, 100 GiB, and no expiry. The signed licence file carries the numbers from the plan at the time it was issued. A missing user limit, storage limit, or expiry in that file means unlimited.

Renew signs a new licence file from the plan's current limits. The install receives it on the next daily confirm, or by importing the new offline file.

## Offline file

An offline licence does not send the daily confirm. Expiry and the signed limits still apply.

Download the file from the licence-keys page after the licence is issued. On a self-hosted install, open **Licence** at `/panel/admin/licensing` and import the file. The host checks the signature, the claims, and the offline flag. A file that was changed after signing is refused. An expired file is refused. A file that is not marked offline is refused. A file with no user limit, no storage limit, and no expiry is accepted when the signature and the offline flag are valid.

The same page downloads the file that is already installed.

`sufi new` writes a free key to `data/ce-license.json` when the console issues one. A paid request is written to `data/license-request.json` until a signed file exists. See [CLI](cli.md).
