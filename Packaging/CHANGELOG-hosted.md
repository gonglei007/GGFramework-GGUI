# GGUI UGUI/TMP changelog

## Unreleased

- Correct the install example and document explicit host ownership and Prefab migration.
- Distribution terms and the release support matrix are pending.

## 0.1.0-preview.6

- Publish the backend only after successful initialization. Owned backends are released on failure. A surviving host can retry with a fresh backend.
- Run teardown for explicitly initialized hosts in Edit Mode too.

## 0.1.0-preview.5

- Cancel a dialog safely when presentation fails.

## Migrating from preview.4

Keep the original script GUIDs and serialized references. Replace access to
`UIImplementationResolver.LegacyDefault` with an explicitly initialized parent
`UIHost`. The standalone package does not install a global fallback.
