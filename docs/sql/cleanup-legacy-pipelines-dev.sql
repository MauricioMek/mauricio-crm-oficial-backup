-- Saneamento NAO destrutivo dos pipelines de teste do banco de DESENVOLVIMENTO local.
-- Nenhuma linha e apagada: apenas renomeia/reordena etapas e desativa um pipeline legado.
-- Executar: docker exec -i m2k-postgres psql -U m2k_admin -d m2k_saas < docs/sql/cleanup-legacy-pipelines-dev.sql
BEGIN;

-- 1) "Pipeline Smoke CP5F": Novo | Proposta | Fechamento | TEste  ->  Novo | Qualificação | Proposta | Fechamento
--    Passo 1 estaciona as posicoes (evita colisao de indice unico), passo 2 grava a ordem final.
UPDATE "PipelineStages" SET "OrderIndex" = -("OrderIndex") - 1
 WHERE "PipelineId" = '4c1532d6-9dc6-425f-9f55-c057b2b7b691';

UPDATE "PipelineStages" SET
  "Name" = CASE "Name" WHEN 'TEste' THEN 'Qualificação' ELSE "Name" END,
  "OrderIndex" = CASE
      WHEN "Name" = 'Novo' THEN 0
      WHEN "Name" = 'TEste' THEN 1
      WHEN "Name" = 'Proposta' THEN 2
      WHEN "Name" = 'Fechamento' THEN 3
    END
 WHERE "PipelineId" = '4c1532d6-9dc6-425f-9f55-c057b2b7b691';

UPDATE "Pipelines" SET "Name" = 'Pipeline Comercial'
 WHERE "Id" = '4c1532d6-9dc6-425f-9f55-c057b2b7b691';

-- 2) "Teste 2" (etapa "criei"): desativa em vez de apagar; a oportunidade continua no banco.
UPDATE "Pipelines" SET "IsActive" = false
 WHERE "Id" = '27d06256-8c21-4f8b-bd65-370bd94775ee';

COMMIT;
