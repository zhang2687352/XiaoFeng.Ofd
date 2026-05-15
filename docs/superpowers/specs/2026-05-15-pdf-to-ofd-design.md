# PDF To OFD Design

**Date:** 2026-05-15

**Status:** Proposed and user-reviewed in conversation prior to implementation

## Background

`XiaoFeng.Ofd` is currently an OFD read/write library. The repository already contains the core OFD document model and the ability to write:

- text through `TextObject`
- images through `ImageObject` plus `DocumentRes.MultiMedias`
- basic vector content through `PathObject`

The requested feature is to add a conversion capability on top of the existing library. Between `word -> ofd` and `pdf -> ofd`, the selected direction is `pdf -> ofd`.

The user explicitly rejected a whole-page rasterization approach, and accepted adding a third-party dependency. The agreed product goal for the first version is `practical-first`: preserve useful text, images, and basic shapes without trying to perfectly reproduce every advanced PDF feature.

## Goals

- Add a first-class `pdf -> ofd` conversion entry point inside this repository.
- Preserve selectable text where possible instead of rasterizing pages.
- Preserve page size, page count, image placement, and common text placement.
- Support common business PDFs well enough to be usable in practice.
- Add automated tests that verify the conversion pipeline without depending on user-provided sample PDFs.

## Non-Goals

- Perfect visual parity for every PDF feature.
- Full support for transparency groups, blend modes, clipping stacks, gradients, annotations, forms, or signatures.
- Font embedding in the first version.
- `word -> ofd` support in this change.

## Chosen Approach

Use `PdfPig` as the PDF parsing dependency and build a dedicated mapping layer from PDF page content to existing OFD model objects.

### Why this approach

- `PdfPig` is compatible with `.NET Standard 2.0`, which matches the library target frameworks.
- The library can expose page geometry, letters, words, and embedded images.
- The existing repository already has the OFD-side primitives needed for a practical first version.
- This keeps the implementation focused on conversion rather than introducing a much larger rendering stack.

## Public API Design

Add a dedicated converter class instead of extending `OFDWriter` with format-specific responsibilities.

### New public types

- `PdfToOfdConverter`
- `PdfToOfdOptions`
- `PdfToOfdResult`

### Proposed converter shape

```csharp
public class PdfToOfdConverter
{
    public PdfToOfdConverter();
    public PdfToOfdConverter(PdfToOfdOptions options);

    public PdfToOfdResult Convert(string pdfPath, string ofdPath);
    public PdfToOfdResult Convert(Stream pdfStream, Stream ofdStream);
}
```

### Proposed options shape

```csharp
public class PdfToOfdOptions
{
    public string DefaultFontName { get; set; } = "宋体";
    public string FallbackFontName { get; set; } = "黑体";
    public bool IgnoreUnsupportedPath { get; set; } = true;
}
```

### Proposed result shape

```csharp
public class PdfToOfdResult
{
    public bool Success { get; set; }
    public int PageCount { get; set; }
    public int TextObjectCount { get; set; }
    public int ImageObjectCount { get; set; }
    public int PathObjectCount { get; set; }
    public List<string> Warnings { get; set; }
    public List<string> Errors { get; set; }
}
```

## Internal Architecture

Introduce a small conversion subsystem that sits above the existing OFD document model.

### New internal responsibilities

- PDF document loading and page iteration
- PDF coordinate to OFD coordinate conversion
- font registration and fallback mapping
- text extraction and grouping
- image extraction and resource registration
- basic path conversion for simple line and rectangle cases
- warning collection for unsupported features

### Recommended internal components

- `Converters/PdfToOfdConverter.cs`
- `Converters/PdfToOfdOptions.cs`
- `Converters/PdfToOfdResult.cs`
- `Converters/Internal/PdfToOfdDocumentBuilder.cs`
- `Converters/Internal/PdfCoordinateHelper.cs`
- `Converters/Internal/PdfFontRegistry.cs`
- `Converters/Internal/PdfPageMapper.cs`

The exact file names can be adjusted to match repository conventions, but the responsibilities should remain separated.

## Mapping Rules

### 1. Page mapping

For each PDF page:

- create one OFD `Page`
- create one body `Layer`
- copy the page width and height into OFD page area
- map page content into that layer

The OFD document should preserve source page count and per-page dimensions.

### 2. Text mapping

Text is the highest-priority practical feature after page geometry.

Implementation direction:

