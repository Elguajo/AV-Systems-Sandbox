# Equipment catalogue import — local feasibility review

16.10.2026 · user-requested read-only investigation. No catalogue imported, upstream files modified, contributor data copied or service authenticated. Functional development remains deferred; this report does not choose the product licence or approve an import.

## Conclusion

Both local repositories contain readable structured equipment/port definitions. The strongest technical source is EasySchematic's data, not LZ-specific application code. However, local possession and JSON readability do not grant redistribution rights. Treat the EasySchematic catalogue as an external source with unresolved data-specific distribution terms; exclude LZ-authored catalogues from copying without permission. Imported descriptions can seed equipment/port metadata, not verified simulation behaviour.

## Sources actually inspected

| Local file / source | Observation |
|---|---|
| `D:/DEV/av_diagramer/easy-schematic/src/deviceLibrary.fallback.json` | Valid JSON array, 542 records / 5,844 ports, 1,324,318 bytes. On 2026-11-24 the file with the same SHA-256 in `D:/DEV/OWN/av_diagramer` was confirmed to be generated locally and ignored by the repository. |
| `D:/DEV/av_diagramer/easy-schematic/src/deviceLibrary.ts`, `src/devices/*`, `api/seed/generate-fallback.ts` | Equipment/cards are also authored as TypeScript templates; an existing JSON fallback means inspecting/importing them need not execute foreign code. |
| `D:/DEV/av_diagramer/lz-cable-planner/src/renderer/data/easySchematic.snapshot.json` | Valid JSON array, 4,224 records / 47,005 ports, 8,583,084 bytes. **Untracked local addition**, not established as part of the upstream LZ release. |
| LZ local `src/renderer/lib/easySchematicCatalog.ts` | Also untracked. Declares EasySchematic template API as source and snapshot date 2026-10-15; these are local provenance claims, not independent verification of download history. Conversion code was inspected only, not copied or run. |
| LZ local `public/catalogs/EasySchematic-LICENSE.txt` | Untracked copy of AGPL-3.0 licence text. An accompanying notice alone does not prove ownership or licence scope of every cloud-catalogue record. |
| LZ `src/renderer/lib/*Catalog.ts` | Additional LZ-authored catalogues are TypeScript and technically inspectable. No authoritative record count was computed, no code executed, no entries copied. |
| EasySchematic `api/migrations/0001_create_tables.sql`, `0003_add_template_attribution.sql`, `src/types.ts`, `devices/src/api.ts` | Cloud schema stores versioned templates, port JSON and contributor links; client code supports full-library fetch and cache. Production database was not accessed. |
| EasySchematic `src/defaultSchematic.json` | Separate example project, valid JSON: 44 nodes / 42 edges. This is a wiring graph, not an equipment catalogue. |

Local HEADs for navigation: EasySchematic `e2f178c44b2d79bc144b421f88344d72a6ea9ac2`; LZ `0b756d746b8c664e902ec61394aa5f9ffce4475f`. Untracked additions are outside those commits.

Snapshot SHA-256: `162850f62d2935c037bfc5401245ada00b11993d08a30e902f7dc362c3d9dde5`.

Fallback SHA-256: `4009542a46c766ed21ad1e81e9a06f554f5e6a5e0f2fc183338e2e41cfd2046c`.

Counts describe these local files, not the latest live service. Neither dataset was replicated into this repository.

## Coverage and data quality

| Metric | Local EasySchematic snapshot in LZ | EasySchematic fallback |
|---|---:|---:|
| Records | 4,224 | 542 |
| Port records | 47,005 | 5,844 |
| Duplicate device IDs | 0 | 0 |
| Records without ports | 42 | 8 |
| Ports missing a nonempty ID | 14 | 0 |
| Repeated nonempty port IDs inside one device | 0 | 0 |
| Distinct signal-type values | 73 | 41 |
| `connectorType` absent/empty | 2,002 | 645 |
| No connector in any of `connectorType` / `frontConnectorType` / `rearConnectorType` | 1,357 | 0 |
| Records with reference URL | 4,002 | 404 |
| Records with image URL | 2 | 0 |
| Records with expansion slots | 186 | 45 |
| Port records with nonempty capabilities | 13 | 0 |

