# Linguagem Ubíqua e Glossário

Termos usados pela oficina, pela documentação DDD e pelo código. O mesmo termo deve aparecer nos três lugares.

## Glossário

| Termo | Definição | Nome no código |
|---|---|---|
| Ordem de Serviço (OS) | Registro de um atendimento de um veículo, da recepção até a entrega. É o agregado central do sistema. | `OrdemDeServico` |
| Número da OS | Identificador legível da OS, usado pelo cliente para consultar o andamento. | `NumeroOS` |
| Status da OS | Etapa atual da OS: Recebida, Em diagnóstico, Aguardando aprovação, Em execução, Pausada, Finalizada, Entregue. | `StatusOS` |
| Histórico de status | Registro de cada mudança de status, com data/hora e usuário. | `HistoricoStatus` |
| Cliente | Pessoa física ou jurídica dona do veículo, identificada por CPF ou CNPJ. | `Cliente` |
| Documento | CPF (pessoa física) ou CNPJ (pessoa jurídica) com dígitos verificadores válidos. | `Documento` |
| Veículo | Automóvel do cliente, identificado pela placa, com marca, modelo e ano. | `Veiculo` |
| Placa | Identificação do veículo no padrão antigo (AAA-9999) ou Mercosul (AAA9A99). | `Placa` |
| Serviço | Trabalho do catálogo da oficina (ex.: troca de óleo, alinhamento), com preço e tempo estimado. No código, chama-se `CatalogService` porque "service" já tem outro significado no DDD (serviço de domínio e serviço de aplicação). | `CatalogService` |
| Peça | Componente substituído no veículo (ex.: filtro, pastilha de freio). Controlado em estoque. | `PartConsumable` (tipo `Part`) |
| Insumo | Material consumido durante o serviço (ex.: óleo, fluido, graxa). Controlado em estoque. | `PartConsumable` (tipo `Consumable`) |
| Item de serviço | Serviço do catálogo incluído em uma OS pelo diagnóstico, com a quantidade e o preço copiado do catálogo no momento do diagnóstico. Nasce sem orçamento; o orçamento o inclui depois. | `ServiceOrderServiceItem` |
| Item de peça/insumo | Peça ou insumo incluído em uma OS pelo diagnóstico, com a quantidade e o preço unitário copiado do catálogo no momento do diagnóstico. Nasce sem orçamento; o orçamento o inclui depois. | `ServiceOrderPartItem` |
| Diagnóstico | Avaliação do mecânico que define os serviços e peças necessários. É formado pela conclusão técnica (um texto por OS) e pelos itens de serviço e de peça/insumo que ela exige. Pode ser registrado com a OS Recebida ou Em diagnóstico, antes do orçamento; registrar de novo substitui o anterior. Registrar o diagnóstico não muda o status nem inicia reparos. | `ServiceOrder.Diagnosis` (comando `RecordDiagnosis`), status `EM_DIAGNOSTICO` |
| Orçamento | Valor total da OS calculado automaticamente a partir dos itens, enviado ao cliente para aprovação. Cada envio gera uma nova versão; versões enviadas não mudam. | `Orcamento` (tipo `INICIAL`) |
| Versão do orçamento | Número sequencial do orçamento dentro da OS. Um orçamento de R$ 500 continua valendo R$ 500 quando a versão seguinte passa a valer R$ 700. | `Orcamento.versao` |
| Item de orçamento | Cópia imutável de um item da OS (descrição, quantidade, preço unitário, subtotal) gravada na versão do orçamento. | `ItemOrcamento` |
| Orçamento revisado | Nova versão do orçamento após uma rejeição, reenviada ao cliente. A versão anterior fica no histórico. | `Orcamento` (tipo `REVISADO`) |
| Orçamento de reparo adicional | Novo orçamento para reparos encontrados durante a execução. | `Orcamento` (tipo `REPARO_ADICIONAL`) |
| Reparo adicional | Problema descoberto durante a execução que exige nova autorização do cliente. A OS fica Pausada até o orçamento de reparo adicional ser aprovado. | evento `ReparoAdicionalIdentificado` |
| Aprovação | Autorização do cliente para executar o orçamento. | `AprovarOrcamento` |
| Rejeição | Recusa do cliente, com motivo registrado. A OS continua em Aguardando aprovação e o orçamento pode ser revisado. | `RejeitarOrcamento` |
| Token de acompanhamento | Código difícil de adivinhar que o cliente usa para consultar a OS sem expor CPF/CNPJ. | `TokenAcompanhamento` |
| Estoque insuficiente | Situação em que a reserva de peças falha porque o disponível é menor que o necessário. O Gestor é alertado e a OS aguarda a peça. | evento `EstoqueInsuficienteIdentificado` |
| Execução | Realização dos serviços aprovados pelo mecânico. | status `EM_EXECUCAO` |
| OS pausada | Execução interrompida por reparo adicional ou problema relatado pelo cliente ou mecânico. A OS volta para Em execução quando o problema é resolvido ou o novo orçamento é aprovado. | status `PAUSADA` |
| Estoque | Saldo de uma peça/insumo: quantidade física, reservada e disponível. Agregado separado de `PartConsumable`. | `InventoryBalance` |
| Reserva de estoque | Separação das peças de uma OS aprovada, sem retirá-las do estoque. Status: ativa, consumida ou cancelada. | `ReservaEstoque` (comando `ReservarPecas`) |
| Baixa de estoque | Retirada definitiva das peças reservadas quando a execução é finalizada. | `InventoryBalance.WriteOff` |
| Estoque disponível | Quantidade em estoque menos a quantidade reservada. | `InventoryBalance.AvailableQuantity` |
| Estoque mínimo | Quantidade abaixo da qual o gestor é alertado para repor. | `InventoryBalance.MinimumStock` |
| Movimentação de estoque | Registro de entrada, saída, reserva, liberação ou ajuste de estoque. | `InventoryMovement` (tipos `Entry` e `Exit`) |
| Dinheiro | Valor monetário não negativo com moeda (R$). Usado em preços, subtotais e totais. | `Dinheiro` |
| Quantidade | Número de unidades de uma peça/insumo, maior ou igual a zero, com até três casas decimais. | `Quantity` |
| Endereço | Endereço do cliente (CEP, rua, número, cidade, estado). Opcional. | `Endereco` |
| Tempo de execução | Intervalo entre o início e o fim da execução de uma OS. | `PeriodoExecucao` |
| Tempo médio de execução | Média dos tempos de execução das OS finalizadas, por serviço e geral. | `TempoMedioExecucao` |
| Entrega | Devolução do veículo ao cliente. Encerra a OS. | status `ENTREGUE` |
| Usuário | Conta de um funcionário para acessar as APIs administrativas, com e-mail, senha protegida por hash e um perfil: Atendente, Mecânico ou Gestor. Um usuário inativo não consegue entrar. O cliente não tem usuário. | `User` |
| Atendente | Funcionário que recebe o cliente, abre a OS e registra a entrega. | perfil `Attendant` |
| Mecânico | Funcionário que faz o diagnóstico e executa os serviços. | perfil `Mechanic` |
| Gestor | Responsável pelos cadastros, pelo estoque e pelo acompanhamento das métricas. | perfil `Manager` |

## Termos que NÃO usamos (e o termo correto)

| Evitar | Usar |
|---|---|
| Pedido, chamado, ticket | Ordem de Serviço |
| Carro | Veículo |
| Produto, material | Peça ou Insumo |
| Cotação, proposta | Orçamento |
| Concluída, pronta | Finalizada |
| OS criada | OS recebida |
| Diagnóstico realizado | Diagnóstico concluído |
| Peca (sozinho), ItemOrdemDeServico | PecaInsumo, `ServiceOrderServiceItem` / `ServiceOrderPartItem` |
