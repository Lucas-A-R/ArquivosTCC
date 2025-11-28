using UnityEngine;
using System.IO;
using System.Text;
using System;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine.Profiling;

public class SessionLogger : MonoBehaviour
{
    [Header("Referências")]
    public ArmForwardOrButton gestureManager;
    public VRLocomotion_OVR locomotion;

    // Sessão
    private float sessionStartTime;

    // FPS
    private int frameCount = 0;
    private float fpsSum = 0f;
    private float minFPS = float.MaxValue;
    private float maxFPS = 0f;

    // Resposta do gesto
    private float totalResponseDelay = 0f;
    private int responseSamples = 0;

    void Start()
    {
        sessionStartTime = Time.time;
    }

    void Update()
    {
        // FPS tracking
        float fps = 1.0f / Time.deltaTime;
        fpsSum += fps;
        frameCount++;
        if (fps < minFPS) minFPS = fps;
        if (fps > maxFPS) maxFPS = fps;

        // Tempo de resposta do gesto
        if (gestureManager.responseDelay > 0f)
        {
            totalResponseDelay += gestureManager.responseDelay;
            responseSamples++;
            gestureManager.responseDelay = 0f;
        }
    }

    void OnApplicationQuit()
    {
        float sessionTime = Time.time - sessionStartTime;
        float avgFPS = frameCount > 0 ? fpsSum / frameCount : 0f;
        float avgResponse = responseSamples > 0 ? totalResponseDelay / responseSamples : 0f;

        // Montar relatório
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("===== Relatório de Sessão VR =====");
        sb.AppendLine("Data/Hora: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"));
        sb.AppendLine("Tempo total de sessão: " + sessionTime.ToString("F2") + "s");
        sb.AppendLine("Distância percorrida: " + locomotion.distanceTravelled.ToString("F2") + "m");
        sb.AppendLine();

        sb.AppendLine("---- Desempenho Técnico ----");
        sb.AppendLine("FPS médio: " + avgFPS.ToString("F2"));
        sb.AppendLine("FPS mínimo: " + minFPS.ToString("F2"));
        sb.AppendLine("FPS máximo: " + maxFPS.ToString("F2"));

#if UNITY_EDITOR
        sb.AppendLine();
        sb.AppendLine("---- Rendering (Editor) ----");
        sb.AppendLine("Draw Calls: " + UnityStats.drawCalls);
        sb.AppendLine("Triângulos: " + UnityStats.triangles);
        sb.AppendLine("Batches: " + UnityStats.batches);
#endif

        sb.AppendLine();
        sb.AppendLine("---- Memória ----");
        sb.AppendLine("Memória reservada: " + (Profiler.GetTotalReservedMemory() / (1024 * 1024)) + " MB");
        sb.AppendLine("Memória usada (Mono): " + (Profiler.GetMonoUsedSize() / (1024 * 1024)) + " MB");
        sb.AppendLine("Heap Mono alocada: " + (Profiler.GetMonoHeapSize() / (1024 * 1024)) + " MB");

        sb.AppendLine();
        sb.AppendLine("---- GPU ----");
        sb.AppendLine("Tipo de GPU: " + SystemInfo.graphicsDeviceName);
        sb.AppendLine("Memória gráfica: " + SystemInfo.graphicsMemorySize + " MB");

        sb.AppendLine();
        sb.AppendLine("---- Desempenho In-Game ----");
        sb.AppendLine("Gestos detectados: " + gestureManager.gestureCount);
        sb.AppendLine("Botões usados: " + gestureManager.buttonCount);
        sb.AppendLine("Tempo médio de resposta: " + avgResponse.ToString("F3") + "s");
        sb.AppendLine("==================================");

        // Criar pasta "Relatorios" dentro de Assets
        string folderPath = Application.dataPath + "/Relatorios";
        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
        }

        // Nome do arquivo com data e hora
        string fileName = "Relatorio_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt";
        string fullPath = Path.Combine(folderPath, fileName);

        // Salvar arquivo
        File.WriteAllText(fullPath, sb.ToString());

        Debug.Log("Relatório salvo em: " + fullPath);
    }
}