All 542 fallback device IDs occur in the larger snapshot. Of those matching records, 538 have different complete JSON payloads. Therefore these are overlapping variants, not two independent additive collections; matching ID does not imply byte-identical content or prove which version is correct. Review differences by source/version, not blind last-write-wins.

Snapshot directions: 18,414 input, 15,812 output, 12,134 bidirectional, 645 passthrough. The 645 passthrough ports omit the generic connector field but supply front/rear connector information; they must not be misreported as completely unspecified connectors or flattened into ordinary bidirectional ports.

No per-record `license`, `author` or `attribution` fields were present in the inspected JSON. The cloud schema has separate contributor references, so the snapshot is not proven to preserve full attribution history. Reference URLs were counted, not individually checked against manufacturer specifications. A nonempty capabilities object is not proof of accurate or sufficient capability data.

## What could populate our future catalogue

Potentially map, after validation and licence clarification:

- device source ID/version, manufacturer, model, category and search terms;
- port labels, source IDs, directions, connector type/gender and signal type as separate concepts;
- front/rear termination of passthrough ports, channel counts, multi-connection and direct-attach declarations;
- dimensions, mass and stated power/PoE values, preserving source and units;
- expansion slots/card families and reference URLs as descriptions, not simulated compatibility guarantees.

Image URLs are not a photo library or a permission to download/repackage manufacturer imagery. Do not automatically fetch them. The 4,224 records include templates/cards and generic objects, so do not call them 4,224 distinct validated physical device models.

Missing or ambiguous fields remain **unknown**. Do not infer BNC from SDI, gender from signal direction, physical panel side from diagram side or a supported resolution from the name of the connector. Preserve bidirectional/passthrough distinctions. Unknown source enum values require an import warning and review, not silent conversion to a convenient type.

The same source may describe several logical streams on one physical interface. `multiConnect` must not turn one physical HDMI socket into an implicit splitter. Slot descriptions do not prove installed cards or chassis compatibility.

## What these data do not provide

The catalogue does not establish our event model, device state machine, switching/routing behaviour, timing, EDID/HDCP response, controller commands/feedback, gain/mute logic, electrical fidelity or failure propagation. These require our independently specified functional profiles and tests. Thirteen capability-bearing ports out of 47,005 make it especially inappropriate to advertise the dataset as a ready simulation model.

Templates contain available ports; actual port-to-port cables belong to a **project graph**. Importing example `nodes`/`edges` would be a separate importer with endpoint resolution and loss reporting. No user project should be mined as a reusable public catalogue without a separate scope and rights check.

## Licence findings and unresolved questions

### LZ-authored material

