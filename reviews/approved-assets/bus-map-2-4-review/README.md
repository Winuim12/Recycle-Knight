# Task 2.4 bus map layout review

[Interactive preview](index.html) · [1280×720 capture](preview.png)

The preview shows HCMUT as the current stop, Polluted Park completed, Toxic Wetland selected and Landfill locked. Select Polluted Park to see a completed marker stay checked while pressed. Select HCMUT to see the campus details and disabled Travel button.

The existing `BusRouteMap-v1.png` is drawn at its original aspect ratio. Only the text brief accompanied this revision, so marker positions are proposed from the visible university, park, wetland and landfill landmarks.

| Asset | Size | Purpose and method |
| --- | --- | --- |
| `campus-pin.png` | 20×24 px RGBA | Teal, downward-pointing HCMUT pin drawn on a pixel grid. Its tip is the map anchor. |
| `route-check.png` | 12×12 px RGBA | Green completion badge drawn on a pixel grid. |
| `route-lock.png` | 12×12 px RGBA | Amber lock badge drawn on a pixel grid. |
| `preview.png` | 1280×720 px | Browser capture of the proposed interface. |

The three icon files have transparent backgrounds. The approved copies in `Assets/Game/Content/Resources/UI/BusDestinations/` use point filtering with no mipmaps. The base map and square bevel style reuse the existing game design. Destination names, objective text and controls remain live text for the later EN/VI task.

Browser checks covered initial selection, completion badge retention, locked click rejection, HCMUT-only detail selection, Close/reopen and marker alignment at three window sizes. See the task tracker for Unity integration and Play Mode checks.
