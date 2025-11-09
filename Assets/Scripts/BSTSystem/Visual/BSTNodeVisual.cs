using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using OculusSampleFramework;

// Componente visual e interactivo para nodos BST en VR
// Hereda de DistanceGrabbable para permitir agarrar objetos
public class BSTNodeVisual : DistanceGrabbable
{
    [Header("Referencias de Componentes")]
    [Tooltip("Referencia al nodo lógico BSTNode asociado")]
    public BSTNode logicNode;

    [Tooltip("TextMeshPro para mostrar el número del nodo")]
    public TextMeshPro numberText;

    [Tooltip("Renderer de la esfera (para cambiar material)")]
    public Renderer sphereRenderer;

    [Header("Feedback Visual y Auditivo")]
    [Tooltip("Sistema de partículas para éxito (verde, 2 segundos)")]
    public ParticleSystem successParticles;

    [Tooltip("AudioSource para reproducir sonidos de feedback")]
    public AudioSource audioSource;

    [Tooltip("Clip de audio para colocación correcta (opcional)")]
    public AudioClip successSound;

    [Tooltip("Clip de audio para colocación incorrecta (opcional)")]
    public AudioClip errorSound;

    [Header("Configuración Visual")]
    [Tooltip("Tamaño del texto del número")]
    public float textSize = 0.5f;

    [Tooltip("Distancia del texto desde el centro de la esfera")]
    public float textOffset = 0.6f;

    private bool isPlacedCorrectly = false;
    private PlacementZone targetZone;
    private bool isProcessingPlacement = false;

    [Header("Debug")]
    [Tooltip("Mostrar logs de debug")]
    public bool enableDebugLogs = true;

    // Esta función intenta iniciar el DistanceGrabbable del SDK
    protected override void Start()
    {
        try
        {
            base.Start();
        }
        catch (System.Exception e)
        {
            if (enableDebugLogs)
            {
                Debug.LogWarning($"[BSTNodeVisual] DistanceGrabbable.Start() falló (esperado sin VR setup): {e.Message}");
            }
        }

        ValidateComponents();
        ApplyDefaultMaterial();

        DebugLog($"✅ BSTNodeVisual inicializado - Valor: {(logicNode != null ? logicNode.nodeValue.ToString() : "Sin nodo")}");
    }

    // Esta función verifica que los componentes necesarios estén presentes
    private void ValidateComponents()
    {
        if (numberText == null)
        {
            numberText = GetComponentInChildren<TextMeshPro>();
            if (numberText == null)
            {
                Debug.LogWarning($"⚠️ {gameObject.name}: No se encontró TextMeshPro. El número no se mostrará.");
            }
        }

        if (sphereRenderer == null)
        {
            sphereRenderer = GetComponent<Renderer>();
            if (sphereRenderer == null)
            {
                Debug.LogError($"❌ {gameObject.name}: No se encontró Renderer. No se podrán cambiar colores.");
            }
        }
    }

    // Esta función inicializa el nodo visual con datos del nodo lógico
    // Es llamada por BSTTreeManager al crear el prefab
    public void Initialize(BSTNode node)
    {
        DebugLog($"🔧 Inicializando BSTNodeVisual con nodo lógico: {node?.nodeValue}");

        logicNode = node;

        if (logicNode != null)
        {
            logicNode.visualTransform = this.transform;
        }

        if (numberText != null && logicNode != null)
        {
            numberText.text = logicNode.nodeValue.ToString();
            DebugLog($"✅ Texto actualizado: {logicNode.nodeValue}");
        }

        gameObject.name = $"BSTNodeVisual_{node.nodeValue}";
    }

    // Esta función aplica el material azul por defecto al nodo
    private void ApplyDefaultMaterial()
    {
        if (BSTMaterialManager.Instance != null && sphereRenderer != null)
        {
            Material defaultMat = BSTMaterialManager.Instance.GetDefaultNodeMaterial();
            if (defaultMat != null)
            {
                sphereRenderer.material = defaultMat;
                DebugLog("✅ Material por defecto aplicado");
            }
        }
    }