- read page letters from `PdfPig`
- group nearby letters into words or short runs
- create `TextObject` instances from those grouped runs
- create `TextCode` entries using converted coordinates
- map font size, rough weight, italic flag, and fill color when available

Practical constraints:

- exact kerning and full typography parity are not required in v1
- text should remain readable and roughly aligned in the expected page area
- font names should be mapped through a fallback registry instead of failing conversion

### 3. Image mapping

Images should be preserved as OFD image resources rather than rasterizing the full page.

Implementation direction:

- read page images through `PdfPig`
- add each image as a `MultiMedia` entry in `DocumentRes`
- write the image bytes into the OFD package resource location
- place an `ImageObject` on the page using the converted placement rectangle

### 4. Basic path mapping

The first version should support a small but useful subset:

- straight lines
- stroked rectangles
- filled rectangles

These should map to `PathObject`.

Advanced vector content should not block conversion if it cannot be mapped cleanly.

## Font Strategy

Use a resilient name-based fallback strategy for the first version.

### Font mapping rules

- if the PDF font name clearly maps to a known OFD font, reuse that font definition
- otherwise use `PdfToOfdOptions.DefaultFontName`
- if the default font is unavailable, use `PdfToOfdOptions.FallbackFontName`
- register each OFD font only once per document

### Initial built-in mappings

- `SimSun` / `宋体` -> `Font.SimSun`
- `SimHei` / `黑体` -> `Font.SimHei`
- `Microsoft YaHei` / `微软雅黑` -> `Font.MicrosoftYahei`
- `FangSong` / `仿宋` -> `Font.FangSong`

Font embedding is intentionally deferred.

## Coordinate Conversion

All placement should go through one shared conversion helper.

### Rules

- treat PDF coordinates as page-space input
- convert positions using page height so that content lands correctly in OFD coordinates
- reuse the same conversion logic for text, images, and paths
- preserve page-specific width and height instead of assuming a fixed paper size

This helper must be deterministic and independently testable.

## Error Handling and Degradation

The converter should prefer partial success over hard failure when unsupported elements are encountered.

### Hard failure cases

- input PDF cannot be opened
- output OFD cannot be written
- required page metadata cannot be read

### Warning cases

- unsupported complex path
- unsupported clipping behavior
- unsupported transparency or blend mode
- unmapped or suspicious font name
- image object cannot be decoded into a supported output format

Warnings should be added to `PdfToOfdResult.Warnings`.

### Degradation policy

- do not rasterize whole pages
- do not silently rasterize unsupported vector elements in v1
- skip unsupported elements when necessary and continue converting the rest of the page

## Testing Strategy

The repository currently does not contain a self-contained test project under the current folder, so this change should add one.

### Test scope

Create automated tests that exercise the full conversion loop:

1. prepare a minimal PDF fixture
2. convert PDF to OFD
3. read the generated OFD using existing `OFDDocument`
4. assert on structural outcomes

### Minimum test cases

#### Text-only PDF

- one page
- contains predictable text
- assert converted OFD page count is `1`
- assert at least one `TextObject` exists
- assert text content can be found in the OFD page model

#### Image PDF

- one page
- contains one embedded image
- assert at least one `MultiMedia` entry exists
- assert at least one `ImageObject` exists

#### Basic shape PDF

- one page
- contains a line or rectangle
- assert at least one `PathObject` exists

#### Unsupported feature tolerance

- use a small sample that triggers a warning path when practical
- assert conversion still returns success and warnings are populated

### Fixture generation

Prefer test fixtures that are deterministic and easy to version in git:

- either store very small sample PDFs in the test project
- or generate minimal PDFs during tests with a lightweight helper if this is simpler

The test choice should prioritize reproducibility and low maintenance.

## Integration Constraints

- Preserve existing comments and style as much as practical.
- Do not add migration-related changes.
- Avoid unnecessary coupling between the new converter and low-level OFD reader/writer classes.
- Keep the converter additive so current consumers of the library are not broken.

## Future Extensions

This design intentionally leaves room for later enhancements:

- richer path conversion
- clipping support
- transparency mapping
- font file embedding
- page range conversion
- richer diagnostic reporting
- a shared intermediate page model for future `word -> ofd`

## Implementation Readiness

This scope is intentionally narrow enough for a first implementation plan:

- add dependency
- add converter API and result types
- implement page, text, image, and basic path mapping
- add automated tests

That is sufficient to produce a usable `pdf -> ofd` feature without overreaching into advanced PDF rendering fidelity.
