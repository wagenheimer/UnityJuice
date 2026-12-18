using System;
using TMPro;
using UnityEngine;

namespace Wagenheimer.Juice
{
    /// <summary>
    /// Per-letter animation and "sticker" styling for TextMesh Pro text (UI or world), without extra meshes
    /// or a second text: it moves the glyph vertices of the text itself every frame.
    ///
    /// Typical headline (combo, round banner, points):
    /// <code>
    /// JuiceText.Style(label, outline: darkBrown, outlineWidth: 0.25f, shadow: black50);
    /// JuiceText.Get(label).PlayIn().Wave(0.08f).Shine(0.5f);
    /// ...
    /// JuiceText.Get(label).PlayOut(onDone: () => label.gameObject.SetActive(false));
    /// </code>
    ///
    /// - <see cref="PlayIn"/>: letters drop in one after another, overshooting in size and swinging in from
    ///   a small tilt (alternating sides).
    /// - <see cref="Wave"/>: while held, letters bob up and down in a wave across the word.
    /// - <see cref="Shine"/>: one bright band sweeps across the letters (vertex colors, so it keeps the
    ///   text's own gradient around it).
    /// - <see cref="PlayOut"/>: letters shrink and rise away, one after another, then the text is left as TMP
    ///   built it (call <c>onDone</c> to hide it).
    ///
    /// All distances are a share of each letter's own height, so the look is the same at any font size, in
    /// UI pixels or world units. Amounts scale with <see cref="JuiceSettings.Intensity"/>; at 0 the letters
    /// appear and leave in place (no motion). Runs on unscaled time by default, so hit-stop and slow motion
    /// do not freeze a banner. Setting new text while animating is fine: the cached glyphs are rebuilt.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class JuiceText : MonoBehaviour
    {
        // --- Defaults (seconds, and shares of a letter's height) ---------------------------------------
        private const float DefaultInStagger = 0.045f;   // delay between letters entering
        private const float DefaultInSeconds = 0.38f;    // each letter's own entrance
        private const float DefaultOutStagger = 0.025f;
        private const float DefaultOutSeconds = 0.25f;
        private const float DropHeight = 0.9f;           // letters fall from this many letter heights above
        private const float InTilt = 24f;                // degrees a letter swings in from
        private const float InOvershoot = 2.4f;          // Ease OutBack overshoot of the letter size (~1.25 peak)
        private const float OutRise = 0.7f;              // letters rise this many heights while leaving
        private const float ShineWidth = 2.5f;           // letters covered by the shine band

        private enum Phase { Idle, In, Hold, Out }

        private TMP_Text _text;
        private TMP_MeshInfo[] _source;          // untouched copy of the glyph mesh (positions and colors)
        private string _sourceText;
        private int _sourceCount = -1;

        private Phase _phase = Phase.Idle;
        private float _phaseStart;
        private float _stagger, _letterSeconds;
        private Action _onDone;

        private float _waveAmplitude, _waveSpeed, _waveSpread;
        private float _shineStart = -1f, _shineSeconds;
        private Color32 _shineColor = new Color32(255, 255, 255, 255);

        /// <summary>Unscaled time (default): keeps animating during hit-stop / slow motion.</summary>
        public bool UnscaledTime = true;

        private float Now => UnscaledTime ? Time.unscaledTime : Time.time;
        private static float Strength => Mathf.Min(1f, JuiceSettings.SafeIntensity);

        /// <summary>The animator on <paramref name="text"/>, added on first use.</summary>
        public static JuiceText Get(TMP_Text text)
        {
            if (text == null) return null;
            var juice = text.GetComponent<JuiceText>();
            if (juice == null) juice = text.gameObject.AddComponent<JuiceText>();
            juice._text = text;
            return juice;
        }

        /// <summary>
        /// "Sticker" look on an instance of the text's material: thick outline plus a drop shadow (TMP
        /// underlay). Needs an SDF shader with outline/underlay (TextMeshPro/Distance Field or the Mobile
        /// one). <paramref name="outlineWidth"/> is the SDF share (0-1; 0.2-0.3 reads as a bold border);
        /// <paramref name="faceDilate"/> grows the face to make up for the outline eating into it.
        /// Each styled text gets its own material instance (TMP fontMaterial): style a pooled text once.
        /// </summary>
        public static void Style(TMP_Text text, Color outline, float outlineWidth, Color shadow,
            Vector2 shadowOffset = default, float shadowSoftness = 0.25f, float faceDilate = 0.15f)
        {
            if (text == null) return;
            var material = text.fontMaterial; // instance: other texts with this font keep their look
            if (material.HasProperty(ShaderUtilities.ID_OutlineColor))
            {
                material.SetColor(ShaderUtilities.ID_OutlineColor, outline);
                material.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
                material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            }
            if (material.HasProperty(ShaderUtilities.ID_FaceDilate))
                material.SetFloat(ShaderUtilities.ID_FaceDilate, faceDilate);
            if (material.HasProperty(ShaderUtilities.ID_UnderlayColor))
            {
                if (shadowOffset == default) shadowOffset = new Vector2(0.6f, -0.6f);
                material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                material.SetColor(ShaderUtilities.ID_UnderlayColor, shadow);
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, shadowOffset.x);
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, shadowOffset.y);
                material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, shadowSoftness);
            }
            text.UpdateMeshPadding(); // outline/underlay need more room around each glyph
            text.SetMaterialDirty();
        }

        /// <summary>Vertical gradient (top to bottom) through TMP's vertex gradient; text.color stays white.</summary>
        public static void Gradient(TMP_Text text, Color top, Color bottom)
        {
            if (text == null) return;
            text.color = new Color(1f, 1f, 1f, text.color.a);
            text.enableVertexGradient = true;
            text.colorGradient = new VertexGradient(top, top, bottom, bottom);
        }

        /// <summary>Letters drop in one after another. Starts hidden, ends held (and waving, if set).</summary>
        public JuiceText PlayIn(float stagger = DefaultInStagger, float letterSeconds = DefaultInSeconds)
        {
            Rebuild();
            StartPhase(Phase.In, stagger, letterSeconds);
            _onDone = null;
            enabled = true;
            return this;
        }

        /// <summary>Letters shrink and rise away one after another; <paramref name="onDone"/> runs at the end.</summary>
        public JuiceText PlayOut(float stagger = DefaultOutStagger, float letterSeconds = DefaultOutSeconds, Action onDone = null)
        {
            if (_source == null) Rebuild();
            StartPhase(Phase.Out, stagger, letterSeconds);
            _onDone = onDone;
            enabled = true;
            return this;
        }

        /// <summary>
        /// Letters bob in a wave while the text is held: <paramref name="amplitude"/> in letter heights
        /// (0.08 = gentle), <paramref name="speed"/> in radians per second, <paramref name="spread"/> radians
        /// between neighbouring letters. Amplitude 0 stops it.
        /// </summary>
        public JuiceText Wave(float amplitude = 0.08f, float speed = 7f, float spread = 0.55f)
        {
            _waveAmplitude = amplitude;
            _waveSpeed = speed;
            _waveSpread = spread;
            return this;
        }

        /// <summary>One bright band sweeps left to right over <paramref name="seconds"/>, after <paramref name="delay"/>.</summary>
        public JuiceText Shine(float delay = 0.4f, float seconds = 0.45f, Color? color = null)
        {
            _shineStart = Now + delay;
            _shineSeconds = Mathf.Max(0.05f, seconds);
            _shineColor = color ?? Color.white;
            return this;
        }

        /// <summary>Stops animating and leaves the text exactly as TMP builds it.</summary>
        public void Stop()
        {
            _phase = Phase.Idle;
            _shineStart = -1f;
            if (_text != null) _text.ForceMeshUpdate();
            enabled = false;
        }

        private void StartPhase(Phase phase, float stagger, float letterSeconds)
        {
            _phase = phase;
            _phaseStart = Now;
            _stagger = Mathf.Max(0f, stagger);
            _letterSeconds = Mathf.Max(0.01f, letterSeconds);
        }

        // Caches an untouched copy of the glyph mesh: every frame starts from it, so the motion never
        // accumulates and TMP rebuilding the mesh (new text, color change) is picked up on the next frame.
        private void Rebuild()
        {
            if (_text == null) _text = GetComponent<TMP_Text>();
            if (_text == null) return;
            _text.ForceMeshUpdate();
            _source = _text.textInfo.CopyMeshInfoVertexData();
            _sourceText = _text.text;
            _sourceCount = _text.textInfo.characterCount;
        }

        private void OnDisable()
        {
            if (_text != null && _phase != Phase.Idle) _text.ForceMeshUpdate();
        }

        private void LateUpdate()
        {
            if (_text == null || _phase == Phase.Idle) return;
            if (_source == null || _sourceText != _text.text || _sourceCount != _text.textInfo.characterCount || _text.havePropertiesChanged)
                Rebuild();
            if (_source == null) return;

            var info = _text.textInfo;
            var count = info.characterCount;
            var now = Now;
            var k = Strength;
            var elapsed = now - _phaseStart;
            var allDone = true;
            var visibleIndex = 0;

            for (var i = 0; i < count; i++)
            {
                var ch = info.characterInfo[i];
                if (!ch.isVisible) continue;
                var m = ch.materialReferenceIndex;
                var v = ch.vertexIndex;
                var srcVerts = _source[m].vertices;
                var srcColors = _source[m].colors32;
                var dstVerts = info.meshInfo[m].vertices;
                var dstColors = info.meshInfo[m].colors32;

                var height = Mathf.Max(0.0001f, srcVerts[v + 1].y - srcVerts[v].y); // glyph quad: 0 BL, 1 TL, 2 TR, 3 BR
                var centre = (srcVerts[v] + srcVerts[v + 2]) * 0.5f;

                // Progress of this letter in the current phase (0 before its turn, 1 when done).
                var t = Mathf.Clamp01((elapsed - visibleIndex * _stagger) / _letterSeconds);
                if (t < 1f) allDone = false;

                float scale = 1f, lift = 0f, angle = 0f, alpha = 1f;
                switch (_phase)
                {
                    case Phase.In:
                        scale = t <= 0f ? 0f : Mathf.Lerp(1f, EaseOutBack(t, InOvershoot), k);
                        if (k <= 0f && t > 0f) scale = 1f;
                        lift = (1f - EaseOutCubic(t)) * DropHeight * k;
                        angle = (1f - EaseOutCubic(t)) * InTilt * k * (visibleIndex % 2 == 0 ? 1f : -1f);
                        alpha = Mathf.Clamp01(t * 3f);
                        break;
                    case Phase.Out:
                        scale = 1f - EaseInBack(t);
                        lift = EaseInQuad(t) * OutRise * k;
                        alpha = 1f - t;
                        break;
                }

                // Wave on top while the letter is in place (fades in as each letter lands).
                if (_waveAmplitude > 0f && _phase != Phase.Out)
                {
                    var settle = _phase == Phase.In ? t : 1f;
                    lift += Mathf.Sin(now * _waveSpeed - visibleIndex * _waveSpread) * _waveAmplitude * k * settle;
                }

                var rotation = Quaternion.Euler(0f, 0f, angle);
                var offset = new Vector3(0f, lift * height, 0f);
                for (var c = 0; c < 4; c++)
                    dstVerts[v + c] = centre + offset + rotation * ((srcVerts[v + c] - centre) * Mathf.Max(0f, scale));

                // Colors: the text's own colors, faded, with the shine band added over them.
                var shine = ShineAmount(now, visibleIndex);
                for (var c = 0; c < 4; c++)
                {
                    var src = srcColors[v + c];
                    var col = shine > 0f ? Color32.Lerp(src, _shineColor, shine) : src;
                    col.a = (byte)(src.a * alpha);
                    dstColors[v + c] = col;
                }

                visibleIndex++;
            }

            if (_phase == Phase.In && allDone) _phase = Phase.Hold;

            _text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);

            if (_phase == Phase.Out && allDone)
            {
                var done = _onDone;
                _onDone = null;
                Stop();
                done?.Invoke();
            }
        }

        // 0-0.75: how much the shine band covers letter number <paramref name="index"/> right now.
        private float ShineAmount(float now, int index)
        {
            if (_shineStart < 0f || now < _shineStart) return 0f;
            var p = (now - _shineStart) / _shineSeconds;
            if (p > 1f) { _shineStart = -1f; return 0f; }
            var letters = Mathf.Max(1, _sourceCount);
            var bandCentre = Mathf.Lerp(-ShineWidth, letters + ShineWidth, p);
            var d = Mathf.Abs(index - bandCentre) / ShineWidth;
            return d >= 1f ? 0f : (1f - d * d) * 0.75f;
        }

        private static float EaseOutCubic(float t) { t = 1f - t; return 1f - t * t * t; }
        private static float EaseInQuad(float t) => t * t;

        private static float EaseOutBack(float t, float s)
        {
            t -= 1f;
            return t * t * ((s + 1f) * t + s) + 1f;
        }

        private static float EaseInBack(float t)
        {
            const float s = 1.70158f;
            return t * t * ((s + 1f) * t - s);
        }
    }
}
