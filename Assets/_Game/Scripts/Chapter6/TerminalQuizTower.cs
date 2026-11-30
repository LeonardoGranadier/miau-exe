namespace ElGato
{
    // Terminals of the endless tower: one per floor, cycling. Options[0] is the right answer (shuffled on screen).
    public partial class TerminalQuiz
    {
        static Item Q(string title, string lang, string[] lines, string question, string[] options, string explain) =>
            new Item { Title = title, Language = lang, Lines = lines, Question = question, Options = options, Explain = explain };

        public static readonly Item[] Tower =
        {
            Q("ANDAR · ACESSO", "Python", new[] { "codigo = 7", "codigo = codigo * 2 + 1", "print(codigo)" },
                "Qual código o terminal mostra?", new[] { "15", "16", "9" }, "Primeiro 7 * 2 = 14, depois + 1 = 15."),
            Q("ANDAR · LISTA DE CARTÕES", "JavaScript", new[] { "const cartoes = [\"A\", \"B\", \"C\"];", "console.log(cartoes.length);" },
                "O que aparece no console?", new[] { "3", "2", "\"C\"" }, "length conta os itens: são 3 cartões."),
            Q("ANDAR · TRAVA", "C#", new[] { "int tentativas = 0;", "while (tentativas < 3)", "{", "    tentativas++;", "}", "Porta.Abrir(tentativas);" },
                "Com qual valor a porta abre?", new[] { "3", "2", "4" }, "O loop soma 1 até tentativas deixar de ser menor que 3: para em 3."),
            Q("ANDAR · SENSOR", "Python", new[] { "temperatura = 30", "if temperatura > 25:", "    print(\"ventilador\")", "else:", "    print(\"desligado\")" },
                "O que o sensor liga?", new[] { "ventilador", "desligado", "nada" }, "30 é maior que 25, então entra no if."),
            Q("ANDAR · SENHA EM TEXTO", "JavaScript", new[] { "let senha = \"miau\";", "console.log(senha.toUpperCase());" },
                "Qual é a senha mostrada?", new[] { "MIAU", "miau", "Miau" }, "toUpperCase deixa todas as letras maiúsculas."),
            Q("ANDAR · ÚLTIMO ITEM", "Python", new[] { "portas = [\"vermelha\", \"azul\", \"verde\"]", "print(portas[-1])" },
                "Qual porta é a certa?", new[] { "verde", "vermelha", "Dá erro" }, "Em Python, o índice -1 é o último item da lista."),
            Q("ANDAR · CONTADOR", "C#", new[] { "int robos = 5;", "robos -= 2;", "robos *= 2;", "Console.WriteLine(robos);" },
                "Quantos robôs sobraram no painel?", new[] { "6", "8", "3" }, "5 - 2 = 3, depois 3 * 2 = 6."),
            Q("ANDAR · E LÓGICO", "Java", new[] { "boolean temCracha = true;", "boolean alarme = true;", "boolean entra = temCracha && !alarme;", "System.out.println(entra);" },
                "O gato entra?", new[] { "false", "true", "Dá erro" }, "!alarme é false, e true && false dá false. Melhor desligar o alarme antes."),
            Q("ANDAR · SOMA", "JavaScript", new[] { "let total = 0;", "for (let i = 1; i <= 4; i++) {", "  total += i;", "}", "console.log(total);" },
                "Qual número abre a porta?", new[] { "10", "4", "15" }, "1 + 2 + 3 + 4 = 10."),
            Q("ANDAR · TEXTO + NÚMERO", "JavaScript", new[] { "let andar = \"1\" + 1;", "console.log(andar);" },
                "Em qual andar o elevador para?", new[] { "11", "2", "Dá erro" }, "Texto + número junta os dois como texto: \"1\" + 1 vira \"11\"."),
            Q("ANDAR · FUNÇÃO", "Python", new[] { "def dobro(x):", "    return x * 2", "", "print(dobro(dobro(3)))" },
                "Qual código aparece?", new[] { "12", "6", "9" }, "dobro(3) = 6, e dobro(6) = 12."),
            Q("ANDAR · RESTO", "C#", new[] { "int andar = 17;", "bool par = andar % 2 == 0;", "Console.WriteLine(par);" },
                "O andar é par?", new[] { "False", "True", "1" }, "17 % 2 é 1 (sobra 1), que não é 0: o andar é ímpar."),
        };
    }
}
