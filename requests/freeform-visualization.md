# Freeform club arrangement editor

## Status

Planning specification. No implementation has been made yet.

This request describes a project specific visual editor for arranging the clubs represented by GlowSequencer tracks. It is intended first as a practical testing and preview tool, with the possibility of synchronising arrangement changes to music playback.

## Goals

1. Replace the current automatically arranged club list with a freeform visual stage.
2. Allow each club to be positioned and rotated independently.
3. Preserve the identity of every club. A saved position and rotation must remain associated with the same track or club, not merely with whichever item happens to occupy an index in a list.
4. Save arrangement data as part of the existing GlowSequencer project file.
5. Support multiple named arrangements within one project and allow the user to switch between them manually.
6. Allow arrangements to be assigned to points on a timeline so that the displayed layout changes during playback.
7. Keep the existing sequence, colour calculation, music playback, and LED export behaviour intact.

## Explicit non goals

- No sharing of arrangements between projects.
- No separate arrangement files, import, or export workflow.
- No grid, snapping, or alignment system is required for the initial editor.
- The arrangement editor must not change the underlying LED sequence or the actual track data.
- The feature must not change the output generated for LED devices. It is a visualisation and choreography preview feature.



## Compatibility and preservation requirements

These requirements are mandatory and apply to every implementation phase.

### Existing functionality must continue to work

- All existing GlowSequencer features must remain usable as they are today.
- The new visual arrangement editor is an additional capability, not a replacement for existing sequence editing, track management, colour behaviour, playback, music handling, or LED output.
- Existing workflows must not require users to create or configure arrangements.
- Users who do not use the new feature should be able to use GlowSequencer exactly as before.
- The new visualisation must continue to reflect the existing track and colour state correctly.
- Arrangement editing must not silently modify sequence data, track definitions, timing, or LED output.

### Backward compatibility with existing project files

- The updated application must load project files created by older GlowSequencer versions, including files that contain no arrangement or arrangement timeline data.
- Missing new data must be handled safely by creating a sensible default visual arrangement and no scheduled arrangement changes.
- Opening and saving an older project must preserve all existing sequence, track, block, note, music, and transfer settings data.
- Loading legacy files must not require a manual conversion step.
- The implementation must include tests or a documented verification procedure using representative project files created before this feature.

### Compatibility with older application versions

- Investigate whether project files saved by the updated application can still be opened by older GlowSequencer versions.
- Do not assume that older versions ignore unknown XML elements. Verify the actual deserialization behaviour.
- Preserve compatibility with older application versions where the existing file format makes this possible.
- If adding arrangement data makes a project unreadable by older versions, document that limitation clearly. Prefer a design that avoids breaking older project files when practical, without sacrificing reliable storage of the new feature.
- Never silently discard arrangement data or other project content during loading or saving.

### Regression protection

- Build and run the existing application before feature work to establish a baseline.
- After each implementation phase, verify the existing functionality relevant to the changed code.
- Test both a legacy project without arrangement data and a new project with saved arrangements.
- Confirm that LED output and sequence timing are unchanged by editing, saving, loading, or scheduling visual arrangements.
- Any changes to existing behaviour must be separately justified and explicitly approved rather than introduced as an incidental consequence of this feature.

## User experience

### Freeform editor

The visualisation area should behave as an open two dimensional stage rather than a list.

- Every visualised club can be moved freely with the mouse.
- Every club can be rotated independently.
- Clubs retain their existing live colour display.
- Track labels or another clear identifier should make it possible to distinguish clubs when arranging them.
- The stage should remain usable when the visualisation window is resized.
- The editor should provide a way to reset an arrangement to a sensible initial layout.
- The editor should remain usable in the main window and in the existing popped out visualisation window, if the current architecture permits it.

No grid or snapping is required. This is intended for testing precise visual patterns, so free positioning is preferred.

### Arrangements

A project can contain multiple named arrangements, for example "Star", "Circle", and "Diamond".

- The user can create an arrangement from the current layout.
- The user can select and load an arrangement.
- The user can rename or delete arrangements.
- Switching arrangements updates the positions and rotations of the corresponding clubs.
- A project should have a well defined initial or default arrangement.
- The user should be able to edit an arrangement without unintentionally modifying another arrangement that is also used elsewhere in the timeline. The exact editing and reuse behaviour needs to be designed.

### Persistence

All arrangement data belongs to the project.

- Save arrangement names, club identities, positions, and rotations in the existing .gls project file.
- Loading a project restores its arrangements and the selected or initial arrangement.
- Saving a project persists changes to arrangements and timeline events.
- Existing projects created before this feature must continue to load. If they contain no arrangement data, the application should create a sensible default arrangement.
- Saving and loading must not alter existing sequence blocks, tracks, notes, music references, or export data.
- No separate configuration files are required.

The project file is currently a compressed XML document with a sequence root element and a timeline element. FileSerializer.SaveToFile and FileSerializer.LoadFromFile handle the file boundary. Timeline.ToXML and Timeline.FromXML are the current model serialization points. The implementation should extend this existing format in a backward compatible way rather than inventing a parallel persistence mechanism.

