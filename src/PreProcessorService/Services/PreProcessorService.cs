using Grpc.Core;
using Microsoft.Data.Sqlite;
using System.Threading.Tasks;

namespace PreProcessorService
{
    public class PreProcessorServiceImpl : PreProcessor.PreProcessorBase
    {
        public override Task<DataResponse> PreProcessData(DataRequest request, ServerCallContext context)
        {
            // O RawData chega como um bloco de linhas separadas por \n
            var linhas = request.RawData.Split('\n', StringSplitOptions.RemoveEmptyEntries);

            double soma = 0;
            int count = 0;
            string wavyId = "";
            string sensor = "";
            string timestamp = "";

            foreach (var linha in linhas)
            {
                var parts = linha.Split('|');
                if (parts.Length >= 4)
                {
                    wavyId = parts[0];
                    sensor = parts[1];
                    if (double.TryParse(parts[2], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double valor))
                    {
                        soma += valor;
                        count++;
                    }
                    timestamp = parts[3];
                }
            }

            string processedData;

            if (count > 0)
            {
                double average = soma / count;
                // Formato compatível com o que o Servidor espera:
                processedData = $"{wavyId}|{sensor}|{average.ToString(System.Globalization.CultureInfo.InvariantCulture)}|{timestamp}";
            }
            else
            {
                // fallback se não conseguir calcular
                processedData = request.RawData;
            }

            var response = new DataResponse
            {
                ProcessedData = processedData
            };

            return Task.FromResult(response);
        }


        public override Task<AnaliseResponse> PedirAnaliseIntervalo(AnaliseRequest request, ServerCallContext context)
        {
            double average = 0;
            double max = 0;
            double min = 0;

            string dbPath = SharedDb.FilePath;

            using var con = new SqliteConnection($"Data Source={dbPath};");
            con.Open();
            var cmd = con.CreateCommand();
            cmd.CommandText = @"
        SELECT AVG(Valor), MAX(Valor), MIN(Valor)
        FROM Registos
        WHERE WavyID = @wavyId
          AND Sensor = @sensor
          AND Timestamp BETWEEN @dataInicio AND @dataFim
    ";
            cmd.Parameters.AddWithValue("@wavyId", request.WavyID);
            cmd.Parameters.AddWithValue("@sensor", request.TipoSensor);
            cmd.Parameters.AddWithValue("@dataInicio", request.DataInicio);
            cmd.Parameters.AddWithValue("@dataFim", request.DataFim);

            using (var reader = cmd.ExecuteReader())
            {
                if (reader.Read())
                {
                    if (!reader.IsDBNull(0)) average = reader.GetDouble(0);
                    if (!reader.IsDBNull(1)) max = reader.GetDouble(1);
                    if (!reader.IsDBNull(2)) min = reader.GetDouble(2);
                }
            }

            // Construir a mensagem completa
            string resultadoFinal = $"WAVY: {request.WavyID}, Sensor: {request.TipoSensor} → Average: {average:F2}, Max: {max:F2}, Min: {min:F2}";

            // Gravar na tabela Analises
            using var con2 = new SqliteConnection($"Data Source={dbPath};");
            con2.Open();
            var cmd2 = con2.CreateCommand();
            cmd2.CommandText = "INSERT INTO Analises (WavyID, Sensor, TipoAnalise, Resultado, Timestamp) VALUES (@w, @s, 'intervalo', @r, @t)";
            cmd2.Parameters.AddWithValue("@w", request.WavyID);
            cmd2.Parameters.AddWithValue("@s", request.TipoSensor);
            cmd2.Parameters.AddWithValue("@r", resultadoFinal);
            cmd2.Parameters.AddWithValue("@t", DateTime.UtcNow.ToString("o"));
            cmd2.ExecuteNonQuery();

            return Task.FromResult(new AnaliseResponse
            {
                Resultado = resultadoFinal
            });
        }

    }


}

