using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Brackeys_2026.Entities;
using Brackeys_2026.Enums;
using Brackeys_2026.SymptomSystem;
using Brackeys_2026.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;

namespace Brackeys_2026.Clipboard;

using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;

/// <summary>
/// TAB-toggled overlay. Only ever talks about symptoms - which
/// environmental test causes which symptom is an internal pacing detail
/// the player never sees.
///
/// Two separate manual actions, both done by clicking:
///  - Click a symptom's checkbox on a patient's row to record that you
///    believe you've seen it on them (Patient.ToggleObservedSymptom).
///    Nothing is ever checked automatically - the patient's in-world
///    reaction icon is just your cue to go check the box yourself.
///  - Click a patient's name/swatch (not a checkbox) to mark them as
///    your suspect for the cure.
///
/// Drawn in screen space (call Draw inside a SpriteBatch.Begin with NO
/// camera transform), not through the world camera - the room's native
/// pixel resolution is tiny (e.g. 160x160), so drawing UI text through
/// that same transform would either clip off-panel or render at a
/// blown-up, blurry scale. Mouse hit-testing in Update also assumes
/// screen-space coordinates for the same reason.
/// </summary>
public class ClipboardUI
{
    public bool IsOpen { get; private set; }
    public Patient MarkedSuspect { get; private set; }

    private readonly SymptomTestSystem _testSystem;
    private readonly List<Patient> _patients;
    private readonly List<SymptomType> _watchedSymptoms;
    private readonly Dictionary<SymptomType, string> _symptomDescriptions;

    private KeyboardState _previousKeyboard;
    private MouseState _previousMouse;
    
    private const float BasePadding = 16f;
    private const float BaseLineHeight = 18f;
    private const float BaseRowHeight = 24f;
    private const float BaseIdentitySwatchSize = 14f;
    private const float BaseNameColumnWidth = 20f;
    private const float BaseCheckboxSize = 14f;
    private const float BaseCheckboxSpacing = 26f;
    private const float BaseTargetHeight = 360f;

    private static readonly Dictionary<SymptomType, Color> SymptomColors = new Dictionary<SymptomType, Color>
    {
        { SymptomType.Sweating, Color.PaleVioletRed },
        { SymptomType.Coughing, Color.Green },
        { SymptomType.Thirst, Color.Blue },
        { SymptomType.Startled, Color.Red },
    };

    private struct PatientRow
    {
        public Patient Patient;
        public RectangleF RowRect;
        public RectangleF SuspectClickRect;
        public List<(SymptomType symptom, RectangleF rect)> Checkboxes;
    }

    public ClipboardUI(List<SymptomEntry> briefing, SymptomTestSystem testSystem, List<Patient> patients)
    {
        _testSystem = testSystem;
        _patients = patients;

        _watchedSymptoms = briefing.Select(e => e.Symptom).Distinct().ToList();
        _symptomDescriptions = briefing
            .GroupBy(e => e.Symptom)
            .ToDictionary(g => g.Key, g => g.First().Description);
    }
    
    private float GetScale(Viewport viewport) => Math.Max(1f, viewport.Height / BaseTargetHeight);

    private float GetPanelWidth(Viewport viewport)
    {
        float scale = GetScale(viewport);
        float checkboxesWidth = _watchedSymptoms.Count * (BaseCheckboxSpacing * scale);
        return (BasePadding * 2f * scale)
               + (BaseIdentitySwatchSize * scale)
               + (6f * scale)
               + (BaseNameColumnWidth * scale)
               + checkboxesWidth;
    }

    public void Update(GameTime gameTime, Viewport viewport)
    {
        var keyboard = Keyboard.GetState();
        
        bool togglePressed = (keyboard.IsKeyDown(Keys.C) && !_previousKeyboard.IsKeyDown(Keys.C))
                             || (keyboard.IsKeyDown(Keys.Tab) && !_previousKeyboard.IsKeyDown(Keys.Tab));

        if (togglePressed)
            IsOpen = !IsOpen;

        if (IsOpen)
            HandleMouseSelection(viewport);

        _previousKeyboard = keyboard;
    }

    private void HandleMouseSelection(Viewport viewport)
    {
        var mouse = Mouse.GetState();
        bool clicked = mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;
        _previousMouse = mouse;

        if (!clicked)
            return;

        var mousePoint = new Vector2(mouse.X, mouse.Y);

        foreach (var row in ComputeRows(viewport))
        {
            foreach (var (symptom, rect) in row.Checkboxes)
            {
                if (rect.Contains(mousePoint))
                {
                    row.Patient.ToggleObservedSymptom(symptom);
                    return;
                }
            }

            if (row.SuspectClickRect.Contains(mousePoint))
            {
                MarkedSuspect = MarkedSuspect == row.Patient ? null : row.Patient;
                return;
            }
        }
    }

