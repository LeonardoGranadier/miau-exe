using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ElGato.Tests
{
    // Game rules that must never break: content data, economy (no softlock), energy, progress and saves.
    // PlayerPrefs used by the game are backed up before each test and restored after, so tests never touch your save.
    public class GameLogicTests
    {
        static readonly string[] Keys =
        {
            "ElGato.Chapter", "ElGato.Unlocked", "ElGato.Difficulty", "ElGato.Chapter3", "ElGato.Checkpoint",
            "ElGato.Endings", "ElGato.BipKind", "ElGato.BipSecret", "ElGato.SfxVolume", "ElGato.MusicVolume", "ElGato.Missions", "ElGato.TextSize", "ElGato.ReduceFx", "ElGato.CodeZoom", "ElGato.EndlessBest", "ElGato.EndlessBestScore", "ElGato.DevMode",
            "ElGato.Freelance", "ElGato.FreelanceBestRank", "ElGato.FreelanceBestEarned", "ElGato.FreelanceBestDay",
            "ElGato.OutfitOwned", "ElGato.OutfitWorn", "ElGato.TypeFixes",
            "ElGato.TowerBest", "ElGato.ArenaBestTime", "ElGato.ArenaWins",
            "ElGato.LiveBestSubs", "ElGato.LiveBestLives", "ElGato.SeniorFinished",
            "ElGato.Found", "ElGato.DailyDone", "ElGato.DailyStreak", "ElGato.DailyBest", "ElGato.DailyCount",
        };

        readonly Dictionary<string, string> _backup = new Dictionary<string, string>();

        [SetUp]
        public void Backup()
        {
            _backup.Clear();
            foreach (var k in Keys)
            {
                if (!PlayerPrefs.HasKey(k)) continue;
                // Every key is either a string, an int or a float; store all three readings and the type that matches.
                var str = PlayerPrefs.GetString(k, "\u0001");
                if (str != "\u0001") _backup[k] = "s" + str;
                else if (PlayerPrefs.GetInt(k, int.MinValue) != int.MinValue) _backup[k] = "i" + PlayerPrefs.GetInt(k);
                else _backup[k] = "f" + PlayerPrefs.GetFloat(k).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            foreach (var k in Keys) PlayerPrefs.DeleteKey(k);
            Progress.Load();
            MissionLog.Load();
            Wardrobe.Reload();
            Collectibles.Reload();
            Daily.Active = false;
            Daily.Now = () => System.DateTime.Now;
        }

        [TearDown]
        public void Restore()
        {
            FreelanceCareer.Active = false;
            foreach (var k in Keys) PlayerPrefs.DeleteKey(k);
            foreach (var kv in _backup)
            {
                var v = kv.Value.Substring(1);
                switch (kv.Value[0])
                {
                    case 's': PlayerPrefs.SetString(kv.Key, v); break;
                    case 'i': PlayerPrefs.SetInt(kv.Key, int.Parse(v)); break;
                    default: PlayerPrefs.SetFloat(kv.Key, float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)); break;
                }
            }
            PlayerPrefs.Save();
            Progress.Load();
            MissionLog.Load();
            Wardrobe.Reload();
            Collectibles.Reload();
            Daily.Active = false;
            Daily.Now = () => System.DateTime.Now;
        }

        // ---------------- Content ----------------

        [Test]
        public void Freelas_AreWellFormed()
        {
            var ids = new HashSet<string>();
            foreach (var p in GameData.Puzzles)
            {
                Assert.IsTrue(ids.Add(p.Id), $"id repetido: {p.Id}");
                Assert.AreEqual(3, p.Fixes.Length, $"{p.Id}: precisa de 3 correções");
                Assert.That(p.BugLine, Is.InRange(0, p.Lines.Length - 1), $"{p.Id}: linha do bug fora do código");
                Assert.IsFalse(string.IsNullOrWhiteSpace(CodeAnswer.Original(p)), $"{p.Id}: a linha do bug está vazia");
                Assert.That(p.Tier, Is.InRange(0, GameData.TierNames.Length - 1), $"{p.Id}: nível inválido");
                Assert.Greater(p.Reward, 0);
                Assert.Greater(p.Energy, 0);
                Assert.LessOrEqual(p.Energy, Progress.MaxEnergy, $"{p.Id}: custa mais energia do que existe");
                Assert.IsNotEmpty(p.Explanation);
                Assert.AreEqual(p.Fixes.Length, p.Fixes.Distinct().Count(), $"{p.Id}: correções repetidas");
            }
        }

        [Test]
        public void Challenges_EachKindIsPlayableAndUnambiguous()
        {
            var kinds = new HashSet<PuzzleKind>();
            foreach (var p in GameData.Puzzles)
            {
                kinds.Add(p.Kind);
                switch (p.Kind)
                {
                    case PuzzleKind.OrderLines:
                        Assert.GreaterOrEqual(p.Lines.Length, 3, p.Id);
                        Assert.IsFalse(p.Lines.Any(l => string.IsNullOrWhiteSpace(l)), $"{p.Id}: linha vazia não dá para ordenar");
                        Assert.AreEqual(p.Lines.Length, p.Lines.Distinct().Count(), $"{p.Id}: linhas repetidas deixam a ordem ambígua");
                        break;
                    case PuzzleKind.CompleteLine:
                        StringAssert.Contains("____", CodeAnswer.Original(p), $"{p.Id}: a linha a completar precisa do ____");
                        Assert.IsFalse(p.Fixes.Any(f => f.Contains("____")), p.Id);
                        break;
                    case PuzzleKind.PassTests:
                        Assert.IsNotNull(p.Tests, p.Id);
                        Assert.GreaterOrEqual(p.Tests.Length, 2, $"{p.Id}: pelo menos 2 testes");
                        break;
                    case PuzzleKind.WriteCode:
                        Assert.IsNotNull(p.Tests, p.Id);
                        Assert.IsTrue(CodeEval.HasCases(p), $"{p.Id}: escrever função sempre roda os testes");
                        Assert.GreaterOrEqual(p.BodyLines, 1, p.Id);
                        Assert.IsTrue(p.Fixes[0].Contains("\n"), $"{p.Id}: a resposta certa tem várias linhas");
                        break;
                    case PuzzleKind.Review:
                        Assert.IsNotNull(p.Issues, p.Id);
                        Assert.GreaterOrEqual(p.Issues.Length, 2, $"{p.Id}: uma revisão tem pelo menos 2 problemas");
                        Assert.IsFalse(CodeAnswer.Typeable(p), $"{p.Id}: revisão não é digitada");
                        Assert.AreEqual(p.Issues.Length, p.Issues.Select(i => i.Line).Distinct().Count(), $"{p.Id}: dois problemas na mesma linha");
                        foreach (var issue in p.Issues)
                        {
                            Assert.That(issue.Line, Is.InRange(0, p.Lines.Length - 1), $"{p.Id}: problema fora do código");
                            Assert.IsFalse(string.IsNullOrWhiteSpace(p.Lines[issue.Line]), $"{p.Id}: linha vazia não dá para marcar");
                            Assert.IsNotEmpty(issue.Tag, p.Id);
                            Assert.AreEqual(3, issue.Comments.Length, $"{p.Id}: 3 comentários por problema");
                            Assert.AreEqual(3, issue.Comments.Distinct().Count(), $"{p.Id}: comentários repetidos");
                        }
                        Assert.Less(p.Issues.Length, p.Lines.Count(l => l.Trim().Length > 0), $"{p.Id}: precisa ter linhas sem problema também");
                        break;
                    case PuzzleKind.Refactor:
                        Assert.IsTrue(p.Fixes.All(f => f.Contains("\n")), $"{p.Id}: cada versão tem mais de uma linha");
                        Assert.Less(p.Fixes[0].Split('\n').Length, p.Lines.Length, $"{p.Id}: a versão certa é mais curta");
                        break;
                }
            }
            foreach (PuzzleKind k in System.Enum.GetValues(typeof(PuzzleKind)))
                Assert.IsTrue(kinds.Contains(k), $"existe pelo menos um desafio do tipo {k}");
            for (int t = 0; t < GameData.TierNames.Length; t++)
                Assert.GreaterOrEqual(GameData.Puzzles.Count(p => p.Tier == t), 4, $"nível {GameData.TierNames[t]} tem freelas suficientes");
        }

        [Test]
        public void Lessons_HaveQuizzesWithThreeOptions()
        {
            foreach (var l in GameData.Lessons)
            {
                Assert.IsNotEmpty(l.Quiz, l.Title);
                foreach (var q in l.Quiz)
                {
                    Assert.AreEqual(3, q.Options.Length, $"{l.Title}: {q.Text}");
                    Assert.AreEqual(3, q.Options.Distinct().Count(), $"{l.Title}: opções repetidas");
                }
            }
        }

        [Test]
        public void Terminals_HaveThreeDistinctAnswers()
        {
            var all = new List<TerminalQuiz.Item> { TerminalQuiz.Keypad, TerminalQuiz.Floor1, TerminalQuiz.Floor2 };
            all.AddRange(TerminalQuiz.Boss);
            Assert.AreEqual(3, TerminalQuiz.Boss.Length, "o chefão tem 3 terminais");
            foreach (var t in all)
            {
                Assert.AreEqual(3, t.Options.Length, t.Title);
                Assert.AreEqual(3, t.Options.Distinct().Count(), t.Title);
                Assert.IsNotEmpty(t.Lines, t.Title);
            }
        }

        [Test]
        public void JobBoard_ReactionsNeverRunOut()
        {
            for (int i = 0; i < 50; i++) Assert.IsNotEmpty(JobBoard.Reaction(i));
            int idx = 0;
            for (int i = 0; i < 40; i++) Assert.IsNotNull(JobBoard.NextJob(ref idx));
        }

        // ---------------- Economy and progression ----------------

        [Test]
        public void Tier_ThresholdsMatchLessons()
        {
            Assert.AreEqual(0, GameData.TierFor(0));
            Assert.AreEqual(0, GameData.TierFor(1));
            Assert.AreEqual(1, GameData.TierFor(2));
            Assert.AreEqual(2, GameData.TierFor(4));
            Assert.AreEqual(3, GameData.TierFor(7));
            Assert.AreEqual(GameData.TierNames.Length - 1, GameData.TierFor(GameData.Lessons.Length));
            Assert.AreEqual(GameData.TierNames.Length, GameData.LessonsForTier.Length, "um limite por nível");
            for (int t = 0; t < GameData.TierNames.Length; t++)
                Assert.IsTrue(GameData.Puzzles.Any(q => q.Tier == t), $"o nível {GameData.TierNames[t]} tem pelo menos um freela");
            Assert.GreaterOrEqual(GameData.Lessons.Length, GameData.LessonsForTier.Last(), "dá para chegar ao último nível");
        }

        [Test]
        public void Economy_WorstCaseStillBuysEveryPart()
        {
            // Every job finished with many mistakes, one light bill paid: the parts must still be affordable.
            int start = new Progress.Data().money;
            int worstIncome = GameData.Puzzles.Sum(p => ComputerUI.Pay(p, 20));
            int parts = GameData.Parts.Sum(p => p.Price);
            Assert.GreaterOrEqual(start + worstIncome - GameTuning.LightBill, parts,
                $"pior caso: R$ {start + worstIncome - GameTuning.LightBill} para R$ {parts} em peças");
        }

        [Test]
        public void Economy_PayNeverDropsBelowFloorAndRoundsToFive()
        {
            foreach (var p in GameData.Puzzles)
            {
                for (int m = 0; m < 10; m++)
                {
                    int pay = ComputerUI.Pay(p, m);
                    Assert.AreEqual(0, pay % 5, $"{p.Id} com {m} erros");
                    Assert.GreaterOrEqual(pay, Mathf.RoundToInt(p.Reward * GameTuning.FreelaMinPay) - 5);
                    Assert.LessOrEqual(pay, p.Reward);
                    if (m > 0) Assert.LessOrEqual(pay, ComputerUI.Pay(p, m - 1), "mais erros nunca pagam mais");
                }
            }
        }

        [Test]
        public void Progress_MoneyAndEnergyRules()
        {
            Progress.ResetAll();
            var d = Progress.D;
            Assert.AreEqual(1, d.day);
            Assert.IsFalse(Progress.Spend(d.money + 1), "não gasta o que não tem");
            int before = d.money;
            Progress.AddMoney(100);
            Assert.IsTrue(Progress.Spend(50));
            Assert.AreEqual(before + 50, d.money);

            Assert.IsTrue(Progress.UseEnergy(30));
            Assert.AreEqual(Progress.MaxEnergy - 30, d.energy);
            Assert.IsFalse(Progress.UseEnergy(Progress.MaxEnergy), "não usa energia que não tem");
            Progress.GainEnergy(500);
            Assert.AreEqual(Progress.MaxEnergy, d.energy, "energia nunca passa do máximo");

            Progress.UseEnergy(80);
            d.energyDrinkToday = true;
            Progress.NextDay();
            Assert.AreEqual(2, d.day);
            Assert.AreEqual(Progress.MaxEnergy, d.energy, "dormir recupera tudo");
            Assert.IsFalse(d.energyDrinkToday, "energético libera de novo no dia seguinte");
        }

        [Test]
        public void Progress_SameRewardIsNeverCountedTwice()
        {
            Progress.ResetAll();
            Progress.Mark(Progress.D.puzzles, "padaria");
            Progress.Mark(Progress.D.puzzles, "padaria");
            Progress.Mark(Progress.D.parts, "ram");
            Progress.Mark(Progress.D.parts, "ram");
            Assert.AreEqual(1, Progress.D.puzzles.Count);
            Assert.AreEqual(1, Progress.D.parts.Count);
        }

        [Test]
        public void Progress_SurvivesSaveAndLoad()
        {
            Progress.ResetAll();
            Progress.AddMoney(321);
            Progress.Mark(Progress.D.lessons, GameData.Lessons[0].Title);
            Progress.Mark(Progress.D.parts, "gpu");
            Progress.NextDay();
            int money = Progress.D.money;

            Progress.Load();
            Assert.AreEqual(money, Progress.D.money);
            Assert.AreEqual(2, Progress.D.day);
            CollectionAssert.Contains(Progress.D.lessons, GameData.Lessons[0].Title);
            CollectionAssert.Contains(Progress.D.parts, "gpu");
            Assert.IsFalse(Progress.HasAllParts);
        }

        [Test]
        public void Career_SetupStagesAndMissionsAreWellFormed()
        {
            Assert.AreEqual(GameData.Setup.Length, GameData.Setup.Select(i => i.Id).Distinct().Count());
            foreach (var i in GameData.Setup) Assert.Greater(i.Price, 0, i.Id);
            Assert.Greater(GameData.FollowersPerSetupItem, 0);

            Assert.AreEqual(GameData.Stages.Length, GameData.Stages.Select(i => i.Id).Distinct().Count());
            foreach (var st in GameData.Stages)
            {
                Assert.That(st.MinTier, Is.InRange(0, GameData.TierNames.Length - 1), st.Id);
                Assert.AreEqual(3, st.Quiz.Options.Length, st.Id);
                Assert.AreEqual(3, st.Quiz.Options.Distinct().Count(), st.Id);
            }

            foreach (var m in GameData.Missions)
            {
                Assert.AreEqual(3, m.Puzzle.Fixes.Length, m.Id);
                Assert.That(m.Puzzle.BugLine, Is.InRange(0, m.Puzzle.Lines.Length - 1), m.Id);
                Assert.IsFalse(GameData.Puzzles.Any(p => p.Id == m.Puzzle.Id), $"{m.Id}: missão não conta como freela");
                Assert.IsNotEmpty(m.Pitch);
                Assert.IsNotEmpty(m.Thanks);
            }
        }

        [Test]
        public void Career_UrgentPaysMoreAndReputationIsClamped()
        {
            foreach (var p in GameData.Puzzles)
                for (int m = 0; m < 5; m++)
                    Assert.GreaterOrEqual(ComputerUI.FinalPay(p, m, true), ComputerUI.FinalPay(p, m, false), p.Id);

            Progress.ResetAll();
            Progress.AddReputation(99f);
            Assert.AreEqual(Progress.MaxReputation, Progress.D.reputation);
            Progress.AddReputation(-99f);
            Assert.AreEqual(0f, Progress.D.reputation);

            Progress.D.partsDiscount = true;
            foreach (var part in GameData.Parts)
            {
                Assert.Less(Progress.PartPrice(part), part.Price, part.Id);
                Assert.AreEqual(0, Progress.PartPrice(part) % 10, part.Id);
            }
            Progress.D.partsDiscount = false;

            var urgent = Progress.UrgentToday();
            Assert.IsNotNull(urgent, "sempre há um urgente no começo");
            Assert.AreSame(urgent, Progress.UrgentToday(), "o urgente não muda no mesmo dia");
            Assert.LessOrEqual(urgent.Tier, Progress.Tier);
            Progress.Mark(Progress.D.puzzles, urgent.Id);
            Assert.IsNull(Progress.UrgentToday(), "feito o urgente, ele some até amanhã");
        }

        [Test]
        public void Career_OldSaveWithoutNewFieldsStillLoads()
        {
            PlayerPrefs.SetString("ElGato.Chapter3", "{\"day\":4,\"money\":120,\"energy\":50,\"lessons\":[\"a\"],\"puzzles\":[],\"parts\":[\"ram\"]}");
            Progress.Load();
            Assert.AreEqual(4, Progress.D.day);
            Assert.AreEqual(120, Progress.D.money);
            Assert.IsNotNull(Progress.D.setup);
            Assert.IsNotNull(Progress.D.missions);
            Assert.IsNotNull(Progress.D.gameStages);
            Assert.AreEqual(0f, Progress.D.reputation);
        }

        // ---------------- Side missions ----------------

        [Test]
        public void Missions_CatalogHasThirteenUniqueMissions()
        {
            Assert.AreEqual(13, MissionLog.All.Length);
            Assert.AreEqual(13, MissionLog.All.Select(m => m.Id).Distinct().Count());
            foreach (var m in MissionLog.All)
            {
                Assert.That(m.Chapter, Is.InRange(1, GameSave.ChapterCount), m.Id);
                Assert.IsNotEmpty(m.Title, m.Id);
                Assert.IsNotEmpty(m.Objective, m.Id);
                Assert.IsNotEmpty(m.Reward, m.Id);
            }
        }

        [Test]
        public void Missions_StatesMoveForwardAndRewardOnlyOnce()
        {
            const string id = "mae_primeira_ligacao";
            Assert.AreEqual(MissionState.Locked, MissionLog.State(id));
            MissionLog.Unlock(id);
            Assert.AreEqual(MissionState.Available, MissionLog.State(id));
            Assert.IsTrue(MissionLog.Start(id));
            Assert.AreEqual(MissionState.Active, MissionLog.State(id));
            MissionLog.Unlock(id);
            Assert.AreEqual(MissionState.Active, MissionLog.State(id), "unlock nunca volta uma missão para trás");
            Assert.IsTrue(MissionLog.Complete(id, "pausa"), "primeira conclusão dá recompensa");
            Assert.IsFalse(MissionLog.Complete(id, "medo"), "repetir não dá recompensa de novo");
            Assert.AreEqual("pausa", MissionLog.Choice(id), "a escolha original fica salva");
            Assert.IsFalse(MissionLog.Dismiss(id), "missão concluída não pode ser dispensada");
            Assert.IsFalse(MissionLog.Start(id));
        }

        [Test]
        public void Missions_DismissedAndChoicesSurviveReloadAndNewGameClears()
        {
            MissionLog.Unlock("pip_commit");
            Assert.IsTrue(MissionLog.Dismiss("pip_commit"));
            MissionLog.Complete("rh_curriculo", "honesto");
            MissionLog.AddFriendship(MissionLog.Renata, 1);
            MissionLog.AddFriendship(MissionLog.Renata, 99);
            Assert.IsTrue(MissionLog.Claim("bonus"));
            Assert.IsFalse(MissionLog.Claim("bonus"), "bônus guardado só vale uma vez");

            MissionLog.Load();
            Assert.AreEqual(MissionState.Dismissed, MissionLog.State("pip_commit"));
            Assert.IsFalse(MissionLog.IsOpen("pip_commit"));
            Assert.AreEqual("honesto", MissionLog.Choice("rh_curriculo"));
            Assert.AreEqual(5, MissionLog.Friendship(MissionLog.Renata), "amizade tem teto");
            Assert.IsFalse(MissionLog.Claim("bonus"));

            MissionLog.ResetAll();
            Assert.AreEqual(MissionState.Locked, MissionLog.State("rh_curriculo"));
            Assert.AreEqual(0, MissionLog.Friendship(MissionLog.Renata));
        }

        [Test]
        public void Live_SecretRouteIsReachableAndNewGameClearsIt()
        {
            // 8 requests to BIP in chapter 4; repeating on all of them must stay below the evil threshold,
            // and the secret needs fewer repeats than there are requests.
            const int requests = 8;
            Assert.LessOrEqual(GameTuning.BipSecretRepeats, requests);
            Assert.Less(GameTuning.AngerPerRepeat * GameTuning.BipSecretRepeats, GameTuning.BipEvilThreshold,
                "o mínimo de repetições do final secreto não deixa o BIP mau no caminho");
            Assert.GreaterOrEqual(GameTuning.AngerPerYell * 2f, GameTuning.BipEvilThreshold, "dois gritos já levam ao final ruim");
            PlayerPrefs.SetInt(Chapter4Director.BipSecretKey, 1);
            Assert.AreEqual(31, Achievements.All.Length);
            Assert.AreEqual(31, Achievements.All.Select(a => a.Title).Distinct().Count());
        }

        [Test]
        public void Options_TextSizeCyclesAndEffectsToggle()
        {
            Assert.AreEqual(0, GameSave.TextSize);
            Assert.AreEqual(1f, GameSave.TextScale);
            GameSave.TextSize += 1; Assert.AreEqual(1.2f, GameSave.TextScale);
            GameSave.TextSize += 1; Assert.AreEqual(1.4f, GameSave.TextScale);
            GameSave.TextSize += 1; Assert.AreEqual(0, GameSave.TextSize, "volta ao normal depois do enorme");
            GameSave.TextSize -= 1; Assert.AreEqual(2, GameSave.TextSize, "e para trás também dá a volta");
            Assert.IsFalse(GameSave.ReduceEffects);
            GameSave.ReduceEffects = true;
            Assert.IsTrue(GameSave.ReduceEffects);
        }

        [Test]
        public void Endless_LockedUntilChapter5AndNeverTouchesTheCampaign()
        {
            Assert.IsFalse(Chapter5Director.EndlessUnlocked, "save novo: corrida infinita bloqueada");
            GameSave.CompleteChapter(5);
            Assert.IsTrue(Chapter5Director.EndlessUnlocked);
            Assert.AreEqual(0, Chapter5Director.BestDistance, "recorde começa em zero");
            PlayerPrefs.SetInt(Chapter5Director.EndlessBestKey, 1234);
            Assert.IsTrue(Achievements.All.First(a => a.Title == "Corredor infinito").Unlocked());
            Assert.AreEqual(6, GameSave.CurrentChapter, "a corrida infinita não mexe no capítulo da campanha");
        }

        // ---------------- Saves and checkpoints ----------------

        [Test]
        public void Chapters_UnlockInOrderAndNeverLock()
        {
            Assert.AreEqual(1, GameSave.Unlocked);
            GameSave.EnterChapter(3);
            Assert.AreEqual(3, GameSave.CurrentChapter);
            Assert.AreEqual(3, GameSave.Unlocked);
            GameSave.EnterChapter(1);
            Assert.AreEqual(3, GameSave.Unlocked, "voltar a um capítulo antigo não tranca os outros");
            GameSave.CompleteChapter(5);
            Assert.AreEqual(6, GameSave.Unlocked);
            Assert.AreEqual(6, GameSave.CurrentChapter);
            GameSave.CompleteChapter(6);
            Assert.AreEqual(6, GameSave.Unlocked);
        }

        [Test]
        public void Checkpoint_RoundTripAndClearedWhenChapterEnds()
        {
            GameSave.EnterChapter(5);
            GameSave.SaveCheckpoint(new Checkpoint { chapter = 5, stage = 2, f0 = 680f, i0 = 42, label = "680 m" });
            var cp = GameSave.PeekCheckpoint();
            Assert.IsNotNull(cp);
            Assert.AreEqual(2, cp.stage);
            Assert.AreEqual(680f, cp.f0);
            Assert.AreEqual(42, cp.i0);

            Assert.IsNull(GameSave.TakeResume(5), "sem \"Continuar\", o capítulo começa do início");

            GameSave.CompleteChapter(5);
            Assert.IsNull(GameSave.PeekCheckpoint(), "terminar o capítulo apaga o checkpoint");
        }

        [Test]
        public void Checkpoint_FromAnotherChapterIsIgnored()
        {
            GameSave.EnterChapter(4);
            GameSave.SaveCheckpoint(new Checkpoint { chapter = 4, stage = 3, label = "Live 3" });
            GameSave.EnterChapter(5);
            Assert.IsNull(GameSave.PeekCheckpoint(), "o checkpoint do Cap. 4 não vale no Cap. 5");
        }

        [Test]
        public void Endings_AreRememberedTogether()
        {
            GameSave.MarkEnding(GameSave.Ending.Ch4Kind);
            GameSave.MarkEnding(GameSave.Ending.FinalEvil);
            GameSave.MarkEnding(GameSave.Ending.Ch4Kind);
            var seen = GameSave.EndingsSeen;
            Assert.IsTrue((seen & GameSave.Ending.Ch4Kind) != 0);
            Assert.IsTrue((seen & GameSave.Ending.FinalEvil) != 0);
            Assert.IsTrue((seen & GameSave.Ending.FinalKind) == 0);
        }

        [Test]
        public void Difficulty_PicksTheRightValue()
        {
            GameSave.Difficulty = Difficulty.Easy;
            Assert.AreEqual(5, GameTuning.RunHearts);
            GameSave.Difficulty = Difficulty.Normal;
            Assert.AreEqual(3, GameTuning.RunHearts);
            GameSave.Difficulty = Difficulty.Hard;
            Assert.AreEqual(2, GameTuning.RunHearts);
            Assert.Greater(GameTuning.GuardVision, 3f);
        }

        [Test]
        public void Career_HasItsOwnSave_AndNeverTouchesTheCampaign()
        {
            Progress.D.money = 777;
            Progress.Save();
            FreelanceCareer.Active = true;
            Assert.AreEqual(new Progress.Data().money, Progress.D.money, "a carreira começa do zero");
            Progress.AddMoney(1000);
            FreelanceCareer.Active = false;
            Assert.AreEqual(777, Progress.D.money, "a campanha continua igual");
            GameSave.ClearModes();
            Assert.IsFalse(FreelanceCareer.Active);
        }

        [Test]
        public void Career_RankPayAndRent()
        {
            Assert.AreEqual(0, FreelanceCareer.RankFor(0));
            Assert.AreEqual(1, FreelanceCareer.RankFor(1500));
            Assert.AreEqual(FreelanceCareer.Ranks.Length - 1, FreelanceCareer.RankFor(999999));
            Assert.Greater(FreelanceCareer.PayMultiplier(1, 0), FreelanceCareer.PayMultiplier(0, 0));
            Assert.Greater(FreelanceCareer.PayMultiplier(0, 2), FreelanceCareer.PayMultiplier(0, 1), "cada peça paga mais");
            Assert.IsFalse(FreelanceCareer.RentDay(1));
            Assert.IsTrue(FreelanceCareer.RentDay(FreelanceCareer.RentEvery));
            Assert.Greater(FreelanceCareer.RentFor(2), FreelanceCareer.RentFor(0));

            FreelanceCareer.Active = true;
            bool up = FreelanceCareer.AddEarned(FreelanceCareer.RankEarned[1]);
            Assert.IsTrue(up, "subiu para Pleno");
            Assert.AreEqual(1, FreelanceCareer.BestRank);
            Progress.Mark(Progress.D.puzzles, GameData.Puzzles[0].Id);
            Progress.NextDay();
            Assert.AreEqual(0, Progress.D.puzzles.Count, "os clientes voltam no dia seguinte");
            Assert.AreEqual(2, FreelanceCareer.BestDay);
        }

        [Test]
        public void Career_UnlocksAfterAnyFinalEnding()
        {
            Assert.IsFalse(FreelanceCareer.Unlocked);
            GameSave.MarkEnding(GameSave.Ending.Ch4Kind);
            Assert.IsFalse(FreelanceCareer.Unlocked);
            GameSave.MarkEnding(GameSave.Ending.FinalSecret);
            Assert.IsTrue(FreelanceCareer.Unlocked);
        }

        [Test]
        public void Wardrobe_EarnedPiecesStayAndOnlyOwnedCanBeWorn()
        {
            Assert.AreEqual(21, Wardrobe.All.Length);
            foreach (var it in Wardrobe.All)
            {
                Assert.IsTrue(Wardrobe.Fits.ContainsKey(it.Id), it.Id + " sem encaixe");
                Assert.IsNotNull(Wardrobe.Art(it.Id), it.Id + " sem arte");
            }
            Wardrobe.Refresh();
            Assert.IsTrue(Wardrobe.Owns("Head_Cap"), "o boné já vem com você");
            Assert.IsFalse(Wardrobe.Owns("Head_Beanie"));
            Assert.IsFalse(Wardrobe.Wear("Head_Beanie"), "não veste o que não tem");

            PlayerPrefs.SetInt("ElGato.Unlocked", 2);
            var fresh = Wardrobe.Refresh();
            Assert.IsTrue(fresh.Exists(i => i.Id == "Head_Beanie"));
            int v = Wardrobe.Version;
            Assert.IsTrue(Wardrobe.Wear("Head_Beanie"));
            Assert.Greater(Wardrobe.Version, v, "quem desenha a roupa fica sabendo");
            Assert.IsTrue(Wardrobe.Wear("Head_Cap"));
            Assert.AreEqual("Head_Cap", Wardrobe.Worn(Wardrobe.Slot.Head), "uma peça por lugar");

            PlayerPrefs.SetInt("ElGato.Unlocked", 1); // a new game does not take the beanie away
            Wardrobe.Reload();
            Assert.IsTrue(Wardrobe.Owns("Head_Beanie"));
            Assert.AreEqual("Head_Cap", Wardrobe.Worn(Wardrobe.Slot.Head), "a roupa escolhida fica salva");
            Wardrobe.TakeOff(Wardrobe.Slot.Head);
            Assert.IsNull(Wardrobe.Worn(Wardrobe.Slot.Head));
        }

        [Test]
        public void ExtraModes_NeverTouchTheCampaign()
        {
            Assert.IsFalse(GameSave.GameFinished);
            GameSave.MarkEnding(GameSave.Ending.FinalKind);
            Assert.IsTrue(GameSave.GameFinished, "torre e arena abrem depois do final");
            Chapter6Director.CurrentMode = Chapter6Director.Mode.Tower;
            Assert.IsTrue(Chapter6Director.ExtraMode);
            GameSave.ClearModes();
            Assert.AreEqual(Chapter6Director.Mode.Campaign, Chapter6Director.CurrentMode, "voltar ao menu limpa o modo");
            Assert.AreEqual("4:05", Chapter6Director.Clock(245f));
            Assert.Greater(TerminalQuiz.Tower.Length, 8);
            foreach (var q in TerminalQuiz.Tower)
            {
                Assert.AreEqual(3, q.Options.Length, q.Title);
                Assert.AreEqual(3, new HashSet<string>(q.Options).Count, q.Title + " tem respostas repetidas");
            }
            PlayerPrefs.SetInt(Chapter6Director.TowerBestKey, 5);
            Wardrobe.Refresh();
            Assert.IsTrue(Wardrobe.Owns("Head_Bandana"), "bandana aos 5 andares");
            Assert.IsFalse(Wardrobe.Owns("Face_Mask"));
        }

        [Test]
        public void Collectibles_AreWellPlacedAndRemembered()
        {
            var ids = new HashSet<string>();
            foreach (var s in Collectibles.Spots)
            {
                Assert.IsTrue(ids.Add(s.Id), "id repetido: " + s.Id);
                Assert.IsTrue(System.IO.File.Exists("Assets/_Game/Art/" + s.Room + ".png"), "sala sem arte: " + s.Room);
                Assert.IsTrue(s.Px.x > 0 && s.Px.x < 1672 && s.Px.y > 0 && s.Px.y < 941, s.Id);
                Assert.AreEqual(s.Bug, s.Id.StartsWith("bug_"));
                if (s.Bug) Assert.Less(s.Secret, Collectibles.SecretContracts.Length);
            }
            foreach (var q in Collectibles.SecretContracts) Assert.AreEqual(3, new HashSet<string>(q.Options).Count, q.Title);
            Assert.AreEqual(18, Collectibles.FishTotal);
            Assert.AreEqual(6, Collectibles.BugTotal);
            Assert.IsTrue(Collectibles.Mark("fish_rua"));
            Assert.IsFalse(Collectibles.Mark("fish_rua"), "o mesmo peixe não conta duas vezes");
            Assert.IsTrue(Collectibles.Mark("bug_quarto"));
            Collectibles.Reload();
            Assert.AreEqual(1, Collectibles.FishFound);
            Assert.AreEqual(1, Collectibles.BugsFound);
        }

        [Test]
        public void Daily_SameDaySameGoal_AndStreakCountsConsecutiveDays()
        {
            var day = new System.DateTime(2026, 12, 1);
            Assert.AreEqual(Daily.For(day).Goal, Daily.For(day).Goal, "o desafio do dia é sempre o mesmo");
            Daily.Now = () => day;
            var c = Daily.TodayChallenge;
            Assert.IsFalse(Daily.Report(c.Kind, 99999f), "sem começar pelo menu não conta");
            Daily.Active = true;
            float good = c.Kind == Daily.Kind.Arena ? c.Target - 1 : c.Target;
            float bad = c.Kind == Daily.Kind.Arena ? c.Target + 1 : c.Target - 1;
            Assert.IsFalse(Daily.Report(c.Kind, bad), "abaixo da meta não conta");
            Assert.IsTrue(Daily.Report(c.Kind, good));
            Assert.IsFalse(Daily.Report(c.Kind, good), "uma vez por dia");
            Assert.AreEqual(1, Daily.Streak);

            Daily.Now = () => day.AddDays(1);
            Assert.AreEqual(1, Daily.Streak, "ontem feito: a sequência continua");
            var c2 = Daily.TodayChallenge;
            Assert.IsTrue(Daily.Report(c2.Kind, c2.Kind == Daily.Kind.Arena ? 1f : 99999f));
            Assert.AreEqual(2, Daily.Streak);

            Daily.Now = () => day.AddDays(5);
            Assert.AreEqual(0, Daily.Streak, "pulou dias: a sequência zera");
            Assert.AreEqual(2, Daily.BestStreak);
            GameSave.ClearModes();
            Assert.IsFalse(Daily.Active);
        }

        [Test]
        public void Senior_OnlyAfterTheEnd_AndHarderThanHard()
        {
            GameSave.Difficulty = Difficulty.Hard;
            GameSave.CycleDifficulty(1);
            Assert.AreEqual(Difficulty.Easy, GameSave.Difficulty, "sem terminar o jogo, depois do Difícil volta ao Fácil");
            PlayerPrefs.SetInt("ElGato.Difficulty", 3);
            Assert.AreEqual(Difficulty.Hard, GameSave.Difficulty, "Sênior salvo sem liberar vale como Difícil");
            Assert.AreEqual(0f, GameTuning.TerminalTime);

            GameSave.MarkEnding(GameSave.Ending.FinalKind);
            GameSave.Difficulty = Difficulty.Hard;
            float hardGuard = GameTuning.GuardSpeedScale, hardRun = GameTuning.RunSpeedScale, hardWarn = GameTuning.BossWarnScale;
            GameSave.CycleDifficulty(1);
            Assert.AreEqual(Difficulty.Senior, GameSave.Difficulty);
            Assert.AreEqual("Sênior", GameSave.DifficultyName);
            Assert.Greater(GameTuning.GuardSpeedScale, hardGuard);
            Assert.Greater(GameTuning.RunSpeedScale, hardRun);
            Assert.Less(GameTuning.BossWarnScale, hardWarn);
            Assert.Greater(GameTuning.TerminalTime, 0f, "terminais com tempo");
            Assert.AreEqual(GameSave.Pick(1, 2, 3), 3, "valores de 3 opções usam o do Difícil");

            Assert.IsFalse(GameSave.SeniorFinished);
            GameSave.MarkEnding(GameSave.Ending.FinalEvil);
            Assert.IsTrue(GameSave.SeniorFinished, "terminar no Sênior conta");
            GameSave.CycleDifficulty(1);
            Assert.AreEqual(Difficulty.Easy, GameSave.Difficulty);
        }

        [Test]
        public void EndlessLive_IsAnExtraMode()
        {
            Chapter4Director.Endless = true;
            GameSave.ClearModes();
            Assert.IsFalse(Chapter4Director.Endless, "voltar ao menu limpa o modo");
            Assert.AreEqual(0, Chapter4Director.LiveBestSubs);
            var day = new System.DateTime(2026, 12, 1);
            bool sawLive = false;
            for (int i = 0; i < 60; i++)
            {
                var c = Daily.For(day.AddDays(i));
                if (c.Kind == Daily.Kind.Live) { sawLive = true; Assert.Greater(c.Target, 0); }
            }
            Assert.IsTrue(sawLive, "o desafio diário também sorteia a live");
        }

        static IEnumerable<CodePuzzle> TypeablePuzzles() =>
            GameData.Puzzles.Concat(GameData.Missions.Select(m => m.Puzzle)).Where(CodeAnswer.Typeable);

        [Test]
        public void TypedFix_AcceptsRightAnswersAndRejectsWrongOnes()
        {
            foreach (var p in TypeablePuzzles())
            {
                Assert.IsTrue(CodeAnswer.Accepts(p, p.Fixes[0]), $"{p.Id}: a correção certa digitada é aceita");
                Assert.IsTrue(CodeAnswer.Accepts(p, "   " + p.Fixes[0].Trim() + "   "), $"{p.Id}: espaços e indentação não importam");
                for (int i = 1; i < p.Fixes.Length; i++)
                    Assert.IsFalse(CodeAnswer.Accepts(p, p.Fixes[i]), $"{p.Id}: a opção errada {i} não pode ser aceita");
                Assert.IsFalse(CodeAnswer.Accepts(p, CodeAnswer.Original(p)), $"{p.Id}: a linha com bug não pode ser aceita");
                if (p.Accept != null)
                    foreach (var a in p.Accept)
                        if (!a.Contains("\"*\"") && !a.Contains("§"))
                            Assert.IsTrue(CodeAnswer.Accepts(p, a), $"{p.Id}: alternativa aceita: {a}");
                Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(p, p.Fixes[0], CodeAnswer.Original(p)).Verdict, p.Id);
                if (p.Kind != PuzzleKind.CompleteLine)
                    Assert.AreEqual(CodeAnswer.Verdict.Unchanged, CodeAnswer.Check(p, CodeAnswer.Original(p), CodeAnswer.Original(p)).Verdict, $"{p.Id}: linha sem mudança é avisada, não punida");
            }
        }

        [Test]
        public void TypedFix_ForgivesStyleButNotMeaning()
        {
            var sobrinho = GameData.Puzzles.First(p => p.Id == "sobrinho");
            foreach (var v in new[] { "vidas--;", "vidas -= 1;", "vidas = vidas - 1;", "vidas--", "--vidas;" })
                Assert.IsTrue(CodeAnswer.Accepts(sobrinho, v), v);
            Assert.IsFalse(CodeAnswer.Accepts(sobrinho, "vidas -= 2;"));
            var vet = GameData.Puzzles.First(p => p.Id == "veterinario");
            Assert.IsTrue(CodeAnswer.Accepts(vet, "if (status === 'pago') {"), "aspas simples valem em JS");
            Assert.IsTrue(CodeAnswer.Accepts(vet, "if(status==\"pago\"){"), "== e sem espaços valem em JS");
            var idade = GameData.Puzzles.First(p => p.Id == "idade");
            Assert.IsTrue(CodeAnswer.Accepts(idade, "ano_nascimento = int(input(\"Seu ano: \"))"), "qualquer texto no input()");
            var banco = GameData.Puzzles.First(p => p.Id == "banco");
            Assert.IsTrue(CodeAnswer.Accepts(banco, "if (Math.Abs(saldo - 0.3) < 0.000001)"), "qualquer margem pequena");
            var nulo = GameData.Puzzles.First(p => p.Id == "null_sql");
            Assert.IsTrue(CodeAnswer.Accepts(nulo, "where email is null"), "SQL não liga para maiúsculas nem ;");
            Assert.AreEqual(CodeAnswer.Verdict.Syntax, CodeAnswer.Check(vet, "if (status === \"pago\" {", vet.Lines[1]).Verdict, "parêntese sem fechar é erro de sintaxe");
            Assert.AreEqual(CodeAnswer.Verdict.Empty, CodeAnswer.Check(vet, "   ", vet.Lines[1]).Verdict);
        }

        [Test]
        public void Cardume_EveryTypedJobHasAThreadFoundByItsHint()
        {
            foreach (var p in WithTwists(TypeablePuzzles())) // pedidos extras ("id+extra") too
            {
                var t = ForumData.ForPuzzle(p.Id);
                Assert.IsNotNull(t, $"{p.Id}: tem pergunta no Cardume");
                Assert.IsTrue(t.Answers.Any(a => a.Accepted), $"{t.Id}: tem resposta aceita");
                var found = ForumData.Search(t.Hint);
                Assert.IsTrue(found.Take(3).Contains(t), $"{t.Id}: a busca '{t.Hint}' encontra a pergunta no topo");
                var accepted = t.Answers.First(a => a.Accepted);
                if (accepted.Code != null)
                    Assert.IsFalse(CodeAnswer.Accepts(p, accepted.Code), $"{t.Id}: o código do fórum precisa ser adaptado, não copiado igual");
            }
            Assert.AreEqual(ForumData.Threads.Length, ForumData.Threads.Select(t => t.Id).Distinct().Count(), "ids únicos");
            Assert.IsEmpty(ForumData.Search("xyzzy qwerty"), "busca sem sentido não acha nada");
        }

        [Test]
        public void Review_TypedFixesRunTheCodeAndTheBugStillFails()
        {
            int fixes = 0;
            foreach (var p in GameData.Puzzles.Where(p => p.Kind == PuzzleKind.Review))
                for (int i = 0; i < p.Issues.Length; i++)
                {
                    var fp = CodeAnswer.ReviewFix(p, i);
                    if (fp == null) continue;
                    fixes++;
                    string id = $"{p.Id} linha {p.Issues[i].Line + 1}";
                    Assert.IsTrue(CodeEval.HasCases(fp), $"{id}: a correção digitada roda testes");
                    Assert.GreaterOrEqual(fp.Cases.Length, 2, id);
                    var right = CodeEval.RunCases(fp, fp.Fixes[0]);
                    Assert.IsTrue(right.All(r => r.Pass), $"{id}: a correção passa ({string.Join("; ", right.Where(r => !r.Pass).Select(r => r.Label + " → " + r.Got))})");
                    Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(fp, fp.Fixes[0], p.Lines[p.Issues[i].Line]).Verdict, id);
                    foreach (var other in fp.Accept ?? new string[0])
                        Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(fp, other, p.Lines[p.Issues[i].Line]).Verdict, $"{id}: outra forma certa '{other}'");
                    var bug = p.Lines[p.Issues[i].Line];
                    Assert.IsFalse(CodeEval.RunCases(fp, bug).All(r => r.Pass), $"{id}: a linha com o problema falha em algum teste");
                }
            Assert.GreaterOrEqual(fixes, 8, "várias linhas de review podem ser corrigidas digitando");
            var carrinho = CodeAnswer.ReviewFix(GameData.Puzzles.First(p => p.Id == "revisa_carrinho"), 2);
            var fixedTwo = CodeEval.RunCases(carrinho, "  const final = total.toFixed(2);");
            Assert.AreEqual("\"90.00\"", fixedTwo[0].Got, "toFixed devolve texto, como no JavaScript de verdade");
        }

        static IEnumerable<CodePuzzle> WithTwists(IEnumerable<CodePuzzle> ps)
        {
            foreach (var p in ps)
            {
                yield return p;
                if (p.Twist != null)
                {
                    var t = p.Twist;
                    var lines = (string[])(t.Lines ?? p.Lines).Clone();
                    lines[p.BugLine] = p.Fixes[0];
                    yield return new CodePuzzle { Id = p.Id + "+extra", Language = p.Language, Kind = p.Kind == PuzzleKind.PassTests ? PuzzleKind.PassTests : PuzzleKind.FixBug,
                        Lines = lines, BugLine = p.BugLine, Fixes = t.Fixes, Accept = t.Accept, Harness = t.Harness, Cases = t.Cases, Tests = t.Tests, Explanation = t.Explanation, Brief = t.Brief };
                }
            }
        }

        [Test]
        public void TypedFix_TestsRunTheCodeAndOnlyRightAnswersPass()
        {
            int withCases = 0;
            foreach (var p in WithTwists(TypeablePuzzles()))
            {
                if (!CodeEval.HasCases(p)) continue;
                withCases++;
                var right = CodeEval.RunCases(p, p.Fixes[0]);
                Assert.IsTrue(right.All(r => r.Pass), $"{p.Id}: a correção certa passa em todos os testes ({string.Join("; ", right.Where(r => !r.Pass).Select(r => r.Label + " → " + r.Got))})");
                for (int i = 1; i < p.Fixes.Length; i++)
                    Assert.IsFalse(CodeEval.RunCases(p, p.Fixes[i]).All(r => r.Pass), $"{p.Id}: a opção errada {i} falha em algum teste");
                Assert.IsFalse(CodeEval.RunCases(p, CodeAnswer.Original(p)).All(r => r.Pass), $"{p.Id}: a linha original falha em algum teste");
                if (p.Accept != null)
                    foreach (var a in p.Accept.Where(a => !a.Contains("\"*\"") && !a.Contains("§")))
                        Assert.IsTrue(CodeEval.RunCases(p, a).All(r => r.Pass), $"{p.Id}: alternativa '{a}' passa nos testes");
                if (p.Tests != null) Assert.AreEqual(p.Tests.Length, p.Cases.Length, $"{p.Id}: um teste mostrado para cada teste rodado");
                Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(p, p.Fixes[0], CodeAnswer.Original(p)).Verdict, p.Id);
            }
            Assert.GreaterOrEqual(withCases, 28, "boa parte dos freelas (e pedidos extras) roda os testes de verdade");
        }

        [Test]
        public void TypedFix_AnyWorkingSolutionIsAccepted()
        {
            var frete = GameData.Puzzles.First(p => p.Id == "testes_frete");
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(frete, "    if total >= 99.95 + 0.05:", frete.Lines[1]).Verdict, "jeito esquisito, mas passa nos testes");
            var r = CodeAnswer.Check(frete, "    if total > 99:", frete.Lines[1]);
            Assert.AreEqual(CodeAnswer.Verdict.Fail, r.Verdict);
            StringAssert.Contains("frete(99.90)", r.Message);
            var merc = GameData.Puzzles.First(p => p.Id == "mercadinho");
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(merc, "return preco * 0.01 * (100 - desconto)", merc.Lines[2]).Verdict);
            Assert.AreEqual(CodeAnswer.Verdict.Syntax, CodeAnswer.Check(merc, "return preco - precoo * desconto / 100", merc.Lines[2]).Verdict, "nome errado: avisa sem punir");
            var java = GameData.Puzzles.First(p => p.Id == "media_java");
            Assert.AreEqual(CodeAnswer.Verdict.Fail, CodeAnswer.Check(java, "double media = (nota2 + nota1) / 2;", java.Lines[2]).Verdict, "Java: int / int continua int");
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(java, "double media = (nota1 + nota2) * 0.5;", java.Lines[2]).Verdict);
            var vet = GameData.Puzzles.First(p => p.Id == "veterinario");
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(vet, "if (status.startsWith(\"pa\") && status.length == 4) {", vet.Lines[1]).Verdict);
            Assert.IsTrue(Progress.D != null && !new Progress.Data().duck, "pato começa sem dono");
        }

        [Test]
        public void WriteCode_BlocksRunLikeTheRealLanguage()
        {
            CodePuzzle P(string id) => GameData.Puzzles.First(p => p.Id == id);
            var gatos = P("escreve_gatos");
            var o = CodeAnswer.Original(gatos);
            // Indentation is meaning in Python: return inside the for stops at the first animal.
            Assert.AreEqual(CodeAnswer.Verdict.Fail, CodeAnswer.Check(gatos, "    total = 0\n    for a in animais:\n        if a == 'gato':\n            total += 1\n        return total", o).Verdict);
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(gatos, "    n = 0\n    for a in animais:\n        if a != 'gato': continue\n        n = n + 1\n    return n", o).Verdict, "continue e if de uma linha");
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(gatos, "total = 0\nfor a in animais:\n    if a == \"gato\":\n        total += 1\nreturn total", o).Verdict, "sem o recuo da função também vale");
            Assert.AreEqual(CodeAnswer.Verdict.Syntax, CodeAnswer.Check(gatos, "    total = 0\n    for a in animais:\n    total += 1\n    return total", o).Verdict, "bloco sem recuo: erro, sem punir");
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(gatos, "    i = 0\n    total = 0\n    while i < len(animais):\n        if animais[i] == \"gato\":\n            total += 1\n        i += 1\n    return total", o).Verdict, "while");
            var brinde = P("escreve_brinde");
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(brinde, "if (compras >= 10) return \"sorvete\";\nif (compras >= 5) return \"cobertura\";\nreturn \"nada\";", CodeAnswer.Original(brinde)).Verdict, "if sem chaves");
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(brinde, "  let premio = \"nada\";\n  if (compras >= 5) premio = \"cobertura\";\n  if (compras >= 10) {\n    premio = \"sorvete\";\n  }\n  return premio;", CodeAnswer.Original(brinde)).Verdict);
            var r = CodeAnswer.Check(brinde, "  if (compras >= 5) {\n    return \"cobertura\";\n  } else {\n    return \"sorvete\";\n  }", CodeAnswer.Original(brinde));
            Assert.AreEqual(CodeAnswer.Verdict.Fail, r.Verdict);
            StringAssert.Contains("brinde(12)", r.Message);
            var cofre = P("escreve_cofrinho");
            r = CodeAnswer.Check(cofre, "  let t = 0, m = 0;\n  while (t < meta) { t += porMes; m++; }\n  return m;", CodeAnswer.Original(cofre));
            Assert.AreEqual(CodeAnswer.Verdict.Fail, r.Verdict, "sem a guarda o laço nunca acaba (e não trava o jogo)");
            var java = P("escreve_pares");
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(java, "int s = 0;\nfor (int i = 0; i < nums.length; i++)\n    if (nums[i] % 2 == 0)\n        s += nums[i];\nreturn s;", CodeAnswer.Original(java)).Verdict);
            var senha = P("escreve_senha");
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(senha, "bool temNumero = false;\nforeach (var c in s)\n{\n    if (char.IsDigit(c)) { temNumero = true; break; }\n}\nreturn s.Length >= 8 && temNumero;", CodeAnswer.Original(senha)).Verdict, "break");
            Assert.AreEqual(CodeAnswer.Verdict.Unchanged, CodeAnswer.Check(senha, CodeAnswer.Original(senha), CodeAnswer.Original(senha)).Verdict);
        }

        [Test]
        public void TypedFix_LoopsSqlObjectsAndJavaStringsRunForReal()
        {
            CodePuzzle P(string id) => GameData.Puzzles.Concat(GameData.Missions.Select(m => m.Puzzle)).First(p => p.Id == id);
            // for: the header really runs, and reading past the end shows up as undefined.
            var cap = P("capinhas");
            var r = CodeAnswer.Check(cap, "for (let i = 0; i <= produtos.length; i++) {", cap.Lines[1]);
            Assert.AreEqual(CodeAnswer.Verdict.Unchanged, r.Verdict);
            r = CodeAnswer.Check(cap, "for (let i = 1; i < produtos.length; i++) {", cap.Lines[1]);
            Assert.AreEqual(CodeAnswer.Verdict.Fail, r.Verdict);
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(cap, "for (let i = 0; produtos.length > i; i += 1) {", cap.Lines[1]).Verdict);
            StringAssert.Contains("undefined", string.Join(" ", CodeEval.RunCases(cap, "for (let i = 0; i <= produtos.length + 1; i++) {").Select(c => c.Got)));
            Assert.AreEqual(CodeAnswer.Verdict.Fail, CodeAnswer.Check(cap, "for (let i = 0; i >= 0; i++) {", cap.Lines[1]).Verdict, "loop infinito para em 1000 voltas");
            var tart = P("missao_tartaruga");
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(tart, "for i in range(len(itens) - 1, -1, -1):", tart.Lines[2]).Verdict, "de trás pra frente também soma tudo");
            // SQL: NULL is never equal, IS NULL is.
            var nul = P("null_sql");
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(nul, "where email is null", nul.Lines[2]).Verdict, "minúsculas e sem ; valem");
            Assert.AreEqual(CodeAnswer.Verdict.Fail, CodeAnswer.Check(nul, "WHERE email <> NULL;", nul.Lines[2]).Verdict);
            var pap = P("missao_papagaio");
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(pap, "  AND NOT (estoque = 0 AND preco >= 500);", pap.Lines[2]).Verdict, "De Morgan também vale");
            var upd = P("update_sql");
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(upd, "SET telefone = '99999-0000' WHERE id >= 42 AND id < 43;", upd.Lines[1]).Verdict);
            // Objects and null-safety.
            var del = P("delivery");
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(del, "string nome = cliente != null ? cliente.Nome.ToUpper() : \"CONVIDADO\";", del.Lines[1]).Verdict);
            Assert.AreEqual(CodeAnswer.Verdict.Fail, CodeAnswer.Check(del, "string nome = cliente?.Nome.ToUpper();", del.Lines[1]).Verdict, "nome null não serve");
            // Java: == compares objects, not text.
            var login = P("login_java");
            Assert.AreEqual(CodeAnswer.Verdict.Fail, CodeAnswer.Check(login, "if (salva == digitada) {", login.Lines[2]).Verdict);
            Assert.AreEqual(CodeAnswer.Verdict.Pass, CodeAnswer.Check(login, "if (digitada.compareTo(salva) == 0) {", login.Lines[2]).Verdict);
            Assert.GreaterOrEqual(GameData.Puzzles.Count(p => p.Twist != null), 10, "vários clientes pedem um extra");
        }

        [Test]
        public void Surprise_RollsSometimesAndOnlyAddsABonus()
        {
            Assert.AreEqual(PeixeCode.Surprise.None, PeixeCode.Roll(PeixeCode.SurpriseChance, 0f), "acima da chance: sem surpresa");
            Assert.AreEqual(PeixeCode.Surprise.Rush, PeixeCode.Roll(0f, 0.2f));
            Assert.AreEqual(PeixeCode.Surprise.Neat, PeixeCode.Roll(0f, 0.8f));
            Assert.Greater(PeixeCode.SurpriseChance, 0.2f); Assert.Less(PeixeCode.SurpriseChance, 0.6f);
            // Never a penalty: missing the deadline or making a mistake just drops the bonus.
            Assert.AreEqual(1.15f, PeixeCode.SurpriseBonus(PeixeCode.Surprise.Rush, true, 3), 1e-5f);
            Assert.AreEqual(1f, PeixeCode.SurpriseBonus(PeixeCode.Surprise.Rush, false, 0), 1e-5f);
            Assert.AreEqual(1.15f, PeixeCode.SurpriseBonus(PeixeCode.Surprise.Neat, false, 0), 1e-5f);
            Assert.AreEqual(1f, PeixeCode.SurpriseBonus(PeixeCode.Surprise.Neat, true, 1), 1e-5f);
            Assert.AreEqual(1f, PeixeCode.SurpriseBonus(PeixeCode.Surprise.None, true, 0), 1e-5f);
            // Easy: every job gets well over a minute and a half; whole functions and long reviews get more.
            foreach (var p in GameData.Puzzles)
            {
                Assert.GreaterOrEqual(PeixeCode.RushSeconds(p), 100, p.Id);
                Assert.LessOrEqual(PeixeCode.RushSeconds(p), 600, p.Id);
                if (p.Kind == PuzzleKind.WriteCode) Assert.GreaterOrEqual(PeixeCode.RushSeconds(p), 200, p.Id);
            }
        }
    
        [Test]
        public void WrongOptions_AllExplainWhy()
        {
            var jobs = new List<CodePuzzle>(GameData.Puzzles);
            foreach (var m in GameData.Missions) jobs.Add(m.Puzzle);
            foreach (var p in jobs.ToArray())
                if (p.Twist?.Fixes != null)
                    jobs.Add(new CodePuzzle { Id = p.Id + "~extra", Kind = p.Kind, Language = p.Language, Lines = p.Twist.Lines ?? p.Lines, BugLine = p.BugLine,
                        Fixes = p.Twist.Fixes, Harness = p.Twist.Harness ?? p.Harness, Cases = p.Twist.Cases, Wrong = p.Twist.Wrong });
            foreach (var p in jobs)
            {
                if (p.Kind == PuzzleKind.OrderLines) continue; // no options: the lines themselves are clicked
                if (p.Kind == PuzzleKind.Review)
                {
                    foreach (var issue in p.Issues)
                    {
                        Assert.IsNotNull(issue.Wrong, $"{p.Id} linha {issue.Line}: comentários errados sem explicação");
                        Assert.AreEqual(issue.Comments.Length - 1, issue.Wrong.Length, $"{p.Id} linha {issue.Line}");
                    }
                    continue;
                }
                for (int i = 1; i < p.Fixes.Length; i++)
                    Assert.IsNotNull(PeixeCode.WhyWrong(p, i), $"{p.Id}: a opção {i} não explica por que está errada");
            }
            StringAssert.Contains("esperava", PeixeCode.WhyWrong(GameData.Puzzles.First(p => p.Id == "padaria"), 1), "com testes: mostra o que a opção devolveria");
        }
}
}
