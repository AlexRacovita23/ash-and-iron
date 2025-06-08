using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ArmySystem
{
    public class EnemyArmyUI : MonoBehaviour
    {
        [Header("UI References")]
        public GameObject enemyArmyInfoPanel;
        public TextMeshProUGUI enemyArmyInfoText;
        public Button closeButton;

        [Header("Controls")]
        public KeyCode toggleEnemyInfoKey = KeyCode.E;

        private Camera mainCamera;
        private EnemyArmyController selectedEnemyArmy;

        void Start()
        {
            mainCamera = Camera.main;

            // Setup UI
            if (enemyArmyInfoPanel)
                enemyArmyInfoPanel.SetActive(false);

            if (closeButton)
                closeButton.onClick.AddListener(CloseEnemyArmyInfo);

            // Validate UI components
            ValidateUIComponents();
        }

        void ValidateUIComponents()
        {
            if (enemyArmyInfoPanel == null)
                Debug.LogWarning("Enemy Army Info Panel not assigned!");

            if (enemyArmyInfoText == null)
                Debug.LogWarning("Enemy Army Info Text not assigned!");
        }

        void Update()
        {
            // Handle enemy army selection with left click
            if (Input.GetMouseButtonDown(0))
            {
                HandleEnemyArmySelection();
            }

            // Handle keyboard shortcut
            if (Input.GetKeyDown(toggleEnemyInfoKey))
            {
                if (enemyArmyInfoPanel && enemyArmyInfoPanel.activeSelf)
                {
                    CloseEnemyArmyInfo();
                }
            }

            // Update info if panel is open
            if (enemyArmyInfoPanel && enemyArmyInfoPanel.activeSelf && selectedEnemyArmy != null)
            {
                UpdateEnemyArmyInfo();
            }
        }

        void HandleEnemyArmySelection()
        {
            Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
            mouseWorldPos.z = 0;

            // Check if we clicked on an enemy army
            EnemyArmyController clickedArmy = GetEnemyArmyAtPosition(mouseWorldPos);

            if (clickedArmy != null)
            {
                SelectEnemyArmy(clickedArmy);
            }
            else if (selectedEnemyArmy != null)
            {
                // If we have a selected army but clicked elsewhere, check if we should deselect
                // Only deselect if we didn't click on UI
                if (!IsClickOnUI(Input.mousePosition))
                {
                    CloseEnemyArmyInfo();
                }
            }
        }

        EnemyArmyController GetEnemyArmyAtPosition(Vector3 worldPosition)
        {
            // Find the closest enemy army to the click position
            EnemyArmyController closestArmy = null;
            float closestDistance = float.MaxValue;
            float maxClickDistance = 1f; // Maximum distance for a valid click

            if (EnemyArmyManager.Instance != null)
            {
                var enemyArmies = EnemyArmyManager.Instance.GetAllEnemyArmies();

                foreach (var army in enemyArmies)
                {
                    GameObject armyObj = EnemyArmyManager.Instance.GetEnemyArmyGameObject(army);
                    if (armyObj != null)
                    {
                        float distance = Vector3.Distance(worldPosition, armyObj.transform.position);
                        if (distance < maxClickDistance && distance < closestDistance)
                        {
                            closestDistance = distance;
                            closestArmy = armyObj.GetComponent<EnemyArmyController>();
                        }
                    }
                }
            }

            return closestArmy;
        }

        bool IsClickOnUI(Vector3 screenPosition)
        {
            // Check if the click was on UI elements
            return UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
        }

        void SelectEnemyArmy(EnemyArmyController army)
        {
            selectedEnemyArmy = army;

            if (enemyArmyInfoPanel)
            {
                enemyArmyInfoPanel.SetActive(true);
                UpdateEnemyArmyInfo();
            }

            Debug.Log($"Selected enemy army: {army.GetArmy()?.armyName}");
        }

        void UpdateEnemyArmyInfo()
        {
            if (selectedEnemyArmy == null || enemyArmyInfoText == null)
                return;

            string armyInfo = selectedEnemyArmy.GetArmyInfoText();
            enemyArmyInfoText.text = armyInfo;
        }

        public void CloseEnemyArmyInfo()
        {
            selectedEnemyArmy = null;

            if (enemyArmyInfoPanel)
            {
                enemyArmyInfoPanel.SetActive(false);
            }
        }

        // Public method to select a specific enemy army (for external use)
        public void SelectEnemyArmyById(Army army)
        {
            if (EnemyArmyManager.Instance != null)
            {
                GameObject armyObj = EnemyArmyManager.Instance.GetEnemyArmyGameObject(army);
                if (armyObj != null)
                {
                    EnemyArmyController controller = armyObj.GetComponent<EnemyArmyController>();
                    if (controller != null)
                    {
                        SelectEnemyArmy(controller);
                    }
                }
            }
        }
    }
}
