# WorldPlaces 2.1.4

## Neu

- **Die Ansicht wird gespeichert.** Wer zwischen Thumbnail-Panel, Filmstrip und
  Cover Flow wechselt, findet beim nächsten Öffnen dieselbe Ansicht wieder vor.
  Gespeichert wird der Name in der Sektion `WorldPlaces` (`facadeLayout`),
  Standard bleibt `SmallIcons`.
- **Fokus liegt auf dem ersten Bild.** Nach dem Öffnen und nach jedem
  Ansichtswechsel springt der Fokus auf die Facade, und es ist garantiert ein
  Eintrag ausgewählt. Damit reagieren Filmstrip und Cover Flow sofort auf die
  Pfeiltasten, ohne dass man erst nach unten in die Facade navigieren muss.

## Technisch

- `WorldPlacesSettings.FacadeLayout` (Text: `SmallIcons`, `Filmstrip`, `CoverFlow`)
  wird geladen, normalisiert und beim Wechsel über `RememberLayout()` gesichert.
- `FocusFacadeItem()` setzt bei Bedarf `SelectedListItemIndex` auf 0 und ruft
  `GUIControl.FocusControl(GetID, 50)`; es ersetzt den bisherigen Fokus-Pfad aus
  2.1.3 und wird auch nach dem Dialog "Ansicht" und nach dem Durchschalten per
  Button aufgerufen.
- Logzeilen: `facade layout saved as …` und
  `focus moved to facade 50 after first load (… items, <Layout>)`.

## Assets

- `WorldPlaces-2.1.4.mpe1` — Installationspaket
- `WorldPlaces-2.1.4-AnyCPU.zip` — portable Dateien
- beide mit `.sha256`-Prüfsumme
