CREATE DATABASE IF NOT EXISTS sistema_bancario;
USE sistema_bancario;

CREATE TABLE clientes (
    titular_id VARCHAR(50) PRIMARY KEY,
    nome VARCHAR(100) NOT NULL,
    cpf VARCHAR(15) NOT NULL UNIQUE,
    endereco VARCHAR(100) NULL,
    data_de_nascimento DATE NULL
) ENGINE=InnoDB;

CREATE TABLE conta (
    conta_id VARCHAR(30) PRIMARY KEY,
    saldo DECIMAL(10,2) NOT NULL DEFAULT 0.00,
    tipo_de_conta VARCHAR(10) NOT NULL,
    titular VARCHAR(50) NOT NULL,
    taxa_saque DECIMAL(10,2) NOT NULL DEFAULT 2.50,
    rendimento_percentual DECIMAL(7,4) NOT NULL DEFAULT 0.5000,
    limite_emprestimo DECIMAL(15,2) NOT NULL DEFAULT 5000.00,
    CONSTRAINT fk_conta_cliente FOREIGN KEY (titular) REFERENCES clientes(titular_id)
) ENGINE=InnoDB;

CREATE TABLE transacoes (
    id_transacao INT AUTO_INCREMENT PRIMARY KEY,
    conta_id VARCHAR(30) NOT NULL,
    tipo_movimentacao VARCHAR(15) NOT NULL,
    valor_movimentacao DECIMAL(15,2) NOT NULL,
    data_movimentacao DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_transacao_conta FOREIGN KEY (conta_id) REFERENCES conta(conta_id)
) ENGINE=InnoDB;

CREATE TABLE cartoes (
    cartao_id INT AUTO_INCREMENT PRIMARY KEY,
    conta_id VARCHAR(30) NOT NULL,
    titular_cartao VARCHAR(50) NOT NULL,
    numero_cartao VARCHAR(20) NULL,
    via_cartao VARCHAR(6) NULL,
    status_cartao VARCHAR(10) NULL,
    limite_cartao DECIMAL(15,2) NOT NULL,
    CONSTRAINT fk_cartao_conta FOREIGN KEY (conta_id) REFERENCES conta(conta_id),
    CONSTRAINT fk_cartao_cliente FOREIGN KEY (titular_cartao) REFERENCES clientes(titular_id)
) ENGINE=InnoDB;

CREATE TABLE emprestimos (
    contrato_emprestimo INT AUTO_INCREMENT PRIMARY KEY,
    conta_solicitante VARCHAR(30) NOT NULL,
    titular_conta VARCHAR(50) NOT NULL,
    data_hora DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_emprestimo_conta FOREIGN KEY (conta_solicitante) REFERENCES conta(conta_id),
    CONSTRAINT fk_emprestimo_cliente FOREIGN KEY (titular_conta) REFERENCES clientes(titular_id)
) ENGINE=InnoDB;

CREATE TABLE api_usuarios (
    titular_id VARCHAR(50) NOT NULL PRIMARY KEY,
    senha_hash VARCHAR(255) NOT NULL,
    criado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_api_usuarios_cliente FOREIGN KEY (titular_id)
        REFERENCES clientes(titular_id) ON DELETE CASCADE
) ENGINE=InnoDB;
