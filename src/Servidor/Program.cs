// SERVIDOR - Receção e Armazenamento de Dados com nova base de dados
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.IO;
using System.Data.SQLite;
using System.Globalization;

class Program
{
    static readonly object fileLock = new();
    static readonly object dbLock = new();

    static void Main(string[] args)
    {
        BaseDeDados.Inicializar();

        int port = 5000;
        TcpListener listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        Console.WriteLine("[SERVIDOR] A ouvir na porta " + port);

        while (true)
        {
            TcpClient client = listener.AcceptTcpClient();
            Console.WriteLine("[SERVIDOR] Nova conexão.");
            Thread thread = new(() => HandleClient(client));
            thread.Start();
        }
    }

    static void HandleClient(TcpClient client)
    {
        using NetworkStream stream = client.GetStream();
        byte[] buffer = new byte[1024];

        try
        {
            int bytesRead = stream.Read(buffer, 0, buffer.Length);
            if (bytesRead > 0)
            {
                string data = Encoding.ASCII.GetString(buffer, 0, bytesRead);
                Console.WriteLine("[SERVIDOR] Recebido: " + data);

                string[] mensagens = data.Split("DATA|", StringSplitOptions.RemoveEmptyEntries);

                foreach (string msg in mensagens)
                {
                    string[] partes = msg.Split('|');
                    if (partes.Length >= 4)
                    {
                        string wavyID = partes[0];
                        string sensor = partes[1];
                        if (double.TryParse(partes[2], NumberStyles.Any, CultureInfo.InvariantCulture, out double valor))
                        {
                            string timestamp = partes[3];

                            lock (fileLock)
                            {
                                File.AppendAllText("dadosServidor.txt", "DATA|" + msg + Environment.NewLine);
                            }

                            lock (dbLock)
                            {
                                BaseDeDados.InserirDado(wavyID, sensor, valor, timestamp);
                                
                            }
                        }
                        else
                        {
                            Console.WriteLine("[SERVIDOR] ⚠️ Valor inválido: " + partes[2]);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("[SERVIDOR] Erro: " + ex.Message);
        }
        finally
        {
            client.Close();
        }
    }
}

static class BaseDeDados
{
    private static readonly string dbPath = SharedDb.FilePath;


    private static readonly object dbLock = new();

    public static void Inicializar()
    {
        if (!File.Exists(dbPath))
        {
            SQLiteConnection.CreateFile(dbPath);
            using var con = new SQLiteConnection($"Data Source={dbPath};Version=3;");
            con.Open();

            string sql = @"
                CREATE TABLE IF NOT EXISTS Registos (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    WavyID TEXT NOT NULL,
                    Sensor TEXT NOT NULL,
                    Valor REAL NOT NULL,
                    Timestamp TEXT NOT NULL
                );";
            using var cmd = new SQLiteCommand(sql, con);
            cmd.ExecuteNonQuery();

            string sql2 = @"
                CREATE TABLE IF NOT EXISTS Analises (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    WavyID TEXT NOT NULL,
                    Sensor TEXT NOT NULL,
                    TipoAnalise TEXT NOT NULL,
                    Resultado TEXT NOT NULL,
                    Timestamp TEXT NOT NULL
                );";
            using var cmd2 = new SQLiteCommand(sql2, con);
            cmd2.ExecuteNonQuery();

            Console.WriteLine("[SQLITE] Nova base de dados criada.");
        }
        else
        {
            Console.WriteLine("[SQLITE] Base de dados existente encontrada.");
        }
    }

    public static void InserirDado(string id, string sensor, double valor, string timestamp)
    {
        try
        {
            lock (dbLock)
            {
                using var con = new SQLiteConnection($"Data Source={dbPath};Version=3;");
                con.Open();

                string sql = "INSERT INTO Registos (WavyID, Sensor, Valor, Timestamp) VALUES (@id, @sensor, @valor, @timestamp)";
                using var cmd = new SQLiteCommand(sql, con);

                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.AddWithValue("@sensor", sensor);
                cmd.Parameters.AddWithValue("@valor", valor);
                cmd.Parameters.AddWithValue("@timestamp", timestamp);

                cmd.ExecuteNonQuery();
                Console.WriteLine($"[SQLITE] Inserido com sucesso: {id}, {sensor}, {valor}, {timestamp}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("[SQLITE] ERRO ao inserir: " + ex.Message);
        }
    }

    public static void InserirAnalise(string wavyID, string sensor, string tipo, string resultado, string timestamp)
    {
        try
        {
            lock (dbLock)
            {
                using var con = new SQLiteConnection($"Data Source={dbPath};Version=3;");
                con.Open();

                string sql = "INSERT INTO Analises (WavyID, Sensor, TipoAnalise, Resultado, Timestamp) VALUES (@wavyID, @sensor, @tipo, @resultado, @timestamp)";
                using var cmd = new SQLiteCommand(sql, con);

                cmd.Parameters.AddWithValue("@wavyID", wavyID);
                cmd.Parameters.AddWithValue("@sensor", sensor);
                cmd.Parameters.AddWithValue("@tipo", tipo);
                cmd.Parameters.AddWithValue("@resultado", resultado);
                cmd.Parameters.AddWithValue("@timestamp", timestamp);

                cmd.ExecuteNonQuery();
                Console.WriteLine($"[SQLITE] Análise guardada: {wavyID}, {sensor}, {tipo} = {resultado}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("[SQLITE] ERRO ao guardar análise: " + ex.Message);
        }
    }
}
