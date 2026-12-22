CREATE DATABASE dbteste; 
USE dbteste; 

CREATE TABLE IF NOT EXISTS Veiculo (
    IdVeiculo INT PRIMARY KEY,
    Identificacao INT NOT NULL,
    NomeExibicao VARCHAR(100) NOT NULL
);

CREATE TABLE IF NOT EXISTS ManutencaoRevisao (
    IdManutencaoRevisao INT PRIMARY KEY,
    Veiculo INT NOT NULL,
    Descricao VARCHAR(200) NOT NULL,
    KmProximaRevisao DECIMAL(10, 2) NOT NULL,
    DataPrevista DATE NOT NULL,
    ValorEstimado DECIMAL(10, 2) NOT NULL,
    Concluida TINYINT(1) NOT NULL DEFAULT 0,
    CONSTRAINT FK_ManutencaoRevisao_Veiculo FOREIGN KEY (Veiculo) REFERENCES Veiculo(IdVeiculo)
);

CREATE TABLE IF NOT EXISTS Movimentacao (
    IdMovimentacao INT PRIMARY KEY,
    Identificacao INT NOT NULL,
    DataInicio DATETIME NOT NULL,
    KMsRodadosNoDia DECIMAL(10, 2) NOT NULL DEFAULT 0,
    ValorTotalGeral DECIMAL(10, 2) NOT NULL DEFAULT 0,
    CustoTotalCombustivel DECIMAL(10, 2) NOT NULL DEFAULT 0,
    ValorDesgate DECIMAL(10, 2) NOT NULL DEFAULT 0,
    ValorManutencaoPreventiva DECIMAL(10, 2) NOT NULL DEFAULT 0,
    LucroRealTotal DECIMAL(10, 2) NOT NULL DEFAULT 0
);


INSERT INTO Veiculo (IdVeiculo, Identificacao, NomeExibicao) VALUES
(1, 1, 'Fiat FastBack - Placa ABC1D20');

INSERT INTO ManutencaoRevisao (IdManutencaoRevisao, Veiculo, Descricao, KmProximaRevisao, DataPrevista, ValorEstimado, Concluida) VALUES
(1, 1, 'Troca de óleo 5W30 + Filtro', 85000.00, DATE_ADD(CURDATE(), INTERVAL 10 DAY), 240.00, 0),
(2, 1, 'Pastilhas de freio dianteiras', 88000.00, DATE_ADD(CURDATE(), INTERVAL 25 DAY), 185.50, 0);

INSERT INTO Movimentacao (
    IdMovimentacao,
    Identificacao,
    DataInicio,
    KMsRodadosNoDia,
    ValorTotalGeral,
    CustoTotalCombustivel,
    ValorDesgate,
    ValorManutencaoPreventiva,
    LucroRealTotal
) VALUES
(1, 1, DATE_SUB(NOW(), INTERVAL 2 DAY), 180.50, 320.00, 75.40, 22.10, 18.00, 204.50),
(2, 1, DATE_SUB(NOW(), INTERVAL 1 DAY), 210.00, 385.50, 88.20, 25.80, 21.00, 250.50),
(3, 1, NOW(),                           140.00, 260.00, 58.80, 17.20, 14.00, 170.00);
