using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BSTSystem.Exercises
{
    /// <summary>
    /// FASE 2 - TAREA 2.1: Clase abstracta base para todos los ejercicios BST.
    /// 
    /// PROPÓSITO:
    /// - Define la estructura común de todos los ejercicios
    /// - Permite reutilización de código entre Ejercicio 1, 2, 3 y 4
    /// - Facilita extensión: agregar nuevos ejercicios solo requiere heredar esta clase
    /// 
    /// ARQUITECTURA:
    /// - Clase abstracta: NO se puede instanciar directamente
    /// - Ejercicios heredan: Exercise01_Insertion, Exercise02_InsertionDeletion, etc.
    /// - Métodos virtuales: pueden ser sobrescritos por ejercicios específicos
    /// - Métodos abstractos: DEBEN ser implementados por ejercicios específicos
    /// 
    /// RESPONSABILIDADES:
    /// 1. Gestionar ciclo de vida del ejercicio (Setup → Start → Update → Complete)
    /// 2. Mantener referencia al BSTTreeManager
    /// 3. Tracking de progreso (nodos colocados, errores, tiempo)
    /// 4. Feedback común (UI, sonidos, partículas)
    /// 5. Validación de completitud
    /// </summary>
    public abstract class ExerciseBase : MonoBehaviour
    {
        // ============================================================
        // CONFIGURACIÓN COMÚN (visible en Inspector)
        // ============================================================
        
        [Header("Información del Ejercicio")]
        [Tooltip("Nombre del ejercicio (ej: 'Inserción Básica')")]
        public string exerciseName = "Exercise Base";
        
        [Tooltip("Descripción breve del ejercicio")]
        [TextArea(3, 5)]
        public string exerciseDescription = "Base exercise description";
        
        [Tooltip("Nivel de dificultad del ejercicio")]
        public ExerciseDifficulty difficulty = ExerciseDifficulty.Easy;
        
        [Header("Referencias")]
        [Tooltip("Referencia al BSTTreeManager (se asigna automáticamente)")]
        public BSTTreeManager treeManager;
        
        [Header("Configuración de Progreso")]
        [Tooltip("¿Mostrar progreso en UI? (ej: 'Nodos colocados: 3/7')")]
        public bool showProgressUI = true;
        
        [Tooltip("¿Habilitar sistema de hints/ayudas?")]
        public bool enableHints = false;
        
        [Header("Debug")]
        [Tooltip("Mostrar logs detallados en consola")]
        public bool enableDebugLogs = true;
        
        // ============================================================
        // ESTADO DEL EJERCICIO
        // ============================================================
        
        /// <summary>
        /// Estado actual del ejercicio (NotStarted, InProgress, Completed, Failed).
        /// </summary>
        protected ExerciseState currentState = ExerciseState.NotStarted;
        
        /// <summary>
        /// Tiempo de inicio del ejercicio (para calcular duración).
        /// </summary>
        protected float startTime;
        
        /// <summary>
        /// Número de nodos colocados correctamente.
        /// </summary>
        protected int nodesPlacedCount = 0;
        
        /// <summary>
        /// Número de errores cometidos por el usuario.
        /// </summary>
        protected int errorCount = 0;
        
        /// <summary>
        /// Tiempo total transcurrido (segundos).
        /// </summary>
        protected float elapsedTime = 0f;
        
        // ============================================================
        // INICIALIZACIÓN
        // ============================================================
        
        /// <summary>
        /// Awake: Inicialización temprana.
        /// Busca referencia a BSTTreeManager automáticamente.
        /// </summary>
        protected virtual void Awake()
        {
            // Buscar BSTTreeManager si no está asignado
            if (treeManager == null)
            {
                treeManager = BSTTreeManager.Instance;
                
                if (treeManager == null)
                {
                    Debug.LogError($"❌ [{exerciseName}] No se encontró BSTTreeManager en la escena!");
                }
                else
                {
                    DebugLog($"✅ Referencia a BSTTreeManager encontrada automáticamente");
                }
            }
        }
        
        /// <summary>
        /// Start: Configuración inicial del ejercicio.
        /// </summary>
        protected virtual void Start()
        {
            DebugLog($"════════════════════════════════════════");
            DebugLog($"🎮 Iniciando Ejercicio: {exerciseName}");
            DebugLog($"📝 Descripción: {exerciseDescription}");
            DebugLog($"⭐ Dificultad: {difficulty}");
            DebugLog($"════════════════════════════════════════");
            
            // Configurar ejercicio (implementado por clase hija)
            SetupExercise();
            
            // Cambiar estado a InProgress
            currentState = ExerciseState.InProgress;
            startTime = Time.time;
            
            // Comenzar ejercicio (implementado por clase hija)
            StartExercise();
        }
        
        /// <summary>
        /// Update: Actualización por frame.
        /// </summary>
        protected virtual void Update()
        {
            // Solo actualizar si el ejercicio está en progreso
            if (currentState != ExerciseState.InProgress)
                return;
            
            // Actualizar tiempo transcurrido
            elapsedTime = Time.time - startTime;
            
            // Actualizar ejercicio (implementado por clase hija)
            UpdateExercise();
            
            // Verificar si el ejercicio se completó
            if (IsExerciseComplete())
            {
                CompleteExercise();
            }
        }
        
        // ============================================================
        // MÉTODOS ABSTRACTOS (deben ser implementados por clases hijas)
        // ============================================================
        
        /// <summary>
        /// ABSTRACTO: Configurar el ejercicio antes de comenzar.
        /// Ej: Configurar árbol, generar secuencia de nodos, preparar UI, etc.
        /// </summary>
        protected abstract void SetupExercise();
        
        /// <summary>
        /// ABSTRACTO: Comenzar el ejercicio.
        /// Ej: Spawnear primer nodo, mostrar instrucciones, etc.
        /// </summary>
        protected abstract void StartExercise();
        
        /// <summary>
        /// ABSTRACTO: Actualizar ejercicio cada frame.
        /// Ej: Detectar input del usuario, actualizar UI, etc.
        /// </summary>
        protected abstract void UpdateExercise();
        
        /// <summary>
        /// ABSTRACTO: Verificar si el ejercicio está completo.
        /// Retorna true si se cumplió el objetivo del ejercicio.
        /// </summary>
        /// <returns>True si el ejercicio está completo</returns>
        protected abstract bool IsExerciseComplete();
        
        // ============================================================
        // MÉTODOS VIRTUALES (pueden ser sobrescritos por clases hijas)
        // ============================================================
        
        /// <summary>
        /// VIRTUAL: Completar el ejercicio exitosamente.
        /// Puede ser sobrescrito para agregar feedback personalizado.
        /// </summary>
        protected virtual void CompleteExercise()
        {
            currentState = ExerciseState.Completed;
            
            DebugLog($"════════════════════════════════════════");
            DebugLog($"🎉 ¡EJERCICIO COMPLETADO!");
            DebugLog($"📊 Estadísticas Finales:");
            DebugLog($"   • Nodos colocados: {nodesPlacedCount}");
            DebugLog($"   • Errores cometidos: {errorCount}");
            DebugLog($"   • Tiempo total: {elapsedTime:F2} segundos");
            DebugLog($"════════════════════════════════════════");
            
            // FASE 2.1: Destruir todas las zonas hipotéticas restantes al finalizar
            if (treeManager != null)
            {
                treeManager.DestroyAllHypotheticalZones();
                DebugLog("🧹 PlacementZones hipotéticas destruidas al completar ejercicio");
            }
            
            // Mostrar feedback final
            ShowCompletionFeedback();
        }
        
        /// <summary>
        /// VIRTUAL: Fallar el ejercicio.
        /// Puede ser sobrescrito para manejar fallos específicos.
        /// </summary>
        /// <param name="reason">Razón del fallo</param>
        protected virtual void FailExercise(string reason)
        {
            currentState = ExerciseState.Failed;
            
            DebugLog($"❌ Ejercicio fallido: {reason}");
            
            // Aquí se puede agregar feedback visual/audio de fallo
        }
        
        /// <summary>
        /// VIRTUAL: Reiniciar el ejercicio desde el inicio.
        /// </summary>
        public virtual void RestartExercise()
        {
            DebugLog($"🔄 Reiniciando ejercicio: {exerciseName}");
            
            // Resetear estadísticas
            nodesPlacedCount = 0;
            errorCount = 0;
            elapsedTime = 0f;
            currentState = ExerciseState.NotStarted;
            
            // Reconfigurar ejercicio
            SetupExercise();
            
            // Reiniciar ejercicio
            currentState = ExerciseState.InProgress;
            startTime = Time.time;
            StartExercise();
        }
        
        // ============================================================
        // MÉTODOS DE PROGRESO (para tracking)
        // ============================================================
        
        /// <summary>
        /// Incrementar contador de nodos colocados.
        /// </summary>
        protected virtual void IncrementNodesPlaced()
        {
            nodesPlacedCount++;
            DebugLog($"✅ Nodo colocado correctamente. Total: {nodesPlacedCount}");
            
            // Actualizar UI si está habilitada
            if (showProgressUI)
            {
                UpdateProgressUI();
            }
        }
        
        /// <summary>
        /// Incrementar contador de errores.
        /// </summary>
        protected virtual void IncrementErrors()
        {
            errorCount++;
            DebugLog($"❌ Error cometido. Total errores: {errorCount}");
        }
        
        /// <summary>
        /// Obtener progreso actual (porcentaje 0-1).
        /// </summary>
        /// <returns>Progreso entre 0 y 1</returns>
        public virtual float GetProgressPercentage()
        {
            // Por defecto, retornar 0 (las clases hijas deben implementar lógica específica)
            return 0f;
        }
        
        // ============================================================
        // MÉTODOS DE UI Y FEEDBACK
        // ============================================================
        
        /// <summary>
        /// Actualizar UI de progreso.
        /// </summary>
        protected virtual void UpdateProgressUI()
        {
            // Implementación básica (puede ser sobrescrita)
            // Aquí se actualizaría un panel UI con el progreso actual
        }
        
        /// <summary>
        /// Mostrar feedback de completitud.
        /// </summary>
        protected virtual void ShowCompletionFeedback()
        {
            // Implementación básica (puede ser sobrescrita)
            // Aquí se mostraría un panel de "¡Ejercicio Completado!" con estadísticas
        }
        
        // ============================================================
        // GETTERS Y SETTERS
        // ============================================================
        
        /// <summary>
        /// Obtener estado actual del ejercicio.
        /// </summary>
        public ExerciseState GetCurrentState()
        {
            return currentState;
        }
        
        /// <summary>
        /// Obtener número de nodos colocados.
        /// </summary>
        public int GetNodesPlacedCount()
        {
            return nodesPlacedCount;
        }
        
        /// <summary>
        /// Obtener número de errores.
        /// </summary>
        public int GetErrorCount()
        {
            return errorCount;
        }
        
        /// <summary>
        /// Obtener tiempo transcurrido.
        /// </summary>
        public float GetElapsedTime()
        {
            return elapsedTime;
        }
        
        // ============================================================
        // UTILITY METHODS
        // ============================================================
        
        /// <summary>
        /// Log de debug (solo si está habilitado).
        /// </summary>
        /// <param name="message">Mensaje a mostrar</param>
        protected void DebugLog(string message)
        {
            if (enableDebugLogs)
            {
                Debug.Log($"[{exerciseName}] {message}");
            }
        }
    }
    
    // ============================================================
    // ENUMS Y ESTRUCTURAS
    // ============================================================
    
    /// <summary>
    /// Estados posibles de un ejercicio.
    /// </summary>
    public enum ExerciseState
    {
        NotStarted,     // Ejercicio no iniciado
        InProgress,     // Ejercicio en curso
        Completed,      // Ejercicio completado exitosamente
        Failed          // Ejercicio fallido
    }
    
    /// <summary>
    /// Niveles de dificultad de ejercicios.
    /// </summary>
    public enum ExerciseDifficulty
    {
        Easy,           // ★☆☆☆ (Ejercicio Tipo 1)
        Medium,         // ★★☆☆ (Ejercicio Tipo 2)
        Hard,           // ★★★☆ (Ejercicio Tipo 3)
        Expert          // ★★★★ (Ejercicio Tipo 4)
    }
}
