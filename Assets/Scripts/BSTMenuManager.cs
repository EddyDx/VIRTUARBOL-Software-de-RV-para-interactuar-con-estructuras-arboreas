using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class BSTMenuManager : MonoBehaviour
{
    [Header("Menu Panels")]
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;
    public GameObject instructionsPanel;
    
    [Header("UI Elements")]
    public Button startButton;
    public Button settingsButton;
    public Button instructionsButton;
    public Button exitButton;
    public Button backFromSettingsButton;
    public Button backFromInstructionsButton;
    
    [Header("Settings")]
    public Slider difficultySlider;
    public TextMeshProUGUI difficultyLabel;
    public Toggle showHintsToggle;
    public Toggle hapticFeedbackToggle;
    
    [Header("Instructions Text")]
    public TextMeshProUGUI instructionsText;
    
    [Header("BST Manager")]
    public BSTManager bstManager;

    void Start()
    {
        SetupMenu();
        ShowMainMenu();
    }

    void SetupMenu()
    {
        if (startButton != null)
            startButton.onClick.AddListener(StartBSTGame);
        
        if (settingsButton != null)
            settingsButton.onClick.AddListener(ShowSettings);
        
        if (instructionsButton != null)
            instructionsButton.onClick.AddListener(ShowInstructions);
        
        if (exitButton != null)
            exitButton.onClick.AddListener(ExitGame);
        
        if (backFromSettingsButton != null)
            backFromSettingsButton.onClick.AddListener(ShowMainMenu);
        
        if (backFromInstructionsButton != null)
            backFromInstructionsButton.onClick.AddListener(ShowMainMenu);
        
        if (difficultySlider != null)
        {
            difficultySlider.onValueChanged.AddListener(UpdateDifficultyLabel);
            UpdateDifficultyLabel(difficultySlider.value);
        }
        
        if (instructionsText != null)
        {
            instructionsText.text = GetInstructionsText();
        }
    }

    public void ShowMainMenu()
    {
        SetPanelActive(mainMenuPanel, true);
        SetPanelActive(settingsPanel, false);
        SetPanelActive(instructionsPanel, false);
    }

    public void ShowSettings()
    {
        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(settingsPanel, true);
        SetPanelActive(instructionsPanel, false);
    }

    public void ShowInstructions()
    {
        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(settingsPanel, false);
        SetPanelActive(instructionsPanel, true);
    }

    public void StartBSTGame()
    {
        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(settingsPanel, false);
        SetPanelActive(instructionsPanel, false);
        
        if (bstManager != null)
        {
            ApplySettings();
        }
        
        if (bstManager != null)
        {
            bstManager.gameObject.SetActive(true);
        }
    }

    void ApplySettings()
    {
        if (difficultySlider != null && bstManager != null)
        {
            int difficulty = Mathf.RoundToInt(difficultySlider.value);
            
            switch (difficulty)
            {
                case 1:
                    bstManager.numbersToInsert = new List<int> { 50, 25, 75, 12, 37 };
                    break;
                case 2:
                    bstManager.numbersToInsert = new List<int> { 50, 25, 75, 12, 37, 62, 87 };
                    break;
                case 3:
                    bstManager.numbersToInsert = new List<int> { 50, 25, 75, 12, 37, 62, 87, 6, 18, 31, 44 };
                    break;
            }
        }
    }

    void UpdateDifficultyLabel(float value)
    {
        if (difficultyLabel != null)
        {
            int difficulty = Mathf.RoundToInt(value);
            string[] difficultyNames = { "Easy", "Medium", "Hard" };
            
            if (difficulty >= 1 && difficulty <= 3)
            {
                difficultyLabel.text = "Difficulty: " + difficultyNames[difficulty - 1];
            }
        }
    }

    string GetInstructionsText()
    {
        return @"BST Builder - Instructions

Welcome to the Binary Search Tree Builder!

OBJECTIVE:
Build a correct Binary Search Tree by placing numbered nodes in their proper positions.

RULES:
• Each node's left child must be SMALLER than the parent
• Each node's right child must be LARGER than the parent
• Numbers range from 1 to 100

HOW TO PLAY:
1. A numbered node will appear in the spawn area
2. Grab the node using your VR controllers
3. Look for the green drop zones around existing nodes
4. Place the node in the correct position according to BST rules
5. Green zones indicate valid placement areas
6. Red feedback means incorrect placement - try again!
7. Continue until all nodes are correctly placed

VR CONTROLS:
• Grab: Grip button on controller
• Release: Release grip button
• The node will snap to valid positions when released correctly

TIPS:
• Remember: Left < Parent < Right
• Take your time to think about the correct position
• Visual feedback will help guide your decisions

Good luck building your BST!";
    }

    public void ExitGame()
    {
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }

    void SetPanelActive(GameObject panel, bool active)
    {
        if (panel != null)
        {
            panel.SetActive(active);
        }
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMenu()
    {
        if (bstManager != null)
        {
            bstManager.gameObject.SetActive(false);
        }
        
        ShowMainMenu();
    }
}