using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Grpc.Net.Client;
using PreProcessorService;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

class Program
{
    static readonly object statusLock = new();
    static readonly object bufferLock = new();
    static readonly object fileLock = new();

    static Dictionary<string, WavyStatus> statusMap = new();
    static Dictionary<string, WavyConfig> configMap = new();
    static Dictionary<string, List<string>> dataBuffers = new();

    static readonly string statusPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "agregador_wavy.csv");
    static readonly string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "agregador_config.csv");

    static RabbitMQSubscriber subscriber;

    static void Main(string[] args)
    {
        LoadStatus(statusPath);
        LoadConfig(configPath);

        subscriber = new RabbitMQSubscriber(ProcessRabbitMQMessage);

        Console.WriteLine("[AGREGADOR] A ouvir mensagens do RabbitMQ...");
        while (true)
        {
            Thread.Sleep(1000);
        }
    }

    static void ProcessRabbitMQMessage(string routingKey, string message)
    {
        Console.WriteLine($"[RABBITMQ] Mensagem recebida no tópico {routingKey}: {message}");

        string id = ExtractIdFromMessage(message);

        lock (bufferLock)
        {
            if (!dataBuffers.ContainsKey(id))
                dataBuffers[id] = new List<string>();
            dataBuffers[id].Add(message);

            if (configMap.ContainsKey(id) && dataBuffers[id].Count >= configMap[id].Volume)
            {
                var lote = new List<string>(dataBuffers[id]);
                dataBuffers[id].Clear();

                var dadosProcessados = PreProcessarDadosComGRPC(lote);
                EnviarParaServidor(dadosProcessados, configMap[id].ServerIP, configMap[id].ServerPort);

                lock (statusLock)
                {
                    if (statusMap.ContainsKey(id))
                        statusMap[id].LastSync = DateTime.UtcNow;
                }

                SaveStatus(statusPath);
            }
        }
    }

    static string ExtractIdFromMessage(string message)
    {
        var parts = message.Split('|');
        return parts.Length > 0 ? parts[0] : "unknown";
    }

    static List<string> PreProcessarDadosComGRPC(List<string> dados)
    {
        var channel = Grpc.Net.Client.GrpcChannel.ForAddress("http://localhost:5280");

        var client = new PreProcessor.PreProcessorClient(channel);

        var request = new DataRequest
        {
            RawData = string.Join("\n", dados),
            Format = "csv"
        };

        var response = client.PreProcessData(request);
        return new List<string> { response.ProcessedData };
    }

    static void LoadStatus(string path)
    {
        if (!File.Exists(path)) return;

        foreach (var line in File.ReadAllLines(path))
        {
            var parts = line.Split(':');
            if (parts.Length < 4) continue;

            try
            {
                DateTime lastSync;
                if (!DateTime.TryParse(parts[3], null, DateTimeStyles.RoundtripKind, out lastSync))
                {
                    Console.WriteLine("[AGREGADOR] Erro a ler estado: formato inválido de data -> " + parts[3]);
                    lastSync = DateTime.UtcNow; // fallback para evitar crash
                }

                statusMap[parts[0]] = new WavyStatus
                {
                    WavyID = parts[0],
                    Status = parts[1],
                    DataTypes = parts[2],
                    LastSync = lastSync
                };
            }
            catch (Exception e)
            {
                Console.WriteLine("[AGREGADOR] Erro a ler estado: " + e.Message);
            }
        }
    }



    static void SaveStatus(string path)
    {
        try
        {
            var lines = new List<string>();
            lock (statusLock)
            {
                foreach (var s in statusMap.Values)
                    lines.Add($"{s.WavyID}:{s.Status}:{s.DataTypes}:{s.LastSync:o}");
            }

            lock (fileLock)
            {
                File.WriteAllLines(path, lines);
            }

            Console.WriteLine("[AGREGADOR] Estado atualizado em " + path);
        }
        catch (Exception ex)
        {
            Console.WriteLine("[AGREGADOR] Erro ao guardar estado: " + ex.Message);
        }
    }

    static void LoadConfig(string path)
    {
        if (!File.Exists(path)) return;

        foreach (var line in File.ReadAllLines(path))
        {
            var parts = line.Split(':');
            if (parts.Length < 5) continue;

            configMap[parts[0]] = new WavyConfig
            {
                WavyID = parts[0],
                PreProcess = parts[1],
                Volume = int.Parse(parts[2]),
                ServerIP = parts[3],
                ServerPort = int.Parse(parts[4])
            };
        }
    }

    static void EnviarParaServidor(List<string> linhas, string ip, int porta)
    {
        try
        {
            Console.WriteLine($"[DEBUG] Vai tentar enviar para {ip}:{porta}");

            using TcpClient cliente = new(ip, porta);
            using NetworkStream stream = cliente.GetStream();

            foreach (var linha in linhas)
            {
                string msg = "DATA|" + linha;
                byte[] buffer = Encoding.ASCII.GetBytes(msg);
                stream.Write(buffer, 0, buffer.Length);
                Console.WriteLine($"[DEBUG] Mensagem enviada: {msg}");
            }

            Console.WriteLine($"[AGREGADOR] Dados enviados para {ip}:{porta}.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("[AGREGADOR] Erro ao enviar para servidor: " + ex.Message);
        }
    }
}

class WavyStatus
{
    public string WavyID { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string DataTypes { get; set; } = string.Empty;
    public DateTime LastSync { get; set; }
}

class WavyConfig
{
    public string WavyID { get; set; } = string.Empty;
    public string PreProcess { get; set; } = string.Empty;
    public int Volume { get; set; }
    public string ServerIP { get; set; } = string.Empty;
    public int ServerPort { get; set; }
}
