# Freeform visualization feature handoff

Branch: `freeform-visualization`

This document summarizes the implemented feature and its current behaviour for review and handover to Lukas.

## Feature overview

- Adds a freeform club layout editor alongside the original visualisation.
- Supports multiple named layouts per project.
- Allows layouts to be scheduled on the music timeline.
- Is visualisation only. It does not change sequence data, track definitions, timing, playback audio, or LED output.

## User interface and behaviour

### Layout editor

- The arrangement selector contains a built in **Default** layout and all custom layouts.
- Selecting **Default** shows the original list visualisation. Selecting a custom layout shows the freeform canvas.
- The freeform canvas fills the available visualisation area and resizes with the window.
- Drag a club to move it freely. Positions are not grid snapped.
- Scroll over a club to rotate it in 45 degree steps.
- Hold **Shift** while scrolling to rotate freely in fine increments.
- Club labels and live colours are retained.
- The toolbar provides layout selection, rename, create (+), and delete (−).
- **Default** cannot be renamed or deleted.
- A new project starts with **Default** only. Pressing + creates **Arrangement 1**.
- Each new custom layout starts from the standard initial club positions with zero rotation, rather than copying the currently selected layout.
- Custom layouts can be renamed and deleted, including the last custom layout.
- When a track is added, it receives a default position in existing custom layouts.

### Timeline changes

- Arrangement changes are shown as labelled markers above the music waveform.
- Marker positions use absolute music time in seconds.
- Left clicking a marker moves the playback cursor to that time.
- Right clicking a marker opens a menu to assign any existing layout or remove the change.
- Right clicking the waveform and choosing **Set arrangement change here** opens a submenu of layouts. The user must explicitly choose the destination layout.
- The keyboard shortcut **Ctrl+Shift+M** opens a dedicated layout picker, not the waveform context menu.
- If the cursor is on an existing marker, the shortcut changes that marker. Otherwise, it creates a marker at the cursor.
- The shortcut is ignored while editing text or an editable combo box.
- Only one arrangement change is kept at a given timestamp. Creating another at the same time replaces the previous one.
- The event at exactly 0:00 is permanent. It cannot be moved or removed, but its assigned layout can be changed.
- Every project gets this start event. Older projects receive it automatically when opened.
- During playback or seeking, the latest event at or before the cursor determines the displayed layout.
- The start event is applied when playback begins, even if the cursor has not moved.

## Data storage and compatibility

- Layouts and timeline events are stored inside the existing `.gls` project file.
- They are serialized as an optional `visualization` XML element inside the existing timeline data.
- Each layout stores its name, a stable ID, and each club's position and rotation.
- Club placements use a dedicated stable visualisation ID, rather than relying on the legacy track collection index.
- Timeline events store their time in seconds and the ID of the assigned layout.
- Projects without the new XML element continue to load. The application supplies the built in **Default** layout and permanent 0:00 event.
- Invalid event references to missing layouts are ignored during loading.
- No separate layout files, sharing, import, or export workflow was added.
- Compatibility with older application versions opening projects after they have been saved with this extension has not been independently verified.

## Main implementation areas

- `Model/ClubArrangement.cs`: layout model, club placements, and arrangement event model, including XML serialization.
- `Model/Timeline.cs`: stores the layouts and events and reads/writes the optional visualisation XML extension.
- `ViewModel/VisualizationViewModel.cs`: creates and manages layouts, applies positions and rotations, handles timeline scheduling, and selects the active layout during playback.
- `ViewModel/VisualizedTrackViewModel.cs`: per club visualisation state, including position and rotation.
- `ViewModel/ArrangementEventViewModel.cs`: timeline marker display name and position.
- `View/Elements/VisualizationControl.xaml`: original Default view, freeform canvas, and layout toolbar.
- `View/Elements/VisualizationControl.xaml.cs`: drag handling, rotation input, and layout toolbar actions.
- `View/MainWindow.xaml` and `View/MainWindow.xaml.cs`: waveform markers, marker context menus, waveform creation submenu, and keyboard shortcut.
- `requests/freeform-visualization.md`: original feature specification and implementation notes.

## Design decisions

- The original list visualisation remains available as **Default**.
- Layout editing is independent of sequence editing and LED output.
- Scheduled changes are instantaneous. Animated transitions are not part of this implementation.
- Timeline events use absolute music seconds, matching the existing playback cursor.
- Layouts are project specific and saved in the project file.
- New custom layouts start from the standard initial layout, not from a copy of the current layout.
- The permanent 0:00 event establishes the layout at the beginning of the timeline.

## Final validation before merging

- Build the current feature branch in Visual Studio.
- Open a project created before this feature, save it, close it, and reopen it.
- Create, rename, edit, save, and reopen multiple custom layouts.
- Confirm that club positions and rotations are restored correctly.
- Test timeline markers before, during, and after playback, including seeking and restarting.
- Test changing the 0:00 assignment and confirm that it cannot be moved or deleted.
- Test the waveform submenu and **Ctrl+Shift+M**, both on an existing marker and between markers.
- Confirm that sequence editing, audio playback, track colours, and LED output behave as before.
- If backward compatibility with older GlowSequencer versions is required, test a project saved by this version in an older release.

## Current status

- The implementation is present on the feature branch.
- The keyboard shortcut and existing marker editing behaviour have been manually tested by the feature author.
- A complete independent build and regression test pass has not been recorded here.
- Treat the feature as ready for final review, with the validation checklist above still to complete.
