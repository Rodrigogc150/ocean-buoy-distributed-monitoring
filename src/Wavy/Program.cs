// WAVY - Cliente IoT com Publicação via RabbitMQ
using System;
using System.Globalization;
using System.Text;
using System.Threading;

namespace Wavy
{
    class Program
    {
        static void Main(string[] args)
        {
            if (args.Length >= 2 && args[1].StartsWith("--multi"))
            {
                int numWavys = 0;
                int numMensagens = 10;

                if (int.TryParse(args[1].Replace("--multi", ""), out int n))
                    numWavys = n;

                if (args.Length >= 3 && args[2].StartsWith("--msgs"))
                    int.TryParse(args[2].Replace("--msgs", ""), out numMensagens);

                if (numWavys <= 0 || numMensagens <= 0)
                {
                    Console.WriteLine("Parâmetros inválidos. Exemplo: Wavy 127.0.0.1 --multi5 --msgs10");
                    return;
                }

                for (int i = 1; i <= numWavys; i++)
                {
                    string wavyID = $"WAVY{i:D3}";
                    Thread t = new(() => SimularWavy(wavyID, numMensagens));
                    t.Start();
                    Thread.Sleep(200);
                }

                Console.WriteLine($"\n{numWavys} WAVYs simuladas. Pressiona Enter para terminar...");
                Console.ReadLine();
            }
            else
            {
                Console.WriteLine("Uso: Wavy <IP> --multiN [--msgsX]");
            }
        }

        static void SimularWavy(string wavyID, int numMensagens)
        {
            string[] sensorTypes = { "Acelerometro", "Giroscopio" };
            Random random = new();

            using var publisher = new RabbitMQPublisher();

            for (int i = 0; i < numMensagens; i++)
            {
                string sensor = sensorTypes[i % sensorTypes.Length];
                double valor = Math.Round(random.NextDouble() * 10, 2);
                string timestamp = DateTime.UtcNow.ToString("o");

                string msg = $"{wavyID}|{sensor}|{valor.ToString(CultureInfo.InvariantCulture)}|{timestamp}";
                publisher.PublicarDados(sensor, msg);
                Console.WriteLine($"[{wavyID}] Publicado: {msg}");
                Thread.Sleep(1000);
            }

            Console.WriteLine($"[{wavyID}] Finalizado.");
        }
    }
}