    // Esta función cambia el color a verde cuando el nodo se coloca bien
    public void ApplyCorrectMaterial()
    {
        if (BSTMaterialManager.Instance != null && sphereRenderer != null)
        {
            Material correctMat = BSTMaterialManager.Instance.GetCorrectNodeMaterial();
            if (correctMat != null)
            {
                sphereRenderer.material = correctMat;
                DebugLog("✅ Material CORRECTO aplicado (verde)");
            }
        }
    }

    // Esta función cambia el color a rojo cuando el nodo se coloca mal
    public void ApplyIncorrectMaterial()
    {
        if (BSTMaterialManager.Instance != null && sphereRenderer != null)
        {
            Material incorrectMat = BSTMaterialManager.Instance.GetIncorrectNodeMaterial();
            if (incorrectMat != null)
            {
                sphereRenderer.material = incorrectMat;
                DebugLog("❌ Material INCORRECTO aplicado (rojo)");
            }
        }
    }

    // Esta función se ejecuta cuando el jugador suelta el nodo
    // Hereda de OVRGrabbable que detecta automáticamente el evento
    public override void GrabEnd(Vector3 linearVelocity, Vector3 angularVelocity)
    {
        base.GrabEnd(linearVelocity, angularVelocity);

        if (isPlacedCorrectly)
        {
            DebugLog("Nodo ya colocado correctamente, ignorando suelta");
            return;
        }

        DebugLog($"🎯 Nodo {logicNode?.nodeValue} soltado en posición {transform.position}");
        CheckPlacementPosition();
    }

    // Esta función verifica si el nodo fue soltado en una posición válida
    private void CheckPlacementPosition()
    {
        if (isProcessingPlacement)
        {
            DebugLog("⚠️ Ya estamos procesando una colocación");
            return;
        }

        if (logicNode == null)
        {
            Debug.LogError("❌ logicNode es null, no se puede validar posición");
            return;
        }

        DebugLog($"🔍 Buscando PlacementZone cercana para nodo {logicNode.nodeValue}...");

        Collider[] nearbyColliders = Physics.OverlapSphere(transform.position, 0.5f);
        
        PlacementZone closestZone = null;
        float closestDistance = float.MaxValue;

        foreach (Collider col in nearbyColliders)
        {
            PlacementZone zone = col.GetComponent<PlacementZone>();
            
            if (zone != null && !zone.IsOccupied())
            {
                float distance = Vector3.Distance(transform.position, zone.transform.position);
                
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestZone = zone;
                }
            }
        }

        if (closestZone == null)
        {
            DebugLog("⚠️ No hay PlacementZone cercana - nodo colocado en posición incorrecta");
            HandleIncorrectPlacement();
            return;
        }

        targetZone = closestZone;
        DebugLog($"📍 PlacementZone más cercana: nodo {targetZone.GetAssociatedNode()?.nodeValue}");

        bool isCorrectZone = targetZone.ValidateNode(logicNode.nodeValue);

