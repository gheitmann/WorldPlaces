# WorldPlaces 2.1.5

## Behoben

- **Doppelklick öffnet das große Bild auch im Cover Flow.** Bisher reagierte nur
  die Scrollbar auf die Maus: `GUICoverFlow.OnAction` reicht Mausklicks auf die
  Cover nicht weiter, damit kam nie `GUI_MSG_CLICKED` und der Doppelklick wurde
  in dieser Ansicht nicht erkannt. Thumbnail-Panel und Filmstrip waren nicht
  betroffen.
- Der Klick wird jetzt im Fenster selbst ausgewertet, wenn er in der Facade
  landet und die Ansicht Cover Flow ist. Der Fokus wird weiterhin von
  MediaPortal gesetzt, danach läuft derselbe 700-ms-Erkenner wie in den anderen
  Ansichten: erster Klick zeigt die Webcam im Vorschaubereich, zweiter Klick auf
  dasselbe Cover öffnet das Overlay.

## Technisch

- Neue Methode `IsCoverFlowFacadeClick(Action)`: prüft `CurrentLayout` und
  `HitTest` der Facade; `WorldPlacesWindow.OnAction` wertet
  `ACTION_MOUSE_CLICK` vor der Weitergabe an die Basisklasse aus.
- `HandleFacadeClick()` bleibt unverändert und wird von `OnClicked(50)` und vom
  neuen Maus-Pfad gemeinsam benutzt, damit es keine doppelten Zähler gibt.
- Logzeile: `could not hit test the facade: …` bei Fehlern im HitTest.

## Assets

- `WorldPlaces-2.1.5.mpe1` — Installationspaket
- `WorldPlaces-2.1.5-AnyCPU.zip` — portable Dateien
- beide mit `.sha256`-Prüfsumme
