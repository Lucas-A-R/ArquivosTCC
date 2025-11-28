using UnityEngine;
using UnityEngine.InputSystem;
using System.IO;
using System.Reflection;

public class GestureManagerIntegrado : MonoBehaviour
{
    [Header("Referências")]
    public Transform rightHand;
    public Transform leftHand;
    public bool usarMaoDireita = true;

    [Header("Input System")]
    public InputActionProperty triggerAction; // arraste a Action "Trigger" no Inspector

    [Header("MiVRy (reflexão)")]
    public MonoBehaviour miVRyComponent;
    public string engineFieldName = "gr";
    public string engineTypeName = "GestureRecognition.GestureRecognition";
    public string loadDbMethodName = "LoadGestureDatabase";

    [Header("Configuração")]
    public string gestureDatabaseFile = "Gestures/Sample_Gestures.dat";
    public float confidenceThreshold = 0.6f;

    public delegate void GestureRecognized(string gestureName, double confidence);
    public event GestureRecognized OnGestureRecognized;

    private object engineInstance;
    private MethodInfo startStrokeMI;
    private MethodInfo continueStrokeMI;
    private MethodInfo endStrokeMI;
    private MethodInfo getGestureNameMI;
    private MethodInfo loadDbMI;

    private bool capturing = false;

    void Awake()
    {
        if (miVRyComponent == null)
        {
            Debug.LogError("⚠ Nenhum componente MiVRy atribuído no Inspector!");
            return;
        }

        var asm = miVRyComponent.GetType().Assembly;
        var engineType = asm.GetType(engineTypeName);
        if (engineType == null)
        {
            Debug.LogError($"Não foi possível localizar o tipo {engineTypeName}");
            return;
        }

        var field = miVRyComponent.GetType().GetField(engineFieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (field == null)
        {
            Debug.LogError($"Campo '{engineFieldName}' não encontrado em {miVRyComponent.GetType().Name}");
            return;
        }

        engineInstance = field.GetValue(miVRyComponent);

        startStrokeMI = engineType.GetMethod("StartStroke");
        continueStrokeMI = engineType.GetMethod("ContinueStroke");
        endStrokeMI = engineType.GetMethod("EndStroke");
        getGestureNameMI = engineType.GetMethod("GetGestureName");
        loadDbMI = engineType.GetMethod(loadDbMethodName);

        if (loadDbMI != null && !string.IsNullOrEmpty(gestureDatabaseFile))
        {
            string path = Path.Combine(Application.dataPath, gestureDatabaseFile);
            if (File.Exists(path))
            {
                loadDbMI.Invoke(engineInstance, new object[] { path });
                Debug.Log("✅ Gesture DB carregada de: " + path);
            }
            else
            {
                Debug.LogWarning("⚠ Arquivo de gestos não encontrado em: " + path);
            }
        }
    }

    void Update()
    {
        if (engineInstance == null) return;

        var hand = usarMaoDireita ? rightHand : leftHand;
        if (hand == null) return;

        // Início do gesto
        if (triggerAction.action.WasPressedThisFrame())
        {
            capturing = true;
            startStrokeMI.Invoke(engineInstance, new object[] { 0, hand.position, hand.rotation });
        }

        // Continuação
        if (capturing)
        {
            continueStrokeMI.Invoke(engineInstance, new object[] { 0, hand.position, hand.rotation });
        }

        // Fim do gesto
        if (triggerAction.action.WasReleasedThisFrame())
        {
            capturing = false;
            object[] args = new object[] { 0, 0.0 };
            int gestureId = (int)endStrokeMI.Invoke(engineInstance, args);
            double confidence = (double)args[1];

            if (gestureId >= 0)
            {
                string gestureName = (string)getGestureNameMI.Invoke(engineInstance, new object[] { gestureId });
                Debug.Log($"Reconhecido: {gestureName} (conf {confidence:F2})");
                if (confidence >= confidenceThreshold)
                {
                    OnGestureRecognized?.Invoke(gestureName, confidence);
                }
            }
            else
            {
                Debug.Log("Nenhum gesto reconhecido.");
            }
        }
    }
}
