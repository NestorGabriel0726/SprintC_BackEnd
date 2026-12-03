const $ = (selector) => document.querySelector(selector);
const dinheiro = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" });
const tipos = { CORRENTE: "Corrente", POUPANCA: "Poupança", EMPRESARIAL: "Empresarial" };
let token = sessionStorage.getItem("token");
localStorage.removeItem("token"); // Remove tokens stored by the earlier version.
let operacao = null;

function mensagem(texto, erro = false) {
  const status = $("#msg");
  status.className = "mensagem" + (texto ? " alert " + (erro ? "alert-danger" : "alert-info") : "");
  status.textContent = texto;
}

function mostrarAcesso() {
  sessionStorage.removeItem("token");
  token = null;
  $("#painel").hidden = true;
  $("#acesso").hidden = false;
  $("#login").reset();
  $("#contas").replaceChildren(linhaVazia("Carregando contas…", 4));
  for (const dialog of document.querySelectorAll("dialog[open]")) dialog.close();
  $("#login-cpf").focus();
}

async function api(caminho, opcoes = {}) {
  const tokenDaRequisicao = token;
  const resposta = await fetch(caminho, {
    ...opcoes,
    headers: {
      ...(opcoes.body ? { "Content-Type": "application/json" } : {}),
      ...(tokenDaRequisicao ? { Authorization: "Bearer " + tokenDaRequisicao } : {})
    }
  });

  const dados = resposta.status === 204 ? null : await resposta.json().catch(() => null);

  if (resposta.status === 401 && tokenDaRequisicao && token === tokenDaRequisicao) {
    mostrarAcesso();
    throw new Error("Sessão expirada. Entre novamente.");
  }

  if (!resposta.ok) {
    const validacao = Object.values(dados?.errors || {}).flat()[0];
    throw new Error(dados?.mensagem || validacao || dados?.detail || dados?.title ||
      "Não foi possível concluir a operação (HTTP " + resposta.status + ").");
  }

  return dados;
}

function mostrarPainel() {
  $("#painel").hidden = false;
  $("#acesso").hidden = true;
}

async function entrar(dados) {
  token = dados.token;
  sessionStorage.setItem("token", token);
  mostrarPainel();
  await listarContas();
}

function tratarFormulario(seletor, executar) {
  const form = $(seletor);
  form.addEventListener("submit", async (event) => {
    event.preventDefault();
    const botao = form.querySelector("[type=submit]");
    if (botao.disabled) return;
    botao.disabled = true;
    try {
      await executar(new FormData(form));
    } catch (erro) {
      mensagem(erro.message, true);
    } finally {
      botao.disabled = false;
    }
  });
}

tratarFormulario("#login", async (form) => {
  await entrar(await api("/api/auth/login", {
    method: "POST",
    body: JSON.stringify(Object.fromEntries(form))
  }));
  $("#login").reset();
  mensagem("Login realizado com sucesso.");
});

tratarFormulario("#register", async (form) => {
  const dados = Object.fromEntries(form);
  dados.endereco = dados.endereco || null;
  dados.dataNascimento = dados.dataNascimento || null;
  await entrar(await api("/api/auth/registrar", {
    method: "POST",
    body: JSON.stringify(dados)
  }));
  $("#register").reset();
  mensagem("Cadastro realizado com sucesso.");
});

$("#toggle").addEventListener("click", (event) => {
  const cadastro = $("#cadastro");
  cadastro.hidden = !cadastro.hidden;
  event.currentTarget.setAttribute("aria-expanded", String(!cadastro.hidden));
  if (!cadastro.hidden) $("#cadastro-nome").focus();
});

tratarFormulario("#nova", async (form) => {
  await api("/api/contas", {
    method: "POST",
    body: JSON.stringify({ tipo: form.get("tipo") })
  });
  await listarContas();
  mensagem("Conta criada.");
});

function celula(texto, classe = "") {
  const td = document.createElement("td");
  td.textContent = texto;
  td.className = classe;
  return td;
}

function linhaVazia(texto, colunas) {
  const tr = document.createElement("tr");
  const td = celula(texto, "text-body-secondary py-3");
  td.colSpan = colunas;
  tr.appendChild(td);
  return tr;
}

function criarBotao(rotulo, acao, conta) {
  const botao = document.createElement("button");
  botao.type = "button";
  botao.className = "btn btn-sm " + (acao === "excluir" ? "btn-outline-danger" : "btn-outline-primary");
  botao.textContent = rotulo;
  botao.setAttribute("aria-label", rotulo + " · conta " + conta.numeroConta);
  botao.dataset.acao = acao;
  botao.dataset.numero = conta.numeroConta;
  botao.dataset.tipo = conta.tipo;
  return botao;
}

function criarLinhaConta(conta) {
  const linha = document.createElement("tr");
  const td = celula("", "conta-acoes");
  const acoes = document.createElement("div");
  acoes.className = "d-flex flex-wrap gap-2";
  acoes.append(
    criarBotao("Depositar", "depositar", conta),
    criarBotao("Sacar", "sacar", conta),
    criarBotao("Histórico", "historico", conta),
    criarBotao("Alterar tipo", "alterar", conta)
  );

  if (conta.tipo === "POUPANCA") {
    acoes.appendChild(criarBotao("Aplicar rendimento", "rendimento", conta));
  }
  if (conta.tipo === "EMPRESARIAL") {
    acoes.appendChild(criarBotao("Solicitar empréstimo", "emprestimo", conta));
  }

  acoes.appendChild(criarBotao("Excluir", "excluir", conta));
  td.appendChild(acoes);
  linha.append(
    celula(conta.numeroConta, "conta-identificador fw-semibold"),
    celula(tipos[conta.tipo] || conta.tipo),
    celula(dinheiro.format(conta.saldo), "conta-saldo"),
    td
  );
  return linha;
}

