using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Connects the Demo player death to its in-scene defeat panel.</summary>
public sealed class DemoGameOverController : MonoBehaviour
{
    [SerializeField] private GameObject defeatPanel;
    [SerializeField] private Button restartButton;

    private Character player;
    private bool isRestarting;

    private void Awake()
    {
        if (defeatPanel != null)
            defeatPanel.SetActive(false);

        if (restartButton == null)
            restartButton = GetComponentInChildren<Button>(true);

        if (restartButton != null)
            restartButton.onClick.AddListener(RestartGame);
        else
            Debug.LogError("DemoGameOverController has no Restart Button assigned or found under its Canvas.", this);
    }

    private void Start()
    {
        player = FindObjectOfType<Character>();
        if (player == null)
        {
            Debug.LogError("DemoGameOverController could not find the Demo Character.", this);
            return;
        }

        player.Died += HandlePlayerDeath;
    }

    private void OnDestroy()
    {
        if (player != null)
            player.Died -= HandlePlayerDeath;

        if (restartButton != null)
            restartButton.onClick.RemoveListener(RestartGame);
    }

    private void HandlePlayerDeath()
    {
        DemoInteractiveMusicManager.Instance?.SetPlayerDead();

        if (player != null)
        {
            PlayerMovement movement = player.GetComponent<PlayerMovement>();
            if (movement != null)
                movement.enabled = false;

            Rigidbody body = player.GetComponent<Rigidbody>();
            if (body != null)
            {
                body.velocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = true;
            }
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (defeatPanel != null)
            defeatPanel.SetActive(true);
    }

    private void RestartGame()
    {
        if (isRestarting)
            return;

        isRestarting = true;

        if (defeatPanel != null)
            defeatPanel.SetActive(false);

        DemoInteractiveMusicManager.Instance?.ResetForRestart();
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.buildIndex >= 0)
            SceneManager.LoadScene(activeScene.buildIndex);
        else
            SceneManager.LoadScene(activeScene.name);
    }
}
