using System;
using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Grid;
using KaziCevheri.Core;

namespace KaziCevheri.Onboarding
{
    public class TutorialController : MonoBehaviour
    {
        public static event Action OnTutorialStepCompleted;

        [Header("UI Panel Reference")]
        [SerializeField] private GameObject tutorialCanvas;
        [SerializeField] private GameObject leftHighlight;
        [SerializeField] private GameObject middleHighlight;
        [SerializeField] private GameObject rightHighlight;
        [SerializeField] private Text tutorialText;

        private int tutorialStep = 0;
        private bool isTutorialActive = false;
        private const int TotalSteps = 6;

        public bool IsTutorialActive => isTutorialActive;
        public int TutorialStep => tutorialStep;

        public void InitializeTutorial(int currentShaftIndex)
        {
            if (currentShaftIndex == 0)
            {
                isTutorialActive = true;
                tutorialStep = 0;
                if (tutorialCanvas != null) tutorialCanvas.SetActive(true);
                UpdateTutorialUI();
                Debug.Log($"Tutorial initialized. {TotalSteps} guided steps.");
            }
            else
            {
                isTutorialActive = false;
                if (tutorialCanvas != null) tutorialCanvas.SetActive(false);
            }
        }

        public void ProcessPlayerMove()
        {
            if (!isTutorialActive) return;

            tutorialStep++;
            OnTutorialStepCompleted?.Invoke();

            if (tutorialStep >= TotalSteps)
            {
                CompleteTutorial();
            }
            else
            {
                UpdateTutorialUI();
            }
        }

        private void UpdateTutorialUI()
        {
            if (tutorialCanvas == null) return;

            // Reset highlights
            if (leftHighlight != null) leftHighlight.SetActive(false);
            if (middleHighlight != null) middleHighlight.SetActive(false);
            if (rightHighlight != null) rightHighlight.SetActive(false);

            if (tutorialText != null)
            {
                switch (tutorialStep)
                {
                    case 0:
                        tutorialText.text = "ASAGI KAZMAK ICIN ORTAYA DOKUN!\n(1/6)";
                        if (middleHighlight != null) middleHighlight.SetActive(true);
                        break;
                    case 1:
                        tutorialText.text = "SOLA GITMEK ICIN SOLA DOKUN!\n(2/6)";
                        if (leftHighlight != null) leftHighlight.SetActive(true);
                        break;
                    case 2:
                        tutorialText.text = "SAGA GITMEK ICIN SAGA DOKUN!\n(3/6)";
                        if (rightHighlight != null) rightHighlight.SetActive(true);
                        break;
                    case 3:
                        tutorialText.text = "YUKARI CIKMAK ICIN YUKARI DOKUN!\n(4/6)";
                        break;
                    case 4:
                        tutorialText.text = "ELMAS TOPLA!\nExit'i acmak icin elmas lazim (5/6)";
                        break;
                    case 5:
                        tutorialText.text = "EXIT'E GIT!\nYeterli elmas topladin! (6/6)";
                        break;
                }
            }
        }

        private void CompleteTutorial()
        {
            isTutorialActive = false;
            if (tutorialCanvas != null) tutorialCanvas.SetActive(false);
            Debug.Log("Tutorial completed. Player is now free.");
        }

        /// <summary>
        /// Tutorial grid: 14 rows, teaches all 4 directions + diamond collection + exit.
        /// Layout forces player to go down, left, right, up, collect diamonds, then reach exit.
        /// </summary>
        public static Cell[,] GetTutorialGrid(int cols, int rows)
        {
            int tutorialRows = 14;
            Cell[,] grid = new Cell[tutorialRows, cols];

            // Layout (7 columns):
            // Row 0:  ...P...   (player start)
            // Row 1:  .DDDDD.   (dig down)
            // Row 2:  .D.D.D.   (open space)
            // Row 3:  .D*DDD.   (diamond left — go left)
            // Row 4:  .DDDDD.   (dirt)
            // Row 5:  .DDD*D.   (diamond right — go right)
            // Row 6:  .DDDDD.   (dirt)
            // Row 7:  .D...D.   (open)
            // Row 8:  .DD*DD.   (diamond — go up from row 9)
            // Row 9:  .DDDDD.   (dirt below diamond)
            // Row 10: .D...D.   (open)
            // Row 11: .DD*DD.   (final diamond)
            // Row 12: .D...D.   (open)
            // Row 13: ...E...   (exit)

            char[,] layout = new char[14, 7]
            {
                { '.', '.', '.', 'P', '.', '.', '.' },
                { '.', 'D', 'D', 'D', 'D', 'D', '.' },
                { '.', 'D', '.', 'D', '.', 'D', '.' },
                { '.', 'D', '*', 'D', 'D', 'D', '.' },
                { '.', 'D', 'D', 'D', 'D', 'D', '.' },
                { '.', 'D', 'D', 'D', '*', 'D', '.' },
                { '.', 'D', 'D', 'D', 'D', 'D', '.' },
                { '.', 'D', '.', '.', '.', 'D', '.' },
                { '.', 'D', 'D', '*', 'D', 'D', '.' },
                { '.', 'D', 'D', 'D', 'D', 'D', '.' },
                { '.', 'D', '.', '.', '.', 'D', '.' },
                { '.', 'D', 'D', '*', 'D', 'D', '.' },
                { '.', 'D', '.', '.', '.', 'D', '.' },
                { '.', '.', '.', 'E', '.', '.', '.' },
            };

            for (int r = 0; r < tutorialRows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    CellType type = CellType.Empty;
                    int gemVal = 0;
                    char ch = layout[r, c];

                    switch (ch)
                    {
                        case 'P': type = CellType.PlayerStart; break;
                        case 'D': type = CellType.Dirt; break;
                        case 'B': type = CellType.Boulder; break;
                        case '*': type = CellType.Diamond; gemVal = 10; break;
                        case 'W': type = CellType.Wall; break;
                        case 'E': type = CellType.Exit; break;
                    }

                    grid[r, c] = new Cell
                    {
                        type = type,
                        gemValue = gemVal,
                        isFalling = false,
                        gridPos = new Vector2Int(c, r)
                    };
                }
            }
            return grid;
        }
    }
}
