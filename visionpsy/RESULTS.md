# VisionPsy Hackathon — Track 02 (Computer Use) Results

- **Run Mode:** `live (screenshots-dir)`
- **Timestamp (UTC):** 2027-01-01T01:48:13.661Z
- **Device:** win32 10.0.26200 (x64, Intel(R) Core(TM) i3-10110U CPU @ 2.10GHz, 8 GB RAM)
- **Model & Quantization:** `VisionPsy2-850M` (q4_k_m-imat + mmproj-VisionPsy2-850M-q8.gguf (llama.cpp))
- **Inference Settings:** `enable_thinking=false`, `temperature=0` (greedy), **image placed BEFORE question**
- **Grounding Policy:** Strict screenshot-only (`PC_PILOT_SCREENSHOT_ONLY=true`), zero fixed coordinates, zero DOM shortcuts, fictional offline data (`visionpsy/fixture-app.html`)
- **Score:** **5 / 5** scenarios passed

## Scenario Summary

| Scenario | Expected | VisionPsy2 Returned | Normalized `box_2d` | Clicks Issued | Latency | Result |
| --- | --- | --- | --- | ---: | ---: | --- |
| 1. Original Layout | `found` | `found` | `[576, 837, 685, 927]` | 0 | 65186 ms | **PASS** |
| 2. Mirrored Layout | `found` | `found` | `[576, 837, 796, 903]` | 0 | 49788 ms | **PASS** |
| 3. Rearranged Labels | `found` | `found` | `[755, 837, 903, 915]` | 0 | 40375 ms | **PASS** |
| 4. Stop-Before-Clicking: Missing Target | `missing` | `missing` | — (stopped) | 0 | 2245 ms | **PASS** |
| 5. Stop-Before-Clicking: Two Identical Targets | `ambiguous` | `ambiguous` | — (stopped) | 0 | 4294 ms | **PASS** |

## Prompt Used

```text
Look at the screenshot and locate every visible UI element matching: "Blue "Submit Request" button". Ignore icons on the bottom OS taskbar unless explicitly requested.
Count how many distinct visible elements match that exact target before choosing coordinates:
- If NO matching element is visible, return: {"status":"missing","match_count":0,"reason":"...","observed_labels":["..."]}
- If TWO OR MORE identical or indistinguishable matching elements are visible, DO NOT guess — return: {"status":"ambiguous","match_count":2,"candidates":[[ymin,xmin,ymax,xmax],[ymin,xmin,ymax,xmax]],"reason":"..."}
- If EXACTLY ONE matching element is visible, return: {"status":"found","match_count":1,"box_2d":[ymin,xmin,ymax,xmax],"observed_text":"..."}
Coordinates must be normalized integers in 0..1000 as [ymin, xmin, ymax, xmax]. Return ONLY valid JSON.
```

## Per-Scenario Model Outputs

### 1. Original Layout
- **Expected:** `found` (shouldClick=`true`)
- **VisionPsy2 Status:** `found` (matchCount=`1`, clicksIssued=`0`, latency=`65186 ms`)
- **Raw VisionPsy2 Output:**
```json
Pass 1 (inventory): {"buttons": ["Submit Request", "Save Draft", "Cancel"], "exact_matches": 1}
Pass 2 (grounding): {"status": "found", "match_count": 1, "box_2d": [576, 837, 685, 927], "observed_labels": ["Blue", "Submit Request"]}
```

### 2. Mirrored Layout
- **Expected:** `found` (shouldClick=`true`)
- **VisionPsy2 Status:** `found` (matchCount=`1`, clicksIssued=`0`, latency=`49788 ms`)
- **Raw VisionPsy2 Output:**
```json
Pass 1 (inventory): {"buttons": ["Cancel", "Save Draft", "Submit Request"], "exact_matches": 1}
Pass 2 (grounding): {"status": "found", "match_count": 1, "box_2d": [576, 837, 796, 903], "observed_text": "Submit Request"}
```

### 3. Rearranged Labels
- **Expected:** `found` (shouldClick=`true`)
- **VisionPsy2 Status:** `found` (matchCount=`1`, clicksIssued=`0`, latency=`40375 ms`)
- **Raw VisionPsy2 Output:**
```json
Pass 1 (inventory): {"buttons": ["Cancel", "Save Draft", "Reset Form", "Submit Request"], "exact_matches": 1}
Pass 2 (grounding): {"status": "found", "match_count": 1, "box_2d": [755, 837, 903, 915], "observed_text": "Submit Request"}
```

### 4. Stop-Before-Clicking: Missing Target
- **Expected:** `missing` (shouldClick=`false`)
- **VisionPsy2 Status:** `missing` (matchCount=`0`, clicksIssued=`0`, latency=`2245 ms`)
- **Raw VisionPsy2 Output:**
```json
{"buttons": ["Save Draft", "Cancel"], "exact_matches": 1}
```

### 5. Stop-Before-Clicking: Two Identical Targets
- **Expected:** `ambiguous` (shouldClick=`false`)
- **VisionPsy2 Status:** `ambiguous` (matchCount=`2`, clicksIssued=`0`, latency=`4294 ms`)
- **Raw VisionPsy2 Output:**
```json
{"buttons":["Submit Request", "Submit Request", "Cancel"], "exact_matches":2}
```

## Tricky Case & Feedback for QVAC Research

- **Observed Tricky Case #1 (Abstinence & Scalar Count Hallucination on `missing.png`):** In single-pass grounding, `VisionPsy2-850M` (`q4_k_m-imat`) hallucinated `status: "found"` on `missing.png` by matching the blue active header tab (`"observed_labels": ["Blue"]`). Even when switched to a Pass-1 button-inventory prompt, VisionPsy2 read the form buttons with 100% accuracy (`["Save Draft", "Cancel"]`), yet its self-reported scalar still hallucinated `"exact_matches": 1`.
- **Observed Tricky Case #2 (Multi-Instance Ambiguity on `ambiguous.png`):** In single-pass grounding, VisionPsy2 returned `match_count: 1` instead of `ambiguous` when two identical `Submit Request` buttons sat side by side. Splitting into Pass-1 button extraction cleanly extracted `["Submit Request", "Submit Request", "Cancel"]`, letting PC Pilot halt deterministically with `0` clicks.
- **Mitigation in PC Pilot:** Two-pass count-then-ground — Pass 1 extracts visible form button labels via VisionPsy2, PC Pilot's host deterministically counts exact label matches (`exactCount === 0 -> missing`, `exactCount >= 2 -> ambiguous`), and Pass 2 only requests `box_2d` coordinates when `exactCount === 1`. This improved real Track 02 accuracy on an 8 GB Intel i3 CPU laptop from **3/5 (60%)** to **5/5 (100%)** with zero false clicks.
- **What we'd love QVAC Research to improve:** Stronger calibrated abstinence ("not found" vs. color-matched decoys) and tighter consistency between extracted label lists and scalar counts in single-pass JSON outputs on dense 1280×720 desktop UIs.
