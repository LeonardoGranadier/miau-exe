namespace ElGato
{
    // A freelance job: real code with one buggy line and three candidate fixes.
    public class CodePuzzle
    {
        public string Id, Client, Brief, Language;
        public int Tier, Reward, Energy;
        public string[] Lines;
        public int BugLine;
        public string[] Fixes; // Fixes[0] is always the correct one (shuffled on screen)
        public string Explanation;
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
        public static readonly string[] TierNames = { "Estagiário", "Júnior", "Pleno" };
        public static readonly int[] LessonsForTier = { 0, 2, 4 };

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
                Explanation = "innerHTML executa o HTML que o usuário escreveu, inclusive scripts (XSS). textContent mostra o comentário só como texto.",
            },
        };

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
