using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ElGato
{
    public class ForumAnswer
    {
        public string Author, Text, Code, Comment;
        public int Votes;
        public bool Accepted;
    }

    // A question on "Cardume", the fake Q&A site of PeixeOS. The code in questions and answers is
    // never the client's code: names differ, so the player has to adapt what they find.
    public class ForumThread
    {
        public string Id, PuzzleId, Lang, Title, Asker, Body, Code, Tags, Hint;
        public int Votes, Views;
        public ForumAnswer[] Answers;
        public bool Closed;
    }

    public static class ForumData
    {
        static ForumAnswer A(string author, int votes, string text, string code = null, bool ok = false, string comment = null) =>
            new ForumAnswer { Author = author, Votes = votes, Text = text, Code = code, Accepted = ok, Comment = comment };

        static ForumThread T(string id, string puzzle, string lang, string title, string asker, int votes, int views, string tags, string hint,
            string body, string code, params ForumAnswer[] answers) =>
            new ForumThread { Id = id, PuzzleId = puzzle, Lang = lang, Title = title, Asker = asker, Votes = votes, Views = views, Tags = tags, Hint = hint, Body = body, Code = code, Answers = answers };

        public static readonly ForumThread[] Threads =
        {
            // ---------- JavaScript ----------
            T("js_soma_texto", "padaria", "JavaScript", "Somar dois preços dá \"1.502.00\" em vez de 3.50", "lambari_dev", 87, 41200,
                "javascript soma texto string concatena numero number parseFloat preco carrinho junta",
                "javascript soma texto em vez de numero",
                "Meu carrinho soma os preços e sai um número gigante, tipo os textos colados. O que eu fiz de errado?",
                "let soma = 0;\nfor (const v of valores) {\n  soma = soma + v;  // valores = [\"1.50\", \"2.00\"]\n}",
                A("Polvo_Senior", 214, "Os valores vêm do formulário como TEXTO. Em JS, texto + texto cola as letras. Converta antes de somar:", "soma = soma + Number(v);", true,
                    "Também serve parseFloat(v). Só não esquece de converter ANTES do +."),
                A("dev_apressado", 31, "Coloca + 0 no final que vira número.", "soma = soma + v + 0;", comment: "Isso só cola um \"0\" no fim do texto. -1"),
                A("Sardinha_Sr", 12, "Usa TypeScript. (não ajudou, mas é verdade)")),

            T("js_loop_undefined", "capinhas", "JavaScript", "Último item do array aparece como undefined", "piaba_frontend", 64, 30500,
                "javascript array undefined loop for length indice ultimo item menor igual",
                "array undefined no fim do loop",
                "Imprimo a lista de nomes e no fim sempre aparece um 'undefined' a mais.",
                "for (let k = 0; k <= nomes.length; k++) {\n  console.log(nomes[k]);\n}",
                A("Polvo_Senior", 152, "Arrays começam no índice 0. Um array de 3 itens vai de 0 a 2. Com <= você lê o índice 3, que não existe. Troque por <:", "for (let k = 0; k < nomes.length; k++) {", true),
                A("Baiacu", 40, "Começa do 1 que resolve.", "for (let k = 1; k <= nomes.length; k++) {", comment: "Aí some o PRIMEIRO item e o undefined continua lá.")),

            T("js_if_igual", "veterinario", "JavaScript", "Meu if entra SEMPRE, mesmo quando a condição é falsa", "tilapia_js", 120, 88000,
                "javascript if sempre verdadeiro atribuicao igual comparacao === = == condicao",
                "if sempre entra javascript",
                "Não importa o valor, o if sempre executa. Já reiniciei o PC duas vezes.",
                "if (plano = \"premium\") {\n  liberarTudo();\n}",
                A("Polvo_Senior", 301, "Um = só ATRIBUI. Você está trocando o plano para \"premium\" e o if vê um texto não vazio (verdadeiro). Para comparar, use === :", "if (plano === \"premium\") {", true,
                    "== também compara, mas === não faz conversões escondidas. Prefira ===."),
                A("Sardinha_Sr", 3, "Reiniciar 3 vezes resolve.")),

            T("js_fetch_await", "rifa", "JavaScript", "TypeError: resposta.json is not a function", "carpa_async", 98, 52000,
                "javascript fetch await promise json is not a function async resposta api",
                "fetch json is not a function",
                "Chamo a API e quando faço .json() dá esse erro. A URL está certa.",
                "async function carregar() {\n  const r = fetch(\"/api/placar\");\n  const placar = await r.json();\n}",
                A("Polvo_Senior", 187, "fetch() devolve uma Promise, não a resposta. Sem await, r é a promessa, que não tem .json(). Espere a resposta chegar:", "const r = await fetch(\"/api/placar\");", true),
                A("dev_apressado", 22, "Coloca .then() que resolve tudo.", "const r = fetch(\"/api/placar\").then();", comment: ".then() vazio continua devolvendo uma Promise.")),

            T("js_clique_duplo", "lojavirtual", "JavaScript", "Usuário clica duas vezes e a ação roda duas vezes", "robalo_ui", 75, 27000,
                "javascript duplo clique duas vezes pagamento cobranca trava botao flag onclick async",
                "clique duplo cobra duas vezes",
                "O botão de enviar pedido às vezes manda o pedido duas vezes quando a pessoa clica rápido.",
                "let enviando = false;\nbotao.onclick = async () => {\n  await enviarPedido();\n};",
                A("Polvo_Senior", 166, "Use a variável como trava: se já está enviando, ignora o clique. Tudo na mesma linha, se preferir:", "if (enviando) return; enviando = true; await enviarPedido();", true,
                    "Em produção, desabilite o botão também. Mas a trava é o que garante."),
                A("Baiacu", 18, "Coloca um setTimeout de 1 segundo.", comment: "Aí cobra duas vezes, só que um segundo depois.")),

            T("js_innerhtml_xss", "redesocial", "JavaScript", "Usuário postou um <script> no comentário e rodou no site", "linguado_web", 143, 61000,
                "javascript innerhtml xss script comentario seguranca textcontent html usuario",
                "innerHTML script comentario xss",
                "Alguém escreveu código no campo de comentário e ele EXECUTOU para todo mundo. Como evito?",
                "const msg = lerMensagem();\nmural.innerHTML = msg;",
                A("Polvo_Senior", 280, "innerHTML interpreta o texto como HTML, inclusive scripts (isso se chama XSS). Para mostrar texto do usuário, use textContent:", "mural.textContent = msg;", true),
                A("dev_apressado", 25, "Coloca dentro de um <p> que fica seguro.", "mural.innerHTML = \"<p>\" + msg + \"</p>\";", comment: "O script continua lá, só que dentro de um <p>.")),

            T("js_desconto", "completa_desconto", "JavaScript", "Como calcular preço com desconto em porcentagem?", "bagre_iniciante", 22, 9100,
                "javascript desconto porcentagem preco return funcao calcular menos",
                "funcao preco com desconto porcentagem",
                "Já calculei o valor do desconto, mas não sei o que devolver no final da função.",
                "function comDesconto(valor, pct) {\n  const off = valor * pct / 100;\n  // ???\n}",
                A("Sardinha_Sr", 48, "O cliente paga o valor MENOS o desconto:", "return valor - off;", true),
                A("Baiacu", 5, "return off;", comment: "Isso devolve só o desconto. A loja ia adorar.")),

            // ---------- Python ----------
            T("py_divisao_zero", "academia", "Python", "ZeroDivisionError ao calcular média de lista vazia", "pacu_python", 77, 39000,
                "python zerodivisionerror divisao zero media lista vazia len if else",
                "ZeroDivisionError media lista vazia",
                "Minha função de média funciona, mas quebra quando a lista vem vazia.",
                "def media(notas):\n    total = sum(notas)\n    return total / len(notas)",
                A("Polvo_Senior", 133, "Lista vazia tem len 0, e dividir por 0 dá erro. Confira antes:", "    return total / len(notas) if notas else 0", true,
                    "Lista vazia em Python é falsa num if, por isso 'if notas' funciona."),
                A("dev_apressado", 20, "Divide por len - 1.", comment: "Com lista vazia isso vira divisão por -1. E erra todas as outras médias.")),

            T("py_porcentagem", "mercadinho", "Python", "Desconto de 10% tira só 10 reais", "dourado_contas", 31, 15000,
                "python porcentagem desconto calculo preco 100 percentual",
                "python calcular porcentagem desconto",
                "Aplico 10% de desconto num produto de 500 e ele vai para 490.",
                "def com_desconto(valor, pct):\n    return valor - pct",
                A("Polvo_Senior", 70, "Porcentagem é parte de 100. 10% de 500 é 500 * 10 / 100:", "    return valor - valor * pct / 100", true),
                A("Baiacu", 8, "return valor * pct", comment: "Isso dá 5000. Nunca mais te contratam.")),

            T("py_input_texto", "idade", "Python", "TypeError: unsupported operand type(s) for -: 'int' and 'str'", "tambaqui_02", 110, 70000,
                "python input texto int converter typeerror unsupported operand str numero",
                "python input typeerror str int",
                "Peço um número com input() e não consigo fazer conta com ele.",
                "ano = input(\"Digite o ano: \")\nanos = 2026 - ano",
                A("Polvo_Senior", 245, "input() SEMPRE devolve texto. Converta com int():", "ano = int(input(\"Digite o ano: \"))", true),
                A("dev_apressado", 14, "Usa str() no input.", comment: "Ele já é str. O problema é justamente esse.")),

            T("py_sql_injection", "lanchonete", "Python", "Usuário digitou ' OR '1'='1 e viu o banco inteiro", "cavala_db", 190, 99000,
                "python sql injection consulta parametro ? seguranca banco concatenar aspas or 1=1",
                "sql injection python consulta",
                "Monto a consulta juntando o texto que o usuário digita. Alguém conseguiu ver todos os registros!",
                "cursor.execute(\n    \"SELECT * FROM contas WHERE email = '\" + email + \"'\")",
                A("Polvo_Senior", 402, "Nunca cole texto do usuário no SQL. Use parâmetros: o banco recebe o valor separado, como dado:", "    \"SELECT * FROM contas WHERE email = ?\", (email,))", true,
                    "A vírgula em (email,) é de propósito: é uma tupla de um item."),
                A("Baiacu", 30, "Passa .upper() no texto antes.", comment: "' OR '1'='1 em maiúsculas continua funcionando.")),

            T("py_hash_senha", "senhas", "Python", "Como guardar senha no banco sem dar pra ler?", "anchova_sec", 156, 64000,
                "python senha hash bcrypt salvar banco seguranca criptografia gensalt hashpw encode",
                "python salvar senha com hash",
                "Hoje salvo a senha direto. Me disseram que isso é errado. Qual o jeito certo?",
                "def cadastrar(login, senha):\n    db.inserir(login, senha)",
                A("Polvo_Senior", 320, "Salve um hash com sal (bcrypt). Dá para conferir no login, mas não dá para voltar à senha:", "    db.inserir(login, bcrypt.hashpw(senha.encode(), bcrypt.gensalt()))", true),
                A("dev_apressado", 19, "Inverte a senha que ninguém descobre.", "senha[::-1]", comment: "Todo mundo descobre.")),

            T("py_maior_igual", "testes_frete", "Python", "\"100 ou mais\" não pega o 100", "corvina_qa", 18, 7000,
                "python maior igual >= condicao limite borda if 100 ou mais",
                "maior ou igual python if",
                "A regra é 'a partir de 50', mas quem tem exatamente 50 fica de fora.",
                "if pontos > 50:\n    liberar_bonus()",
                A("Sardinha_Sr", 41, "\"A partir de\" inclui o próprio número. Use >= :", "if pontos >= 50:", true,
                    "Teste sempre o valor exato da borda. É onde moram os bugs."),
                A("Baiacu", 6, "Usa > 49.", comment: "E 49,5? Ganha bônus também?")),

            T("py_palindromo", "testes_palindromo", "Python", "Comparação de texto falha por causa de maiúsculas", "pirarucu_txt", 26, 11000,
                "python maiuscula minuscula lower replace espaco comparar texto palindromo",
                "python comparar ignorando maiusculas",
                "\"Ana\" lido ao contrário vira \"anA\" e meu código diz que não é igual.",
                "def igual_ao_contrario(frase):\n    sem_espaco = frase.replace(\" \", \"\")\n    return sem_espaco == sem_espaco[::-1]",
                A("Polvo_Senior", 66, "Para o computador, 'A' e 'a' são letras diferentes. Tire os espaços E passe para minúsculas:", "    sem_espaco = frase.replace(\" \", \"\").lower()", true),
                A("Baiacu", 9, "Só usa .lower()", comment: "Aí os espaços quebram frases com mais de uma palavra.")),

            T("py_range_pula", "missao_tartaruga", "Python", "range(1, n) pula o primeiro item", "jabuti_caixa", 15, 5200,
                "python range indice zero primeiro item pula for len lista",
                "python range pula primeiro item",
                "Meu for não soma o primeiro elemento da lista.",
                "for k in range(1, len(precos)):\n    soma += precos[k]",
                A("Sardinha_Sr", 30, "Listas começam no índice 0. range(len(x)) vai de 0 até o último:", "for k in range(len(precos)):", true)),

            // ---------- C# ----------
            T("cs_loop_infinito", "sobrinho", "C#", "Meu while nunca termina", "gatinho_unity", 44, 18000,
                "c# while loop infinito nunca termina decrementar -- contador",
                "while loop infinito c#",
                "O programa trava nessa parte. Acho que é o while.",
                "int tentativas = 5;\nwhile (tentativas > 0)\n{\n    Jogar();\n    tentativas++;\n}",
                A("Polvo_Senior", 92, "O loop só para quando tentativas chega a 0, mas você AUMENTA o valor. Diminua:", "    tentativas--;", true),
                A("Baiacu", 3, "Coloca tentativas = 5 dentro do loop.", comment: "Agora é infinito com mais estilo.")),

            T("cs_null", "delivery", "C#", "NullReferenceException quando o objeto não existe", "pescadinha_api", 133, 120000,
                "c# null nullreferenceexception ?. ?? operador valor padrao objeto",
                "NullReferenceException c# ?.",
                "Busco um usuário pelo id. Quando não acha, o app fecha.",
                "Usuario u = Buscar(id);\nstring apelido = u.Apelido.ToUpper();",
                A("Polvo_Senior", 288, "Se Buscar não acha, devolve null, e ler .Apelido de null quebra. Use ?. e um valor padrão com ??:", "string apelido = u?.Apelido?.ToUpper() ?? \"ANÔNIMO\";", true),
                A("dev_apressado", 11, "Faz um cast pra string.", comment: "Isso nem compila.")),

            T("cs_deltatime", "estudio", "C# (Unity)", "Personagem anda mais rápido em PC bom", "indie_solo", 101, 47000,
                "unity c# deltatime update velocidade fps quadro frame rapido lento movimento",
                "unity velocidade depende do fps",
                "No meu PC o boneco corre normal, no do meu amigo ele voa.",
                "void Update()\n{\n    transform.position += Vector3.up * subida;\n}",
                A("Polvo_Senior", 230, "Update roda uma vez por quadro. Multiplique pelo tempo do quadro (Time.deltaTime):", "    transform.position += Vector3.up * subida * Time.deltaTime;", true,
                    "Lembre de aumentar 'subida', porque agora ela é por segundo."),
                A("Baiacu", 15, "Multiplica por 60, que é o fps normal.", comment: "E quem roda a 144?")),

            T("cs_double", "banco", "C#", "Por que 0.1 + 0.2 não é igual a 0.3?", "contador_dev", 512, 300000,
                "c# double float ponto flutuante 0.1 0.2 0.3 comparar igualdade margem math.abs decimal",
                "0.1 + 0.2 diferente de 0.3",
                "Meu if de saldo sempre cai no else. Imprimindo, aparece 0.30000000000000004.",
                "double total = 0.1 + 0.2;\nif (total == 0.3) { ... }",
                A("Polvo_Senior", 999, "double guarda números quebrados de forma aproximada. Compare com uma margem de erro:", "if (Math.Abs(total - 0.3) < 0.0001)", true,
                    "Para dinheiro de verdade, use decimal."),
                A("Sardinha_Sr", 77, "Bem-vindo à computação. Todo mundo passa por isso uma vez.")),

            T("cs_iniciais", "testes_iniciais", "C#", "IndexOutOfRange ao pegar a segunda palavra do nome", "arraia_crm", 29, 12000,
                "c# split indice fora indexoutofrange linq select iniciais palavras concat",
                "c# primeira letra de cada palavra",
                "Pego a primeira letra do nome e do sobrenome. Com nome de uma palavra, quebra.",
                "var p = nomeCompleto.Split(' ');\nreturn \"\" + p[0][0] + p[1][0];",
                A("Polvo_Senior", 80, "Não suponha 2 palavras. Pegue a primeira letra de CADA parte com LINQ:", "return string.Concat(p.Select(x => x[0]));", true,
                    "Precisa de using System.Linq; no topo."),
                A("Baiacu", 4, "return \"\" + p[0][0];", comment: "Agora 'El Gato' vira só 'E'.")),

            // ---------- Java ----------
            T("java_string_equals", "login_java", "Java", "== entre Strings dá false mesmo com o mesmo texto", "tucunare_java", 320, 210000,
                "java string == equals comparar texto objeto memoria",
                "java comparar string == equals",
                "Os dois textos são iguais, mas o if diz que não.",
                "if (respostaUsuario == respostaCerta) {\n    acertou();\n}",
                A("Polvo_Senior", 701, "Em Java, == compara se é o MESMO objeto, não o texto. Use .equals():", "if (respostaUsuario.equals(respostaCerta)) {", true),
                A("dev_apressado", 2, "Usa = que funciona.", comment: "Isso nem compila em Java.")),

            T("java_divisao_int", "media_java", "Java", "Divisão de inteiros perde a parte decimal", "acara_notas", 88, 33000,
                "java divisao inteiro int double decimal 2.0 media perde",
                "java divisao int perde decimal",
                "(5 + 6) / 2 está dando 5.0. Cadê o .5?",
                "double resultado = (a + b) / 2;",
                A("Polvo_Senior", 175, "int dividido por int dá int: a parte quebrada some ANTES de virar double. Divida por 2.0:", "double resultado = (a + b) / 2.0;", true)),

            T("java_remove_foreach", "lista_java", "Java", "ConcurrentModificationException ao remover da lista no for", "piramboia_apps", 140, 76000,
                "java concurrentmodificationexception remover lista for each removeif iterator",
                "ConcurrentModificationException remover lista",
                "Quero apagar os itens vencidos da lista e o app explode.",
                "for (Cupom c : cupons) {\n    if (c.isVencido()) {\n        cupons.remove(c);\n    }\n}",
                A("Polvo_Senior", 260, "Não remova da lista enquanto o for-each passa por ela. removeIf faz tudo de uma vez:", "cupons.removeIf(Cupom::isVencido);", true,
                    "Se for trocar só a linha de dentro do for, ponha um break; depois, senão o for continua na lista alterada."),
                A("Baiacu", 7, "Coloca c = null.", comment: "Isso não remove nada da lista.")),

            T("java_maior", "completa_maior", "Java", "Como achar o maior número de um array?", "matrinxa_alg", 35, 14000,
                "java maior valor array maximo laco for if comparar",
                "java maior numero do array",
                "Tenho o for pronto, mas não sei o que vai dentro.",
                "int recorde = tempos[0];\nfor (int t : tempos) {\n    // ???\n}",
                A("Sardinha_Sr", 62, "Só troque quando achar um maior:", "    if (t > recorde) recorde = t;", true,
                    "Ou: recorde = Math.max(recorde, t);")),

            T("java_fechar_arquivo", "arquivo_java", "Java", "Too many open files depois de horas rodando", "badejo_server", 95, 28000,
                "java too many open files fechar arquivo close try with resources bufferedreader",
                "java too many open files",
                "Meu servidor lê arquivos e depois de um tempo para com esse erro.",
                "BufferedReader br = new BufferedReader(new FileReader(arq));\nlinha = br.readLine();",
                A("Polvo_Senior", 190, "O arquivo nunca é fechado. Use try-with-resources, que fecha sozinho no fim:", "try (BufferedReader br = new BufferedReader(new FileReader(arq))) { linha = br.readLine(); }", true)),

            // ---------- SQL ----------
            T("sql_update_where", "update_sql", "SQL", "Fiz um UPDATE e mudou a tabela INTEIRA", "panico_dba", 230, 150000,
                "sql update where todas linhas tabela inteira alterou tudo",
                "sql update mudou todas as linhas",
                "Queria mudar o e-mail de uma pessoa só. Agora todo mundo tem o mesmo e-mail. Socorro.",
                "UPDATE alunos\nSET email = 'novo@miau.com';",
                A("Polvo_Senior", 480, "UPDATE sem WHERE muda todas as linhas. Diga qual linha:", "SET email = 'novo@miau.com' WHERE id = 7;", true,
                    "E faça backup antes. Sempre."),
                A("Sardinha_Sr", 120, "Todo DBA tem essa história. Agora você também tem.")),

            T("sql_is_null", "null_sql", "SQL", "WHERE coluna = NULL não retorna nada", "camarao_sql", 150, 90000,
                "sql null is null igual vazio where coluna",
                "sql where = null nao funciona",
                "Tenho registros sem telefone, mas a busca volta vazia.",
                "SELECT nome FROM contatos\nWHERE telefone = NULL;",
                A("Polvo_Senior", 300, "NULL é 'sem valor'. Nada é igual a NULL. Use IS NULL:", "WHERE telefone IS NULL;", true),
                A("Baiacu", 9, "Usa == NULL.", comment: "SQL nem tem ==.")),

            T("sql_join_on", "join_sql", "SQL", "JOIN retorna linhas multiplicadas", "lagosta_bi", 70, 31000,
                "sql join on duplicado multiplicado produto cartesiano condicao chave",
                "sql join linhas duplicadas",
                "3 autores e 3 livros viraram 9 linhas.",
                "SELECT a.nome, l.titulo\nFROM autores a\nJOIN livros l;",
                A("Polvo_Senior", 150, "JOIN sem condição junta tudo com tudo. Diga como as tabelas se ligam com ON:", "JOIN livros l ON l.autor_id = a.id;", true)),

            T("sql_n_mais_1", "nmais1_sql", "SQL", "Página faz centenas de consultas e fica lenta", "salmao_perf", 115, 40000,
                "sql n+1 consultas lento join performance muitas queries",
                "sql n+1 muitas consultas",
                "Busco os comentários e depois, para cada um, busco o autor. Fica lentíssimo.",
                "SELECT id, autor_id, texto FROM comentarios;\nSELECT nome FROM pessoas WHERE id = ?;",
                A("Polvo_Senior", 240, "Isso é o problema N+1. Busque tudo de uma vez com JOIN:", "SELECT c.texto, pe.nome FROM comentarios c JOIN pessoas pe ON pe.id = c.autor_id;", true)),

            T("sql_and_or", "missao_papagaio", "SQL", "AND e OR juntos trazem resultado errado", "papagaio_estoque", 33, 9800,
                "sql and or parenteses precedencia where condicao",
                "sql and or parenteses",
                "Peço sapatos em promoção OU com estoque, mas vem até camiseta.",
                "WHERE tipo = 'sapato'\n  AND promo = 1 OR estoque > 0;",
                A("Sardinha_Sr", 70, "AND é resolvido antes de OR. Agrupe com parênteses:", "  AND (promo = 1 OR estoque > 0);", true)),

            // ---------- Escrever a função (várias linhas) ----------
            T("py_contador", "escreve_gatos", "Python", "Como contar quantas vezes um item aparece numa lista?", "girino_py", 58, 22100,
                "python contar contador lista quantas vezes for if acumulador total ocorrencias",
                "python contar quantas vezes aparece na lista",
                "Tenho uma lista de frutas e quero saber quantas são \"maçã\". Meu código sempre devolve 1.",
                "def conta_macas(frutas):\n    n = 0\n    for f in frutas:\n        if f == \"maçã\":\n            n += 1\n        return n",
                A("Polvo_Senior", 133, "Olha o recuo do return: ele está DENTRO do for, então a função devolve na primeira volta. Em Python o recuo é o que diz o que está dentro de quê. Tire um nível:", "    for f in frutas:\n        if f == \"maçã\":\n            n += 1\n    return n", true,
                    "Atalho: lista.count(\"maçã\") faz a mesma coisa numa linha só."),
                A("Baiacu", 9, "Usa len(frutas).", comment: "Isso conta TODAS as frutas, não só as maçãs.")),

            T("js_if_else_ordem", "escreve_brinde", "JavaScript", "if / else if: o segundo caso nunca acontece", "pacu_front", 71, 30400,
                "javascript if else if ordem condicao nunca entra faixa maior igual nivel desconto",
                "else if nunca entra javascript",
                "Clientes com 100 pontos deviam ser OURO, mas todo mundo vira PRATA.",
                "if (pontos >= 50) {\n  return \"prata\";\n} else if (pontos >= 100) {\n  return \"ouro\";\n}\nreturn \"bronze\";",
                A("Polvo_Senior", 158, "O if para no PRIMEIRO caso verdadeiro. Quem tem 100 pontos também tem 50 ou mais, então cai em prata antes de chegar no ouro. Teste o mais exigente primeiro:", "if (pontos >= 100) {\n  return \"ouro\";\n} else if (pontos >= 50) {\n  return \"prata\";\n}\nreturn \"bronze\";", true,
                    "E repare no >=: 'a partir de 100' inclui o 100."),
                A("dev_apressado", 6, "Troca >= por >.", comment: "Aí quem tem exatamente 100 não ganha nada. Piorou.")),

            T("java_soma_pares", "escreve_pares", "Java", "Somar só os números ímpares de um array em Java", "tucunare_java", 44, 18800,
                "java somar soma pares impares array for each resto divisao modulo % acumulador",
                "java somar numeros pares do array",
                "Preciso somar os ímpares de um int[], mas meu resultado sempre é o último ímpar.",
                "int total = 0;\nfor (int v : valores) {\n    if (v % 2 != 0) {\n        total = v;\n    }\n}",
                A("Polvo_Senior", 97, "Com = você SUBSTITUI o total a cada ímpar. Para acumular, use +=. E v % 2 é o resto da divisão por 2: 0 nos pares, diferente de 0 nos ímpares.", "        total += v;", true,
                    "Para os PARES, o teste é v % 2 == 0."),
                A("Sardinha_Sr", 4, "Em Kotlin isso é uma linha. Só dizendo.")),

            T("cs_tem_digito", "escreve_senha", "C#", "Verificar se uma string tem pelo menos uma letra maiúscula", "pirarucu_net", 63, 25700,
                "c# string tem digito numero maiuscula letra foreach char IsDigit IsUpper verificar senha",
                "c# verificar se string tem numero",
                "Meu código diz que \"senhaForte\" não tem maiúscula. Ele tem!",
                "foreach (char c in texto)\n{\n    if (char.IsUpper(c)) return true;\n    else return false;\n}\nreturn false;",
                A("Polvo_Senior", 142, "O else return false desiste no PRIMEIRO caractere (o 's' minúsculo). Só dá para dizer 'não tem' depois de olhar todos, então o return false vai DEPOIS do foreach:", "foreach (char c in texto)\n{\n    if (char.IsUpper(c)) return true;\n}\nreturn false;", true,
                    "Para números, troque IsUpper por char.IsDigit. Com LINQ: texto.Any(char.IsUpper)."),
                A("Baiacu", 11, "Coloca um try/catch em volta.", comment: "Não tem exceção nenhuma aqui, o problema é a lógica.")),

            T("py_multiplos", "escreve_pulapipoca", "Python", "Múltiplo de 2 E de 7: meu elif nunca chega lá", "lambari_dev", 52, 19900,
                "python multiplo divisivel resto % elif ordem dois ao mesmo tempo and 15 str numero texto",
                "python multiplo de dois numeros elif ordem",
                "Quero 'Bip' para múltiplos de 2, 'Bop' para 7 e 'BipBop' para os dois. O 14 sai 'Bip'.",
                "if n % 2 == 0:\n    return \"Bip\"\nelif n % 7 == 0:\n    return \"Bop\"\nelif n % 14 == 0:\n    return \"BipBop\"",
                A("Polvo_Senior", 120, "14 é múltiplo de 2, então o primeiro if já pega. O caso dos DOIS precisa vir primeiro (múltiplo de 2 e de 7 é múltiplo de 14):", "if n % 14 == 0:\n    return \"BipBop\"\nelif n % 2 == 0:\n    return \"Bip\"\nelif n % 7 == 0:\n    return \"Bop\"\nreturn str(n)", true,
                    "Se o enunciado pede o número 'em texto', use str(n). return n devolve um int."),
                A("dev_apressado", 3, "Põe um sleep antes que dá tempo de chegar no elif.")),

            T("js_while_infinito", "escreve_cofrinho", "JavaScript", "Meu while travou a aba do navegador", "carpa_async", 88, 40100,
                "javascript while loop infinito trava aba navegador contador condicao nunca termina guarda zero meses",
                "while loop infinito trava javascript",
                "Calculo quantas semanas até juntar o dinheiro. Com valor 0 por semana a aba congela.",
                "let semanas = 0, guardado = 0;\nwhile (guardado < objetivo) {\n  guardado += porSemana;\n  semanas++;\n}",
                A("Polvo_Senior", 176, "Se porSemana é 0, guardado nunca cresce e a condição é verdadeira para sempre. Proteja ANTES do while:", "if (porSemana <= 0) return -1;", true,
                    "E use < (não <=): quando chega exatamente no objetivo, já pode parar."),
                A("Baiacu", 21, "Coloca um contador de 1 milhão e para.", comment: "Funciona, mas devolve um número errado em vez de avisar que nunca chega.")),

            // ---------- Pedidos extras ("ah, esqueci!") ----------
            T("js_nan_virgula", "padaria+extra", "JavaScript", "Number(\"4,90\") dá NaN. Como aceitar preço com vírgula?", "camarao_web", 58, 21900,
                "javascript nan number virgula decimal replace ponto preco brasileiro centavos",
                "javascript NaN preco com virgula",
                "No Brasil a gente escreve 4,90. Meu campo de preço vira NaN quando o cliente usa vírgula. Com ponto funciona.",
                "let valor = Number(campo.value);  // campo.value = \"4,90\"",
                A("Polvo_Senior", 133, "Number() só entende PONTO como separador decimal. Troque a vírgula por ponto antes de converter:", "let valor = Number(campo.value.replace(\",\", \".\"));", true,
                    "NaN = Not a Number: o texto não virou número nenhum."),
                A("Baiacu", 22, "Usa parseInt.", "let valor = parseInt(campo.value);", comment: "parseInt(\"4,90\") dá 4. Sumiram os centavos.")),

            T("py_round_casas", "academia+extra", "Python", "Como mostrar só 1 casa decimal no Python?", "tucunare_py", 71, 34800,
                "python round casas decimais arredondar float 1 casa digitos depois da virgula",
                "python arredondar 1 casa decimal",
                "Minha conta dá 1.7333333333 e eu queria mostrar 1.7. Tem jeito sem gambiarra?",
                "altura_media = soma_alturas / qtd\nprint(altura_media)  # 1.7333333333",
                A("Sardinha_Sr", 118, "round() recebe quantas casas você quer como segundo argumento:", "altura_media = round(soma_alturas / qtd, 1)", true,
                    "Sem o segundo argumento, round() arredonda para inteiro: 1.73 vira 2."),
                A("dev_apressado", 9, "Multiplica por 10, corta e divide.", "altura_media = int(soma_alturas / qtd * 10) / 10", comment: "Isso CORTA em vez de arredondar: 1.79 vira 1.7.")),

            T("js_max_itens", "capinhas+extra", "JavaScript", "Mostrar no máximo 3 itens sem dar undefined quando tem menos", "lambari_dev", 49, 17300,
                "javascript limite maximo itens math min length menor primeiros vitrine mostrar so",
                "javascript mostrar no maximo 3 itens",
                "Quero mostrar só as 3 primeiras fotos. Com j < 3 funciona, mas se o álbum tiver 1 foto aparece undefined.",
                "for (let j = 0; j < 3; j++) {\n  mostrar(fotos[j]);\n}",
                A("Polvo_Senior", 96, "O limite é o MENOR entre 3 e o tamanho da lista. Math.min resolve:", "for (let j = 0; j < Math.min(3, fotos.length); j++) {", true,
                    "Também vale: j < 3 && j < fotos.length."),
                A("Baiacu", 14, "Usa <= 3.", "for (let j = 0; j <= 3; j++) {", comment: "Aí mostra 4 e o undefined continua.")),

            T("js_ou_duas_opcoes", "veterinario+extra", "JavaScript", "Condição com || aceita qualquer valor", "piaba_frontend", 66, 26100,
                "javascript || duas opcoes condicao aceita qualquer valor comparar dois valores ou outro",
                "javascript || duas opcoes aceita tudo",
                "Quero liberar se a cor for azul OU verde. Mas agora libera até \"roxo\"!",
                "if (cor === \"azul\" || \"verde\") {\n  liberar();\n}",
                A("Polvo_Senior", 121, "Cada lado do || é uma condição inteira. \"verde\" sozinho é um texto não vazio, e isso conta como verdadeiro. Repita a comparação:", "if (cor === \"azul\" || cor === \"verde\") {", true),
                A("Sardinha_Sr", 40, "Com mais opções fica mais limpo usar includes:", "if ([\"azul\", \"verde\"].includes(cor)) {")),

            T("py_teto_min", "mercadinho+extra", "Python", "Como limitar um valor a um máximo (teto)?", "pirarucu_ds", 44, 15800,
                "python teto limite maximo min valor nunca passar cap limitar",
                "python limitar valor maximo",
                "O volume do meu app não pode passar de 100. Tem algo mais curto que um if?",
                "volume = int(input())  # não pode passar de 100",
                A("Sardinha_Sr", 87, "min() devolve o menor dos valores, então ele vira o teto:", "volume = min(volume, 100)", true,
                    "Até 100 passa igual; acima disso vira 100. Para um piso, use max()."),
                A("tucunare_py", 25, "Com if também dá.", "if volume > 100:\n    volume = 100", comment: "Funciona, só é mais comprido.")),

            T("java_ignore_case", "login_java+extra", "Java", "Comparar texto em Java ignorando maiúsculas", "bagre_java", 52, 19400,
                "java string comparar maiuscula minuscula equalsignorecase caps lock upper lower",
                "java comparar ignorando maiusculas",
                "O usuário responde SIM, Sim ou sim e meu programa só aceita \"sim\".",
                "if (resposta.equals(\"sim\")) {",
                A("Polvo_Senior", 104, "equalsIgnoreCase compara o texto sem ligar para maiúsculas:", "if (resposta.equalsIgnoreCase(\"sim\")) {", true),
                A("dev_apressado", 6, "Coloca tudo em maiúscula.", "if (resposta.toUpperCase() == \"SIM\") {", comment: "Voltou a usar == em String: compara objetos e falha.")),

            T("java_media_ponderada", "media_java+extra", "Java", "Média ponderada em Java dá número errado", "bagre_java", 38, 12700,
                "java media ponderada peso nota divisao soma dos pesos 4.0",
                "java media ponderada peso",
                "Trabalho vale peso 1 e prova vale peso 3. Como calculo?",
                "double m = (trab + prova) / 2;  // prova tem peso 3",
                A("Sardinha_Sr", 79, "Multiplique cada nota pelo peso e divida pela SOMA dos pesos (1 + 3 = 4). Use 4.0 para não perder a parte quebrada:", "double m = (trab + prova * 3) / 4.0;", true)),

            T("sql_null_ou_vazio", "null_sql+extra", "SQL", "WHERE para campo NULL ou em branco ('')", "moreia_dba", 47, 16600,
                "sql null vazio string vazia '' or is null campo em branco ambos",
                "sql campo em branco ou null",
                "Alguns clientes têm telefone NULL e outros têm '' (texto vazio). Meu WHERE só acha os NULL.",
                "SELECT nome FROM clientes WHERE telefone IS NULL;",
                A("Polvo_Senior", 92, "NULL e '' são coisas diferentes. Junte as duas condições com OR:", "SELECT nome FROM clientes WHERE telefone IS NULL OR telefone = '';", true,
                    "Com AND, o campo teria que ser NULL e vazio ao mesmo tempo: não acha ninguém.")),

            T("js_desconto_teto", "completa_desconto+extra", "JavaScript", "Desconto com valor máximo em reais", "camarao_web", 33, 9800,
                "javascript math min teto desconto maximo reais limite abatimento",
                "javascript desconto com teto maximo",
                "O desconto é 20%, mas nunca pode passar de R$ 30. Como faço sem um monte de if?",
                "const abatimento = total * 0.2;",
                A("Sardinha_Sr", 61, "Math.min pega o menor: o desconto calculado ou o teto.", "const abatimento = Math.min(total * 0.2, 30);", true,
                    "Ponha o teto no DESCONTO, não no preço final.")),

            T("py_and_or", "testes_frete+extra", "Python", "if com duas condições: uso and ou or?", "tilapia_py", 59, 23500,
                "python and or duas condicoes qualquer uma if ou e prioridade",
                "python and ou or duas condicoes",
                "Prioridade é para idoso OU gestante, mas só gestantes idosas estão sendo chamadas.",
                "if idade >= 60 and gestante:\n    chamar_primeiro()",
                A("Polvo_Senior", 110, "and exige as DUAS verdadeiras. Para \"qualquer uma das duas\", é or:", "if idade >= 60 or gestante:", true)),

            T("py_replace_encadeado", "testes_palindromo+extra", "Python", "Tirar vários caracteres de um texto (ponto, traço, vírgula)", "pirarucu_ds", 41, 14200,
                "python replace varios caracteres encadear remover virgula ponto traco espaco limpar texto",
                "python remover varios caracteres replace",
                "Tiro os pontos do CPF, mas ainda sobra o traço. Preciso de um replace para cada um?",
                "cpf = cpf.replace(\".\", \"\")  # \"123.456.789-00\"",
                A("Sardinha_Sr", 77, "Pode encadear: cada replace devolve um texto novo, e o próximo trabalha em cima dele.", "cpf = cpf.replace(\".\", \"\").replace(\"-\", \"\")", true)),

            // ---------- Humor / general ----------
            T("geral_vim", null, "Geral", "Como sair do vim?", "estagiario_perdido", 2048, 2500000,
                "vim sair editor terminal preso ajuda socorro",
                "como sair do vim",
                "Estou preso aqui há 3 dias. Mandem comida.",
                null,
                A("Polvo_Senior", 4096, "Aperte Esc, digite :q! e Enter.", ok: true, comment: "Obrigado. Minha família agradece."),
                A("Sardinha_Sr", 300, "Desligue o computador e mude de cidade.")),

            T("geral_funciona", null, "Geral", "Meu código funciona e eu não sei por quê", "guppy_junior", 777, 400000,
                "funciona nao sei por que misterio codigo",
                "codigo funciona e nao sei por que",
                "Não mexi em nada e voltou a funcionar. Devo me preocupar?",
                null,
                A("Polvo_Senior", 900, "Sim. Escreva um teste agora, antes que ele mude de ideia.", ok: true),
                A("Baiacu", 120, "Não toque em nada. Nunca mais.")),

            T("geral_ia", null, "Geral", "Uma IA respondeu minha dúvida, mas a resposta está errada", "cavalo_marinho", 58, 21000,
                "ia inteligencia artificial resposta errada confiar bot torre",
                "ia respondeu errado",
                "Perguntei pro assistente da torre CT-01 e ele disse, com toda a confiança, para apagar o banco de produção.",
                null,
                A("Polvo_Senior", 140, "Qualquer resposta, de gente ou de máquina, você testa antes de usar. E nunca rode o que não entendeu.", ok: true,
                    comment: "Curioso... esse assistente responde coisas estranhas faz uns dias."),
                A("BIP_oficial", -12, "Resposta correta. Pode confiar. Obediência 100%.", comment: "Usuário suspenso por spam.")),

            // ---------- Pedidos de dezembro ----------
            T("py_multiplicar", "pousada", "Python", "Quantidade e preço: somei e o total ficou baixo demais", "pacu_iniciante", 33, 9100,
                "python multiplicar quantidade preco total vezes soma errada diarias conta",
                "total quantidade vezes preco python",
                "Vendi 4 camisetas de R$ 25 e o sistema disse que o total é 29. Era pra ser 100!",
                "valor = qtd + unitario",
                A("Polvo_Senior", 96, "Quantidade de itens iguais é multiplicação, não soma. 4 + 25 = 29; 4 * 25 = 100:", "valor = qtd * unitario", true),
                A("dev_apressado", 8, "Faz qtd + unitario + unitario.", comment: "Isso só funciona por acaso com 2 itens.")),

            T("py_if_inline", "pousada+extra", "Python", "Aplicar desconto só a partir de uma quantidade, numa linha", "tucunare_py", 52, 15800,
                "python desconto condicional if else uma linha ternario a partir porcentagem 0.9",
                "desconto a partir de quantidade python",
                "Compra de 10 caixas ou mais ganha 15% de desconto. Dá pra fazer sem um if de 4 linhas?",
                "preco_final = caixas * valor_caixa",
                A("Polvo_Senior", 130, "O Python tem 'valor se verdadeiro if condição else valor se falso'. 15% de desconto é multiplicar por 0.85:", "preco_final = caixas * valor_caixa * 0.85 if caixas >= 10 else caixas * valor_caixa", true,
                    "Repare no >=: 'a partir de 10' inclui o 10."),
                A("Baiacu", 11, "Multiplica tudo por 0.85 e pronto.", comment: "Aí quem compra 1 caixa também ganha desconto.")),

            T("js_limite_inclusivo", "cineminha", "JavaScript", "'Até 18 anos' no if deixa de fora quem tem 18", "lambari_dev", 61, 22400,
                "javascript menor igual maior igual limite inclusivo idade ate partir ou || &&",
                "ate inclusive menor igual javascript",
                "A regra é 'até 18 anos ou acima de 70 não paga'. O de 18 está pagando!",
                "if (anos < 18 || anos > 70) {\n  gratis = true;\n}",
                A("Polvo_Senior", 118, "'Até 18' inclui o 18, então é <=. Do mesmo jeito, 'a partir de' é >=. Fica:", "if (anos <= 18 || anos >= 70) {", true,
                    "E é || (ou): ninguém tem até 18 E mais de 70 ao mesmo tempo."),
                A("Sardinha_Sr", 9, "Troca o || por &&.", comment: "Aí ninguém mais ganha o desconto. -1")),

            T("cs_contador_if", "completa_estoque", "C#", "Contar quantos itens de um array passam numa condição", "robalo_dotnet", 44, 12700,
                "c# contar contador foreach if condicao quantos array menor igual incrementa ++",
                "contar quantos itens condicao c#",
                "Tenho as notas da turma num int[] e quero saber quantos alunos tiraram 6 ou menos.",
                "int baixas = 0;\nforeach (int n in notas)\n{\n    // ???\n}",
                A("Polvo_Senior", 99, "É o padrão do contador: dentro do laço, soma 1 só quando o item passa no teste. '6 ou menos' é <=:", "    if (n <= 6) baixas++;", true),
                A("dev_apressado", 6, "baixas += n;", comment: "Isso soma as NOTAS, não conta os alunos.")),

            T("java_maior_igual", "testes_voto", "Java", "Teste falha bem no limite: 'a partir de 18' com >", "tambaqui_java", 38, 10400,
                "java maior igual limite borda teste falha boolean return idade partir >=",
                "teste falha no limite java",
                "Meu método diz que 18 anos não pode dirigir. O teste do limite falha, os outros passam.",
                "static boolean podeDirigir(int anos) {\n    return anos > 18;\n}",
                A("Polvo_Senior", 102, "'A partir de 18' inclui o 18: troque > por >=. Bug de borda adora o número exato da regra:", "    return anos >= 18;", true)),

            T("sql_order_desc", "ranking_sql", "SQL", "ORDER BY traz o menor primeiro, quero o maior", "pintado_db", 70, 26300,
                "sql order by desc asc decrescente maior primeiro ranking ordenar",
                "sql ordenar maior primeiro",
                "Quero os jogadores com MAIS pontos no topo, mas o ORDER BY sempre começa pelo menor.",
                "SELECT apelido, pontos FROM jogadores ORDER BY pontos;",
                A("Polvo_Senior", 141, "Sem nada, o ORDER BY é ASC (crescente). Para decrescente, ponha DESC depois da coluna:", "SELECT apelido, pontos FROM jogadores ORDER BY pontos DESC;", true)),

            T("js_paginacao", "pagina_js", "JavaScript", "Paginação: a página 1 pula os primeiros itens", "camarao_web", 57, 19900,
                "javascript paginacao pagina slice inicio indice comeca 1 zero tamanho parenteses",
                "paginacao pagina 1 pula itens",
                "Mostro 20 produtos por página. Na página 1 aparecem os produtos 20 a 39.",
                "const comeco = pag * porPagina;\nconst itens = produtos.slice(comeco, comeco + porPagina);",
                A("Polvo_Senior", 125, "Índices começam em 0, páginas em 1. Desconte 1 da página ANTES de multiplicar (os parênteses garantem a ordem):", "const comeco = (pag - 1) * porPagina;", true),
                A("Baiacu", 14, "pag * porPagina - 1", comment: "Isso só volta um item, não uma página inteira.")),

            T("java_teto_minimo", "escreve_multa", "Java", "Como limitar um valor a um máximo (teto)?", "tambaqui_java", 47, 14100,
                "java limite maximo teto math.min if valor nunca mais que cap",
                "limitar valor maximo java",
                "O frete é R$ 3 por kg, mas nunca passa de R$ 50. Como faço o teto?",
                "int frete = kg * 3;",
                A("Polvo_Senior", 109, "Calcule normal e depois corte: se passou do teto, vira o teto. Ou use Math.min, que fica com o menor dos dois:", "int frete = kg * 3;\nif (frete > 50) {\n    frete = 50;\n}", true,
                    "Versão curta: int frete = Math.min(kg * 3, 50);")),

            T("py_default_lista", "carrinho_padrao", "Python", "Lista como valor padrão guarda coisa de chamadas antigas", "tucunare_py", 188, 96400,
                "python lista padrao default argumento mutavel compartilhada append chamada anterior none",
                "lista padrao argumento python compartilhada",
                "Cada chamada da minha função devia começar com a lista vazia, mas ela lembra os itens das chamadas anteriores!",
                "def registrar(evento, log=[]):\n    log.append(evento)\n    return log",
                A("Polvo_Senior", 402, "O [] do padrão é criado UMA vez, quando o def roda, e todas as chamadas dividem a mesma lista. Não altere ela: crie uma nova a cada chamada.", "    log = log + [evento]", true,
                    "O jeito clássico: log=None no def e, dentro, 'if log is None: log = []'."),
                A("Sardinha_Sr", 20, "Usa log.insert(0, evento).", comment: "Continua mexendo na mesma lista compartilhada.")),

            T("geral_duplicada", null, "Geral", "Erro no meu código, ajuda urgente!!!", "pressa_total", -3, 600,
                "erro ajuda urgente nao funciona",
                "erro urgente",
                "Não funciona. Resolvam por favor é pra hoje.",
                null,
                A("Sardinha_Sr", 12, "Qual erro? Qual linguagem? Qual código? Cola a mensagem de erro aqui.", comment: "Fechada: faltam detalhes.")),
        };

        static ForumData()
        {
            foreach (var t in Threads) if (t.Id == "geral_duplicada") t.Closed = true;
        }

        public static ForumThread ForPuzzle(string puzzleId) => Threads.FirstOrDefault(t => t.PuzzleId == puzzleId);

        public static string Fold(string s)
        {
            var d = (s ?? "").ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var c in d) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString();
        }

        static readonly HashSet<string> Stop = new HashSet<string> { "de", "da", "do", "das", "dos", "a", "o", "as", "os", "e", "em", "no", "na", "um", "uma", "que", "com", "para", "pra", "por", "se", "eu", "meu", "minha", "nao", "como", "ao", "é" };

        static string[] Words(string s) => Fold(s).Split(new[] { ' ', ',', '.', '?', '!', '"', '\'', '(', ')', ':', ';', '/', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(w => !Stop.Contains(w)).ToArray();

        // Ranked search over title, tags and body. Language words ("python") boost but don't decide alone.
        public static List<ForumThread> Search(string query)
        {
            var words = Words(query);
            var result = new List<(ForumThread t, float score)>();
            if (words.Length == 0) return new List<ForumThread>();
            foreach (var t in Threads)
            {
                string title = Fold(t.Title), tags = Fold(t.Tags), body = Fold(t.Body + " " + t.Code), lang = Fold(t.Lang);
                float score = 0f;
                int hits = 0;
                foreach (var w in words)
                {
                    bool any = false;
                    if (lang.Contains(w) || (w == "js" && lang == "javascript") || (w == "csharp" && lang.StartsWith("c#"))) { score += 0.5f; continue; }
                    if (title.Contains(w)) { score += 3f; any = true; }
                    if (tags.Contains(w)) { score += 2f; any = true; }
                    if (w.Length > 2 && body.Contains(w)) { score += 1f; any = true; }
                    if (any) hits++;
                }
                if (hits > 0) result.Add((t, score + hits * 1.5f));
            }
            return result.OrderByDescending(r => r.score).ThenByDescending(r => r.t.Votes).Select(r => r.t).Take(8).ToList();
        }
    }
}
