using UnityEngine;

namespace ElGato
{
    public class Job
    {
        public string Title, Company, Requirements, Salary;

        public Job(string title, string company, string requirements, string salary)
        {
            Title = title;
            Company = company;
            Requirements = requirements;
            Salary = salary;
        }
    }

    // All Chapter 1 text: absurd job ads, rejections and El Gato's reactions.
    public static class JobBoard
    {
        static readonly Job[] Jobs =
        {
            new Job("Dev Júnior", "MegaCorp Soluções Sinérgicas",
                "8 anos de experiência em Unity 6 (que saiu há 2 anos).", "R$ 900 + vale-coxinha"),
            new Job("Estagiário de Jogos", "Pixel & Cia",
                "Inglês, mandarim, Unity, Unreal, Godot e saber fazer café.", "Experiência e visibilidade"),
            new Job("Dev Pleno-Júnior-Sênior", "Startup Disruptiva X",
                "Ser 3 pessoas ao mesmo tempo. Disponível 25h por dia.", "A combinar (não vamos combinar)"),
            new Job("Game Designer Voluntário", "Estúdio Sonhos Grátis",
                "Paixão por jogos. Muita paixão. Só paixão, na verdade.", "R$ 0,00 (mas tem pufe)"),
            new Job("Dev Mobile", "AppZão",
                "Já ter lançado 50 jogos com 1 milhão de downloads cada.", "R$ 1.200 (bruto, bem bruto)"),
            new Job("Testador de Bugs", "QA Infinito",
                "Achar bugs. E não reclamar dos bugs que achar.", "Pago em moedas do jogo"),
            new Job("Dev Unity Júnior (Sênior)", "Grupo Contrata Ninguém",
                "Doutorado em física quântica e CNH categoria E.", "R$ 1.000 em 12x"),
            new Job("Artista Técnico", "Agência Ultra Ágil",
                "Desenhar, programar, editar vídeo e consertar a impressora.", "Exposição no LinkedIn"),
            new Job("Dev de Jogos Remoto", "Remoto Presencial Ltda",
                "Vaga 100% remota. Presencial de segunda a sábado.", "Compatível com o mercado (de 2005)"),
            new Job("Trainee Gamer", "Mega Games Brasil",
                "Ter até 21 anos e 15 anos de carreira.", "R$ 800 + dancinha na firma"),
            new Job("Programador C#", "Sinergia Total",
                "Experiência com C#, C++, C--, D, E e F.", "Depende do humor do chefe"),
            new Job("Ninja Rockstar Jedi", "TechBro Ventures",
                "Ser ninja, rockstar e jedi. Com certificado.", "Ações de uma empresa que não existe"),
        };

        public static readonly Job FinalJob = new Job("Dev Júnior (de verdade!)", "Latido S.A.",
            "Saber programar. Só isso. Sério mesmo.", "Um salário de verdade!");

        static readonly string[] Rejections =
        {
            "Infelizmente seu perfil não está alinhado com a vaga. Boa sorte!",
            "Agradecemos o interesse. Escolhemos alguém com 40 anos de experiência.",
            "Nosso robô de triagem te rejeitou em 0,3 segundos. Novo recorde!",
            "Seu currículo foi lido com muito carinho. Mentira, ninguém leu.",
            "A vaga foi preenchida pelo sobrinho do dono. Abraços!",
            "Você é qualificado demais. E de menos. Ao mesmo tempo.",
            "Recebemos seu currículo. Ele está num lugar melhor agora (a lixeira).",
            "Gostamos muito de você! Por isso mesmo não vamos contratar.",
        };

        static readonly string[] Reactions =
        {
            "Vamos ver as vagas de hoje...",
            "Tudo bem... era só a primeira.",
            "Ok. Faz parte. Né? NÉ?",
            "8 anos de experiência numa vaga JÚNIOR?!",
            "Eu só quero fazer jogos... é pedir muito?",
            "AAAAAH! Vou mandar pra TODAS!",
            "Essa é a última. Juro. Se não der...",
        };

        static int _offset = -1;
        static int _lastRejection = -1;

        public static Job NextJob(ref int index)
        {
            if (_offset < 0) _offset = Random.Range(0, Jobs.Length);
            var job = Jobs[(index + _offset) % Jobs.Length];
            index++;
            return job;
        }

        public static string RandomRejection()
        {
            int i;
            do i = Random.Range(0, Rejections.Length);
            while (i == _lastRejection && Rejections.Length > 1);
            _lastRejection = i;
            return Rejections[i];
        }

        public static string Reaction(int rejections) => Reactions[Mathf.Clamp(rejections, 0, Reactions.Length - 1)];
    }
}