        if (isCorrectZone)
        {
            DebugLog($"✅ ¡CORRECTO! Nodo {logicNode.nodeValue} en la posición correcta");
            HandleCorrectPlacement();
        }
        else
        {
            DebugLog($"❌ INCORRECTO: Nodo {logicNode.nodeValue} colocado en zona del nodo {targetZone.GetAssociatedNode()?.nodeValue}");
            HandleIncorrectPlacement();
        }
    }

    // Esta función maneja la colocación correcta del nodo
    private void HandleCorrectPlacement()
    {
        isProcessingPlacement = true;

        transform.position = targetZone.transform.position;

        MarkAsPlacedCorrectly();

        targetZone.MarkAsOccupied();

        if (BSTTreeManager.Instance != null)
        {
            BSTTreeManager.Instance.OnNodePlacedCorrectly(logicNode);
        }
        else
        {
            Debug.LogWarning("⚠️ BSTTreeManager.Instance es null");
        }
    }

    // Esta función maneja la colocación incorrecta del nodo
    private void HandleIncorrectPlacement()
    {
        MarkAsIncorrect();

        if (BSTTreeManager.Instance != null)
        {
            BSTTreeManager.Instance.OnNodePlacedIncorrectly(logicNode);
        }
        else
        {
            Debug.LogWarning("⚠️ BSTTreeManager.Instance es null");
        }
    }

    // Esta función marca el nodo como correctamente colocado
    public void MarkAsPlacedCorrectly()
    {
        isPlacedCorrectly = true;
        
        if (logicNode != null)
        {
            logicNode.MarkAsPlaced();
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        DebugLog($"✅ Nodo {logicNode?.nodeValue} colocado correctamente, iniciando feedback temporal...");

        StartCoroutine(ShowTemporarySuccessFeedback());
    }

    // Esta función muestra feedback temporal de éxito antes de fijar el nodo
    // Aplica color verde, partículas, sonido, espera 2 segundos y fija el nodo
    private IEnumerator ShowTemporarySuccessFeedback()
    {
        ApplyCorrectMaterial();
        DebugLog($"💚 Material verde aplicado a nodo {logicNode?.nodeValue} (temporal 2s)");

        if (successParticles != null)
        {
            successParticles.Play();
            DebugLog($"✨ Partículas de éxito activadas para nodo {logicNode?.nodeValue}");
        }
        else
        {
            DebugLog($"⚠️ BSTNodeVisual: No hay ParticleSystem asignado en el prefab");
        }

        if (audioSource != null && successSound != null)
        {
            audioSource.PlayOneShot(successSound);
            DebugLog($"🔊 Sonido de éxito reproducido para nodo {logicNode?.nodeValue}");
        }
        if (audioSource != null && successSound != null)
        {
            audioSource.PlayOneShot(successSound);
            DebugLog($"🔊 Sonido de éxito reproducido para nodo {logicNode?.nodeValue}");
        }
        else if (audioSource != null && successSound == null)
        {
            DebugLog($"⚠️ BSTNodeVisual: AudioSource presente pero sin AudioClip asignado (opcional)");
        }

        yield return new WaitForSeconds(2f);

        DebugLog($"🔒 Finalizando feedback de nodo {logicNode?.nodeValue}");

        m_allowOffhandGrab = false;
        m_snapPosition = false;
        m_snapOrientation = false;

        DebugLog($"✅ Nodo {logicNode?.nodeValue} FIJADO permanentemente en su posición");
    }

    // Esta función muestra feedback de colocación incorrecta
    // Aplica color rojo, reproduce sonido de error y destruye el nodo
    public void MarkAsIncorrect()
    {
        if (isProcessingPlacement) return;

        isProcessingPlacement = true;

        ApplyIncorrectMaterial();

        if (audioSource != null && errorSound != null)
        {
            audioSource.PlayOneShot(errorSound);
            DebugLog($"🔊 Sonido de error reproducido para nodo {logicNode?.nodeValue}");
        }
        else if (audioSource != null && errorSound == null)
        {
            DebugLog($"⚠️ BSTNodeVisual: AudioSource presente pero sin AudioClip de error asignado (opcional)");
        }
        
        DebugLog($"❌ Nodo {logicNode?.nodeValue} colocado INCORRECTAMENTE - será destruido");

        StartCoroutine(DestroyAfterDelay(1f));
    }

    // Esta corrutina destruye el nodo después de un delay
    private IEnumerator DestroyAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        
        DebugLog($"💥 Destruyendo nodo visual {logicNode?.nodeValue}");
        
        Destroy(gameObject);
    }

    public BSTNode GetLogicNode()
    {
        return logicNode;
    }

    public bool IsPlaced()
    {
        return isPlacedCorrectly;
    }

    private void DebugLog(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[BSTNodeVisual] {message}");
        }
    }

    void OnDrawGizmos()
    {
        if (logicNode != null)
        {
            if (isPlacedCorrectly)
            {
                Gizmos.color = Color.green;
            }
            else if (isGrabbed)
            {
                Gizmos.color = Color.yellow;
            }
            else
            {
                Gizmos.color = Color.cyan;
            }

            if (logicNode.targetPosition != Vector3.zero)
            {
                Gizmos.DrawLine(transform.position, logicNode.targetPosition);
            }
        }
    }
}