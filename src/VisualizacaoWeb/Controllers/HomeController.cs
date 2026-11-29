using Microsoft.AspNetCore.Mvc;
using VisualizacaoWeb.Data;
using VisualizacaoWeb.Models;
using Grpc.Net.Client;
using PreProcessorService;
using System;

namespace VisualizacaoWeb.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index(DateTime? filtroData)
        {
            var leitor = new LeitorDados();
            var dados = leitor.ObterTodos();

            if (filtroData.HasValue)
            {
                dados = dados
                    .Where(d => d.Timestamp.Date == filtroData.Value.Date)
                    .ToList();
            }

            ViewBag.FiltroData = filtroData?.ToString("yyyy-MM-dd");
            ViewBag.Mensagem = TempData["Mensagem"] as string;

            return View(dados);
        }

        [HttpPost]
        public IActionResult PedirAnalise(string wavyId, string tipoSensor, DateTime dataInicio, DateTime dataFim)
        {
            try
            {
                var httpHandler = new HttpClientHandler();
                // Se quiseres, podes ainda configurar se fosse HTTPS → mas para HTTP puro é suficiente.

                var channel = GrpcChannel.ForAddress("http://localhost:5280", new GrpcChannelOptions
                {
                    HttpHandler = httpHandler
                });

                var client = new PreProcessor.PreProcessorClient(channel);

                var request = new AnaliseRequest
                {
                    WavyID = wavyId,
                    TipoSensor = tipoSensor,
                    DataInicio = dataInicio.ToString("o"),
                    DataFim = dataFim.ToString("o")
                };

                var resposta = client.PedirAnaliseIntervalo(request);

                TempData["Mensagem"] = $"✅ Análise solicitada com sucesso: {resposta.Resultado}";
            }
            catch (Exception ex)
            {
                TempData["Mensagem"] = $"❌ Erro ao solicitar análise: {ex.Message}";
            }

            return RedirectToAction("Index");
        }
        public IActionResult ListaAnalises()
        {
            var leitor = new LeitorDados();

            var analises = leitor.ObterAnalises();

            return View(analises);
        }

        public IActionResult Graficos(string wavyId = "WAVY001", string tipoSensor = "Acelerometro")
        {
            var leitor = new LeitorDados();

            // Obter dados para o gráfico
            var dados = leitor.ObterTodos()
                .Where(d => d.WavyID == wavyId && d.TipoSensor == tipoSensor)
                .OrderBy(d => d.Timestamp)
                .ToList();

            // Obter lista de WAVYs distintos
            var wavyIds = leitor.ObterTodos()
                .Select(d => d.WavyID)
                .Distinct()
                .OrderBy(id => id)
                .ToList();

            // Obter lista de sensores distintos
            var sensores = leitor.ObterTodos()
                .Select(d => d.TipoSensor)
                .Distinct()
                .OrderBy(s => s)
                .ToList();

            // Passar listas para a ViewBag
            ViewBag.WavyID = wavyId;
            ViewBag.TipoSensor = tipoSensor;
            ViewBag.WavyIds = wavyIds;
            ViewBag.Sensores = sensores;

            return View(dados);
        }
    }
}
