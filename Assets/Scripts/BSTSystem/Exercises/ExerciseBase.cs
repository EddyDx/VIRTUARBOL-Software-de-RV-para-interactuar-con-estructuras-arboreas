using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BSTSystem.Exercises
{
    // Clase base abstracta para todos los ejercicios BST
    // Define la estructura comun y permite reutilizar codigo
    // Los ejercicios especificos heredan de esta clase
    public abstract class ExerciseBase : MonoBehaviour
    {
        [Header("Informacion del Ejercicio")]
        [Tooltip("Nombre del ejercicio (ej: 'Insercion Basica')")]
        public string exerciseName = "Exercise Base";
        
        [Tooltip("Descripcion breve del ejercicio")]
        [TextArea(3, 5)]
        public string exerciseDescription = "Base exercise description";
        
        [Tooltip("Nivel de dificultad del ejercicio")]
        public ExerciseDifficulty difficulty = ExerciseDifficulty.Easy;
        
        [Header("Referencias")]
        [Tooltip("Referencia al BSTTreeManager (se asigna automaticamente)")]
        public BSTTreeManager treeManager;
        
        [Header("Configuracion de Progreso")]
        [Tooltip("¿Mostrar progreso en UI? (ej: 'Nodos colocados: 3/7')")]
        public bool showProgressUI = true;
        
        [Tooltip("¿Habilitar sistema de hints/ayudas?")]
        public bool enableHints = false;
        
        [Header("Debug")]
        [Tooltip("Mostrar logs detallados en consola")]
        public bool enableDebugLogs = true;
        
        // Estado del ejercicio
        protected ExerciseState currentState = ExerciseState.NotStarted;
        protected float startTime;
        protected int nodesPlacedCount = 0;
        protected int errorCount = 0;
        protected float elapsedTime = 0f;
        
        // Busca la referencia al BSTTreeManager automaticamente
        protected virtual void Awake()
        {
            if (treeManager == null)
            {
                treeManager = BSTTreeManager.Instance;
                
                if (treeManager == null)
                {
                    Debug.LogError($"❌ [{exerciseName}] No se encontro BSTTreeManager en la escena!");
                }
                else
                {
                    DebugLog($"✅ Referencia a BSTTreeManager encontrada automaticamente");
                }
            }
        }
        
        // Configuracion inicial del ejercicio
        protected virtual void Start()
        {
            DebugLog($"════════════════════════════════════════");
            DebugLog($"🎮 Iniciando Ejercicio: {exerciseName}");
            DebugLog($"📝 Descripcion: {exerciseDescription}");
            DebugLog($"⭐ Dificultad: {difficulty}");
            DebugLog($"════════════════════════════════════════");
            
            SetupExercise();
            
            currentState = ExerciseState.InProgress;
            startTime = Time.time;
            
            StartExercise();
        }
        
        // Actualizacion por frame
        protected virtual void Update()
        {
            if (currentState != ExerciseState.InProgress)
                return;
            
            elapsedTime = Time.time - startTime;
            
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
            
            ShowCompletionFeedback();
        }
        
        // Falla el ejercicio con una razon especifica
        protected virtual void FailExercise(string reason)
        {
            currentState = ExerciseState.Failed;
            DebugLog($"❌ Ejercicio fallido: {reason}");
        }
        
        // Reinicia el ejercicio desde el inicio
        public virtual void RestartExercise()
        {
            DebugLog($"🔄 Reiniciando ejercicio: {exerciseName}");
            
            nodesPlacedCount = 0;
            errorCount = 0;
            elapsedTime = 0f;
            currentState = ExerciseState.NotStarted;
            
            SetupExercise();
            
            currentState = ExerciseState.InProgress;
            startTime = Time.time;
            StartExercise();
        }
        
        // Incrementa el contador de nodos colocados
        protected virtual void IncrementNodesPlaced()
        {
            nodesPlacedCount++;
            DebugLog($"✅ Nodo colocado correctamente. Total: {nodesPlacedCount}");
            
            if (showProgressUI)
            {
                UpdateProgressUI();
            }
        }
        
        // Incrementa el contador de errores
        protected virtual void IncrementErrors()
        {
            errorCount++;
            DebugLog($"❌ Error cometido. Total errores: {errorCount}");
        }
        
        // Obtiene el progreso actual (porcentaje 0-1)
        public virtual float GetProgressPercentage()
        {
            return 0f; // Las clases hijas deben implementar logica especifica
        }
        
        // Actualiza la UI de progreso
        protected virtual void UpdateProgressUI()
        {
            // Implementacion basica, puede ser sobrescrita
        }
        
        // Muestra feedback de completitud
        protected virtual void ShowCompletionFeedback()
        {
            // Implementacion basica, puede ser sobrescrita
        }
        
        // Getters publicos
        public ExerciseState GetCurrentState()
        {
            return currentState;
        }
        
        public int GetNodesPlacedCount()
        {
            return nodesPlacedCount;
        }
        
        public int GetErrorCount()
        {
            return errorCount;
        }
        
        public float GetElapsedTime()
        {
            return elapsedTime;
        }
        
        // Log de debug si esta habilitado
        protected void DebugLog(string message)
        {
            if (enableDebugLogs)
            {
                Debug.Log($"[{exerciseName}] {message}");
            }
        }
    }
    
    // Estados posibles de un ejercicio
    public enum ExerciseState
    {
        NotStarted,
        InProgress,
        Completed,
        Failed
    }
    
    // Niveles de dificultad
    public enum ExerciseDifficulty
    {
        Easy,      // Ejercicio Tipo 1
        Medium,    // Ejercicio Tipo 2
        Hard,      // Ejercicio Tipo 3
        Expert     // Ejercicio Tipo 4
    }
}
