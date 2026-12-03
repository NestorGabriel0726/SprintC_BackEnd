const $ = (selector) => document.querySelector(selector);
let token = localStorage.getItem("token");

function mensagem(texto) {
  $("#msg").textContent = texto;
}

async function api(caminho, opcoes = {}) {
  const resposta = await fetch(caminho, {
    ...opcoes,
    headers: {
      "Content-Type": "application/json",
      ...(token ? { Authorization: "Bearer " + token } : {}),
      ...(opcoes.headers || {})
    }
  });

  const dados = resposta.status === 204
    ? null
    : await resposta.json().catch(() => null);

  if (resposta.status === 401 && token) {
    localStorage.removeItem("token");
    token = null;
    location.reload();
    throw new Error("Sessão expirada. Entre novamente.");
  }

  if (!resposta.ok) {
    throw new Error(dados?.mensagem || "Não foi possível concluir a operação.");
  }

  return dados;
}

function mostrarPainel() {
  $("#painel").hidden = false;
  $("#acesso").hidden = true;
}

async function entrar(dados) {
  token = dados.token;
  localStorage.setItem("token", token);
  mostrarPainel();
  await listarContas();
}

$("#login").addEventListener("submit", async (event) => {
  event.preventDefault();
  try {
    const dados = Object.fromEntries(new FormData(event.target));
    await entrar(await api("/api/auth/login", {
      method: "POST",
      body: JSON.stringify(dados)
    }));
    mensagem("Login realizado com sucesso.");
  } catch (erro) {
    mensagem(erro.message);
  }
});

$("#register").addEventListener("submit", async (event) => {
  event.preventDefault();
  try {
    const dados = Object.fromEntries(new FormData(event.target));
    dados.endereco = dados.endereco || null;
    dados.dataNascimento = dados.dataNascimento || null;
    await entrar(await api("/api/auth/registrar", {
      method: "POST",
      body: JSON.stringify(dados)
    }));
    mensagem("Cadastro realizado com sucesso.");
  } catch (erro) {
    mensagem(erro.message);
  }
});

$("#toggle").addEventListener("click", () => {
  $("#cadastro").hidden = !$("#cadastro").hidden;
});

$("#nova").addEventListener("submit", async (event) => {
  event.preventDefault();
  try {
    const tipo = new FormData(event.target).get("tipo");
    await api("/api/contas", {
      method: "POST",
      body: JSON.stringify({ tipo })
    });
    mensagem("Conta criada.");
    await listarContas();
  } catch (erro) {
    mensagem(erro.message);
  }
});

function criarBotao(rotulo, acao, numero) {
  const botao = document.createElement("button");
  botao.type = "button";
  botao.textContent = rotulo;
  botao.dataset.acao = acao;
  botao.dataset.numero = numero;
  return botao;
}

function criarCartaoConta(conta) {
  const artigo = document.createElement("article");
  artigo.className = "item";

  const titulo = document.createElement("h3");
  titulo.textContent = conta.tipo;
  artigo.appendChild(titulo);

  const numero = document.createElement("p");
  numero.textContent = "Conta: " + conta.numeroConta;
  artigo.appendChild(numero);

  const saldo = document.createElement("p");
  saldo.textContent = "Saldo: " + Number(conta.saldo).toLocaleString("pt-BR", {
    style: "currency",
    currency: "BRL"
  });
  artigo.appendChild(saldo);

  artigo.append(
    criarBotao("Depositar", "depositar", conta.numeroConta),
    criarBotao("Sacar", "sacar", conta.numeroConta),
    criarBotao("Histórico", "historico", conta.numeroConta),
    criarBotao("Alterar tipo", "alterar", conta.numeroConta)
  );

  if (conta.tipo === "POUPANCA") {
    artigo.appendChild(criarBotao("Aplicar rendimento", "rendimento", conta.numeroConta));
  }

  if (conta.tipo === "EMPRESARIAL") {
    artigo.appendChild(criarBotao("Solicitar empréstimo", "emprestimo", conta.numeroConta));
  }

  artigo.appendChild(criarBotao("Excluir", "excluir", conta.numeroConta));
  return artigo;
}

async function listarContas() {
  try {
    const contas = await api("/api/contas");
    const painel = $("#contas");
    painel.replaceChildren();

    if (!contas.length) {
      const vazio = document.createElement("p");
      vazio.textContent = "Nenhuma conta cadastrada.";
      painel.appendChild(vazio);
      return;
    }

    contas.forEach((conta) => painel.appendChild(criarCartaoConta(conta)));
  } catch (erro) {
    mensagem(erro.message);
  }
}

$("#contas").addEventListener("click", async (event) => {
  const botao = event.target.closest("button[data-acao]");
  if (!botao) return;

  const numero = botao.dataset.numero;
  const acao = botao.dataset.acao;

  try {
    if (acao === "depositar" || acao === "sacar" || acao === "emprestimo") {
      const valor = Number(prompt("Informe o valor em reais:"));
      if (!Number.isFinite(valor) || valor <= 0) return;

      const rota = acao === "depositar"
        ? "depositos"
        : acao === "sacar"
          ? "saques"
          : "emprestimos";

      const resultado = await api("/api/contas/" + encodeURIComponent(numero) + "/" + rota, {
        method: "POST",
        body: JSON.stringify({ valor })
      });

      mensagem(
        acao === "emprestimo"
          ? "Empréstimo aprovado. Limite restante: " + Number(resultado.limiteDisponivel).toLocaleString("pt-BR", { style: "currency", currency: "BRL" })
          : "Operação realizada. Saldo: " + Number(resultado.saldo).toLocaleString("pt-BR", { style: "currency", currency: "BRL" })
      );
      await listarContas();
    } else if (acao === "rendimento") {
      const resultado = await api("/api/contas/" + encodeURIComponent(numero) + "/rendimento", {
        method: "POST"
      });
      mensagem("Rendimento aplicado: " + Number(resultado.rendimento).toLocaleString("pt-BR", { style: "currency", currency: "BRL" }));
      await listarContas();
    } else if (acao === "historico") {
      const historico = await api("/api/contas/" + encodeURIComponent(numero) + "/transacoes");
      const linhas = historico.map((item) =>
        new Date(item.data).toLocaleString("pt-BR") + " · " + item.tipo + " · " +
        Number(item.valor).toLocaleString("pt-BR", { style: "currency", currency: "BRL" })
      );
      alert(linhas.join("\n") || "Sem transações.");
    } else if (acao === "alterar") {
      const tipo = prompt("Novo tipo: CORRENTE, POUPANCA ou EMPRESARIAL");
      if (!tipo) return;
      await api("/api/contas/" + encodeURIComponent(numero), {
        method: "PUT",
        body: JSON.stringify({ tipo: tipo.trim().toUpperCase() })
      });
      mensagem("Tipo da conta atualizado.");
      await listarContas();
    } else if (acao === "excluir") {
      if (!confirm("Deseja excluir esta conta? Contas com saldo ou movimentações não podem ser excluídas.")) return;
      await api("/api/contas/" + encodeURIComponent(numero), { method: "DELETE" });
      mensagem("Conta excluída.");
      await listarContas();
    }
  } catch (erro) {
    mensagem(erro.message);
  }
});

$("#sair").addEventListener("click", () => {
  localStorage.removeItem("token");
  token = null;
  location.reload();
});

if (token) {
  mostrarPainel();
  listarContas();
}
