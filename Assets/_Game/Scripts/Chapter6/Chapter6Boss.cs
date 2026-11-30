using System;
using System.Collections;
using UnityEngine;

namespace ElGato
{
    // Entrega 5: the central AI fight in three phases (see BossFight).
    public partial class Chapter6Director
    {
        IEnumerator PhaseIntro(int phase)
        {
            string[] titles = { "FASE 1/3: DESVIE", "FASE 2/3: JANELAS DE CÓDIGO", "FASE 3/3: A NOVA REGRA" };
            string[] goals =
            {
                "Sobreviva aos ataques: PULE os lasers, saia das marcas vermelhas",
                "Desvie e, quando o terminal abrir, hackeie (2 códigos)",
                _kind ? "O BIP te protege: chegue ao último terminal e reescreva a regra" : "Sem escudo, sem segunda chance: o último código",
            };
            Toast(titles[phase], phase == 2 ? Palette.Warn : Palette.Glow, 2f);
            // Each phase can have its own core art (Resources/Regions/Room_Core_F2 and _F3, same layout as the core).
            // Phase 3's half-restored room only fits the friendly route; on the hard route the damaged room stays.
            int artPhase = phase == 2 && !_kind ? 1 : phase;
            var phaseArt = artPhase == 0 ? coreArt : Resources.Load<Sprite>($"Regions/Room_Core_F{artPhase + 1}");
            _faceCalm = phase == 2 && _kind; // the face glow turns cyan while the new rule is written
            if (phaseArt != null && _bg != null && _bg.sprite != phaseArt)
            {
                Sfx.Play("buzz", 0.35f);
                _bg.sprite = phaseArt;
            }
            Objective(goals[phase]);
            Sfx.Play("chime", 0.45f);
            if (phase == 1) yield return Say(_bossTalk, _kind ? "Firewall exposto? Impossível." : "Ok. Você sabe pular. Agora pense.");
            if (phase == 2)
            {
                if (_kind)
                {
                    // BIP turns hero for the finale.
                    if (_bip != null && bipHero != null) SetSpriteHeight(_bip, bipHero, 1.8f);
                    yield return Say(_bipTalk, "Modo herói ativado! Nenhum ataque passa por mim. Vai!");
                }
                else yield return Say(_bossTalk, "Última chance, gatinho. Eu lembro de cada grito.");
            }
            yield return Wait(0.3f);
        }

        // Phase 1: patterns only. More attacks, faster warnings as it goes; no terminal.
        IEnumerator DodgePhase(Action<bool> result)
        {
            bool shieldReady = _kind;
            int[] pattern = { 0, 1, 0, 0, 1, 1, 0 }; // 0 = cable slam, 1 = laser
            for (int a = 0; a < pattern.Length; a++)
            {
                float pace = a / (float)(pattern.Length - 1); // 0 -> 1 inside the phase
                yield return pattern[a] == 1
                    ? Laser(Mathf.RoundToInt(pace * 2f), () => shieldReady, () => shieldReady = false)
                    : Slam(Mathf.RoundToInt(pace * 2f), () => shieldReady, () => shieldReady = false);
                if (_hearts <= 0) { result(true); yield break; }
            }
            _bossHp--;
            UpdateBossBar();
            yield return BossHurt();
            result(false);
        }

        // Phase 2: attacks, then a window with a terminal; two codes.
        IEnumerator LogicPhase(Action<bool> result)
        {
            for (int code = 0; code < 2; code++)
            {
                bool shieldReady = _kind;
                for (int a = 0; a < 3; a++)
                {
                    yield return (a + code) % 2 == 1
                        ? Laser(1 + code, () => shieldReady, () => shieldReady = false)
                        : Slam(1 + code, () => shieldReady, () => shieldReady = false);
                    if (_hearts <= 0) { result(true); yield break; }
                }
                bool? ok = null;
                yield return TerminalWindow(TerminalQuiz.Boss[code], r => ok = r);
                if (ok == true)
                {
                    _bossHp--;
                    UpdateBossBar();
                    yield return BossHurt();
                }
                else
                {
                    Damage();
                    if (_hearts <= 0) { result(true); yield break; }
                    code--; // retry this code after another round of attacks
                }
            }
            result(false);
        }

        // Phase 3: decided by the bond with BIP.
        IEnumerator FinalPhase(Action<bool> result)
        {
            int attacks = _kind ? 3 : 5;
            for (int a = 0; a < attacks; a++)
            {
                bool shieldReady = _kind; // the hero BIP blocks every single hit
                yield return a % 2 == 0
                    ? Slam(2, () => shieldReady, () => shieldReady = false)
                    : Laser(2, () => shieldReady, () => shieldReady = false);
                if (_hearts <= 0) { result(true); yield break; }
            }
            while (true)
            {
                bool? ok = null;
                yield return TerminalWindow(TerminalQuiz.Boss[2], r => ok = r);
                if (ok == true) break;
                Damage();
                if (_hearts <= 0) { result(true); yield break; }
                if (_kind) _bipTalk.Say("Quase! Lê de novo: que regra deixa a gente em paz?", 2.4f);
            }
            _bossHp--;
            UpdateBossBar();
            yield return BossHurt();
            result(false);
        }

        // A terminal appears away from the cat; the attacks pause while the code is open (Hack pauses the guards/boss).
        IEnumerator TerminalWindow(TerminalQuiz.Item item, Action<bool> done)
        {
            float tx = Mathf.Abs(_cat.transform.position.x - Img(500, 0).x) > 4f ? 500f : 1200f;
            bool? r = null;
            var term = AddSpot("Terminal", tx, 1.6f, "Hackear!", 0.8f, () => StartCoroutine(Hack(item, x => r = x)), Palette.Glow);
            BuildTerminal(term.transform);
            term.glowAlpha = 0.6f;
            Objective("TERMINAL ABERTO! Corra até ele e hackeie (E)");
            Sfx.Play("open", 0.5f);
            if (_kind) _bipTalk.Say("Terminal liberado! Vai, vai!", 2f);
            while (!r.HasValue) yield return null;
            if (r.Value) { TerminalOn(term.transform); yield return Wait(0.5f); }
            _spots.Remove(term);
            Destroy(term.gameObject);
            done(r.Value);
        }
    }
}
