using Microsoft.Data.Sqlite;
using VisualizacaoWeb.Models;

namespace VisualizacaoWeb.Data
{
    public class LeitorDados
    {
        private string _caminhoBD = SharedDb.FilePath;



        public List<DadoSensor> ObterTodos()
        {
            var dados = new List<DadoSensor>();

             using var con = new SqliteConnection($"Data Source={_caminhoBD}");
           con.Open();

            var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT WavyID, Sensor, Valor, Timestamp FROM Registos";



            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                dados.Add(new DadoSensor
                {
                    WavyID = reader.GetString(0),
                    TipoSensor = reader.GetString(1),
                    Valor = reader.GetDouble(2),
                    Timestamp = reader.GetDateTime(3)
                });

            }

            return dados;
        }
        public List<Analises> ObterAnalises()
        {
            var analises = new List<Analises>();

            using var con = new SqliteConnection($"Data Source={_caminhoBD}");
            con.Open();

            var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT WavyID, Sensor, TipoAnalise, Resultado, Timestamp FROM Analises";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                analises.Add(new Analises
                {
                    WavyID = reader.GetString(0),
                    Sensor = reader.GetString(1),
                    TipoAnalise = reader.GetString(2),
                    Resultado = reader.GetString(3),
                    Timestamp = DateTime.Parse(reader.GetString(4))
                });
            }

            return analises;
        }

    }
}