### Time linked arrangement changes

A project can contain arrangement change events associated with positions on a timeline.

Example:

| Music position | Arrangement |
| --- | --- |
| 00:00 | Star |
| 00:30 | Circle |
| 01:00 | Diamond |
| 01:30 | Star |

During playback, the visualisation should show the arrangement assigned to the current playback position.

Expected behaviour:

- The user can add an event at a chosen time and select the arrangement to activate there.
- The user can move, edit, and delete events.
- The active arrangement is determined by the latest applicable event at or before the current playback position.
- Seeking to another time updates the visualisation to the arrangement appropriate for that time.
- Stopping and restarting playback, and moving the playback cursor manually, should not leave the wrong arrangement displayed.
- The timeline data is saved in the project file.
- The arrangement timeline is visualisation only and does not modify the LED sequence.

The exact time basis is not yet decided. The user has not yet specified whether events should be based on absolute music time in seconds, musical bars and beats, or sequence time. Music time in seconds is a reasonable initial option because the current playback view model already exposes the playback cursor in seconds, but this must be confirmed before implementation.

The transition behaviour is also open. The initial implementation can switch instantly at each event. Animated movement or interpolation between arrangements could be considered later, but should not be assumed.

## Current codebase findings

These findings are based on inspection of the current repository source and should be rechecked against the checked out branch before implementation.

### Existing visualisation

- View/Elements/VisualizationControl.xaml currently displays VisualizedTracks in an ItemsControl.
- Its items panel is a vertical WrapPanel, which creates the current list like arrangement.
- Each item contains a track label and a WPF Path representing a club.
- The club fill is bound to VisualizedTrackViewModel.CurrentColor through the existing vibrant colour converter.
- View/Elements/VisualizationControl.xaml.cs currently contains only the control constructor and InitializeComponent.
- ViewModel/VisualizationViewModel.cs creates one VisualizedTrackViewModel for each model track and updates each current colour when the sequencer cursor position changes.
- ViewModel/VisualizedTrackViewModel.cs currently exposes the track label and current colour. It does not currently store a position or rotation.
- View/PoppedOutVisualizationWindow.xaml hosts the same visualisation control, so reusing the control should keep the main and popped out visualisations consistent.

### Existing project persistence

- FileSerializer reads and writes .gls project files.
- Project files are compressed XML, with a fallback for older uncompressed XML.
- The XML document contains a sequence root and serialises the model timeline below it.
- Model/Timeline.cs owns the timeline model and currently serialises tracks, blocks, notes, music segments, and transfer settings through ToXML and FromXML.
- Arrangement data should be added to this model serialization path so it is naturally saved and loaded with the project.

### Existing playback timing

- ViewModel/PlaybackViewModel.cs updates the sequencer cursor from audio playback approximately every 10 milliseconds.
- The sequencer cursor position is represented in seconds.
- VisualizationViewModel already observes cursor position changes to update club colours.
- This provides a likely integration point for choosing the active arrangement, subject to further inspection of the sequencer and document lifecycle.

## Suggested implementation phases

### Phase 1: Freeform layout

- Replace the list layout with a WPF Canvas or an equivalent freeform surface.
- Give each visualised track a position and rotation.
- Implement mouse dragging and rotation interaction.
- Preserve current live colour updates and labels.
- Test the main and popped out visualisation windows.

### Phase 2: Project persistence

- Decide where arrangement data belongs in the model.
- Extend Timeline.ToXML and Timeline.FromXML with an optional arrangement element.
- Ensure old .gls files without this element still load.
- Ensure each club is matched by a stable identity, not only by its current collection index or display label.
- Verify that saving and reopening a project restores the exact layout.

### Phase 3: Multiple named arrangements

- Add create, select, rename, delete, and reset operations.
- Define how editing a named arrangement affects timeline events that reference it.
- Save all arrangements as part of the project.

### Phase 4: Arrangement timeline

- Add arrangement change events with a time and an arrangement reference.
- Add a user interface for creating and editing events.
- Resolve whether the event time is absolute music time, bars and beats, or sequence time.
- Initially use instant changes unless a later requirement specifies transitions.

### Phase 5: Playback integration and validation

- Select the active arrangement from the current cursor position.
- Handle playback, seeking, stopping, restarting, and manual cursor movement.
- Test projects with no arrangement data, one arrangement, multiple arrangements, and multiple timeline events.
- Confirm that sequence editing, audio playback, colour updates, and LED export remain unchanged.

## Open design questions

These decisions should be settled before the relevant implementation phase.

1. Time basis: Should arrangement changes use absolute music time in seconds, bars and beats, or sequence time?
2. Transitions: Should arrangements switch instantly, or should clubs animate from one layout to the next?
3. Rotation interaction: Should rotation use a dedicated handle, a keyboard modifier while dragging, or a numeric angle control?
4. Arrangement editing: If an arrangement is referenced by multiple timeline events, should editing it update every occurrence, or should the user be asked to create a separate copy?
5. Club identity: Confirm the best stable identifier for tracks in the existing model and serialization format.
6. Initial layout: Define the default positions for projects that do not yet contain saved arrangement data.