    /// <summary>Same layout math used by both Update (hit-testing) and Draw (rendering), so clicks always match what's on screen.</summary>
    private List<PatientRow> ComputeRows(Viewport viewport)
    {
        float scale = GetScale(viewport);
        float padding = BasePadding * scale;
        float rowHeight = BaseRowHeight * scale;
        float swatchSize = BaseIdentitySwatchSize * scale;
        float nameWidth = BaseNameColumnWidth * scale;
        float checkboxSize = BaseCheckboxSize * scale;
        float checkboxSpacing = BaseCheckboxSpacing * scale;
        float panelWidth = GetPanelWidth(viewport);

        var (panelX, panelY) = GetPanelOrigin(viewport);
        float y = panelY + padding + GetHeaderHeight(viewport);

        var rows = new List<PatientRow>();
        foreach (var patient in _patients)
        {
            float rowX = panelX + padding;
            var rowRect = new RectangleF(rowX, y, panelWidth - padding * 2f, rowHeight);
            var suspectRect = new RectangleF(rowX, y, swatchSize + (6f * scale) + nameWidth, rowHeight);

            var checkboxes = new List<(SymptomType, RectangleF)>();
            float checkboxX = rowX + swatchSize + (6f * scale) + nameWidth;
            foreach (var symptom in _watchedSymptoms)
            {
                var boxRect = new RectangleF(
                    checkboxX,
                    y + (rowHeight - checkboxSize) / 2f,
                    checkboxSize,
                    checkboxSize
                );
                checkboxes.Add((symptom, boxRect));
                checkboxX += checkboxSpacing;
            }

            rows.Add(new PatientRow
            {
                Patient = patient,
                RowRect = rowRect,
                SuspectClickRect = suspectRect,
                Checkboxes = checkboxes
            });
            y += rowHeight;
        }

        return rows;
    }

    private float GetHeaderHeight(Viewport viewport)
    {
        float scale = GetScale(viewport);
        return (BaseLineHeight * scale) * (2 + _watchedSymptoms.Count) + (BasePadding * scale);
    }

    private float GetPanelHeight(Viewport viewport)
    {
        float scale = GetScale(viewport);
        return (BasePadding * 2f * scale) + GetHeaderHeight(viewport) + (_patients.Count * (BaseRowHeight * scale));
    }

    private (float x, float y) GetPanelOrigin(Viewport viewport)
    {
        float panelHeight = GetPanelHeight(viewport);
        float panelWidth = GetPanelWidth(viewport);
        float x = (viewport.Width - panelWidth) / 2f;
        float y = (viewport.Height - panelHeight) / 2f;
        return (x, y);
    }

    public bool CanAdministerCure(Patient patient) => _testSystem.IsConfirmedSuspect(patient);

    public void Draw(SpriteBatch spriteBatch, SpriteFont font, GameTime gameTime, Viewport viewport)
    {
        if (!IsOpen || font == null)
            return;

        float scale = GetScale(viewport);
        float padding = BasePadding * scale;
        float lineHeight = BaseLineHeight * scale;
        float panelWidth = GetPanelWidth(viewport);
        float panelHeight = GetPanelHeight(viewport);

        var (panelX, panelY) = GetPanelOrigin(viewport);
        var panelRect = new RectangleF(panelX, panelY, panelWidth, panelHeight);

        spriteBatch.FillRectangle(panelRect, Color.NavajoWhite);
        spriteBatch.DrawRectangle(panelRect, Color.SandyBrown, 1f * scale);

        float textX = panelX + padding;
        float y = panelY + padding;

        spriteBatch.DrawString(
            font,
            "SYMPTOMS TO WATCH FOR",
            new Vector2(textX, y),
            Color.Black,
            0f,
            Vector2.Zero,
            scale,
            SpriteEffects.None,
            0f
        );
        y += lineHeight;

        foreach (var symptom in _watchedSymptoms)
        {
            var legendSwatch = new RectangleF(textX, y + (2f * scale), 10f * scale, 10f * scale);
            spriteBatch.FillRectangle(legendSwatch, SymptomColors[symptom]);
            spriteBatch.DrawRectangle(legendSwatch, Color.White, 1f * scale);

            spriteBatch.DrawString(
                font,
                $" {_symptomDescriptions[symptom]}",
                new Vector2(textX + (16f * scale), y),
                Color.Black,
                0f,
                Vector2.Zero,
                scale,
                SpriteEffects.None,
                0f
            );
            y += lineHeight;
        }

        spriteBatch.DrawString(
            font,
            "Check boxes for symptoms you've seen - click a swatch to mark suspect",
            new Vector2(textX, y),
            Color.Black,
            0f,
            Vector2.Zero,
            scale,
            SpriteEffects.None,
            0f
        );

        foreach (var row in ComputeRows(viewport))
            DrawPatientRow(spriteBatch, font, row, scale);
    }

    private void DrawPatientRow(SpriteBatch spriteBatch, SpriteFont font, PatientRow row, float scale)
    {
        bool isMarked = row.Patient == MarkedSuspect;

        if (isMarked)
            spriteBatch.FillRectangle(row.RowRect, Color.DarkSlateBlue * 0.6f);

        float swatchSize = BaseIdentitySwatchSize * scale;
        float rowHeight = BaseRowHeight * scale;

        var swatchRect = new RectangleF(
            row.SuspectClickRect.X,
            row.SuspectClickRect.Y + (rowHeight - swatchSize) / 2f,
            swatchSize,
            swatchSize
        );

        spriteBatch.FillRectangle(swatchRect, row.Patient.AssignedColor);
        spriteBatch.DrawRectangle(swatchRect, isMarked ? Color.Yellow : Color.White,
            isMarked ? 2f * scale : 1f * scale);

        foreach (var (symptom, boxRect) in row.Checkboxes)
        {
            bool isChecked = row.Patient.ObservedSymptoms.Contains(symptom);
            if (isChecked)
                spriteBatch.FillRectangle(boxRect, SymptomColors[symptom]);
            spriteBatch.DrawRectangle(boxRect, Color.White, 1f * scale);
        }

        if (CanAdministerCure(row.Patient))
            spriteBatch.DrawRectangle(row.SuspectClickRect, Color.OrangeRed, 2f * scale);
    }
}