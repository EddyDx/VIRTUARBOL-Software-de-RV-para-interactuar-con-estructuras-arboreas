using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// SCRIPT TEMPORAL DE PRUEBA - FASE 6
//
// Simula la colocacion correcta/incorrecta de nodos presionando teclas
// Util para probar el sistema sin VR
//
// CONTROLES:
// - ESPACIO: Simular colocacion CORRECTA del nodo spawneado
// - X: Simular colocacion INCORRECTA del nodo spawneado
//
// IMPORTANTE: Este script es solo para testing, se eliminara en Fase 8
public class TestPlacementSimulator : MonoBehaviour
{
    [Header("Configuracion de Prueba")]
    [Tooltip("¿Activar el simulador de colocacion?")]
    public bool enableSimulator = true;

    [Tooltip("Referencia al nodo spawneado actual (se busca automaticamente)")]
    private BSTNodeVisual currentSpawnedNode;

    [Header("Info en Pantalla")]
    [Tooltip("¿Mostrar instrucciones en pantalla?")]
    public bool showInstructions = true;

    void Update()
    {
        if (!enableSimulator) return;

        // Buscar el nodo spawneado si no lo tenemos
        if (currentSpawnedNode == null)
        {
            FindSpawnedNode();
        }

        // Si no hay nodo, no hacer nada
        if (currentSpawnedNode == null) return;

        // ESPACIO: Simular colocacion correcta
        if (Input.GetKeyDown(KeyCode.Space))
        {
            SimulateCorrectPlacement();
        }

        // X: Simular colocacion incorrecta
        if (Input.GetKeyDown(KeyCode.X))
        {
            SimulateIncorrectPlacement();
        }
    }

    // Busca el nodo spawneado en la escena (tiene el nombre BSTNodeVisual_XX)
    private void FindSpawnedNode()
    {
        // Buscar todos los BSTNodeVisual en la escena
        BSTNodeVisual[] allNodes = FindObjectsOfType<BSTNodeVisual>();

        foreach (BSTNodeVisual node in allNodes)
        {
            // El nodo spawneado es el que NO esta colocado aun
            if (node.logicNode != null && !node.logicNode.isPlaced)
            {
                currentSpawnedNode = node;
                Debug.Log($"🎮 TestPlacementSimulator: Nodo encontrado -> {node.gameObject.name}");
                Debug.Log($"📋 INSTRUCCIONES: Presiona ESPACIO para colocacion correcta, X para incorrecta");
                return;
            }
        }

        // Si llegamos aqui, no hay nodos sin colocar
        currentSpawnedNode = null;
    }

    // Simula una colocacion CORRECTA del nodo
    // Mueve el nodo a su posicion correcta y llama al metodo de validacion
    private void SimulateCorrectPlacement()
    {
        if (currentSpawnedNode == null || currentSpawnedNode.logicNode == null)
        {
            Debug.LogWarning("⚠️ TestPlacementSimulator: No hay nodo para simular colocacion");
            return;
        }

        Debug.Log($"✅ TestPlacementSimulator: Simulando colocacion CORRECTA de nodo {currentSpawnedNode.logicNode.nodeValue}");

        // Encontrar la PlacementZone correcta para este nodo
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
            Debug.LogError($"❌ TestPlacementSimulator: No se encontro PlacementZone para nodo {currentSpawnedNode.logicNode.nodeValue}");
            return;
        }

        // Mover el nodo a la posicion correcta (simula que el jugador lo coloco ahi)
        currentSpawnedNode.transform.position = correctZone.transform.position;

        // Llamar al metodo de colocacion correcta (esto activara las particulas y el feedback)
        currentSpawnedNode.MarkAsPlacedCorrectly();

        // Notificar al BSTTreeManager
        if (BSTTreeManager.Instance != null)
        {
            BSTTreeManager.Instance.OnNodePlacedCorrectly(currentSpawnedNode.logicNode);
        }

        // Limpiar la referencia para buscar el siguiente nodo
        currentSpawnedNode = null;

        Debug.Log($"💚 TestPlacementSimulator: Colocacion correcta simulada. Busca el siguiente nodo...");
    }

    // Simula una colocacion INCORRECTA del nodo
    // Coloca el nodo en una posicion incorrecta y activa el feedback de error
    // Usa el nuevo sistema de feedback con vibracion y retorno a spawn
    private void SimulateIncorrectPlacement()
    {
        if (currentSpawnedNode == null || currentSpawnedNode.logicNode == null)
        {
            Debug.LogWarning("⚠️ TestPlacementSimulator: No hay nodo para simular colocacion");
            return;
        }

        Debug.Log($"❌ TestPlacementSimulator: Simulando colocacion INCORRECTA de nodo {currentSpawnedNode.logicNode.nodeValue}");

        // Usar el nuevo sistema de feedback con vibracion y animacion
        // El metodo HandleIncorrectPlacement() debe ser llamado desde BSTNodeVisual
        // o podemos usar reflexion para acceder al metodo privado ErrorFeedbackSequence
        // Por simplicidad, usamos el metodo publico TestIncorrectPlacement si existe,
        // o llamamos directamente la secuencia desde HandleIncorrectPlacement
        
        // Solucion: Mover el nodo a una posicion incorrecta y triggear la validacion
        // Esto activara automaticamente el sistema de feedback de error
        PlacementZone[] allZones = FindObjectsOfType<PlacementZone>();
        PlacementZone incorrectZone = null;
        
        // Buscar una zona INCORRECTA (diferente al valor del nodo)
        foreach (PlacementZone zone in allZones)
        {
            if (zone.associatedNode != null && 
                zone.associatedNode.nodeValue != currentSpawnedNode.logicNode.nodeValue)
            {
                incorrectZone = zone;
                break;
            }
        }
        
        if (incorrectZone != null)
        {
            // Mover a posicion incorrecta (esto triggereara la validacion)
            currentSpawnedNode.transform.position = incorrectZone.transform.position;
        }

        // Notificar al BSTTreeManager que hubo error (esto iniciara ErrorFeedbackSequence)
        if (BSTTreeManager.Instance != null)
        {
            BSTTreeManager.Instance.OnNodePlacedIncorrectly(currentSpawnedNode.logicNode);
        }

        // NO limpiar la referencia inmediatamente - el nodo volvera a su posicion spawn
        // y seguira siendo el nodo actual para otra prueba

        Debug.Log($"🔴 TestPlacementSimulator: Colocacion incorrecta simulada. El nodo mostrara feedback y retornara a spawn...");
    }

    // Dibuja las instrucciones en pantalla
    void OnGUI()
    {
        if (!showInstructions || !enableSimulator) return;

        // Configurar estilo del texto
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 16;
        style.normal.textColor = Color.white;
        style.alignment = TextAnchor.UpperLeft;

        // Fondo semi-transparente
        GUI.backgroundColor = new Color(0, 0, 0, 0.7f);
        GUI.Box(new Rect(10, 10, 400, 120), "");

        // Texto de instrucciones
        string instructions = "🎮 TEST PLACEMENT SIMULATOR (FASE 6)\n" +
                            "ESPACIO - Colocacion CORRECTA ✅\n" +
                            "X - Colocacion INCORRECTA ❌\n";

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
