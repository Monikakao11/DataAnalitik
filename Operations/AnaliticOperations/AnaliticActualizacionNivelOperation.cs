using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using APPCORE;
using Operations.AnaliticOperations.Model;
using Operations.EstadisticModule;
using Operations.Utility;
using static Operations.EstadisticModule.EstadisticConfig;

namespace Operations.AnaliticOperations
{
    /// <summary>
    /// KPI 1 - H1: Los recursos de educación técnica/secundaria presentan menor
    /// tasa de actualización comparados con primaria.
    /// Variables: nivel_educativo vs anio_publicacion
    /// </summary>
    public class AnaliticActualizacionNivelOperation
    {
        static readonly Dictionary<string, ModelProperty> ModelObject = new Dictionary<string, ModelProperty>
        {
            ["Anio_Publicacion"] = new ModelProperty { Type = "NUMBER" },
            ["Cantidad_Recursos"] = new ModelProperty { Type = "NUMBER" }
        };

        public static async Task<object?> GetByPeriodo(DataAnaliticRequest request)
        {
            var bdData = new V_Analisis_Biblioteca().Where<V_Analisis_Biblioteca>(
                FilterData.GreaterEqual("Fecha", request.Desde),
                FilterData.LessEqual("Fecha", request.Hasta)
            );

            var config = new HipotesisTestConfig<V_Analisis_Biblioteca>()
                .ConVariableIndependiente("Nivel_Educativo")
                .ConVariableDependiente("Anio_Publicacion")
                .AgruparPor("Nivel_Educativo")
                .ConSignificancia(0.05)
                .ConMinEfectoRelevante(0.10)
                .UsarPrueba("Spearman");

            var resultado = await HipotesisTestService.EjecutarPruebaAsync(bdData, config);

            // Agrupación manual: promedio de Anio_Publicacion por Nivel_Educativo
            var agrupado = bdData
                .GroupBy(r => r.Nivel_Educativo ?? "Sin nivel")
                .OrderBy(g => g.First().Orden_Academico)
                .ToDictionary(
                    g => g.Key,
                    g => (object)new List<object>
                    {
                        new Dictionary<string, object>
                        {
                            ["Nivel_Educativo"] = g.Key,
                            ["Anio_Publicacion"] = Math.Round(g.Average(r => r.Anio_Publicacion ?? 0), 1),
                            ["Cantidad_Recursos"] = g.Count(),
                            ["count"] = g.Count()
                        }
                    }
                );

            var metricLevels = new Dictionary<string, object>();
            foreach (var kvp in agrupado)
            {
                var lista = (List<object>)kvp.Value;
                var item = (Dictionary<string, object>)lista[0];
                var anio = Convert.ToDouble(item["Anio_Publicacion"]);
                var cnt = Convert.ToInt32(item["Cantidad_Recursos"]);
                metricLevels[kvp.Key] = new Dictionary<string, object>
                {
                    ["Anio_Publicacion"] = new Dictionary<string, object>
                    {
                        ["count"] = cnt,
                        ["sum"] = anio * cnt,
                        ["avg"] = anio,
                        ["pct"] = 0
                    },
                    ["Cantidad_Recursos"] = new Dictionary<string, object>
                    {
                        ["count"] = cnt,
                        ["sum"] = cnt,
                        ["avg"] = cnt,
                        ["pct"] = 0
                    }
                };
            }

            var result = new DataGroupingHelper.DataGroupingResult
            {
                groupedData = agrupado,
                metricLevels = metricLevels,
                hipotesisTestResults = new List<HipotesisTestResult> { resultado }
            };

            return result;
        }
    }
}
