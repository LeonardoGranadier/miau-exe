using System.Collections;
using UnityEngine;

namespace ElGato
{
    // Extra mode "Carreira Freelancer" (see FreelanceCareer): the chapter 3 scene without the story.
    public partial class Chapter3Director
    {
        IEnumerator CareerOpening()
        {
            var d = Progress.D;
            Debug.Log($"[Chapter3] Career mode, day {d.day}, rank {FreelanceCareer.RankName}");
            if (!d.introSeen)
                yield return ChapterCard.Opening(_fader.transform, 3, "MODO EXTRA", "Carreira Freelancer", "Sem chefe, sem história, sem fim. Só código e boleto.", 2.8f);
            yield return DayCard();
            yield return Fade(1f, 0f, 0.8f);
            if (!d.introSeen)
            {
                yield return Cat("Carreira solo. Cada real ganho conta pro meu cargo.");
                yield return Cat("Júnior, Pleno, Sênior... e um dia, LENDA.");
                yield return Cat("Os clientes voltam todo dia. E o aluguel também.");
                yield return Cat("Cada peça da PeçaCerta deixa o PC mais rápido: freela paga mais.");
                d.introSeen = true;
                Progress.Save();
                Toast($"Aluguel a cada {FreelanceCareer.RentEvery} dias. Cargo maior = freela mais bem pago.", Palette.Props, 4.5f);
            }
            else CareerWake();
            FreelanceCareer.SaveBest();
            SetExplore();
        }

        void CareerWake()
        {
            var d = Progress.D;
            if (FreelanceCareer.RentDay(d.day))
            {
                int rent = Mathf.Min(FreelanceCareer.RentFor(FreelanceCareer.Rank), d.money);
                Progress.Spend(rent);
                Toast($"Aluguel do dia {d.day}: -R$ {rent}. A vida de freela não perdoa.", Palette.Danger, 4f);
                Debug.Log($"[Chapter3] Career rent -{rent}");
            }
            else if (d.day > 1) Toast($"Dia {d.day}: clientes novos no PeixeJobs!", Palette.Props, 3f);
        }

        IEnumerator RankUp()
        {
            Debug.Log($"[Chapter3] Career rank up: {FreelanceCareer.RankName}");
            yield return new WaitForSeconds(0.6f);
            Sfx.Play("fanfare", 0.5f);
            Fx.Sparkle(new Vector2(0f, 2f), Palette.Warn, 18, 2.2f);
            Toast(FreelanceCareer.Rank == FreelanceCareer.Ranks.Length - 1
                ? "NOVO CARGO: LENDA DOS FREELAS!"
                : $"NOVO CARGO: {FreelanceCareer.RankName.ToUpperInvariant()}!  Freelas pagam x{FreelanceCareer.PayMultiplier():0.0#}",
                Palette.Warn, 4.5f);
        }

        void RefreshCareerHud()
        {
            var d = Progress.D;
            int next = FreelanceCareer.NextRankAt;
            var sb = new System.Text.StringBuilder($"<b>CARREIRA · {FreelanceCareer.RankName.ToUpperInvariant()}</b>\n");
            sb.Append($"Pagamento x{FreelanceCareer.PayMultiplier():0.0#}\n");
            sb.Append($"Ganhos: R$ {d.earnedTotal}\n");
            sb.Append(next > 0 ? $"<size=22>Próximo: {FreelanceCareer.Ranks[FreelanceCareer.Rank + 1]} (faltam R$ {next - d.earnedTotal})</size>\n"
                               : "<size=22><color=#F2B134>Cargo máximo!</color></size>\n");
            sb.Append($"<size=22>Upgrades do PC: {d.parts.Count}/{GameData.Parts.Length}</size>\n");
            sb.Append($"<size=22>Aluguel: R$ {FreelanceCareer.RentFor(FreelanceCareer.Rank)} a cada {FreelanceCareer.RentEvery} dias</size>");
            _goalText.text = sb.ToString();
            _pcLine.text = next > 0
                ? $"Faltam R$ {next - d.earnedTotal} para {FreelanceCareer.Ranks[FreelanceCareer.Rank + 1]}"
                : $"LENDA  ·  {d.jobsTotal} freelas entregues";
        }

        string CareerObjective()
        {
            if (Progress.D.energy < 15) return "Sem energia: durma ou compre café no mercadinho";
            if (_loc == Loc.Home) return "Faça freelas no PC e suba de cargo";
            if (_loc == Loc.Street) return "PeçaCerta: upgrades do PC · Mercadinho: energia";
            return "Compre o que precisa no balcão";
        }
    }
}
