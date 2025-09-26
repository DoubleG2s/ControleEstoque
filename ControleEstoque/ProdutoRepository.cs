using System;
using System.Collections.Generic;
using System.Data;      
using Npgsql;
using NpgsqlTypes;

namespace ControleEstoque
{
    public class ProdutoRepository
    {
        private readonly DbConnection _factory;
        public ProdutoRepository(DbConnection factory) => _factory = factory;

        public void EnsureSchema()
        {
            using (var conn = _factory.GetConnection())
            using (var cmd = conn.CreateCommand())
            {
                
                cmd.CommandText = @"
                    CREATE TABLE IF NOT EXISTS produto (
                      id_produto  SERIAL PRIMARY KEY,
                      nome        VARCHAR(45) NOT NULL,
                      preco       NUMERIC(10,2) NOT NULL,
                      quantidade  INTEGER NOT NULL DEFAULT 0
                    );";
                cmd.ExecuteNonQuery();
            }
        }

        public List<Produto> GetAll()
        {
            var list = new List<Produto>();
            using (var conn = _factory.GetConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT id_produto, nome, preco, quantidade FROM produto ORDER BY nome;";
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                        list.Add(Map(rd));
                }
            }
            return list;
        }

        
        public Produto AddOrUpdateByName(string nome, decimal preco, int quantidade)
        {
            using (var conn = _factory.GetConnection())
            using (var tx = conn.BeginTransaction())
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = @"
                    WITH upd AS (
                        UPDATE produto
                           SET preco = @p, quantidade = quantidade + @q
                         WHERE lower(nome) = lower(@n)
                         RETURNING id_produto, nome, preco, quantidade
                    ),
                    ins AS (
                        INSERT INTO produto (nome, preco, quantidade)
                        SELECT @n, @p, @q
                        WHERE NOT EXISTS (SELECT 1 FROM upd)
                        RETURNING id_produto, nome, preco, quantidade
                    )
                    SELECT id_produto, nome, preco, quantidade FROM upd
                    UNION ALL
                    SELECT id_produto, nome, preco, quantidade FROM ins
                    LIMIT 1;";

                cmd.Parameters.Add("@p", NpgsqlTypes.NpgsqlDbType.Numeric).Value = preco;
                cmd.Parameters.Add("@q", NpgsqlTypes.NpgsqlDbType.Integer).Value = quantidade;
                cmd.Parameters.Add("@n", NpgsqlTypes.NpgsqlDbType.Varchar, 45).Value = nome;

                try
                {
                    Produto ret;
                    
                    using (var rd = cmd.ExecuteReader(System.Data.CommandBehavior.SingleRow))
                    {
                        if (!rd.Read())
                            throw new InvalidOperationException("Upsert não retornou linha.");
                        ret = Map(rd);
                    } 

                    tx.Commit();    
                    return ret;
                }
                catch (Exception ex)
                {
                    try { tx.Rollback(); } catch { /* ignora rollback falho */ }
                    throw new ApplicationException(
                        $"Erro no AddOrUpdateByName (nome='{nome}', preco={preco}, qtd={quantidade}): {ex.Message}", ex);
                }
            }
        }

        public Produto UpdatePreco(int idProduto, decimal novoPreco)
        {
            using (var conn = _factory.GetConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    UPDATE produto SET preco = @p
                     WHERE id_produto = @id
                    RETURNING id_produto, nome, preco, quantidade;";
                cmd.Parameters.Add("@p", NpgsqlDbType.Numeric).Value = novoPreco;
                cmd.Parameters.Add("@id", NpgsqlDbType.Integer).Value = idProduto;

                using (var rd = cmd.ExecuteReader(CommandBehavior.SingleRow))
                {
                    if (!rd.Read()) return null;
                    return Map(rd);
                }
            }
        }

        public Produto UpdateQuantidade(int idProduto, int delta)
        {
            using (var conn = _factory.GetConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    UPDATE produto
                       SET quantidade = GREATEST(quantidade + @d, 0)
                     WHERE id_produto = @id
                    RETURNING id_produto, nome, preco, quantidade;";
                cmd.Parameters.Add("@d", NpgsqlDbType.Integer).Value = delta;
                cmd.Parameters.Add("@id", NpgsqlDbType.Integer).Value = idProduto;

                using (var rd = cmd.ExecuteReader(CommandBehavior.SingleRow))
                {
                    if (!rd.Read()) return null;
                    return Map(rd);
                }
            }
        }

        private static Produto Map(IDataRecord rd)
        {
            return new Produto
            {
                IdProduto = rd.GetInt32(0),
                Nome = rd.GetString(1),
                Preco = rd.GetDecimal(2),
                Quantidade = rd.GetInt32(3)
            };
        }
    }
}
