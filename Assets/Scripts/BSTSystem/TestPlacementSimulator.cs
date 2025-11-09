using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Script temporal de prueba para simular colocación sin VR
// ESPACIO: colocación correcta | X: colocación incorrecta
public class TestPlacementSimulator : MonoBehaviour
{
    [Header("Configuración de Prueba")]
    [Tooltip("¿Activar el simulador de colocación?")]
    public bool enableSimulator = true;

    private BSTNodeVisual currentSpawnedNode;

    [Header("Info en Pantalla")]
    [Tooltip("¿Mostrar instrucciones en pantalla?")]
    public bool showInstructions = true;

    void Update()
    {
        if (!enableSimulator) return;

        if (currentSpawnedNode == null)
        {
            FindSpawnedNode();
        }

        if (currentSpawnedNode == null) return;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            SimulateCorrectPlacement();
        }

        if (Input.GetKeyDown(KeyCode.X))
        {
            SimulateIncorrectPlacement();
        }
    }

    // Esta función busca el nodo spawneado en la escena
    private void FindSpawnedNode()
    {
        BSTNodeVisual[] allNodes = FindObjectsOfType<BSTNodeVisual>();

        foreach (BSTNodeVisual node in allNodes)
        {
            if (node.logicNode != null && !node.logicNode.isPlaced)
            {
                currentSpawnedNode = node;
                Debug.Log($"🎮 TestPlacementSimulator: Nodo encontrado -> {node.gameObject.name}");
                Debug.Log($"📋 INSTRUCCIONES: Presiona ESPACIO para colocación correcta, X para incorrecta");
                return;
            }
        }

        currentSpawnedNode = null;
    }

    // Esta función simula una colocación correcta del nodo
    // Mueve el nodo a su posición correcta y llama al método de validación
    private void SimulateCorrectPlacement()
    {
        if (currentSpawnedNode == null || currentSpawnedNode.logicNode == null)
        {
            Debug.LogWarning("⚠️ TestPlacementSimulator: No hay nodo para simular colocación");
            return;
        }

        Debug.Log($"✅ TestPlacementSimulator: Simulando colocación CORRECTA de nodo {currentSpawnedNode.logicNode.nodeValue}");

        PlacementZone[] allZones = FindObjectsOfType<PlacementZone>();
        PlacementZone correctZone = null;

        foreach (PlacementZone zone in allZones)
        {
            if (zone.associatedNode != null && 
                zone.associatedNode.nodeValue == currentSpawnedNode.logicNode.nodeValue)
            {
                correctZone = zone;
                break;
            }
        }

        if (correctZone == null)
        {
            Debug.LogError($"❌ TestPlacementSimulator: No se encontró PlacementZone para nodo {currentSpawnedNode.logicNode.nodeValue}");
            return;
        }

        currentSpawnedNode.transform.position = correctZone.transform.position;

        currentSpawnedNode.MarkAsPlacedCorrectly();

        if (BSTTreeManager.Instance != null)
        {
            BSTTreeManager.Instance.OnNodePlacedCorrectly(currentSpawnedNode.logicNode);
        }

        currentSpawnedNode = null;

        Debug.Log($"💚 TestPlacementSimulator: Colocación correcta simulada. Busca el siguiente nodo...");
    }

    // Esta función simula una colocación incorrecta del nodo
    // Activa el feedback de error y destruye el nodo
    private void SimulateIncorrectPlacement()
    {
        if (currentSpawnedNode == null || currentSpawnedNode.logicNode == null)
        {
            Debug.LogWarning("⚠️ TestPlacementSimulator: No hay nodo para simular colocación");
            return;
        }

        Debug.Log($"❌ TestPlacementSimulator: Simulando colocación INCORRECTA de nodo {currentSpawnedNode.logicNode.nodeValue}");

        currentSpawnedNode.MarkAsIncorrect();

        if (BSTTreeManager.Instance != null)
        {
            BSTTreeManager.Instance.OnNodePlacedIncorrectly(currentSpawnedNode.logicNode);
        }

        currentSpawnedNode = null;

        Debug.Log($"🔴 TestPlacementSimulator: Colocación incorrecta simulada. El nodo será destruido y re-spawneado...");
    }

    // Esta función dibuja las instrucciones en pantalla
    void OnGUI()
    {
        if (!showInstructions || !enableSimulator) return;

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 16;
        style.normal.textColor = Color.white;
        style.alignment = TextAnchor.UpperLeft;

        GUI.backgroundColor = new Color(0, 0, 0, 0.7f);
        GUI.Box(new Rect(10, 10, 400, 120), "");

        string instructions = "🎮 TEST PLACEMENT SIMULATOR (FASE 6)\n" +
                            "ESPACIO - Colocación CORRECTA ✅\n" +
                            "X - Colocación INCORRECTA ❌\n";

        if (currentSpawnedNode != null && currentSpawnedNode.logicNode != null)
        {
            instructions += $"Nodo actual: {currentSpawnedNode.logicNode.nodeValue}";
        }
        else
        {
            instructions += "Esperando nodo...";
        }

        GUI.Label(new Rect(20, 20, 380, 100), instructions, style);
    }
}