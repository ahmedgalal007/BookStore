# BookStore Aspire host

Starts the database container, a Papercut test mailbox, the API, the admin app and the storefront. See the [main README](../../README.md) for how to run it.

| Setting | Default | Meaning |
| --- | --- | --- |
| `Database:Provider` | `Postgres` | `Postgres` or `SqlServer` |
| `Database:PersistContainer` | `true` | Keep the database container, and its data, between runs |

To reset the database, stop the host and remove the container with `docker rm -f <container-name>`.
