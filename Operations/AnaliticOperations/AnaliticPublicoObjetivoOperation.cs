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
    /// KPI 4 - H6: Los recursos dirigidos a docentes presentan menor disponibilidad
    /// que los orientados a estudiantes.
    /// Variables: publico_objetivo vs cantidad_recursos
    /// </summary>
    public class AnaliticPublicoObjetivoOperation
    {
        static readonly Dictionary<string, ModelProperty> ModelObject = new Dictionary<string, ModelProperty>
        {
            ["Cantidad_Recursos"] = new ModelProperty { Type = "NUMBER" },
            ["Espacios_Lectura"] = new ModelProperty { Type = "NUMBER" }
        };

        public static async Task<object?> GetByPeriodo(DataAnaliticRequest request)
        {
            var bdData = new V_Analisis_Biblioteca().Where<V_Analisis_Biblioteca>(
    FilterData.GreaterEqual("Fecha", request.Desde),
    FilterData.LessEqual("Fecha", request.Hasta),
    FilterData.NotIn("Publico_Objetivo", "Familias")
);

            var config = new HipotesisTestConfig<V_Analisis_Biblioteca>()
                .ConVariableIndependiente("Publico_Objetivo")
                .ConVariableDependiente("Cantidad_Recursos")
                .AgruparPor("Publico_Objetivo", "Anio")
                .ConSignificancia(0.05)
                .ConMinEfectoRelevante(0.10)
                .UsarPrueba("Spearman");

            var resultado = await HipotesisTestService.EjecutarPruebaAsync(bdData, config);

            var agrupado = bdData
    .GroupBy(r => r.Publico_Objetivo ?? "Sin público")
    .OrderBy(g => g.Key)
    .ToDictionary(
        g => g.Key,
        g => (object)new List<object>
        {
            new Dictionary<string, object>
            {
                ["Publico_Objetivo"] = g.Key,
                ["Cantidad_Recursos"] = g.Sum(r => r.Cantidad_Recursos ?? 0),
                ["count"] = g.Count()
            }
        }
    );

            var metricLevels = new Dictionary<string, object>();
            foreach (var kvp in agrupado)
            {
                var lista = (List<object>)kvp.Value;
                var item = (Dictionary<string, object>)lista[0];
                var cant = Convert.ToInt32(item["Cantidad_Recursos"]);
                metricLevels[kvp.Key] = new Dictionary<string, object>
                {
                    ["Cantidad_Recursos"] = new Dictionary<string, object>
                    {
                        ["count"] = cant,
                        ["sum"] = cant,
                        ["avg"] = cant,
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
