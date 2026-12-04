namespace ElGato
{
    // How a challenge is played in PeixeCode.
    //  FixBug: find the buggy line, then pick the fix. CompleteLine: the "____" line is given, pick what goes there.
    //  PassTests: like FixBug, with the client's tests shown (failing, then passing). OrderLines: click the lines in
    //  the right order. Refactor: pick the cleaner version that keeps the same result (Fixes hold whole versions, "\n" separated).
    //  WriteCode: the function is half-written; write its body (BodyLines lines from BugLine on are the starter), several lines.
    public enum PuzzleKind { FixBug, CompleteLine, PassTests, OrderLines, Refactor, WriteCode, Review }

    // A freelance job: real code with one buggy line and three candidate fixes.
    public class CodePuzzle
    {
        public PuzzleKind Kind = PuzzleKind.FixBug;
        public string[] Tests; // PassTests: "call → expected" lines
        public string Id, Client, Brief, Language;
        public int Tier, Reward, Energy;
        public string[] Lines;
        public int BugLine;
        public int BodyLines = 1; // WriteCode: how many lines of the starter body the player rewrites
        public string[] Fixes; // Fixes[0] is always the correct one (shuffled on screen)
        // Run-the-tests checking for typed answers (CodeEval): Harness lines run around the typed {line},
        // "= expr" gives the result; each case is "label | setup; setup | expected".
        public string Harness;
        public string[] Cases;
        public Twist Twist;
        public string[] Accept; // other correct ways to write the line when the player types it (see CodeAnswer)
        public string Explanation;
        public string[] Wrong; // Wrong[i - 1]: why Fixes[i] fails, for jobs whose tests can't run it (shown after a wrong pick)
        public ReviewIssue[] Issues; // Review: the lines with problems, in reading order
    }

    // Review: one problem in someone else's code. The player finds the line, then picks the comment that explains it.
    public class ReviewIssue
    {
        public int Line;
        public string Tag;        // short note shown next to the line once commented
        public string[] Comments; // Comments[0] is the right review comment (shuffled on screen)
        public string[] Wrong;    // Wrong[i - 1]: why Comments[i] misses the problem
        // Optional typed fix (Digitar mode): the corrected line, run against Cases like a FixBug job.
        public string Fix, Harness;
        public string[] Accept, Cases;
    }

    // The client's "ah, esqueci!" after the first fix: a second round on the same line, paying +20%.
    public class Twist
    {
        public string Message, Brief, Explanation, Harness;
        public string[] Lines, Fixes, Accept, Cases, Tests, Wrong;
    }

    public class Question
    {
        public string Text;
        public string[] Options; // Options[0] is correct (shuffled on screen)
        public string Why;
    }

    public class Lesson
    {
        public string Title, Body;
        public Question[] Quiz;
    }

    // A stage of El Gato's own game ("Gato de Telhado"), developed in the "Meu Jogo" app.
    public class GameStage
    {
        public string Id, Title, Description;
        public int MinTier, Energy;
        public Question Quiz;
    }

    // A favor for a neighborhood character, solved like a freelance job.
    public class Mission
    {
        public string Id, Npc, Pitch, Thanks, RewardText;
        public int MinTier;
        public CodePuzzle Puzzle;
    }

    public class ShopItem
    {
        public string Id, Name, Description;
        public int Price, Energy;
        public bool IsPart;
    }

    // All Chapter 3 content. The code in the puzzles is real and the fixes are the real fixes.
    public static class GameData
    {
        public const int EnergyPerLesson = 15;
        public static readonly string[] TierNames = { "Estagiário", "Júnior", "Pleno", "Sênior" };
        public static readonly int[] LessonsForTier = { 0, 2, 4, 7 };

        public static readonly CodePuzzle[] Puzzles =
        {
            // ---------- Tier 0 ----------
            new CodePuzzle
            {
                Id = "padaria", Client = "Padaria do Seu Zé", Language = "JavaScript", Tier = 0, Reward = 80, Energy = 20,
                Brief = "\"O site soma o carrinho errado! Dois pães deram R$ 02.503.00!\"",
                Lines = new[]
                {
                    "function totalCarrinho(precos) {",
                    "  let total = 0;",
                    "  for (let i = 0; i < precos.length; i++) {",
                    "    total = total + precos[i];",
                    "  }",
                    "  return total;",
                    "}",
                    "// precos chega do formulário: [\"2.50\", \"3.00\"]",
                },
                BugLine = 3,
                Fixes = new[] { "    total = total + Number(precos[i]);", "    total = total + precos[i] + 0;", "    total = precos[i];" },
                Accept = new[] { "total = total + parseFloat(precos[i]);", "total = total + +precos[i];", "total += Number(precos[i]);" },
                Harness = "total = 0\ni = 0\n{line}\ni = 1\n{line}\n= total",
                Cases = new[] { "totalCarrinho([\"2.50\", \"3.00\"]) | precos = [\"2.50\", \"3.00\"] | 5.5", "totalCarrinho([\"10\", \"0.99\"]) | precos = [\"10\", \"0.99\"] | 10.99" },
                Twist = new Twist
                {
                    Message = "Seu Zé de novo! O pessoal digita preço com VÍRGULA, tipo \"2,50\". Aí deu NaN no carrinho. NaN é o quê, meu filho?",
                    Brief = "\"Os preços podem vir com vírgula: \\\"2,50\\\".\"",
                    Fixes = new[] { "    total = total + Number(precos[i].replace(\",\", \".\"));", "    total = total + Number(precos[i]) + 0.5;", "    total = total + precos[i].replace(\",\", \".\");" },
                    Accept = new[] { "    total += Number(precos[i].replace(\",\", \".\"));", "    total = total + parseFloat(precos[i].replace(\",\", \".\"));", "    total = total + Number(precos[i].replaceAll(\",\", \".\"));" },
                    Harness = "total = 0\ni = 0\n{line}\ni = 1\n{line}\n= total",
                    Cases = new[] { "totalCarrinho([\"2,50\", \"3,00\"]) | precos = [\"2,50\", \"3,00\"] | 5.5", "totalCarrinho([\"2.50\", \"1,25\"]) | precos = [\"2.50\", \"1,25\"] | 3.75", "totalCarrinho([\"10\", \"0,99\"]) | precos = [\"10\", \"0,99\"] | 10.99" },
                    Explanation = "Number() só entende ponto como separador decimal. Trocando a vírgula por ponto antes (replace), \"2,50\" vira \"2.50\" e a conta fecha. NaN quer dizer 'Not a Number'.",
                },
                Explanation = "Os preços chegavam como TEXTO. Em JavaScript, texto + texto junta as letras (\"2.50\" + \"3.00\" = \"2.503.00\"). Number() converte o texto em número antes de somar.",
            },
            new CodePuzzle
            {
                Id = "academia", Client = "Academia Marombex", Language = "Python", Tier = 0, Reward = 90, Energy = 20,
                Brief = "\"O sistema trava quando a turma nova ainda não tem aluno!\"",
                Lines = new[]
                {
                    "def media_peso(pesos):",
                    "    soma = sum(pesos)",
                    "    return soma / len(pesos)",
                    "",
                    "print(media_peso([]))  # ZeroDivisionError!",
                },
                BugLine = 2,
                Fixes = new[] { "    return soma / len(pesos) if pesos else 0", "    return soma / (len(pesos) - 1)", "    return soma // len(pesos)" },
                Accept = new[] { "return soma / len(pesos) if len(pesos) > 0 else 0", "return soma / len(pesos) if len(pesos) else 0", "return 0 if not pesos else soma / len(pesos)", "return soma / len(pesos) if pesos else 0.0", "return soma / len(pesos) if len(pesos) != 0 else 0", "return 0 if len(pesos) == 0 else soma / len(pesos)" },
                Harness = "soma = sum(pesos)\n{line}\n= __ret",
                Cases = new[] { "media_peso([]) | pesos = [] | 0", "media_peso([60, 80]) | pesos = [60, 80] | 70", "media_peso([75]) | pesos = [75] | 75" },
                Twist = new Twist
                {
                    Message = "Valeu, monstro! Só que a tela mostra média 71.66666666667 kg. Os alunos acham que é bug. Deixa com UMA casa depois da vírgula, tipo 71.7!",
                    Brief = "\"Média com 1 casa decimal (e lista vazia continua dando 0).\"",
                    Fixes = new[] { "    return round(soma / len(pesos), 1) if pesos else 0", "    return round(soma / len(pesos)) if pesos else 0", "    return round(soma, 1) / len(pesos) if pesos else 0" },
                    Accept = new[] { "    return round(soma / len(pesos), 1) if len(pesos) > 0 else 0", "    return 0 if not pesos else round(soma / len(pesos), 1)" },
                    Harness = "soma = sum(pesos)\n{line}\n= __ret",
                    Cases = new[] { "media_peso([]) | pesos = [] | 0", "media_peso([60, 75, 80]) | pesos = [60, 75, 80] | 71.7", "media_peso([70, 71]) | pesos = [70, 71] | 70.5" },
                    Explanation = "round(valor, 1) arredonda para 1 casa decimal. Sem o 1, round() arredonda para inteiro, e 70.5 vira 70 (o Python arredonda o .5 para o número par).",
                },
                Explanation = "Lista vazia tem tamanho 0, e dividir por zero dá erro. Antes de dividir, confira se a lista tem itens.",
            },
            new CodePuzzle
            {
                Id = "sobrinho", Client = "Tio do Joguinho", Language = "C#", Tier = 0, Reward = 100, Energy = 20,
                Brief = "\"O jogo do meu sobrinho fica preso nessa tela PRA SEMPRE.\"",
                Lines = new[]
                {
                    "int vidas = 3;",
                    "while (vidas > 0)",
                    "{",
                    "    Console.WriteLine(\"Vidas: \" + vidas);",
                    "    vidas++;",
                    "}",
                    "Console.WriteLine(\"GAME OVER\");",
                },
                BugLine = 4,
                Fixes = new[] { "    vidas--;", "    vidas = 3;", "    vidas *= 2;" },
                Accept = new[] { "vidas = vidas - 1;" },
                Harness = "{line}\n= vidas",
                Cases = new[] { "1 volta com 3 vidas → sobram 2 | vidas = 3 | 2", "1 volta com 1 vida → 0, GAME OVER | vidas = 1 | 0" },
                Explanation = "O loop só termina quando vidas chega a 0, mas o código AUMENTAVA as vidas. Loop infinito! vidas-- diminui uma vida por volta.",
            },
            new CodePuzzle
            {
                Id = "capinhas", Client = "Loja de Capinhas", Language = "JavaScript", Tier = 0, Reward = 110, Energy = 20,
                Brief = "\"No fim da lista aparece um produto chamado 'undefined'. Ninguém compra.\"",
                Lines = new[]
                {
                    "const produtos = [\"Capinha\", \"Película\", \"Carregador\"];",
                    "for (let i = 0; i <= produtos.length; i++) {",
                    "  console.log(\"Produto: \" + produtos[i]);",
                    "}",
                },
                BugLine = 1,
                Fixes = new[] { "for (let i = 0; i < produtos.length; i++) {", "for (let i = 1; i <= produtos.length; i++) {", "for (let i = 0; i <= produtos.length + 1; i++) {" },
                Accept = new[] { "for (let i = 0; i <= produtos.length - 1; i++) {" },
                Harness = "vistos = []\n{line}\neach: vistos.push(produtos[i])\n= vistos",
                Cases = new[] { "3 produtos | produtos = [\"Capinha\", \"Película\", \"Carregador\"] | [\"Capinha\", \"Película\", \"Carregador\"]", "1 produto | produtos = [\"Fone\"] | [\"Fone\"]" },
                Twist = new Twist
                {
                    Message = "Ficou ótimo! Agora a vitrine da página inicial: mostra só os 2 PRIMEIROS produtos. Mas cuidado, tem loja parceira com 1 produto só!",
                    Brief = "\"Mostrar no máximo 2 produtos (e não quebrar se tiver menos).\"",
                    Fixes = new[] { "for (let i = 0; i < Math.min(2, produtos.length); i++) {", "for (let i = 0; i < 2; i++) {", "for (let i = 0; i <= 2; i++) {" },
                    Accept = new[] { "for (let i = 0; i < 2 && i < produtos.length; i++) {", "for (let i = 0; i < produtos.length && i < 2; i++) {", "for (let i = 0; i < Math.min(produtos.length, 2); i++) {" },
                    Harness = "vistos = []\n{line}\neach: vistos.push(produtos[i])\n= vistos",
                    Cases = new[] { "3 produtos → 2 | produtos = [\"Capinha\", \"Película\", \"Carregador\"] | [\"Capinha\", \"Película\"]", "1 produto → 1 | produtos = [\"Fone\"] | [\"Fone\"]", "4 produtos → 2 | produtos = [\"A\", \"B\", \"C\", \"D\"] | [\"A\", \"B\"]" },
                    Explanation = "Só 'i < 2' quebra quando a loja tem 1 produto (aparece undefined de novo). Math.min(2, produtos.length) pega o menor: 2, ou menos se não tiver 2.",
                },
                Explanation = "Um array de 3 itens tem índices 0, 1 e 2. Com <= o loop tenta ler o índice 3, que não existe (undefined). Use < length.",
            },
            new CodePuzzle
            {
                Id = "veterinario", Client = "Clínica Veterinária Au-Au", Language = "JavaScript", Tier = 0, Reward = 120, Energy = 20,
                Brief = "\"TODO MUNDO está sendo atendido sem pagar!\"",
                Lines = new[]
                {
                    "let status = \"pendente\";",
                    "if (status = \"pago\") {",
                    "  liberarConsulta();",
                    "}",
                },
                BugLine = 1,
                Fixes = new[] { "if (status === \"pago\") {", "if (status = \"pago\" && true) {", "if (\"pago\") {" },
                Accept = new[] { "if (\"pago\" === status) {", "if (status == \"pago\") {" },
                Harness = "{line}\n= __cond",
                Cases = new[] { "status \"pendente\" → não libera | status = \"pendente\" | false", "status \"pago\" → libera | status = \"pago\" | true" },
                Twist = new Twist
                {
                    Message = "Doutora aqui! Esqueci: quem tem CONVÊNIO também é atendido sem pagar na hora. O status vem \"convenio\".",
                    Brief = "\"Liberar se o status for 'pago' OU 'convenio'.\"",
                    Fixes = new[] { "if (status === \"pago\" || status === \"convenio\") {", "if (status === \"pago\" || \"convenio\") {", "if (status === \"pago\" && status === \"convenio\") {" },
                    Accept = new[] { "if (status === \"convenio\" || status === \"pago\") {", "if ([\"pago\", \"convenio\"].includes(status)) {", "if (status == \"pago\" || status == \"convenio\") {" },
                    Harness = "{line}\n= __cond",
                    Cases = new[] { "status \"pendente\" → não libera | status = \"pendente\" | false", "status \"pago\" → libera | status = \"pago\" | true", "status \"convenio\" → libera | status = \"convenio\" | true" },
                    Explanation = "Cada lado do || é uma condição inteira. 'status === \"pago\" || \"convenio\"' deixa passar TODO MUNDO: o texto \"convenio\" sozinho já conta como verdadeiro.",
                },
                Explanation = "Um = só ATRIBUI (troca o status para \"pago\"), e o if sempre passa. Para COMPARAR use === .",
            },

            // ---------- Tier 1 ----------
            new CodePuzzle
            {
                Id = "mercadinho", Client = "Mercadinho da Dona Tartaruga", Language = "Python", Tier = 1, Reward = 180, Energy = 25,
                Brief = "\"Dei 10% de desconto numa TV de R$ 200 e ela saiu por R$ 190. Tá errado, né?\"",
                Lines = new[]
                {
                    "def aplicar_desconto(preco, desconto):",
                    "    # desconto em porcentagem: 10 = 10%",
                    "    return preco - desconto",
                    "",
                    "print(aplicar_desconto(200, 10))  # deveria ser 180",
                },
                BugLine = 2,
                Fixes = new[] { "    return preco - preco * desconto / 100", "    return preco * desconto", "    return preco - desconto / 100" },
                Accept = new[] { "return preco * (1 - desconto / 100)", "return preco * (100 - desconto) / 100", "return preco - (preco * desconto / 100)", "return preco - desconto * preco / 100", "return preco - preco * (desconto / 100)", "return preco * (1 - desconto / 100.0)", "return preco - preco * desconto / 100.0", "return preco - preco * desconto * 0.01", "return preco * (1 - desconto * 0.01)" },
                Harness = "{line}\n= __ret",
                Cases = new[] { "aplicar_desconto(200, 10) | preco = 200; desconto = 10 | 180", "aplicar_desconto(100, 50) | preco = 100; desconto = 50 | 50", "aplicar_desconto(80, 0) | preco = 80; desconto = 0 | 80" },
                Twist = new Twist
                {
                    Message = "Meu filho, esqueci de falar: o desconto máximo é 50%. Se alguém digitar 80, vale só 50, senão eu quebro!",
                    Brief = "\"Desconto em porcentagem, mas NUNCA mais que 50%.\"",
                    Fixes = new[] { "    return preco - preco * min(desconto, 50) / 100", "    return preco - preco * desconto / 100 - 50", "    return min(preco - preco * desconto / 100, 50)" },
                    Accept = new[] { "    return preco * (100 - min(desconto, 50)) / 100", "    return preco - preco * min(50, desconto) / 100" },
                    Harness = "{line}\n= __ret",
                    Cases = new[] { "aplicar_desconto(200, 10) | preco = 200; desconto = 10 | 180", "aplicar_desconto(100, 80) | preco = 100; desconto = 80 | 50", "aplicar_desconto(300, 50) | preco = 300; desconto = 50 | 150" },
                    Explanation = "min(desconto, 50) escolhe o menor dos dois: até 50 passa igual, acima disso vira 50. É o jeito clássico de pôr um teto num valor.",
                },
                Explanation = "10% de 200 é 200 * 10 / 100 = 20. O código tirava só 10 reais. Porcentagem é sempre parte de 100.",
            },
            new CodePuzzle
            {
                Id = "delivery", Client = "App Rango Rápido", Language = "C#", Tier = 1, Reward = 200, Energy = 25,
                Brief = "\"O app fecha sozinho quando o cliente não tem cadastro!\"",
                Lines = new[]
                {
                    "Cliente cliente = BuscarCliente(id); // pode voltar null",
                    "string nome = cliente.Nome.ToUpper();",
                    "Console.WriteLine(\"Olá, \" + nome);",
                },
                BugLine = 1,
                Fixes = new[] { "string nome = cliente?.Nome?.ToUpper() ?? \"VISITANTE\";", "string nome = cliente.Nome.ToLower();", "string nome = (string)cliente;" },
                Accept = new[] { "string nome = cliente?.Nome?.ToUpper() ?? \"*\";", "var nome = cliente?.Nome?.ToUpper() ?? \"*\";", "string nome = cliente == null ? \"*\" : cliente.Nome.ToUpper();", "string nome = cliente != null ? cliente.Nome.ToUpper() : \"*\";", "string nome = (cliente?.Nome ?? \"*\").ToUpper();" },
                Harness = "{line}\n= cliente == null ? nome != null && nome != \"\" : nome",
                Cases = new[] { "cliente Ana → \"ANA\" | cliente = {Nome: \"Ana\"} | \"ANA\"", "sem cadastro (null) → um nome padrão, sem fechar | cliente = null | true" },
                Explanation = "Se não acha o cliente, BuscarCliente devolve null, e ler .Nome de null quebra (NullReferenceException). ?. para quando é null e ?? dá um valor padrão.",
            },
            new CodePuzzle
            {
                Id = "idade", Client = "Escolinha Pé de Feijão", Language = "Python", Tier = 1, Reward = 210, Energy = 25,
                Brief = "\"A calculadora de idade dá erro em todo mundo.\"",
                Lines = new[]
                {
                    "ano_nascimento = input(\"Ano em que nasceu: \")",
                    "idade = 2026 - ano_nascimento",
                    "print(\"Você tem\", idade, \"anos\")",
                    "# TypeError: unsupported operand type(s)",
                },
                BugLine = 0,
                Fixes = new[] { "ano_nascimento = int(input(\"Ano em que nasceu: \"))", "ano_nascimento = str(input(\"Ano em que nasceu: \"))", "ano_nascimento = input(\"Ano em que nasceu: \") * 1" },
                Accept = new[] { "ano_nascimento = int(input(\"*\"))", "ano_nascimento = int(input())" },
                Harness = "{line}\nidade = 2026 - ano_nascimento\n= idade",
                Cases = new[] { "nasceu em 2000 | __input = \"2000\" | 26", "nasceu em 2015 | __input = \"2015\" | 11" },
                Explanation = "input() sempre devolve TEXTO. Não dá pra subtrair texto de número. int() converte o texto digitado em número inteiro.",
            },
            new CodePuzzle
            {
                Id = "rifa", Client = "Site de Rifas do Bairro", Language = "JavaScript", Tier = 1, Reward = 230, Energy = 25,
                Brief = "\"O vencedor da rifa nunca aparece. Já tão me chamando de golpista.\"",
                Lines = new[]
                {
                    "async function carregarSorteio() {",
                    "  const resposta = fetch(\"/api/sorteio\");",
                    "  const dados = await resposta.json();",
                    "  mostrar(dados.vencedor);",
                    "}",
                },
                BugLine = 1,
                Fixes = new[] { "  const resposta = await fetch(\"/api/sorteio\");", "  const resposta = fetch(\"/api/sorteio\").then();", "  const resposta = fetch(\"/api/sorteio\") + 1;" },
                Wrong = new[] { "Um .then() vazio ainda devolve uma Promise: o código segue sem esperar a resposta.", "Somar 1 a uma Promise vira o texto \"[object Promise]1\". Não espera nada e ainda estraga o valor." },
                Accept = new[] { "const resposta = await fetch(\"*\");" },
                Explanation = "fetch() devolve uma Promise (uma promessa de resposta), não a resposta. Sem await, resposta.json() não existe. await espera a resposta chegar.",
            },
            new CodePuzzle
            {
                Id = "estudio", Client = "Estúdio Indie Pixelado", Language = "C# (Unity)", Tier = 1, Reward = 250, Energy = 25,
                Brief = "\"No PC gamer o herói voa, no notebook ele anda de lesma!\"",
                Lines = new[]
                {
                    "void Update()",
                    "{",
                    "    float velocidade = 5f;",
                    "    transform.position += Vector3.right * velocidade;",
                    "}",
                },
                BugLine = 3,
                Fixes = new[] { "    transform.position += Vector3.right * velocidade * Time.deltaTime;", "    transform.position += Vector3.right * velocidade * 60;", "    transform.position = Vector3.right * velocidade;" },
                Wrong = new[] { "* 60 chuta que todo PC roda a 60 quadros por segundo. No PC gamer, a 144, o herói continua voando.", "Sem o +, o herói vai sempre para o mesmo lugar (5, 0) e para de andar." },
                Accept = new[] { "transform.position += Vector3.right * Time.deltaTime * velocidade;", "transform.position += velocidade * Time.deltaTime * Vector3.right;", "transform.position += Vector3.right * (velocidade * Time.deltaTime);", "transform.Translate(Vector3.right * velocidade * Time.deltaTime);", "transform.position += velocidade * Vector3.right * Time.deltaTime;" },
                Explanation = "Update roda uma vez por quadro. PC rápido = mais quadros = anda mais. Multiplicar por Time.deltaTime (tempo do quadro) deixa a velocidade igual em qualquer PC.",
            },

            // ---------- Tier 2 ----------
            new CodePuzzle
            {
                Id = "lanchonete", Client = "Lanchonete X-Tudo", Language = "Python", Tier = 2, Reward = 350, Energy = 30,
                Brief = "\"Um hacker digitou ' OR '1'='1 no nome e viu TODOS os clientes!\"",
                Lines = new[]
                {
                    "def buscar_usuario(nome):",
                    "    return banco.executar(",
                    "        \"SELECT * FROM usuarios WHERE nome = '\" + nome + \"'\")",
                },
                BugLine = 2,
                Fixes = new[]
                {
                    "        \"SELECT * FROM usuarios WHERE nome = ?\", (nome,))",
                    "        \"SELECT * FROM usuarios WHERE nome = '\" + nome.upper() + \"'\")",
                    "        \"SELECT * FROM usuarios WHERE nome = \\\"\" + nome + \"\\\"\")",
                },
                Wrong = new[] { ".upper() só muda as letras: o ' OR '1'='1 do hacker continua colado dentro do SQL.", "Trocar as aspas não resolve: o hacker passa a usar \" no lugar de '. O texto continua colado no comando." },
                Accept = new[] { "\"SELECT * FROM usuarios WHERE nome = ?\", [nome])", "\"SELECT * FROM usuarios WHERE nome = %s\", (nome,))", "\"SELECT * FROM usuarios WHERE nome = %s\", [nome])" },
                Explanation = "Colar o texto do usuário direto no SQL deixa ele escrever comandos (SQL injection). Com ? o banco recebe o nome separado, como dado, nunca como comando.",
            },
            new CodePuzzle
            {
                Id = "lojavirtual", Client = "Loja Virtual Tudo1Real", Language = "JavaScript", Tier = 2, Reward = 380, Energy = 30,
                Brief = "\"Cliente clicou duas vezes no botão e pagou DUAS vezes. Ele quer me processar.\"",
                Lines = new[]
                {
                    "let pagando = false;",
                    "botaoPagar.onclick = async () => {",
                    "  await cobrarCartao(cliente);",
                    "  mostrarRecibo();",
                    "};",
                },
                BugLine = 2,
                Fixes = new[]
                {
                    "  if (pagando) return; pagando = true; await cobrarCartao(cliente);",
                    "  await cobrarCartao(cliente); await cobrarCartao(cliente);",
                    "  setTimeout(() => cobrarCartao(cliente), 1000);",
                },
                Wrong = new[] { "Agora cada clique cobra DUAS vezes. O cliente vai ficar ainda mais bravo.", "setTimeout só atrasa a cobrança em 1 segundo: dois cliques ainda viram duas cobranças." },
                Accept = new[] { "if (pagando) return; pagando = true; await cobrarCartao(cliente); pagando = false;", "if (!pagando) { pagando = true; await cobrarCartao(cliente); }", "if (pagando) { return; } pagando = true; await cobrarCartao(cliente);", "if (pagando === true) return; pagando = true; await cobrarCartao(cliente);" },
                Explanation = "Cada clique começava uma nova cobrança. A variável pagando trava o botão: se já está pagando, o segundo clique é ignorado.",
            },
            new CodePuzzle
            {
                Id = "banco", Client = "Banco do Bairro", Language = "C#", Tier = 2, Reward = 400, Energy = 30,
                Brief = "\"0,10 + 0,20 não dá 0,30?! Sumiu dinheiro do sistema!\"",
                Lines = new[]
                {
                    "double saldo = 0.1 + 0.2;",
                    "if (saldo == 0.3)",
                    "    Console.WriteLine(\"Saldo confere\");",
                    "else",
                    "    Console.WriteLine(\"ERRO: dinheiro sumiu!\");",
                },
                BugLine = 1,
                Fixes = new[] { "if (Math.Abs(saldo - 0.3) < 0.0001)", "if (saldo = 0.3)", "if ((int)saldo == 0)" },
                Accept = new[] { "if (Math.Abs(saldo - 0.3) < §)", "if (Math.Abs(0.3 - saldo) < §)", "if (Math.Round(saldo, 2) == 0.3)", "if (Math.Abs(saldo - 0.3) <= §)" },
                Harness = "{line}\n= __cond",
                Cases = new[] { "saldo = 0.1 + 0.2 → confere | saldo = 0.1 + 0.2 | true", "saldo = 0.5 → não confere | saldo = 0.5 | false" },
                Explanation = "double guarda números quebrados de forma aproximada: 0.1 + 0.2 vira 0.30000000000000004. Compare com uma margem de erro (e para dinheiro de verdade, prefira decimal).",
            },
            new CodePuzzle
            {
                Id = "senhas", Client = "App de Namoro Miau Match", Language = "Python", Tier = 2, Reward = 420, Energy = 30,
                Brief = "\"Vazaram as senhas do banco de dados e dava pra ler todas!\"",
                Lines = new[]
                {
                    "import bcrypt",
                    "",
                    "def salvar_senha(usuario, senha):",
                    "    banco.salvar(usuario, senha)",
                },
                BugLine = 3,
                Fixes = new[] { "    banco.salvar(usuario, bcrypt.hashpw(senha.encode(), bcrypt.gensalt()))", "    banco.salvar(usuario, senha[::-1])", "    banco.salvar(usuario, senha.upper())" },
                Wrong = new[] { "senha[::-1] só escreve a senha de trás para frente: quem pegar o banco desvira em 1 segundo.", ".upper() deixa a senha legível (e ainda perde a diferença entre maiúsculas e minúsculas)." },
                Accept = new[] { "banco.salvar(usuario, bcrypt.hashpw(senha.encode(\"*\"), bcrypt.gensalt()))" },
                Explanation = "Senha nunca deve ser salva como texto. bcrypt gera um hash com sal: dá pra conferir a senha no login, mas não dá pra voltar à senha original.",
            },
            new CodePuzzle
            {
                Id = "redesocial", Client = "Rede Social GatoGram", Language = "JavaScript", Tier = 2, Reward = 450, Energy = 30,
                Brief = "\"Alguém comentou um <script> e roubou a conta de todo mundo que leu!\"",
                Lines = new[]
                {
                    "const comentario = pegarComentario();",
                    "caixa.innerHTML = comentario;",
                },
                BugLine = 1,
                Fixes = new[] { "caixa.textContent = comentario;", "caixa.innerHTML = comentario + \"\";", "caixa.innerHTML = \"<p>\" + comentario + \"</p>\";" },
                Wrong = new[] { "+ \"\" não muda nada: o innerHTML continua executando o <script> do comentário.", "Embrulhar em <p> não protege: o <script> vai junto, dentro do parágrafo, e roda igual." },
                Accept = new[] { "caixa.innerText = comentario;" },
                Explanation = "innerHTML executa o HTML que o usuário escreveu, inclusive scripts (XSS). textContent mostra o comentário só como texto.",
            },

            // ---------- Java & SQL (Júnior, Pleno, Sênior) ----------
            new CodePuzzle
            {
                Id = "login_java", Client = "Sistema da Biblioteca Municipal", Language = "Java", Tier = 1, Reward = 200, Energy = 25,
                Brief = "\"A senha está certa, mas o login sempre diz 'senha incorreta'!\"",
                Lines = new[]
                {
                    "String digitada = new String(\"gato123\");",
                    "String salva = \"gato123\";",
                    "if (digitada == salva) {",
                    "    entrar();",
                    "}",
                },
                BugLine = 2,
                Fixes = new[] { "if (digitada.equals(salva)) {", "if (digitada = salva) {", "if (digitada.length() == 0) {" },
                Accept = new[] { "if (salva.equals(digitada)) {", "if (Objects.equals(digitada, salva)) {" },
                Harness = "{line}\n= __cond",
                Cases = new[] { "senha certa → entra | digitada = new String(\"gato123\"); salva = \"gato123\" | true", "senha errada → não entra | digitada = new String(\"gato12\"); salva = \"gato123\" | false", "outra senha certa → entra | digitada = new String(\"miau\"); salva = \"miau\" | true" },
                Twist = new Twist
                {
                    Message = "Bibliotecária aqui. Os idosos digitam a senha com o CAPS LOCK ligado e não conseguem entrar. Pode aceitar maiúscula e minúscula igual?",
                    Brief = "\"GATO123 e gato123 valem como a mesma senha.\"",
                    Fixes = new[] { "if (digitada.equalsIgnoreCase(salva)) {", "if (digitada.toUpperCase() == salva.toUpperCase()) {", "if (digitada.equals(salva.toUpperCase())) {" },
                    Accept = new[] { "if (salva.equalsIgnoreCase(digitada)) {", "if (digitada.toLowerCase().equals(salva.toLowerCase())) {", "if (digitada.toUpperCase().equals(salva.toUpperCase())) {" },
                    Harness = "{line}\n= __cond",
                    Cases = new[] { "GATO123 (caps lock) → entra | digitada = new String(\"GATO123\"); salva = \"gato123\" | true", "gato123 → entra | digitada = new String(\"gato123\"); salva = \"gato123\" | true", "gato12 → não entra | digitada = new String(\"gato12\"); salva = \"gato123\" | false" },
                    Explanation = "equalsIgnoreCase compara o texto ignorando maiúsculas. Repare na pegadinha: toUpperCase() == toUpperCase() volta a comparar OBJETOS com ==, e falha. (Para senha de verdade, o certo é guardar um hash, mas isso é outro freela!)",
                },
                Explanation = "Em Java, == compara se é o MESMO objeto na memória, não o texto. Para comparar o conteúdo de Strings, use .equals().",
            },
            new CodePuzzle
            {
                Id = "media_java", Client = "Escola de Música Dó Ré Miau", Language = "Java", Tier = 1, Reward = 210, Energy = 25,
                Brief = "\"A média de 7 e 8 está dando 7. O aluno quer 7.5!\"",
                Lines = new[]
                {
                    "int nota1 = 7;",
                    "int nota2 = 8;",
                    "double media = (nota1 + nota2) / 2;",
                    "System.out.println(media); // 7.0",
                },
                BugLine = 2,
                Fixes = new[] { "double media = (nota1 + nota2) / 2.0;", "double media = nota1 + nota2 / 2;", "int media = (nota1 + nota2) / 2;" },
                Accept = new[] { "double media = (nota1 + nota2) / 2d;", "double media = (double)(nota1 + nota2) / 2;", "double media = (nota1 + nota2) / 2.0d;", "double media = (nota1 + nota2) / 2f;", "double media = (double) (nota1 + nota2) / 2;", "double media = (nota1 + nota2) * 0.5;" },
                Harness = "{line}\n= media",
                Cases = new[] { "média de 7 e 8 | nota1 = 7; nota2 = 8 | 7.5", "média de 10 e 9 | nota1 = 10; nota2 = 9 | 9.5", "média de 6 e 6 | nota1 = 6; nota2 = 6 | 6" },
                Twist = new Twist
                {
                    Message = "Maestro falando! A nota2 é a prova final e vale PESO 2. Então é (nota1 + nota2 + nota2) dividido por 3.",
                    Brief = "\"Média ponderada: nota1 peso 1, nota2 peso 2.\"",
                    Fixes = new[] { "double media = (nota1 + nota2 * 2) / 3.0;", "double media = (nota1 + nota2 * 2) / 3;", "double media = (nota1 + nota2) * 2 / 3.0;" },
                    Accept = new[] { "double media = (nota1 + 2 * nota2) / 3.0;", "double media = (nota1 + nota2 + nota2) / 3.0;", "double media = (nota1 + nota2 * 2) / 3d;", "double media = (double)(nota1 + nota2 * 2) / 3;" },
                    Harness = "{line}\n= media",
                    Cases = new[] { "notas 7 e 8 | nota1 = 7; nota2 = 8 | 23 / 3.0", "notas 10 e 9 | nota1 = 10; nota2 = 9 | 28 / 3.0", "notas 6 e 6 | nota1 = 6; nota2 = 6 | 6" },
                    Explanation = "Na média ponderada, cada nota é multiplicada pelo peso e a soma é dividida pela soma dos pesos (1 + 2 = 3). E continua valendo: divida por 3.0, senão o Java joga fora a parte quebrada.",
                },
                Explanation = "int dividido por int dá int: 15 / 2 = 7 (a parte quebrada é jogada fora). Dividindo por 2.0, a conta vira decimal: 7.5.",
            },
            new CodePuzzle
            {
                Id = "update_sql", Client = "Pet Shop Patinhas", Language = "SQL", Tier = 1, Reward = 220, Energy = 25,
                Brief = "\"Mudei o telefone de UM cliente e agora TODOS têm o mesmo número!\"",
                Lines = new[]
                {
                    "UPDATE clientes",
                    "SET telefone = '99999-0000';",
                    "-- era pra mudar só o cliente 42",
                },
                BugLine = 1,
                Fixes = new[] { "SET telefone = '99999-0000' WHERE id = 42;", "SET telefone = '99999-0000' LIMIT ALL;", "SET telefone = NULL;" },
                Accept = new[] { "SET telefone = \"99999-0000\" WHERE id = 42;" },
                Harness = "UPDATE clientes {line}",
                Cases = new[] { "telefones depois do UPDATE | clientes = [{id: 41, telefone: \"1111-1111\"}, {id: 42, telefone: \"2222-2222\"}, {id: 43, telefone: \"3333-3333\"}] | [\"1111-1111\", \"99999-0000\", \"3333-3333\"]" },
                Explanation = "UPDATE sem WHERE muda TODAS as linhas da tabela. O WHERE diz exatamente qual linha alterar.",
            },
            new CodePuzzle
            {
                Id = "null_sql", Client = "Clínica Dente de Leite", Language = "SQL", Tier = 1, Reward = 230, Energy = 25,
                Brief = "\"Quero ver os pacientes SEM e-mail, mas a busca volta vazia.\"",
                Lines = new[]
                {
                    "SELECT nome",
                    "FROM pacientes",
                    "WHERE email = NULL;",
                },
                BugLine = 2,
                Fixes = new[] { "WHERE email IS NULL;", "WHERE email == NULL;", "WHERE email = '';" },
                Harness = "SELECT nome FROM pacientes {line}",
                Cases = new[] { "pacientes sem e-mail | pacientes = [{nome: \"Ana\", email: null}, {nome: \"Bia\", email: \"bia@miau.com\"}, {nome: \"Caio\", email: null}] | [\"Ana\", \"Caio\"]", "todos têm e-mail | pacientes = [{nome: \"Duda\", email: \"duda@miau.com\"}] | []" },
                Twist = new Twist
                {
                    Message = "Doutor, a recepção às vezes salva o e-mail EM BRANCO ('') em vez de deixar vazio. Esses também não têm e-mail!",
                    Brief = "\"Sem e-mail = NULL ou texto vazio ''.\"",
                    Fixes = new[] { "WHERE email IS NULL OR email = '';", "WHERE email = '';", "WHERE email IS NULL AND email = '';" },
                    Accept = new[] { "WHERE email = '' OR email IS NULL;" },
                    Harness = "SELECT nome FROM pacientes {line}",
                    Cases = new[] { "NULL e vazio | pacientes = [{nome: \"Ana\", email: null}, {nome: \"Bia\", email: \"bia@miau.com\"}, {nome: \"Caio\", email: \"\"}] | [\"Ana\", \"Caio\"]", "todos têm e-mail | pacientes = [{nome: \"Duda\", email: \"duda@miau.com\"}] | []" },
                    Explanation = "NULL (sem valor) e '' (texto vazio) são coisas diferentes no banco. OR junta as duas: serve qualquer uma. Com AND, o e-mail teria que ser as duas coisas ao mesmo tempo, o que nunca acontece.",
                },
                Explanation = "NULL significa 'sem valor'. Nada é igual a NULL, nem o próprio NULL. Para testar, use IS NULL.",
            },
            new CodePuzzle
            {
                Id = "lista_java", Client = "App de Tarefas Faz Logo", Language = "Java", Tier = 2, Reward = 360, Energy = 30,
                Brief = "\"Apagar as tarefas concluídas faz o app explodir com ConcurrentModificationException.\"",
                Lines = new[]
                {
                    "for (Tarefa t : tarefas) {",
                    "    if (t.isConcluida()) {",
                    "        tarefas.remove(t);",
                    "    }",
                    "}",
                },
                BugLine = 2,
                Fixes = new[] { "        tarefas.removeIf(Tarefa::isConcluida); break;", "        tarefas.remove(0);", "        t = null;" },
                Wrong = new[] { "remove(0) apaga sempre a primeira tarefa, concluída ou não, e ainda mexe na lista durante o for.", "t = null só muda a variável do laço: a tarefa continua na lista." },
                Accept = new[] { "tarefas.removeIf(x -> x.isConcluida()); break;", "tarefas.removeIf(tarefa -> tarefa.isConcluida()); break;", "tarefas.removeIf(item -> item.isConcluida()); break;" },
                Explanation = "Não dá para remover itens da lista enquanto o for-each passa por ela. removeIf remove todos os concluídos de uma vez, com segurança.",
            },
            new CodePuzzle
            {
                Id = "join_sql", Client = "Loja de Bicicletas Pedal", Language = "SQL", Tier = 2, Reward = 380, Energy = 30,
                Brief = "\"O relatório tem 3 pedidos e 3 clientes, mas mostra 9 linhas!\"",
                Lines = new[]
                {
                    "SELECT c.nome, p.total",
                    "FROM clientes c",
                    "JOIN pedidos p;",
                },
                BugLine = 2,
                Fixes = new[] { "JOIN pedidos p ON p.cliente_id = c.id;", "JOIN pedidos p WHERE 1 = 1;", "JOIN pedidos p ORDER BY p.total;" },
                Wrong = new[] { "WHERE 1 = 1 é sempre verdadeiro: não liga cliente com pedido, e as 9 linhas continuam.", "ORDER BY só ordena as 9 linhas erradas. Falta dizer qual pedido é de qual cliente." },
                Accept = new[] { "JOIN pedidos p ON c.id = p.cliente_id;", "INNER JOIN pedidos p ON p.cliente_id = c.id;", "INNER JOIN pedidos p ON c.id = p.cliente_id;" },
                Explanation = "JOIN sem condição junta cada cliente com cada pedido (3 x 3 = 9). O ON diz qual pedido é de qual cliente.",
            },
            new CodePuzzle
            {
                Id = "arquivo_java", Client = "Gráfica Imprime Tudo", Language = "Java", Tier = 3, Reward = 520, Energy = 35,
                Brief = "\"Depois de umas horas o servidor diz 'Too many open files' e para.\"",
                Lines = new[]
                {
                    "void lerPedido(String caminho) throws IOException {",
                    "    BufferedReader leitor = new BufferedReader(new FileReader(caminho));",
                    "    processar(leitor.readLine());",
                    "}",
                },
                BugLine = 1,
                Fixes = new[]
                {
                    "    try (BufferedReader leitor = new BufferedReader(new FileReader(caminho))) { processar(leitor.readLine()); }",
                    "    BufferedReader leitor = null;",
                    "    BufferedReader leitor = new BufferedReader(new FileReader(caminho + \".bak\"));",
                },
                Wrong = new[] { "Com leitor = null o arquivo nem é aberto, e o readLine da linha de baixo dá NullPointerException.", "Abre outro arquivo (o .bak) e também nunca fecha. O vazamento continua." },
                Accept = new[] { "try (var leitor = new BufferedReader(new FileReader(caminho))) { processar(leitor.readLine()); }" },
                Explanation = "O arquivo era aberto e nunca fechado. O try-with-resources fecha o arquivo sozinho no fim, mesmo se der erro no meio.",
            },
            new CodePuzzle
            {
                Id = "nmais1_sql", Client = "Rede Social GatoGram (de novo)", Language = "SQL", Tier = 3, Reward = 560, Energy = 35,
                Brief = "\"A página de posts faz 1.001 consultas no banco e demora 20 segundos.\"",
                Lines = new[]
                {
                    "-- 1 consulta para pegar 1000 posts:",
                    "SELECT id, autor_id, texto FROM posts;",
                    "-- e então, PARA CADA post, mais uma:",
                    "SELECT nome FROM usuarios WHERE id = ?;",
                },
                BugLine = 3,
                Fixes = new[]
                {
                    "SELECT p.texto, u.nome FROM posts p JOIN usuarios u ON u.id = p.autor_id;",
                    "SELECT nome FROM usuarios WHERE id = ? LIMIT 1000;",
                    "SELECT * FROM usuarios, posts;",
                },
                Wrong = new[] { "LIMIT 1000 continua sendo uma consulta por post: as 1.001 idas ao banco não mudam.", "Sem condição, junta cada usuário com cada post. São milhares de linhas: fica pior." },
                Accept = new[] { "SELECT u.nome, p.texto FROM posts p JOIN usuarios u ON u.id = p.autor_id;", "SELECT p.texto, u.nome FROM posts p JOIN usuarios u ON p.autor_id = u.id;", "SELECT u.nome, p.texto FROM posts p JOIN usuarios u ON p.autor_id = u.id;", "SELECT p.texto, u.nome FROM posts p INNER JOIN usuarios u ON u.id = p.autor_id;" },
                Explanation = "Esse é o famoso problema N+1: uma consulta por post. Um JOIN busca posts e autores numa consulta só.",
            },


            // ---------- Write the function (several lines) ----------
            new CodePuzzle
            {
                Id = "escreve_gatos", Kind = PuzzleKind.WriteCode, Client = "Hotelzinho Sete Vidas", Language = "Python", Tier = 0, Reward = 120, Energy = 20,
                Brief = "\"Preciso saber quantos GATOS estão hospedados. A lista mistura gato, cão e até peixe.\"",
                Lines = new[]
                {
                    "def contar_gatos(animais):",
                    "    # escreva aqui: conte quantos itens são \"gato\"",
                    "    return 0",
                    "",
                    "print(contar_gatos([\"gato\", \"cão\", \"gato\"]))  # deveria dar 2",
                },
                BugLine = 1, BodyLines = 2,
                Fixes = new[]
                {
                    "    total = 0\n    for bicho in animais:\n        if bicho == \"gato\":\n            total += 1\n    return total",
                    "    total = 0\n    for bicho in animais:\n        if bicho == \"gato\":\n            total += 1\n        return total",
                    "    return len(animais)",
                },
                Accept = new[] { "    return animais.count(\"gato\")" },
                Tests = new[] { "contar_gatos([\"gato\", \"cão\", \"gato\"]) → 2", "contar_gatos([]) → 0", "contar_gatos([\"cão\", \"peixe\"]) → 0", "contar_gatos([\"cão\", \"gato\"]) → 1" },
                Harness = "{body}\n= __ret",
                Cases = new[] { "contar_gatos([\"gato\", \"cão\", \"gato\"]) | animais = [\"gato\", \"cão\", \"gato\"] | 2", "contar_gatos([]) | animais = [] | 0", "contar_gatos([\"cão\", \"peixe\"]) | animais = [\"cão\", \"peixe\"] | 0", "contar_gatos([\"cão\", \"gato\"]) | animais = [\"cão\", \"gato\"] | 1" },
                Explanation = "O padrão do contador: começa em 0, passa por cada item e soma 1 quando é gato. O return fica FORA do for (menos recuo), senão a função devolve logo na primeira volta.",
            },
            new CodePuzzle
            {
                Id = "escreve_brinde", Kind = PuzzleKind.WriteCode, Client = "Sorveteria Gelato Miau", Language = "JavaScript", Tier = 1, Reward = 210, Energy = 25,
                Brief = "\"Cartão fidelidade: 10 compras ou mais ganha sorvete; 5 ou mais ganha cobertura; senão, nada ainda.\"",
                Lines = new[]
                {
                    "function brinde(compras) {",
                    "  // escreva aqui: 10+ = \"sorvete\", 5+ = \"cobertura\", senão \"nada\"",
                    "  return \"nada\";",
                    "}",
                },
                BugLine = 1, BodyLines = 2,
                Fixes = new[]
                {
                    "  if (compras >= 10) {\n    return \"sorvete\";\n  } else if (compras >= 5) {\n    return \"cobertura\";\n  }\n  return \"nada\";",
                    "  if (compras >= 5) {\n    return \"cobertura\";\n  } else if (compras >= 10) {\n    return \"sorvete\";\n  }\n  return \"nada\";",
                    "  if (compras > 10) {\n    return \"sorvete\";\n  } else if (compras > 5) {\n    return \"cobertura\";\n  }\n  return \"nada\";",
                },
                Accept = new[] { "  return compras >= 10 ? \"sorvete\" : compras >= 5 ? \"cobertura\" : \"nada\";" },
                Tests = new[] { "brinde(12) → \"sorvete\"", "brinde(10) → \"sorvete\"", "brinde(5) → \"cobertura\"", "brinde(7) → \"cobertura\"", "brinde(2) → \"nada\"" },
                Harness = "{body}\n= __ret",
                Cases = new[] { "brinde(12) | compras = 12 | \"sorvete\"", "brinde(10) | compras = 10 | \"sorvete\"", "brinde(5) | compras = 5 | \"cobertura\"", "brinde(7) | compras = 7 | \"cobertura\"", "brinde(2) | compras = 2 | \"nada\"" },
                Explanation = "Num if / else if, o primeiro que der verdadeiro ganha. Por isso o teste MAIS exigente (10) vem antes: quem tem 12 compras também tem mais de 5. E 'ou mais' é >=, não >.",
            },
            new CodePuzzle
            {
                Id = "escreve_pares", Kind = PuzzleKind.WriteCode, Client = "Liga de Futebol de Botão", Language = "Java", Tier = 1, Reward = 220, Energy = 25,
                Brief = "\"Regra nova (não pergunte): só gols de número PAR contam. Some os pares da lista!\"",
                Lines = new[]
                {
                    "static int somaPares(int[] nums) {",
                    "    // escreva aqui: some só os números pares",
                    "    return 0;",
                    "}",
                },
                BugLine = 1, BodyLines = 2,
                Fixes = new[]
                {
                    "    int soma = 0;\n    for (int n : nums) {\n        if (n % 2 == 0) {\n            soma += n;\n        }\n    }\n    return soma;",
                    "    int soma = 0;\n    for (int n : nums) {\n        if (n % 2 == 1) {\n            soma += n;\n        }\n    }\n    return soma;",
                    "    int soma = 0;\n    for (int n : nums) {\n        if (n % 2 == 0) {\n            soma = n;\n        }\n    }\n    return soma;",
                },
                Accept = new[] { "    int soma = 0;\n    for (int i = 0; i < nums.length; i++) {\n        if (nums[i] % 2 == 0) soma += nums[i];\n    }\n    return soma;" },
                Tests = new[] { "somaPares({1, 2, 3, 4}) → 6", "somaPares({}) → 0", "somaPares({7, 9}) → 0", "somaPares({2, 8, 3}) → 10" },
                Harness = "{body}\n= __ret",
                Cases = new[] { "somaPares({1, 2, 3, 4}) | nums = [1, 2, 3, 4] | 6", "somaPares({}) | nums = [] | 0", "somaPares({7, 9}) | nums = [7, 9] | 0", "somaPares({2, 8, 3}) | nums = [2, 8, 3] | 10" },
                Explanation = "n % 2 é o resto da divisão por 2: dá 0 nos pares. O acumulador começa em 0 e recebe += (soma), não = (que só guardaria o último par).",
            },
            new CodePuzzle
            {
                Id = "escreve_senha", Kind = PuzzleKind.WriteCode, Client = "App de Namoro Miau Match", Language = "C#", Tier = 2, Reward = 400, Energy = 30,
                Brief = "\"Senha forte = pelo menos 8 caracteres E pelo menos um número. Hoje aceita 'gato' como senha!\"",
                Lines = new[]
                {
                    "static bool SenhaForte(string s)",
                    "{",
                    "    // escreva aqui: 8+ caracteres e pelo menos um dígito",
                    "    return true;",
                    "}",
                },
                BugLine = 2, BodyLines = 2,
                Fixes = new[]
                {
                    "    if (s.Length < 8) return false;\n    foreach (char c in s)\n    {\n        if (char.IsDigit(c)) return true;\n    }\n    return false;",
                    "    if (s.Length < 8) return false;\n    foreach (char c in s)\n    {\n        if (char.IsDigit(c)) return true;\n        else return false;\n    }\n    return false;",
                    "    return s.Length > 8;",
                },
                Accept = new[] { "    return s.Length >= 8 && s.Any(c => char.IsDigit(c));" },
                Tests = new[] { "SenhaForte(\"miau1234\") → true", "SenhaForte(\"gatinhos\") → false", "SenhaForte(\"abc1\") → false", "SenhaForte(\"senhaforte9\") → true" },
                Harness = "{body}\n= __ret",
                Cases = new[] { "SenhaForte(\"miau1234\") | s = \"miau1234\" | true", "SenhaForte(\"gatinhos\") | s = \"gatinhos\" | false", "SenhaForte(\"abc1\") | s = \"abc1\" | false", "SenhaForte(\"senhaforte9\") | s = \"senhaforte9\" | true" },
                Explanation = "Só dá para dizer 'não tem número' depois de olhar TODOS os caracteres: o return false fica depois do foreach. Um else return false dentro do laço desiste já no primeiro caractere.",
            },
            new CodePuzzle
            {
                Id = "escreve_pulapipoca", Kind = PuzzleKind.WriteCode, Client = "Escolinha Pé de Feijão", Language = "Python", Tier = 2, Reward = 380, Energy = 30,
                Brief = "\"Brincadeira da turma: múltiplo de 3 fala 'Pula', de 5 fala 'Pipoca', dos dois fala 'PulaPipoca'. Senão, fala o número.\"",
                Lines = new[]
                {
                    "def pula_pipoca(n):",
                    "    # escreva aqui: \"Pula\", \"Pipoca\", \"PulaPipoca\" ou o número em texto",
                    "    return str(n)",
                },
                BugLine = 1, BodyLines = 2,
                Fixes = new[]
                {
                    "    if n % 15 == 0:\n        return \"PulaPipoca\"\n    elif n % 3 == 0:\n        return \"Pula\"\n    elif n % 5 == 0:\n        return \"Pipoca\"\n    return str(n)",
                    "    if n % 3 == 0:\n        return \"Pula\"\n    elif n % 5 == 0:\n        return \"Pipoca\"\n    elif n % 15 == 0:\n        return \"PulaPipoca\"\n    return str(n)",
                    "    if n % 15 == 0:\n        return \"PulaPipoca\"\n    elif n % 3 == 0:\n        return \"Pula\"\n    elif n % 5 == 0:\n        return \"Pipoca\"\n    return n",
                },
                Accept = new[] { "    if n % 3 == 0 and n % 5 == 0:\n        return \"PulaPipoca\"\n    if n % 3 == 0:\n        return \"Pula\"\n    if n % 5 == 0:\n        return \"Pipoca\"\n    return str(n)" },
                Tests = new[] { "pula_pipoca(3) → \"Pula\"", "pula_pipoca(10) → \"Pipoca\"", "pula_pipoca(30) → \"PulaPipoca\"", "pula_pipoca(7) → \"7\"" },
                Harness = "{body}\n= __ret",
                Cases = new[] { "pula_pipoca(3) | n = 3 | \"Pula\"", "pula_pipoca(10) | n = 10 | \"Pipoca\"", "pula_pipoca(30) | n = 30 | \"PulaPipoca\"", "pula_pipoca(7) | n = 7 | \"7\"" },
                Explanation = "O caso dos DOIS (múltiplo de 3 e de 5, ou seja, de 15) tem que ser testado primeiro: 30 também é múltiplo de 3, e o 'Pula' ganharia. E o número volta como texto: str(n).",
            },
            new CodePuzzle
            {
                Id = "escreve_cofrinho", Kind = PuzzleKind.WriteCode, Client = "Cofrinho Digital PoupaGato", Language = "JavaScript", Tier = 3, Reward = 540, Energy = 35,
                Brief = "\"Quantos meses guardando 'porMes' até chegar na meta? Se porMes for 0 ou menos, devolve -1 (nunca chega).\"",
                Lines = new[]
                {
                    "function mesesParaJuntar(meta, porMes) {",
                    "  // escreva aqui: conte os meses até o total chegar na meta",
                    "  return 0;",
                    "}",
                },
                BugLine = 1, BodyLines = 2,
                Fixes = new[]
                {
                    "  if (porMes <= 0) return -1;\n  let total = 0;\n  let meses = 0;\n  while (total < meta) {\n    total += porMes;\n    meses++;\n  }\n  return meses;",
                    "  let total = 0;\n  let meses = 0;\n  while (total < meta) {\n    total += porMes;\n    meses++;\n  }\n  return meses;",
                    "  if (porMes <= 0) return -1;\n  let total = 0;\n  let meses = 0;\n  while (total <= meta) {\n    total += porMes;\n    meses++;\n  }\n  return meses;",
                },
                Accept = new[] { "  if (porMes <= 0) return -1;\n  return Math.ceil(meta / porMes);" },
                Tests = new[] { "mesesParaJuntar(300, 100) → 3", "mesesParaJuntar(250, 100) → 3", "mesesParaJuntar(0, 50) → 0", "mesesParaJuntar(100, 0) → -1", "mesesParaJuntar(1000, 300) → 4" },
                Harness = "{body}\n= __ret",
                Cases = new[] { "mesesParaJuntar(300, 100) | meta = 300; porMes = 100 | 3", "mesesParaJuntar(250, 100) | meta = 250; porMes = 100 | 3", "mesesParaJuntar(0, 50) | meta = 0; porMes = 50 | 0", "mesesParaJuntar(100, 0) | meta = 100; porMes = 0 | -1", "mesesParaJuntar(1000, 300) | meta = 1000; porMes = 300 | 4" },
                Explanation = "while repete enquanto a condição for verdadeira. Se porMes for 0, o total nunca cresce e o laço não acaba nunca (o app trava). Por isso a guarda vem ANTES do while.",
            },
            // ---------- New challenge types (UI plan, etapa 5) ----------
            new CodePuzzle
            {
                Id = "ordem_saudacao", Kind = PuzzleKind.OrderLines, Client = "Pet Shop Bigode", Language = "Python", Tier = 0, Reward = 90, Energy = 20,
                Brief = "\"Meu sobrinho embaralhou o código da mensagem de boas-vindas. Coloca na ordem?\"",
                Lines = new[]
                {
                    "def saudacao(nome):",
                    "    mensagem = \"Olá, \" + nome + \"!\"",
                    "    return mensagem",
                    "print(saudacao(\"Miau\"))",
                },
                BugLine = 0,
                Fixes = new[] { "-", "--", "---" },
                Explanation = "Primeiro a função é definida (def), depois o corpo dela (indentado) monta e devolve a mensagem. Só então o print pode chamar saudacao(), que já existe.",
            },
            new CodePuzzle
            {
                Id = "completa_desconto", Kind = PuzzleKind.CompleteLine, Client = "Brechó da Vó Lurdes", Language = "JavaScript", Tier = 0, Reward = 100, Energy = 20,
                Brief = "\"A função do desconto ficou pela metade. Falta a última linha!\"",
                Lines = new[]
                {
                    "function precoComDesconto(preco, porcento) {",
                    "  const desconto = preco * porcento / 100;",
                    "  ____",
                    "}",
                    "// precoComDesconto(200, 10) deve dar 180",
                },
                BugLine = 2,
                Fixes = new[] { "  return preco - desconto;", "  return desconto;", "  return preco + desconto;" },
                Accept = new[] { "return preco - preco * porcento / 100;" },
                Harness = "desconto = preco * porcento / 100\n{line}\n= __ret",
                Cases = new[] { "precoComDesconto(200, 10) | preco = 200; porcento = 10 | 180", "precoComDesconto(50, 20) | preco = 50; porcento = 20 | 40" },
                Twist = new Twist
                {
                    Message = "Querido, a Vó Lurdes de novo. Alguém pôs 10% num casaco de pele de R$ 1000 e eu perdi R$ 100! Desconto nunca passa de R$ 50, tá?",
                    Brief = "\"O desconto em reais nunca passa de R$ 50.\"",
                    Fixes = new[] { "  return preco - Math.min(desconto, 50);", "  return Math.min(preco - desconto, 50);", "  return preco - desconto - 50;" },
                    Accept = new[] { "  return preco - Math.min(50, desconto);", "  return desconto > 50 ? preco - 50 : preco - desconto;", "  return preco - (desconto > 50 ? 50 : desconto);" },
                    Harness = "desconto = preco * porcento / 100\n{line}\n= __ret",
                    Cases = new[] { "precoComDesconto(200, 10) | preco = 200; porcento = 10 | 180", "precoComDesconto(1000, 10) | preco = 1000; porcento = 10 | 950", "precoComDesconto(100, 100) | preco = 100; porcento = 100 | 50" },
                    Explanation = "Math.min(desconto, 50) é o teto: até 50 o desconto passa inteiro, acima disso vira 50. Cuidado para pôr o teto no DESCONTO, não no preço final.",
                },
                Explanation = "O desconto de 10% de 200 é 20. O cliente paga o preço MENOS o desconto: 200 - 20 = 180. Devolver só o desconto daria 20, e somar daria 220.",
            },
            new CodePuzzle
            {
                Id = "testes_frete", Kind = PuzzleKind.PassTests, Client = "Loja Sete Vidas", Language = "Python", Tier = 1, Reward = 190, Energy = 25,
                Brief = "\"Compras de R$ 100 ou MAIS têm frete grátis. O cliente de exatos R$ 100 pagou frete!\"",
                Lines = new[]
                {
                    "def frete(total):",
                    "    if total > 100:",
                    "        return 0",
                    "    return 15",
                },
                BugLine = 1,
                Fixes = new[] { "    if total >= 100:", "    if total < 100:", "    if total > 99:" },
                Tests = new[] { "frete(100)   → 0", "frete(99.90) → 15", "frete(250)   → 0" },
                Accept = new[] { "if 100 <= total:", "if not total < 100:" },
                Harness = "{line}\n= 0 if __cond else 15",
                Cases = new[] { "frete(100) | total = 100 | 0", "frete(99.90) | total = 99.90 | 15", "frete(250) | total = 250 | 0" },
                Twist = new Twist
                {
                    Message = "Ah, esqueci! Cliente VIP tem frete grátis SEMPRE, qualquer valor. Já mudei a função para receber vip.",
                    Brief = "\"Agora: frete grátis a partir de R$ 100 OU para cliente VIP.\"",
                    Lines = new[] { "def frete(total, vip):", "    if total > 100:", "        return 0", "    return 15" },
                    Fixes = new[] { "    if total >= 100 or vip:", "    if total >= 100 and vip:", "    if vip:" },
                    Accept = new[] { "    if vip or total >= 100:", "    if total >= 100 or vip == True:", "    if vip or 100 <= total:" },
                    Harness = "{line}\n= 0 if __cond else 15",
                    Cases = new[] { "frete(100, vip=False) | total = 100; vip = False | 0", "frete(30, vip=True) | total = 30; vip = True | 0", "frete(30, vip=False) | total = 30; vip = False | 15", "frete(250, vip=False) | total = 250; vip = False | 0" },
                    Tests = new[] { "frete(100, False) → 0", "frete(30, True)   → 0", "frete(30, False)  → 15", "frete(250, False) → 0" },
                    Explanation = "'ou' (or) vale quando QUALQUER uma das condições é verdadeira. Com 'and', o VIP só ganharia frete grátis comprando R$ 100 também.",
                },
                Explanation = "\"100 ou mais\" inclui o 100: o sinal certo é >=. Com > 99, uma compra de R$ 99,90 também ganharia frete grátis; com <, tudo fica invertido.",
            },
            new CodePuzzle
            {
                Id = "ordem_sql", Kind = PuzzleKind.OrderLines, Client = "Escola Pé de Moleque", Language = "SQL", Tier = 1, Reward = 200, Energy = 25,
                Brief = "\"Quero a lista de aprovados, da maior nota para a menor. As linhas da consulta caíram fora de ordem.\"",
                Lines = new[]
                {
                    "SELECT nome, nota",
                    "FROM alunos",
                    "WHERE nota >= 7",
                    "ORDER BY nota DESC;",
                },
                BugLine = 0,
                Fixes = new[] { "-", "--", "---" },
                Explanation = "Em SQL a ordem das partes é fixa: SELECT (o que mostrar), FROM (de qual tabela), WHERE (o filtro) e por último ORDER BY (a ordenação). DESC = do maior para o menor.",
            },
            new CodePuzzle
            {
                Id = "refatora_adulto", Kind = PuzzleKind.Refactor, Client = "Cinema Gato Preto", Language = "JavaScript", Tier = 1, Reward = 210, Energy = 25,
                Brief = "\"Funciona, mas meu outro dev disse que dá pra escrever em uma linha. Pode deixar mais limpo?\"",
                Lines = new[]
                {
                    "function ehAdulto(idade) {",
                    "  if (idade >= 18) {",
                    "    return true;",
                    "  } else {",
                    "    return false;",
                    "  }",
                    "}",
                },
                BugLine = 0,
                Fixes = new[]
                {
                    "function ehAdulto(idade) {\n  return idade >= 18;\n}",
                    "function ehAdulto(idade) {\n  return idade > 18;\n}",
                    "function ehAdulto(idade) {\n  return idade >= 18 ? false : true;\n}",
                },
                Wrong = new[] { "> 18 deixa de fora quem tem exatamente 18: ehAdulto(18) passa a dar false.", "? false : true inverte a resposta: o adulto vira false e a criança vira true." },
                Explanation = "idade >= 18 já É verdadeiro ou falso, então dá para devolver a comparação direto. Trocar por > muda o resultado para quem tem 18 anos, e o ? false : true inverte a resposta.",
            },
            new CodePuzzle
            {
                Id = "completa_maior", Kind = PuzzleKind.CompleteLine, Client = "Campeonato de Videogame", Language = "Java", Tier = 2, Reward = 360, Energy = 30,
                Brief = "\"Preciso da maior pontuação do campeonato. Falta a linha de dentro do laço.\"",
                Lines = new[]
                {
                    "public static int maior(int[] pontos) {",
                    "    int maior = pontos[0];",
                    "    for (int p : pontos) {",
                    "        ____",
                    "    }",
                    "    return maior;",
                    "}",
                },
                BugLine = 3,
                Fixes = new[] { "        if (p > maior) maior = p;", "        maior = p;", "        if (p < maior) maior = p;" },
                Accept = new[] { "if (p > maior) { maior = p; }", "maior = Math.max(maior, p);", "if (maior < p) maior = p;", "maior = Math.max(p, maior);", "if (maior < p) { maior = p; }", "if (p >= maior) maior = p;" },
                Harness = "maior = pontos[0]\np = pontos[0]\n{line}\np = pontos[1]\n{line}\np = pontos[2]\n{line}\n= maior",
                Cases = new[] { "maior([3, 9, 4]) | pontos = [3, 9, 4] | 9", "maior([8, 2, 5]) | pontos = [8, 2, 5] | 8", "maior([1, 2, 3]) | pontos = [1, 2, 3] | 3" },
                Explanation = "O laço passa por cada pontuação e só troca 'maior' quando encontra uma ainda maior. Sem o if, 'maior' vira só o ÚLTIMO número; com <, vira o menor.",
            },
            new CodePuzzle
            {
                Id = "testes_iniciais", Kind = PuzzleKind.PassTests, Client = "Gráfica Carimbo Feliz", Language = "C#", Tier = 2, Reward = 380, Energy = 30,
                Brief = "\"O crachá mostra as iniciais do nome. Com nome de uma palavra só, o sistema cai!\"",
                Lines = new[]
                {
                    "static string Iniciais(string nome) {",
                    "    var partes = nome.Split(' ');",
                    "    return \"\" + partes[0][0] + partes[1][0];",
                    "}",
                },
                BugLine = 2,
                Fixes = new[]
                {
                    "    return string.Concat(partes.Select(p => p[0]));",
                    "    return \"\" + partes[0][0];",
                    "    return \"\" + partes[1][0] + partes[0][0];",
                },
                Tests = new[] { "Iniciais(\"El Gato\")  → \"EG\"", "Iniciais(\"Miau\")     → \"M\"", "Iniciais(\"Dona Marta Silva\") → \"DMS\"" },
                Accept = new[] { "return string.Concat(partes.Select(x => x[0]));", "return string.Concat(partes.Select(s => s[0]));", "return string.Concat(partes.Select(parte => parte[0]));", "return string.Join(\"\", partes.Select(p => p[0]));", "return new string(partes.Select(p => p[0]).ToArray());" },
                Harness = "partes = nome.Split(' ')\n{line}\n= __ret",
                Cases = new[] { "Iniciais(\"El Gato\") | nome = \"El Gato\" | \"EG\"", "Iniciais(\"Miau\") | nome = \"Miau\" | \"M\"", "Iniciais(\"Dona Marta Silva\") | nome = \"Dona Marta Silva\" | \"DMS\"" },
                Explanation = "O código supunha sempre 2 palavras: com uma só, partes[1] não existe e o programa quebra. Pegando a primeira letra de CADA parte (Select), funciona com 1, 2 ou 3 nomes.",
            },
            new CodePuzzle
            {
                Id = "testes_palindromo", Kind = PuzzleKind.PassTests, Client = "Clube do Livro da Coruja", Language = "Python", Tier = 3, Reward = 520, Energy = 35,
                Brief = "\"O jogo de palíndromos diz que \"Roma me tem amor\" não é palíndromo. É sim!\"",
                Lines = new[]
                {
                    "def eh_palindromo(texto):",
                    "    limpo = texto.replace(\" \", \"\")",
                    "    return limpo == limpo[::-1]",
                },
                BugLine = 1,
                Fixes = new[] { "    limpo = texto.replace(\" \", \"\").lower()", "    limpo = texto.lower()", "    limpo = texto.strip()" },
                Tests = new[] { "eh_palindromo(\"Roma me tem amor\") → True", "eh_palindromo(\"ovo\")  → True", "eh_palindromo(\"gato\") → False" },
                Accept = new[] { "limpo = texto.lower().replace(\" \", \"\")", "limpo = texto.replace(\" \", \"\").casefold()", "limpo = \"\".join(texto.lower().split())", "limpo = texto.casefold().replace(\" \", \"\")" },
                Harness = "{line}\n= limpo == limpo[::-1]",
                Cases = new[] { "eh_palindromo(\"Roma me tem amor\") | texto = \"Roma me tem amor\" | True", "eh_palindromo(\"ovo\") | texto = \"ovo\" | True", "eh_palindromo(\"gato\") | texto = \"gato\" | False" },
                Twist = new Twist
                {
                    Message = "Os sócios começaram a mandar frases com vírgula, tipo \"Anotaram a data, da maratona\". O jogo diz que não é palíndromo!",
                    Brief = "\"Ignorar espaços, maiúsculas E vírgulas.\"",
                    Fixes = new[] { "    limpo = texto.replace(\" \", \"\").replace(\",\", \"\").lower()", "    limpo = texto.replace(\",\", \"\").lower()", "    limpo = texto.replace(\" \", \"\").lower()" },
                    Accept = new[] { "    limpo = texto.lower().replace(\" \", \"\").replace(\",\", \"\")", "    limpo = texto.replace(\",\", \"\").replace(\" \", \"\").lower()" },
                    Harness = "{line}\n= limpo == limpo[::-1]",
                    Cases = new[] { "eh_palindromo(\"Roma me tem amor\") | texto = \"Roma me tem amor\" | True", "eh_palindromo(\"Anotaram a data, da maratona\") | texto = \"Anotaram a data, da maratona\" | True", "eh_palindromo(\"gato, rato\") | texto = \"gato, rato\" | False" },
                    Tests = new[] { "eh_palindromo(\"Roma me tem amor\") → True", "eh_palindromo(\"Anotaram a data, da maratona\") → True", "eh_palindromo(\"gato, rato\") → False" },
                    Explanation = "Dá para encadear: cada .replace() devolve um texto novo, e o próximo método trabalha em cima dele. Tirando espaço, vírgula e maiúsculas, só sobram as letras.",
                },
                Explanation = "\"R\" maiúsculo e \"r\" minúsculo são letras diferentes para o computador, e os espaços também contam. Tirando os espaços E passando tudo para minúsculas, \"romametemamor\" lido de trás para frente é igual.",
            },
            new CodePuzzle
            {
                Id = "refatora_pares", Kind = PuzzleKind.Refactor, Client = "Bingo da Paróquia", Language = "Python", Tier = 3, Reward = 540, Energy = 35,
                Brief = "\"Conta quantos números pares saíram. Funciona, mas está enorme. Dá pra enxugar?\"",
                Lines = new[]
                {
                    "def contar_pares(numeros):",
                    "    contador = 0",
                    "    for n in numeros:",
                    "        if n % 2 == 0:",
                    "            contador = contador + 1",
                    "    return contador",
                },
                BugLine = 0,
                Fixes = new[]
                {
                    "def contar_pares(numeros):\n    return sum(1 for n in numeros if n % 2 == 0)",
                    "def contar_pares(numeros):\n    return sum(n for n in numeros if n % 2 == 0)",
                    "def contar_pares(numeros):\n    return len(numeros) // 2",
                },
                Wrong = new[] { "sum(n ...) soma os VALORES dos pares: [2, 4] daria 6, não 2.", "len // 2 chuta metade da lista: [2, 4, 6] tem 3 pares e daria 1." },
                Explanation = "sum(1 for ...) soma 1 para cada número par: é a mesma contagem, numa linha. Somar n somaria os VALORES dos pares (não a quantidade), e len // 2 só chuta metade da lista.",
            },
            // ---------- Code review: the client sends code someone else wrote; mark each problem and comment it ----------
            Review(new CodePuzzle
            {
                Id = "revisa_banho", Client = "Pet Shop Bigode", Language = "Python", Tier = 0, Reward = 130, Energy = 20,
                Brief = "\"Meu sobrinho fez o preço do banho e disse que está pronto. Revisa antes de eu usar? Tem 2 problemas.\"",
                Lines = new[]
                {
                    "def preco_banho(peso, tosa):",
                    "    preco = 30",
                    "    if peso > 10:",
                    "        preco = preco + 15",
                    "    if tosa = True:",
                    "        preco + 20",
                    "    return preco",
                },
                Issues = new[]
                {
                    new ReviewIssue { Line = 4, Tag = "= em vez de ==",
                        Fix = "    if tosa == True:", Accept = new[] { "    if tosa:" }, Harness = "{line}\n= __cond",
                        Cases = new[] { "com tosa → cobra | tosa = True | True", "sem tosa → não cobra | tosa = False | False" }, Comments = new[]
                    {
                        "Um = só é atribuição. Para comparar é == (ou só \"if tosa:\").",
                        "O if precisa de parênteses: if (tosa = True):",
                        "True tem que ir entre aspas: \"True\".",
                    }, Wrong = new[] { "Python não pede parênteses no if, e eles não mudam nada: o = continua sendo atribuição.", "Entre aspas vira o TEXTO \"True\", que não é o valor True. O problema é o = sozinho." } },
                    new ReviewIssue { Line = 5, Tag = "a soma se perde",
                        Fix = "        preco = preco + 20", Accept = new[] { "        preco += 20" }, Harness = "{line}\n= preco",
                        Cases = new[] { "banho 30 + tosa | preco = 30 | 50", "banho 45 + tosa | preco = 45 | 65" }, Comments = new[]
                    {
                        "A conta é feita e jogada fora. Faltou guardar: preco = preco + 20.",
                        "O 20 deveria ser 20.0 para dar certo.",
                        "Faltou um print(preco) aqui.",
                    }, Wrong = new[] { "20 ou 20.0 tanto faz: o resultado da conta nem é guardado.", "print só mostraria a conta na tela. O preco continuaria sem os 20." } },
                },
                Explanation = "Revisar é ler o código como o computador lê: \"=\" guarda um valor e \"==\" compara. E uma conta solta (preco + 20) é calculada e esquecida se ninguém guarda o resultado.",
            }),
            Review(new CodePuzzle
            {
                Id = "revisa_login", Client = "Loja Gatonet", Language = "JavaScript", Tier = 1, Reward = 230, Energy = 25,
                Brief = "\"O dev antigo fez o login da loja. Funciona! Mas quero uma revisão antes de publicar. Achei 2 coisas estranhas.\"",
                Lines = new[]
                {
                    "const SENHA_ADMIN = \"gato123\";",
                    "",
                    "function login(usuario, senha) {",
                    "  if (usuario === \"admin\" && senha === SENHA_ADMIN) {",
                    "    return true;",
                    "  }",
                    "  console.log(\"senha errada: \" + senha);",
                    "  return false;",
                    "}",
                },
                Issues = new[]
                {
                    new ReviewIssue { Line = 0, Tag = "senha no código", Comments = new[]
                    {
                        "A senha está escrita no código: quem abrir o arquivo (ou o GitHub) vê. Guarde fora do código e com hash.",
                        "Troque const por let, senão a senha não pode mudar.",
                        "A senha é curta: coloque mais números nela.",
                    }, Wrong = new[] { "let só deixa trocar o valor. A senha continua escrita no código para quem abrir o arquivo.", "Uma senha longa no código continua no código: o problema é onde ela fica, não o tamanho." } },
                    new ReviewIssue { Line = 6, Tag = "senha no log", Comments = new[]
                    {
                        "Nunca escreva a senha no log: quem lê os logs descobre a senha das pessoas.",
                        "Use console.error em vez de console.log.",
                        "Faltou um return antes do console.log.",
                    }, Wrong = new[] { "console.error também grava a senha no log. Só muda a cor da linha.", "O return false já vem depois. O problema não é a ordem, é a senha indo para o log." } },
                },
                Explanation = "Código que funciona ainda pode ser perigoso. Segredo não fica no código-fonte, e senha digitada não vai para log nenhum, nem quando está errada (as pessoas erram por uma letra).",
            }),
            Review(new CodePuzzle
            {
                Id = "revisa_estoque", Client = "Aquário do Seu Bagre", Language = "Java", Tier = 1, Reward = 240, Energy = 25,
                Brief = "\"O sistema de estoque às vezes trava e às vezes diz que nada acabou. Revisa o código do estagiário? São 2 problemas.\"",
                Lines = new[]
                {
                    "public int totalEstoque(int[] qtd) {",
                    "    int total = 0;",
                    "    for (int i = 0; i <= qtd.length; i++) {",
                    "        total += qtd[i];",
                    "    }",
                    "    return total;",
                    "}",
                    "",
                    "public boolean acabou(String status) {",
                    "    return status == \"esgotado\";",
                    "}",
                },
                Issues = new[]
                {
                    new ReviewIssue { Line = 2, Tag = "passa do fim",
                        Fix = "    for (int i = 0; i < qtd.length; i++) {", Accept = new[] { "    for (int i = 0; i <= qtd.length - 1; i++) {" },
                        Harness = "total = 0\n{line}\neach: total += qtd[i]\n= total",
                        Cases = new[] { "{3, 5, 2} → 10 | qtd = [3, 5, 2] | 10", "{7} → 7 | qtd = [7] | 7" }, Comments = new[]
                    {
                        "Com <= o laço vai até qtd.length, que não existe (o último é length - 1). Dá ArrayIndexOutOfBounds. Use <.",
                        "O i deveria começar em 1.",
                        "Faltou o tipo long no total.",
                    }, Wrong = new[] { "Começar em 1 pula a primeira quantidade (índice 0), e o <= ainda passa do fim.", "long aguenta números maiores, mas o laço continua lendo uma posição que não existe." } },
                    new ReviewIssue { Line = 9, Tag = "== em String",
                        Fix = "    return \"esgotado\".equals(status);", Accept = new[] { "    return status.equals(\"esgotado\");" }, Harness = "{line}\n= __ret",
                        Cases = new[] { "\"esgotado\" vindo do banco → true | status = new String(\"esgotado\") | true", "\"ok\" → false | status = new String(\"ok\") | false" }, Comments = new[]
                    {
                        "Em Java, == compara se é o MESMO objeto, não o texto. Use \"esgotado\".equals(status).",
                        "Faltou o ponto e vírgula depois do return.",
                        "boolean não pode ser devolvido por um return.",
                    }, Wrong = new[] { "O ponto e vírgula está lá. O problema é o ==, que compara objetos e não o texto.", "Um método boolean devolve true ou false normalmente. O que falha é o == entre Strings." } },
                },
                Explanation = "Listas começam no 0, então o último índice é length - 1. E em Java texto se compara com equals(): == só diz se são o mesmo objeto na memória, e um texto vindo do banco quase nunca é.",
            }),
            Review(new CodePuzzle
            {
                Id = "revisa_pacientes", Client = "Clínica Veterinária Bigodes", Language = "C#", Tier = 2, Reward = 420, Energy = 30,
                Brief = "\"A busca de pacientes ficou lenta e um cliente digitou umas coisas estranhas no campo de nome. Revisa? 2 problemas.\"",
                Lines = new[]
                {
                    "public List<Pet> Buscar(string nome)",
                    "{",
                    "    var sql = \"SELECT * FROM pets WHERE nome = '\" + nome + \"'\";",
                    "    var pets = db.Query<Pet>(sql);",
                    "    var resultado = new List<Pet>();",
                    "    foreach (var p in db.Query<Pet>(\"SELECT * FROM pets\"))",
                    "        if (p.Ativo && pets.Contains(p))",
                    "            resultado.Add(p);",
                    "    return resultado;",
                    "}",
                },
                Issues = new[]
                {
                    new ReviewIssue { Line = 2, Tag = "injeção de SQL", Comments = new[]
                    {
                        "Colar o texto do usuário dentro do SQL abre injeção de SQL (nome = \"' OR 1=1 --\"). Use parâmetro: WHERE nome = @nome.",
                        "Use aspas duplas no SQL em vez de simples.",
                        "SELECT * é proibido em C#.",
                    }, Wrong = new[] { "Trocar as aspas não impede a injeção: o texto do usuário continua colado no SQL.", "SELECT * funciona em C#. O perigo é o nome do usuário colado direto no comando." } },
                    new ReviewIssue { Line = 5, Tag = "busca a tabela inteira", Comments = new[]
                    {
                        "Traz TODOS os pets do banco para filtrar na memória. Filtre no próprio SQL: WHERE nome = @nome AND ativo = 1.",
                        "foreach não funciona com List, troque por for.",
                        "Faltou as chaves { } no foreach.",
                    }, Wrong = new[] { "foreach funciona com List. O problema é trazer a tabela inteira para filtrar no código.", "Sem chaves vale só a linha de baixo, e aqui é isso mesmo. O problema é buscar todos os pets." } },
                },
                Explanation = "Dado do usuário nunca entra colado no SQL: vai como parâmetro, e o banco trata como texto. E quem filtra é o banco: buscar a tabela toda para filtrar no código fica mais lento a cada pet novo.",
            }),
            Review(new CodePuzzle
            {
                Id = "revisa_vips", Client = "Sushi do Gato Preto", Language = "Python", Tier = 2, Reward = 400, Energy = 30,
                Brief = "\"Com 50 mil pedidos, o relatório de VIPs demora 10 minutos e às vezes quebra. Revisa? São 2 problemas.\"",
                Lines = new[]
                {
                    "def pedidos_vip(pedidos, vips):",
                    "    resultado = []",
                    "    for p in pedidos:",
                    "        for v in vips:",
                    "            if p[\"cliente\"] == v:",
                    "                resultado.append(p)",
                    "    return resultado",
                    "",
                    "def ticket_medio(valores):",
                    "    return sum(valores) / len(valores)",
                },
                Issues = new[]
                {
                    new ReviewIssue { Line = 3, Tag = "laço dentro de laço", Comments = new[]
                    {
                        "Para cada pedido percorre a lista inteira de VIPs. Transforme vips em set e use \"if p['cliente'] in vips_set\".",
                        "Troque o for por while, que é mais rápido.",
                        "v é um nome curto demais, isso deixa o código lento.",
                    }, Wrong = new[] { "while faz o mesmo trabalho que o for. O lento é um laço dentro do outro.", "O nome da variável não muda a velocidade. O que pesa é percorrer todos os VIPs para cada pedido." } },
                    new ReviewIssue { Line = 9, Tag = "divide por zero",
                        Fix = "    return sum(valores) / len(valores) if valores else 0",
                        Accept = new[] { "    return 0 if not valores else sum(valores) / len(valores)", "    return sum(valores) / len(valores) if len(valores) > 0 else 0" },
                        Harness = "{line}\n= __ret", Cases = new[] { "[10, 20] → 15 | valores = [10, 20] | 15", "[] → 0 | valores = [] | 0" }, Comments = new[]
                    {
                        "Se a lista vier vazia, len é 0 e dá ZeroDivisionError. Trate o caso vazio antes (ex.: devolver 0).",
                        "Use // para a divisão dar certo.",
                        "sum não funciona com listas de números decimais.",
                    }, Wrong = new[] { "// também divide por len, que continua 0: o erro fica, e ainda some com os centavos.", "sum funciona com decimais. O erro aparece quando a lista vem vazia." } },
                },
                Explanation = "Um for dentro de outro multiplica o trabalho: 50 mil pedidos × mil VIPs = 50 milhões de comparações. Um set responde \"está aqui?\" de uma vez. E toda divisão pergunta: e se o divisor for zero?",
            }),
            Review(new CodePuzzle
            {
                Id = "revisa_carrinho", Client = "Mercadinho Peixe Fresco", Language = "JavaScript", Tier = 3, Reward = 560, Energy = 35,
                Brief = "\"Todo mundo ganha desconto, o total sai estranho e um item some da conta. Revisa o carrinho? 3 problemas.\"",
                Lines = new[]
                {
                    "function totalCarrinho(itens, cupom) {",
                    "  let total = 0;",
                    "  for (let i = 1; i < itens.length; i++) {",
                    "    total += itens[i].preco * itens[i].qtd;",
                    "  }",
                    "  if (cupom = \"MIAU10\") {",
                    "    total = total * 0.9;",
                    "  }",
                    "  const final = total.toFixed(2);",
                    "  return final;",
                    "}",
                },
                Issues = new[]
                {
                    new ReviewIssue { Line = 2, Tag = "pula o 1º item",
                        Fix = "  for (let i = 0; i < itens.length; i++) {", Harness = "total = 0\n{line}\neach: total += itens[i]\n= total",
                        Cases = new[] { "3 itens → soma os 3 | itens = [10, 20, 5] | 35", "1 item → conta ele | itens = [8] | 8" }, Comments = new[]
                    {
                        "O i começa em 1, então o primeiro item (índice 0) nunca entra na conta. Comece em 0.",
                        "Troque let por var no for.",
                        "Use <= para pegar o último item.",
                    }, Wrong = new[] { "let ou var, o i continua começando em 1 e pulando o primeiro item.", "Com <= o laço passa do fim da lista. O item que falta é o primeiro, não o último." } },
                    new ReviewIssue { Line = 5, Tag = "= dá desconto a todos",
                        Fix = "  if (cupom === \"MIAU10\") {", Accept = new[] { "  if (cupom == \"MIAU10\") {", "  if (\"MIAU10\" === cupom) {" }, Harness = "{line}\n= __cond",
                        Cases = new[] { "cupom MIAU10 → desconto | cupom = \"MIAU10\" | true", "sem cupom → sem desconto | cupom = \"\" | false" }, Comments = new[]
                    {
                        "cupom = \"MIAU10\" GUARDA o texto (e ele é verdadeiro): todo mundo ganha desconto. Compare com ===.",
                        "Faltou o else depois do if.",
                        "O cupom deveria estar em minúsculas.",
                    }, Wrong = new[] { "Um else não resolve: com = o if é sempre verdadeiro e todo mundo ganha desconto.", "Minúscula ou maiúscula, o = guarda o texto em vez de comparar." } },
                    new ReviewIssue { Line = 8, Tag = "toFixed devolve texto",
                        Fix = "  const final = total;", Accept = new[] { "  const final = Math.round(total * 100) / 100;" }, Harness = "{line}\n= final",
                        Cases = new[] { "total 90 → o número 90 | total = 90 | 90", "total 12.5 → o número 12.5 | total = 12.5 | 12.5" }, Comments = new[]
                    {
                        "toFixed devolve uma string: quem somar depois ganha \"90.00\" + 5 = \"90.005\". Devolva o número e formate só na tela.",
                        "toFixed(2) arredonda para 2 itens.",
                        "const não pode receber o resultado de uma função.",
                    }, Wrong = new[] { "O 2 do toFixed(2) são casas decimais, não itens. E ele devolve texto: esse é o problema.", "const pode receber o resultado de uma função. O problema é que toFixed devolve texto." } },
                },
                Explanation = "Três clássicos: começar a contar do 1, usar = no lugar de === (o if fica sempre verdadeiro) e misturar número com texto. Na revisão, leia cada linha perguntando \"e se...?\".",
            }),
            // ---- Mais pedidos (dezembro) ----
            new CodePuzzle
            {
                Id = "pousada", Client = "Pousada Sete Vidas", Language = "Python", Tier = 0, Reward = 100, Energy = 20,
                Brief = "\"3 diárias de R$ 100 deram R$ 103 na conta. Assim eu vou à falência!\"",
                Lines = new[]
                {
                    "def total_estadia(diarias, preco):",
                    "    total = diarias + preco",
                    "    return total",
                    "",
                    "print(total_estadia(3, 100))  # 103?!",
                },
                BugLine = 1,
                Fixes = new[] { "    total = diarias * preco", "    total = diarias + preco * 2", "    total = preco" },
                Accept = new[] { "total = preco * diarias" },
                Harness = "{line}\n= total",
                Cases = new[] { "total_estadia(3, 100) | diarias = 3; preco = 100 | 300", "total_estadia(1, 80) | diarias = 1; preco = 80 | 80", "total_estadia(5, 120) | diarias = 5; preco = 120 | 600" },
                Twist = new Twist
                {
                    Message = "Deu certo! Agora uma promoção: quem fica 7 diárias ou mais ganha 10% de desconto no total. Dá pra fazer?",
                    Brief = "\"7 diárias ou mais: 10% de desconto no total.\"",
                    Fixes = new[] { "    total = diarias * preco * (0.9 if diarias >= 7 else 1)", "    total = diarias * preco * 0.9", "    total = diarias * preco * (0.9 if diarias > 7 else 1)" },
                    Accept = new[] { "    total = diarias * preco * 0.9 if diarias >= 7 else diarias * preco", "    total = diarias * preco * 0.9 if 7 <= diarias else diarias * preco", "    total = diarias * preco if diarias < 7 else diarias * preco * 0.9", "    total = diarias * preco * (0.9 if 7 <= diarias else 1)" },
                    Harness = "{line}\n= total",
                    Cases = new[] { "total_estadia(7, 100) | diarias = 7; preco = 100 | 630", "total_estadia(3, 100) | diarias = 3; preco = 100 | 300", "total_estadia(10, 50) | diarias = 10; preco = 50 | 450" },
                    Explanation = "O 'x if condição else y' do Python escolhe um dos dois valores numa linha só. 'A partir de 7' inclui o 7, então é >=. Multiplicar por 0.9 é o mesmo que tirar 10%.",
                },
                Explanation = "Total da estadia é diárias VEZES preço. Com +, o código somava os dois números: 3 + 100 = 103.",
            },
            new CodePuzzle
            {
                Id = "cineminha", Client = "Cineminha do Bairro", Language = "JavaScript", Tier = 0, Reward = 110, Energy = 20,
                Brief = "\"Meia-entrada: até 12 anos ou a partir de 60. Uma criança de 12 e um senhor de 60 pagaram inteira!\"",
                Lines = new[]
                {
                    "function precoIngresso(idade) {",
                    "  if (idade < 12 || idade > 60) {",
                    "    return 10; // meia",
                    "  }",
                    "  return 20;",
                    "}",
                },
                BugLine = 1,
                Fixes = new[] { "  if (idade <= 12 || idade >= 60) {", "  if (idade <= 12 && idade >= 60) {", "  if (idade >= 12 || idade <= 60) {" },
                Accept = new[] { "if (idade <= 12 || 60 <= idade) {", "if (idade < 13 || idade > 59) {", "if (idade >= 60 || idade <= 12) {" },
                Harness = "{line}\n= __cond",
                Cases = new[] { "12 anos → meia | idade = 12 | true", "60 anos → meia | idade = 60 | true", "30 anos → inteira | idade = 30 | false", "5 anos → meia | idade = 5 | true" },
                Explanation = "'Até 12' e 'a partir de 60' incluem o próprio número: os sinais certos são <= e >=. E é || (ou): basta uma das condições valer. Ninguém tem até 12 E mais de 60 ao mesmo tempo.",
            },
            new CodePuzzle
            {
                Id = "ordem_flores", Kind = PuzzleKind.OrderLines, Client = "Floricultura Pétala", Language = "JavaScript", Tier = 0, Reward = 90, Energy = 20,
                Brief = "\"O código que lista as flores da vitrine ficou todo embaralhado. Põe na ordem?\"",
                Lines = new[]
                {
                    "const flores = [\"rosa\", \"tulipa\"];",
                    "flores.push(\"girassol\");",
                    "for (const flor of flores) {",
                    "  console.log(flor);",
                    "}",
                },
                BugLine = 0,
                Fixes = new[] { "-", "--", "---" },
                Explanation = "A lista nasce primeiro (const). Depois o push põe o girassol no fim. Só então o for passa por cada flor, e o } fecha o laço por último.",
            },
            new CodePuzzle
            {
                Id = "completa_estoque", Kind = PuzzleKind.CompleteLine, Client = "Papelaria Lápis de Cor", Language = "C#", Tier = 1, Reward = 200, Energy = 25,
                Brief = "\"Quero saber quantos produtos estão acabando: 5 unidades ou menos. Falta a linha de dentro do laço.\"",
                Lines = new[]
                {
                    "int ContarAcabando(int[] estoque)",
                    "{",
                    "    int acabando = 0;",
                    "    foreach (int qtd in estoque)",
                    "    {",
                    "        ____",
                    "    }",
                    "    return acabando;",
                    "}",
                },
                BugLine = 5,
                Fixes = new[] { "        if (qtd <= 5) acabando++;", "        if (qtd < 5) acabando++;", "        acabando += qtd;" },
                Accept = new[] { "if (qtd <= 5) { acabando++; }", "if (qtd <= 5) acabando += 1;", "if (5 >= qtd) acabando++;", "if (qtd < 6) acabando++;", "if (qtd <= 5) { acabando += 1; }" },
                Harness = "acabando = 0\nqtd = estoque[0]\n{line}\nqtd = estoque[1]\n{line}\nqtd = estoque[2]\n{line}\n= acabando",
                Cases = new[] { "ContarAcabando({3, 10, 5}) | estoque = [3, 10, 5] | 2", "ContarAcabando({20, 8, 6}) | estoque = [20, 8, 6] | 0", "ContarAcabando({0, 1, 50}) | estoque = [0, 1, 50] | 2" },
                Explanation = "É o padrão do contador: soma 1 só quando o item passa no teste. '5 ou menos' inclui o 5, então é <=. Somar qtd juntaria as unidades, não os produtos.",
            },
            new CodePuzzle
            {
                Id = "testes_voto", Kind = PuzzleKind.PassTests, Client = "Grêmio Estudantil Miau", Language = "Java", Tier = 1, Reward = 210, Energy = 25,
                Brief = "\"Na eleição do grêmio vota quem tem 16 anos ou mais. Os testes estão falhando!\"",
                Lines = new[]
                {
                    "public static boolean podeVotar(int idade) {",
                    "    return idade > 16;",
                    "}",
                },
                BugLine = 1,
                Fixes = new[] { "    return idade >= 16;", "    return idade == 16;", "    return idade > 15 && idade < 18;" },
                Tests = new[] { "podeVotar(16) → true", "podeVotar(15) → false", "podeVotar(40) → true" },
                Accept = new[] { "return idade > 15;", "return 16 <= idade;", "return !(idade < 16);" },
                Harness = "{line}\n= __ret",
                Cases = new[] { "podeVotar(16) | idade = 16 | true", "podeVotar(15) | idade = 15 | false", "podeVotar(40) | idade = 40 | true" },
                Explanation = "'16 ou mais' inclui o próprio 16: é >=. Os testes mostram os limites (15 e 16) porque é na borda que esse tipo de bug se esconde.",
            },
            new CodePuzzle
            {
                Id = "ranking_sql", Client = "Sorveteria Gelato Miau (de novo)", Language = "SQL", Tier = 1, Reward = 220, Energy = 25,
                Brief = "\"Quero o ranking dos sabores com o MAIS vendido em cima. Está saindo ao contrário!\"",
                Lines = new[]
                {
                    "SELECT nome, vendas",
                    "FROM sabores",
                    "ORDER BY vendas;",
                },
                BugLine = 2,
                Fixes = new[] { "ORDER BY vendas DESC;", "ORDER BY nome;", "ORDER BY vendas ASC;" },
                Accept = new[] { "ORDER BY vendas DESC" },
                Wrong = new[] { "ORDER BY nome ordena em ordem alfabética: Chocolate, Limão, Morango. O mais vendido sai em cima só por sorte.", "ASC é o padrão (do menor para o maior): é exatamente o ranking ao contrário que o cliente reclamou." },
                Explanation = "ORDER BY ordena do menor para o maior se você não disser nada (é o ASC). DESC inverte: o maior vem primeiro.",
            },
            new CodePuzzle
            {
                Id = "pagina_js", Client = "Livraria Orelha de Gato", Language = "JavaScript", Tier = 2, Reward = 370, Energy = 30,
                Brief = "\"A página 1 do site mostra os livros da página 2! E os 10 primeiros livros sumiram.\"",
                Lines = new[]
                {
                    "// as páginas começam em 1, com 10 livros cada",
                    "function pagina(livros, numero, tamanho) {",
                    "  const inicio = numero * tamanho;",
                    "  return livros.slice(inicio, inicio + tamanho);",
                    "}",
                },
                BugLine = 2,
                Fixes = new[] { "  const inicio = (numero - 1) * tamanho;", "  const inicio = numero * tamanho - 1;", "  const inicio = numero - 1 * tamanho;" },
                Accept = new[] { "const inicio = numero * tamanho - tamanho;", "const inicio = tamanho * (numero - 1);" },
                Harness = "{line}\n= inicio",
                Cases = new[] { "página 1 começa no livro 0 | numero = 1; tamanho = 10 | 0", "página 3 começa no livro 20 | numero = 3; tamanho = 10 | 20", "página 2 de 5 em 5 | numero = 2; tamanho = 5 | 5" },
                Explanation = "A lista começa no índice 0, mas as páginas começam em 1. Por isso desconta 1 da página antes de multiplicar: página 1 → início 0. E os parênteses importam: sem eles, a multiplicação acontece antes da subtração.",
            },
            new CodePuzzle
            {
                Id = "escreve_multa", Kind = PuzzleKind.WriteCode, Client = "Biblioteca Municipal", Language = "Java", Tier = 2, Reward = 390, Energy = 30,
                Brief = "\"Multa por atraso: R$ 2 por dia, mas nunca mais que R$ 20. Escreve essa função pra mim?\"",
                Lines = new[]
                {
                    "public static int multa(int diasAtraso) {",
                    "    // escreva aqui: 2 reais por dia de atraso, no máximo 20",
                    "    return 0;",
                    "}",
                },
                BugLine = 1, BodyLines = 2,
                Fixes = new[]
                {
                    "    int valor = diasAtraso * 2;\n    if (valor > 20) {\n        valor = 20;\n    }\n    return valor;",
                    "    int valor = diasAtraso * 2;\n    return valor;",
                    "    int valor = diasAtraso * 2;\n    if (valor < 20) {\n        valor = 20;\n    }\n    return valor;",
                },
                Accept = new[] { "    return Math.min(diasAtraso * 2, 20);" },
                Tests = new[] { "multa(0) → 0", "multa(3) → 6", "multa(10) → 20", "multa(15) → 20" },
                Harness = "{body}\n= __ret",
                Cases = new[] { "multa(0) | diasAtraso = 0 | 0", "multa(3) | diasAtraso = 3 | 6", "multa(10) | diasAtraso = 10 | 20", "multa(15) | diasAtraso = 15 | 20" },
                Explanation = "Primeiro calcula a multa normal; depois um if põe o teto: se passou de 20, vira 20. Math.min(conta, 20) faz o mesmo numa linha, porque fica com o MENOR dos dois.",
            },
            Review(new CodePuzzle
            {
                Id = "revisa_reserva", Client = "Restaurante Bigode de Ouro", Language = "JavaScript", Tier = 2, Reward = 410, Energy = 30,
                Brief = "\"O estagiário fez a reserva de mesas. Já reservaram a MESMA mesa duas vezes. Revisa? Tem 2 problemas.\"",
                Lines = new[]
                {
                    "function reservar(mesas, pessoas) {",
                    "  for (let i = 0; i < mesas.length; i++) {",
                    "    if (mesas[i].lugares >= pessoas) {",
                    "      mesas[i].livre = false;",
                    "      return mesas[i].numero;",
                    "    }",
                    "  }",
                    "  return mesas[0].numero;",
                    "}",
                },
                Issues = new[]
                {
                    new ReviewIssue { Line = 2, Tag = "não vê se está livre", Comments = new[]
                    {
                        "Só olha os lugares, não se a mesa está livre: reserva de novo uma mesa ocupada. Confira mesas[i].livre também.",
                        "Use > em vez de >=, senão a mesa fica apertada.",
                        "Troque let por const no for.",
                    }, Wrong = new[] { "Mesa de 4 lugares serve para 4 pessoas: o >= está certo. O que falta é ver se ela está livre.", "const não deixa o i mudar, e o for quebraria. O problema é reservar mesa ocupada." } },
                    new ReviewIssue { Line = 7, Tag = "sem mesa, dá a primeira", Comments = new[]
                    {
                        "Se nenhuma mesa serve, devolve a mesa 1 mesmo assim (que pode estar ocupada ou ser pequena). Devolva null e avise o cliente.",
                        "Deveria ser mesas[1], porque a 0 é a do balcão.",
                        "Faltou um console.log antes do return.",
                    }, Wrong = new[] { "Trocar de mesa fixa não resolve: qualquer mesa devolvida ali pode estar ocupada ou ser pequena demais.", "Um log não muda o que a função devolve: o cliente continua recebendo uma mesa que não serve." } },
                },
                Explanation = "Revisar é perguntar \"e se...?\": e se a mesa já está ocupada? E se nenhuma mesa serve? Quando não há resposta boa, devolver null (\"não tem\") é mais honesto do que inventar uma mesa.",
            }),
            new CodePuzzle
            {
                Id = "refatora_desconto", Kind = PuzzleKind.Refactor, Client = "Loja de Games Respawn", Language = "Python", Tier = 2, Reward = 380, Energy = 30,
                Brief = "\"Desconto para estudante ou para quem tem 65 anos ou mais. Funciona, mas está comprido. Enxuga?\"",
                Lines = new[]
                {
                    "def tem_desconto(idade, estudante):",
                    "    if estudante == True:",
                    "        return True",
                    "    if idade >= 65:",
                    "        return True",
                    "    return False",
                },
                BugLine = 0,
                Fixes = new[]
                {
                    "def tem_desconto(idade, estudante):\n    return estudante or idade >= 65",
                    "def tem_desconto(idade, estudante):\n    return estudante and idade >= 65",
                    "def tem_desconto(idade, estudante):\n    return estudante or idade > 65",
                },
                Wrong = new[] { "Com and, só ganharia desconto quem é estudante E tem 65 anos ou mais. Os dois ifs separados eram um OU.", "> 65 deixa de fora quem tem exatamente 65, que antes ganhava desconto." },
                Explanation = "Dois ifs que devolvem True, um depois do outro, são um 'ou': basta um valer. 'estudante or idade >= 65' já é verdadeiro ou falso, então pode ser devolvido direto.",
            },
            new CodePuzzle
            {
                Id = "carrinho_padrao", Client = "Peixaria Online Maré Cheia", Language = "Python", Tier = 3, Reward = 540, Energy = 35,
                Brief = "\"O carrinho de um cliente aparece com os peixes de OUTRO cliente! Ninguém entende.\"",
                Lines = new[]
                {
                    "def adicionar_item(item, carrinho=[]):",
                    "    carrinho.append(item)",
                    "    return carrinho",
                    "",
                    "ana = adicionar_item(\"tilápia\")",
                    "bia = adicionar_item(\"salmão\")  # ['tilápia', 'salmão'] ?!",
                },
                BugLine = 1,
                Fixes = new[] { "    carrinho = carrinho + [item]", "    carrinho.insert(0, item)", "    carrinho.append(item); carrinho.sort()" },
                Accept = new[] { "carrinho = [*carrinho, item]", "carrinho = list(carrinho) + [item]", "carrinho = carrinho[:] + [item]" },
                Wrong = new[] { "insert também mexe na MESMA lista padrão: a Bia continua recebendo a tilápia da Ana (só que no fim).", "Ordenar não separa os carrinhos: o append continua mexendo na lista que todo mundo compartilha." },
                Explanation = "O [] padrão é criado UMA vez, quando a função é definida, e toda chamada sem carrinho usa a mesma lista. append altera essa lista; carrinho + [item] cria uma lista nova a cada vez. (O jeito clássico é carrinho=None e criar a lista dentro da função.)",
            },
        };

        // Review puzzles keep BugLine/Fixes pointing at the first problem, so code that reads them still works.
        static CodePuzzle Review(CodePuzzle p)
        {
            p.Kind = PuzzleKind.Review;
            p.BugLine = p.Issues[0].Line;
            p.Fixes = p.Issues[0].Comments;
            return p;
        }

        public static readonly Lesson[] Lessons =
        {
            new Lesson
            {
                Title = "1. Tipos: texto x número",
                Body = "Todo valor tem um tipo. \"10\" (com aspas) é TEXTO, 10 é NÚMERO.\n\nTexto + texto junta: \"2\" + \"2\" = \"22\".\nNúmero + número soma: 2 + 2 = 4.\n\nDados que vêm de formulários e do teclado quase sempre chegam como texto. Converta antes de fazer conta: Number(\"10\") em JavaScript, int(\"10\") em Python.",
                Quiz = new[]
                {
                    new Question { Text = "Em JavaScript, quanto é \"2\" + 2 ?", Options = new[] { "\"22\"", "4", "Erro" }, Why = "Com texto no meio, o + junta em vez de somar." },
                    new Question { Text = "Como transformar o texto \"10\" em número no Python?", Options = new[] { "int(\"10\")", "\"10\".numero()", "num(\"10\")" }, Why = "int() converte texto para número inteiro." },
                },
            },
            new Lesson
            {
                Title = "2. Comparar x atribuir",
                Body = "Um = guarda um valor: x = 5 (x agora vale 5).\n\nPara comparar:\n• Python e C#: ==\n• JavaScript: === (compara valor E tipo)\n\nErro clássico: if (x = 5) não pergunta nada, ele muda o x e quase sempre passa!",
                Quiz = new[]
                {
                    new Question { Text = "Em JavaScript, qual operador compara valor e tipo?", Options = new[] { "===", "=", "=>" }, Why = "=== não converte tipos antes de comparar." },
                    new Question { Text = "O que if (status = \"pago\") faz em JavaScript?", Options = new[] { "Muda status para \"pago\" e entra no if", "Compara status com \"pago\"", "Dá erro e o programa para" }, Why = "Um = só atribui. O valor \"pago\" conta como verdadeiro." },
                },
            },
            new Lesson
            {
                Title = "3. Loops e arrays",
                Body = "Arrays começam no índice 0. Um array com 5 itens vai do índice 0 ao 4.\n\nfor (let i = 0; i < lista.length; i++) percorre tudo certinho. Com <= você passa do fim.\n\nNum while, algo DENTRO do loop precisa mudar a condição. Senão ele roda para sempre (loop infinito).",
                Quiz = new[]
                {
                    new Question { Text = "Um array com 5 itens tem índices de...", Options = new[] { "0 a 4", "1 a 5", "0 a 5" }, Why = "Começa em 0, então o último é tamanho - 1." },
                    new Question { Text = "while (vidas > 0) { vidas++; } faz o quê?", Options = new[] { "Roda para sempre", "Roda 3 vezes", "Não roda nenhuma vez" }, Why = "vidas só aumenta, então nunca chega a 0." },
                },
            },
            new Lesson
            {
                Title = "4. null e erros",
                Body = "null significa \"não tem nada aqui\". Tentar usar algo de null (cliente.Nome quando cliente é null) quebra o programa.\n\nC# e JavaScript têm o operador ?. : cliente?.Nome devolve null em vez de quebrar. E ?? dá um valor padrão: nome ?? \"visitante\".\n\nTambém cuidado com divisão por zero: confira antes de dividir.",
                Quiz = new[]
                {
                    new Question { Text = "Em C#, cliente?.Nome quando cliente é null...", Options = new[] { "Devolve null sem quebrar", "Cria um cliente novo", "Apaga o cliente" }, Why = "?. para a leitura se o objeto for null." },
                    new Question { Text = "O que fazer antes de calcular soma / quantidade?", Options = new[] { "Conferir se quantidade não é 0", "Multiplicar por 0", "Nada, o computador resolve" }, Why = "Dividir por zero dá erro." },
                },
            },
            new Lesson
            {
                Title = "5. Async: esperando respostas",
                Body = "Buscar dados da internet demora. fetch() devolve na hora uma PROMISE: uma promessa de que a resposta vai chegar.\n\nDentro de uma função async, use await para esperar: const r = await fetch(url).\n\nSem await você tenta usar a resposta antes dela existir.",
                Quiz = new[]
                {
                    new Question { Text = "fetch(\"/api\") devolve...", Options = new[] { "Uma Promise", "Os dados prontos", "Um número" }, Why = "A resposta ainda está a caminho." },
                    new Question { Text = "Para esperar uma Promise dentro de uma função async, use...", Options = new[] { "await", "wait", "sleep" }, Why = "await pausa a função até a Promise terminar." },
                },
            },
            new Lesson
            {
                Title = "6. Segurança básica",
                Body = "Nunca confie no que o usuário digita.\n\n• SQL: não cole texto do usuário na consulta. Use parâmetros (?).\n• HTML: mostre texto do usuário com textContent, não innerHTML.\n• Senhas: salve só o hash (bcrypt), nunca a senha em texto.\n• Botões de pagamento: trave contra clique duplo.",
                Quiz = new[]
                {
                    new Question { Text = "Como evitar SQL injection?", Options = new[] { "Consultas com parâmetros (?)", "Escrever o SQL em maiúsculas", "Esconder o nome do banco" }, Why = "Parâmetros mandam o dado separado do comando." },
                    new Question { Text = "Senhas devem ser salvas...", Options = new[] { "Como hash (ex: bcrypt)", "Em texto normal", "De trás pra frente" }, Why = "Hash não dá pra desfazer, mas dá pra conferir no login." },
                },
            },

            new Lesson
            {
                Title = "7. Java: objetos e comparação",
                Body = "Em Java quase tudo é objeto. Variáveis de objeto guardam um 'endereço'.\n\n== compara endereços (é o MESMO objeto?).\n.equals() compara o conteúdo (é o mesmo TEXTO?).\n\nE cuidado com contas: int / int dá int. 7 / 2 = 3. Use 2.0 para ter decimal.",
                Quiz = new[]
                {
                    new Question { Text = "Para comparar o texto de duas Strings em Java, use...", Options = new[] { ".equals()", "==", "=" }, Why = "== compara se é o mesmo objeto, não o conteúdo." },
                    new Question { Text = "Em Java, quanto vale 7 / 2 (dois int)?", Options = new[] { "3", "3.5", "4" }, Why = "Divisão de inteiros descarta a parte decimal." },
                },
            },
            new Lesson
            {
                Title = "8. SQL: consultando dados",
                Body = "SQL conversa com bancos de dados.\n\nSELECT nome FROM clientes WHERE cidade = 'Recife';\n\n• WHERE filtra as linhas (sem ele, vale para TODAS, inclusive no UPDATE!).\n• Para 'sem valor', use IS NULL.\n• JOIN ... ON junta tabelas pela coluna que liga uma à outra.",
                Quiz = new[]
                {
                    new Question { Text = "Um UPDATE sem WHERE altera...", Options = new[] { "Todas as linhas da tabela", "Só a primeira linha", "Nenhuma linha" }, Why = "O WHERE é o que escolhe as linhas." },
                    new Question { Text = "Para achar registros sem e-mail, use...", Options = new[] { "WHERE email IS NULL", "WHERE email = NULL", "WHERE email == NULL" }, Why = "Nada é igual a NULL; use IS NULL." },
                },
            },
        };

        public static readonly ShopItem[] Parts =
        {
            new ShopItem { Id = "cooler", Name = "Cooler", Description = "Pra CPU não virar chapa de hambúrguer", Price = 120, IsPart = true },
            new ShopItem { Id = "ram", Name = "Memória RAM 16GB", Description = "Abre mais de 3 abas do navegador!", Price = 250, IsPart = true },
            new ShopItem { Id = "ssd", Name = "SSD 1TB", Description = "Liga em 10 segundos (o seu leva 10 minutos)", Price = 300, IsPart = true },
            new ShopItem { Id = "fonte", Name = "Fonte 650W", Description = "Não compre fonte barata. Sério.", Price = 350, IsPart = true },
            new ShopItem { Id = "gpu", Name = "Placa de vídeo", Description = "Roda a Unity sem chorar", Price = 1200, IsPart = true },
        };

        public static readonly ShopItem[] Groceries =
        {
            new ShopItem { Id = "miojo", Name = "Miojo", Description = "+15 energia. Sabor 'galinha caipira'", Price = 5, Energy = 15 },
            new ShopItem { Id = "cafe", Name = "Café coado", Description = "+25 energia", Price = 8, Energy = 25 },
            new ShopItem { Id = "energetico", Name = "Energético", Description = "+40 energia (1 por dia, pelo coração)", Price = 12, Energy = 40 },
            new ShopItem { Id = "pato", Name = "Patinho de borracha", Description = "Explique o código pra ele. Ele não responde, mas você percebe o bug.", Price = 30 },
        };


        // Streamer gear: optional. Each item brings followers to the first live (Chapter 4).
        public static readonly ShopItem[] Setup =
        {
            new ShopItem { Id = "ringlight", Name = "Ring light", Description = "Sua olheira em alta definição", Price = 150 },
            new ShopItem { Id = "microfone", Name = "Microfone de braço", Description = "Adeus, voz de rádio de pilha", Price = 200 },
            new ShopItem { Id = "webcam", Name = "Webcam HD", Description = "O chat vai ver seu sofrimento em 1080p", Price = 180 },
            new ShopItem { Id = "led", Name = "Fita de LED roxa", Description = "+10 de estilo. Zero de utilidade", Price = 60 },
        };

        public const int FollowersPerSetupItem = 15;

        // Own game: optional milestones that raise the game's score in Chapter 4.
        public static readonly GameStage[] Stages =
        {
            new GameStage
            {
                Id = "prototipo", Title = "Protótipo", MinTier = 0, Energy = 20,
                Description = "Um quadrado cinza que anda. É um começo.",
                Quiz = new Question { Text = "Para o gato andar na mesma velocidade em qualquer PC, multiplique o movimento por...", Options = new[] { "Time.deltaTime", "Random.value", "60" }, Why = "deltaTime é o tempo de cada quadro: PC rápido ou lento, a velocidade fica igual." },
            },
            new GameStage
            {
                Id = "mecanica", Title = "Mecânica de pulo", MinTier = 1, Energy = 20,
                Description = "Pular de telhado em telhado sem atravessar o chão.",
                Quiz = new Question { Text = "Para o gato não atravessar o telhado, o telhado precisa de...", Options = new[] { "Um colisor (Collider)", "Uma música", "Uma cor diferente" }, Why = "O colisor é a forma invisível que a física usa para bater nas coisas." },
            },
            new GameStage
            {
                Id = "arte", Title = "Arte", MinTier = 1, Energy = 20,
                Description = "Trocar os quadrados por desenhos de verdade.",
                Quiz = new Question { Text = "Para o personagem não ter um quadrado branco em volta, a imagem precisa de...", Options = new[] { "Fundo transparente (PNG com alfa)", "Mais brilho", "Um nome em maiúsculas" }, Why = "O canal alfa guarda a transparência de cada pixel." },
            },
            new GameStage
            {
                Id = "beta", Title = "Versão beta", MinTier = 2, Energy = 25,
                Description = "Quase pronto. Falta saber se outras pessoas entendem o jogo.",
                Quiz = new Question { Text = "Antes de lançar, o mais importante é...", Options = new[] { "Ver pessoas que nunca jogaram testando", "Testar só você mesmo", "Lançar e torcer" }, Why = "Quem fez o jogo já sabe tudo; o playtest mostra onde os outros travam." },
            },
        };

        // Neighborhood favors: solved like a freelance job, with a lasting reward.
        public static readonly Mission[] Missions =
        {
            new Mission
            {
                Id = "tartaruga", Npc = "Dona Tartaruga", MinTier = 0,
                Pitch = "Meu filho, o caixa do mercadinho tá cobrando errado. Você que é do computador, dá uma olhada?",
                Thanks = "Ai, que menino bom! Café aqui é por minha conta, pra sempre.",
                RewardText = "Café grátis no mercadinho",
                Puzzle = new CodePuzzle
                {
                    Id = "missao_tartaruga", Client = "Mercadinho da Dona Tartaruga", Language = "Python", Tier = 0, Reward = 60, Energy = 15,
                    Brief = "\"A conta do Seu Jabuti deu menos do que devia. O primeiro item some!\"",
                    Lines = new[]
                    {
                        "def total_da_conta(itens):",
                        "    total = 0",
                        "    for i in range(1, len(itens)):",
                        "        total += itens[i]",
                        "    return total",
                    },
                    BugLine = 2,
                    Fixes = new[] { "    for i in range(len(itens)):", "    for i in range(1, len(itens) + 1):", "    for i in range(0, len(itens), 2):" },
                    Accept = new[] { "for i in range(0, len(itens)):" },
                    Harness = "total = 0\n{line}\neach: total += itens[i]\n= total",
                    Cases = new[] { "total_da_conta([5, 3, 2]) | itens = [5, 3, 2] | 10", "total_da_conta([7]) | itens = [7] | 7", "total_da_conta([]) | itens = [] | 0" },
                    Explanation = "range(1, n) começa no índice 1 e pula o item 0. range(len(itens)) passa por todos, do 0 até o último.",
                },
            },
            new Mission
            {
                Id = "papagaio", Npc = "Papagaio da PeçaCerta", MinTier = 1,
                Pitch = "Ô parceiro! Meu sistema de estoque mostra placa de vídeo cara como se fosse barata. Me ajuda?",
                Thanks = "Salvou minha loja! Pra você, 10% de desconto em todas as peças. Sem juros! Juro!",
                RewardText = "10% de desconto nas peças",
                Puzzle = new CodePuzzle
                {
                    Id = "missao_papagaio", Client = "PeçaCerta", Language = "SQL", Tier = 1, Reward = 80, Energy = 20,
                    Brief = "\"Pedi placas de vídeo em estoque OU baratas, mas veio CPU, RAM, tudo!\"",
                    Lines = new[]
                    {
                        "SELECT nome, preco FROM pecas",
                        "WHERE categoria = 'GPU'",
                        "  AND estoque > 0 OR preco < 500;",
                    },
                    BugLine = 2,
                    Fixes = new[] { "  AND (estoque > 0 OR preco < 500);", "  OR estoque > 0 AND preco < 500;", "  AND estoque > 0, preco < 500;" },
                    Accept = new[] { "AND (preco < 500 OR estoque > 0);" },
                    Harness = "SELECT nome, preco FROM pecas WHERE categoria = 'GPU' {line}",
                    Cases = new[] { "estoque da PeçaCerta | pecas = [{nome: \"RTX 4060\", categoria: \"GPU\", estoque: 2, preco: 2000}, {nome: \"GTX 1050 usada\", categoria: \"GPU\", estoque: 0, preco: 300}, {nome: \"RTX 4090\", categoria: \"GPU\", estoque: 0, preco: 9000}, {nome: \"Ryzen 5\", categoria: \"CPU\", estoque: 5, preco: 450}] | [\"RTX 4060\", \"GTX 1050 usada\"]", "outra prateleira | pecas = [{nome: \"GT 710\", categoria: \"GPU\", estoque: 3, preco: 250}, {nome: \"Pente RAM\", categoria: \"RAM\", estoque: 10, preco: 200}] | [\"GT 710\"]" },
                    Explanation = "AND é resolvido antes de OR. Sem parênteses, 'preco < 500' vale sozinho e traz qualquer peça barata. Os parênteses agrupam a condição.",
                },
            },
        };

        public static ShopItem Part(string id) => System.Array.Find(Parts, p => p.Id == id);

        public static int TierFor(int lessonsDone)
        {
            int tier = 0;
            for (int i = 0; i < LessonsForTier.Length; i++)
                if (lessonsDone >= LessonsForTier[i]) tier = i;
            return tier;
        }
    }
}