async function listarContas() {
  try {
    const contas = await api("/api/contas");
    const lista = contas.length ? contas.map(criarLinhaConta) : [linhaVazia("Nenhuma conta cadastrada.", 4)];
    $("#contas").replaceChildren(...lista);
  } catch (erro) {
    if (token) $("#contas").replaceChildren(linhaVazia("Não foi possível carregar as contas.", 4));
    throw erro;
  }
}

async function mostrarHistorico(rota) {
  const historico = await api(rota + "/transacoes");
  const linhas = historico.map((item) => {
    const linha = document.createElement("tr");
    linha.append(
      celula(new Date(item.data).toLocaleString("pt-BR")),
      celula(item.tipo),
      celula(dinheiro.format(item.valor), "conta-saldo")
    );
    return linha;
  });
  $("#historico-linhas").replaceChildren(...(linhas.length ? linhas : [linhaVazia("Sem transações.", 3)]));
  $("#historico").showModal();
}

const operacoes = {
  depositar: { titulo: "Depositar", rota: "/depositos", usaValor: true },
  sacar: { titulo: "Sacar", rota: "/saques", usaValor: true },
  emprestimo: { titulo: "Solicitar empréstimo", rota: "/emprestimos", usaValor: true },
  rendimento: { titulo: "Aplicar rendimento", rota: "/rendimento" },
  alterar: { titulo: "Alterar tipo de conta", metodo: "PUT" },
  excluir: { titulo: "Excluir conta", metodo: "DELETE" }
};

function abrirOperacao(acao, rota, tipo) {
  const config = operacoes[acao];
  if (!config) return;
  operacao = { acao, rota, config };
  $("#operacao-form").reset();
  $("#operacao-titulo").textContent = config.titulo;
  $("#operacao-erro").hidden = true;
  $("#operacao-valor-grupo").hidden = !config.usaValor;
  $("#operacao-valor").disabled = !config.usaValor;
  $("#operacao-valor").required = Boolean(config.usaValor);
  $("#operacao-tipo-grupo").hidden = acao !== "alterar";
  $("#operacao-tipo").disabled = acao !== "alterar";
  $("#operacao-tipo").value = tipo;
  $("#operacao-aviso").hidden = acao !== "excluir";
  const confirmar = $("#operacao-confirmar");
  confirmar.className = "btn " + (acao === "excluir" ? "btn-danger" : "btn-primary");
  confirmar.textContent = acao === "excluir" ? "Excluir conta" : "Confirmar";
  $("#operacao").showModal();
}

$("#contas").addEventListener("click", async (event) => {
  const botao = event.target.closest("button[data-acao]");
  if (!botao || botao.disabled) return;
  const { numero, acao, tipo } = botao.dataset;
  const rota = "/api/contas/" + encodeURIComponent(numero);
  if (acao !== "historico") {
    abrirOperacao(acao, rota, tipo);
    return;
  }
  botao.disabled = true;
  try {
    await mostrarHistorico(rota);
  } catch (erro) {
    mensagem(erro.message, true);
  } finally {
    botao.disabled = false;
  }
});

$("#operacao-cancelar").addEventListener("click", () => $("#operacao").close());
$("#operacao").addEventListener("cancel", (event) => {
  if ($("#operacao-confirmar").disabled) event.preventDefault();
});
$("#operacao-form").addEventListener("submit", async (event) => {
  event.preventDefault();
  const confirmar = $("#operacao-confirmar");
  if (!operacao || confirmar.disabled) return;
  const { acao, rota, config } = operacao;
  let dados;
  if (config.usaValor) dados = { valor: $("#operacao-valor").valueAsNumber };
  if (acao === "alterar") dados = { tipo: $("#operacao-tipo").value };
  confirmar.disabled = true;
  $("#operacao-cancelar").disabled = true;
  const erroVisivel = $("#operacao-erro");
  erroVisivel.hidden = true;
  try {
    const resultado = await api(rota + (config.rota || ""), {
      method: config.metodo || "POST",
      ...(dados ? { body: JSON.stringify(dados) } : {})
    });
    $("#operacao").close();
    await listarContas();

    const mensagens = {
      excluir: "Conta excluída.",
      alterar: "Tipo da conta atualizado.",
      rendimento: () => "Rendimento aplicado: " + dinheiro.format(resultado.rendimento),
      emprestimo: () => "Empréstimo aprovado. Limite restante: " + dinheiro.format(resultado.limiteDisponivel)
    };
    const retorno = mensagens[acao] || (() => "Operação realizada. Saldo: " + dinheiro.format(resultado.saldo));
    mensagem(typeof retorno === "function" ? retorno() : retorno);
  } catch (erro) {
    if ($("#operacao").open) {
      erroVisivel.textContent = erro.message;
      erroVisivel.hidden = false;
    } else {
      mensagem(erro.message, true);
    }
  } finally {
    confirmar.disabled = false;
    $("#operacao-cancelar").disabled = false;
  }
});

$("#sair").addEventListener("click", () => {
  mostrarAcesso();
  mensagem("Você saiu da sua conta.");
});

if (token) {
  mostrarPainel();
  listarContas().catch((erro) => mensagem(erro.message, true));
}
