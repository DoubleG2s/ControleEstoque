using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Npgsql;

namespace ControleEstoque
{
    public class DbConnection
    {
        private readonly string _connectionString;

        public DbConnection()
        {
            // String de conexão
            _connectionString = "Host=localhost;Port=5432;Username=postgres;Password=SeF2ew5xutre;Database=db_estoque;";
        }

        /// <summary>
        /// Retorna uma conexão com o PostgreSQL.
        /// </summary>
        public NpgsqlConnection GetConnection()
        {
            var conn = new NpgsqlConnection(_connectionString);

            try
            {
                conn.Open();
                Console.WriteLine("✅ Conexão aberta com sucesso!");
            }
            catch (Exception ex)
            {
                Console.WriteLine("❌ Erro ao conectar: " + ex.Message);
                throw;
            }

            return conn;
        }
    }
}