The local root licence and [current upstream licence](https://github.com/larszu/cable-planner/blob/main/LICENSE) identify proprietary material and reserve redistribution/derivative use without written permission. The licence distinguishes third-party components from LZ-authored material. Practical recommendation: inspect schema/behaviour, but do not copy LZ's own catalogue code, curated records or assets into our publicly distributed project unless a separate permission/licence covers them. Public source visibility and free use of its released application are not reuse permission.

The local EasySchematic JSON addition does not become LZ-authored merely because of its folder location. Its provenance/licence must be followed independently; likewise, a local licence notice cannot relicense proprietary LZ records.

### EasySchematic

The local `LICENSE`, package metadata, CONTRIBUTING and [upstream licence](https://github.com/duremovich/EasySchematic/blob/master/LICENSE) identify AGPL-3.0. CONTRIBUTING states contributions use AGPL-3.0 and separately describes community device submissions. This makes the tracked repository material a more plausible reusable source than proprietary LZ code, subject to the applicable licence requirements.

But no separate CC0/CC-BY/ODbL-style data grant or per-record grant for the full cloud snapshot was found in the inspected locations. This is a bounded search, not proof none exists. Need to establish whether the repository AGPL declaration covers that cloud dataset, contributions, third-party images and any database rights. The question of a converted data pack versus a combined derived program also depends on what is actually copied and distributed; do not automatically assert that reading JSON forces all our C# code to AGPL, or that a separate file avoids every obligation.

If using AGPL-covered material, plan to preserve applicable notices/licence and provide required source in the relevant distribution form; changed/combined software and network-service obligations must be assessed for that concrete integration. This report does not resolve the product's licence. Do not label the imported catalogue MIT merely because our independently written importer might be MIT.

Candidate routes include a fallback generated from the repository templates under confirmed compatible terms, the larger community snapshot with explicit data permission, and independently curated factual profiles from manufacturer sources with provenance. No author was contacted and no permission was obtained in this investigation.

## Recommended future import boundary

1. Establish the selected source's data rights and notices before redistribution. Prefer the original EasySchematic source over collecting the same records through LZ.
2. Write an independent, offline data-only importer after functional work resumes. Start with a small reviewed set, not thousands of unverified simulation profiles.
3. Parse as bounded untrusted JSON; no evaluation of catalogue TypeScript, embedded expressions or remote downloads. Limit file size, record/port counts and strings; classify malformed records with a loss/error report.
4. Preserve source namespace, source record/port ID, revision, source URL, file checksum and licence/provenance. Generate internal identities deliberately for missing IDs; do not silently use mutable row positions as permanent identities.
5. Keep raw-source provenance and normalized catalogue definitions distinct from our functional profiles. Deduplicate first by upstream identity; manufacturer/model matches need variant/slot/firmware review.
6. Preview additions, conflicts, unknowns and excluded records before applying. Updates must not silently mutate existing project instances with pinned profile definitions.
7. Verify a representative device against manufacturer documentation; only then map it to a supported simulation profile. An import may be successful as metadata while simulation support remains unknown.

Current outcome: local parsing/counts/overlap analysis complete; source files unchanged; no product code or production database change. The existing visual/UX priority remains in force.

## Manufacturer-source catalogue — user proposal, 2026-10-16

The user also proposed building our own databases from manufacturer websites. Recommended direction: a single normalized catalogue with manufacturer-specific source adapters, rather than incompatible independent databases for each brand. This is a proposed future data workflow, not authorization to resume implementation or crawl whole websites.

Official product pages, specification sheets, installation/user manuals and documented protocol references can support independent curation. Examples of available entry points: [Extron specifications](https://origin.extron.com/download/download.aspx?fileLang=1&id=All&material=7&productcategory=&productcategoryid=0) and [Crestron documentation guide](https://docs.crestron.com/en-us/index/Content/Topics/Index/Getting-Started.htm). These examples establish documentation availability, not permission to redistribute documents or bulk-extract every site.

Proposed record structure:

- Manufacturer/model/variant and source document revision identify the equipment; firmware-dependent claims retain their applicability.
- Ports separately describe physical connector, gender, signal families, supported modes, direction/channel role and panel placement when actually documented.
- Each sourced value retains its URL, document/page or section, retrieval/check date, original unit, normalized value and verification status. Model-generated extraction is a draft, not a verified fact.
- Conflicting specifications remain flagged; missing values remain unknown. A site update produces a reviewable revision instead of rewriting definitions pinned by existing projects.
- Documented behaviour/protocols are evidence for a separate functional profile; a specification sheet alone does not prove state-machine or failure behaviour.
- Images, drawings, manuals and textual descriptions have their own source/permission metadata. Linking to a document and including it in our release are distinct operations; do not bulk-copy these assets by default.

Recommended pilot when data work is resumed: one manufacturer and a small HDMI/control chain (source or transmitter, distribution/switching unit, receiver/display, controller). Manually verify the first profiles, then automate repeated extraction with validation and rate limits under the applicable site/API conditions. No scraping, downloads of a manufacturer library, login, contact with vendors or production data import occurred in this addition.