## Acceptance criteria

- The user can freely move every club independently.
- The user can rotate every club independently.
- Live club colours continue to update correctly.
- Clubs retain their identity when arrangements are saved, loaded, or switched.
- Multiple named arrangements can be stored in one project.
- All arrangement data is saved in and restored from the existing .gls project file.
- Older projects without arrangement data continue to open.
- Timeline events switch the displayed arrangement at the configured playback positions.
- Seeking to any playback position selects the correct arrangement.
- Existing sequence editing and LED export behaviour remain unchanged.

## Integration decisions

The implementation should reuse the application's existing architecture wherever possible.

- Timeline arrangement events use absolute music time in seconds. The existing playback cursor is already expressed in seconds, so no tempo or beat conversion is required.
- Arrangement changes are instantaneous in the initial implementation. Animated transitions are outside the first implementation scope.
- Arrangement definitions and their scheduled events are stored as an optional visualization extension inside the existing timeline XML.
- The existing timeline playback cursor drives the active arrangement. No separate playback clock or timer is introduced.
- Visual arrangement state must not participate in sequence generation, track block processing, or LED export.
- Track references in arrangements must use stable identifiers rather than the current collection index. Existing track index identifiers remain intact for the legacy sequence format.
- When a project has no visualization extension, the application uses the legacy visualisation layout and behaves as before.

## Initial implementation status

The first implementation is now present on the feature branch.

- The visualisation uses a freeform canvas instead of the fixed wrapping list.
- Drag a club to move it. Use the mouse wheel while hovering over a club to rotate it in five degree increments.
- Create, select, rename, and delete named arrangements.
- Use **Schedule at cursor** to add an instantaneous arrangement change at the current playback cursor position.
- Scheduled changes are stored in absolute music seconds and follow the existing sequencer cursor.
- Arrangements, placements, and scheduled changes are stored in the optional `visualization` XML element inside the existing project timeline.
- Existing track IDs used by the sequence format remain unchanged. A separate stable visualisation identifier is stored for arrangement references.
- The old colour preview remains driven by the existing track blocks and playback cursor.

This implementation has not yet been built or runtime tested in Visual Studio. The next validation step is to build the feature branch and test both an existing project and a newly saved project before treating the feature as complete.



## UI refinement decisions

The original visualisation remains the default. A compact selector switches between **Default** and named freeform arrangements. The legacy mode retains the original list presentation.

The freeform toolbar stays minimal: one arrangement selector, a create button, and a delete button. Arrangement names can be changed through the selector's context menu, so a permanent text field is not needed.

Club rotation uses the mouse wheel. Normal scrolling changes the angle in 45 degree increments. Holding Shift while scrolling uses fine 1 degree increments without snapping. Positions remain freely movable and are not grid snapped.

The freeform canvas fills the available visualisation area and resizes with its window.

Arrangement changes are created from the waveform context menu at the current playback cursor. They appear as markers on the waveform. Clicking a marker navigates to its time, and its context menu allows it to be removed. Only one arrangement change is retained at a given timestamp.


## Arrangement workflow update

The arrangement selector is the single mode switch. It always contains a built-in **Default** entry. Selecting Default shows the original visualiser. Selecting any named arrangement shows the freeform editor. Default cannot be renamed or deleted.

A project starts with **Default** only. The user creates the first custom arrangement by pressing the plus button, which creates **Arrangement 1**. Further arrangements are created in the same way. Each new arrangement starts from the standard initial club layout with zero rotation, rather than copying the currently displayed arrangement. Existing arrangements remain unchanged. Each arrangement stores its own positions and rotations.

Timeline markers are centred on their exact event time. The marker label displays the arrangement that will become active. Its context menu lets the user assign any existing arrangement, including Default, or remove the event. Adding an event at the playback cursor initially assigns the currently selected arrangement.

Normal mouse wheel rotation advances to the next absolute 45 degree angle. Shift plus wheel rotates freely in fine increments. Normal snapping is therefore reliable even with high resolution mouse wheels and touchpads.


## Playback start behaviour

Every project has a permanent arrangement event at exactly 0 seconds. It is created for older projects as well as new projects and saved with the project. The event cannot be moved or deleted, but its assigned arrangement can be changed freely, including to Default or any named arrangement. A newly created event defaults to Default. When an existing project already has an event at the start, its saved arrangement assignment is preserved.


## Creating timeline arrangement changes

Creating an arrangement change always requires an explicit destination. The waveform context menu contains a **Set arrangement change here** submenu listing all available arrangements. Selecting one creates or updates the marker at the current cursor position with that arrangement. It never silently uses whichever arrangement happens to be selected in the visualisation toolbar. At 0 seconds, the permanent start marker is reassigned instead of creating a second marker.

The **Ctrl+Shift+M** shortcut opens a dedicated dropdown containing only the available arrangements. If the cursor is positioned on an existing marker, choosing an arrangement changes that marker. Otherwise, it creates a new marker at the cursor. The shortcut is ignored while a text input or editable combo box is being edited.
